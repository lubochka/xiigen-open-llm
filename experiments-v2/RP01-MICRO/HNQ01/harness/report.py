#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Experiment HNSW-QUERY-NORM-REUSE-01 (HNQ01): bringing the raw readings together.

The script only reads what is already written: no training, no readings
of the unit, no loading of the index. It collects the costs, the quality and
the match of the learned memory of the two arms and writes the final results files.
"""

import argparse
import hashlib
import json
import os
import sys

ARMS = ("A", "B")
PANELS = (("before", "0"), ("after", ""))
OLD_EXACT = ["x01", "x02", "x03", "x04"]
NEW_EXACT = ["x05", "x06", "x07", "x08"]

# These fields of the model description are costs and not signs of a memory match.
COST_FIELDS = ("trainingTimeMs", "managedAllocationBytes")


def load_json(path):
    if not os.path.exists(path):
        return None
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def sha256_file(path):
    if not os.path.exists(path):
        return None
    with open(path, "rb") as handle:
        return hashlib.sha256(handle.read()).hexdigest()


def panel_costs(panel):
    """The costs of one panel: the full training and the nested Add calls."""
    if panel is None or not panel.get("trainSucceeded"):
        return None
    measurement = panel["trainMeasurement"]
    per_add = panel.get("perAdd", [])
    probe = panel.get("probe", {})
    return {
        "lessonCount": panel["lessonCount"],
        "trainWallMs": measurement["wallMs"],
        "trainCpuMs": measurement["cpuMs"],
        "trainAllocatedBytes": measurement["allocatedBytes"],
        "addCount": len(per_add),
        "addElapsedMsSum": sum(r["elapsedMs"] for r in per_add),
        "addAllocatedBytesSum": sum(r["allocatedBytes"] for r in per_add),
        "firstAddCosineCalls": per_add[0]["cosineCalls"] if per_add else None,
        "actualCosineCalls": probe.get("cosineCalls"),
        "actualQueryMethodCalls": probe.get("queryMethodCalls"),
        "actualQueryMethodLengthSum": probe.get("queryMethodLengthSum"),
        "derivedNormBuilds": probe.get("derivedNormBuilds"),
        "derivedNormElements": probe.get("derivedNormElements"),
        "derivedIsArithmeticProxyNotCpuTime": True,
    }


def compare_predictions(raw_a, raw_b):
    """A character-by-character match of what the two arms read, together with the confidence bits."""
    if raw_a is None or raw_b is None:
        return {"comparable": False}

    by_a = {r["caseId"]: r for r in raw_a.get("records", [])}
    by_b = {r["caseId"]: r for r in raw_b.get("records", [])}
    ids = sorted(set(by_a) | set(by_b))

    mismatches = []
    for case_id in ids:
        left = by_a.get(case_id)
        right = by_b.get(case_id)
        if left is None or right is None:
            mismatches.append({"caseId": case_id, "field": "presence"})
            continue
        for field in ("output", "confidenceBits", "evidenceIds", "warnings", "errorCode", "ok"):
            if left.get(field) != right.get(field):
                mismatches.append({
                    "caseId": case_id,
                    "field": field,
                    "armA": left.get(field),
                    "armB": right.get(field),
                })

    return {
        "comparable": True,
        "caseCount": len(ids),
        "identical": len(mismatches) == 0,
        "mismatches": mismatches,
    }


def compare_manifests(panel_a, panel_b):
    """A match in meaning of the model description without the cost fields."""
    if panel_a is None or panel_b is None:
        return {"comparable": False}
    left = dict(panel_a.get("manifest") or {})
    right = dict(panel_b.get("manifest") or {})
    costs = {field: {"armA": left.pop(field, None), "armB": right.pop(field, None)} for field in COST_FIELDS}
    differing = sorted(k for k in set(left) | set(right) if left.get(k) != right.get(k))
    return {
        "comparable": True,
        "identicalExcludingCostFields": len(differing) == 0,
        "differingFields": differing,
        "costFieldsShownSeparately": costs,
    }


def bucket_table(panel):
    if panel is None:
        return None
    return panel.get("bucketSummary")


def main():
    parser = argparse.ArgumentParser(description="Сведение результатов опыта HNQ01")
    parser.add_argument("--work", required=True)
    parser.add_argument("--output", required=True)
    args = parser.parse_args()

    work = os.path.abspath(args.work)
    results = os.path.abspath(args.output)
    host = os.path.dirname(work)
    logs = os.path.join(host, "logs")

    data = {}
    for arm in ARMS:
        arm_dir = os.path.join(results, arm)
        data[arm] = {
            "status": load_json(os.path.join(arm_dir, "status.json")),
            "before": load_json(os.path.join(arm_dir, arm + "0.json")),
            "after": load_json(os.path.join(arm_dir, arm + ".json")),
            "beforeRaw": load_json(os.path.join(arm_dir, "before-predictions.json")),
            "afterRaw": load_json(os.path.join(arm_dir, "after-predictions.json")),
            "indexBeforeSha256": sha256_file(os.path.join(arm_dir, "index-before.json")),
            "indexAfterSha256": sha256_file(os.path.join(arm_dir, "index-after.json")),
        }

    metrics = {
        "experimentId": "HNSW-QUERY-NORM-REUSE-01",
        "shortId": "HNQ01",
        "runId": "run01",
        "arms": {},
        "parity": {},
        "comparison": {},
    }

    for arm in ARMS:
        metrics["arms"][arm] = {
            "status": None if data[arm]["status"] is None else {
                "execution_status": data[arm]["status"].get("execution_status"),
                "learning_validity": data[arm]["status"].get("learning_validity"),
                "hypothesis_status": data[arm]["status"].get("hypothesis_status"),
                "note": data[arm]["status"].get("note"),
                "actualBudget": data[arm]["status"].get("actualBudget"),
            },
            "beforeCosts": panel_costs(data[arm]["before"]),
            "afterCosts": panel_costs(data[arm]["after"]),
            "beforeQuality": bucket_table(data[arm]["before"]),
            "afterQuality": bucket_table(data[arm]["after"]),
            "indexBeforeSha256": data[arm]["indexBeforeSha256"],
            "indexAfterSha256": data[arm]["indexAfterSha256"],
            "indexBeforeCount": (data[arm]["before"] or {}).get("indexSnapshot", {}).get("count"),
            "indexAfterCount": (data[arm]["after"] or {}).get("indexSnapshot", {}).get("count"),
        }

    metrics["parity"] = {
        "warmPanel": {
            "indexHashIdentical": data["A"]["indexBeforeSha256"] is not None
            and data["A"]["indexBeforeSha256"] == data["B"]["indexBeforeSha256"],
            "predictions": compare_predictions(data["A"]["beforeRaw"], data["B"]["beforeRaw"]),
            "manifest": compare_manifests(data["A"]["before"], data["B"]["before"]),
        },
        "mainPanel": {
            "indexHashIdentical": data["A"]["indexAfterSha256"] is not None
            and data["A"]["indexAfterSha256"] == data["B"]["indexAfterSha256"],
            "predictions": compare_predictions(data["A"]["afterRaw"], data["B"]["afterRaw"]),
            "manifest": compare_manifests(data["A"]["after"], data["B"]["after"]),
        },
    }

    # A comparison of the costs on the main panel: arm A against arm B.
    cost_a = metrics["arms"]["A"]["afterCosts"]
    cost_b = metrics["arms"]["B"]["afterCosts"]
    if cost_a and cost_b:
        def delta(key):
            left, right = cost_a[key], cost_b[key]
            if left in (None, 0):
                return {"armA": left, "armB": right, "absolute": None, "percent": None}
            return {
                "armA": left,
                "armB": right,
                "absolute": right - left,
                "percent": round((right - left) * 100.0 / left, 4),
            }

        metrics["comparison"]["mainPanel"] = {
            "trainWallMs": delta("trainWallMs"),
            "trainCpuMs": delta("trainCpuMs"),
            "trainAllocatedBytes": delta("trainAllocatedBytes"),
            "addElapsedMsSum": delta("addElapsedMsSum"),
            "addAllocatedBytesSum": delta("addAllocatedBytesSum"),
            "derivedNormBuilds": delta("derivedNormBuilds"),
            "derivedNormElements": delta("derivedNormElements"),
            "singlePairDoesNotProveStableCausalSpeedup": True,
            "nestedAddTimeIsInsideTrainTimeNotAdditive": True,
        }

    # The three final states are computed separately from one another.
    both_completed = all(
        metrics["arms"][arm]["status"] is not None
        and metrics["arms"][arm]["status"]["execution_status"] == "COMPLETED"
        for arm in ARMS
    )
    both_qualified = both_completed and all(
        metrics["arms"][arm]["status"]["learning_validity"] == "QUALIFIED" for arm in ARMS
    )
    main_parity = (
        metrics["parity"]["mainPanel"]["indexHashIdentical"]
        and metrics["parity"]["mainPanel"]["predictions"].get("identical") is True
        and metrics["parity"]["mainPanel"]["manifest"].get("identicalExcludingCostFields") is True
    )

    execution_status = "COMPLETED" if both_completed else "INCOMPLETE"
    learning_validity = "VALID" if both_qualified else "NOT_VALID"

    if not both_qualified:
        hypothesis_status = "OPEN"
        hypothesis_note = "Учебное сравнение не признано действительным, поэтому гипотеза о расходе остаётся открытой."
    elif not main_parity:
        hypothesis_status = "INVALID_EQUIVALENCE"
        hypothesis_note = "Выученная память двух рук не совпала, поэтому утверждение «та же память дешевле» недопустимо."
    else:
        measured = metrics["comparison"].get("mainPanel", {})
        wall = measured.get("trainWallMs", {}).get("absolute")
        if wall is None:
            hypothesis_status = "OPEN"
            hypothesis_note = "Расход главной панели не измерен."
        elif wall < 0:
            hypothesis_status = "SUPPORTED_FOR_MEASURED_AXIS"
            hypothesis_note = "При совпавшей памяти рука B оказалась дешевле по измеренной оси в этом прогоне."
        else:
            hypothesis_status = "NOT_SUPPORTED_FOR_MEASURED_AXIS"
            hypothesis_note = "При совпавшей памяти рука B не оказалась дешевле по измеренной оси в этом прогоне."

    metrics["execution_status"] = execution_status
    metrics["learning_validity"] = learning_validity
    metrics["hypothesis_status"] = hypothesis_status
    metrics["hypothesisNote"] = hypothesis_note

    with open(os.path.join(results, "metrics.json"), "w", encoding="utf-8") as handle:
        json.dump(metrics, handle, ensure_ascii=False, indent=2)

    # Provenance: where the bytes are taken from and what confirms them.
    provenance = {
        "experimentId": "HNSW-QUERY-NORM-REUSE-01",
        "runId": "run01",
        "prepareReceipt": load_json(os.path.join(logs, "prepare-receipt.json")),
        "runSummary": load_json(os.path.join(logs, "run-summary.json")),
        "armLogs": {arm: load_json(os.path.join(logs, "arm-%s.json" % arm)) for arm in ARMS},
        "resultFileHashes": {},
    }
    for arm in ARMS:
        arm_dir = os.path.join(results, arm)
        if os.path.isdir(arm_dir):
            for name in sorted(os.listdir(arm_dir)):
                provenance["resultFileHashes"]["%s/%s" % (arm, name)] = sha256_file(os.path.join(arm_dir, name))

    with open(os.path.join(results, "provenance.json"), "w", encoding="utf-8") as handle:
        json.dump(provenance, handle, ensure_ascii=False, indent=2)

    _write_report(results, metrics)
    _write_candidate(results, metrics)

    sys.stdout.write("HNQ01_REPORT_OK execution=%s learning=%s hypothesis=%s\n"
                     % (execution_status, learning_validity, hypothesis_status))
    return 0


def _fmt(value, digits=4):
    if value is None:
        return "не измерено"
    if isinstance(value, float):
        return ("%." + str(digits) + "f") % value
    return str(value)


def _write_report(results, metrics):
    """A table of facts from the raw readings; the executor adds the human analysis."""
    a = metrics["arms"]["A"]
    b = metrics["arms"]["B"]
    main = metrics["comparison"].get("mainPanel", {})

    lines = []
    lines.append("# Опыт HNSW-QUERY-NORM-REUSE-01 — таблица измерений")
    lines.append("")
    lines.append("Состояния: выполнение %s; действительность обучения %s; гипотеза %s."
                 % (metrics["execution_status"], metrics["learning_validity"], metrics["hypothesis_status"]))
    lines.append("")
    lines.append("| Показатель | Рука A | Рука B | Разница |")
    lines.append("|---|---:|---:|---:|")

    def row(title, key, digits=4):
        entry = main.get(key)
        if not entry:
            return
        percent = "" if entry.get("percent") is None else " (%s%%)" % _fmt(entry["percent"], 4)
        lines.append("| %s | %s | %s | %s%s |"
                     % (title, _fmt(entry["armA"], digits), _fmt(entry["armB"], digits),
                        _fmt(entry["absolute"], digits), percent))

    row("Полная тренировка, миллисекунды", "trainWallMs")
    row("Процессорное время тренировки, миллисекунды", "trainCpuMs")
    row("Выделено за тренировку, байты", "trainAllocatedBytes", 0)
    row("Сумма вложенных Add, миллисекунды", "addElapsedMsSum")
    row("Выделено вложенными Add, байты", "addAllocatedBytesSum", 0)
    row("Выводимых построений нормы", "derivedNormBuilds", 0)
    row("Выводимых элементов нормы", "derivedNormElements", 0)

    lines.append("")
    lines.append("| Качество главной панели | Рука A | Рука B |")
    lines.append("|---|---|---|")
    for label, key in (("Старые точные", "oldExact"), ("Новые точные", "newExact"),
                       ("Близкие", "near"), ("Составные", "composition"), ("Краевые", "edge")):
        qa = (a.get("afterQuality") or {}).get(key, {})
        qb = (b.get("afterQuality") or {}).get(key, {})
        lines.append("| %s | %s из %s | %s из %s |"
                     % (label, qa.get("correct"), qa.get("total"), qb.get("correct"), qb.get("total")))

    lines.append("")
    lines.append("Совпадение выученной памяти на главной панели: указатель %s; ответы %s; описание модели без полей расхода %s."
                 % ("совпал" if metrics["parity"]["mainPanel"]["indexHashIdentical"] else "не совпал",
                    "совпали" if metrics["parity"]["mainPanel"]["predictions"].get("identical") else "не совпали",
                    "совпало" if metrics["parity"]["mainPanel"]["manifest"].get("identicalExcludingCostFields") else "не совпало"))
    lines.append("")
    lines.append(metrics["hypothesisNote"])
    lines.append("")
    lines.append("Одна пара запусков не доказывает устойчивого причинного ускорения; выводимая работа по норме — арифметика по фактическим счётчикам, а не измеренное процессорное время; восемь узлов не покрывают обратную подрезку и одновременный доступ.")
    lines.append("")

    with open(os.path.join(results, "report.md"), "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines))


def _write_candidate(results, metrics):
    main = metrics["comparison"].get("mainPanel", {})
    wall = main.get("trainWallMs", {})
    lines = []
    lines.append("# Кандидат на перенос: повторное использование нормы запроса в HnswIndex")
    lines.append("")
    lines.append("Адрес: 06.VectorSearch/HnswIndex.cs, методы GreedySearch, SearchLayer, SelectNeighbours и пять мест косинуса внутри них.")
    lines.append("")
    lines.append("Сейчас: каждое из пяти мест вызывает Distances.CosineSimilarity(query, …) и заново складывает квадраты запроса.")
    lines.append("Станет: сумма квадратов запроса считается один раз на вызов метода и передаётся в расчёт косинуса.")
    lines.append("")
    lines.append("Измеренная ось: полная тренировка настоящей единицы KnnLogicalUnit на восьми уроках: %s против %s миллисекунд (%s%%)."
                 % (_fmt(wall.get("armA")), _fmt(wall.get("armB")), _fmt(wall.get("percent"))))
    lines.append("Область: EN→RU короткие технические указания через общую единицу ближайших соседей.")
    lines.append("")
    lines.append("Состояния: выполнение %s; действительность обучения %s; гипотеза %s."
                 % (metrics["execution_status"], metrics["learning_validity"], metrics["hypothesis_status"]))
    lines.append("")
    lines.append("Сырые показания: results/A и results/B, свод в results/metrics.json, происхождение в results/provenance.json.")
    lines.append("")

    with open(os.path.join(results, "candidate.md"), "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines))


if __name__ == "__main__":
    sys.exit(main())
