// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The pure resolver of the effective result of experiment P31-PRIMARY-01 (P31.1).
//
// Why it is needed. The result of this experiment reads ambiguously: side by side live
// the historical fields of the writer with the wrong "27" and a mark about the nonconformity
// of the budget to the plan, and a separate amendment with the right separation of units.
// A reader cannot understand which numbers are in force. This resolver gives
// one answer to the question "which numbers are in force" and names where it took it from.
//
// There is not a single input-output operation here: the input receives already read
// raw numbers and already read amendments, the output is the effective result.
// Therefore exactly the same code computes both the real data of the host of the experiment and
// the forged sets of the acceptance controls.
//
// The order of the checks is deliberately exactly this:
//   1) the binding of the amendment to the SHA256 fingerprint of the raw data;
//   2) the compatibility of the readings with each other if there are several bound amendments;
//   3) the comparison of the numbers of the chosen amendment with the components of the raw data.
// If 2 and 3 were swapped, a dispute of two amendments about ONE AND THE SAME bytes
// would turn into a silent screening out of one of them, and exactly a silent choice
// must not be here.
//
// What is NOT here. The time of changing a file is not read at any outcome:
// the choice between two amendments is made only by an explicit rule or is not
// made at all. There is no training: not a single call of the mechanism, not a single
// new measurement, only a recomputation of the numbers already saved.

namespace P3101Effective;

/// <summary>
/// The number of lessons. A separate type is taken deliberately: exactly an addition of lessons to
/// calls gave the historical "27". Lessons cannot be added to calls by this
/// type: such an operation does not exist, and the error does not compile.
/// </summary>
public readonly record struct LessonCount(int Value)
{
    /// <summary>The unit of measure in words in a form that agrees with the number: «1 урок», «4 урока», «6 уроков» (the Russian forms of "lesson").</summary>
    public string UnitRu => RussianPlural.Pick(Value, "урок", "урока", "уроков");

    /// <summary>The unit of measure in the general form, for a column header where there is no number next to it.</summary>
    public string UnitRuGeneric => "уроков";
}

/// <summary>
/// The number of calls of the mechanism. A second separate type for the same reason:
/// calls are added only to calls.
/// </summary>
public readonly record struct QueryCount(int Value)
{
    /// <summary>The unit of measure in words in a form that agrees with the number: «21 обращение», «4 обращения», «25 обращений» (the Russian forms of "call").</summary>
    public string UnitRu => RussianPlural.Pick(Value, "обращение", "обращения", "обращений");

    /// <summary>The unit of measure in the general form, for a column header where there is no number next to it.</summary>
    public string UnitRuGeneric => "обращений";

    /// <summary>Only an addition of calls to calls is admissible.</summary>
    public static QueryCount operator +(QueryCount left, QueryCount right) => new(left.Value + right.Value);
}

/// <summary>
/// The agreement of a noun with a number in Russian. It is needed exactly here: all
/// this work exists for an unambiguous human reading, and a phrase of the form
/// «21 обращений» (a wrong form of "21 calls") reads as a misprint and undermines the trust in the rest of the text.
/// </summary>
public static class RussianPlural
{
    /// <summary>The choice of the form: «21 обращение», «4 обращения», «25 обращений», «11 обращений» (the Russian forms of "call").</summary>
    public static string Pick(int count, string one, string few, string many)
    {
        // The numbers from 11 to 14 always take the last form in spite of the last digit.
        var lastTwo = Math.Abs(count) % 100;

        // The exception for the teens is checked before the last digit.
        if (lastTwo is >= 11 and <= 14) return many;

        // The last digit decides the other cases.
        var last = Math.Abs(count) % 10;

        // A one gives the first form, a two to four the second, the rest the third.
        return last switch
        {
            1 => one,
            2 or 3 or 4 => few,
            _ => many
        };
    }
}

/// <summary>The fingerprint of one file of raw data: the path inside the results folder and the SHA256.</summary>
public sealed record RawFingerprint(string RelativePath, string Sha256);

/// <summary>
/// The immutable raw numbers of the run read from the acceptance documents of the writer.
/// This is the only source of the values themselves; the amendment does not invent them.
/// </summary>
public sealed record RawBudgetObservation(
    int PlannedLessons,
    int PlannedArmAQueries,
    int PlannedArmBQueries,
    int PlannedEmptyBColdQueries,
    int PlannedTotalQueries,
    int ActualLessons,
    int ActualArmAQueries,
    int ActualArmBQueries,
    int ActualEmptyBColdQueries,
    int ActualExtraQueriesOverBudget,
    int HistoricalBudgetActualTotalField,
    bool HistoricalBudgetMatchesPlanField,
    int HistoricalStatusBudgetInPlanField,
    IReadOnlyList<RawFingerprint> Fingerprints);

/// <summary>The numbers that the amendment declares to be in force. The resolver checks them and does not take them on trust.</summary>
public sealed record DeclaredReading(
    int Lessons,
    int QueriesInBudget,
    int QueriesOverBudget,
    bool BudgetMatchesPlan);

/// <summary>One amendment read from the disk: its binding to the raw data and the declared numbers.</summary>
public sealed record CorrectionCandidate(
    string FileName,
    string? DeclaredVersion,
    IReadOnlyList<RawFingerprint> BindsToRaw,
    DeclaredReading? Reading,
    string OwnSha256);

/// <summary>The categories of the binding of an amendment. Every outcome is named by words, there are no silent outcomes.</summary>
public enum CorrectionAdmissionClass
{
    /// <summary>There is no binding to the fingerprint of the raw data at all: this is a historical note and not an input of the resolver.</summary>
    UnboundHistoricalNote,

    /// <summary>There is a binding, but the fingerprint did not match the actual raw data: the amendment is a foreign one.</summary>
    BoundToForeignRawFingerprint,

    /// <summary>The binding is checked and matched: the amendment belongs to exactly these bytes.</summary>
    BoundToThisRaw
}

/// <summary>The decision about the binding of one amendment with a human explanation of the reason.</summary>
public sealed record CorrectionAdmission(
    string FileName,
    string? DeclaredVersion,
    CorrectionAdmissionClass Class,
    string ReasonRu);

/// <summary>The final categories of reading the result. Each is explicit, none means a guess.</summary>
public enum EffectiveStatus
{
    /// <summary>There is no amendment in force: only the historical fields of the writer are visible, and they are marked as historical.</summary>
    HistoricalOnlyNoCorrection,

    /// <summary>An amendment in force is accepted: the counters are derived from the raw data and separated by units.</summary>
    EffectiveFromCorrection,

    /// <summary>The only amendment found is bound to a foreign fingerprint and is rejected.</summary>
    RejectedForeignRawFingerprint,

    /// <summary>Two and more amendments to one and the same bytes give incompatible numbers: the resolver refuses to choose.</summary>
    RefusedAmbiguousCorrectionSet,

    /// <summary>The binding is right, but the numbers of the amendment dispute the components of the raw data.</summary>
    RejectedCorrectionContradictsRaw
}

/// <summary>The historical fields of the writer, shown with a mark and not hidden.</summary>
public sealed record HistoricalWriterField(
    string Where,
    string Field,
    string Value,
    string FieldClass,
    string WhyMisleadingRu);

/// <summary>The origin of the applied version of the amendment: by what exactly the numbers in force are received.</summary>
public sealed record AppliedProvenance(
    string CorrectionFileName,
    string? CorrectionVersion,
    string CorrectionSha256,
    IReadOnlyList<RawFingerprint> RawFiles,
    string SelectionRuleRu,
    string ComponentCheckRu);

/// <summary>
/// The effective result: one answer to the question "which numbers to read". The counters
/// are separated by types, the historical part is shown separately and is marked.
/// </summary>
public sealed record EffectiveResult(
    EffectiveStatus Status,
    string StatusRu,
    LessonCount? Lessons,
    QueryCount? QueriesInBudget,
    QueryCount? QueriesOverBudget,
    QueryCount? QueriesTotal,
    bool? BudgetMatchesPlan,
    AppliedProvenance? Applied,
    IReadOnlyList<CorrectionAdmission> Admissions,
    IReadOnlyList<HistoricalWriterField> HistoricalFields,
    bool FileTimestampsConsulted,
    string BoundaryRu);

/// <summary>
/// The resolver itself. One entry point: the raw data plus all amendments found
/// at the input, one effective result at the output.
/// </summary>
public static class EffectiveResultsResolver
{
    /// <summary>The rule of the choice among several compatible amendments is named explicitly and is recorded in the origin.</summary>
    public const string SelectionRuleRu =
        "старшая объявленная версия среди поправок с полностью совпадающим чтением; " +
        "при расхождении чтений выбор не делается вовсе, а объявляется отказ; " +
        "время изменения файла не читается ни при каком исходе";

    /// <summary>The boundary of the conclusion of this work: it redeclares nothing except the readability.</summary>
    public const string BoundaryRu =
        "разрешитель не заменяет ответы опыта и не отменяет факт четырёх дополнительных " +
        "обращений сверх бюджета: он только делает чтение однозначным";

    /// <summary>
    /// The main function. The raw data are immutable; an amendment is admitted only
    /// when it is bound to the fingerprint of EXACTLY these raw bytes.
    /// </summary>
    public static EffectiveResult Resolve(
        RawBudgetObservation raw,
        IReadOnlyList<CorrectionCandidate> corrections)
    {
        // The historical fields of the writer are always gathered: they are visible at any outcome.
        var historical = CollectHistoricalFields(raw);

        // Every amendment found receives its category of binding with an explanation.
        var admissions = new List<CorrectionAdmission>();

        // Only the amendments whose binding to these bytes is checked are accumulated separately.
        var bound = new List<CorrectionCandidate>();

        // A pass over all amendments found in the order of their NAMES: the time of a file is not read.
        foreach (var candidate in corrections.OrderBy(c => c.FileName, StringComparer.Ordinal))
        {
            // Step 1: only the binding to the fingerprint of the raw data is checked.
            var admission = AdmitBinding(raw, candidate);

            // The decision about this amendment gets into the report regardless of the outcome.
            admissions.Add(admission);

            // Only the amendments with a checked binding go into the further analysis.
            if (admission.Class == CorrectionAdmissionClass.BoundToThisRaw)
            {
                bound.Add(candidate);
            }
        }

        // The first case: there is not a single bound amendment.
        if (bound.Count == 0)
        {
            // An amendment rejected for a foreign fingerprint is an explicit refusal and not an absence of an amendment.
            var foreign = admissions.Any(a => a.Class == CorrectionAdmissionClass.BoundToForeignRawFingerprint);

            // The category of the outcome differs for these two cases.
            var status = foreign ? EffectiveStatus.RejectedForeignRawFingerprint : EffectiveStatus.HistoricalOnlyNoCorrection;

            // The verbal explanation of the outcome is written for a person and not for a machine.
            var statusRu = foreign
                ? "поправка привязана к чужому отпечатку сырых данных и отвергнута: действующих чисел нет"
                : "действующей поправки нет: показаны только исторические поля писателя, и они помечены историческими";

            // Without a bound amendment the counters in force are not given out at all, so as not to pass off the historical for the effective.
            return Without(status, statusRu, admissions, historical);
        }

        // The second case: there are several bound amendments, step 2, the comparison of their readings with each other.
        if (bound.Count > 1)
        {
            // The reading of the bound amendment first by name is taken as the standard of the comparison.
            var first = bound[0].Reading;

            // An amendment without a parsed reading can no longer be compared with another.
            var unreadable = bound.Any(c => c.Reading is null);

            // Any amendment whose reading differs by at least one number is considered incompatible.
            var incompatible = unreadable || bound.Skip(1).Any(c => !ReadingsEqual(first!, c.Reading!));

            // A divergence of the readings is an explicit refusal: a silent choice by the time of a file does not happen.
            if (incompatible)
            {
                // The list of the diverging readings is shown to a person as a whole.
                var listed = string.Join("; ", bound.Select(c => c.Reading is null
                    ? $"{c.FileName}: чтение не разобрано"
                    : $"{c.FileName}: уроков {c.Reading.Lessons}, обращений в бюджете {c.Reading.QueriesInBudget}, сверх бюджета {c.Reading.QueriesOverBudget}"));

                // The refusal is returned with an explanation and without any numbers in force.
                return Without(
                    EffectiveStatus.RefusedAmbiguousCorrectionSet,
                    "к одним и тем же сырым байтам привязаны несколько поправок с несовместимыми числами; " +
                    "выбор не делается, время изменения файла не читается: " + listed,
                    admissions,
                    historical);
            }

            // An amendment without a declared version cannot take part in the rule "the senior version".
            if (bound.Any(c => string.IsNullOrWhiteSpace(c.DeclaredVersion)))
            {
                // Without a declared version the rule of the choice is inapplicable, so again an explicit refusal.
                return Without(
                    EffectiveStatus.RefusedAmbiguousCorrectionSet,
                    "чтения совпадают, но у одной из поправок нет объявленной версии: " +
                    "правило выбора старшей версии неприменимо, выбор не делается",
                    admissions,
                    historical);
            }
        }

        // The choice of the applied amendment by an explicit rule: the senior declared version, then the name.
        var applied = bound
            .OrderByDescending(c => VersionOrder(c.DeclaredVersion))
            .ThenBy(c => c.FileName, StringComparer.Ordinal)
            .First();

        // Step 3: the numbers of the chosen amendment are compared with the components of the raw data.
        var contradiction = ContradictionAgainstRaw(raw, applied);

        // An amendment that disputes the acceptance document does not set numbers in force.
        if (contradiction is not null)
        {
            return Without(
                EffectiveStatus.RejectedCorrectionContradictsRaw,
                $"привязка поправки «{applied.FileName}» верна, но её числа спорят с сырыми данными: {contradiction}",
                admissions,
                historical);
        }

        // The numbers in force are taken FROM THE RAW DATA and not from the text of the amendment.
        var lessons = new LessonCount(raw.ActualLessons);

        // The calls within the budget are added up only of calls: two arms and the cold ones to the empty arm.
        var inBudget = new QueryCount(raw.ActualArmAQueries)
            + new QueryCount(raw.ActualArmBQueries)
            + new QueryCount(raw.ActualEmptyBColdQueries);

        // The calls above the budget are a separate value, it does not disappear and is not hidden.
        var overBudget = new QueryCount(raw.ActualExtraQueriesOverBudget);

        // The total of calls of the mechanisms is a sum of calls with calls, lessons do not enter here.
        var totalQueries = inBudget + overBudget;

        // The conformity of the budget to the plan compares calls with calls and lessons with lessons.
        var matchesPlan = inBudget.Value == raw.PlannedTotalQueries && lessons.Value == raw.PlannedLessons;

        // The origin records which version of the amendment exactly is applied and to which bytes it is bound.
        var provenance = new AppliedProvenance(
            applied.FileName,
            applied.DeclaredVersion,
            applied.OwnSha256,
            raw.Fingerprints,
            SelectionRuleRu,
            "числа поправки сошлись с составляющими сырых данных: уроки, три слагаемых обращений и обращения сверх бюджета");

        // The effective result: the typed counters plus the marked historical part next to them.
        return new EffectiveResult(
            EffectiveStatus.EffectiveFromCorrection,
            "действующее чтение получено по проверенной поправке; исторические поля писателя сохранены и помечены историческими",
            lessons,
            inBudget,
            overBudget,
            totalQueries,
            matchesPlan,
            provenance,
            admissions,
            historical,
            FileTimestampsConsulted: false,
            BoundaryRu);
    }

    /// <summary>An outcome without numbers in force: the historical part is visible and marked, the effective one is not claimed.</summary>
    private static EffectiveResult Without(
        EffectiveStatus status,
        string statusRu,
        IReadOnlyList<CorrectionAdmission> admissions,
        IReadOnlyList<HistoricalWriterField> historical) =>
        new(
            status,
            statusRu,
            Lessons: null,
            QueriesInBudget: null,
            QueriesOverBudget: null,
            QueriesTotal: null,
            BudgetMatchesPlan: null,
            Applied: null,
            admissions,
            historical,
            FileTimestampsConsulted: false,
            BoundaryRu);

    /// <summary>Step 1: the binding of one amendment to the SHA256 fingerprint of the actual raw data.</summary>
    private static CorrectionAdmission AdmitBinding(RawBudgetObservation raw, CorrectionCandidate candidate)
    {
        // An amendment without a binding block is a historical note and not an input of the resolver.
        if (candidate.BindsToRaw.Count == 0)
        {
            // Such a note stays readable but does not set numbers in force.
            return new CorrectionAdmission(
                candidate.FileName,
                candidate.DeclaredVersion,
                CorrectionAdmissionClass.UnboundHistoricalNote,
                "привязки к отпечатку сырых данных нет: файл читается как историческая заметка и действующих чисел не задаёт");
        }

        // The comparison of every declared binding with the actual fingerprint of the raw file.
        foreach (var boundTo in candidate.BindsToRaw)
        {
            // The actual fingerprint is looked for by the same relative path.
            var actual = raw.Fingerprints.FirstOrDefault(f =>
                string.Equals(f.RelativePath, boundTo.RelativePath, StringComparison.OrdinalIgnoreCase));

            // A binding to a file that is not among the raw data is a foreign binding.
            if (actual is null)
            {
                return new CorrectionAdmission(
                    candidate.FileName,
                    candidate.DeclaredVersion,
                    CorrectionAdmissionClass.BoundToForeignRawFingerprint,
                    $"поправка привязана к файлу «{boundTo.RelativePath}», которого среди сырых данных этого прогона нет");
            }

            // The fingerprint must match byte for byte: otherwise the amendment belongs to other data.
            if (!string.Equals(actual.Sha256, boundTo.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                return new CorrectionAdmission(
                    candidate.FileName,
                    candidate.DeclaredVersion,
                    CorrectionAdmissionClass.BoundToForeignRawFingerprint,
                    $"отпечаток «{boundTo.RelativePath}» в поправке {Shorten(boundTo.Sha256)}, " +
                    $"а у действительных сырых данных {Shorten(actual.Sha256)}: поправка относится к другим байтам");
            }
        }

        // The binding is checked completely: the amendment belongs to exactly these bytes.
        return new CorrectionAdmission(
            candidate.FileName,
            candidate.DeclaredVersion,
            CorrectionAdmissionClass.BoundToThisRaw,
            "отпечаток сырых данных совпал по всем заявленным файлам");
    }

    /// <summary>Step 3: the dispute of the chosen amendment with the components of the raw data, if there is one.</summary>
    private static string? ContradictionAgainstRaw(RawBudgetObservation raw, CorrectionCandidate candidate)
    {
        // An amendment without a parsed reading cannot set numbers in force.
        if (candidate.Reading is null)
        {
            return "в поправке нет разобранного блока действующего чтения";
        }

        // The sum of the three raw summands of calls is what the declared number is compared with.
        var expectedInBudget = raw.ActualArmAQueries + raw.ActualArmBQueries + raw.ActualEmptyBColdQueries;

        // A divergence over the lessons means that the amendment disputes the acceptance document.
        if (candidate.Reading.Lessons != raw.ActualLessons)
        {
            return $"объявлено уроков {candidate.Reading.Lessons}, а сырые данные дают {raw.ActualLessons}";
        }

        // A divergence over the calls within the budget is the same: the raw components are above the text of the amendment.
        if (candidate.Reading.QueriesInBudget != expectedInBudget)
        {
            return $"объявлено обращений в бюджете {candidate.Reading.QueriesInBudget}, " +
                   $"а сумма сырых составляющих даёт {expectedInBudget}";
        }

        // A divergence over the calls above the budget would hide the fact of four additional calls.
        if (candidate.Reading.QueriesOverBudget != raw.ActualExtraQueriesOverBudget)
        {
            return $"объявлено сверх бюджета {candidate.Reading.QueriesOverBudget} обращений, " +
                   $"а сырые данные дают {raw.ActualExtraQueriesOverBudget}";
        }

        // There is no dispute: the amendment agrees with the raw data in all three values.
        return null;
    }

    /// <summary>The assembly of the historical fields of the writer with a mark: they are always visible and are never rewritten.</summary>
    private static IReadOnlyList<HistoricalWriterField> CollectHistoricalFields(RawBudgetObservation raw)
    {
        // The sum of different units in one field is the main source of the ambiguity.
        var inBudget = raw.ActualArmAQueries + raw.ActualArmBQueries + raw.ActualEmptyBColdQueries;

        // Every historical field is shown with the place, the value, the mark of the category and an explanation.
        return new List<HistoricalWriterField>
        {
            new(
                "results/attempt-0001/metrics.json",
                "budget_actual.total",
                raw.HistoricalBudgetActualTotalField.ToString(),
                "ИСТОРИЧЕСКОЕ ПОЛЕ ПИСАТЕЛЯ",
                $"уроки сложены с обращениями в одно число; обращений в бюджете {inBudget}, " +
                $"уроков {raw.ActualLessons} — это разные единицы и складывать их нельзя"),
            new(
                "results/attempt-0001/metrics.json",
                "budget_matches_plan",
                raw.HistoricalBudgetMatchesPlanField ? "true" : "false",
                "ИСТОРИЧЕСКОЕ ПОЛЕ ПИСАТЕЛЯ",
                "отметка получена сравнением суммы разных единиц с числом обращений плана"),
            new(
                "results/attempt-0001/status.json",
                "budget_in_plan",
                raw.HistoricalStatusBudgetInPlanField.ToString(),
                "ИСТОРИЧЕСКОЕ ПОЛЕ ПИСАТЕЛЯ",
                "то же смешение единиц, перенесённое в итоговый статус прогона")
        };
    }

    /// <summary>A full match of two readings: a divergence in at least one number makes them incompatible.</summary>
    private static bool ReadingsEqual(DeclaredReading left, DeclaredReading right) =>
        left.Lessons == right.Lessons
        && left.QueriesInBudget == right.QueriesInBudget
        && left.QueriesOverBudget == right.QueriesOverBudget
        && left.BudgetMatchesPlan == right.BudgetMatchesPlan;

    /// <summary>The order of versions for the rule "the senior version": the number 3 is taken from a string of the form "v3".</summary>
    private static int VersionOrder(string? declared)
    {
        // An absent version is put below any declared one.
        if (string.IsNullOrWhiteSpace(declared)) return -1;

        // Only the digits are taken from the string of a version: "v2" turns into 2.
        var digits = new string(declared.Where(char.IsDigit).ToArray());

        // A string without digits is considered an absent version too.
        return digits.Length > 0 && int.TryParse(digits, out var parsed) ? parsed : -1;
    }

    /// <summary>The short record of a fingerprint for a human message about a refusal.</summary>
    private static string Shorten(string sha) => sha.Length <= 12 ? sha : sha[..12] + "…";
}
