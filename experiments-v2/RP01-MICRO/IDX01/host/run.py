"""The only external entry of experiment IDENTITY-TRAIN-INDEX-01.

The order is fixed by the card: the claim of the root, the preparation, two builds, the warm-up and
two arms, then the assembly of the results. There is one attempt, there are no repeats. When the
time limit of a step expires, only the process tree of that very step is terminated,
and the data already obtained are kept.
"""

import json
import os
import subprocess
import sys
import time
import uuid

HOST = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/IDX01"
WORK = HOST + "/a001"
RESULTS = WORK + "/results"
CLAIM = HOST + "/execution.claim"
PYTHON = "C:/Python314/python.exe"

# The time limits of the steps assigned by the card, in seconds.
DEADLINES = {
    "prepare": 30,
    "buildA": 120,
    "buildB": 120,
    "W": 120,
    "A": 60,
    "B": 60,
    "compare": 30,
}


def write_text(path, text):
    """Writes text in UTF-8 without a BOM with Unix line endings."""
    with open(path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(text)


def write_json(path, value):
    """Writes json in the same way as the other evidence of the experiment."""
    write_text(path, json.dumps(value, ensure_ascii=False, indent=2) + "\n")


def save_logs(name, out, err):
    """Saves the output of a step next to the results when their root has already been created."""
    if not os.path.isdir(RESULTS):
        return
    write_text(RESULTS + "/" + name + ".out.log", (out or "").replace("\r\n", "\n"))
    write_text(RESULTS + "/" + name + ".err.log", (err or "").replace("\r\n", "\n"))


def step(name, argv, environment):
    """Performs one step within its time limit and returns a record of it."""
    started = time.time()
    process = subprocess.Popen(
        argv, cwd=HOST, env=environment, text=True, encoding="utf-8", errors="replace",
        stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    record = {"step": name, "command": argv, "pid": process.pid,
              "deadlineSeconds": DEADLINES[name], "startedUtc": time.strftime("%Y-%m-%dT%H:%M:%SZ",
                                                                              time.gmtime(started))}
    try:
        out, err = process.communicate(timeout=DEADLINES[name])
        record["timedOut"] = False
        record["exitCode"] = process.returncode
    except subprocess.TimeoutExpired:
        # When the time limit expires, only the process tree of that very step is terminated.
        subprocess.run(["taskkill", "/F", "/T", "/PID", str(process.pid)],
                       capture_output=True, text=True)
        out, err = process.communicate()
        record["timedOut"] = True
        record["exitCode"] = None
    record["elapsedSeconds"] = round(time.time() - started, 3)
    save_logs(name, out, err)
    tail = (err or out or "").strip().splitlines()[-3:]
    record["tail"] = tail
    return record


def main():
    """Creates the claim of the root and leads the steps in order until the first refusal."""
    # An existing attempt is neither repeated nor deleted.
    for path, reason in ((CLAIM, "root claim"), (WORK, "work tree"), (RESULTS, "result root")):
        if os.path.exists(path):
            print("ALREADY_ATTEMPTED: existing %s at %s" % (reason, path), file=sys.stderr)
            return 3

    # The claim of the root is created by an exclusive file creation before the preparation and the builds.
    nonce = uuid.uuid4().hex
    try:
        handle = os.open(CLAIM, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    except FileExistsError:
        print("ALREADY_ATTEMPTED: root claim appeared concurrently: " + CLAIM, file=sys.stderr)
        return 3
    with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as claim:
        claim.write(json.dumps({
            "experiment": "IDENTITY-TRAIN-INDEX-01",
            "attempt": "a001",
            "ownerNonce": nonce,
            "pid": os.getpid(),
            "startedUtc": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
        }, ensure_ascii=False, indent=2) + "\n")

    # The child processes receive the owner's nonce and do not reuse build nodes.
    environment = dict(os.environ)
    environment["IDX01_OWNER_NONCE"] = nonce
    environment["MSBUILDDISABLENODEREUSE"] = "1"
    environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"

    runner_a = WORK + "/A/bin/Release/net9.0/Runner.dll"
    runner_b = WORK + "/B/bin/Release/net9.0/Runner.dll"
    plan = [
        ("prepare", [PYTHON, "-X", "utf8", "-I", HOST + "/host/prepare.py"]),
        ("buildA", ["dotnet", "build", WORK + "/A/Runner.csproj", "-c", "Release", "--nologo"]),
        ("buildB", ["dotnet", "build", WORK + "/B/Runner.csproj", "-c", "Release", "--nologo"]),
        ("W", ["dotnet", runner_a, "--mode", "W", "--out", RESULTS + "/W"]),
        ("A", ["dotnet", runner_a, "--mode", "A", "--out", RESULTS + "/A"]),
        ("B", ["dotnet", runner_b, "--mode", "B", "--out", RESULTS + "/B"]),
        ("compare", [PYTHON, "-X", "utf8", "-I", HOST + "/host/compare.py"]),
    ]

    records = []
    status = "COMPLETED"
    for name, argv in plan:
        record = step(name, argv, environment)
        records.append(record)
        print("%-8s exit=%s timedOut=%s %.1fs"
              % (name, record["exitCode"], record["timedOut"], record["elapsedSeconds"]))
        if record["timedOut"] or record["exitCode"] != 0:
            status = "STOPPED_AT_" + name
            break

    # The record of the run is saved on a stop as well: partial data are not deleted.
    if os.path.isdir(RESULTS):
        write_json(RESULTS + "/run-receipt.json", {
            "experiment": "IDENTITY-TRAIN-INDEX-01",
            "attempt": "a001",
            "ownerNonce": nonce,
            "entry": "C:/Python314/python.exe " + HOST + "/host/run.py",
            "status": status,
            "attemptsPerStep": 1,
            "retries": 0,
            "steps": records,
            "finishedUtc": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
        })

    print("IDX01 run status: " + status)
    return 0 if status == "COMPLETED" else 1


if __name__ == "__main__":
    sys.exit(main())
