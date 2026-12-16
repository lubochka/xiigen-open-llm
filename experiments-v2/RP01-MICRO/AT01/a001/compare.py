"""Comparison of the two arms of experiment ATTN-TRANSPOSE-STRIDES-01.

Reads only the raw receipts of the arms and writes the single file results/comparison.json.
It measures nothing anew, does not run the model and does not touch other files. All conclusions
are built on bitwise records already saved by the arms.
"""

import json
import os
import sys

ROOT = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/")
RESULTS = ROOT + "/results"
OUT = RESULTS + "/comparison.json"
EXPERIMENT = "ATTN-TRANSPOSE-STRIDES-01"


def load(path):
    """Reading the raw receipt of an arm without changes."""
    with open(path, encoding="utf-8-sig") as stream:
        return json.load(stream)


def panel_bits(readout):
    """The bitwise records of the logits of one diagnostic point in the declared order."""
    rows = list(readout["train_panel"]) + list(readout["exam_panel"])
    return [{"id": row["id"], "bits": row["last_logits_bits_base64"]} for row in rows]


def panel_answers(readout):
    """The human side of a point: prediction, accuracy, loss and the rank of the correct answer."""
    rows = list(readout["train_panel"]) + list(readout["exam_panel"])
    return [{"id": row["id"], "prompt": row["prompt"], "gold_token_id": row["gold_token_id"],
             "predicted_token_id": row["predicted_token_id"], "exact": row["exact"],
             "target_nll": row["target_nll"], "target_rank": row["target_rank"]} for row in rows]


def main():
    a_path = RESULTS + "/A/code-sign.json"
    b_path = RESULTS + "/B/code-sign.json"
    for path in (a_path, b_path):
        if not os.path.exists(path):
            print(f"MISSING_ARM_RESULT: {path}")
            return 2
    if os.path.exists(OUT):
        print(f"BLOCKED_PATH_EXISTS: {OUT} уже существует; сверка не перезаписывает результат")
        return 3

    a = load(a_path)
    b = load(b_path)

    if a["arm"] != "A" or b["arm"] != "B":
        print("ARM_LABEL_MISMATCH: квитанции не являются плечами A и B")
        return 4

    # The single factor must differ exactly as assigned by the card.
    factor = {
        "A_attention_transpose_offsets_enabled": a["mechanism"]["attention_transpose_offsets_enabled"],
        "B_attention_transpose_offsets_enabled": b["mechanism"]["attention_transpose_offsets_enabled"],
    }
    factor_as_assigned = (factor["A_attention_transpose_offsets_enabled"] is False
                          and factor["B_attention_transpose_offsets_enabled"] is True)

    # Bitwise equality of the trained state: losses, parameters, optimizer.
    losses_equal = a["training_losses"] == b["training_losses"]
    parameters_equal = ([(row["ordinal"], row["sha256"]) for row in a["parameters_final"]]
                        == [(row["ordinal"], row["sha256"]) for row in b["parameters_final"]])
    parameters_bits_equal = ([row["bits_base64"] for row in a["parameters_final"]]
                             == [row["bits_base64"] for row in b["parameters_final"]])
    optimizer_equal = (json.dumps(a["optimizer_final"], sort_keys=True)
                       == json.dumps(b["optimizer_final"], sort_keys=True))
    trainable_after_equal = a["trainable_after_sha256"] == b["trainable_after_sha256"]
    frozen_after_equal = a["frozen_after_sha256"] == b["frozen_after_sha256"]

    # Bitwise equality of all readings of both diagnostic points.
    before_bits_equal = panel_bits(a["before"]) == panel_bits(b["before"])
    after_bits_equal = panel_bits(a["after"]) == panel_bits(b["after"])

    identical_learning = all([losses_equal, parameters_equal, parameters_bits_equal,
                              optimizer_equal, trainable_after_equal, frozen_after_equal,
                              before_bits_equal, after_bits_equal])

    # Reachability of the studied case: the counters are computed by the same code in both arms.
    eligibility = {
        "training": {
            "A_calls": a["train_cost"]["eligible_transpose_calls"],
            "B_calls": b["train_cost"]["eligible_transpose_calls"],
            "A_elements": a["train_cost"]["eligible_transpose_elements"],
            "B_elements": b["train_cost"]["eligible_transpose_elements"],
        },
        "readout_before": {
            "A_calls": a["before"]["readout_cost"]["eligible_transpose_calls"],
            "B_calls": b["before"]["readout_cost"]["eligible_transpose_calls"],
            "A_elements": a["before"]["readout_cost"]["eligible_transpose_elements"],
            "B_elements": b["before"]["readout_cost"]["eligible_transpose_elements"],
        },
        "readout_after": {
            "A_calls": a["after"]["readout_cost"]["eligible_transpose_calls"],
            "B_calls": b["after"]["readout_cost"]["eligible_transpose_calls"],
            "A_elements": a["after"]["readout_cost"]["eligible_transpose_elements"],
            "B_elements": b["after"]["readout_cost"]["eligible_transpose_elements"],
        },
    }
    eligibility_matched = all(part["A_calls"] == part["B_calls"]
                              and part["A_elements"] == part["B_elements"]
                              for part in eligibility.values())
    factor_reachable = eligibility["training"]["A_calls"] > 0

    # The named axis of the experiment: memory allocations over four real training steps.
    allocated_a = a["train_cost"]["allocated_bytes"]
    allocated_b = b["train_cost"]["allocated_bytes"]
    allocated_delta = allocated_b - allocated_a
    allocated_percent = (allocated_delta / allocated_a * 100.0) if allocated_a else None

    costs = {
        "named_metric": "allocated_bytes during four real training updates",
        "training": {
            "allocated_bytes": {"A": allocated_a, "B": allocated_b,
                                "delta_B_minus_A": allocated_delta,
                                "percent_of_A": allocated_percent},
            "elapsed_ms": {"A": a["train_cost"]["elapsed_ms"], "B": b["train_cost"]["elapsed_ms"],
                           "delta_B_minus_A": b["train_cost"]["elapsed_ms"] - a["train_cost"]["elapsed_ms"]},
            "process_cpu_ms": {"A": a["train_cost"]["process_cpu_ms"], "B": b["train_cost"]["process_cpu_ms"],
                               "delta_B_minus_A": b["train_cost"]["process_cpu_ms"] - a["train_cost"]["process_cpu_ms"]},
            "gc_collections": {"A": a["train_cost"]["gc_collections"], "B": b["train_cost"]["gc_collections"]},
        },
        "readout_before": {
            "allocated_bytes": {"A": a["before"]["readout_cost"]["allocated_bytes"],
                                "B": b["before"]["readout_cost"]["allocated_bytes"],
                                "delta_B_minus_A": (b["before"]["readout_cost"]["allocated_bytes"]
                                                    - a["before"]["readout_cost"]["allocated_bytes"])},
            "note": "фактор выключен в обоих плечах на этой точке; разница здесь — только шум",
        },
        "readout_after": {
            "allocated_bytes": {"A": a["after"]["readout_cost"]["allocated_bytes"],
                                "B": b["after"]["readout_cost"]["allocated_bytes"],
                                "delta_B_minus_A": (b["after"]["readout_cost"]["allocated_bytes"]
                                                    - a["after"]["readout_cost"]["allocated_bytes"])},
            "note": "значение фактора сохранено с момента обучения, поэтому здесь фактор включён у B",
        },
        "process_peak_working_set_bytes": {
            "A": a["process_peak_working_set_bytes"], "B": b["process_peak_working_set_bytes"],
            "delta_B_minus_A": b["process_peak_working_set_bytes"] - a["process_peak_working_set_bytes"],
            "note": "наибольшее значение за жизнь процесса, шумная величина, не удержанная куча",
        },
    }

    # The comparison is valid only if exactly the assigned factor differed,
    # the case of the studied permutation is reachable and the reachability counters matched.
    comparison_valid = factor_as_assigned and factor_reachable and eligibility_matched

    if not comparison_valid:
        observed_metric_success = False
        causal_attribution = "INVALID_COMPARISON"
    elif allocated_delta < 0:
        observed_metric_success = True
        causal_attribution = "SUPPORTED_IN_THIS_PAIRED_RUN"
    else:
        observed_metric_success = False
        causal_attribution = "NOT_ESTABLISHED"

    payload = {
        "experimentId": EXPERIMENT,
        "core_commit": a["core_commit"],
        "arms": {"A": a_path, "B": b_path},
        "factor": factor,
        "factor_as_assigned": factor_as_assigned,
        "factor_reachable_in_training": factor_reachable,
        "eligibility": eligibility,
        "eligibility_matched": eligibility_matched,
        "identity": {
            "training_losses_equal": losses_equal,
            "final_parameter_hashes_equal": parameters_equal,
            "final_parameter_bits_equal": parameters_bits_equal,
            "final_optimizer_equal": optimizer_equal,
            "trainable_after_equal": trainable_after_equal,
            "frozen_after_equal": frozen_after_equal,
            "before_readout_logit_bits_equal": before_bits_equal,
            "after_readout_logit_bits_equal": after_bits_equal,
            "identical_learning_outcome": identical_learning,
        },
        "learning_actually_happened": {
            "A_parameter_write": a["actual_parameter_write"], "B_parameter_write": b["actual_parameter_write"],
            "A_frozen_unchanged": a["frozen_state_unchanged"], "B_frozen_unchanged": b["frozen_state_unchanged"],
            "A_optimizer_steps_here": a["actual_optimizer_steps"],
            "B_optimizer_steps_here": b["actual_optimizer_steps"],
        },
        "costs": costs,
        "answers": {
            "A_before": panel_answers(a["before"]), "A_after": panel_answers(a["after"]),
            "B_before": panel_answers(b["before"]), "B_after": panel_answers(b["after"]),
        },
        "comparison_valid": comparison_valid,
        "observed_metric_success": observed_metric_success,
        "causal_attribution": causal_attribution,
        "limitations": [
            "Один холодный процесс на плечо и фиксированный порядок A -> B: время и "
            "процессорное время не доказывают причину, в отличие от счётчика выделений",
            "Две учебные строки и четыре шага: это измерение цены обучения, а не "
            "заявление об освоении задачи",
            "Пик рабочего набора процесса — наибольшее значение за жизнь процесса, "
            "а не удержанная память",
        ],
    }

    handle = os.open(OUT, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
    with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(payload, stream, ensure_ascii=False, indent=2)
        stream.write("\n")

    print(f"COMPARISON_WRITTEN valid={comparison_valid} "
          f"metric_success={observed_metric_success} attribution={causal_attribution} "
          f"allocated_delta={allocated_delta}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
