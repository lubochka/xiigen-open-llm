"""Putting the two arms of the experiment "an apostrophe in parsing" together into one comparison file.

The script does not call a single native unit and teaches nothing. It only reads the raw files
of the arms already saved and puts them into one table of four columns:
the answer before the training and after the training for arm A and for arm B.
"""
import json
import pathlib
import sys

RESULT = pathlib.Path(
    r"C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/QVA01/results/a01")
GOLD = pathlib.Path(
    r"C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/QVA01/src/gold.json")

EXAM_IDS = ["Q1", "Q2", "Q3", "Q4", "Q5", "Q6", "Q7", "Q8"]


def read(path: pathlib.Path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def marker_terms(state: dict) -> dict:
    """Assemble the map "source feature -> learned terms" from the state of the unit."""
    return {entry["Key"]: entry["Values"] for entry in state["RequiredTermsBySourceMarker"]}


def main() -> int:
    gold = read(GOLD)["expectedPass"]
    arms = {}
    for arm in ("A", "B"):
        arm_dir = RESULT / arm
        missing = [name for name in
                   ("before-outputs.json", "after-outputs.json", "before-state.json",
                    "after-state.json", "train-cost.json", "score.json", "exam-inputs.json",
                    "generated-rows.json", "train-selected.json")
                   if not (arm_dir / name).exists()]
        if missing:
            print(f"ARM_{arm}_INCOMPLETE", missing)
            return 2
        arms[arm] = {
            "before": read(arm_dir / "before-outputs.json"),
            "after": read(arm_dir / "after-outputs.json"),
            "beforeState": read(arm_dir / "before-state.json")["state"],
            "afterState": read(arm_dir / "after-state.json")["state"],
            "cost": read(arm_dir / "train-cost.json"),
            "score": read(arm_dir / "score.json"),
            "examInputs": read(arm_dir / "exam-inputs.json"),
            "generated": read(arm_dir / "generated-rows.json"),
            "selected": read(arm_dir / "train-selected.json"),
        }

    out = {"experiment": "VT-APOSTROPHE-01", "attempt": "a01", "gold": gold}

    # The sameness of the input: both arms must be checked on the same eight rows.
    out["same_exam_input"] = (
        arms["A"]["examInputs"]["sha256"] == arms["B"]["examInputs"]["sha256"])
    out["exam_input_sha256"] = arms["A"]["examInputs"]["sha256"]
    out["same_generated_row_ids"] = (
        [row["ExampleId"] for row in arms["A"]["generated"]["rows"]]
        == [row["ExampleId"] for row in arms["B"]["generated"]["rows"]])
    out["same_selected_row_ids"] = (
        arms["A"]["selected"]["order"] == arms["B"]["selected"]["order"])

    # Four answer columns for every check row plus the remarks noticed.
    rows = []
    for exam_id in EXAM_IDS:
        row = {"id": exam_id, "expectedPass": gold[exam_id]}
        for arm in ("A", "B"):
            for stage in ("before", "after"):
                record = next(item for item in arms[arm][stage]["rows"] if item["Id"] == exam_id)
                row[f"{arm}_{stage}_pass"] = record["Pass"]
                row[f"{arm}_{stage}_score"] = record["Score"]
                row[f"{arm}_{stage}_issues"] = record["Issues"]
                if "source" not in row:
                    row["source"] = record["Source"]
                    row["candidate"] = record["Candidate"]
                    row["sourceMarker"] = record["SourceMarker"]
        rows.append(row)
    out["exam"] = rows

    # The readings of each arm before and after the training, as the arm itself counted them.
    out["metrics"] = {}
    for arm in ("A", "B"):
        score = arms[arm]["score"]
        cost = arms[arm]["cost"]
        out["metrics"][arm] = {
            "termFidelity": score["termFidelity"],
            "falseAccept": score["falseAccept"],
            "falseReject": score["falseReject"],
            "correctVerdicts": score["correctVerdicts"],
            "learnedTermsAfter": marker_terms(arms[arm]["afterState"]),
            "learnedTermsBefore": marker_terms(arms[arm]["beforeState"]),
            "trainEntered": cost["trainEntered"],
            "trainCompleted": cost["trainCompleted"],
            "trainFailed": cost["trainFailed"],
            "trainWallMs": cost["trainWallMs"],
            "trainCpuMs": cost["trainCpuMs"],
            "trainAllocatedBytes": cost["trainAllocatedBytes"],
            "gcCollections": cost["gcCollections"],
            "afterStateBytes": cost["afterStateBytes"],
            "peakWorkingSetBytes": cost["peakWorkingSetBytes"],
        }

    # The difference between the arms is taken by the state after the training.
    a_metrics = out["metrics"]["A"]
    b_metrics = out["metrics"]["B"]
    out["delta_b_minus_a_after"] = {
        "termFidelity": b_metrics["termFidelity"]["after"] - a_metrics["termFidelity"]["after"],
        "falseAccept": b_metrics["falseAccept"]["after"] - a_metrics["falseAccept"]["after"],
        "falseReject": b_metrics["falseReject"]["after"] - a_metrics["falseReject"]["after"],
        "correctVerdicts": b_metrics["correctVerdicts"]["after"] - a_metrics["correctVerdicts"]["after"],
        "trainWallMs": b_metrics["trainWallMs"] - a_metrics["trainWallMs"],
        "trainCpuMs": b_metrics["trainCpuMs"] - a_metrics["trainCpuMs"],
        "trainAllocatedBytes": b_metrics["trainAllocatedBytes"] - a_metrics["trainAllocatedBytes"],
        "afterStateBytes": b_metrics["afterStateBytes"] - a_metrics["afterStateBytes"],
        "peakWorkingSetBytes": b_metrics["peakWorkingSetBytes"] - a_metrics["peakWorkingSetBytes"],
    }

    # The change of the unit's memory over the training: an empty memory before, the learned terms after.
    out["state_mutated"] = {
        arm: out["metrics"][arm]["learnedTermsBefore"] != out["metrics"][arm]["learnedTermsAfter"]
        for arm in ("A", "B")
    }

    # The rows where the arms answered differently after the training.
    out["rows_where_arms_differ_after"] = [
        row["id"] for row in rows if row["A_after_pass"] != row["B_after_pass"]]

    (RESULT / "comparison.json").write_text(
        json.dumps(out, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="")

    print("COMPARISON_WRITTEN", RESULT / "comparison.json")
    print("same_exam_input =", out["same_exam_input"])
    print("A after: terms", a_metrics["learnedTermsAfter"],
          "| correct", a_metrics["correctVerdicts"]["after"],
          "| falseAccept", a_metrics["falseAccept"]["after"],
          "| falseReject", a_metrics["falseReject"]["after"])
    print("B after: terms", b_metrics["learnedTermsAfter"],
          "| correct", b_metrics["correctVerdicts"]["after"],
          "| falseAccept", b_metrics["falseAccept"]["after"],
          "| falseReject", b_metrics["falseReject"]["after"])
    print("differ after:", out["rows_where_arms_differ_after"])
    return 0


if __name__ == "__main__":
    sys.exit(main())
