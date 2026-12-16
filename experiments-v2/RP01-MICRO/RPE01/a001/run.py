"""The only entry of experiment ROPE-TRAIN-TABLE-01.

The order: the claim of the host is created atomically before the first build; one build; then a check
of the ready shared trained start of the family. If the set is not ready, the arms are not launched
and a concrete refusal is recorded without a single call to the model: preparing the shared
start is forbidden here by the contract about shared starts. If the set is ready, two processes
one after another, arm A and arm B, and a short summary.
"""

import json
import os
import subprocess
import sys
import time

HOST = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/")
RESULTS = HOST + "/results"
SHARED = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rope-table/v1"
BUILD_TIMEOUT = 180
ARM_TIMEOUT = 120
SUMMARY_TIMEOUT = 60
WHOLE_DEADLINE = 1800


def write_new(path, payload):
    """Writing a receipt only as a new file: former traces are not erased."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    handle = os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(payload, stream, ensure_ascii=False, indent=2)
        stream.write("\n")


def main():
    started = time.time()

    # The pre-flight check: the former results, the build and the claim are kept as they are.
    existing = [name for name in ("results", "bin", "obj") if os.path.exists(f"{HOST}/{name}")]
    claim_path = f"{HOST}/execution.claim"
    if os.path.exists(claim_path):
        print("BLOCKED_PATH_EXISTS: execution.claim уже существует; прежняя попытка сохранена")
        return 3
    if existing:
        print(f"BLOCKED_PATH_EXISTS: уже есть {existing}; прежняя попытка сохранена")
        return 3

    write_new(claim_path, {
        "experimentId": "ROPE-TRAIN-TABLE-01",
        "host": HOST,
        "resultRoot": RESULTS,
        "pid": os.getpid(),
        "startedUtcEpoch": int(started),
        "noRetry": True,
    })

    os.makedirs(RESULTS, exist_ok=True)

    # One build. Its log belongs to the host and lies outside the measured training.
    build = subprocess.run(
        ["dotnet", "build", f"{HOST}/Runner.csproj", "-c", "Release", "--output", f"{HOST}/bin",
         "-p:ImportDirectoryBuildProps=false", "-p:ImportDirectoryBuildTargets=false"],
        capture_output=True, text=True, timeout=BUILD_TIMEOUT)
    write_new(f"{RESULTS}/build.json", {
        "exitCode": build.returncode,
        "stdoutTail": build.stdout[-4000:],
        "stderrTail": build.stderr[-4000:],
    })
    if build.returncode != 0:
        print("BUILD_FAILED: обучение не начиналось")
        return 4

    # The precondition of the consumer: a ready qualified shared start of the family.
    reason = None
    bundle_path = f"{SHARED}/bundle.json"
    if not os.path.isdir(SHARED):
        reason = "каталог семейства отсутствует"
    elif not os.path.exists(bundle_path):
        reason = "набор семейства не опубликован"
    else:
        with open(bundle_path, encoding="utf-8-sig") as stream:
            bundle = json.load(stream)
        if bundle.get("status") != "COMPLETE":
            reason = "набор не в состоянии COMPLETE"
        elif not bundle.get("learning_qualified"):
            reason = "обучение производителя не квалифицировано"
        else:
            missing = [name for name in ("S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json")
                       if not os.path.exists(f"{SHARED}/{name}")]
            if missing:
                reason = f"в наборе нет файлов: {missing}"

    if reason is not None:
        write_new(f"{RESULTS}/blocked.json", {
            "experimentId": "ROPE-TRAIN-TABLE-01",
            "status": "SHARED_START_UNAVAILABLE",
            "family": "h64-rope-table",
            "version": "v1",
            "expectedBundle": bundle_path,
            "reason": reason,
            "producerHost": "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RPE01/a001",
            "producerBudget": {"updates": 400, "forward": 404, "backward": 400},
            "localPreparationAllowed": False,
            "alternateDonorAllowed": False,
            "nativeTrainCalls": 0,
            "modelForwards": 0,
            "optimizerUpdates": 0,
            "buildSucceeded": True,
            "note": "Договор об общих стартах: поручение потребителю не включает подготовку; "
                    "потребитель не платит 400 обновлений сам и не выбирает другой чекпойнт. "
                    "Учебная цель остаётся открытой до отдельного поручения подготовить набор семейства.",
            "elapsedSeconds": round(time.time() - started, 3),
        })
        print(f"SHARED_START_UNAVAILABLE: {reason}")
        return 7

    # The set is ready: two arms one after another, each in its own process.
    for arm in ("A", "B"):
        if time.time() - started > WHOLE_DEADLINE:
            print("WHOLE_DEADLINE_EXCEEDED")
            return 6
        arm_root = f"{RESULTS}/{arm}"
        os.makedirs(arm_root, exist_ok=True)
        run = subprocess.run(
            ["dotnet", f"{HOST}/bin/ROPE-TRAIN-TABLE-01.dll", arm, "code-sign", f"{arm_root}/code-sign.json"],
            capture_output=True, text=True, timeout=ARM_TIMEOUT)
        write_new(f"{RESULTS}/{arm}-returned.json", {
            "arm": arm,
            "exitCode": run.returncode,
            "stdoutTail": run.stdout[-4000:],
            "stderrTail": run.stderr[-4000:],
        })
        if run.returncode != 0:
            print(f"ARM_{arm}_FAILED exit {run.returncode}; частичные данные сохранены, повтора нет")
            return 5

    write_new(f"{RESULTS}/summary.json", {
        "experimentId": "ROPE-TRAIN-TABLE-01",
        "arms": ["A", "B"],
        "armResults": {arm: f"{RESULTS}/{arm}/code-sign.json" for arm in ("A", "B")},
        "modelCallsHere": 0,
        "elapsedSeconds": round(time.time() - started, 3),
    })
    print("RPE01_DONE")
    return 0


if __name__ == "__main__":
    sys.exit(main())
