#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Summary of the ten runs of experiment 63.

Reads the readings of all the runs, checks that training matched byte for byte everywhere,
and brings together the time over the five repeats of each setting. Trains nothing.
"""

import glob
import json
import os
import sys


def load(path):
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def main():
    root, out_path = sys.argv[1], sys.argv[2]
    runs = []
    for path in sorted(glob.glob(os.path.join(root, "run-*", "arm-result.json"))):
        data = load(path)
        name = os.path.basename(os.path.dirname(path))
        runs.append({
            "run": name,
            "order": int(name.split("-")[1]),
            "setting": data["arm"],
            "updates": data["measured_updates"],
            "ms_per_update": data["cost"]["elapsed_ms"] / data["measured_updates"],
            "cpu_ms_per_update": data["cost"]["process_cpu_ms"] / data["measured_updates"],
            "allocated_bytes": data["cost"]["allocated_bytes"],
            "allocated_per_update": data["cost"]["allocated_bytes"] / data["measured_updates"],
            "peak_working_set": data["cost"]["process_peak_working_set_bytes"],
            "start_state_sha256": data["start_state_sha256"],
            "after_state_sha256": data["after_state_sha256"],
            "start_correct_tokens": data["before_panel"]["correct_tokens_total"],
            "after_correct_tokens": data["after_panel"]["correct_tokens_total"],
            "step_losses": [x["loss"] for x in data["step_records"]],
        })

    if len(runs) != 6:
        raise SystemExit("LFG01_EXPECTED_SIX_RUNS_GOT_%d" % len(runs))

    # Training must match in all ten runs: otherwise the comparison of the cost is dead.
    first = runs[0]
    learning_identical = all(
        r["start_state_sha256"] == first["start_state_sha256"]
        and r["after_state_sha256"] == first["after_state_sha256"]
        and r["step_losses"] == first["step_losses"]
        and r["start_correct_tokens"] == first["start_correct_tokens"]
        and r["after_correct_tokens"] == first["after_correct_tokens"]
        for r in runs)

    def summarise(key):
        out = {}
        for setting in ("A", "B"):
            values = sorted(r[key] for r in runs if r["setting"] == setting)
            middle = values[len(values) // 2]
            out[setting] = {
                "values": values,
                "min": values[0],
                "median": middle,
                "max": values[-1],
                "spread_percent": (values[-1] - values[0]) * 100.0 / values[0],
            }
        a, b = out["A"], out["B"]
        out["ranges_overlap"] = not (b["max"] < a["min"] or a["max"] < b["min"])
        out["median_change_percent"] = (b["median"] - a["median"]) * 100.0 / a["median"]
        return out

    allocated = summarise("allocated_per_update")
    wall = summarise("ms_per_update")
    cpu = summarise("cpu_ms_per_update")

    verdict = {
        "id": "INITIAL-GRADIENT-COPY-QUALIFIED-01",
        "runs": runs,
        "learning_identical_in_all_runs": learning_identical,
        "qualified_start_confirmed": first["start_correct_tokens"] > 0,
        "allocated_bytes_per_update": allocated,
        "magnitude_can_be_named_allocations": not allocated["ranges_overlap"],
        "wall_ms_per_update": wall,
        "cpu_ms_per_update": cpu,
        # The value may be named only when the ranges do not overlap.
        "magnitude_can_be_named_wall": not wall["ranges_overlap"],
        "magnitude_can_be_named_cpu": not cpu["ranges_overlap"],
        "conclusion_is_valid": bool(learning_identical and first["start_correct_tokens"] > 0),
    }

    with open(out_path, "x", encoding="utf-8", newline="\n") as handle:
        json.dump(verdict, handle, ensure_ascii=False, indent=2)
        handle.write(chr(10))

    print("LFG01_AGGREGATE_DONE identical=%s overlap_alloc=%s allocA=%.0f allocB=%.0f delta=%.0f" % (
        learning_identical, allocated["ranges_overlap"],
        allocated["A"]["median"], allocated["B"]["median"],
        allocated["B"]["median"] - allocated["A"]["median"]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
