"""Bringing the results of the two arms of experiment FROZEN-BROADCAST-MAP-01 into one comparison file.

The script computes nothing with a model and trains nothing: it only reads the already
saved raw files of the arms and puts them into one table. Therefore it does not
spend the budget of calls and is executed after both arms.
"""
import json
import pathlib
import sys

STUDY = pathlib.Path(r"C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBM1/results")


def read(path: pathlib.Path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def panel_content(score: dict) -> dict:
    """Only the training content of the panel.

    The time and the allocated bytes of the panel reading itself are its cost, not a reading
    of training: they differ in every launch and are not part of the comparison of the states.
    """
    cost_fields = {"ReadoutElapsedMs", "ReadoutAllocatedBytes"}
    return {key: value for key, value in score.items() if key not in cost_fields}


def main() -> int:
    arms = {}
    for arm in ("A", "B"):
        metrics_path = STUDY / arm / "metrics.json"
        if not metrics_path.exists():
            print(f"ARM_{arm}_METRICS_MISSING: {metrics_path}")
            return 2
        arms[arm] = {
            "metrics": read(metrics_path),
            "before": read(STUDY / arm / "state.before.json"),
            "after": read(STUDY / arm / "state.after.json"),
        }

    out = {"experiment": "FROZEN-BROADCAST-MAP-01", "attempt": "0001", "arms": {}}

    for arm, data in arms.items():
        metrics = data["metrics"]
        step = metrics["steps"][0]
        diag = metrics["diagTrain"]
        out["arms"][arm] = {
            "startWeightsSha256": metrics["sharedStart"]["startWeightsSha256"],
            "finalAdapterValuesSha256": metrics["finalWeights"]["adapterValuesSha256"],
            "finalWeightsFileSha256": metrics["finalWeights"]["sha256"],
            "weightDelta": step["weightDelta"],
            "stepMetrics": step["metrics"],
            "optimizerStep": metrics["finalOptimizerStep"],
            "cost": {
                "stepWallMs": step["wallMs"],
                "stepCpuMs": step["cpuMs"],
                "stepAllocatedBytes": step["allocatedBytes"],
                "trainingWallMs": metrics["costs"]["trainingWallMs"],
                "trainingCpuMs": metrics["costs"]["trainingCpuMs"],
                "trainingAllocatedBytes": metrics["costs"]["trainingAllocatedBytes"],
                "retainedHeapBeforeStepBytes": metrics["costs"]["retainedHeapBeforeStepBytes"],
                "retainedHeapAfterStepBytes": metrics["costs"]["retainedHeapAfterStepBytes"],
                "retainedHeapAfterFullCollectBytes": metrics["costs"]["retainedHeapAfterFullCollectBytes"],
                "peakWorkingSetBytes": metrics["costs"]["peakWorkingSetBytes"],
                "gcCollections": metrics["costs"]["gcCollections"],
            },
            "segments": step["timing"],
            "frozenBroadcast": metrics["frozenBroadcast"],
            "diagTrainBefore": diag["before"][0]["score"],
            "diagTrainAfter": diag["after"][0]["score"],
            "budgetActual": metrics["budgetActual"],
        }

    a, b = out["arms"]["A"], out["arms"]["B"]

    # Equality of the states: one and the same start, one and the same training result.
    out["equivalence"] = {
        "sameStartWeights": a["startWeightsSha256"] == b["startWeightsSha256"],
        "sameFinalAdapterValues": a["finalAdapterValuesSha256"] == b["finalAdapterValuesSha256"],
        "sameFinalWeightsFile": a["finalWeightsFileSha256"] == b["finalWeightsFileSha256"],
        "sameStepLoss": a["stepMetrics"].get("Loss") == b["stepMetrics"].get("Loss"),
        "sameStepMargin": a["stepMetrics"].get("RewardMargin") == b["stepMetrics"].get("RewardMargin"),
        "sameWeightDeltaL2": a["weightDelta"]["l2"] == b["weightDelta"]["l2"],
        "sameDiagTrainAfter": panel_content(a["diagTrainAfter"]) == panel_content(b["diagTrainAfter"]),
        "sameDiagTrainBefore": panel_content(a["diagTrainBefore"]) == panel_content(b["diagTrainBefore"]),
        "sameBroadcastCalls": a["frozenBroadcast"]["stepCalls"] == b["frozenBroadcast"]["stepCalls"],
        "sameFrozenCalls": a["frozenBroadcast"]["stepFrozenCalls"] == b["frozenBroadcast"]["stepFrozenCalls"],
        "sameFrozenElements": a["frozenBroadcast"]["stepFrozenElements"] == b["frozenBroadcast"]["stepFrozenElements"],
    }
    out["equivalence"]["allEqual"] = all(out["equivalence"].values())

    # Differences in the cost of one and the same transition: B minus A.
    out["delta_b_minus_a"] = {
        "stepAllocatedBytes": b["cost"]["stepAllocatedBytes"] - a["cost"]["stepAllocatedBytes"],
        "trainingAllocatedBytes": b["cost"]["trainingAllocatedBytes"] - a["cost"]["trainingAllocatedBytes"],
        "stepWallMs": b["cost"]["stepWallMs"] - a["cost"]["stepWallMs"],
        "stepCpuMs": b["cost"]["stepCpuMs"] - a["cost"]["stepCpuMs"],
        "retainedHeapAfterStepBytes": b["cost"]["retainedHeapAfterStepBytes"] - a["cost"]["retainedHeapAfterStepBytes"],
        "retainedHeapAfterFullCollectBytes": b["cost"]["retainedHeapAfterFullCollectBytes"] - a["cost"]["retainedHeapAfterFullCollectBytes"],
        "peakWorkingSetBytes": b["cost"]["peakWorkingSetBytes"] - a["cost"]["peakWorkingSetBytes"],
        "gcGen0": b["cost"]["gcCollections"]["gen0"] - a["cost"]["gcCollections"]["gen0"],
        "gcGen1": b["cost"]["gcCollections"]["gen1"] - a["cost"]["gcCollections"]["gen1"],
        "gcGen2": b["cost"]["gcCollections"]["gen2"] - a["cost"]["gcCollections"]["gen2"],
    }

    calculated = a["frozenBroadcast"]["stepPayloadBytesCalculated"]
    measured = -out["delta_b_minus_a"]["stepAllocatedBytes"]
    out["payload"] = {
        "calculatedRemovedBytes": calculated,
        "measuredSavedBytesInStep": measured,
        "measuredMinusCalculated": measured - calculated,
        "note": "Расчёт — сумма 4 байта на элемент результата по достигнутым вызовам с обеими "
                "замороженными сторонами; измерение — разница выделенных байт одного и того же "
                "перехода. Это разные величины.",
    }

    (STUDY / "comparison.json").write_text(
        json.dumps(out, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("COMPARISON_WRITTEN", STUDY / "comparison.json")
    print("allEqual =", out["equivalence"]["allEqual"],
          "| calculated =", calculated, "| measured =", measured)
    return 0


if __name__ == "__main__":
    sys.exit(main())
