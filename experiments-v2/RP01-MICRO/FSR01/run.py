"""The only entry of experiment FILE-STATIC-RECEIVER-01.

The order: check of occupancy of the attempt -> a one-off ownership claim -> a build
of the isolated node -> one launch of the built program. There are no repeats; an occupied
slot is neither overwritten nor bypassed by another attempt.
"""

import argparse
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

CARD_ID = "FILE-STATIC-RECEIVER-01"
PINNED_COMMIT = "43e2337d68dad0e4ab8d7fbb0cea38406b592b61"
PINNED_BLOB = "ef7a88a3c4c2540569b9ce6f204d8e4750875501"
FIXTURE_SHA = "bc4a70298103d95728c0aa69211cbf5d93ac0dcc3babd7d36b163c43a27d1c69"
BUILD_CAP_SECONDS = 180
RUN_CAP_SECONDS = 120
TOTAL_CAP_SECONDS = 360

HOST = Path(__file__).parent.resolve()


def process_start_utc() -> datetime.datetime:
    """The creation time of the current process according to the kernel, as .NET sees it.

    The argument types are set explicitly: without them the process handle is truncated
    to 32 bits and the kernel call refuses.
    """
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
    ok = kernel32.GetProcessTimes(
        kernel32.GetCurrentProcess(),
        ctypes.byref(creation), ctypes.byref(exited),
        ctypes.byref(kernel), ctypes.byref(user))
    if not ok:
        raise OSError(f"GetProcessTimes failed, last error {ctypes.get_last_error()}")
    ticks = (creation.dwHighDateTime << 32) | creation.dwLowDateTime
    epoch = datetime.datetime(1601, 1, 1, tzinfo=datetime.timezone.utc)
    return epoch + datetime.timedelta(microseconds=ticks / 10)


def sha256_file(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def stop(status: str, detail: str) -> int:
    print(f"{status}: {detail}")
    return 1


def main() -> int:
    parser = argparse.ArgumentParser(add_help=False)
    parser.add_argument("--attempt", required=True)
    parser.add_argument("--fixture", required=True)
    options = parser.parse_args()

    if options.attempt != "a001":
        return stop("ATTEMPT_UNEXPECTED", options.attempt)

    attempt_root = HOST / options.attempt
    result_root = attempt_root / "results"
    claim_path = attempt_root / "execution.claim"
    study_claim_path = attempt_root / "study.claim"
    log_root = attempt_root / "logs"
    fixture = Path(options.fixture).resolve()

    # ── Check of occupancy before the build, the logs and any work with the memory
    if claim_path.exists():
        return stop("EXISTING_ATTEMPT", f"заявка запуска уже существует: {claim_path}")
    if study_claim_path.exists():
        return stop("EXISTING_ATTEMPT", f"заявка опыта уже существует: {study_claim_path}")
    if result_root.exists() and any(result_root.iterdir()):
        return stop("EXISTING_ATTEMPT", f"корень результатов не пуст: {result_root}")
    if not fixture.exists():
        return stop("BLOCKED_TOOL_CAPABILITY", f"назначенный набор не найден: {fixture}")
    actual_sha = sha256_file(fixture)
    if actual_sha != FIXTURE_SHA:
        return stop("FIXTURE_SHA_MISMATCH", f"{actual_sha} вместо {FIXTURE_SHA}")

    native_a = HOST / "native/A/FileActionKnn.cs"
    native_b = HOST / "native/B/FileActionKnn.cs"
    for required in (HOST / "FSR01.csproj", HOST / "Program.cs", native_a, native_b):
        if not required.exists():
            return stop("BLOCKED_TOOL_CAPABILITY", f"нет файла узла: {required}")

    # ── A one-off claim of ownership of the launch ──────────────────────────
    attempt_root.mkdir(parents=True, exist_ok=True)
    nonce = secrets.token_hex(32)
    claim = {
        "card": CARD_ID,
        "attempt": options.attempt,
        "ownerNonce": nonce,
        "launcherPid": os.getpid(),
        "launcherStartUtc": process_start_utc().isoformat(),
        "createdUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "host": str(HOST).replace("\\", "/"),
        "resultRoot": str(result_root).replace("\\", "/"),
        "fixture": str(fixture).replace("\\", "/"),
        "fixtureSha256": actual_sha,
        "pinnedCoreCommit": PINNED_COMMIT,
        "pinnedBlobSha1": PINNED_BLOB,
        "nativeASha256": sha256_file(native_a),
        "nativeBSha256": sha256_file(native_b),
        "noRetry": True,
    }
    try:
        handle = os.open(claim_path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    except FileExistsError:
        return stop("EXISTING_ATTEMPT", f"заявка появилась гонкой: {claim_path}")
    with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(claim, stream, ensure_ascii=False, indent=2)
    print(f"EXECUTION_CLAIM_CREATED {claim_path}")

    log_root.mkdir(parents=True, exist_ok=True)
    started = time.monotonic()
    stages = []

    def run_stage(name: str, argv: list[str], cap: int) -> int:
        watch = time.monotonic()
        with open(log_root / f"{name}.stdout", "w", encoding="utf-8") as out, \
             open(log_root / f"{name}.stderr", "w", encoding="utf-8") as err:
            process = subprocess.Popen(argv, cwd=str(HOST), stdout=out, stderr=err)
            try:
                code = process.wait(timeout=cap)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
                stages.append({"stage": name, "exit": None, "seconds": time.monotonic() - watch, "timedOut": True})
                return -1
        stages.append({"stage": name, "exit": code, "seconds": time.monotonic() - watch, "timedOut": False})
        return code

    # ── Step 1 of 2: building the isolated node ─────────────────────────────
    build_code = run_stage("build", ["dotnet", "build", "FSR01.csproj", "-c", "Release",
                                     "--nologo", "--verbosity", "minimal"], BUILD_CAP_SECONDS)
    if build_code != 0:
        print((log_root / "build.stdout").read_text(encoding="utf-8", errors="replace")[-4000:])
        print((log_root / "build.stderr").read_text(encoding="utf-8", errors="replace")[-2000:])
        return stop("BUILD_FAILED", f"код выхода сборки {build_code}")
    print("BUILD_OK")

    # ── Step 2 of 2: one launch of the built program ────────────────────────
    dll = attempt_root / "bin" / "FSR01.dll"
    if not dll.exists():
        return stop("BUILD_FAILED", f"сборка не дала файл {dll}")
    run_code = run_stage("run", ["dotnet", str(dll), "--attempt", options.attempt,
                                 "--fixture", str(fixture), "--nonce", nonce], RUN_CAP_SECONDS)
    print((log_root / "run.stdout").read_text(encoding="utf-8", errors="replace"))
    if run_code != 0:
        print((log_root / "run.stderr").read_text(encoding="utf-8", errors="replace")[-4000:])

    total = time.monotonic() - started
    execution = {
        "card": CARD_ID,
        "attempt": options.attempt,
        "launcherPid": os.getpid(),
        "ownerNonce": nonce,
        "host": str(HOST).replace("\\", "/"),
        "fixture": str(fixture).replace("\\", "/"),
        "fixtureSha256": actual_sha,
        "startedUtc": claim["createdUtc"],
        "endedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "totalSeconds": total,
        "totalCapSeconds": TOTAL_CAP_SECONDS,
        "capExceeded": total > TOTAL_CAP_SECONDS,
        "stages": stages,
        "buildExit": build_code,
        "runExit": run_code,
        "expectedCounts": {"nativeTrainCalls": 5, "nativePredictCalls": 55,
                           "newUniqueLessons": 3, "generateCalls": 0, "externalTeacherCalls": 0},
        "completed": run_code == 0,
        "entryCommand": (f"C:/Python314/python.exe {HOST.as_posix()}/run.py "
                         f"--attempt {options.attempt} --fixture {fixture.as_posix()}"),
    }
    result_root.mkdir(parents=True, exist_ok=True)
    (result_root / "execution.json").write_text(
        json.dumps(execution, ensure_ascii=False, indent=2), encoding="utf-8", newline="\n")

    if run_code != 0:
        return stop("RUN_INCOMPLETE", f"код выхода программы {run_code}; частичные счётчики сохранены")
    print(f"FSR01_RUN_COMPLETE seconds={total:.1f} results={result_root}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
