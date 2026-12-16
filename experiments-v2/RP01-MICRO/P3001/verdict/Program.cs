// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The launch of the evaluator of the verdict of experiment P30-PRIMARY-01 (P30.1).
//
// The order of the work:
//   1) the active record of observations is read, three saved files of that
//      run, a SHA256 fingerprint is taken of each;
//   1a) the fingerprints are compared with those recorded in the amendment of version v1: the verdict
//      is derived only from the same bytes from which it was derived then;
//   2) from it and only from it both conclusions are derived: separately the corpus
//      training, separately the ability of the panel to distinguish the mixing shares;
//   3) six controls of the evaluator are performed on forged sets;
//   4) the verdict (into the evidence folder) and the record of the amendment of version v2 (next to
//      the results of the host of the experiment) are written. Not a single existing file is overwritten:
//      when a name matches, the writing is cancelled with a nonzero return code.
//
// The flag "--no-write" allows reading the evidence and recomputing the verdict without
// creating a single file: this is a mode for checking the controls and for proving
// that the verdict of this panel did not change after the repair.
//
// There is no training: neither a fit of the corpus nor readings nor calls of the product.

using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using P3001Verdict;

// The flag of the mode without writing: compute everything but do not create a single file.
var noWrite = args.Any(argument => string.Equals(argument, "--no-write", StringComparison.Ordinal));

// The arguments without the mode flags: the first is the root of the host of the experiment, the second the evidence folder.
var positionalArguments = args.Where(argument => !argument.StartsWith("--", StringComparison.Ordinal)).ToArray();
var hostRoot = positionalArguments.Length > 0 ? positionalArguments[0] : throw new ArgumentException("нужен корень хозяина опыта");

// In the mode without writing the evidence folder is not needed at all: nobody will write into it.
var evidenceRoot = positionalArguments.Length > 1
    ? positionalArguments[1]
    : (noWrite ? string.Empty : throw new ArgumentException("нужна папка улик"));

// The folder with the former results of the run: only for reading.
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

// The settings of writing JSON: the Russian text stays Russian and not \u sequences.
var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};

// ── 1. The active record of observations ────────────────────────────────────────
// All derived numbers are taken ONLY from these three raw files. The former
// summary files (metrics.json, comparison.json, interpretation.json, status.json)
// are not a source of the verdict and are used below only as a historical
// comparison, to show where the former conclusion diverges from the observations.
var beforePath = Path.Combine(resultRoot, "before.json");
var afterPath = Path.Combine(resultRoot, "after.json");
var corpusFitPath = Path.Combine(resultRoot, "states", "corpus-fit.json");

// ── 1a. The comparison of the fingerprints with the amendment of version v1 ─────────────────────────────
// Amendment v1 recorded the fingerprints of three files from which the former
// verdict was derived. The recomputation must go over THE SAME bytes, otherwise the comparison "did the
// verdict change or not" means nothing. A divergence is a stop and not a remark.
var correctionV1Path = Path.Combine(resultRoot, "verdict-from-observations-correction-v1.json");
using var correctionV1Document = JsonDocument.Parse(File.ReadAllText(correctionV1Path));

// The expected fingerprints are taken from amendment v1 itself and not from this code.
var expectedFingerprints = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var recordedFile in correctionV1Document.RootElement
             .GetProperty("effective_record").GetProperty("files").EnumerateArray())
{
    expectedFingerprints[recordedFile.GetProperty("path").GetString() ?? "?"] =
        recordedFile.GetProperty("sha256").GetString() ?? "?";
}

// The actual fingerprints are computed from the disk right now.
var observedFingerprints = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["results/attempt-0001/before.json"] = Sha256Of(beforePath),
    ["results/attempt-0001/after.json"] = Sha256Of(afterPath),
    ["results/attempt-0001/states/corpus-fit.json"] = Sha256Of(corpusFitPath),
};

// The line-by-line comparison of the expected and the actual fingerprint of every file.
var fingerprintRows = new List<Dictionary<string, object?>>();
var allFingerprintsMatch = true;
foreach (var observed in observedFingerprints)
{
    var expected = expectedFingerprints.TryGetValue(observed.Key, out var recorded) ? recorded : "ОТСУТСТВУЕТ_В_ПОПРАВКЕ_V1";
    var matches = string.Equals(expected, observed.Value, StringComparison.Ordinal);
    allFingerprintsMatch &= matches;
    fingerprintRows.Add(new Dictionary<string, object?>
    {
        ["path"] = observed.Key,
        ["sha256_recorded_in_correction_v1"] = expected,
        ["sha256_observed_now"] = observed.Value,
        ["matches"] = matches,
    });
}

// A mismatch of a fingerprint means that the observations on the disk are no longer the same: one must not compute.
if (!allFingerprintsMatch)
{
    Console.OutputEncoding = new UTF8Encoding(false);
    Console.WriteLine("ОСТАНОВКА: отпечатки сохранённых наблюдений не совпали с поправкой версии v1.");
    foreach (var row in fingerprintRows)
    {
        Console.WriteLine("  " + row["path"] + ": в поправке " + row["sha256_recorded_in_correction_v1"] +
                          ", сейчас " + row["sha256_observed_now"] + ", совпало: " + row["matches"]);
    }

    return 2;
}

using var beforeDocument = JsonDocument.Parse(File.ReadAllText(beforePath));
using var afterDocument = JsonDocument.Parse(File.ReadAllText(afterPath));
using var corpusFitDocument = JsonDocument.Parse(File.ReadAllText(corpusFitPath));

var before = beforeDocument.RootElement;
var after = afterDocument.RootElement;
var corpusFit = corpusFitDocument.RootElement;

// ── 2. The observations of the examination rows ─────────────────────────────────────
// The run saved the components of every candidate on every examination
// row: exactly from them the evaluator derives anew the winner at both ends.
var rows = new List<AlphaRowObservation>();
foreach (var row in after.GetProperty("alpha_sensitivity_closed_form").EnumerateArray())
{
    var candidates = new Dictionary<string, ComponentPair>(StringComparer.Ordinal);
    foreach (var candidate in row.GetProperty("components").EnumerateObject())
    {
        candidates[candidate.Name] = new ComponentPair(
            candidate.Value.GetProperty("bm25_normalised").GetDouble(),
            candidate.Value.GetProperty("knn_jaccard").GetDouble());
    }

    rows.Add(new AlphaRowObservation(
        row.GetProperty("row_id").GetString() ?? "?",
        row.GetProperty("query").GetString() ?? "?",
        row.GetProperty("gold").GetString() ?? "?",
        candidates));
}

// The mixing shares and the number of exact hits of every arm come from the same observations.
var armAAlpha = after.GetProperty("exam_arm_A").GetProperty("alpha").GetDouble();
var armBAlpha = after.GetProperty("exam_arm_B").GetProperty("alpha").GetDouble();
var armAExamCorrect = after.GetProperty("exam_arm_A").GetProperty("detail").EnumerateArray()
    .Count(detail => detail.GetProperty("correct").GetBoolean());
var armBExamCorrect = after.GetProperty("exam_arm_B").GetProperty("detail").EnumerateArray()
    .Count(detail => detail.GetProperty("correct").GetBoolean());

// ── 3. The counters of operations recomputed over the raw arrays ───────────────────
// This is not a copy of the summary file: every number is received as the length of an array of observations.
var coldReadouts = before.GetProperty("rows").GetArrayLength();
var coldCorrect = before.GetProperty("rows").EnumerateArray()
    .Count(detail => detail.GetProperty("correct").GetBoolean());
var examReadouts =
    after.GetProperty("exam_arm_A").GetProperty("detail").GetArrayLength() +
    after.GetProperty("exam_arm_B").GetProperty("detail").GetArrayLength();
var examCorrect = armAExamCorrect + armBExamCorrect;
var trainControlReadouts =
    after.GetProperty("train_control_arm_A").GetProperty("detail").GetArrayLength() +
    after.GetProperty("train_control_arm_B").GetProperty("detail").GetArrayLength();
var refusalProbes = after.GetProperty("refusal").GetArrayLength();
var equivalenceChecks = after.GetProperty("equivalence_factored_vs_verbatim")
    .GetProperty("rows").GetArrayLength();
var episodesLearned = corpusFit.GetProperty("episodes_learned").GetInt32();
var pairsPresented = corpusFit.GetProperty("pairs_presented").GetInt32();

// The historical comparison: the same counters as the former summary file declared them.
using var historicalMetricsDocument = JsonDocument.Parse(
    File.ReadAllText(Path.Combine(resultRoot, "metrics.json")));
var historicalKinds = historicalMetricsDocument.RootElement.GetProperty("readouts_by_kind");
var countersMatchHistorical =
    historicalKinds.GetProperty("cold_before").GetInt32() == coldReadouts &&
    historicalKinds.GetProperty("test_exam").GetInt32() == examReadouts &&
    historicalKinds.GetProperty("train_control").GetInt32() == trainControlReadouts &&
    historicalKinds.GetProperty("refusal_probe").GetInt32() == refusalProbes &&
    historicalKinds.GetProperty("equivalence_check").GetInt32() == equivalenceChecks;

// ── 4. Two separate conclusions ────────────────────────────────────────────
// The first: whether the corpus skill is acquired. The second: whether the panel is able to distinguish
// the mixing shares. Mixing them with each other is forbidden.
var corpusLearning = AlphaPanelEvaluator.EvaluateCorpusLearning(
    coldReadouts,
    coldCorrect,
    episodesLearned,
    examReadouts,
    examCorrect,
    countersMatchHistorical);

const string namedMetric = "число точных попаданий на экзаменационной панели из четырёх строк";
var panel = AlphaPanelEvaluator.EvaluatePanel(
    rows,
    armAAlpha,
    armBAlpha,
    armAExamCorrect,
    armBExamCorrect,
    namedMetric);

// ── 5. Six controls of the evaluator ──────────────────────────────────────────
// A control is considered passed only when the expected value
// is received by the same code that computes the real observations.
// Controls 4, 5 and 6 are named by the card of the experiment: the negative control of equal pairs,
// the control of permuting the designations of the candidates and the second positive control
// with a real crossing. Control 4 is deliberately made sensitive to
// the defect: against an evaluator that considered a constant tie a crossing
// it must fail.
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

// Control 1: the real saved observations give exactly these separate conclusions.
RecordControl(
    "CONTROL_1_REAL_RAW_GIVES_THESE_SEPARATE_VERDICTS",
    "нынешние сырые наблюдения дают раздельно: корпусный навык приобретён, а панель долей неинформативна",
    corpusLearning.LearningStatus == "ACQUIRED_FOR_NAMED_UNIT" &&
        panel.ComparisonValidity == "NOT_INFORMATIVE_FACTOR_PANEL" &&
        panel.HypothesisStatus == "OPEN" &&
        panel.RowsCrossoverFree == panel.ExamRows &&
        panel.ExamRows == 4,
    "обучение ACQUIRED_FOR_NAMED_UNIT; сравнение NOT_INFORMATIVE_FACTOR_PANEL; гипотеза OPEN; строк без пересечения 4 из 4",
    "обучение " + corpusLearning.LearningStatus + "; сравнение " + panel.ComparisonValidity +
        "; гипотеза " + panel.HypothesisStatus + "; строк без пересечения " +
        panel.RowsCrossoverFree + " из " + panel.ExamRows);

// Control 2: the evaluator does not always answer one and the same thing. A forged panel with
// a real crossing must be recognized as informative, but with equal
// measured results of the arms the conclusion "confirmed" must not be given out.
var crossoverFixture = new List<AlphaRowObservation>
{
    // On this row the word component chooses THE FIRST candidate, and
    // the label one THE SECOND: the winner changes inside the segment of shares.
    new("f1", "подложный запрос с пересечением", "ALPHA", new Dictionary<string, ComponentPair>
    {
        ["ALPHA"] = new ComponentPair(1.0, 0.1),
        ["BETA"] = new ComponentPair(0.1, 1.0),
    }),
};
var crossoverEqualResults = AlphaPanelEvaluator.EvaluatePanel(
    crossoverFixture, 0.5, 0.1, 1, 1, namedMetric);
var crossoverBetterResults = AlphaPanelEvaluator.EvaluatePanel(
    crossoverFixture, 0.5, 0.1, 0, 1, namedMetric);
RecordControl(
    "CONTROL_2_NO_CONSTANT_ANSWER",
    "одинаковые полноценные панели не дают постоянного вывода «подтверждено»: при настоящем пересечении панель признаётся информативной, но равный результат плеч подтверждением не считается",
    crossoverEqualResults.ComparisonValidity == "INFORMATIVE_FACTOR_PANEL" &&
        crossoverEqualResults.HypothesisStatus == "NOT_SUPPORTED_FOR_NAMED_METRIC" &&
        !crossoverEqualResults.ParameterChangeIsQualitySuccess &&
        crossoverEqualResults.ParameterChanged &&
        crossoverBetterResults.HypothesisStatus == "SUPPORTED_FOR_NAMED_METRIC",
    "панель с пересечением INFORMATIVE_FACTOR_PANEL; при равном результате NOT_SUPPORTED_FOR_NAMED_METRIC и изменённый параметр успехом не считается; при настоящем перевесе SUPPORTED_FOR_NAMED_METRIC",
    "панель с пересечением " + crossoverEqualResults.ComparisonValidity +
        "; при равном результате " + crossoverEqualResults.HypothesisStatus +
        ", параметр изменён " + crossoverEqualResults.ParameterChanged +
        ", успехом качества считается " + crossoverEqualResults.ParameterChangeIsQualitySuccess +
        "; при перевесе " + crossoverBetterResults.HypothesisStatus);

// Control 3: the absence of a memory and of an improvement of the answers after the fit does not give
// the conclusion "valid" even when the counters of operations agreed completely.
var noMemoryFixture = AlphaPanelEvaluator.EvaluateCorpusLearning(
    coldReadouts: 8,
    coldCorrect: 0,
    episodesLearnedAfterFit: 0,
    afterFitReadouts: 8,
    afterFitCorrect: 0,
    operationCountersMatchExpected: true);
RecordControl(
    "CONTROL_3_NO_MEMORY_NO_VALID",
    "отсутствие памяти и ответов после подгонки не получает вывода «годно» при правильных счётчиках операций",
    noMemoryFixture.LearningStatus == "NOT_ACQUIRED" &&
        noMemoryFixture.OperationCountersMatchExpected,
    "NOT_ACQUIRED при счётчиках операций, сошедшихся полностью",
    noMemoryFixture.LearningStatus + " при счётчиках операций, сошедшихся полностью: " +
        noMemoryFixture.OperationCountersMatchExpected);

// Control 4 (negative, named by the card): two identical pairs
// of components. The winner at both ends is one and the same, but only because
// all scores are equal and the tie rule by the name makes the choice. There is no real
// crossing here, there is nothing to distinguish, and such a panel must not
// receive the label "distinguishing" under any circumstances.
var equalPairsFixture = new List<AlphaRowObservation>
{
    new("f_tie", "подложный запрос с постоянной ничьёй", "ALPHA", new Dictionary<string, ComponentPair>(StringComparer.Ordinal)
    {
        ["ALPHA"] = new ComponentPair(1.0, 1.0),
        ["BETA"] = new ComponentPair(1.0, 1.0),
    }),
};
var equalPairsVerdict = AlphaPanelEvaluator.EvaluatePanel(
    equalPairsFixture, 0.5, 0.1, 1, 1, namedMetric);
RecordControl(
    "CONTROL_4_EQUAL_PAIRS_NO_CONTRAST",
    "две одинаковые пары составляющих (1,1) и (1,1): постоянная ничья и неизменное правило ничьей настоящего пересечения не дают, поэтому панель обязана получить «нет контраста», а не «различающая»",
    equalPairsVerdict.ComparisonValidity == "NOT_INFORMATIVE_NO_CONTRAST_TIE" &&
        equalPairsVerdict.HypothesisStatus == "OPEN" &&
        equalPairsVerdict.RowsWithRealCrossover == 0 &&
        equalPairsVerdict.RowsCrossoverFree == 0 &&
        !equalPairsVerdict.ParameterChangeIsQualitySuccess,
    "сравнение NOT_INFORMATIVE_NO_CONTRAST_TIE; гипотеза OPEN; строк с настоящим пересечением 0; строк доказанно без пересечения 0; изменённый параметр успехом качества не считается",
    "сравнение " + equalPairsVerdict.ComparisonValidity +
        "; гипотеза " + equalPairsVerdict.HypothesisStatus +
        "; строк с настоящим пересечением " + equalPairsVerdict.RowsWithRealCrossover +
        "; строк доказанно без пересечения " + equalPairsVerdict.RowsCrossoverFree +
        "; успехом качества считается " + equalPairsVerdict.ParameterChangeIsQualitySuccess);

// A permutation of the order of recording the candidates: the same set of scores, the reverse order
// of enumeration. It is needed to see whether the order of recording decides the outcome.
static Dictionary<string, ComponentPair> ReversedWriteOrder(IReadOnlyDictionary<string, ComponentPair> candidates)
{
    // The new set is filled in the reverse order of the enumeration of the original one.
    var reversed = new Dictionary<string, ComponentPair>(StringComparer.Ordinal);
    foreach (var candidate in candidates.Reverse())
    {
        reversed[candidate.Key] = candidate.Value;
    }

    return reversed;
}

// Control 5 (named by the card): a permutation of the designations of the candidates on THE SCORES ALREADY
// SAVED. The fit of the corpus is not repeated, there are no new readings.
var permutedRowVerdicts = rows
    .Select(row => row with { Candidates = ReversedWriteOrder(row.Candidates) })
    .Select(AlphaPanelEvaluator.EvaluateRow)
    .ToList();

// How many rows gave the same choice of the winner and the same advantage after the permutation.
var permutationStableRows = 0;
var permutationDifferences = new List<string>();
for (var index = 0; index < panel.Rows.Count; index++)
{
    // The original and the permuted conclusion for one and the same row.
    var original = panel.Rows[index];
    var permuted = permutedRowVerdicts[index];

    // A row is considered stable when the winners and the advantages match at both ends.
    var stable =
        string.Equals(original.WinnerAtAlpha0, permuted.WinnerAtAlpha0, StringComparison.Ordinal) &&
        string.Equals(original.WinnerAtAlpha1, permuted.WinnerAtAlpha1, StringComparison.Ordinal) &&
        Math.Abs(original.MarginAtAlpha0 - permuted.MarginAtAlpha0) < 1e-12 &&
        Math.Abs(original.MarginAtAlpha1 - permuted.MarginAtAlpha1) < 1e-12;

    if (stable)
    {
        permutationStableRows++;
    }
    else
    {
        // A divergence is recorded with the names of the winners: this is the finding of the control.
        permutationDifferences.Add(original.RowId + ": было " + original.WinnerAtAlpha0 + "/" +
            original.WinnerAtAlpha1 + ", стало " + permuted.WinnerAtAlpha0 + "/" + permuted.WinnerAtAlpha1);
    }
}

// The same permutation on a forged tie: here the order of recording is the only
// candidate for the deciding role, and the control shows whether it decides or the rule of the name.
var tieWriteOrderForward = AlphaPanelEvaluator.EvaluateRow(new AlphaRowObservation(
    "f_tie_order_forward", "ничья, порядок записи ALPHA затем BETA", "ALPHA",
    new Dictionary<string, ComponentPair>(StringComparer.Ordinal)
    {
        ["ALPHA"] = new ComponentPair(1.0, 1.0),
        ["BETA"] = new ComponentPair(1.0, 1.0),
    }));
var tieWriteOrderReversed = AlphaPanelEvaluator.EvaluateRow(new AlphaRowObservation(
    "f_tie_order_reversed", "ничья, порядок записи BETA затем ALPHA", "ALPHA",
    new Dictionary<string, ComponentPair>(StringComparer.Ordinal)
    {
        ["BETA"] = new ComponentPair(1.0, 1.0),
        ["ALPHA"] = new ComponentPair(1.0, 1.0),
    }));

// The outcome of a tie must not depend on the order of recording: the rule of the name sets it.
var tieIndependentOfWriteOrder =
    string.Equals(tieWriteOrderForward.WinnerAtAlpha0, tieWriteOrderReversed.WinnerAtAlpha0, StringComparison.Ordinal) &&
    string.Equals(tieWriteOrderForward.WinnerAtAlpha1, tieWriteOrderReversed.WinnerAtAlpha1, StringComparison.Ordinal);

RecordControl(
    "CONTROL_5_CANDIDATE_LABEL_PERMUTATION",
    "перестановка обозначений кандидатов на сохранённых оценках не меняет ни победителя, ни перевес; на подложной ничьей исход задаёт правило имени, а не порядок записи — поэтому постоянная ничья влияния доли смешивания не доказывает",
    permutationStableRows == panel.Rows.Count && tieIndependentOfWriteOrder,
    "устойчивых строк " + panel.Rows.Count + " из " + panel.Rows.Count +
        "; на подложной ничьей победитель при обоих порядках записи один и тот же",
    "устойчивых строк " + permutationStableRows + " из " + panel.Rows.Count +
        (permutationDifferences.Count == 0 ? "; расхождений нет" : "; расхождения: " + string.Join(", ", permutationDifferences)) +
        "; на подложной ничьей победитель при порядке ALPHA-BETA = " + tieWriteOrderForward.WinnerAtAlpha0 +
        ", при порядке BETA-ALPHA = " + tieWriteOrderReversed.WinnerAtAlpha0 +
        ", перевес в обоих случаях " + tieWriteOrderForward.MarginAtAlpha0.ToString("F4"));

// Control 6 (the second positive one, named by the card): a crossing by its
// sample, the components (2,0) against (0,2). The share 0 chooses one candidate,
// the share 1 the other, the advantages at both ends are positive. This is a real
// crossing, and only such a panel has the right to be called a distinguishing one.
var cardCrossoverFixture = new List<AlphaRowObservation>
{
    new("f_cross_card", "подложный запрос с пересечением по образцу карточки", "ALPHA", new Dictionary<string, ComponentPair>(StringComparer.Ordinal)
    {
        ["ALPHA"] = new ComponentPair(2.0, 0.0),
        ["BETA"] = new ComponentPair(0.0, 2.0),
    }),
};
var cardCrossoverEqualResults = AlphaPanelEvaluator.EvaluatePanel(
    cardCrossoverFixture, 0.5, 0.1, 1, 1, namedMetric);
var cardCrossoverBetterResults = AlphaPanelEvaluator.EvaluatePanel(
    cardCrossoverFixture, 0.5, 0.1, 0, 1, namedMetric);
RecordControl(
    "CONTROL_6_CARD_PATTERN_REAL_CROSSOVER",
    "пересечение по образцу карточки (2,0) против (0,2): победитель при доле 0 и при доле 1 разный при положительных перевесах, поэтому панель признаётся различающей; подтверждение гипотезы выдаётся только при настоящем перевесе по названной метрике",
    cardCrossoverEqualResults.ComparisonValidity == "INFORMATIVE_FACTOR_PANEL" &&
        cardCrossoverEqualResults.RowsWithRealCrossover == 1 &&
        cardCrossoverEqualResults.RowsCrossoverFree == 0 &&
        cardCrossoverEqualResults.HypothesisStatus == "NOT_SUPPORTED_FOR_NAMED_METRIC" &&
        cardCrossoverBetterResults.HypothesisStatus == "SUPPORTED_FOR_NAMED_METRIC" &&
        cardCrossoverEqualResults.Rows[0].WinnerAtAlpha0 == "BETA" &&
        cardCrossoverEqualResults.Rows[0].WinnerAtAlpha1 == "ALPHA",
    "сравнение INFORMATIVE_FACTOR_PANEL; строк с настоящим пересечением 1; строк доказанно без пересечения 0; при равном результате NOT_SUPPORTED_FOR_NAMED_METRIC; при перевесе SUPPORTED_FOR_NAMED_METRIC; при доле 0 побеждает BETA, при доле 1 — ALPHA",
    "сравнение " + cardCrossoverEqualResults.ComparisonValidity +
        "; строк с настоящим пересечением " + cardCrossoverEqualResults.RowsWithRealCrossover +
        "; строк доказанно без пересечения " + cardCrossoverEqualResults.RowsCrossoverFree +
        "; при равном результате " + cardCrossoverEqualResults.HypothesisStatus +
        "; при перевесе " + cardCrossoverBetterResults.HypothesisStatus +
        "; при доле 0 побеждает " + cardCrossoverEqualResults.Rows[0].WinnerAtAlpha0 +
        ", при доле 1 — " + cardCrossoverEqualResults.Rows[0].WinnerAtAlpha1);

// ── 6. Writing the verdict into the evidence folder ─────────────────────────────────────────
// Writing a new file without an overwrite: an existing file of evidence is never touched.
static bool TryWriteNewFile(string path, string text)
{
    // A match of the name means a refusal to write and not a replacement of the content.
    if (File.Exists(path))
    {
        return false;
    }

    WriteLfText(path, text);
    return true;
}

// The refusals to write are gathered separately: they make the return code nonzero.
var refusedWrites = new List<string>();

var effectiveRecord = new Dictionary<string, object?>
{
    ["what_this_is_ru"] = "действующая запись наблюдений: единственный источник всех производных чисел ниже",
    ["files"] = fingerprintRows,
    ["fingerprints_match_correction_v1"] = allFingerprintsMatch,
    ["fingerprint_source_ru"] = "ожидаемые отпечатки прочитаны из поправки версии v1, а не заданы в коде: пересчёт идёт по тем же байтам, из которых выведен прежний вердикт",
    ["not_a_source_ru"] = "metrics.json, comparison.json, interpretation.json и status.json вердикта не задают: они приводятся только как историческая сверка",
};

var verdict = new Dictionary<string, object?>
{
    ["evaluator"] = "P3001VerdictFromObservations",
    ["evaluator_version"] = "v2",
    ["experiment"] = "P30-PRIMARY-01 / P30.1",
    ["train_operations"] = 0,
    ["readouts_performed"] = 0,
    ["what_this_is_ru"] = "заключение, выведенное из сохранённых наблюдений, а не из текста прежнего отчёта",
    ["effective_record"] = effectiveRecord,
    ["operation_counters_from_raw"] = new Dictionary<string, object?>
    {
        ["cold_before"] = coldReadouts,
        ["test_exam"] = examReadouts,
        ["train_control"] = trainControlReadouts,
        ["refusal_probe"] = refusalProbes,
        ["equivalence_check"] = equivalenceChecks,
        ["pairs_presented_to_corpus"] = pairsPresented,
        ["episodes_learned"] = episodesLearned,
        ["agree_with_historical_metrics_json"] = countersMatchHistorical,
    },
    ["corpus_learning_verdict"] = corpusLearning,
    ["alpha_comparison_verdict"] = panel,
    ["two_claims_are_separate_ru"] = "корпусное обучение и сравнение долей смешивания — разные утверждения: приобретённый навык не доказывает, что панель способна различить доли",
    ["controls"] = controls,
    ["all_controls_passed"] = allControlsPassed,
};

// The name of the verdict of version v2: the file of the verdict of the former run stays as it is.
var verdictPath = Path.Combine(evidenceRoot.Length > 0 ? evidenceRoot : resultRoot, "P3001-verdict-from-observations-v2.json");
if (noWrite)
{
    // The mode without writing: neither the evidence folder nor the file of the verdict is created.
    verdictPath = "(не записан: режим --no-write)";
}
else
{
    Directory.CreateDirectory(evidenceRoot);
    if (!TryWriteNewFile(verdictPath, JsonSerializer.Serialize(verdict, jsonOptions)))
    {
        // The refusal is remembered for the return code, and the path for the human output.
        refusedWrites.Add(verdictPath);
        verdictPath = "(не записан: файл уже существует и не перезаписывается)";
    }
}

// ── 7. Writing the amendment of version v2 next to the results of the host of the experiment ─────────
// The former receipts are not rewritten: this is a separate new file. The amendment of version
// v1 is only read here: the former verdict for the comparison is taken from it.
using var historicalInterpretation = JsonDocument.Parse(
    File.ReadAllText(Path.Combine(resultRoot, "interpretation.json")));
var historicalHypothesis = historicalInterpretation.RootElement
    .GetProperty("hypothesis_status").GetString();

// The former verdict of the amendment of version v1 is what the recomputation is compared with.
var correctionV1Fields = correctionV1Document.RootElement.GetProperty("corrected_fields");
var previousComparisonValidity = correctionV1Fields.GetProperty("comparison_validity").GetString();
var previousHypothesisStatus = correctionV1Fields.GetProperty("hypothesis_status").GetString();

// The protection from a regression: the verdict of THIS panel must stay the former one after the repair.
var verdictUnchanged =
    string.Equals(previousComparisonValidity, panel.ComparisonValidity, StringComparison.Ordinal) &&
    string.Equals(previousHypothesisStatus, panel.HypothesisStatus, StringComparison.Ordinal);

var correction = new Dictionary<string, object?>
{
    ["what_this_file_is"] =
        "Запись поправки версии v2 к выводу опыта P30.1. Эта поправка не отменяет поправку версии v1, " +
        "а продолжает её: v1 исправила прочтение вердикта по наблюдениям, v2 чинит сам вычислитель. " +
        "Ни один прежний файл не переписан: before.json, after.json, metrics.json, comparison.json, " +
        "interpretation.json, status.json и сама поправка v1 остаются как есть. Ни одной подгонки " +
        "корпуса, ни одного нового считывания и ни одного повторного прогона опыта не выполнялось: " +
        "вычислитель только прочитал уже сохранённые наблюдения.",
    ["correction_version"] = "v2",
    ["supersedes_nothing_ru"] = "поправка версии v1 остаётся действующей по своему предмету; v2 добавляет починку вычислителя и перемер вердикта на тех же байтах",
    ["produced_by"] = "verdict/VerdictFromObservations.csproj (P3001VerdictFromObservations), evaluator_version v2",
    ["effective_record"] = effectiveRecord,
    ["what_was_repaired_in_the_evaluator_ru"] = new[]
    {
        "Дефект: у вычислителя было всего два состояния. Признак «строка доказанно без пересечения» " +
        "равнялся «победитель одинаков на концах И перевесы строго положительны», а число строк «с " +
        "пересечением» считалось как «всего минус без пересечения». Из-за этого вычитания строка с " +
        "нулевым перевесом (все кандидаты с одинаковыми оценками) попадала в «с пересечением», и " +
        "панель из одних ничьих получала ярлык «различающая» — ровно тот исход, который карточка опыта запрещает.",
        "Починка: состояний стало три. Настоящим пересечением считается только строка, где победитель " +
        "при доле 0 и при доле 1 РАЗНЫЙ при строго положительных перевесах на обоих концах; такая строка " +
        "теперь считается прямым подсчётом, а не вычитанием. Ярлык «различающая» выдаётся лишь при хотя бы " +
        "одной такой строке. Панель, где ни на одной строке нет положительного перевеса ни на одном конце, " +
        "получает отдельное третье состояние «нет контраста из-за ничьей» и ярлык «различающая» не получает никогда.",
        "Признак «строка доказанно без пересечения» оставлен прежним и намеренно осторожным: нулевой " +
        "перевес доказанным отсутствием пересечения не считается. Добавлен третий счётчик строк, где не " +
        "доказано ни отсутствие пересечения, ни его наличие, чтобы такие строки больше не прятались внутри чужого числа.",
    },
    ["controls_added_ru"] = new[]
    {
        "CONTROL_4_EQUAL_PAIRS_NO_CONTRAST — отрицательный контроль равных пар: два кандидата с " +
        "составляющими (1,1) и (1,1). Постоянная ничья и неизменное правило ничьей настоящего пересечения " +
        "не дают, поэтому панель обязана получить «нет контраста». Контроль чувствителен к дефекту: против " +
        "непочиненного вычислителя он падает, потому что тот выдавал INFORMATIVE_FACTOR_PANEL и одну строку «с пересечением».",
        "CONTROL_5_CANDIDATE_LABEL_PERMUTATION — контроль перестановки обозначений кандидатов на уже " +
        "сохранённых оценках: порядок записи кандидатов обращается, подгонка корпуса не повторяется. " +
        "Проверяется, не решает ли исход порядок записи; на подложной ничьей показано, что выбор задаёт " +
        "правило имени, а не порядок записи.",
        "CONTROL_6_CARD_PATTERN_REAL_CROSSOVER — второй положительный контроль с настоящим пересечением " +
        "по образцу карточки: составляющие (2,0) против (0,2). Доля 0 выбирает одного кандидата, доля 1 — " +
        "другого; панель признаётся различающей, а подтверждение гипотезы выдаётся только при настоящем " +
        "перевесе по названной метрике.",
    },
    ["controls"] = controls,
    ["all_controls_passed"] = allControlsPassed,
    ["panel_verdict_remeasured_on_same_saved_observations"] = new Dictionary<string, object?>
    {
        ["what_this_is_ru"] = "вердикт панели пересчитан починенным вычислителем на тех же трёх файлах наблюдений, отпечатки которых записаны в поправке версии v1",
        ["fingerprints_match_correction_v1"] = allFingerprintsMatch,
        ["previous_comparison_validity"] = previousComparisonValidity,
        ["current_comparison_validity"] = panel.ComparisonValidity,
        ["previous_hypothesis_status"] = previousHypothesisStatus,
        ["current_hypothesis_status"] = panel.HypothesisStatus,
        ["verdict_unchanged"] = verdictUnchanged,
        ["verdict_unchanged_ru"] = verdictUnchanged
            ? "вердикт совпал с прежним: панель по-прежнему не способна различить долю смешивания, гипотеза по-прежнему открыта. Починка верный результат не сломала."
            : "вердикт НЕ совпал с прежним: это означает, что правка изменила верный результат, и её нужно разбирать, а не принимать.",
        ["rows_crossover_free"] = panel.RowsCrossoverFree,
        ["rows_with_real_crossover"] = panel.RowsWithRealCrossover,
        ["rows_not_proven_either_way"] = panel.RowsNotProvenEitherWay,
        ["exam_rows"] = panel.ExamRows,
        ["reason_ru"] = panel.ReasonRu,
    },
    ["defect_ru"] =
        "Прежний вывод записан рядом с наблюдениями, а не выведен из них. " +
        "interpretation.json объявляет «" + historicalHypothesis + "», то есть признаёт сравнение " +
        "действительным и лишь отказывает гипотезе. Но способность экзаменационной панели вообще " +
        "различить доли смешивания прежним прогоном числом не проверялась.",
    ["corrected_reading_ru"] =
        "По сохранённым составляющим кандидатов на всех " + panel.ExamRows + " экзаменационных " +
        "строках победитель при доле 0 и при доле 1 один и тот же, перевесы на обоих концах " +
        "строго положительны, а смесь линейна по доле. Значит разность очков победителя и любого " +
        "другого кандидата положительна на всём отрезке долей и победитель не меняется нигде. " +
        "Панель долю смешивания проверить не способна.",
    ["corrected_fields"] = new Dictionary<string, object?>
    {
        ["comparison_validity"] = panel.ComparisonValidity,
        ["hypothesis_status"] = panel.HypothesisStatus,
        ["superseded_hypothesis_status_historical"] = historicalHypothesis,
    },
    ["separate_corpus_learning_claim"] = new Dictionary<string, object?>
    {
        ["learning_status"] = corpusLearning.LearningStatus,
        ["reason_ru"] = corpusLearning.ReasonRu,
        ["boundary_ru"] = "это заключение о корпусном обучении и ТОЛЬКО о нём: оно не заменяет сравнение долей смешивания",
    },
    ["parameter_change_is_not_quality_ru"] =
        "Доля плеча A равна " + armAAlpha + ", доля плеча B равна " + armBAlpha + ": параметр " +
        "действительно изменён. Измеренная разница по названной метрике «" + namedMetric + "» " +
        "равна " + panel.MeasuredDifferenceOnNamedMetric + ". Сам по себе изменённый параметр " +
        "успехом полезного качества не является.",
    ["what_is_still_not_proven_ru"] = new[]
    {
        "не доказано, что обучаемая доля смешивания хуже или лучше постоянной: панель этого показать не может",
        "не доказан перенос на экзаменационные строки с настоящим пересечением — таких строк в наборе нет",
        "вычислитель не измерял механизм заново: он только прочитал сохранённые наблюдения",
        "починка вычислителя проверена на подложных наборах и на этой панели; на панели со смешанными строками (часть доказанно без пересечения, часть ничьи) поведение задано кодом и описано словами, но отдельным контролем не закрыто",
    },
    ["nothing_else_changes"] =
        "Ответы плеч, уроки, состояние корпуса, расходы, прежние расписки и поправка версии v1 этой поправкой не затрагиваются.",
};

var correctionPath = Path.Combine(resultRoot, "verdict-from-observations-correction-v2.json");
if (noWrite)
{
    // The mode without writing: the amendment is not created, only computed.
    correctionPath = "(не записана: режим --no-write)";
}
else if (!TryWriteNewFile(correctionPath, JsonSerializer.Serialize(correction, jsonOptions)))
{
    // The refusal is remembered for the return code, and the path for the human output.
    refusedWrites.Add(correctionPath);
    correctionPath = "(не записана: файл уже существует и не перезаписывается)";
}

// ── 8. The human output onto the screen ──────────────────────────────────────────
Console.OutputEncoding = new UTF8Encoding(false);
Console.WriteLine("Опыт: корпусное обучение и сравнение долей смешивания (хозяин P3001).");
Console.WriteLine("Обучения не выполнялось: прочитаны только сохранённые наблюдения.");
Console.WriteLine();
Console.WriteLine("Вывод 1 — корпусное обучение: " + corpusLearning.LearningStatus);
Console.WriteLine("  " + corpusLearning.ReasonRu);
Console.WriteLine();
Console.WriteLine("Вывод 2 — сравнение долей смешивания: " + panel.ComparisonValidity +
                  ", гипотеза " + panel.HypothesisStatus);
Console.WriteLine("  " + panel.ReasonRu);
Console.WriteLine("  строк доказанно без пересечения: " + panel.RowsCrossoverFree +
                  "; строк с настоящим пересечением: " + panel.RowsWithRealCrossover +
                  "; строк, где не доказано ни то, ни другое: " + panel.RowsNotProvenEitherWay +
                  "; всего строк: " + panel.ExamRows);
foreach (var row in panel.Rows)
{
    Console.WriteLine("  строка " + row.RowId + ": при доле 0 побеждает " + row.WinnerAtAlpha0 +
                      " с перевесом " + row.MarginAtAlpha0.ToString("F4") +
                      "; при доле 1 побеждает " + row.WinnerAtAlpha1 +
                      " с перевесом " + row.MarginAtAlpha1.ToString("F4") +
                      "; пересечения нет: " + row.CrossoverFreeByLinearity +
                      "; настоящее пересечение: " + row.RealCrossoverByWinnerChange);
}

// The protection from a regression is printed next to the verdict: the former value and the present one.
Console.WriteLine();
Console.WriteLine("Защита от регрессии на тех же сохранённых наблюдениях:");
Console.WriteLine("  отпечатки трёх файлов совпали с поправкой версии v1: " + allFingerprintsMatch);
Console.WriteLine("  было: " + previousComparisonValidity + ", гипотеза " + previousHypothesisStatus);
Console.WriteLine("  стало: " + panel.ComparisonValidity + ", гипотеза " + panel.HypothesisStatus);
Console.WriteLine("  вердикт этой панели не изменился: " + verdictUnchanged);

Console.WriteLine();
Console.WriteLine("Контроли вычислителя:");
foreach (var control in controls)
{
    Console.WriteLine("  " + (((bool)control["passed"]!) ? "пройден" : "НЕ ПРОЙДЕН") + ": " + control["meaning_ru"]);
    Console.WriteLine("    ожидалось: " + control["expected_ru"]);
    Console.WriteLine("    получено:  " + control["observed_ru"]);
}

Console.WriteLine();
Console.WriteLine("Файл вердикта: " + verdictPath);
Console.WriteLine("Файл поправки: " + correctionPath);

// A refusal to write because of a matching name is printed explicitly: this is not a silent replacement.
foreach (var refused in refusedWrites)
{
    Console.WriteLine("ОТКАЗ В ЗАПИСИ (файл уже существует и не перезаписывается): " + refused);
}

// A control that did not agree is a real failure of the evaluator and not a remark.
// A changed verdict of this panel is a mark that the edit broke a right
// result. A refusal to write is a failure too: the evidence is not created.
if (!allControlsPassed || !verdictUnchanged || refusedWrites.Count > 0)
{
    return 1;
}

return 0;
