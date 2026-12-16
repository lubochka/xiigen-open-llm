#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Comparison of the two arms of experiment 60.

Checks that without which a conclusion about the cost has no force: whether the trained
start was confirmed, whether the arms matched byte for byte in training, and what the difference in cost is.
Trains nothing: it only reads two ready readings.
"""

import json
import sys


def load(path):
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def main():
    a_path, b_path, out_path = sys.argv[1], sys.argv[2], sys.argv[3]
    a, b = load(a_path), load(b_path)

    # Training must match entirely: the start, all losses, the final state, the panels.
    same = {
        "start_state": a["start_state_sha256"] == b["start_state_sha256"],
        "after_state": a["after_state_sha256"] == b["after_state_sha256"],
        "step_records": a["step_records"] == b["step_records"],
        "before_panel": a["before_panel"] == b["before_panel"],
        "after_panel": a["after_panel"] == b["after_panel"],
        "optimizer_step": a["optimizer_step_last"] == b["optimizer_step_last"],
        "measured_updates": a["measured_updates"] == b["measured_updates"],
        "state_changed_a": a["state_changed"],
        "state_changed_b": b["state_changed"],
    }

    # Confirmation of the trained start: how many characters of the correct answer it gives.
    start_correct = a["before_panel"]["correct_tokens_total"]
    end_correct = a["after_panel"]["correct_tokens_total"]
    qualified = start_correct > 0

    ca, cb = a["cost"], b["cost"]
    alloc_a, alloc_b = ca["allocated_bytes"], cb["allocated_bytes"]
    cost = {
        "allocated_bytes_a": alloc_a,
        "allocated_bytes_b": alloc_b,
        "allocated_bytes_delta": alloc_b - alloc_a,
        "allocated_percent_change": (alloc_b - alloc_a) * 100.0 / alloc_a if alloc_a else None,
        "elapsed_ms_a": ca["elapsed_ms"],
        "elapsed_ms_b": cb["elapsed_ms"],
        "process_cpu_ms_a": ca["process_cpu_ms"],
        "process_cpu_ms_b": cb["process_cpu_ms"],
        "gc_collections_a": ca["gc_collections"],
        "gc_collections_b": cb["gc_collections"],
        "peak_working_set_a": ca["process_peak_working_set_bytes"],
        "peak_working_set_b": cb["process_peak_working_set_bytes"],
    }

    verdict = {
        "id": "FROZEN-BASE-CHECK-ORDER-CONTROL-01",
        "measures": "цена проверки замороженной базы внутри шага обучения предпочтений",
        "qualified_start_confirmed": qualified,
        "start_correct_tokens": start_correct,
        "after_correct_tokens": end_correct,
        "retained": end_correct >= start_correct,
        "arms_identical_except_cost": all(
            v for k, v in same.items() if not k.startswith("state_changed")),
        "identity_checks": same,
        "cost": cost,
        "cost_conclusion_is_valid": bool(
            qualified
            and all(v for k, v in same.items() if not k.startswith("state_changed"))
            and same["state_changed_a"] and same["state_changed_b"]),
    }

    with open(out_path, "x", encoding="utf-8", newline="\n") as handle:
        json.dump(verdict, handle, ensure_ascii=False, indent=2)
        handle.write(chr(10))

    print("FBQ02_COMPARE_DONE qualified=%s identical=%s alloc_a=%d alloc_b=%d valid=%s" % (
        qualified, verdict["arms_identical_except_cost"], alloc_a, alloc_b,
        verdict["cost_conclusion_is_valid"]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
