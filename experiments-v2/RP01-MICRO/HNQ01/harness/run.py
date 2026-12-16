#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Experiment HNSW-QUERY-NORM-REUSE-01 (HNQ01): launching the two arms one after another.

First arm A, then arm B, each as a separate process, without a shell,
with an emergency limit of one hundred and twenty seconds. A refusal or an unqualified
warm panel of arm A stops the issue of arm B. An unknown outcome gives no
right to a new launch.
"""

import argparse
import json
import os
import subprocess
import sys

ARM_CEILING_SECONDS = 120


def read_status(arm_dir):
    """Reading the summary of an arm; the absence of the file is an unknown outcome and not a success."""
    path = os.path.join(arm_dir, "status.json")
    if not os.path.exists(path):
        return None
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def run_arm(arm, work, results, run_id, log_dir):
    """One process of one arm: argv without a shell, its own output streams, a time limit."""
    dll = os.path.join(work, arm, "bin", "Release", "net9.0", "Hnq.dll")
    if not os.path.exists(dll):
        return {"arm": arm, "outcome": "MISSING_BUILD", "exitCode": None, "dll": dll}

    argv = ["dotnet", dll, arm, os.path.join(work, "input"), os.path.join(results, arm), run_id]
    record = {"arm": arm, "argv": argv, "ceilingSeconds": ARM_CEILING_SECONDS}

    try:
        completed = subprocess.run(
            argv,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            shell=False,
            check=False,
            timeout=ARM_CEILING_SECONDS,
        )
    except subprocess.TimeoutExpired as expired:
        record["outcome"] = "INCOMPLETE_BUDGET"
        record["exitCode"] = None
        record["stdout"] = (expired.stdout or b"").decode("utf-8", "replace")
        record["stderr"] = (expired.stderr or b"").decode("utf-8", "replace")
        _write_log(log_dir, arm, record)
        return record
    except OSError as error:
        record["outcome"] = "UNKNOWN"
        record["exitCode"] = None
        record["stderr"] = str(error)
        _write_log(log_dir, arm, record)
        return record

    record["exitCode"] = completed.returncode
    record["stdout"] = completed.stdout.decode("utf-8", "replace")
    record["stderr"] = completed.stderr.decode("utf-8", "replace")
    if completed.returncode == 0:
        record["outcome"] = "COMPLETED"
    elif completed.returncode == 10:
        record["outcome"] = "BEFORE_UNQUALIFIED"
    elif completed.returncode == 20:
        record["outcome"] = "TECHNICAL_FAILURE"
    else:
        record["outcome"] = "UNKNOWN"
    _write_log(log_dir, arm, record)
    return record


def _write_log(log_dir, arm, record):
    os.makedirs(log_dir, exist_ok=True)
    path = os.path.join(log_dir, "arm-%s.json" % arm)
    with open(path, "w", encoding="utf-8") as handle:
        json.dump(record, handle, ensure_ascii=False, indent=2)


def main():
    parser = argparse.ArgumentParser(description="Последовательный запуск рук опыта HNQ01")
    parser.add_argument("--work", required=True)
    parser.add_argument("--results", required=True)
    parser.add_argument("--run-id", required=True)
    args = parser.parse_args()

    work = os.path.abspath(args.work)
    results = os.path.abspath(args.results)
    run_id = args.run_id
    log_dir = os.path.join(os.path.dirname(work), "logs")

    if not os.environ.get("HNQ_OWNER_NONCE"):
        sys.stderr.write("HNQ01_RUN_REFUSED: переменная HNQ_OWNER_NONCE не унаследована.\n")
        return 2

    summary = {"runId": run_id, "arms": []}

    arm_a = run_arm("A", work, results, run_id, log_dir)
    summary["arms"].append(arm_a)
    status_a = read_status(os.path.join(results, "A"))

    issue_b = arm_a["outcome"] == "COMPLETED" and status_a is not None \
        and status_a.get("execution_status") == "COMPLETED"

    if issue_b:
        arm_b = run_arm("B", work, results, run_id, log_dir)
        summary["arms"].append(arm_b)
    else:
        summary["armBNotIssued"] = (
            "Рука B не выдана: рука A завершилась с исходом %s%s."
            % (arm_a["outcome"],
               "" if status_a is None else " и состоянием " + str(status_a.get("execution_status")))
        )

    with open(os.path.join(log_dir, "run-summary.json"), "w", encoding="utf-8") as handle:
        json.dump(summary, handle, ensure_ascii=False, indent=2)

    sys.stdout.write("HNQ01_RUN_DONE arms=%d %s\n"
                     % (len(summary["arms"]), " ".join(a["arm"] + ":" + a["outcome"] for a in summary["arms"])))
    return 0 if all(a["outcome"] == "COMPLETED" for a in summary["arms"]) else 3


if __name__ == "__main__":
    sys.exit(main())
