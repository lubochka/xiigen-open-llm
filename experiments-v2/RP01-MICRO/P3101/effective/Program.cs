// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The launch of the resolver of the effective result of experiment P31-PRIMARY-01 (P31.1).
//
// The order of the work:
//   1) the immutable raw data of the run are read, a SHA256 fingerprint
//      is taken of every file;
//   2) all amendments found of the accounting of the budget are read;
//   3) the pure resolver gives one effective result;
//   4) five acceptance controls are performed on forged sets, by the same
//      functions by which the real data are computed;
//   5) the derived texts (the block of the report and the row of the index) are created BY THIS SAME
//      reader and not by a separate edit by hand.
//
// There is no training: not a single call of the mechanism of the experiment, not a single new
// measurement. The former receipts of the run are not rewritten and not deleted.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

using P3101Effective;

// The first argument is the root of the host of the experiment, the second the evidence folder of this work.
var hostRoot = args.Length > 0 ? args[0] : throw new ArgumentException("нужен корень хозяина опыта");
var evidenceRoot = args.Length > 1 ? args[1] : throw new ArgumentException("нужна папка улик");

// The root of the repository is computed from the host of the experiment: P3101 -> RP01-MICRO -> experiments-v2 -> root.
var repoRoot = Path.GetFullPath(Path.Combine(hostRoot, "..", "..", ".."));

// The folder with the former results of the run: only for reading.
var resultRoot = Path.Combine(hostRoot, "results", "attempt-0001");

// The folder of the forged acceptance sets: it lives in the evidence and does not touch the real data.
var fixtureRoot = Path.Combine(evidenceRoot, "fixtures");

// The single rules of writing the parsed output: string categories instead of numbers and Cyrillic without escaping.
var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    Converters = { new JsonStringEnumConverter() }
};

// A single writing of text: UTF-8 without a byte order mark and Unix line feeds.
static void WriteLfText(string path, string text)
{
    // Any carriage returns are removed, at the end there is exactly one line feed.
    var normalised = text.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n') + "\n";

    // The destination folder is created in advance so that the writing does not fail at the first run.
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);

    // The writing itself: the encoding is set explicitly, a byte order mark is not put.
    File.WriteAllText(path, normalised, new UTF8Encoding(false));
}

// The fingerprint of a file: it proves from which bytes exactly the effective reading is received.
static string Sha256Of(string path)
{
    // The file is opened as a stream so that the fingerprint is computed over the raw bytes without recoding.
    using var stream = File.OpenRead(path);

    // A hexadecimal record in lower case, the same form as in the neighbouring works.
    return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
}

// The reading of an integer field of a parsed document with a clear error when it is absent.
static int IntField(JsonElement parent, string name) =>
    parent.TryGetProperty(name, out var value)
        ? value.GetInt32()
        : throw new InvalidDataException($"в приёмном документе нет числового поля «{name}»");

// The reading of the immutable raw data of the run from the acceptance documents of the writer.
static RawBudgetObservation ReadRaw(string resultDir)
{
    // Both acceptance documents of the writer are opened only for reading.
    var metricsPath = Path.Combine(resultDir, "metrics.json");

    // The final status of the run carries a third historical field with the same mixing of units.
    var statusPath = Path.Combine(resultDir, "status.json");

    // The parsing of the counters of the run.
    using var metrics = JsonDocument.Parse(File.ReadAllText(metricsPath));

    // The parsing of the final status of the run.
    using var status = JsonDocument.Parse(File.ReadAllText(statusPath));

    // The assigned budget: how many lessons and calls were planned.
    var planned = metrics.RootElement.GetProperty("budget_planned");

    // The actual budget: how many lessons and calls really took place.
    var actual = metrics.RootElement.GetProperty("budget_actual");

    // The block of over-budget operations carries the number of additional calls.
    var over = metrics.RootElement.GetProperty("over_budget_operations");

    // The fingerprints of both raw files: exactly to them an amendment must be bound.
    var fingerprints = new List<RawFingerprint>
    {
        new("metrics.json", Sha256Of(metricsPath)),
        new("status.json", Sha256Of(statusPath))
    };

    // The assembled record of the raw observations: the values and the historical fields side by side.
    return new RawBudgetObservation(
        PlannedLessons: IntField(planned, "lessons"),
        PlannedArmAQueries: IntField(planned, "arm_A_queries"),
        PlannedArmBQueries: IntField(planned, "arm_B_queries"),
        PlannedEmptyBColdQueries: IntField(planned, "empty_B_cold_queries"),
        PlannedTotalQueries: IntField(planned, "total"),
        ActualLessons: IntField(actual, "lessons"),
        ActualArmAQueries: IntField(actual, "arm_A_queries"),
        ActualArmBQueries: IntField(actual, "arm_B_queries"),
        ActualEmptyBColdQueries: IntField(actual, "empty_B_cold_queries"),
        ActualExtraQueriesOverBudget: IntField(over, "total_extra_queries"),
        HistoricalBudgetActualTotalField: IntField(actual, "total"),
        HistoricalBudgetMatchesPlanField: metrics.RootElement.GetProperty("budget_matches_plan").GetBoolean(),
        HistoricalStatusBudgetInPlanField: IntField(status.RootElement, "budget_in_plan"),
        Fingerprints: fingerprints);
}

// The reading of all amendments found of the accounting of the budget next to the results of the run.
static IReadOnlyList<CorrectionCandidate> ReadCorrections(string resultDir)
{
    // The gathered candidates are returned to the resolver as a whole: it does the selection and not this reading.
    var found = new List<CorrectionCandidate>();

    // The names of the files are ordered by the alphabet: the time of changing a file is not read here.
    var files = Directory
        .EnumerateFiles(resultDir, "metrics-budget-correction*.json", SearchOption.TopDirectoryOnly)
        .OrderBy(Path.GetFileName, StringComparer.Ordinal);

    // The parsing of every amendment file found.
    foreach (var file in files)
    {
        // The source text of the amendment is needed both for the parsing and for its own fingerprint.
        using var document = JsonDocument.Parse(File.ReadAllText(file));

        // The declared version of the amendment; its absence is admissible too and will be taken into account by the resolver.
        var version = document.RootElement.TryGetProperty("correction_version", out var versionElement)
            ? versionElement.GetString()
            : null;

        // The block of the binding to the fingerprints of the raw data: without it the file is a historical note.
        var binds = new List<RawFingerprint>();

        // The parsing of the binding block if there is one.
        if (document.RootElement.TryGetProperty("binds_to_raw", out var bindsElement)
            && bindsElement.ValueKind == JsonValueKind.Array)
        {
            // Every line of the binding carries a relative path and an expected fingerprint.
            foreach (var item in bindsElement.EnumerateArray())
            {
                // The skipping of incomplete lines: such bindings certify nothing.
                if (!item.TryGetProperty("path", out var pathElement)) continue;

                // The fingerprint is obligatory: a binding without it is not a binding.
                if (!item.TryGetProperty("sha256", out var shaElement)) continue;

                // A complete binding line is added to the list.
                binds.Add(new RawFingerprint(pathElement.GetString() ?? "", shaElement.GetString() ?? ""));
            }
        }

        // The block of the declared effective reading: exactly it the resolver will compare with the raw data.
        DeclaredReading? reading = null;

        // The parsing of the declared reading if there is one.
        if (document.RootElement.TryGetProperty("declared_effective_reading", out var readingElement))
        {
            // The reading is assembled of four declared values.
            reading = new DeclaredReading(
                Lessons: IntField(readingElement, "lessons"),
                QueriesInBudget: IntField(readingElement, "queries_in_budget"),
                QueriesOverBudget: IntField(readingElement, "queries_over_budget"),
                BudgetMatchesPlan: readingElement.GetProperty("budget_matches_plan").GetBoolean());
        }

        // A ready candidate with its own fingerprint: it will get into the origin of the applied version.
        found.Add(new CorrectionCandidate(
            Path.GetFileName(file),
            version,
            binds,
            reading,
            Sha256Of(file)));
    }

    // All amendments found are passed to the resolver without a preliminary screening.
    return found;
}

// The writing of one forged set: copies of the raw files plus the given amendments.
static string BuildFixture(string fixtureDir, string realResultDir, IEnumerable<(string Name, string Json)> corrections)
{
    // A forged set repeats the layout of the host of the experiment so that it is read by the same code.
    var dir = Path.Combine(fixtureDir, "results", "attempt-0001");

    // The folder of a forged set is created anew at every run.
    Directory.CreateDirectory(dir);

    // The raw files are copied byte for byte: their fingerprints must match the real ones.
    File.Copy(Path.Combine(realResultDir, "metrics.json"), Path.Combine(dir, "metrics.json"), overwrite: true);

    // The second raw file is copied the same way.
    File.Copy(Path.Combine(realResultDir, "status.json"), Path.Combine(dir, "status.json"), overwrite: true);

    // The former amendments of the forged set are removed so that the run does not inherit foreign garbage.
    foreach (var stale in Directory.EnumerateFiles(dir, "metrics-budget-correction*.json"))
    {
        // Only a file inside a forged set in the evidence folder is deleted.
        File.Delete(stale);
    }

    // The amendments given by this control are written.
    foreach (var (name, json) in corrections)
    {
        // Every amendment is written with Unix line feeds, like the other stored documents.
        WriteLfText(Path.Combine(dir, name), json);
    }

    // The root of the forged host of the experiment is returned for a repeated reading by the same code.
    return fixtureDir;
}

// The blank of the text of an amendment for the forged sets: a binding plus a declared reading.
static string FixtureCorrectionJson(string version, string metricsSha, string statusSha, int lessons, int inBudget, int over, bool matches) =>
    $$"""
    {
      "what_this_file_is": "Подложная поправка приёмочного контроля. Настоящих данных опыта не касается.",
      "correction_version": "{{version}}",
      "binds_to_raw": [
        { "path": "metrics.json", "sha256": "{{metricsSha}}" },
        { "path": "status.json", "sha256": "{{statusSha}}" }
      ],
      "declared_effective_reading": {
        "lessons": {{lessons}},
        "queries_in_budget": {{inBudget}},
        "queries_over_budget": {{over}},
        "budget_matches_plan": {{(matches ? "true" : "false")}}
      }
    }
    """;

// ── Step 1-3: the real data ───────────────────────────────────────────────

// The evidence folder is created before any writing.
Directory.CreateDirectory(evidenceRoot);

// The raw observations of the real run.
var raw = ReadRaw(resultRoot);

// All amendments found of the real run.
var corrections = ReadCorrections(resultRoot);

// One effective result over the real data.
var effective = EffectiveResultsResolver.Resolve(raw, corrections);

// The effective result is saved into the evidence as a machine document.
WriteLfText(
    Path.Combine(evidenceRoot, "P3101-effective-results.json"),
    JsonSerializer.Serialize(new
    {
        what_this_file_is = "Действующее чтение результата опыта P31-PRIMARY-01 (P31.1), полученное одним разрешителем "
            + "из неизменяемых сырых данных и привязанной к их отпечатку поправки. Новых измерений нет, "
            + "обращений к механизму опыта ноль.",
        host = "experiments-v2/RP01-MICRO/P3101",
        resolver = "effective/EffectiveResults.csproj (P3101EffectiveResults)",
        effective
    }, jsonOptions));

// ── Step 4: five acceptance controls on forged sets ───────────────────

// The accumulator of the outcomes of the controls for a separate document of evidence.
var controls = new List<object>();

// The common mark of the success of all controls at once.
var allControlsPassed = true;

// The fingerprints of the raw files are needed by the forged sets for a right and for a foreign binding.
var metricsSha = raw.Fingerprints.First(f => f.RelativePath == "metrics.json").Sha256;

// The second fingerprint is for the same purpose.
var statusSha = raw.Fingerprints.First(f => f.RelativePath == "status.json").Sha256;

// The foreign fingerprint is built deterministically from a constant string: these are knowingly not the bytes of this run.
var foreignSha = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("чужой прогон"))).ToLowerInvariant();

// ── Control 1: without an amendment the historical fields are visible and marked ─────────────

// A forged set without a single amendment.
var c1Host = BuildFixture(Path.Combine(fixtureRoot, "control-1-no-correction"), resultRoot, Array.Empty<(string, string)>());

// The same reading code and the same resolver as on the real data.
var c1 = EffectiveResultsResolver.Resolve(ReadRaw(Path.Combine(c1Host, "results", "attempt-0001")), ReadCorrections(Path.Combine(c1Host, "results", "attempt-0001")));

// The expectation: the category "only historical", three historical fields and a mark on each.
var c1Pass = c1.Status == EffectiveStatus.HistoricalOnlyNoCorrection
    && c1.HistoricalFields.Count == 3
    && c1.HistoricalFields.All(f => f.FieldClass == "ИСТОРИЧЕСКОЕ ПОЛЕ ПИСАТЕЛЯ")
    && c1.Lessons is null && c1.QueriesInBudget is null;

// The outcome of the first control is recorded with the expectation and the observation side by side.
controls.Add(new
{
    control = "1. Без поправки исторические поля видны с пометкой",
    expected_ru = "разряд HistoricalOnlyNoCorrection; три исторических поля писателя показаны и каждое помечено; действующие счётчики не заявлены",
    observed_ru = c1.StatusRu,
    observed_status = c1.Status.ToString(),
    observed_historical_fields = c1.HistoricalFields,
    observed_effective_counters_absent = c1.Lessons is null && c1.QueriesInBudget is null,
    passed = c1Pass
});

// The common mark of success is updated after every control.
allControlsPassed &= c1Pass;

// ── Control 2: with a right amendment 6 / 21 / 4 / 25 come out ───────────

// The real data are already parsed above: the second control checks exactly them.
var c2Pass = effective.Status == EffectiveStatus.EffectiveFromCorrection
    && effective.Lessons?.Value == 6
    && effective.QueriesInBudget?.Value == 21
    && effective.QueriesOverBudget?.Value == 4
    && effective.QueriesTotal?.Value == 25
    && effective.BudgetMatchesPlan == true;

// The outcome of the second control with the observed numbers.
controls.Add(new
{
    control = "2. С правильной поправкой получаются 6 уроков / 21 обращение в бюджете / 4 сверх / 25 всего",
    expected_ru = "разряд EffectiveFromCorrection; уроков 6; обращений в бюджете 21; сверх бюджета 4; всего обращений 25",
    observed_ru = effective.StatusRu,
    observed_status = effective.Status.ToString(),
    observed_lessons = effective.Lessons?.Value,
    observed_queries_in_budget = effective.QueriesInBudget?.Value,
    observed_queries_over_budget = effective.QueriesOverBudget?.Value,
    observed_queries_total = effective.QueriesTotal?.Value,
    observed_applied = effective.Applied,
    passed = c2Pass
});

// The common mark of success is updated.
allControlsPassed &= c2Pass;

// ── Control 3: an amendment on a foreign fingerprint is rejected ─────────────────────

// A forged set with one amendment bound to knowingly foreign bytes.
var c3Host = BuildFixture(
    Path.Combine(fixtureRoot, "control-3-foreign-fingerprint"),
    resultRoot,
    new[] { ("metrics-budget-correction-v1.json", FixtureCorrectionJson("v1", foreignSha, foreignSha, 6, 21, 4, true)) });

// The same resolver on the forged set.
var c3 = EffectiveResultsResolver.Resolve(ReadRaw(Path.Combine(c3Host, "results", "attempt-0001")), ReadCorrections(Path.Combine(c3Host, "results", "attempt-0001")));

// The expectation: an explicit refusal by a foreign fingerprint and a full absence of numbers in force.
var c3Pass = c3.Status == EffectiveStatus.RejectedForeignRawFingerprint
    && c3.Admissions.Any(a => a.Class == CorrectionAdmissionClass.BoundToForeignRawFingerprint)
    && c3.Lessons is null && c3.QueriesInBudget is null && c3.QueriesTotal is null;

// The outcome of the third control with the reason of the refusal.
controls.Add(new
{
    control = "3. Поправка, привязанная к чужому отпечатку сырых данных, отвергается",
    expected_ru = "разряд RejectedForeignRawFingerprint; причина называет оба отпечатка; действующие счётчики не заявлены",
    observed_ru = c3.StatusRu,
    observed_status = c3.Status.ToString(),
    observed_admissions = c3.Admissions,
    observed_effective_counters_absent = c3.Lessons is null && c3.QueriesInBudget is null && c3.QueriesTotal is null,
    foreign_sha_used = foreignSha,
    real_metrics_sha = metricsSha,
    passed = c3Pass
});

// The common mark of success is updated.
allControlsPassed &= c3Pass;

// ── Control 4: two incompatible amendments are not chosen by the time of a file ───

// A forged set with two bound amendments that dispute about the numbers.
var c4Host = BuildFixture(
    Path.Combine(fixtureRoot, "control-4-incompatible-pair"),
    resultRoot,
    new[]
    {
        ("metrics-budget-correction-v1.json", FixtureCorrectionJson("v1", metricsSha, statusSha, 6, 21, 4, true)),
        ("metrics-budget-correction-v2.json", FixtureCorrectionJson("v2", metricsSha, statusSha, 6, 25, 0, true))
    });

// The folder of the forged set is needed once more to set the time of the change.
var c4Dir = Path.Combine(c4Host, "results", "attempt-0001");

// The time of the change is set DELIBERATELY: the disputed amendment is made the freshest.
File.SetLastWriteTimeUtc(Path.Combine(c4Dir, "metrics-budget-correction-v1.json"), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

// Exactly the amendment whose numbers are wrong becomes the newest.
File.SetLastWriteTimeUtc(Path.Combine(c4Dir, "metrics-budget-correction-v2.json"), new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));

// The same resolver on a forged set with a knowingly different time of the files.
var c4 = EffectiveResultsResolver.Resolve(ReadRaw(c4Dir), ReadCorrections(c4Dir));

// The expectation: an explicit refusal and not a silent choice of the freshest amendment.
var c4Pass = c4.Status == EffectiveStatus.RefusedAmbiguousCorrectionSet
    && c4.Applied is null
    && c4.Lessons is null && c4.QueriesInBudget is null
    && c4.FileTimestampsConsulted == false;

// The outcome of the fourth control together with a proof that the time of the files differed.
controls.Add(new
{
    control = "4. Две несовместимые поправки не выбираются молча по времени файла",
    expected_ru = "разряд RefusedAmbiguousCorrectionSet; применённая поправка отсутствует; действующие счётчики не заявлены; "
        + "при этом время изменения двух файлов намеренно различно и самой свежей сделана поправка с неверными числами",
    observed_ru = c4.StatusRu,
    observed_status = c4.Status.ToString(),
    observed_applied_is_null = c4.Applied is null,
    observed_effective_counters_absent = c4.Lessons is null && c4.QueriesInBudget is null,
    fixture_mtime_v1_utc = File.GetLastWriteTimeUtc(Path.Combine(c4Dir, "metrics-budget-correction-v1.json")).ToString("o", CultureInfo.InvariantCulture),
    fixture_mtime_v2_utc = File.GetLastWriteTimeUtc(Path.Combine(c4Dir, "metrics-budget-correction-v2.json")).ToString("o", CultureInfo.InvariantCulture),
    newest_file_ru = "metrics-budget-correction-v2.json (числа 6/25/0 — неверные)",
    passed = c4Pass
});

// The common mark of success is updated.
allControlsPassed &= c4Pass;

// ── Control 5: a compatible pair is chosen by AN EXPLICIT rule and not by time ───

// A forged set with two bound amendments whose numbers match completely.
var c5Host = BuildFixture(
    Path.Combine(fixtureRoot, "control-5-compatible-pair-explicit-rule"),
    resultRoot,
    new[]
    {
        ("metrics-budget-correction-v1.json", FixtureCorrectionJson("v1", metricsSha, statusSha, 6, 21, 4, true)),
        ("metrics-budget-correction-v2.json", FixtureCorrectionJson("v2", metricsSha, statusSha, 6, 21, 4, true))
    });

// The folder of the forged set is needed to set the time of the change.
var c5Dir = Path.Combine(c5Host, "results", "attempt-0001");

// The time is set AGAINST the rule: the junior version is made the freshest.
File.SetLastWriteTimeUtc(Path.Combine(c5Dir, "metrics-budget-correction-v1.json"), new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));

// The senior version is made the oldest by time.
File.SetLastWriteTimeUtc(Path.Combine(c5Dir, "metrics-budget-correction-v2.json"), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

// The same resolver on a compatible pair.
var c5 = EffectiveResultsResolver.Resolve(ReadRaw(c5Dir), ReadCorrections(c5Dir));

// The expectation: the SENIOR version is chosen although by the time of the file the junior one is newer.
var c5Pass = c5.Status == EffectiveStatus.EffectiveFromCorrection
    && c5.Applied?.CorrectionVersion == "v2"
    && c5.Applied?.CorrectionFileName == "metrics-budget-correction-v2.json"
    && c5.QueriesInBudget?.Value == 21;

// The outcome of the fifth control: it shows that the rule of the choice is exactly an explicit one.
controls.Add(new
{
    control = "4-бис. Совместимая пара выбирается явным правилом старшей версии, а не временем файла",
    expected_ru = "разряд EffectiveFromCorrection; применена версия v2, хотя по времени изменения новее файл версии v1",
    observed_ru = c5.StatusRu,
    observed_status = c5.Status.ToString(),
    observed_applied_version = c5.Applied?.CorrectionVersion,
    observed_applied_file = c5.Applied?.CorrectionFileName,
    observed_selection_rule = c5.Applied?.SelectionRuleRu,
    fixture_mtime_v1_utc = File.GetLastWriteTimeUtc(Path.Combine(c5Dir, "metrics-budget-correction-v1.json")).ToString("o", CultureInfo.InvariantCulture),
    fixture_mtime_v2_utc = File.GetLastWriteTimeUtc(Path.Combine(c5Dir, "metrics-budget-correction-v2.json")).ToString("o", CultureInfo.InvariantCulture),
    newest_file_ru = "metrics-budget-correction-v1.json (младшая версия)",
    passed = c5Pass
});

// The common mark of success is updated.
allControlsPassed &= c5Pass;

// All outcomes of the controls are saved in a separate document of evidence.
WriteLfText(
    Path.Combine(evidenceRoot, "P3101-acceptance-controls.json"),
    JsonSerializer.Serialize(new
    {
        what_this_file_is = "Исходы приёмочных контролей разрешителя действующего результата опыта P31-PRIMARY-01. "
            + "Подложные наборы лежат в fixtures/ и настоящих данных опыта не касаются. "
            + "Время изменения файлов в подложных наборах выставлено намеренно, чтобы доказать: разрешитель его не читает.",
        all_passed = allControlsPassed,
        controls
    }, jsonOptions));

// ── Step 5: the derived texts are created BY THIS SAME reader ───────────────────

// The derived texts make sense only with an accepted effective reading.
var derivedApplied = false;

// The mark of the agreement of the row of the index with the effective reading.
var indexAgrees = false;

// The observation over the row of the index for the report to a person.
var indexObservation = "строка индекса не проверялась: действующее чтение не получено";

// The derived texts are built only from the effective counters already received.
if (effective.Status == EffectiveStatus.EffectiveFromCorrection
    && effective.Lessons is { } lessonsValue
    && effective.QueriesInBudget is { } inBudgetValue
    && effective.QueriesOverBudget is { } overBudgetValue
    && effective.QueriesTotal is { } totalValue)
{
    // A single human phrase about the budget assembled from the effective counters.
    var budgetSentence =
        $"Бюджет по действующему чтению: {lessonsValue.Value} {lessonsValue.UnitRu} и "
        + $"{inBudgetValue.Value} {inBudgetValue.UnitRu} из {raw.PlannedTotalQueries} "
        + $"({raw.ActualArmAQueries} к плечу A + {raw.ActualArmBQueries} к плечу B + {raw.ActualEmptyBColdQueries} холодных к пустому плечу B); "
        + $"сверх бюджета {overBudgetValue.Value} {overBudgetValue.UnitRu} двумя перечисленными контролями; "
        + $"всего обращений к механизмам {totalValue.Value}.";

    // The rows of the historical fields for the derived texts, with a mark, without rewriting.
    var historicalSentence = "Исторические поля писателя сохранены как исторические: "
        + string.Join(", ", effective.HistoricalFields.Select(f => $"`{f.Field}`={f.Value} ({f.Where})"))
        + ".";

    // A ready block for the report: it is marked as created by the resolver.
    var reportBlock = new StringBuilder();

    // The opening label of the block: by it the block is found at a repeated run.
    reportBlock.AppendLine("<!-- ДЕЙСТВУЮЩЕЕ-ЧТЕНИЕ-РАЗРЕШИТЕЛЬ:НАЧАЛО -->");

    // The title of the section.
    reportBlock.AppendLine("## Действующее чтение учёта бюджета");

    // An empty line after the title.
    reportBlock.AppendLine();

    // The origin of the block itself: it is created by a program and not by an edit by hand.
    reportBlock.AppendLine("Этот раздел создан разрешителем действующего результата "
        + "(`effective/EffectiveResults.csproj`) и обновляется только им. Прежние поля писателя ниже и выше "
        + "по тексту не переписаны и не удалены.");

    // An empty line before the table.
    reportBlock.AppendLine();

    // The header of the table of the effective counters.
    reportBlock.AppendLine("| Действующий счётчик | Значение | Единица |");

    // The separator of the table.
    reportBlock.AppendLine("|---|---|---|");

    // The row of the lessons; the general form stands in the unit column because there is no number next to it.
    reportBlock.AppendLine($"| Уроков | **{lessonsValue.Value}** | {lessonsValue.UnitRuGeneric} |");

    // The row of the calls within the budget.
    reportBlock.AppendLine($"| Обращений в бюджете | **{inBudgetValue.Value}** из {raw.PlannedTotalQueries} | {inBudgetValue.UnitRuGeneric} |");

    // The row of the calls above the budget.
    reportBlock.AppendLine($"| Обращений сверх бюджета | **{overBudgetValue.Value}** | {overBudgetValue.UnitRuGeneric} |");

    // The row of the total number of calls.
    reportBlock.AppendLine($"| Всего обращений к механизмам | **{totalValue.Value}** | {totalValue.UnitRuGeneric} |");

    // An empty line after the table.
    reportBlock.AppendLine();

    // A human phrase about the budget.
    reportBlock.AppendLine(budgetSentence);

    // An empty line.
    reportBlock.AppendLine();

    // The header of the table of the historical fields.
    reportBlock.AppendLine("| Историческое поле писателя | Где | Значение | Почему не действующее |");

    // The separator of the table of the historical fields.
    reportBlock.AppendLine("|---|---|---|---|");

    // The rows of the historical fields with a mark of the category.
    foreach (var field in effective.HistoricalFields)
    {
        // Every historical field is shown as a whole and is marked as historical.
        reportBlock.AppendLine($"| `{field.Field}` — {field.FieldClass} | {field.Where} | {field.Value} | {field.WhyMisleadingRu} |");
    }

    // An empty line before the origin.
    reportBlock.AppendLine();

    // The origin of the applied version of the amendment.
    reportBlock.AppendLine($"Применена поправка `{effective.Applied!.CorrectionFileName}` версии "
        + $"{effective.Applied.CorrectionVersion}, отпечаток поправки `{effective.Applied.CorrectionSha256}`. "
        + "Она привязана к отпечаткам сырых данных: "
        + string.Join(", ", effective.Applied.RawFiles.Select(f => $"`{f.RelativePath}` = `{f.Sha256}`"))
        + $". Правило выбора: {effective.Applied.SelectionRuleRu}. Сверка с сырыми данными: {effective.Applied.ComponentCheckRu}.");

    // An empty line before the boundary of the conclusion.
    reportBlock.AppendLine();

    // The boundary of the conclusion of this work, written by the same reader.
    reportBlock.AppendLine($"**Граница:** {effective.BoundaryRu}. Обращений к модели ноль, новых измерений ноль.");

    // The closing label of the block.
    reportBlock.AppendLine("<!-- ДЕЙСТВУЮЩЕЕ-ЧТЕНИЕ-РАЗРЕШИТЕЛЬ:КОНЕЦ -->");

    // The path of the report of the host of the experiment.
    var reportPath = Path.Combine(resultRoot, "report.md");

    // The present text of the report is read as a whole so as to lose nothing of it.
    var reportText = File.ReadAllText(reportPath).Replace("\r\n", "\n").Replace("\r", "\n");

    // The opening label to look for an already created block.
    const string beginMark = "<!-- ДЕЙСТВУЮЩЕЕ-ЧТЕНИЕ-РАЗРЕШИТЕЛЬ:НАЧАЛО -->";

    // The closing label to look for an already created block.
    const string endMark = "<!-- ДЕЙСТВУЮЩЕЕ-ЧТЕНИЕ-РАЗРЕШИТЕЛЬ:КОНЕЦ -->";

    // The position of the opening label in the present text of the report.
    var beginAt = reportText.IndexOf(beginMark, StringComparison.Ordinal);

    // The position of the closing label in the present text of the report.
    var endAt = reportText.IndexOf(endMark, StringComparison.Ordinal);

    // The new text of the report: either an appended block or one replaced between the labels.
    string updatedReport;

    // The first run: there is no block yet, it is appended to the end and deletes nothing.
    if (beginAt < 0 || endAt < 0 || endAt < beginAt)
    {
        // The block is added to the end of the report through an empty line.
        updatedReport = reportText.TrimEnd('\n') + "\n\n" + reportBlock.ToString().TrimEnd('\n') + "\n";
    }
    else
    {
        // A repeated run: only the content between the labels is replaced, the rest of the report is not touched.
        updatedReport = reportText[..beginAt] + reportBlock.ToString().TrimEnd('\n') + reportText[(endAt + endMark.Length)..];
    }

    // The report is saved by the same rule of writing as the other documents.
    WriteLfText(reportPath, updatedReport);

    // The derived block of the report is recognized as applied.
    derivedApplied = true;

    // The derived row of the index is assembled by the same reader from the same counters.
    var indexRowSentence = budgetSentence + " " + historicalSentence;

    // The path of the index of execution: it is opened ONLY for reading, writing into the cards is forbidden.
    var indexPath = Path.Combine(repoRoot, "docs", "plans", "replanning-possible-diffs", "experimets", "cards", "00-execution-index.md");

    // The check of the agreement of the present row of the index with the effective reading.
    if (File.Exists(indexPath))
    {
        // The row of the index that belongs to this experiment is looked for.
        var indexRow = File.ReadLines(indexPath).FirstOrDefault(l => l.Contains("P31-PRIMARY-01", StringComparison.Ordinal));

        // If the row is found, three values assembled from the effective counters are checked in it.
        if (indexRow is not null)
        {
            // The required pieces of text are built from the counters themselves and not written in advance.
            var needLessons = $"{lessonsValue.Value} {lessonsValue.UnitRu}";

            // The second required piece is the calls within the budget of the assigned ones.
            var needQueries = $"{inBudgetValue.Value} {inBudgetValue.UnitRu} из {raw.PlannedTotalQueries}";

            // The third required piece is the calls above the budget.
            var needOver = $"сверх бюджета {overBudgetValue.Value} {overBudgetValue.UnitRu}";

            // An agreement means that all three pieces are present in the row of the index.
            indexAgrees = indexRow.Contains(needLessons, StringComparison.Ordinal)
                && indexRow.Contains(needQueries, StringComparison.Ordinal)
                && indexRow.Contains(needOver, StringComparison.Ordinal);

            // The observation is recorded in human words for the report.
            indexObservation = indexAgrees
                ? $"строка указателя уже несёт действующие числа: «{needLessons}», «{needQueries}», «{needOver}»"
                : $"строка указателя НЕ несёт одного из действующих кусков: «{needLessons}», «{needQueries}», «{needOver}»";
        }
        else
        {
            // The absence of a row of the experiment in the index is recorded directly too.
            indexObservation = "строка опыта P31-PRIMARY-01 в указателе исполнения не найдена";
        }
    }
    else
    {
        // The absence of the index itself is recorded directly.
        indexObservation = "файл указателя исполнения не найден по ожидаемому пути";
    }

    // The derived row of the index and its comparison are saved into the evidence.
    WriteLfText(
        Path.Combine(evidenceRoot, "P3101-index-row-effective.md"),
        "# Производная строка указателя для опыта P31-PRIMARY-01\n\n"
        + "Текст ниже создан разрешителем действующего результата из тех же счётчиков, что и блок отчёта.\n\n"
        + indexRowSentence + "\n\n"
        + "## Сверка с нынешней строкой указателя\n\n"
        + $"Путь указателя: `docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md` (только чтение).\n\n"
        + $"Согласие: {(indexAgrees ? "ДА" : "НЕТ")}. {indexObservation}.\n\n"
        + "Граница записи: папка карточек в этой работе не изменяется. "
        + "Если согласия нет, строку указателя обновляет владелец карточек этим же текстом.\n");
}

// ── The outcome ────────────────────────────────────────────────────────────────────

// A human summary into the journal of the run: what came out and what proves it.
Console.WriteLine($"действующее чтение: {effective.Status}");

// The effective counters are printed separately, as they are stored.
Console.WriteLine($"уроков: {effective.Lessons?.Value.ToString() ?? "не заявлено"}; "
    + $"обращений в бюджете: {effective.QueriesInBudget?.Value.ToString() ?? "не заявлено"}; "
    + $"сверх бюджета: {effective.QueriesOverBudget?.Value.ToString() ?? "не заявлено"}; "
    + $"всего обращений: {effective.QueriesTotal?.Value.ToString() ?? "не заявлено"}");

// The outcome of every control is printed in a separate line.
foreach (var control in controls)
{
    // The parsed form of the outcome of a control is printed.
    Console.WriteLine("контроль -> " + JsonSerializer.Serialize(control, new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    }));
}

// The state of the derived texts is printed separately.
Console.WriteLine($"блок отчёта создан разрешителем: {(derivedApplied ? "да" : "нет")}");

// The state of the comparison of the row of the index is printed separately.
Console.WriteLine($"строка указателя согласна с действующим чтением: {(indexAgrees ? "да" : "нет")}; {indexObservation}");

// The return code: zero only when all controls passed, the derived ones are applied and the index agrees.
var success = allControlsPassed && derivedApplied && indexAgrees;

// The final line for a person.
Console.WriteLine($"итог: {(success ? "все приёмки пройдены" : "есть непройденная приёмка")}");

// A nonzero return code must be visible outside.
return success ? 0 : 9;
