"""The only entry of experiment RMS-MEAN-BACKWARD-01.

Without arguments. The root is taken from the location of the file. The order: the ownership claim
is created before the build, then the results root, one build in Release mode and
two arms one after another. Arm B is started only after a confirmed
successful completion of arm A. Existing claims, results and build directories
are neither deleted nor bypassed by another attempt.
"""

import ctypes
import ctypes.wintypes
import datetime
import hashlib
import json
import os
import secrets
import subprocess
import sys
import time
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")

CARD_ID = "RMS-MEAN-BACKWARD-01"
SOURCE_PIN = "43e2337d68dad0e4ab8d7fbb0cea38406b592b61"
DONOR_ROOT = Path("C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1")
DONOR_IDENTITY = "RD01 / h64-rms-row / v1"
ASSEMBLY = "RMS-MEAN-BACKWARD-01"
ARMS = ["A", "B"]
BUILD_CAP = 180
ARM_CAP = 120
SUMMARY_CAP = 60
TOTAL_CAP = 600

HOST = Path(__file__).parent.resolve()


def process_start_utc() -> datetime.datetime:
    """The creation time of the current process according to the kernel, as .NET sees it."""
    kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
    filetime = ctypes.wintypes.FILETIME
    kernel32.GetCurrentProcess.argtypes = []
    kernel32.GetCurrentProcess.restype = ctypes.wintypes.HANDLE
    kernel32.GetProcessTimes.argtypes = [
        ctypes.wintypes.HANDLE,
        ctypes.POINTER(filetime), ctypes.POINTER(filetime),
        ctypes.POINTER(filetime), ctypes.POINTER(filetime),
    ]
    kernel32.GetProcessTimes.restype = ctypes.wintypes.BOOL
    creation, exited, kernel, user = filetime(), filetime(), filetime(), filetime()
    if not kernel32.GetProcessTimes(kernel32.GetCurrentProcess(), ctypes.byref(creation),
                                    ctypes.byref(exited), ctypes.byref(kernel), ctypes.byref(user)):
        raise OSError(f"GetProcessTimes failed, last error {ctypes.get_last_error()}")
    ticks = (creation.dwHighDateTime << 32) | creation.dwLowDateTime
    return datetime.datetime(1601, 1, 1, tzinfo=datetime.timezone.utc) + datetime.timedelta(microseconds=ticks / 10)


def stop(status: str, detail: str) -> int:
    print(f"{status}: {detail}")
    return 1


def main() -> int:
    results = HOST / "results"
    claim_path = HOST / "execution.claim"
    claims_dir = HOST / "claims"
    log_root = HOST / "logs"

    # ── Check of occupancy before the claim, the build and any work with the donor
    if claim_path.exists():
        return stop("EXISTING_ATTEMPT", f"заявка запуска уже существует: {claim_path}")
    if claims_dir.exists() and any(claims_dir.iterdir()):
        return stop("EXISTING_ATTEMPT", f"каталог заявок плеч не пуст: {claims_dir}")
    if results.exists() and any(results.iterdir()):
        return stop("EXISTING_ATTEMPT", f"корень результатов не пуст: {results}")
    if not (DONOR_ROOT / "bundle.json").exists():
        return stop("DONOR_UNAVAILABLE", f"нет набора донора: {DONOR_ROOT}")
    bundle = json.loads((DONOR_ROOT / "bundle.json").read_text(encoding="utf-8"))
    if bundle.get("status") != "COMPLETE" or not bundle.get("learning_qualified"):
        return stop("DONOR_UNAVAILABLE",
                    f"донор не готов: status={bundle.get('status')} qualified={bundle.get('learning_qualified')}")
    for required in (HOST / "Runner.csproj", HOST / "Program.cs", HOST / "src"):
        if not required.exists():
            return stop("BLOCKED_TOOL_CAPABILITY", f"нет файла узла: {required}")

    # ── Claim of ownership of the launch: created before the build ──────────
    nonce = secrets.token_hex(32)
    claim = {
        "card": CARD_ID,
        "ownerNonce": nonce,
        "launcherPid": os.getpid(),
        "launcherStartUtc": process_start_utc().isoformat(),
        "createdUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "host": str(HOST).replace("\\", "/"),
        "resultRoot": str(results).replace("\\", "/"),
        "sourcePin": SOURCE_PIN,
        "donorRoot": str(DONOR_ROOT).replace("\\", "/"),
        "donorIdentity": DONOR_IDENTITY,
        "donorBundleSha256": hashlib.sha256((DONOR_ROOT / "bundle.json").read_bytes()).hexdigest(),
        "expectedArms": ARMS,
        "noRetry": True,
    }
    try:
        handle = os.open(claim_path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    except FileExistsError:
        return stop("EXISTING_ATTEMPT", f"заявка появилась гонкой: {claim_path}")
    with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(claim, stream, ensure_ascii=False, indent=2)
    print(f"EXECUTION_CLAIM_CREATED {claim_path}")

    results.mkdir(parents=True, exist_ok=True)
    claims_dir.mkdir(parents=True, exist_ok=True)
    log_root.mkdir(parents=True, exist_ok=True)

    started = time.monotonic()
    stages = []

    def run_stage(name: str, argv: list[str], cap: int) -> int | None:
        watch = time.monotonic()
        with open(log_root / f"{name}.stdout", "w", encoding="utf-8") as out, \
             open(log_root / f"{name}.stderr", "w", encoding="utf-8") as err:
            process = subprocess.Popen(argv, cwd=str(HOST), stdout=out, stderr=err)
            try:
                code = process.wait(timeout=cap)
            except subprocess.TimeoutExpired:
                process.kill(); process.wait()
                stages.append({"stage": name, "issued": True, "terminal": False,
                               "exit": None, "seconds": time.monotonic() - watch})
                return None
        stages.append({"stage": name, "issued": True, "terminal": True,
                       "exit": code, "seconds": time.monotonic() - watch})
        return code

    # ── One build in Release mode ───────────────────────────────────────────
    build_exit = run_stage("build", ["dotnet", "build", "Runner.csproj", "-c", "Release",
                                     "--nologo", "--verbosity", "minimal"], BUILD_CAP)
    if build_exit != 0:
        print((log_root / "build.stdout").read_text(encoding="utf-8", errors="replace")[-4000:])
        print((log_root / "build.stderr").read_text(encoding="utf-8", errors="replace")[-2000:])
        write_execution(results, claim, stages, started, build_exit, {}, complete=False)
        return stop("BUILD_FAILED", f"код выхода сборки {build_exit}")
    print("BUILD_OK")

    dll = HOST / "bin" / f"{ASSEMBLY}.dll"
    if not dll.exists():
        write_execution(results, claim, stages, started, build_exit, {}, complete=False)
        return stop("BUILD_FAILED", f"сборка не дала файл {dll}")

    # ── The arms one after another; B only after a successful end of A ───────
    arm_exits: dict[str, int | None] = {}
    for arm in ARMS:
        exit_code = run_stage(f"arm-{arm}", [
            "dotnet", str(dll), arm, "code-sign", f"results/{arm}/code-sign.json",
            "--owner-nonce", nonce], ARM_CAP)
        arm_exits[arm] = exit_code
        print((log_root / f"arm-{arm}.stdout").read_text(encoding="utf-8", errors="replace"))
        if exit_code != 0:
            print((log_root / f"arm-{arm}.stderr").read_text(encoding="utf-8", errors="replace")[-4000:])
            write_execution(results, claim, stages, started, build_exit, arm_exits, complete=False)
            return stop("ARM_FAILED", f"плечо {arm} завершилось кодом {exit_code}; плечо после него не запускается")

    # ── Summary: only merging numbers already saved, without model calls ─────
    summary_started = time.monotonic()
    merged = merge_results(results)
    (results / "result.json").write_text(json.dumps(merged, ensure_ascii=False, indent=2),
                                         encoding="utf-8", newline="\n")
    stages.append({"stage": "summary", "issued": True, "terminal": True,
                   "exit": 0, "seconds": time.monotonic() - summary_started})

    write_execution(results, claim, stages, started, build_exit, arm_exits, complete=True)
    total = time.monotonic() - started
    print(f"MB01_RUN_COMPLETE seconds={total:.1f} results={results}")
    return 0


def merge_results(results: Path) -> dict:
    """Brings together the already saved numbers of both arms; there are no new model calls."""
    arms = {}
    for arm in ARMS:
        path = results / arm / "code-sign.json"
        arms[arm] = json.loads(path.read_text(encoding="utf-8")) if path.exists() else None
    if any(value is None for value in arms.values()):
        return {"card": CARD_ID, "status": "INCOMPLETE", "arms": arms}

    a, b = arms["A"], arms["B"]

    def panel(entry, key):
        return {row["id"]: row for row in entry[key]}

    rows = [r["id"] for r in a["before"]]
    delta = {}
    for arm_name, entry in (("A", a), ("B", b)):
        before, after = panel(entry, "before"), panel(entry, "after")
        delta[arm_name] = {
            "exact_before": sum(1 for r in rows if before[r]["exact"]),
            "exact_after": sum(1 for r in rows if after[r]["exact"]),
            "nll_delta": {r: after[r]["nll"] - before[r]["nll"] for r in rows},
            "rank_delta": {r: after[r]["gold_rank"] - before[r]["gold_rank"] for r in rows},
        }

    equal_before = all(panel(a, "before")[r]["last_logits_sha256"] == panel(b, "before")[r]["last_logits_sha256"]
                       for r in rows)
    equal_after = all(panel(a, "after")[r]["last_logits_sha256"] == panel(b, "after")[r]["last_logits_sha256"]
                      for r in rows)
    weights_equal = a["final_state"]["weights"]["combined_sha256"] == b["final_state"]["weights"]["combined_sha256"]
    losses_equal = a["online_loss_bits"] == b["online_loss_bits"]
    optimizer_equal = (json.dumps(a["final_state"]["optimizer_state"], sort_keys=True)
                       == json.dumps(b["final_state"]["optimizer_state"], sort_keys=True))
    parity = equal_before and equal_after and weights_equal and losses_equal and optimizer_equal

    cost_a, cost_b = a["train_cost"], b["train_cost"]
    return {
        "card": CARD_ID,
        "status": "COMPLETE",
        "source_pin": SOURCE_PIN,
        "donor": a["donor"],
        "numerical_parity": "OK" if parity else "NUMERICAL_PARITY_FAILED",
        "parity_detail": {
            "panel_logits_equal_before": equal_before,
            "panel_logits_equal_after": equal_after,
            "final_weights_equal": weights_equal,
            "online_loss_bits_equal": losses_equal,
            "optimizer_state_equal": optimizer_equal,
            "optimizer_step_A": a["final_state"]["optimizer_step"],
            "optimizer_step_B": b["final_state"]["optimizer_step"],
            "frozen_unchanged_A": a["final_state"]["frozen_unchanged"],
            "frozen_unchanged_B": b["final_state"]["frozen_unchanged"],
            "all_values_finite_A": a["final_state"]["all_values_finite"],
            "all_values_finite_B": b["final_state"]["all_values_finite"],
        },
        "learning_delta": delta,
        "difference_in_differences": {
            "exact_after_minus_before_A": delta["A"]["exact_after"] - delta["A"]["exact_before"],
            "exact_after_minus_before_B": delta["B"]["exact_after"] - delta["B"]["exact_before"],
            "nll": {r: delta["B"]["nll_delta"][r] - delta["A"]["nll_delta"][r] for r in rows},
        },
        "train_cost": {"A": cost_a, "B": cost_b},
        "treatment_delta_B_minus_A": {
            "allocated_bytes": cost_b["allocated_bytes_current_thread"] - cost_a["allocated_bytes_current_thread"],
            "allocated_ratio_B_over_A": (cost_b["allocated_bytes_current_thread"]
                                         / cost_a["allocated_bytes_current_thread"])
            if cost_a["allocated_bytes_current_thread"] else None,
            "wall_ms": cost_b["wall_ms"] - cost_a["wall_ms"],
            "process_cpu_ms": cost_b["process_cpu_ms"] - cost_a["process_cpu_ms"],
            "gc0": cost_b["gc0"] - cost_a["gc0"],
            "gc1": cost_b["gc1"] - cost_a["gc1"],
            "gc2": cost_b["gc2"] - cost_a["gc2"],
        },
        "peak_working_set_context_only": {
            "A": a["process_peak_working_set_bytes_context_only"],
            "B": b["process_peak_working_set_bytes_context_only"],
        },
        "budget_actual": {
            "optimizer_updates": a["budget_actual"]["optimizer_updates"] + b["budget_actual"]["optimizer_updates"],
            "training_forward": a["budget_actual"]["training_forward"] + b["budget_actual"]["training_forward"],
            "backward": a["budget_actual"]["backward"] + b["budget_actual"]["backward"],
            "diagnostic_forward": a["budget_actual"]["diagnostic_forward"] + b["budget_actual"]["diagnostic_forward"],
            "common_retraining": 0, "generate": 0, "dpo": 0, "teacher": 0,
        },
        "limitation": a["limitation"],
    }


def write_execution(results: Path, claim: dict, stages: list, started: float,
                    build_exit, arm_exits: dict, complete: bool) -> None:
    results.mkdir(parents=True, exist_ok=True)
    total = time.monotonic() - started
    (results / "execution.json").write_text(json.dumps({
        "card": CARD_ID,
        "launcherPid": claim["launcherPid"],
        "ownerNonce": claim["ownerNonce"],
        "host": claim["host"],
        "donorRoot": claim["donorRoot"],
        "startedUtc": claim["createdUtc"],
        "endedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "totalSeconds": total,
        "totalCapSeconds": TOTAL_CAP,
        "capExceeded": total > TOTAL_CAP,
        "stages": stages,
        "buildExit": build_exit,
        "armExits": {arm: arm_exits.get(arm) for arm in ARMS},
        "expectedCounts": {"optimizerUpdates": 8, "trainingForward": 8, "backward": 8,
                           "diagnosticForward": 16, "commonRetraining": 0},
        "complete": complete,
        "unknownCounts": None if complete else "частичные счётчики сохранены в уже записанных файлах плеч",
        "entryCommand": f"C:/Python314/python.exe ./run.py (cwd {claim['host']})",
    }, ensure_ascii=False, indent=2), encoding="utf-8", newline="\n")


if __name__ == "__main__":
    raise SystemExit(main())
