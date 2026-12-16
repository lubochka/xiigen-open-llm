"""The only entry of experiment ATTN-TRANSPOSE-STRIDES-01.

The order of work. The host claim is created atomically before the first build and before the results
directory is created. Then the fingerprints of the prepared files are checked, one build goes, and only
after it is the shared trained start of the family checked. If the family set is not yet
published, the same program prepares it once with the original branch A in a separate process:
this is a separately paid preparation of 400 updates and not part of the budget of the arms. When the set
is ready and qualified, arm A and arm B are executed in a row, each in its own process,
and a short summary is written. There are no repeats at any step.
"""

import hashlib
import json
import os
import secrets
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/")
RESULTS = ROOT + "/results"
PROJECT = ROOT + "/Runner.csproj"
ASSEMBLY = ROOT + "/bin/ATTN-TRANSPOSE-STRIDES-01.dll"
SHARED = ("C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/"
          "_shared-learned-starts/h64-attn-transpose/v1")
EXPERIMENT = "ATTN-TRANSPOSE-STRIDES-01"
FAMILY = "h64-attn-transpose"

BUILD_TIMEOUT = 180
PREPARE_TIMEOUT = 1200
ARM_TIMEOUT = 300
WHOLE_DEADLINE = 1800


def write_new(path, payload):
    """Writing a receipt only as a new file: former traces are not erased."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    handle = os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(payload, stream, ensure_ascii=False, indent=2)
        stream.write("\n")


def write_text_new(path, text):
    """The process log is written once and is not overwritten either."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    handle = os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as stream:
        stream.write(text)


def sha256_file(path):
    """The fingerprint of the actual file on disk."""
    return hashlib.sha256(open(path, "rb").read()).hexdigest()


def verify_prepared():
    """Checking the prepared files against the passport of copies before any build and training."""
    manifest = json.load(open(ROOT + "/source-copy-manifest.json", encoding="utf-8-sig"))
    mismatched = []
    for entry in manifest["files"] + manifest["host_files"]:
        path = entry["path"]
        actual = sha256_file(ROOT + "/" + path)
        if actual != entry["sha256"]:
            mismatched.append({"path": path, "expected": entry["sha256"], "actual": actual})
    return manifest, mismatched


def main():
    started = time.time()

    # Pre-flight check: former results and the build are kept as they are.
    existing = [name for name in ("results", "bin", "obj") if os.path.exists(f"{ROOT}/{name}")]
    claim_path = f"{ROOT}/execution.claim"
    if os.path.exists(claim_path):
        print("BLOCKED_PATH_EXISTS: execution.claim уже существует; прежняя попытка сохранена")
        return 3
    if existing:
        print(f"BLOCKED_PATH_EXISTS: уже есть {existing}; прежняя попытка сохранена")
        return 3

    nonce = secrets.token_hex(16)
    write_new(claim_path, {
        "experimentId": EXPERIMENT,
        "host": ROOT,
        "resultRoot": RESULTS,
        "family": FAMILY,
        "nonce": nonce,
        "pid": os.getpid(),
        "startedUtcEpoch": int(started),
        "noRetry": True,
    })

    manifest, mismatched = verify_prepared()
    os.makedirs(RESULTS, exist_ok=False)
    if mismatched:
        write_new(f"{RESULTS}/execution.json", {
            "experimentId": EXPERIMENT, "stage": "verify-prepared", "status": "PRECONDITION_FAILED",
            "mismatched": mismatched, "no_auto_retry": True,
            "elapsedSeconds": round(time.time() - started, 3),
        })
        print(f"PRECONDITION_FAILED: отпечатки не совпали у {len(mismatched)} файлов")
        return 2

    # Immutable input copies next to the result: the single factor and the passport of copies.
    write_text_new(f"{RESULTS}/one-factor.diff",
                   open(f"{ROOT}/one-factor.diff", encoding="utf-8").read())
    write_new(f"{RESULTS}/source-copy-manifest.json", manifest)

    # One build. Its log belongs to the host and lies outside the measured training.
    build = subprocess.run(
        ["dotnet", "build", "Runner.csproj", "-c", "Release", "--output", "bin",
         "-p:ImportDirectoryBuildProps=false", "-p:ImportDirectoryBuildTargets=false"],
        cwd=ROOT, capture_output=True, text=True, timeout=BUILD_TIMEOUT)
    write_text_new(f"{RESULTS}/build.stdout", build.stdout)
    write_text_new(f"{RESULTS}/build.stderr", build.stderr)
    if build.returncode != 0:
        write_new(f"{RESULTS}/execution.json", {
            "experimentId": EXPERIMENT, "stage": "build", "status": "BUILD_FAILED",
            "exitCode": build.returncode, "no_auto_retry": True,
            "note": "Обучение не начиналось: это технический отказ сборки, а не нулевая точность.",
            "elapsedSeconds": round(time.time() - started, 3),
        })
        print("BUILD_FAILED: обучение не начиналось")
        return 4

    # The shared trained start of the family: if it is absent, it is prepared here once
    # by the original branch A in a separate process and with a separate budget.
    prepare = None
    if not os.path.exists(f"{SHARED}/bundle.json"):
        os.makedirs(SHARED, exist_ok=True)
        owner_claim = f"{SHARED}/execution.claim"
        if os.path.exists(owner_claim):
            write_new(f"{RESULTS}/execution.json", {
                "experimentId": EXPERIMENT, "stage": "prepare-shared",
                "status": "SHARED_ROOT_ALREADY_CLAIMED", "sharedRoot": SHARED,
                "no_auto_retry": True,
                "note": "Корень семейства уже занят другой попыткой; новая заявка не создаётся.",
                "elapsedSeconds": round(time.time() - started, 3),
            })
            print("SHARED_ROOT_ALREADY_CLAIMED: подготовка не начиналась")
            return 7
        write_new(owner_claim, {
            "family": FAMILY, "version": "v1", "producerCard": EXPERIMENT,
            "producerHost": ROOT, "ownerPid": os.getpid(), "nonce": nonce,
            "startedUtcEpoch": int(time.time()), "noRetry": True,
        })
        prepared = subprocess.run(
            ["dotnet", ASSEMBLY, "--prepare-shared", SHARED, "--owner-nonce", nonce],
            cwd=ROOT, capture_output=True, text=True, timeout=PREPARE_TIMEOUT)
        write_text_new(f"{RESULTS}/prepare.stdout", prepared.stdout)
        write_text_new(f"{RESULTS}/prepare.stderr", prepared.stderr)
        prepare = {"exitCode": prepared.returncode,
                   "elapsedSeconds": round(time.time() - started, 3)}
        if prepared.returncode != 0:
            write_new(f"{RESULTS}/execution.json", {
                "experimentId": EXPERIMENT, "stage": "prepare-shared",
                "status": "PREPARATION_FAILED_OR_UNQUALIFIED", "exitCode": prepared.returncode,
                "sharedRoot": SHARED, "no_auto_retry": True,
                "note": "Плечи не выдаются: без квалифицированного общего старта сравнение "
                        "A и B не имеет учебного смысла. Частичные файлы сохранены.",
                "elapsedSeconds": round(time.time() - started, 3),
            })
            print(f"PREPARATION_NOT_QUALIFIED exit {prepared.returncode}; плечи не выдаются")
            return 8

    # The consumer's precondition: the set must be complete and qualified.
    reason = None
    bundle_path = f"{SHARED}/bundle.json"
    bundle = None
    if not os.path.exists(bundle_path):
        reason = "набор семейства не опубликован"
    else:
        bundle = json.load(open(bundle_path, encoding="utf-8-sig"))
        if bundle.get("status") != "COMPLETE":
            reason = "набор не в состоянии COMPLETE"
        elif not bundle.get("learning_qualified"):
            reason = "обучение производителя не квалифицировано"
        else:
            missing = [name for name in ("S0.weights.bin", "S0.optimizer.bin",
                                         "S0.rng.json", "preparation.json")
                       if not os.path.exists(f"{SHARED}/{name}")]
            if missing:
                reason = f"в наборе нет файлов: {missing}"

    if reason is not None:
        write_new(f"{RESULTS}/execution.json", {
            "experimentId": EXPERIMENT, "stage": "shared-start", "status": "SHARED_START_UNAVAILABLE",
            "family": FAMILY, "version": "v1", "expectedBundle": bundle_path, "reason": reason,
            "no_auto_retry": True, "elapsedSeconds": round(time.time() - started, 3),
        })
        print(f"SHARED_START_UNAVAILABLE: {reason}")
        return 7

    # The set is ready: two arms in a row, each in its own process, without repeats.
    arms = {}
    for arm in ("A", "B"):
        if time.time() - started > WHOLE_DEADLINE:
            write_new(f"{RESULTS}/execution.json", {
                "experimentId": EXPERIMENT, "stage": f"arm-{arm}", "status": "WHOLE_DEADLINE_EXCEEDED",
                "no_auto_retry": True, "elapsedSeconds": round(time.time() - started, 3),
            })
            print("WHOLE_DEADLINE_EXCEEDED")
            return 6
        arm_root = f"{RESULTS}/{arm}"
        os.makedirs(arm_root, exist_ok=False)
        run = subprocess.run(
            ["dotnet", ASSEMBLY, arm, "code-sign", f"{arm_root}/code-sign.json"],
            cwd=ROOT, capture_output=True, text=True, timeout=ARM_TIMEOUT)
        write_text_new(f"{arm_root}/code-sign.stdout", run.stdout)
        write_text_new(f"{arm_root}/code-sign.stderr", run.stderr)
        arms[arm] = {"exitCode": run.returncode, "result": f"{arm_root}/code-sign.json"}
        if run.returncode != 0:
            write_new(f"{RESULTS}/execution.json", {
                "experimentId": EXPERIMENT, "stage": f"arm-{arm}", "status": "ARM_FAILED",
                "exitCode": run.returncode, "arms": arms, "no_auto_retry": True,
                "note": "Частичные данные сохранены; второе плечо не запускается и повтора нет.",
                "elapsedSeconds": round(time.time() - started, 3),
            })
            print(f"ARM_{arm}_FAILED exit {run.returncode}; повтора нет")
            return 5

    # The actual counters are taken from receipts already written and are not set in advance.
    counts = {}
    for arm in ("A", "B"):
        receipt = json.load(open(arms[arm]["result"], encoding="utf-8-sig"))
        counts[arm] = {
            "optimizer_steps_here": receipt["actual_optimizer_steps"],
            "optimizer_steps_total": receipt["optimizer_steps_total"],
            "training_calls": len(receipt["training_losses"]),
            "readout_forwards": (receipt["before"]["readout_cost"]["forward_calls"]
                                 + receipt["after"]["readout_cost"]["forward_calls"]),
            "dpo_steps": receipt["dpo_steps"],
            "external_teacher_calls": receipt["external_teacher_calls"],
            "actual_parameter_write": receipt["actual_parameter_write"],
            "frozen_state_unchanged": receipt["frozen_state_unchanged"],
            "attention_transpose_offsets_enabled":
                receipt["mechanism"]["attention_transpose_offsets_enabled"],
            "eligible_transpose_calls_training": receipt["train_cost"]["eligible_transpose_calls"],
            "eligible_transpose_elements_training":
                receipt["train_cost"]["eligible_transpose_elements"],
        }

    write_new(f"{RESULTS}/execution.json", {
        "experimentId": EXPERIMENT, "stage": "complete", "status": "COMPLETED",
        "buildExitCode": build.returncode,
        "preparation": prepare,
        "sharedStart": {"root": SHARED, "family": FAMILY, "version": "v1",
                        "status": bundle["status"], "learning_qualified": bundle["learning_qualified"],
                        "optimizerStep": bundle["optimizerStep"],
                        "acquired_ids": bundle["acquired_ids"]},
        "arms": arms, "actualCounts": counts, "no_auto_retry": True,
        "elapsedSeconds": round(time.time() - started, 3),
    })
    print("AT01_DONE")
    return 0


if __name__ == "__main__":
    sys.exit(main())
