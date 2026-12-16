"""The comparer of experiment ATTN-CAUSAL-SCORES-01.

Reads only the already saved arrays of the two arms and of the shared start. Trains nothing,
makes not a single new run of the model. Writes R/comparison.json.
"""

import json
import sys
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")

ROWS = ["T1", "T2", "E1", "E2"]
TRAIN_ROWS = ["T1", "T2"]
EXAM_ROWS = ["E1", "E2"]


def load(path: Path):
    with path.open(encoding="utf-8") as handle:
        return json.load(handle)


def panel(result, state):
    """The readings of one state of an arm, laid out by row identifier."""
    return {entry["id"]: entry for entry in result[state]}


def panel_summary(rows):
    return {
        "exact_total": sum(1 for r in ROWS if rows[r]["exact"]),
        "exact_train": sum(1 for r in TRAIN_ROWS if rows[r]["exact"]),
        "exact_exam": sum(1 for r in EXAM_ROWS if rows[r]["exact"]),
        "nll": {r: rows[r]["nll"] for r in ROWS},
        "strict_gold_rank": {r: rows[r]["strict_gold_rank"] for r in ROWS},
        "tie_ordered_gold_rank": {r: rows[r]["tie_ordered_gold_rank"] for r in ROWS},
        "predicted_char": {r: rows[r]["predicted_char"] for r in ROWS},
        "exact_by_id": {r: rows[r]["exact"] for r in ROWS},
    }


def learning_delta(before, after, acquired_ids):
    """The change of training itself inside one arm: A1 minus A0 or B1 minus B0."""
    return {
        "exact_total": after["exact_total"] - before["exact_total"],
        "exact_train": after["exact_train"] - before["exact_train"],
        "exact_exam": after["exact_exam"] - before["exact_exam"],
        "nll": {r: after["nll"][r] - before["nll"][r] for r in ROWS},
        "strict_gold_rank": {
            r: after["strict_gold_rank"][r] - before["strict_gold_rank"][r] for r in ROWS
        },
        "tie_ordered_gold_rank": {
            r: after["tie_ordered_gold_rank"][r] - before["tie_ordered_gold_rank"][r] for r in ROWS
        },
        "gained_ids": [r for r in ROWS if after["exact_by_id"][r] and not before["exact_by_id"][r]],
        "lost_ids": [r for r in ROWS if before["exact_by_id"][r] and not after["exact_by_id"][r]],
        "retained_acquired_ids": [r for r in acquired_ids if after["exact_by_id"].get(r, False)],
        "lost_acquired_ids": [r for r in acquired_ids if not after["exact_by_id"].get(r, False)],
        "nll_direction_note": "отрицательная дельта NLL — улучшение; положительная — ухудшение",
        "rank_direction_note": "отрицательная дельта ранга — улучшение; положительная — ухудшение",
    }


def weights_by_key(digest):
    return {entry["key"]: entry["sha256"] for entry in digest["entries"]}


def optimizer_by_key(state):
    return {
        entry["key"]: (
            tuple(entry["dimensions"]),
            entry["first_moment_bits_base64"],
            entry["second_moment_bits_base64"],
        )
        for entry in state["entries"]
    }


def frozen_and_trainable(result):
    """Splitting the keys into trainable ones (there are four) and the remaining frozen ones."""
    trainable = set(result["restore"]["optimizer_keys"])
    loaded = weights_by_key(result["loaded_state_weights"])
    final = weights_by_key(result["final_state"]["weights"])
    frozen_unchanged = all(loaded[k] == final[k] for k in loaded if k not in trainable)
    trainable_changed = all(loaded[k] != final[k] for k in trainable)
    return {
        "trainable_keys": sorted(trainable),
        "frozen_key_count": len([k for k in loaded if k not in trainable]),
        "frozen_weights_unchanged": frozen_unchanged,
        "all_trainable_weights_changed": trainable_changed,
    }


def parity(a_result, b_result):
    """Bitwise equivalence of the two arms in the states before and after training."""
    checks = {}
    for state, label in (("before", "0"), ("after", "1")):
        a_rows, b_rows = panel(a_result, state), panel(b_result, state)
        checks[f"last_logits_equal_A{label}_B{label}"] = {
            r: a_rows[r]["last_position_logits_base64"] == b_rows[r]["last_position_logits_base64"]
            for r in ROWS
        }
        checks[f"all_logits_sha_equal_A{label}_B{label}"] = {
            r: a_rows[r]["all_positions_logits_sha256"] == b_rows[r]["all_positions_logits_sha256"]
            for r in ROWS
        }

    checks["model_state_equal_A0_B0"] = (
        a_result["loaded_state_weights"]["combined_sha256"]
        == b_result["loaded_state_weights"]["combined_sha256"]
    )
    checks["model_state_equal_A1_B1"] = (
        a_result["final_state"]["weights"]["combined_sha256"]
        == b_result["final_state"]["weights"]["combined_sha256"]
    )
    checks["online_loss_bits_equal"] = (
        a_result["online_loss_bits"] == b_result["online_loss_bits"]
    )
    checks["optimizer_step_equal"] = (
        a_result["final_state"]["optimizer_step"] == b_result["final_state"]["optimizer_step"]
    )
    checks["optimizer_moments_equal"] = (
        optimizer_by_key(a_result["final_state"]["optimizer_state"])
        == optimizer_by_key(b_result["final_state"]["optimizer_state"])
    )
    checks["random_state_match_both_arms"] = (
        a_result["restore"]["random_state_match"] and b_result["restore"]["random_state_match"]
    )
    checks["weights_match_shared_start_both_arms"] = (
        a_result["restore"]["weights_match_shared_start"]
        and b_result["restore"]["weights_match_shared_start"]
    )
    checks["all_values_finite_both_arms"] = (
        a_result["final_state"]["all_values_finite"] and b_result["final_state"]["all_values_finite"]
    )
    return checks


def flatten(value):
    """All the logical values of the nested structure of checks."""
    if isinstance(value, bool):
        yield value
    elif isinstance(value, dict):
        for item in value.values():
            yield from flatten(item)


def main() -> int:
    results = Path(sys.argv[1])
    preparation = load(results / "common" / "preparation.json")
    a_result = load(results / "A" / "result.json")
    b_result = load(results / "B" / "result.json")
    acquired = preparation["acquired_ids"]

    a0, a1 = panel_summary(panel(a_result, "before")), panel_summary(panel(a_result, "after"))
    b0, b1 = panel_summary(panel(b_result, "before")), panel_summary(panel(b_result, "after"))
    delta_a = learning_delta(a0, a1, acquired)
    delta_b = learning_delta(b0, b1, acquired)

    cost_a, cost_b = a_result["train_cost"], b_result["train_cost"]
    treatment = {
        "wall_ms": cost_b["wall_ms"] - cost_a["wall_ms"],
        "wall_ratio_B_over_A": (cost_b["wall_ms"] / cost_a["wall_ms"]) if cost_a["wall_ms"] else None,
        "allocated_bytes": cost_b["allocated_bytes_current_thread"]
        - cost_a["allocated_bytes_current_thread"],
        "process_cpu_ms": cost_b["process_cpu_ms"] - cost_a["process_cpu_ms"],
        "gc0": cost_b["gc0"] - cost_a["gc0"],
        "gc1": cost_b["gc1"] - cost_a["gc1"],
        "gc2": cost_b["gc2"] - cost_a["gc2"],
        "learning_delta_difference": {
            "exact_total": delta_b["exact_total"] - delta_a["exact_total"],
            "exact_train": delta_b["exact_train"] - delta_a["exact_train"],
            "exact_exam": delta_b["exact_exam"] - delta_a["exact_exam"],
            "nll": {r: delta_b["nll"][r] - delta_a["nll"][r] for r in ROWS},
            "strict_gold_rank": {
                r: delta_b["strict_gold_rank"][r] - delta_a["strict_gold_rank"][r] for r in ROWS
            },
        },
        "note": "отрицательная дельта времени, выделений и процессора — выигрыш плеча B",
    }

    counters_a = a_result["score_counters_train_window"]
    counters_b = b_result["score_counters_train_window"]
    expected = {
        "eligible_forward_calls_per_arm": 4,
        "sequence_length": 21,
        "dense_candidate_dots_per_arm": 4 * 4 * 21 * 21,
        "computed_dots_A": 4 * 4 * 21 * 21,
        "computed_dots_B": 4 * 4 * 21 * 22 // 2,
        "skipped_dots_B": 4 * 4 * 21 * 21 - 4 * 4 * 21 * 22 // 2,
    }
    counters_match = {
        "A_calls": counters_a["eligible_forward_calls"] == expected["eligible_forward_calls_per_arm"],
        "B_calls": counters_b["eligible_forward_calls"] == expected["eligible_forward_calls_per_arm"],
        "A_seq_len": counters_a["last_seq_len"] == expected["sequence_length"],
        "B_seq_len": counters_b["last_seq_len"] == expected["sequence_length"],
        "A_dense": counters_a["dense_candidate_dots"] == expected["dense_candidate_dots_per_arm"],
        "B_dense": counters_b["dense_candidate_dots"] == expected["dense_candidate_dots_per_arm"],
        "A_computed": counters_a["computed_dots"] == expected["computed_dots_A"],
        "B_computed": counters_b["computed_dots"] == expected["computed_dots_B"],
        "B_skipped": counters_b["skipped_dots"] == expected["skipped_dots_B"],
    }

    parity_checks = parity(a_result, b_result)
    parity_ok = all(flatten(parity_checks))

    comparison = {
        "card": "ATTN-CAUSAL-SCORES-01",
        "comparator": "compare.py: читает сохранённые массивы, учитель не вызывается",
        "shared_start": {
            "family": preparation["family"],
            "learning_qualified": preparation["learning_qualified"],
            "completed_updates": preparation["completed_updates"],
            "acquired_ids": acquired,
            "exact_by_id_W0": preparation["exact_by_id_W0"],
            "exact_by_id_S0": preparation["exact_by_id_S0"],
            "first_loss": preparation["losses"][0],
            "last_loss": preparation["losses"][-1],
        },
        "panels": {"A0": a0, "A1": a1, "B0": b0, "B1": b1},
        "learning_delta_A": delta_a,
        "learning_delta_B": delta_b,
        "train_cost": {"A": cost_a, "B": cost_b},
        "treatment_delta_B_minus_A": treatment,
        "score_counters": {"A": counters_a, "B": counters_b, "expected": expected, "match": counters_match},
        "parity": parity_checks,
        "numerical_parity": "OK" if parity_ok else "NUMERICAL_PARITY_FAILED",
        "weight_roles": {"A": frozen_and_trainable(a_result), "B": frozen_and_trainable(b_result)},
        "constant_label_baseline": {
            "always_plus_exact_total": 2,
            "always_minus_exact_total": 2,
            "note": "Постоянный ответ даёт 2 из 4 на этой панели: по одной строке каждого знака "
                    "в обучении и в экзамене. Любой результат 2 из 4 неотличим от постоянного ответа.",
        },
        "limitation": "Одна пара прогонов в фиксированном порядке A затем B на одной машине. "
                      "Это не доказательство устойчивого среднего ускорения и не отделение шума "
                      "и компиляции на лету от самого фактора.",
    }

    out = results / "comparison.json"
    out.write_text(json.dumps(comparison, ensure_ascii=False, indent=2), encoding="utf-8")

    print(f"comparison: parity={comparison['numerical_parity']}")
    print(f"  A: exact {a0['exact_total']}/4 -> {a1['exact_total']}/4; "
          f"wall {cost_a['wall_ms']:.3f} ms; alloc {cost_a['allocated_bytes_current_thread']} B; "
          f"computed dots {counters_a['computed_dots']}")
    print(f"  B: exact {b0['exact_total']}/4 -> {b1['exact_total']}/4; "
          f"wall {cost_b['wall_ms']:.3f} ms; alloc {cost_b['allocated_bytes_current_thread']} B; "
          f"computed dots {counters_b['computed_dots']}")
    print(f"  B-A: wall {treatment['wall_ms']:+.3f} ms; alloc {treatment['allocated_bytes']:+d} B; "
          f"cpu {treatment['process_cpu_ms']:+.3f} ms")
    print(f"  counters match: {all(counters_match.values())}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
