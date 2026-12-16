"""Assembling the results of experiment IDENTITY-TRAIN-INDEX-01 after both arms.

The script runs neither product code nor a model. It collects ninety-six
saved answers, compares the trainable state and the cost of the two arms, and then
hands only the already recorded answers to the frozen evaluation. The reference is opened
exclusively by the evaluator and only after both processes have finished.
"""

import hashlib
import json
import os
import shutil
import subprocess
import sys

HOST = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/IDX01"
WORK = HOST + "/a001"
RESULTS = WORK + "/results"
INPUTS = WORK + "/inputs"
NODE = "C:/Program Files/nodejs/node.exe"


def write_text(path, text):
    """Writes text in UTF-8 without a BOM with Unix line endings."""
    with open(path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(text)


def write_json(path, value):
    """Writes json in the same way as the other evidence of the experiment."""
    write_text(path, json.dumps(value, ensure_ascii=False, indent=2) + "\n")


def read_json(path):
    """Reads a json piece of evidence."""
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def sha256(path):
    """Returns the fingerprint of a file in lower case."""
    with open(path, "rb") as handle:
        return hashlib.sha256(handle.read()).hexdigest()


def fail(code, detail):
    """Saves the exact reason of a refusal and stops the assembly."""
    write_json(RESULTS + "/compare-failure.json", {"code": code, "detail": detail})
    print(code + ": " + detail, file=sys.stderr)
    return 1


def main():
    """Assembles the result only when both arms have finished successfully."""
    receipts = {}
    for phase in ("W", "A", "B"):
        path = RESULTS + "/" + phase + "/receipt.json"
        if not os.path.exists(path):
            return fail("PHASE_INCOMPLETE", "Missing receipt: " + path)
        receipt = read_json(path)
        if receipt.get("status") != "COMPLETED":
            return fail("PHASE_INCOMPLETE", "%s status=%s" % (phase, receipt.get("status")))
        receipts[phase] = receipt

    # The raw answers are collected from exactly two arms and are recounted.
    rows = []
    for arm in ("A", "B"):
        path = RESULTS + "/" + arm + "/raw-" + arm + ".json"
        if not os.path.exists(path):
            return fail("RAW_MISSING", "Missing raw outputs: " + path)
        rows.extend(read_json(path))
    if len(rows) != 96:
        return fail("RAW_COUNT_MISMATCH", "Expected 96 rows, assembled %d" % len(rows))
    write_json(RESULTS + "/raw-outputs.json", rows)

    # The evaluator reads the panel and the reference from the results root.
    for name in ("eval-inputs.json", "panel-gold.json"):
        shutil.copyfile(INPUTS + "/" + name, RESULTS + "/" + name)

    # Comparison of the arms: the trainable state, the quality of the answers and the observed cost.
    arm_a, arm_b = receipts["A"]["detail"], receipts["B"]["detail"]
    states_a = {state["label"]: state for state in arm_a["states"]}
    states_b = {state["label"]: state for state in arm_b["states"]}
    labels = ["restored", "after_before_eval", "after_train", "after_after_eval"]
    by_key = {(row["arm"], row["phase"], row["id"]): row for row in rows}
    answers_equal = all(
        by_key[("A", phase, case)]["actual"] == by_key[("B", phase, case)]["actual"]
        for phase in ("before", "after")
        for case in {row["id"] for row in rows})

    comparison = {
        "experiment": "IDENTITY-TRAIN-INDEX-01",
        "attempt": "a001",
        "order": "W -> A -> B; порядок фиксирован, поэтому разность стоимости — наблюдение, не доказанная причина.",
        "warm": {
            "trainCalls": receipts["W"]["detail"]["trainCalls"],
            "rowUpdates": receipts["W"]["detail"]["warmRowUpdates"],
            "stateAfterWarm": receipts["W"]["detail"]["stateAfterWarm"],
            "matchesExpected": receipts["W"]["detail"]["matchesExpected"],
            "cost": receipts["W"]["detail"]["cost"],
            "note": "Прогрев считается отдельно и не входит в сравнение плеч.",
        },
        "learnedStateEquality": {
            "perLabel": [
                {
                    "label": label,
                    "canonicalEqual": states_a[label]["canonicalSha256"] == states_b[label]["canonicalSha256"],
                    "memoryEqual": states_a[label]["memorySha256"] == states_b[label]["memorySha256"],
                    "frozenOtherEqual": states_a[label]["frozenOtherSha256"] == states_b[label]["frozenOtherSha256"],
                    "countsEqual": states_a[label]["counts"] == states_b[label]["counts"],
                }
                for label in labels
            ],
            "allCanonicalEqual": all(
                states_a[label]["canonicalSha256"] == states_b[label]["canonicalSha256"] for label in labels),
        },
        "learningEvidence": {
            arm: {
                "memoryChangedByTraining": detail["memoryChangedByTraining"],
                "memoryUnchangedByBeforeEval": detail["memoryUnchangedByBeforeEval"],
                "memoryUnchangedByAfterEval": detail["memoryUnchangedByAfterEval"],
                "frozenOthersUnchanged": detail["frozenOthersUnchanged"],
                "promotedExactlyExecutorEnRu": detail["promotedExactlyExecutorEnRu"],
                "matchesExpectedAfterTraining": detail["matchesExpectedAfterTraining"],
                "countsAfterTraining": states["after_train"]["counts"],
            }
            for arm, detail, states in (("A", arm_a, states_a), ("B", arm_b, states_b))
        },
        "answersIdentical": answers_equal,
        "cost": {
            "restore": {"A": arm_a["restoreCost"], "B": arm_b["restoreCost"]},
            "train": {"A": arm_a["trainCost"], "B": arm_b["trainCost"]},
            "phase": {
                arm: {
                    "wallMs": receipts[arm]["phaseWallMs"],
                    "processCpuMs": receipts[arm]["phaseProcessCpuMs"],
                    "peakWorkingSetBytes": receipts[arm]["peakWorkingSetBytes"],
                    "processAllocatedBytesTotal": receipts[arm]["processAllocatedBytesTotal"],
                }
                for arm in ("A", "B")
            },
            "peakNote": "Пики рабочего набора принадлежат разным процессам и не складываются.",
        },
        "budgetObserved": {
            "trainCalls": (receipts["W"]["detail"]["trainCalls"]
                           + arm_a["trainCalls"] + arm_b["trainCalls"]),
            "rowUpdates": (receipts["W"]["detail"]["warmRowUpdates"]
                           + arm_a["rowUpdates"] + arm_b["rowUpdates"]),
            "flowCalls": arm_a["flowCalls"] + arm_b["flowCalls"],
            "restores": arm_a["restores"] + arm_b["restores"],
            "warmCheckpointSaves": receipts["W"]["detail"]["checkpointSaves"],
            "generate": 0,
            "retries": 0,
        },
        "budgetAssigned": {
            "trainCalls": 130, "rowUpdates": 520, "flowCalls": 96,
            "restores": 2, "warmCheckpointSaves": 1, "generate": 0, "retries": 0,
        },
    }
    comparison["budgetWithinAssigned"] = (
        comparison["budgetObserved"] == comparison["budgetAssigned"])
    write_json(RESULTS + "/comparison.json", comparison)

    # The completion sign is created only after both processes have succeeded.
    write_json(RESULTS + "/completion.json", {
        "status": "EXECUTED_NATIVE_MEMORY_AND_ORDINARY_FLOW",
        "experiment": "IDENTITY-TRAIN-INDEX-01",
        "ordinaryOutputs": len(rows),
        "trainCalls": comparison["budgetObserved"]["trainCalls"],
        "neuralUpdates": 0,
        "scoring": "Отдельная оценка после ответов; эталон не читается продуктовым кодом.",
    })

    # The evaluator is transferred with two and only two replacements of the list of arms.
    with open(INPUTS + "/score.cjs", "r", encoding="utf-8", newline="") as handle:
        scorer = handle.read()
    if scorer.count("['A','B','C']") != 2:
        return fail("SCORER_DRIFT",
                    "Expected two arm-list sites, found %d" % scorer.count("['A','B','C']"))
    write_text(RESULTS + "/score.cjs", scorer.replace("['A','B','C']", "['A','B']"))

    # Node is called with separate arguments and with its own time limit.
    if not os.path.exists(NODE):
        return fail("NODE_MISSING", "Scorer runtime absent: " + NODE)
    scored = subprocess.run([NODE, RESULTS + "/score.cjs"],
                            capture_output=True, text=True, encoding="utf-8", timeout=30)
    write_json(RESULTS + "/scoring-receipt.json", {
        "command": [NODE, RESULTS + "/score.cjs"],
        "exitCode": scored.returncode,
        "stdoutBytes": len(scored.stdout or ""),
        "stderr": (scored.stderr or "").replace("\r\n", "\n"),
        "scorerSha256": sha256(RESULTS + "/score.cjs"),
        "replacements": 2,
    })
    if scored.returncode != 0:
        return fail("SCORER_FAILED", (scored.stderr or "").strip()[:2000])

    for name in ("scores.json", "score-summary.json"):
        if not os.path.exists(RESULTS + "/" + name):
            return fail("SCORER_OUTPUT_MISSING", name)

    print("IDX01 compare completed: 96 rows, budget within assigned = %s."
          % comparison["budgetWithinAssigned"])
    return 0


if __name__ == "__main__":
    sys.exit(main())
