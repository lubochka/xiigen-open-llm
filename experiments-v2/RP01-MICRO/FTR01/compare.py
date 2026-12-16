#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Comparison of the two arms of the repeat of experiment 02.

Checks exactly that without which a resource conclusion has no force:
the shared trained start, byte equality of the course of training in the measured window,
the preservation of the learned answer and the separate cost.
Trains and starts nothing: it only reads two ready readings.
"""

import json
import os
import sys


def load(path):
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def panel(rows):
    """A short summary of the panel: how many are correct, and what the surprise and the rank are."""
    return {
        "exact": sum(1 for r in rows if r["Exact"]),
        "denominator": len(rows),
        "predicted": [r["PredictedTokenId"] for r in rows],
        "gold": [r["GoldTokenId"] for r in rows],
        "mean_nll": sum(r["TargetNll"] for r in rows) / len(rows),
        "mean_gold_rank": sum(r["GoldRank"] for r in rows) / len(rows),
    }


def logits_equal(left, right):
    """Bitwise equality of all recorded logits of the two panels."""
    if len(left) != len(right):
        return False
    for a, b in zip(left, right):
        if a["LastLogits"] != b["LastLogits"]:
            return False
    return True


def main():
    a_path, b_path, out_path = sys.argv[1], sys.argv[2], sys.argv[3]
    a, b = load(a_path), load(b_path)

    same_start = {
        "acquisition_updates": a["acquisition"]["updates_used"] == b["acquisition"]["updates_used"],
        "acquisition_qualified_at": a["acquisition"]["qualified_at_update"] == b["acquisition"]["qualified_at_update"],
        "acquisition_loss_sequence": a["acquisition"]["loss_sequence_sha256"] == b["acquisition"]["loss_sequence_sha256"],
        "trained_start_weights": a["trained_start"]["trainable_sha256"] == b["trained_start"]["trainable_sha256"],
        "trained_start_optimizer": a["trained_start"]["optimizer_sha256"] == b["trained_start"]["optimizer_sha256"],
        "trained_start_train_logits": logits_equal(a["trained_start"]["train"], b["trained_start"]["train"]),
        "trained_start_exam_logits": logits_equal(a["trained_start"]["exam"], b["trained_start"]["exam"]),
    }

    same_trajectory = {
        "measured_losses": a["measured_window"]["losses"] == b["measured_window"]["losses"],
        "final_weights": a["after_measured_window"]["trainable_sha256"] == b["after_measured_window"]["trainable_sha256"],
        "final_optimizer": a["after_measured_window"]["optimizer_sha256"] == b["after_measured_window"]["optimizer_sha256"],
        "final_train_logits": logits_equal(a["after_measured_window"]["train"], b["after_measured_window"]["train"]),
        "final_exam_logits": logits_equal(a["after_measured_window"]["exam"], b["after_measured_window"]["exam"]),
        "frozen_unchanged_a": a["frozen_state_unchanged"],
        "frozen_unchanged_b": b["frozen_state_unchanged"],
        "parameter_write_a": a["actual_parameter_write"],
        "parameter_write_b": b["actual_parameter_write"],
    }

    learning = {
        "cold_train": panel(a["cold_before_acquisition"]["train"]),
        "cold_exam": panel(a["cold_before_acquisition"]["exam"]),
        "trained_start_train": panel(a["trained_start"]["train"]),
        "trained_start_exam": panel(a["trained_start"]["exam"]),
        "after_train_a": panel(a["after_measured_window"]["train"]),
        "after_train_b": panel(b["after_measured_window"]["train"]),
        "after_exam_a": panel(a["after_measured_window"]["exam"]),
        "after_exam_b": panel(b["after_measured_window"]["exam"]),
        "qualified": a["acquisition"]["qualified"],
        "qualified_at_update": a["acquisition"]["qualified_at_update"],
        "acquisition_updates_used": a["acquisition"]["updates_used"],
    }

    cost_a = a["measured_window"]["train_cost"]
    cost_b = b["measured_window"]["train_cost"]
    mech_a = a["measured_window"]["mechanism"]
    mech_b = b["measured_window"]["mechanism"]
    alloc_a, alloc_b = cost_a["allocated_bytes"], cost_b["allocated_bytes"]

    cost = {
        "allocated_bytes_a": alloc_a,
        "allocated_bytes_b": alloc_b,
        "allocated_bytes_delta": alloc_b - alloc_a,
        "allocated_percent_change": (alloc_b - alloc_a) * 100.0 / alloc_a if alloc_a else None,
        "elapsed_ms_a": cost_a["elapsed_ms"],
        "elapsed_ms_b": cost_b["elapsed_ms"],
        "process_cpu_ms_a": cost_a["process_cpu_ms"],
        "process_cpu_ms_b": cost_b["process_cpu_ms"],
        "gc_collections_a": cost_a["gc_collections"],
        "gc_collections_b": cost_b["gc_collections"],
        "peak_working_set_a": a["process_peak_working_set_bytes"],
        "peak_working_set_b": b["process_peak_working_set_bytes"],
        "cache_hits_a": mech_a["train_cache_hits"],
        "cache_misses_a": mech_a["train_cache_misses"],
        "cache_hits_b": mech_b["train_cache_hits"],
        "cache_misses_b": mech_b["train_cache_misses"],
        "retained_cache_bytes_a": mech_a["retained_cache_float_payload_bytes"],
        "retained_cache_bytes_b": mech_b["retained_cache_float_payload_bytes"],
    }

    # Retention: the learned answer must survive the measured window.
    retention = {
        "train_exact_at_start": learning["trained_start_train"]["exact"],
        "train_exact_after_a": learning["after_train_a"]["exact"],
        "train_exact_after_b": learning["after_train_b"]["exact"],
        "retained_a": learning["after_train_a"]["exact"] >= learning["trained_start_train"]["exact"],
        "retained_b": learning["after_train_b"]["exact"] >= learning["trained_start_train"]["exact"],
    }

    # The strict condition of the resource conclusion: the start is shared, the course is the same, training took place.
    equal_arms = all(same_start.values()) and all(same_trajectory.values())
    nonzero_learning = learning["trained_start_train"]["exact"] > learning["cold_train"]["exact"]
    cache_worked = cost["cache_misses_b"] > 0 and cost["cache_hits_b"] > 0 \
        and cost["cache_misses_a"] == 0 and cost["cache_hits_a"] == 0

    verdict = {
        "id": "NEURAL-FROZEN-TRANSPOSE-RETRAINED-01",
        "retry_of": "NEURAL-FROZEN-TRANSPOSE-01",
        "same_trained_start": same_start,
        "same_training_trajectory": same_trajectory,
        "learning": learning,
        "retention": retention,
        "cost": cost,
        "arms_are_equal_except_the_factor": equal_arms,
        "learning_actually_happened_before_the_window": nonzero_learning,
        "cache_mechanism_observed": cache_worked,
        "resource_conclusion_is_valid": bool(equal_arms and nonzero_learning and cache_worked),
    }

    with open(out_path, "x", encoding="utf-8", newline="\n") as handle:
        json.dump(verdict, handle, ensure_ascii=False, indent=2)
        handle.write("\n")

    print("FTR01_COMPARE_DONE equal_arms=%s learned=%s cache=%s valid=%s alloc_a=%d alloc_b=%d" % (
        equal_arms, nonzero_learning, cache_worked,
        verdict["resource_conclusion_is_valid"], alloc_a, alloc_b))
    return 0


if __name__ == "__main__":
    sys.exit(main())
