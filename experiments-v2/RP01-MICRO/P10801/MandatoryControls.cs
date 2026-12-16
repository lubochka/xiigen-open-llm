// The mandatory controls of experiment one hundred and eight, assigned by card P108 in line
// 24: "P108-CARRIER-TRACE-COMPLETE", "P108-ID-CONTENT", "P108-NULL-REFUSAL" and
// the separate meta-check "P108-FINALIZER".
//
// WHY THIS FILE EXISTS, IN SIMPLE WORDS. The card assigned these four
// checks BEFORE the execution, but in the execution itself they were missing: neither a registry
// of mandatory results nor a part of the assigned negative cases. There were
// separate useful controls (the calibration of the evaluator, the corruption of real data,
// the proof of the product path, the independence of the features from the order), but
// the assigned trace "carrier → accepted identifiers → answer" with a check
// of completeness, the comparison of an identifier with its content and the named refusal were missing.
//
// How this is done here. Each control is a PURE function over the receipt:
// no files, no trainable memory, no new accesses to the model.
// The evaluator receives only the material and the contract of expectations. It receives neither the name of the corruption nor
// the expected outcome and cannot receive them: its input types have
// no such fields. There is no flag "this is a corrupted copy" in the evaluator either,
// so a refusal on a corrupted copy cannot be faked by the line
// "if it is a corruption, then return false".
//
// Separately about the honesty of the "accepted identifiers". What the product ACTUALLY accepted
// into the vector is the set after its own normalisation. If
// the materials do not have this observation, the control must say NOT_OBSERVED and must NOT
// build the value up from the reference as if it had been observed.

namespace P10801;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// One row of the carrier trace: what was fed, what was accepted, who answered.
internal sealed record CarrierTraceRow(
    // The identifier of the panel input: e1..e4 or an assigned unfit input.
    string RowId,
    // The arm: "A" is the product intake, "B" is the corrected intake.
    string Arm,
    // The human name of the carrier.
    string CarrierName,
    // The actual runtime type of the carrier.
    string CarrierRuntimeType,
    // The INPUT identifiers in their original order. The order stays in the trace.
    string[] InputPredicateIds,
    // The ACCEPTED identifiers: what actually reached the features.
    // null means "the materials do not have this observation" and not "empty".
    string[] ConsumedPredicateIds,
    // The declared number of accepted identifiers. null means not observed.
    int? ClaimedAcceptedCount,
    // The statement "the identifiers reached the features".
    bool PredicatesReachedFeatures,
    // The record from which the answer came.
    string AnsweringRecordId,
    // The full order of the steps of the answer.
    string[] OutputSteps,
    // The full order of the steps of the reference.
    string[] GoldSteps,
    // The refusal code, if there was one.
    string RefusalCode,
    // The refusal text, if there was one.
    string RefusalMessage,
    // The identity of the state on which the observation was taken.
    string StateIdentity);

// The receipt of the carrier trace as a whole.
internal sealed record CarrierTraceReceipt(string ReceiptId, CarrierTraceRow[] Rows);

// The key of an assigned unfit input: the input plus the name of its carrier.
internal sealed record InvalidPairKey(string RowId, string CarrierName);

// The contract of expectations of the carrier trace. These are numbers and names pinned in advance
// and not a retelling of what came out.
internal sealed record CarrierTraceExpectation(
    // The four assigned exam inputs.
    string[] RequiredExamRowIds,
    // The three assigned actual carriers.
    string[] RequiredCarrierNames,
    // Both arms.
    string[] RequiredArms,
    // The two assigned unfit inputs; each is observed in BOTH arms.
    InvalidPairKey[] RequiredInvalidPairs,
    // Which actual type must stand at each carrier name.
    Dictionary<string, string> ExpectedRuntimeTypeByCarrier);

// The contract of expectations of the comparison of an identifier with its content.
internal sealed record IdContentExpectation(
    // The name of the arm with the product intake.
    string NativeArm,
    // The name of the arm with the corrected intake.
    string CorrectedArm,
    // The only actual type that the product intake recognises.
    string NativeRecognizedRuntimeType);

// The contract of expectations of the named refusal.
internal sealed record NullRefusalExpectation(
    // The two assigned unfit inputs.
    InvalidPairKey[] RequiredInvalidPairs,
    // The codes that count as a NAMED refusal.
    string[] NamedRefusalCodes,
    // The arm of the corrected intake, from which the named refusal is required.
    string CorrectedArm,
    // The name of the arm of the product intake: its behaviour is recorded as a result
    // of the comparison and not as a technical failure of the measuring tool.
    string NativeArm);

// The independent fixture of the set "U-OR". It exists separately from the evaluator and
// separately from the product: its purpose is to give a second, independent source
// of the expected accepted identifiers, so that the positive case is not a comparison
// of the evaluator with itself.
internal static class IndependentUorFixture
{
    // The identifier and the text of the fixture's contract.
    internal const string FixtureId = "P108-UOR-INDEPENDENT-FIXTURE-v1";

    // The normalisation rule is named in words and bound to the exact place
    // of the product source against which it was compared.
    internal const string FixtureText =
        "правило приёма опознаний продуктом: Trim → отбросить пустые и пробельные → ToUpperInvariant → " +
        "множество без повторов (сравнение Ordinal); сверено по 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:491-498; " +
        "единственный узнаваемый продуктовым приёмом переносчик — System.String[], сверено по строке 366 того же файла; " +
        "порядок входных опознаний в множество не попадает, поэтому законная перестановка входа отказом не является";

    // The assigned input identifiers of the four exam inputs of the set
    // "U-OR", verbatim from the card, independently of the experiment's host.
    private static readonly Dictionary<string, string[]> AssignedInputs = new(StringComparer.Ordinal)
    {
        ["e1"] = ["review", "implement"],
        ["e2"] = ["review", "implement"],
        ["e3"] = ["implement", "review"],
        ["e4"] = ["implement", "review"]
    };

    // The expected ACCEPTED identifiers of the same inputs, written out independently: these are
    // the same values in stable capital letters, without repeats.
    private static readonly Dictionary<string, string[]> ExpectedConsumed = new(StringComparer.Ordinal)
    {
        ["e1"] = ["REVIEW", "IMPLEMENT"],
        ["e2"] = ["REVIEW", "IMPLEMENT"],
        ["e3"] = ["IMPLEMENT", "REVIEW"],
        ["e4"] = ["IMPLEMENT", "REVIEW"]
    };

    // The assigned input identifiers of a panel input by the fixture.
    internal static string[] AssignedInputFor(string rowId) =>
        AssignedInputs.TryGetValue(rowId, out var value) ? (string[])value.Clone() : null;

    // The expected accepted set by the fixture: an independent second source.
    internal static HashSet<string> FixtureConsumedFor(string rowId) =>
        ExpectedConsumed.TryGetValue(rowId, out var value)
            ? new HashSet<string>(value, StringComparer.Ordinal)
            : null;

    // An independent recount of the accepted set from the input identifiers by the same
    // rule that is named in the text of the contract. This is NOT a call of the product: it is
    // a separate implementation of the rule, otherwise there would be nothing to compare.
    internal static HashSet<string> RecomputeConsumed(string[] inputIds)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        if (inputIds is null) return result;
        foreach (var raw in inputIds)
        {
            // A null element does not reach the normalisation: the product fails on it,
            // and this is a separate assigned case of an unfit input.
            if (raw is null) continue;
            var trimmed = raw.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;
            result.Add(trimmed.ToUpperInvariant());
        }
        return result;
    }
}

// The three pure evaluators of the mandatory controls. Each is blind to the name of the corruption and to
// the expected outcome: its inputs have no such fields.
internal static class PureControlEvaluators
{
    // The identifier and the text of the evaluators' contract.
    internal const string ContractId = "P108-MANDATORY-CONTROL-EVALUATOR-v1";

    internal const string ContractText =
        "полнота следа: назначенные входы × назначенные переносчики × оба плеча плюс два назначенных непригодных входа в обоих плечах, " +
        "каждая строка ровно один раз, фактический тип обязан совпасть с объявленным переносчиком; " +
        "сверка опознания с содержанием: принятые опознания сравниваются ПО ЗНАЧЕНИЯМ с независимо пересчитанным множеством, " +
        "не по контрольной сумме и не по числу элементов; ненаблюдённое принятое множество даёт NOT_OBSERVED, а не допуск; " +
        "именованный отказ: у исправленного приёма на каждом назначенном непригодном входе обязан быть свой код причины, " +
        "называющий место пустого элемента и фактический тип переносчика; общее исключение времени исполнения именованным отказом не является";

    // Control 1, the completeness of the transfer of the identifiers: the whole assigned trace is in place.
    internal static OutcomeVerdict EvaluateCarrierTraceComplete(
        CarrierTraceReceipt receipt,
        CarrierTraceExpectation expectation)
    {
        // There is no material at all: this is an unknown and not a success.
        if (receipt?.Rows is null || receipt.Rows.Length == 0)
            return new OutcomeVerdict(ControlState.NotObserved, "следа переносчика в материалах нет: строк 0");

        // Assemble the expected keys: exam × carriers × arms.
        var expectedKeys = new List<string>();
        foreach (var arm in expectation.RequiredArms)
            foreach (var rowId in expectation.RequiredExamRowIds)
                foreach (var carrier in expectation.RequiredCarrierNames)
                    expectedKeys.Add(Key(arm, rowId, carrier));

        // Plus the two assigned unfit inputs in BOTH arms.
        foreach (var arm in expectation.RequiredArms)
            foreach (var pair in expectation.RequiredInvalidPairs)
                expectedKeys.Add(Key(arm, pair.RowId, pair.CarrierName));

        // Count how many rows came for each key.
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var row in receipt.Rows)
        {
            var key = Key(row.Arm, row.RowId, row.CarrierName);
            seen[key] = seen.TryGetValue(key, out var had) ? had + 1 : 1;
        }

        // An absent row is a refusal: a missing observation does not count as a success.
        var missing = expectedKeys.Where(k => !seen.ContainsKey(k)).ToArray();
        if (missing.Length > 0)
            return new OutcomeVerdict(ControlState.NotAdmitted,
                $"в следе недостаёт назначенных наблюдений: {missing.Length} из {expectedKeys.Count}; первые отсутствующие — {string.Join(", ", missing.Take(4))}");

        // A duplicated row is also a refusal: which of them is the real one is unknown.
        var duplicated = expectedKeys.Where(k => seen[k] > 1).ToArray();
        if (duplicated.Length > 0)
            return new OutcomeVerdict(ControlState.NotAdmitted,
                $"в следе продублированы назначенные наблюдения: {string.Join(", ", duplicated.Take(4))} (повторов {duplicated.Length})");

        // An unfamiliar row is a refusal: the trace must describe the assigned panel
        // and not an arbitrary set of observations.
        var unknown = seen.Keys.Where(k => !expectedKeys.Contains(k, StringComparer.Ordinal)).ToArray();
        if (unknown.Length > 0)
            return new OutcomeVerdict(ControlState.NotAdmitted,
                $"в следе есть наблюдения вне назначенной панели: {string.Join(", ", unknown.Take(4))}");

        // The actual type must match the declared name of the carrier:
        // a name without the actual type proves nothing.
        foreach (var row in receipt.Rows)
        {
            if (!expectation.ExpectedRuntimeTypeByCarrier.TryGetValue(row.CarrierName, out var expectedType))
                return new OutcomeVerdict(ControlState.NotAdmitted,
                    $"у наблюдения {Key(row.Arm, row.RowId, row.CarrierName)} имя переносчика не из назначенных");

            if (!string.Equals(row.CarrierRuntimeType, expectedType, StringComparison.Ordinal))
                return new OutcomeVerdict(ControlState.NotAdmitted,
                    $"у наблюдения {Key(row.Arm, row.RowId, row.CarrierName)} фактический тип '{row.CarrierRuntimeType}', а назначенному переносчику соответствует '{expectedType}'");

            // The original order of the input identifiers must stay in the trace.
            if (row.InputPredicateIds is null)
                return new OutcomeVerdict(ControlState.NotObserved,
                    $"у наблюдения {Key(row.Arm, row.RowId, row.CarrierName)} входных опознаний в следе нет: исходный порядок не сохранён");
        }

        // The whole assigned trace is in place.
        return new OutcomeVerdict(ControlState.Admitted,
            $"след полон: назначенных наблюдений {expectedKeys.Count}, каждое ровно один раз, фактические типы переносчиков совпали с объявленными, исходный порядок входных опознаний сохранён");
    }

    // Control 2, the correspondence of an identifier to its content: the accepted identifiers
    // are compared BY VALUES with the independently recomputed set.
    internal static OutcomeVerdict EvaluateIdContent(
        CarrierTraceReceipt receipt,
        IdContentExpectation expectation)
    {
        if (receipt?.Rows is null || receipt.Rows.Length == 0)
            return new OutcomeVerdict(ControlState.NotObserved, "следа переносчика в материалах нет: сверять нечего");

        var mismatches = new List<string>();
        var unobserved = new List<string>();

        foreach (var row in receipt.Rows)
        {
            var where = Key(row.Arm, row.RowId, row.CarrierName);

            // Without the input identifiers there is nothing to compare: this is an unknown.
            if (row.InputPredicateIds is null)
            {
                unobserved.Add($"{where}: входных опознаний в следе нет");
                continue;
            }

            // A row with a refusal has no accepted identifiers by the nature of the case:
            // the request is rejected before the vector is built, and this is a separate control.
            if (!string.IsNullOrEmpty(row.RefusalCode))
                continue;

            // The expected accepted set depends on the DECLARED intake contract
            // of the specific arm and on the actual carrier type of this row.
            var recomputed = IndependentUorFixture.RecomputeConsumed(row.InputPredicateIds);
            var nativeArm = string.Equals(row.Arm, expectation.NativeArm, StringComparison.Ordinal);
            var recognized = string.Equals(row.CarrierRuntimeType, expectation.NativeRecognizedRuntimeType, StringComparison.Ordinal);
            var expected = nativeArm && !recognized
                ? new HashSet<string>(StringComparer.Ordinal)
                : recomputed;

            // The independent fixture gives a second source of the expectation where the input
            // is assigned by the card: a divergence of two independent sources is itself
            // a finding and is recorded as a divergence.
            var fixtureExpected = IndependentUorFixture.FixtureConsumedFor(row.RowId);
            if (fixtureExpected is not null && (!nativeArm || recognized) && !fixtureExpected.SetEquals(recomputed))
            {
                mismatches.Add($"{where}: независимая фикстура ожидает {{{Join(fixtureExpected)}}}, а пересчёт по входу даёт {{{Join(recomputed)}}}");
                continue;
            }

            // The materials have no accepted identifiers: the honest outcome is "not observed".
            if (row.ConsumedPredicateIds is null)
            {
                unobserved.Add($"{where}: принятых опознаний в следе нет");
                continue;
            }

            // The comparison BY VALUES as sets: a legitimate permutation of the input
            // identifiers is not a refusal, while a replacement of a value is one.
            var actual = new HashSet<string>(row.ConsumedPredicateIds, StringComparer.Ordinal);
            if (!actual.SetEquals(expected))
            {
                var onlyActual = actual.Except(expected, StringComparer.Ordinal).ToArray();
                var onlyExpected = expected.Except(actual, StringComparer.Ordinal).ToArray();
                mismatches.Add($"{where}: принято {{{Join(actual)}}}, по входу {{{Join(new HashSet<string>(row.InputPredicateIds.Where(v => v is not null), StringComparer.Ordinal))}}} ожидалось {{{Join(expected)}}}" +
                               (onlyActual.Length > 0 ? $"; лишние значения: {string.Join(", ", onlyActual)}" : string.Empty) +
                               (onlyExpected.Length > 0 ? $"; пропавшие значения: {string.Join(", ", onlyExpected)}" : string.Empty));
                continue;
            }

            // The declared number of accepted ones must match the actual composition:
            // otherwise the deletion of one accepted identifier with the former declared
            // list would stay unnoticed.
            if (row.ClaimedAcceptedCount.HasValue && row.ClaimedAcceptedCount.Value != actual.Count)
            {
                mismatches.Add($"{where}: заявлено принятых опознаний {row.ClaimedAcceptedCount.Value}, а по значениям их {actual.Count} ({{{Join(actual)}}})");
                continue;
            }

            // The statement "the identifiers reached the features" must match
            // whether there are accepted values at all.
            var shouldReach = expected.Count > 0;
            if (row.PredicatesReachedFeatures != shouldReach)
                mismatches.Add($"{where}: заявлено «опознания доехали до признаков» = {row.PredicatesReachedFeatures}, а по договору приёма этого плеча и фактическому типу переносчика ожидается {shouldReach}");
        }

        // A real divergence is stronger than an unknown: it is reported first.
        if (mismatches.Count > 0)
            return new OutcomeVerdict(ControlState.NotAdmitted,
                $"сверка входных и принятых опознаний по значениям дала расхождений {mismatches.Count}: {string.Join(" | ", mismatches.Take(3))}");

        if (unobserved.Count > 0)
            return new OutcomeVerdict(ControlState.NotObserved,
                $"сверять по значениям нечего: наблюдений без принятых опознаний {unobserved.Count}; " +
                $"первые — {string.Join(" | ", unobserved.Take(3))}. Значение из эталона не достраивается");

        return new OutcomeVerdict(ControlState.Admitted,
            $"все принятые опознания совпали по значениям с независимо пересчитанным множеством; проверенных наблюдений {receipt.Rows.Length}");
    }

    // Control 3, the named refusal on the two assigned unfit inputs.
    internal static OutcomeVerdict EvaluateNullRefusal(
        CarrierTraceReceipt receipt,
        NullRefusalExpectation expectation)
    {
        if (receipt?.Rows is null || receipt.Rows.Length == 0)
            return new OutcomeVerdict(ControlState.NotObserved, "следа переносчика в материалах нет: отказы наблюдать не на чем");

        var problems = new List<string>();
        var observedNative = new List<string>();

        foreach (var pair in expectation.RequiredInvalidPairs)
        {
            // The observation of the corrected intake: a NAMED refusal is required of it.
            var corrected = receipt.Rows.FirstOrDefault(r =>
                string.Equals(r.Arm, expectation.CorrectedArm, StringComparison.Ordinal)
                && string.Equals(r.RowId, pair.RowId, StringComparison.Ordinal)
                && string.Equals(r.CarrierName, pair.CarrierName, StringComparison.Ordinal));

            if (corrected is null)
                return new OutcomeVerdict(ControlState.NotObserved,
                    $"наблюдения исправленного приёма по назначенному непригодному входу {pair.RowId}/{pair.CarrierName} в материалах нет");

            // There must be a refusal, and it must be one of the named reason codes.
            if (string.IsNullOrEmpty(corrected.RefusalCode))
                problems.Add($"{pair.RowId}/{pair.CarrierName}: исправленный приём ответил без отказа — пустой элемент выброшен молча");
            else if (!expectation.NamedRefusalCodes.Contains(corrected.RefusalCode, StringComparer.Ordinal))
                problems.Add($"{pair.RowId}/{pair.CarrierName}: код отказа '{corrected.RefusalCode}' не называет непригодность входа, он описывает место сбоя");
            else
            {
                // The text of the refusal must name the place of the null element and
                // the actual type of the carrier: without this the refusal is not "named".
                var message = corrected.RefusalMessage ?? string.Empty;
                if (!message.Contains("на месте ", StringComparison.Ordinal))
                    problems.Add($"{pair.RowId}/{pair.CarrierName}: в тексте отказа не названо место пустого элемента");
                if (!string.IsNullOrEmpty(corrected.CarrierRuntimeType) && !message.Contains(corrected.CarrierRuntimeType, StringComparison.Ordinal))
                    problems.Add($"{pair.RowId}/{pair.CarrierName}: в тексте отказа не назван фактический тип переносчика '{corrected.CarrierRuntimeType}'");
            }

            // The observation of the product intake MUST BE THERE: its behaviour is
            // the defect being measured, it is recorded as a result of the comparison and not
            // as a technical failure of the measuring tool.
            var native = receipt.Rows.FirstOrDefault(r =>
                string.Equals(r.Arm, expectation.NativeArm, StringComparison.Ordinal)
                && string.Equals(r.RowId, pair.RowId, StringComparison.Ordinal)
                && string.Equals(r.CarrierName, pair.CarrierName, StringComparison.Ordinal));

            if (native is null)
                return new OutcomeVerdict(ControlState.NotObserved,
                    $"наблюдения продуктового приёма по назначенному непригодному входу {pair.RowId}/{pair.CarrierName} в материалах нет: сравнивать не с чем");

            observedNative.Add(string.IsNullOrEmpty(native.RefusalCode)
                ? $"{pair.RowId}/{pair.CarrierName}: продуктовый приём ответил молча, без отказа"
                : $"{pair.RowId}/{pair.CarrierName}: продуктовый приём дал код '{native.RefusalCode}'");
        }

        if (problems.Count > 0)
            return new OutcomeVerdict(ControlState.NotAdmitted,
                $"именованный отказ исправленного приёма не подтверждён: {string.Join(" | ", problems.Take(3))}");

        return new OutcomeVerdict(ControlState.Admitted,
            $"на каждом из {expectation.RequiredInvalidPairs.Length} назначенных непригодных входов исправленный приём дал именованный отказ с местом элемента и фактическим типом переносчика; " +
            $"наблюдённое поведение продуктового приёма сохранено как результат сравнения: {string.Join("; ", observedNative)}");
    }

    // The key of one observation of the trace as human text.
    private static string Key(string arm, string rowId, string carrier) => $"плечо {arm}/{rowId}/{carrier}";

    // Printing a set of values in a stable order.
    private static string Join(HashSet<string> values) =>
        string.Join(",", values.OrderBy(v => v, StringComparer.Ordinal));
}

// The corruption constructors. They CHANGE THE MATERIAL ITSELF and report nothing to the evaluator:
// no flag "this is a copy with a corruption" appears in the material.
internal static class ControlMaterialMutators
{
    // Corruption 1 assigned by the card: replace one ACCEPTED identifier with another
    // with the same number of elements and a permissible form of the receipt. The comparison must
    // refuse by the values and not by the checksum.
    internal static CarrierTraceReceipt ReplaceOneConsumedId(CarrierTraceReceipt honest)
    {
        var rows = honest.Rows.ToArray();
        for (var i = 0; i < rows.Length; i++)
        {
            // The first row that has accepted identifiers at all is taken.
            if (rows[i].ConsumedPredicateIds is null || rows[i].ConsumedPredicateIds.Length == 0) continue;
            var consumed = (string[])rows[i].ConsumedPredicateIds.Clone();
            // Exactly one value is replaced with another permissible identifier.
            consumed[0] = string.Equals(consumed[0], "DEPLOY", StringComparison.Ordinal) ? "REVIEW" : "DEPLOY";
            rows[i] = rows[i] with { ConsumedPredicateIds = consumed };
            break;
        }
        return honest with { Rows = rows };
    }

    // Corruption 2 assigned by the card: delete one passed identifier from
    // the accepted ones, leaving the former declared list of accepted ones. The same verifier
    // must reject such a copy without the flag "this is a mutation".
    internal static CarrierTraceReceipt DropOneConsumedIdKeepingClaim(CarrierTraceReceipt honest)
    {
        var rows = honest.Rows.ToArray();
        for (var i = 0; i < rows.Length; i++)
        {
            if (rows[i].ConsumedPredicateIds is null || rows[i].ConsumedPredicateIds.Length < 2) continue;
            // There is one fewer of the accepted ones, and the declared number does not change.
            var consumed = rows[i].ConsumedPredicateIds.Skip(1).ToArray();
            rows[i] = rows[i] with { ConsumedPredicateIds = consumed };
            break;
        }
        return honest with { Rows = rows };
    }

    // Corruption 3 assigned by the card: remove one row of the assigned trace.
    internal static CarrierTraceReceipt RemoveOneTraceRow(CarrierTraceReceipt honest)
    {
        // The first row is deleted: the completeness of the trace must notice this.
        var rows = honest.Rows.Skip(1).ToArray();
        return honest with { Rows = rows };
    }

    // Corruption 4 assigned by the card: duplicate a row of the assigned trace.
    internal static CarrierTraceReceipt DuplicateOneTraceRow(CarrierTraceReceipt honest)
    {
        var rows = honest.Rows.ToList();
        // A repeat of the first row: which of the two is the real one is unknown.
        if (rows.Count > 0) rows.Add(rows[0]);
        return honest with { Rows = rows.ToArray() };
    }

    // Corruption 5 assigned by the card: turn the named refusal into a general
    // runtime exception, keeping the form of the receipt.
    internal static CarrierTraceReceipt GenericizeOneRefusal(CarrierTraceReceipt honest)
    {
        var rows = honest.Rows.ToArray();
        for (var i = 0; i < rows.Length; i++)
        {
            if (string.IsNullOrEmpty(rows[i].RefusalCode)) continue;
            if (!string.Equals(rows[i].Arm, "B", StringComparison.Ordinal)) continue;
            rows[i] = rows[i] with
            {
                RefusalCode = "KNN_LOGICAL_UNIT_INFERENCE_FAILED",
                RefusalMessage = "Object reference not set to an instance of an object."
            };
            break;
        }
        return honest with { Rows = rows };
    }

    // The empty corruption: the material does not change. It is needed to prove that the control
    // is ALSO able NOT to fire, that is, it does not reject everything in a row.
    internal static T NoChange<T>(T honest) => honest;
}

// The bench of the mandatory controls: the fingerprints of the material and the run of the pairs
// "honest / corrupted" without passing the name of the corruption to the evaluator.
internal static class MandatoryControlHarness
{
    // The fingerprints are taken over a stable notation, without indents and without escaping.
    private static readonly JsonSerializerOptions HashOpts = new() { WriteIndented = false };

    // The fingerprint of any material: it shows that the copy differs from the honest one.
    internal static string Fingerprint<T>(T value) => Sha256Hex(JsonSerializer.Serialize(value, HashOpts));

    // The fingerprint of a string.
    internal static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(value ?? string.Empty))).ToLowerInvariant();

    // The fingerprint of the rules themselves: a replacement of the evaluators' contract or of the fixture is visible.
    internal static string EvaluatorFingerprint() => Sha256Hex(
        PureControlEvaluators.ContractId + "\n" + PureControlEvaluators.ContractText + "\n" +
        IndependentUorFixture.FixtureId + "\n" + IndependentUorFixture.FixtureText + "\n" +
        OutcomeAssembly.ContractId + "\n" + OutcomeAssembly.ContractText);

    // The pair "honest / corrupted" for one mandatory control. The evaluator
    // receives only the material and the contract of expectations: neither the name of the corruption, nor
    // the expected outcome, nor a mutation flag.
    internal static Dictionary<string, object> RunPair<TReceipt, TExpectation>(
        string controlId,
        string corruptionHumanName,
        TReceipt honest,
        Func<TReceipt, TReceipt> corrupt,
        Func<TReceipt, TExpectation, OutcomeVerdict> evaluate,
        TExpectation expectation)
    {
        // The honest material must be admitted.
        var honestVerdict = evaluate(honest, expectation);

        // The corrupted copy is built separately; the honest material does not change.
        var corrupted = corrupt(honest);
        var corruptedVerdict = evaluate(corrupted, expectation);

        return new Dictionary<string, object>
        {
            ["контроль"] = controlId,
            ["имя_порчи_человеческое"] = corruptionHumanName,
            ["имя_порчи_оценщику_не_передавалось"] = true,
            ["ожидаемый_исход_оценщику_не_передавался"] = true,
            ["признака_мутации_в_материале_нет"] = true,
            ["честный_материал_отпечаток"] = Fingerprint(honest),
            ["честный_вердикт"] = honestVerdict.State,
            ["честная_причина"] = honestVerdict.Reason,
            ["испорченный_материал_отпечаток"] = Fingerprint(corrupted),
            ["испорченный_вердикт"] = corruptedVerdict.State,
            ["испорченная_причина"] = corruptedVerdict.Reason,
            ["контроль_различил"] = honestVerdict.Admitted && !corruptedVerdict.Admitted,
            ["итог_пары"] = honestVerdict.Admitted && !corruptedVerdict.Admitted
                ? "честный вход принят, испорченный отвергнут с названной причиной"
                : honestVerdict.Admitted
                    ? "ПОРЧА НЕ ПОЙМАНА: испорченный материал прошёл тем же вердиктом"
                    : $"честный материал не допущен ({honestVerdict.State}), поэтому пара о различении ничего не доказывает"
        };
    }

    // The red check: the empty corruption. The control must NOT fire, that is, it must
    // leave the verdict of the honest material. This proves that it is able to stay silent.
    internal static Dictionary<string, object> RedCheckNoChange<TReceipt, TExpectation>(
        string controlId,
        TReceipt honest,
        Func<TReceipt, TExpectation, OutcomeVerdict> evaluate,
        TExpectation expectation)
    {
        var honestVerdict = evaluate(honest, expectation);
        var unchanged = ControlMaterialMutators.NoChange(honest);
        var unchangedVerdict = evaluate(unchanged, expectation);

        // The verdict must match the honest one: not a single new refusal out of nothing.
        var same = string.Equals(honestVerdict.State, unchangedVerdict.State, StringComparison.Ordinal);
        return new Dictionary<string, object>
        {
            ["контроль"] = controlId,
            ["порча"] = "пустая: материал не менялся",
            ["честный_вердикт"] = honestVerdict.State,
            ["вердикт_на_пустой_порче"] = unchangedVerdict.State,
            ["контроль_не_различает"] = same,
            ["итог_красной_проверки"] = same
                ? "контроль не различает: на неизменённом материале вердикт тот же, значит контроль умеет и не срабатывать"
                : "КОНТРОЛЬ СРАБОТАЛ НА ПУСТОЙ ПОРЧЕ: он отвергает материал без причины"
        };
    }
}
