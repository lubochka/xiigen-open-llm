// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The launch of the evaluator of the verdict of experiment P40-PRIMARY-01 (P40.1).
//
// The order of the work:
//   1) the active record of observations is read, two saved files of that
//      run, a SHA256 fingerprint is taken of each;
//   2) from it and only from it seven separate values are derived;
//   3) three controls of the evaluator are performed on forged sets;
//   4) the verdict (into the evidence folder) and the record of the amendment with a version (next to
//      the results of the host of the experiment) are written.
//
// There is no training: neither a fit nor calls of the trained unit.

using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using P4001Verdict;

// The first argument is the root of the host of the experiment, the second the evidence folder of this work.
var hostRoot = args.Length > 0 ? args[0] : throw new ArgumentException("нужен корень хозяина опыта");
var evidenceRoot = args.Length > 1 ? args[1] : throw new ArgumentException("нужна папка улик");

var resultRoot = Path.Combine(hostRoot, "results", "attempt-0001");

// A single writing of text: UTF-8 without a byte order mark and Unix line feeds.
static void WriteLfText(string path, string text)
{
    var normalised = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n') + "\n";
    File.WriteAllText(path, normalised, new UTF8Encoding(false));
}

// The fingerprint of a file of observations: it proves from which bytes exactly the verdict is derived.
static string Sha256Of(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
}

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};

// ── 1. The active record of observations ────────────────────────────────────────
// All seven values are derived ONLY from these two raw files. The former summary
// files (metrics.json, after.json, status.json) are not a source of the verdict.
var beforePath = Path.Combine(resultRoot, "before.json");
var armsPath = Path.Combine(resultRoot, "arms.json");

using var beforeDocument = JsonDocument.Parse(File.ReadAllText(beforePath));
using var armsDocument = JsonDocument.Parse(File.ReadAllText(armsPath));

var before = beforeDocument.RootElement;
var armsRoot = armsDocument.RootElement;

// The records of observations in the order in which the run made them.
var allRecords = new List<ObservationRecord>();
foreach (var record in armsRoot.GetProperty("all_records_in_order").EnumerateArray())
{
    var answer = record.GetProperty("AnswerClass");
    var exact = record.GetProperty("Exact");
    allRecords.Add(new ObservationRecord(
        record.GetProperty("Arm").GetString() ?? "?",
        record.GetProperty("Stage").GetString() ?? "?",
        record.GetProperty("CaseId").GetString() ?? "?",
        record.GetProperty("GoldClass").GetString() ?? "?",
        answer.ValueKind == JsonValueKind.Null ? null : answer.GetString(),
        exact.ValueKind == JsonValueKind.Null ? null : exact.GetBoolean(),
        record.GetProperty("UnitCallMade").GetBoolean()));
}

// The observations of every arm, of every split of the set.
var arms = new List<ArmObservation>();
foreach (var arm in armsRoot.GetProperty("arms").EnumerateArray())
{
    var armName = arm.GetProperty("arm").GetString() ?? "?";
    arms.Add(new ArmObservation(
        armName,
        arm.GetProperty("seed").GetInt32(),
        arm.GetProperty("training_set").EnumerateArray()
            .Select(row => row.GetProperty("gold").GetString() ?? "?").ToList(),
        arm.GetProperty("exam_set").EnumerateArray()
            .Select(row => row.GetProperty("gold").GetString() ?? "?").ToList(),
        arm.GetProperty("memory_rows_before").GetInt32(),
        arm.GetProperty("memory_rows_after").GetInt32(),
        arm.GetProperty("memory_fingerprint_before").GetString() ?? "?",
        arm.GetProperty("memory_fingerprint_after").GetString() ?? "?",
        allRecords.Where(record => string.Equals(record.Arm, armName, StringComparison.Ordinal)).ToList()));
}

// The refusals of the training on an empty set, from the cold part of the observations.
var coldTrainRefusals = before.GetProperty("cold").EnumerateArray()
    .Count(entry => !entry.GetProperty("cold_train_on_empty_set_succeeded").GetBoolean());

// ── 2. The assigned work order ────────────────────────────────────────────────────
// These are NOT observations but numbers of the passport of the experiment: what was performed is compared with them.
using var historicalStatusDocument = JsonDocument.Parse(
    File.ReadAllText(Path.Combine(resultRoot, "status.json")));
var assigned = historicalStatusDocument.RootElement.GetProperty("execution_evidence");
var assignedLessons = assigned.GetProperty("expected_lessons").GetInt32();
var assignedUnitCalls = assigned.GetProperty("expected_unit_calls").GetInt32();
var assignedFits = assigned.GetProperty("expected_fits").GetInt32();
var assignedColdObservations = assigned.GetProperty("expected_cold_observations").GetInt32();

// ── 3. Seven separate values ──────────────────────────────────────────────
var verdictValue = SplitSensitivityEvaluator.Evaluate(
    arms, assignedLessons, assignedUnitCalls, assignedFits, assignedColdObservations, coldTrainRefusals);

// ── 4. Three controls of the evaluator ─────────────────────────────────────────────
var controls = new List<Dictionary<string, object?>>();
var allControlsPassed = true;

void RecordControl(string name, string meaningRu, bool passed, string expectedRu, string observedRu)
{
    allControlsPassed &= passed;
    controls.Add(new Dictionary<string, object?>
    {
        ["control"] = name,
        ["meaning_ru"] = meaningRu,
        ["expected_ru"] = expectedRu,
        ["observed_ru"] = observedRu,
        ["passed"] = passed,
    });
}

// Control 1: the real raw observations give exactly these separate conclusions:
// the spread of the accuracy 0, the gap of the margin 50 percentage points, a detected one-class split,
// and the supported assertion is a diagnostic one and not about a paired gain of quality.
RecordControl(
    "CONTROL_1_REAL_RAW_GIVES_THESE_SEPARATE_VERDICTS",
    "нынешние сырые наблюдения дают разброс точности 0, разрыв запаса 50 процентных пунктов, обнаруженное одноклассовое деление и диагностическое утверждение",
    Math.Abs(verdictValue.AccuracySpreadPercentagePoints) < 1e-9 &&
        Math.Abs(verdictValue.HeadroomSpreadPercentagePoints - 50.0) < 1e-9 &&
        verdictValue.AnySingleClassExamPanel &&
        verdictValue.SupportedClaimClass == "DIAGNOSTIC_ABOUT_PANEL_MEASURABILITY" &&
        verdictValue.PairwiseQualityGainStatus == "UNDEFINED_PANELS_DIFFER" &&
        verdictValue.Execution.Status == "COMPLETE" &&
        verdictValue.LearningValidity == "VALID_FOR_NAMED_UNIT",
    "разброс точности 0; разрыв запаса 50 п.п.; одноклассовое деление обнаружено; класс утверждения DIAGNOSTIC_ABOUT_PANEL_MEASURABILITY; парный выигрыш UNDEFINED_PANELS_DIFFER; исполнение COMPLETE; обучение VALID_FOR_NAMED_UNIT",
    "разброс точности " + verdictValue.AccuracySpreadPercentagePoints +
        "; разрыв запаса " + verdictValue.HeadroomSpreadPercentagePoints +
        " п.п.; одноклассовое деление " + (verdictValue.AnySingleClassExamPanel ? "обнаружено" : "не обнаружено") +
        "; класс утверждения " + verdictValue.SupportedClaimClass +
        "; парный выигрыш " + verdictValue.PairwiseQualityGainStatus +
        "; исполнение " + verdictValue.Execution.Status +
        "; обучение " + verdictValue.LearningValidity);

// Control 2: identical full panels do not give a constant conclusion
// "confirmed" about a difference of the splits. Two arms are built with ONE and the same
// check panel that distinguishes both classes and with the same answers.
static ObservationRecord Exam(string arm, string caseId, string gold, string answer) =>
    new(arm, "exam", caseId, gold, answer, string.Equals(gold, answer, StringComparison.Ordinal), true);

static ArmObservation IdenticalPanelArm(string arm, int seed) => new(
    arm, seed,
    new[] { "sequential", "sequential", "parallel", "parallel" },
    new[] { "sequential", "parallel" },
    0, 4,
    "0000000000000000000000000000000000000000000000000000000000000000",
    "1111111111111111111111111111111111111111111111111111111111111111",
    new List<ObservationRecord>
    {
        Exam(arm, "x1", "sequential", "sequential"),
        Exam(arm, "x2", "parallel", "parallel"),
    });

var identicalPanels = SplitSensitivityEvaluator.Evaluate(
    new List<ArmObservation> { IdenticalPanelArm("A", 1), IdenticalPanelArm("B", 2) },
    assignedLessons: 8, assignedUnitCalls: 4, assignedFits: 2, assignedColdObservations: 0,
    coldTrainRefusals: 0);

// The counter-forgery: the panels differ and one of them is a one-class one;
// the evaluator must see this, otherwise it always answers one and the same thing.
var differingPanels = SplitSensitivityEvaluator.Evaluate(
    new List<ArmObservation>
    {
        IdenticalPanelArm("A", 1),
        new("B", 2,
            new[] { "sequential", "parallel", "parallel", "parallel" },
            new[] { "sequential", "sequential" },
            0, 4,
            "0000000000000000000000000000000000000000000000000000000000000000",
            "2222222222222222222222222222222222222222222222222222222222222222",
            new List<ObservationRecord>
            {
                Exam("B", "y1", "sequential", "parallel"),
                Exam("B", "y2", "sequential", "sequential"),
            }),
    },
    assignedLessons: 8, assignedUnitCalls: 4, assignedFits: 2, assignedColdObservations: 0,
    coldTrainRefusals: 0);

RecordControl(
    "CONTROL_2_IDENTICAL_FULL_PANELS_GIVE_NO_CONSTANT_SUPPORTED",
    "одинаковые полноценные панели не дают постоянного вывода «подтверждено» о различии делений, а различающиеся — дают",
    identicalPanels.SplitDifferenceStatus == "NOT_SUPPORTED" &&
        identicalPanels.SupportedClaimClass == "NO_SPLIT_EFFECT_OBSERVED" &&
        !identicalPanels.AnySingleClassExamPanel &&
        identicalPanels.PairwiseQualityGainStatus == "NO_GAIN_OBSERVED" &&
        differingPanels.SplitDifferenceStatus == "SUPPORTED" &&
        differingPanels.SupportedClaimClass == "DIAGNOSTIC_ABOUT_PANEL_MEASURABILITY",
    "одинаковые панели: NOT_SUPPORTED и NO_SPLIT_EFFECT_OBSERVED; различающиеся панели: SUPPORTED и DIAGNOSTIC_ABOUT_PANEL_MEASURABILITY",
    "одинаковые панели: " + identicalPanels.SplitDifferenceStatus + " и " + identicalPanels.SupportedClaimClass +
        ", парный выигрыш " + identicalPanels.PairwiseQualityGainStatus +
        "; различающиеся панели: " + differingPanels.SplitDifferenceStatus + " и " + differingPanels.SupportedClaimClass);

// Control 3: the absence of a memory and of answers after a fit does not receive the conclusion
// "valid", although the counters of the PERFORMED OPERATIONS agreed with the work order completely.
static ArmObservation NoMemoryArm(string arm, int seed) => new(
    arm, seed,
    new[] { "sequential", "sequential", "parallel", "parallel", "sequential", "parallel" },
    new[] { "sequential", "parallel" },
    0, 0,
    "0000000000000000000000000000000000000000000000000000000000000000",
    "0000000000000000000000000000000000000000000000000000000000000000",
    new List<ObservationRecord>
    {
        new(arm, "cold", "z1", "sequential", null, null, false),
        new(arm, "cold", "z2", "parallel", null, null, false),
        new(arm, "exam", "z1", "sequential", null, null, true),
        new(arm, "exam", "z2", "parallel", null, null, true),
    });

var noMemory = SplitSensitivityEvaluator.Evaluate(
    new List<ArmObservation> { NoMemoryArm("A", 1), NoMemoryArm("B", 2) },
    assignedLessons: 12, assignedUnitCalls: 4, assignedFits: 2, assignedColdObservations: 4,
    coldTrainRefusals: 2);

RecordControl(
    "CONTROL_3_NO_MEMORY_NO_VALID",
    "отсутствие памяти и ответов после подгонки не получает вывода «годно», хотя счётчики выполненных операций сошлись с нарядом",
    noMemory.Execution.OperationCountersMatchAssigned &&
        noMemory.LearningValidity == "NOT_VALID" &&
        noMemory.Memory.All(entry => entry.Status == "NOT_ACQUIRED"),
    "счётчики операций сошлись; обучение NOT_VALID; память NOT_ACQUIRED у обоих плеч",
    "счётчики операций сошлись: " + noMemory.Execution.OperationCountersMatchAssigned +
        "; обучение " + noMemory.LearningValidity +
        "; память " + string.Join(", ", noMemory.Memory.Select(entry => entry.Arm + ":" + entry.Status)));

// ── 5. Writing the verdict into the evidence folder ─────────────────────────────────────────
var effectiveRecord = new Dictionary<string, object?>
{
    ["what_this_is_ru"] = "действующая запись наблюдений: единственный источник всех семи величин ниже",
    ["files"] = new object[]
    {
        new Dictionary<string, object?> { ["path"] = "results/attempt-0001/before.json", ["sha256"] = Sha256Of(beforePath) },
        new Dictionary<string, object?> { ["path"] = "results/attempt-0001/arms.json", ["sha256"] = Sha256Of(armsPath) },
    },
    ["assigned_order_source_ru"] = "числа назначенного наряда (уроки, обращения, подгонки, холодные наблюдения) прочитаны из status.json execution_evidence.expected_*: это паспорт опыта, а не наблюдение",
    ["not_a_source_ru"] = "metrics.json, after.json и готовые выводы status.json вердикта не задают",
};

var verdict = new Dictionary<string, object?>
{
    ["evaluator"] = "P4001VerdictFromObservations",
    ["evaluator_version"] = "v1",
    ["experiment"] = "P40-PRIMARY-01 / P40.1",
    ["train_operations"] = 0,
    ["unit_calls_performed"] = 0,
    ["what_this_is_ru"] = "семь раздельных величин, выведенных из сохранённых наблюдений, и класс утверждения, который они поддерживают",
    ["effective_record"] = effectiveRecord,
    ["separate_values"] = new Dictionary<string, object?>
    {
        ["1_execution_completeness"] = verdictValue.Execution,
        ["2_memory_acquisition"] = verdictValue.Memory,
        ["3_class_support_per_split"] = verdictValue.Support,
        ["4_and_5_accuracy_ceiling_headroom"] = verdictValue.Accuracy,
        ["6_and_7_errors_by_cost"] = verdictValue.Errors,
    },
    ["accuracy_spread_percentage_points"] = verdictValue.AccuracySpreadPercentagePoints,
    ["headroom_spread_percentage_points"] = verdictValue.HeadroomSpreadPercentagePoints,
    ["any_single_class_exam_panel"] = verdictValue.AnySingleClassExamPanel,
    ["exam_panels_are_identical"] = verdictValue.ExamPanelsAreIdentical,
    ["split_effect_on_measured_accuracy"] = verdictValue.SplitEffectOnMeasuredAccuracy,
    ["split_effect_on_panel_measurability"] = verdictValue.SplitEffectOnPanelMeasurability,
    ["split_difference_status"] = verdictValue.SplitDifferenceStatus,
    ["pairwise_quality_gain_status"] = verdictValue.PairwiseQualityGainStatus,
    ["supported_claim_class"] = verdictValue.SupportedClaimClass,
    ["learning_validity"] = verdictValue.LearningValidity,
    ["reason_ru"] = verdictValue.ReasonRu,
    ["controls"] = controls,
    ["all_controls_passed"] = allControlsPassed,
};

Directory.CreateDirectory(evidenceRoot);
var verdictPath = Path.Combine(evidenceRoot, "P4001-verdict-from-observations.json");
WriteLfText(verdictPath, JsonSerializer.Serialize(verdict, jsonOptions));

// ── 6. Writing the amendment with a version next to the results of the host of the experiment ─────────
var historicalHypothesis = historicalStatusDocument.RootElement
    .GetProperty("hypothesis_status").GetString();

var correction = new Dictionary<string, object?>
{
    ["what_this_file_is"] =
        "Запись поправки версии v1 к выводу опыта P40.1. Ни один прежний файл не переписан: " +
        "before.json, arms.json, after.json, metrics.json и status.json остаются как есть. " +
        "Ни одной подгонки и ни одного обращения к обучаемой единице не выполнялось: вычислитель " +
        "только прочитал уже сохранённые наблюдения.",
    ["correction_version"] = "v1",
    ["produced_by"] = "verdict/VerdictFromObservations.csproj (P4001VerdictFromObservations)",
    ["effective_record"] = effectiveRecord,
    ["defect_ru"] =
        "Прежний вывод свёл семь разных величин в одну строку: status.json объявляет «" +
        historicalHypothesis + "» и тут же в свободном тексте оговаривает, что плечи попарно не " +
        "сравниваются. Из такой записи не следует, что именно измерено: совпадение измеренной доли " +
        "верных ответов, различие способности панели измерять, или выигрыш одного деления над другим.",
    ["corrected_reading_ru"] =
        "Семь величин разделены и посчитаны по наблюдениям отдельно. Разброс измеренной доли верных " +
        "ответов между делениями равен " + verdictValue.AccuracySpreadPercentagePoints + " процентных " +
        "пунктов. Разброс запаса над пределом постоянного ответа равен " +
        verdictValue.HeadroomSpreadPercentagePoints + " процентных пунктов. Деление с единственным " +
        "классом на проверочной части " + (verdictValue.AnySingleClassExamPanel ? "обнаружено" : "не обнаружено") +
        ". Проверочные панели делений различаются, поэтому парная точность между ними не определена.",
    ["corrected_fields"] = new Dictionary<string, object?>
    {
        ["supported_claim_class"] = verdictValue.SupportedClaimClass,
        ["split_difference_status"] = verdictValue.SplitDifferenceStatus,
        ["pairwise_quality_gain_status"] = verdictValue.PairwiseQualityGainStatus,
        ["superseded_hypothesis_status_historical"] = historicalHypothesis,
    },
    ["seven_separate_values"] = new Dictionary<string, object?>
    {
        ["1_execution_completeness"] = verdictValue.Execution.Status,
        ["2_memory_acquisition"] = verdictValue.Memory.Select(entry => entry.Arm + ": " + entry.Status).ToArray(),
        ["3_class_support_per_split"] = verdictValue.Support
            .Select(entry => entry.Arm + ": обучающих классов " + entry.TrainingByClass.Count +
                             ", проверочных классов " + entry.DistinctExamClasses +
                             ", одноклассовая проверочная панель: " + entry.SingleClassExamPanel).ToArray(),
        ["4_accuracy_spread_percentage_points"] = verdictValue.AccuracySpreadPercentagePoints,
        ["5_ceiling_and_headroom"] = verdictValue.Accuracy
            .Select(entry => entry.Arm + ": доля верных " + entry.AccuracyPercent +
                             "%, предел постоянного ответа " + entry.ConstantAnswerCeilingPercent +
                             "%, запас " + entry.HeadroomPercentagePoints + " п.п.").ToArray(),
        ["6_unsafe_false_parallel"] = verdictValue.Errors
            .Select(entry => entry.Arm + ": " + entry.UnsafeFalseParallel).ToArray(),
        ["7_excess_sequential"] = verdictValue.Errors
            .Select(entry => entry.Arm + ": " + entry.ExcessSequential).ToArray(),
    },
    ["what_is_still_not_proven_ru"] = new[]
    {
        "не доказан выигрыш качества одного деления над другим: проверочные панели делений различаются и парная точность между ними не определена",
        "не доказано, что механизм вообще устойчив к делению набора: разброс измеренной доли верных ответов равен нулю лишь на этих двух делениях из восьми наблюдений",
        "вычислитель не измерял механизм заново: он только прочитал сохранённые наблюдения",
    },
    ["nothing_else_changes"] =
        "Ответы плеч, уроки, состояние памяти, расходы и прежние расписки этой поправкой не затрагиваются.",
};

var correctionPath = Path.Combine(resultRoot, "verdict-from-observations-correction-v1.json");
WriteLfText(correctionPath, JsonSerializer.Serialize(correction, jsonOptions));

// ── 7. The human output onto the screen ──────────────────────────────────────────
Console.OutputEncoding = new UTF8Encoding(false);
Console.WriteLine("Опыт: параллельность и последовательность задач (хозяин P4001).");
Console.WriteLine("Обучения не выполнялось: прочитаны только сохранённые наблюдения.");
Console.WriteLine();
Console.WriteLine("1. Полнота исполнения: " + verdictValue.Execution.Status +
                  " (уроков " + verdictValue.Execution.ActualLessons + " из " + verdictValue.Execution.AssignedLessons +
                  ", обращений " + verdictValue.Execution.ActualUnitCalls + " из " + verdictValue.Execution.AssignedUnitCalls +
                  ", подгонок " + verdictValue.Execution.ActualFits + " из " + verdictValue.Execution.AssignedFits +
                  ", холодных наблюдений " + verdictValue.Execution.ActualColdObservations + " из " + verdictValue.Execution.AssignedColdObservations +
                  ", отказов обучения на пустом наборе " + verdictValue.Execution.ColdTrainRefusals + ")");
foreach (var entry in verdictValue.Memory)
{
    Console.WriteLine("2. Приобретение памяти, деление " + entry.Arm + ": " + entry.Status +
                      " (строк было " + entry.RowsBefore + ", стало " + entry.RowsAfter +
                      ", отпечаток изменился: " + entry.FingerprintChanged +
                      ", ответов после подгонки " + entry.AnswersAfterFit + ")");
}

foreach (var entry in verdictValue.Support)
{
    Console.WriteLine("3. Поддержка классов, деление " + entry.Arm +
                      ": обучающая часть " + string.Join(", ", entry.TrainingByClass.Select(pair => pair.Key + "=" + pair.Value)) +
                      "; проверочная часть " + string.Join(", ", entry.ExamByClass.Select(pair => pair.Key + "=" + pair.Value)) +
                      "; одноклассовая проверочная панель: " + entry.SingleClassExamPanel);
}

foreach (var entry in verdictValue.Accuracy)
{
    Console.WriteLine("4-5. Деление " + entry.Arm + ": верных " + entry.ExamExact + " из " + entry.ExamRows +
                      " (" + entry.AccuracyPercent + "%), предел постоянного ответа " + entry.ConstantAnswerCeilingPercent +
                      "%, запас " + entry.HeadroomPercentagePoints + " п.п., панель измеряет: " + entry.PanelCanMeasure);
}

foreach (var entry in verdictValue.Errors)
{
    Console.WriteLine("6-7. Деление " + entry.Arm + ": опасная ложная параллельность " + entry.UnsafeFalseParallel +
                      ", избыточная последовательность " + entry.ExcessSequential);
}

Console.WriteLine();
Console.WriteLine("Разброс измеренной доли верных ответов: " + verdictValue.AccuracySpreadPercentagePoints + " п.п.");
Console.WriteLine("Разброс запаса над пределом постоянного ответа: " + verdictValue.HeadroomSpreadPercentagePoints + " п.п.");
Console.WriteLine("Класс поддержанного утверждения: " + verdictValue.SupportedClaimClass);
Console.WriteLine("Парный выигрыш качества: " + verdictValue.PairwiseQualityGainStatus);
Console.WriteLine("Годность обучения: " + verdictValue.LearningValidity);
Console.WriteLine("  " + verdictValue.ReasonRu);

Console.WriteLine();
Console.WriteLine("Контроли вычислителя:");
foreach (var control in controls)
{
    Console.WriteLine("  " + (((bool)control["passed"]!) ? "пройден" : "НЕ ПРОЙДЕН") + ": " + control["meaning_ru"]);
    Console.WriteLine("    ожидалось: " + control["expected_ru"]);
    Console.WriteLine("    получено:  " + control["observed_ru"]);
}

Console.WriteLine();
Console.WriteLine("Вердикт записан: " + verdictPath);
Console.WriteLine("Поправка записана: " + correctionPath);

return allControlsPassed ? 0 : 1;
