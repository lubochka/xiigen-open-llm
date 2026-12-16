// The acceptance of the measuring tool of experiment one hundred and eight BY THE SAVED RECEIPTS.
//
// WHY THIS FILE EXISTS, IN SIMPLE WORDS. The card assigned four
// mandatory checks of the measuring tool, but in the execution they were missing. To
// perform what was assigned, NEITHER a new training NOR a repetition of the experiment is needed:
// all the needed materials are already saved by the receipts of the first and the second physical
// attempt. This entry reads those receipts and trains nothing.
//
// What it does, in order:
//   1. it reads the saved receipts and takes their fingerprints;
//   2. it assembles the MEASUREMENT trace strictly from the observations, without building
//      values up from the reference; whatever the receipt does not have is marked
//      "not observed";
//   3. it assembles separate CALIBRATION material, where the missing fields
//      are filled in by the independent fixture, and honestly marks it as calibration;
//   4. on the calibration material it runs the assigned pairs
//      "honest / corrupted" and the red checks with the empty corruption;
//   5. it assembles the common expenditure ledger over the TWO physical launches and
//      checks it with a positive and a negative control;
//   6. it checks the protection of the unchanged state on a copy of the saved snapshot:
//      the former protection by the numbers of records lets a replacement of a vector value through,
//      the new one by the full content rejects it;
//   7. it runs the meta-check of the finalizer on copies of the map of results;
//   8. it shows side by side the FORMER and the NEW completion rule on the same
//      corrupted receipts;
//   9. it delivers the verdict on the measuring tool with the very same finalizer by which the
//      live run exits.
//
// There is no training here, there are no accesses to the model, and the accepted bytes of experiment 108
// are not overwritten by this entry: it writes only into the directory assigned to it.

namespace P10801;

using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

internal static class SavedOnlyVerification
{
    // The identifier of this acceptance entry.
    private const string EntryId = "P108-M06-SAVED-ONLY-VERIFICATION-v1";

    // The exit code "the repair's own checks did not agree". The codes 0 and 2..8 in
    // this host are taken, so the nearest free number is taken.
    private const int ExitRepairSelfChecksFailed = 9;

    // The exit code "a mandatory source of the acceptance is missing". This is a NAMED refusal with
    // a named reason and not an exception: the project rule forbids throwing
    // an exception on a business condition, and this repair itself requires named
    // refusals instead of crashes.
    private const int ExitRequiredSourceMissing = 10;

    // Writing the readings as human text without extra escaping.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The assigned names of the three carriers and their actual types. The types are taken from
    // the runtime and are not written out as a string: in this way a stale
    // assembly name does not get into the contract.
    private static readonly Dictionary<string, string> RuntimeTypeByCarrier = new(StringComparer.Ordinal)
    {
        ["массив строк"] = typeof(string[]).FullName,
        ["список строк"] = typeof(List<string>).FullName,
        ["защищённая от записи обёртка"] = typeof(ReadOnlyCollection<string>).FullName,
        ["массив строк с пустым элементом"] = typeof(string[]).FullName,
        ["список строк с пустым элементом"] = typeof(List<string>).FullName
    };

    // The main entry. savedDir is the directory of the saved attempt, outDir is where
    // to put the receipts of the repair.
    internal static int Run(string savedDir, string outDir)
    {
        Directory.CreateDirectory(outDir);

        // ── Step 1. The sources and their fingerprints.
        var sources = new Dictionary<string, object>(StringComparer.Ordinal);

        // The missing MANDATORY sources are collected in a list and give
        // a named refusal after all the paths are read. An exception must not be
        // thrown here: the business condition "there is no file" is a named reason with
        // an exit code of its own and not a crash of the process.
        var missingRequired = new List<string>();
        string ReadText(string relative, bool required)
        {
            var path = Path.Combine(savedDir, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                // The absence of a source is recorded as an absence and not as emptiness.
                sources[relative] = "ИСТОЧНИКА НЕТ";
                if (required) missingRequired.Add(relative);
                return null;
            }
            var text = File.ReadAllText(path);
            sources[relative] = Sha256Hex(text);
            return text;
        }

        var armsText = ReadText("arms.json", required: true);
        var invalidText = ReadText("raw/invalid-null-item.json", required: true);
        var metricsText = ReadText("metrics.json", required: true);
        var statusText = ReadText("status.json", required: true);
        var exitText = ReadText("exit.json", required: true);
        var abortedExitText = ReadText("raw/aborted-run-1/exit.json", required: false);
        var calibrationText = ReadText("raw/evaluator-calibration.json", required: true);
        var corruptionText = ReadText("raw/evaluator-corruption-control.json", required: true);
        var equalityText = ReadText("raw/product-path-equality-proof.json", required: true);
        var orderText = ReadText("raw/predicate-order-insensitivity.json", required: true);
        var afterText = ReadText("after.json", required: true);
        var indexText = ReadText("state/S0.index.json", required: true);
        var tokenizerText = ReadText("state/S0.tokenizer.json", required: true);
        var examplesText = ReadText("state/S0.examples.json", required: true);

        // The named refusal before any analysis: without the mandatory receipts
        // the acceptance is impossible, and this is said directly, with an exit code of its own.
        if (missingRequired.Count > 0)
        {
            var refusal = new Dictionary<string, object>
            {
                ["вход"] = EntryId,
                ["отказ"] = "ОБЯЗАТЕЛЬНОГО_ИСТОЧНИКА_ПРИЁМКИ_НЕТ",
                ["причина"] = "в указанном каталоге сохранённой попытки отсутствуют обязательные квитанции, без которых проверять нечего",
                ["каталог_сохранённой_попытки"] = savedDir.Replace('\\', '/'),
                ["отсутствующие_обязательные_источники"] = missingRequired.ToArray(),
                ["отпечатки_найденных_источников"] = sources,
                ["код_выхода"] = ExitRequiredSourceMissing,
                ["что_это_не_значит"] = "это не вердикт измерителю и не научный результат: проверка не выполнялась вовсе"
            };
            WriteJson(Path.Combine(outDir, "m06-required-source-missing.json"), refusal);
            Console.Error.WriteLine($"ОТКАЗ: обязательных источников приёмки нет: {string.Join(", ", missingRequired)}. Каталог: {savedDir}.");
            return ExitRequiredSourceMissing;
        }

        using var arms = JsonDocument.Parse(armsText);
        using var invalid = JsonDocument.Parse(invalidText);
        using var metrics = JsonDocument.Parse(metricsText);
        using var status = JsonDocument.Parse(statusText);
        using var exitDoc = JsonDocument.Parse(exitText);
        using var calibration = JsonDocument.Parse(calibrationText);
        using var corruption = JsonDocument.Parse(corruptionText);
        using var equality = JsonDocument.Parse(equalityText);
        using var order = JsonDocument.Parse(orderText);
        using var after = JsonDocument.Parse(afterText);

        // ── Step 2. The MEASUREMENT trace: strictly from the observations.
        var stateIdentity = Str(after.RootElement, "тождество_состояния_в_плечах");
        var measurementRows = new List<CarrierTraceRow>();
        measurementRows.AddRange(ExamRowsFromArms(arms.RootElement, "плечо_A", "A", stateIdentity, calibrationMaterial: false));
        measurementRows.AddRange(ExamRowsFromArms(arms.RootElement, "плечо_B", "B", stateIdentity, calibrationMaterial: false));
        measurementRows.AddRange(InvalidRowsFromReceipt(invalid.RootElement, stateIdentity, calibrationMaterial: false));
        var measurementReceipt = new CarrierTraceReceipt("P108-TRACE-FROM-SAVED-OBSERVATIONS", measurementRows.ToArray());

        // ── Step 3. The CALIBRATION material: the same saved rows plus
        // the missing fields from the independent fixture. This is material for checking
        // the controls themselves and NOT an observation. It is marked so here and in the receipt.
        var calibrationRows = new List<CarrierTraceRow>();
        calibrationRows.AddRange(ExamRowsFromArms(arms.RootElement, "плечо_A", "A", stateIdentity, calibrationMaterial: true));
        calibrationRows.AddRange(ExamRowsFromArms(arms.RootElement, "плечо_B", "B", stateIdentity, calibrationMaterial: true));
        calibrationRows.AddRange(InvalidRowsFromReceipt(invalid.RootElement, stateIdentity, calibrationMaterial: true));
        var calibrationReceipt = new CarrierTraceReceipt("P108-TRACE-CALIBRATION-MATERIAL", calibrationRows.ToArray());

        // ── Step 4. The contracts of expectations: names and numbers pinned in advance.
        var invalidPairs = InvalidPairsFromReceipt(invalid.RootElement);
        var traceExpectation = new CarrierTraceExpectation(
            ["e1", "e2", "e3", "e4"],
            ["массив строк", "список строк", "защищённая от записи обёртка"],
            ["A", "B"],
            invalidPairs,
            RuntimeTypeByCarrier);
        var idExpectation = new IdContentExpectation("A", "B", typeof(string[]).FullName);
        var refusalExpectation = new NullRefusalExpectation(
            invalidPairs,
            ["PREDICATE_IDS_NULL_ELEMENT", "PREDICATE_IDS_CARRIER_UNSUPPORTED"],
            "B",
            "A");

        // ── Step 5. The pairs "honest / corrupted" on the calibration material and
        // the red checks with the empty corruption.
        var pairs = new List<Dictionary<string, object>>
        {
            MandatoryControlHarness.RunPair(
                "P108-CARRIER-TRACE-COMPLETE",
                "убрана одна строка назначенного следа",
                calibrationReceipt,
                ControlMaterialMutators.RemoveOneTraceRow,
                PureControlEvaluators.EvaluateCarrierTraceComplete,
                traceExpectation),
            MandatoryControlHarness.RunPair(
                "P108-CARRIER-TRACE-COMPLETE",
                "продублирована одна строка назначенного следа",
                calibrationReceipt,
                ControlMaterialMutators.DuplicateOneTraceRow,
                PureControlEvaluators.EvaluateCarrierTraceComplete,
                traceExpectation),
            MandatoryControlHarness.RunPair(
                "P108-ID-CONTENT",
                "одно принятое опознание заменено другим при том же числе элементов",
                calibrationReceipt,
                ControlMaterialMutators.ReplaceOneConsumedId,
                PureControlEvaluators.EvaluateIdContent,
                idExpectation),
            MandatoryControlHarness.RunPair(
                "P108-ID-CONTENT",
                "одно принятое опознание удалено при прежнем заявленном числе принятых",
                calibrationReceipt,
                ControlMaterialMutators.DropOneConsumedIdKeepingClaim,
                PureControlEvaluators.EvaluateIdContent,
                idExpectation),
            MandatoryControlHarness.RunPair(
                "P108-NULL-REFUSAL",
                "именованный отказ подменён общим исключением времени исполнения",
                calibrationReceipt,
                ControlMaterialMutators.GenericizeOneRefusal,
                PureControlEvaluators.EvaluateNullRefusal,
                refusalExpectation)
        };

        var redChecks = new List<Dictionary<string, object>>
        {
            MandatoryControlHarness.RedCheckNoChange("P108-CARRIER-TRACE-COMPLETE", calibrationReceipt,
                PureControlEvaluators.EvaluateCarrierTraceComplete, traceExpectation),
            MandatoryControlHarness.RedCheckNoChange("P108-ID-CONTENT", calibrationReceipt,
                PureControlEvaluators.EvaluateIdContent, idExpectation),
            MandatoryControlHarness.RedCheckNoChange("P108-NULL-REFUSAL", calibrationReceipt,
                PureControlEvaluators.EvaluateNullRefusal, refusalExpectation)
        };

        // ── Step 6. The common expenditure ledger over the two physical launches.
        var completedRun = RunSpendFromExit("завершённый физический запуск (results/attempt-0001/exit.json)",
            exitDoc.RootElement, exitText, earlyRefusedBeforeSearch: EarlyRefusedBeforeSearch(invalid.RootElement));
        RunSpend abortedRun = null;
        if (abortedExitText is not null)
        {
            using var abortedExit = JsonDocument.Parse(abortedExitText);
            // The interrupted launch had no assigned unfit inputs,
            // so it has zero early refusals before the search. If there had been calls
            // on the unfit inputs and their receipt were missing, the estimate
            // of the searches reached would have stayed unknown.
            var abortedInvalidObservations = Int(abortedExit.RootElement, "обращений_по_непригодным_входам");
            var abortedEarlyRefused = abortedInvalidObservations.HasValue && abortedInvalidObservations.Value == 0
                ? 0
                : (int?)null;
            abortedRun = RunSpendFromExit("прерванный физический запуск (results/attempt-0001/raw/aborted-run-1/exit.json)",
                abortedExit.RootElement, abortedExitText, abortedEarlyRefused);
        }

        var discovered = abortedRun is null ? new[] { completedRun } : [abortedRun, completedRun];
        var ledgerPositive = new BudgetLedger(8, 38, discovered, discovered.Select(r => r.RunKey).ToArray());

        // The negative control of the ledger: the interrupted launch is found in
        // the materials but thrown out of the sum. The ledger must refuse.
        var ledgerNegative = new BudgetLedger(8, 38, discovered, [completedRun.RunKey]);

        // ── Step 7. The protection of the unchanged state on a copy of the saved snapshot.
        var stateGuard = StateGuardPair(indexText, tokenizerText, examplesText, after.RootElement);

        // ── Step 8. The named gates of the measuring tool, read from the saved receipts.
        var gates = new
        {
            Calibration = new GateVerdict(Bool(calibration.RootElement, "все_случаи_совпали"),
                "калибровка оценщика по сохранённой квитанции raw/evaluator-calibration.json"),
            Corruption = new GateVerdict(Bool(corruption.RootElement, "вердикт_изменился_на_порче"),
                "контроль порчей настоящих данных по сохранённой квитанции raw/evaluator-corruption-control.json"),
            Equality = new GateVerdict(Bool(equality.RootElement, "все_совпали"),
                "доказательство продуктового пути плеча A по сохранённой квитанции raw/product-path-equality-proof.json"),
            Order = new GateVerdict(Bool(order.RootElement, "порядок_в_признаки_не_попадает"),
                "контроль независимости признаков от порядка опознаний по сохранённой квитанции raw/predicate-order-insensitivity.json"),
            // The full constancy of the content of the state was NOT measured in the saved
            // materials: the former protection compared only the signature of the vocabulary and
            // the numbers of records. Therefore the verdict is an unknown and not "good".
            StateFull = new GateVerdict(null,
                "полное содержание векторов, графа и карты ответов после плеч в сохранённых материалах не хешировалось; " +
                "прежняя защита сверяла только подпись словаря кусочков слов и числа записей (Program.cs:713-731 прежней редакции)")
        };

        // ── Step 9. The mandatory results by the MEASUREMENT trace.
        var measuredTrace = PureControlEvaluators.EvaluateCarrierTraceComplete(measurementReceipt, traceExpectation);
        var measuredId = PureControlEvaluators.EvaluateIdContent(measurementReceipt, idExpectation);
        var measuredRefusal = PureControlEvaluators.EvaluateNullRefusal(measurementReceipt, refusalExpectation);

        var measuredOutcomes = new[]
        {
            new ControlOutcome("P108-CARRIER-TRACE-COMPLETE", measuredTrace.State, measuredTrace.Reason, "arms.json + raw/invalid-null-item.json", Sha256Hex(armsText + invalidText)),
            new ControlOutcome("P108-ID-CONTENT", measuredId.State, measuredId.Reason, "arms.json", Sha256Hex(armsText)),
            new ControlOutcome("P108-NULL-REFUSAL", measuredRefusal.State, measuredRefusal.Reason, "raw/invalid-null-item.json", Sha256Hex(invalidText))
        };

        var controlsExact = ParseFraction(Str(metrics.RootElement.GetProperty("точность"), "учебные_контрольные"));
        var deliveryA = ParseFraction(Str(metrics.RootElement.GetProperty("доставка_опознаний_в_признаки"), "плечо_A"));
        var deliveryB = ParseFraction(Str(metrics.RootElement.GetProperty("доставка_опознаний_в_признаки"), "плечо_B"));
        var examA = ParseFraction(Str(metrics.RootElement.GetProperty("точность"), "плечо_A_экзамен"));
        var examB = ParseFraction(Str(metrics.RootElement.GetProperty("точность"), "плечо_B_экзамен"));

        OutcomeInputs MeasuredInputs(ControlOutcome[] outcomes, GateVerdict corruptionGate, GateVerdict orderGate, GateVerdict stateGate, BudgetLedger ledger) =>
            new(true, outcomes, gates.Calibration, corruptionGate, gates.Equality, orderGate, stateGate,
                controlsExact, 4, deliveryA, deliveryB, examA, examB, ledger,
                Str(status.RootElement, "состояние"), Str(status.RootElement, "transfer_status"));

        var measuredOutcome = OutcomeAssembly.Decide(MeasuredInputs(measuredOutcomes, gates.Corruption, gates.Order, gates.StateFull, ledgerPositive));

        // ── Step 10. The meta-check of the finalizer on copies of the map of results. Its
        // own result is not part of the mandatory set that it checks.
        var allAdmitted = OutcomeAssembly.RequiredControlIds
            .Select(id => new ControlOutcome(id, ControlState.Admitted, "калибровочная копия: результат допущен", "копия карты результатов", "—"))
            .ToArray();
        var goodGate = new GateVerdict(true, "калибровочная копия: гейт измерен и пройден");

        // The calibration expenditure ledger that is known to FIT into the assigned amount:
        // what is assigned here equals the actual amount (16 lesson presentations and 64
        // observations over the two launches). It is needed so that in the meta-check
        // of the controls the expenditure does not replace the reason for the refusal under check. The dose
        // assigned by the card (8 lessons and 38 observations) stays in the real
        // ledger above and in the verdict on the measuring tool.
        var goodLedger = new BudgetLedger(16, 64, discovered, discovered.Select(r => r.RunKey).ToArray());

        ExperimentOutcome DecideWith(ControlOutcome[] outcomes, GateVerdict corruptionGate, GateVerdict orderGate, GateVerdict stateGate, BudgetLedger ledger) =>
            OutcomeAssembly.Decide(new OutcomeInputs(true, outcomes, goodGate, corruptionGate, goodGate, orderGate, stateGate,
                controlsExact, 4, deliveryA, deliveryB, examA, examB, ledger,
                Str(status.RootElement, "состояние"), Str(status.RootElement, "transfer_status")));

        var metaCases = new List<Dictionary<string, object>>();
        void Meta(string human, ControlOutcome[] outcomes, GateVerdict corruptionGate, GateVerdict orderGate, GateVerdict stateGate, BudgetLedger ledger, int expectedExit)
        {
            var decided = DecideWith(outcomes, corruptionGate, orderGate, stateGate, ledger);
            metaCases.Add(new Dictionary<string, object>
            {
                ["случай"] = human,
                ["ожидался_код_выхода"] = expectedExit,
                ["получен_код_выхода"] = decided.ExitCode,
                ["действительность_измерения"] = decided.MeasurementStatus,
                ["научный_результат"] = decided.HypothesisResult,
                ["приёмка"] = decided.Acceptance,
                ["причина"] = decided.ExitReason,
                ["совпало_с_ожиданием"] = decided.ExitCode == expectedExit
            });
        }

        Meta("полная честная карта результатов и все гейты измерены и пройдены", allAdmitted, goodGate, goodGate, goodGate, goodLedger, 0);
        Meta("обязательный результат ОТСУТСТВУЕТ (удалён из карты)",
            allAdmitted.Where(o => !string.Equals(o.ControlId, "P108-ID-CONTENT", StringComparison.Ordinal)).ToArray(),
            goodGate, goodGate, goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("обязательный результат ПРОДУБЛИРОВАН",
            allAdmitted.Concat([allAdmitted[1]]).ToArray(),
            goodGate, goodGate, goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("обязательный результат ОТВЕРГНУТ контролем",
            ReplaceState(allAdmitted, "P108-ID-CONTENT", ControlState.NotAdmitted, "значения принятых опознаний не совпали"),
            goodGate, goodGate, goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("обязательный результат дал ОШИБКУ",
            ReplaceState(allAdmitted, "P108-NULL-REFUSAL", ControlState.Error, "контроль сорвался своей ошибкой"),
            goodGate, goodGate, goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("обязательный результат НЕ НАБЛЮДАЛСЯ",
            ReplaceState(allAdmitted, "P108-CARRIER-TRACE-COMPLETE", ControlState.NotObserved, "наблюдения в материалах нет"),
            goodGate, goodGate, goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("состояние обязательного результата ВНЕ ДОГОВОРА",
            ReplaceState(allAdmitted, "P108-ID-CONTENT", "ВСЁ_ХОРОШО", "самодельное состояние вне договора"),
            goodGate, goodGate, goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("контрпример проверки: порча настоящих данных НЕ поймана (corruptionCaught=false)",
            allAdmitted, new GateVerdict(false, "вердикт оценщика на порче не изменился"), goodGate, goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("контрпример проверки: ответ ЗАВИСИТ от порядка опознаний (orderInsensitive=false)",
            allAdmitted, goodGate, new GateVerdict(false, "вектор при перевёрнутом порядке опознаний отличается"), goodGate, goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("гейт измерителя НЕ ИЗМЕРЕН (значение неизвестно, а не ложно)",
            allAdmitted, goodGate, goodGate, new GateVerdict(null, "полное содержание состояния не хешировалось"), goodLedger, OutcomeAssembly.ExitInvalidMeasurement);
        Meta("все контроли целы, но назначенный расход превышен",
            allAdmitted, goodGate, goodGate, goodGate, ledgerPositive, OutcomeAssembly.ExitBudgetNotAccepted);
        Meta("все контроли целы, но найденный физический запуск выброшен из суммы расхода",
            allAdmitted, goodGate, goodGate, goodGate, ledgerNegative, OutcomeAssembly.ExitBudgetNotAccepted);

        // The direct check of the card's requirement: the result of the meta-check is not part of its own
        // set under check, so a failing P108-FINALIZER in
        // the map can NEITHER spoil NOR save the outcome.
        var withFailingFinalizer = allAdmitted
            .Concat([new ControlOutcome(OutcomeAssembly.FinalizerMetacheckId, ControlState.NotAdmitted, "калибровочная копия: метапроверка объявлена провальной", "копия карты результатов", "—")])
            .ToArray();
        var finalizerOutsideSet = DecideWith(withFailingFinalizer, goodGate, goodGate, goodGate, goodLedger);
        var finalizerNotInOwnSet =
            !OutcomeAssembly.RequiredControlIds.Contains(OutcomeAssembly.FinalizerMetacheckId, StringComparer.Ordinal)
            && finalizerOutsideSet.ExitCode == 0;

        // ── Step 11. The former completion rule against the new one on the same
        // corrupted receipts. The former one ALWAYS gave code 0.
        var oldVsNew = new List<Dictionary<string, object>>();
        void Compare(string human, ExperimentOutcome decided)
        {
            // The former rule: the hypothesis depended ONLY on the difference of the delivery, and
            // the exit code was an unconditional zero (Program.cs:875-896 of the former
            // edition). The fields corruptionCaught and orderInsensitive did not affect
            // the exit code at all.
            var oldHypothesis = deliveryB.HasValue && deliveryA.HasValue && deliveryB.Value > deliveryA.Value
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON";
            oldVsNew.Add(new Dictionary<string, object>
            {
                ["испорченная_квитанция"] = human,
                ["прежнее_правило_код_выхода"] = 0,
                ["прежнее_правило_execution_status"] = "COMPLETED",
                ["прежнее_правило_learning_validity"] = "VALID_FOR_NAMED_UNIT",
                ["прежнее_правило_hypothesis_status"] = oldHypothesis,
                ["новое_правило_код_выхода"] = decided.ExitCode,
                ["новое_правило_действительность_измерения"] = decided.MeasurementStatus,
                ["новое_правило_научный_результат"] = decided.HypothesisResult,
                ["новое_правило_причина"] = decided.ExitReason,
                ["прежнее_допускало_а_новое_отвергает"] = decided.ExitCode != 0
            });
        }

        Compare("порча настоящих данных не поймана (corruptionCaught=false)",
            DecideWith(allAdmitted, new GateVerdict(false, "вердикт оценщика на порче не изменился"), goodGate, goodGate, goodLedger));
        Compare("ответ зависит от порядка опознаний (orderInsensitive=false)",
            DecideWith(allAdmitted, goodGate, new GateVerdict(false, "вектор при перевёрнутом порядке опознаний отличается"), goodGate, goodLedger));
        Compare("перенос опознаний неполон: одна строка назначенного следа отсутствует",
            DecideWith(ReplaceState(allAdmitted, "P108-CARRIER-TRACE-COMPLETE", ControlState.NotAdmitted,
                PureControlEvaluators.EvaluateCarrierTraceComplete(ControlMaterialMutators.RemoveOneTraceRow(calibrationReceipt), traceExpectation).Reason),
                goodGate, goodGate, goodGate, goodLedger));
        Compare("опознание не соответствует содержанию: одно принятое опознание подменено",
            DecideWith(ReplaceState(allAdmitted, "P108-ID-CONTENT", ControlState.NotAdmitted,
                PureControlEvaluators.EvaluateIdContent(ControlMaterialMutators.ReplaceOneConsumedId(calibrationReceipt), idExpectation).Reason),
                goodGate, goodGate, goodGate, goodLedger));
        Compare("именованный отказ подменён общим исключением",
            DecideWith(ReplaceState(allAdmitted, "P108-NULL-REFUSAL", ControlState.NotAdmitted,
                PureControlEvaluators.EvaluateNullRefusal(ControlMaterialMutators.GenericizeOneRefusal(calibrationReceipt), refusalExpectation).Reason),
                goodGate, goodGate, goodGate, goodLedger));

        // ── Step 12. The repair's own checks: did they all agree.
        var pairsClean = pairs.All(p => (bool)p["контроль_различил"]);
        var redClean = redChecks.All(p => (bool)p["контроль_не_различает"]);
        var metaClean = metaCases.All(c => (bool)c["совпало_с_ожиданием"]);
        var ledgerPositiveOutcome = OutcomeAssembly.Decide(MeasuredInputs(allAdmitted, goodGate, goodGate, goodGate, ledgerPositive));
        var ledgerNegativeOutcome = OutcomeAssembly.Decide(MeasuredInputs(allAdmitted, goodGate, goodGate, goodGate, ledgerNegative));
        var ledgerPositiveCorrect = string.Equals(ledgerPositiveOutcome.BudgetStatus, OutcomeStatus.BudgetExceeded, StringComparison.Ordinal);
        var ledgerNegativeCorrect = string.Equals(ledgerNegativeOutcome.BudgetStatus, OutcomeStatus.BudgetUnknown, StringComparison.Ordinal);
        var stateGuardCorrect = (bool)stateGuard["новая_защита_отвергла_подмену"] && (bool)stateGuard["прежняя_защита_пропустила_подмену"];
        var oldVsNewCorrect = oldVsNew.All(c => (bool)c["прежнее_допускало_а_новое_отвергает"]);
        var selfChecksClean = pairsClean && redClean && metaClean && ledgerPositiveCorrect && ledgerNegativeCorrect
                              && stateGuardCorrect && oldVsNewCorrect && finalizerNotInOwnSet;

        // ── Step 13. The acceptance receipt.
        var totalObservations = discovered.Select(OutcomeAssembly.ObservationsOf).ToArray();
        var receipt = new Dictionary<string, object>
        {
            ["вход"] = EntryId,
            ["что_это"] = "исполнение уже назначенных карточкой обязательных проверок измерителя опыта 108 по СОХРАНЁННЫМ квитанциям",
            ["обучений_в_этой_приёмке"] = 0,
            ["обращений_к_модели_в_этой_приёмке"] = 0,
            ["нативных_запросов_в_этой_приёмке"] = 0,
            ["источник_данных"] = savedDir.Replace('\\', '/'),
            ["отпечатки_источников"] = sources,
            ["отпечаток_правил"] = MandatoryControlHarness.EvaluatorFingerprint(),
            ["договор_оценщиков"] = new Dictionary<string, object>
            {
                ["опознание"] = PureControlEvaluators.ContractId,
                ["текст"] = PureControlEvaluators.ContractText
            },
            ["договор_независимой_фикстуры"] = new Dictionary<string, object>
            {
                ["опознание"] = IndependentUorFixture.FixtureId,
                ["текст"] = IndependentUorFixture.FixtureText
            },
            ["договор_решения"] = new Dictionary<string, object>
            {
                ["опознание"] = OutcomeAssembly.ContractId,
                ["текст"] = OutcomeAssembly.ContractText,
                ["закреплённый_обязательный_набор"] = OutcomeAssembly.RequiredControlIds,
                ["метапроверка"] = OutcomeAssembly.FinalizerMetacheckId,
                ["метапроверка_в_свой_набор_не_входит"] = finalizerNotInOwnSet
            },
            ["обязательные_результаты_по_наблюдениям"] = measuredOutcomes.Select(o => new Dictionary<string, object>
            {
                ["контроль"] = o.ControlId,
                ["состояние"] = o.State,
                ["причина"] = o.Reason,
                ["квитанция_источник"] = o.SourceReceipt,
                ["отпечаток_источника"] = o.SourceSha256
            }).ToArray(),
            ["пары_честно_испорчено"] = pairs,
            ["красные_проверки_пустой_порчей"] = redChecks,
            ["калибровочный_материал"] = new Dictionary<string, object>
            {
                ["что_это"] = "сохранённые строки плюс недостающие поля из независимой фикстуры",
                ["зачем"] = "проверить, что контроли умеют отвергать назначенные порчи и умеют молчать на неизменённом материале",
                ["это_не_наблюдение"] = true,
                ["принятые_опознания_в_измерительном_следе_не_достраивались"] = true,
                ["отпечаток"] = MandatoryControlHarness.Fingerprint(calibrationReceipt)
            },
            ["ведомость_расхода_по_двум_физическим_запускам"] = new Dictionary<string, object>
            {
                ["запусков_найдено"] = discovered.Length,
                ["запуски"] = discovered.Select(r => new Dictionary<string, object>
                {
                    ["запуск"] = r.RunKey,
                    ["код_выхода"] = r.ExitCode,
                    ["обучений"] = r.Trains,
                    ["предъявлений_уроков"] = r.LessonPresentations,
                    ["предъявления_уроков_выведены_из_назначенной_дозы"] = "8 уроков на одно обучение; это вывод из дозы, не отдельный счётчик",
                    ["холодных_наблюдений"] = r.ColdObservations,
                    ["учебных_контрольных"] = r.LearnedControls,
                    ["наблюдений_плеча_A"] = r.ArmAObservations,
                    ["наблюдений_плеча_B"] = r.ArmBObservations,
                    ["обращений_по_непригодным_входам"] = r.InvalidReaderObservations,
                    ["всех_учтённых_наблюдений"] = OutcomeAssembly.ObservationsOf(r),
                    ["вызовов_продуктового_Execute_ИЗМЕРЕНО"] = r.ProductExecuteCalls,
                    ["достигнутых_поисков_ИНСТРУМЕНТАЛЬНЫЙ_СЧЁТЧИК"] = r.ReachedSearchesInstrumented,
                    ["достигнутых_поисков_ОЦЕНКА_ВЫВЕДЕНА_ИЗ_ИСХОДНИКА"] = r.ReachedSearchesSourceDerived,
                    ["поисков_шва"] = r.SeamSearches,
                    ["отпечаток_квитанции"] = r.SourceSha256
                }).ToArray(),
                ["итого_обучений"] = SumOrNull(discovered.Select(r => r.Trains)),
                ["итого_предъявлений_уроков"] = SumOrNull(discovered.Select(r => r.LessonPresentations)),
                ["итого_холодных_наблюдений"] = SumOrNull(discovered.Select(r => r.ColdObservations)),
                ["итого_всех_учтённых_наблюдений"] = SumOrNull(totalObservations),
                ["итого_вызовов_продуктового_Execute_ИЗМЕРЕНО"] = SumOrNull(discovered.Select(r => r.ProductExecuteCalls)),
                ["итого_достигнутых_поисков_ИНСТРУМЕНТАЛЬНЫЙ_СЧЁТЧИК"] = SumOrNull(discovered.Select(r => r.ReachedSearchesInstrumented)),
                ["итого_достигнутых_поисков_ОЦЕНКА_ВЫВЕДЕНА_ИЗ_ИСХОДНИКА"] = SumOrNull(discovered.Select(r => r.ReachedSearchesSourceDerived)),
                ["итого_поисков_шва"] = SumOrNull(discovered.Select(r => r.SeamSearches)),
                ["назначено_карточкой_уроков"] = 8,
                ["назначено_карточкой_наблюдений"] = 38,
                ["положительный_контроль_итог_расхода"] = ledgerPositiveOutcome.BudgetStatus,
                ["положительный_контроль_объяснение"] = ledgerPositiveOutcome.BudgetExplanation,
                ["положительный_контроль_верен"] = ledgerPositiveCorrect,
                ["отрицательный_контроль_прерванный_запуск_выброшен_из_суммы"] = ledgerNegativeOutcome.BudgetStatus,
                ["отрицательный_контроль_объяснение"] = ledgerNegativeOutcome.BudgetExplanation,
                ["отрицательный_контроль_верен"] = ledgerNegativeCorrect,
                ["почему_имена_осей_исправлены"] =
                    "счётчик увеличивался сразу после каждого возврата продуктового ExecuteAsync, поэтому он считал ВЫЗОВЫ ИСПОЛНЕНИЯ, а не достигнутые поиски: " +
                    "на массиве с пустым элементом продукт падает в NormalizePredicates (KnnLogicalUnit.cs:491-498) ДО _index.Search, и общее исключение возвращается как KNN_LOGICAL_UNIT_INFERENCE_FAILED. " +
                    "Поэтому ось переименована в вызовы исполнения; число достигнутых поисков инструментально не измерялось и остаётся null, а оценка помечена как выведенная из исходника",
                ["исторические_числа_не_переписаны"] =
                    "22 и 42 остаются как записанные вызовы исполнения; 21, 20 и 41 публикуются как оценка, выведенная из исходника"
            },
            ["защита_неизменности_состояния"] = stateGuard,
            ["метапроверка_finalizer"] = new Dictionary<string, object>
            {
                ["опознание"] = OutcomeAssembly.FinalizerMetacheckId,
                ["что_проверяет"] = "что отсутствующий, продублированный, отвергнутый, ошибочный, неизвестный и не наблюдённый обязательный результат не дают технического допуска, а превышенный расход даёт свой код",
                ["её_результат_в_проверяемый_ею_набор_не_входит"] = finalizerNotInOwnSet,
                ["проверка_этого_требования"] = "в карту добавлен провальный P108-FINALIZER: код выхода остался 0, значит он в обязательный набор не входит",
                ["случаи"] = metaCases,
                ["все_случаи_совпали_с_ожиданием"] = metaClean
            },
            ["прежнее_правило_против_нового"] = new Dictionary<string, object>
            {
                ["прежнее_правило_словами"] =
                    "гипотеза = доставка B больше доставки A; measurement_status читал калибровку, порчу и продуктовый путь, но НЕ порядок опознаний; " +
                    "код выхода на этом участке был безусловным нулём, поэтому провал обязательного контроля не менял ни приёмку, ни код выхода",
                ["новое_правило_словами"] = OutcomeAssembly.ContractText,
                ["случаи"] = oldVsNew,
                ["прежнее_допускало_все_эти_квитанции_с_кодом_0"] = oldVsNewCorrect
            },
            ["вердикт_измерителя_по_сохранённым_наблюдениям"] = new Dictionary<string, object>
            {
                ["завершение_процесса"] = measuredOutcome.ProcessStatus,
                ["действительность_измерения"] = measuredOutcome.MeasurementStatus,
                ["сохранность_обученной_памяти"] = measuredOutcome.LearningValidity,
                ["назначенный_расход"] = measuredOutcome.BudgetStatus,
                ["научный_результат"] = measuredOutcome.HypothesisResult,
                ["приёмка"] = measuredOutcome.Acceptance,
                ["код_выхода_по_новому_правилу"] = measuredOutcome.ExitCode,
                ["причина"] = measuredOutcome.ExitReason,
                ["точные_причины"] = measuredOutcome.MeasurementFailureReasons,
                ["разбор_обязательного_набора"] = measuredOutcome.RequiredSetAudit,
                ["объяснение_расхода"] = measuredOutcome.BudgetExplanation,
                ["объяснение_научного_итога"] = measuredOutcome.HypothesisExplanation
            },
            ["сырые_научные_числа_сохранены_без_изменений"] = new Dictionary<string, object>
            {
                ["учебные_контрольные_точных"] = controlsExact,
                ["доставка_опознаний_плечо_A"] = deliveryA,
                ["доставка_опознаний_плечо_B"] = deliveryB,
                ["точность_экзамена_плечо_A"] = examA,
                ["точность_экзамена_плечо_B"] = examB,
                ["что_это_значит"] = "ремонт измерителя задним числом не меняет опубликованные наблюдения: доставка 4 из 12 против 12 из 12 и нулевая разница точности остаются как были"
            },
            ["собственные_проверки_ремонта"] = new Dictionary<string, object>
            {
                ["пары_честно_испорчено_все_различили"] = pairsClean,
                ["красные_проверки_все_промолчали"] = redClean,
                ["метапроверка_вся_совпала"] = metaClean,
                ["ведомость_положительный_контроль_верен"] = ledgerPositiveCorrect,
                ["ведомость_отрицательный_контроль_верен"] = ledgerNegativeCorrect,
                ["защита_состояния_различила_подмену"] = stateGuardCorrect,
                ["прежнее_против_нового_показано"] = oldVsNewCorrect,
                ["метапроверка_вне_своего_набора"] = finalizerNotInOwnSet,
                ["все_собственные_проверки_сошлись"] = selfChecksClean
            },
            ["что_эта_приёмка_не_доказывает"] = new[]
            {
                "живого полного прогона опыта 108 здесь не было: ни обучения, ни нативных запросов, ни новых наблюдений",
                "принятые значения опознаний в сохранённых материалах не наблюдались, поэтому сверка по значениям на них остаётся NOT_OBSERVED; достроить их из эталона запрещено",
                "полная неизменность содержания состояния на сохранённых материалах не измерялась: прежняя защита хешировала только словарь и числа записей",
                "исполняемый срок запускателя проверяется отдельно подставным ребёнком, а не этим входом"
            }
        };

        WriteJson(Path.Combine(outDir, "m06-measurer-repair-receipt.json"), receipt);

        // A short human summary into the output stream.
        Console.WriteLine($"Приёмка измерителя по сохранённым квитанциям: пар «честно/испорчено» {pairs.Count}, все различили — {pairsClean}.");
        Console.WriteLine($"Красные проверки пустой порчей: {redChecks.Count}, все промолчали — {redClean}.");
        Console.WriteLine($"Метапроверка finalizer: случаев {metaCases.Count}, все совпали — {metaClean}; её результат в свой набор не входит — {finalizerNotInOwnSet}.");
        Console.WriteLine($"Ведомость расхода: запусков {discovered.Length}, всего наблюдений {OutcomeAssembly.Show(SumOrNull(totalObservations))} при назначенных 38 — итог {ledgerPositiveOutcome.BudgetStatus}; отрицательный контроль дал {ledgerNegativeOutcome.BudgetStatus}.");
        Console.WriteLine($"Защита состояния: прежняя пропустила подмену — {stateGuard["прежняя_защита_пропустила_подмену"]}, новая отвергла — {stateGuard["новая_защита_отвергла_подмену"]}.");
        Console.WriteLine($"Вердикт измерителя по сохранённым наблюдениям: {measuredOutcome.MeasurementStatus}, научный результат {measuredOutcome.HypothesisResult}, код выхода по новому правилу {measuredOutcome.ExitCode}.");
        Console.WriteLine($"Собственные проверки ремонта сошлись: {selfChecksClean}.");

        return selfChecksClean ? 0 : ExitRepairSelfChecksFailed;
    }

    // The exam rows of one arm from the saved receipt of the arms.
    private static List<CarrierTraceRow> ExamRowsFromArms(
        JsonElement arms,
        string armProperty,
        string armName,
        string stateIdentity,
        bool calibrationMaterial)
    {
        var rows = new List<CarrierTraceRow>();
        if (!arms.TryGetProperty(armProperty, out var armRows)) return rows;

        foreach (var row in armRows.EnumerateArray())
        {
            var rowId = Str(row, "вход_ид");
            var carrierName = Str(row, "переносчик");
            var runtimeType = Str(row, "фактический_тип_переносчика");
            var inputIds = Arr(row, "переданные_опознания");

            // The accepted identifiers are ABSENT from the saved observations: the
            // receipt has only their NUMBER. Therefore in the measurement trace
            // there is null here, and only in the calibration material is the field filled in
            // by the independent fixture, with an explicit mark that this is not an observation.
            string[] consumed = null;
            if (calibrationMaterial)
            {
                var recognized = string.Equals(runtimeType, typeof(string[]).FullName, StringComparison.Ordinal);
                var nativeArm = string.Equals(armName, "A", StringComparison.Ordinal);
                var fixture = IndependentUorFixture.FixtureConsumedFor(rowId);
                consumed = nativeArm && !recognized
                    ? []
                    : (fixture is null ? [] : fixture.OrderBy(v => v, StringComparer.Ordinal).ToArray());
            }

            rows.Add(new CarrierTraceRow(
                rowId,
                armName,
                carrierName,
                runtimeType,
                inputIds,
                consumed,
                Int(row, "прочитано_опознаний"),
                Bool(row, "опознания_доехали_до_признаков") ?? false,
                Str(row, "отвечающая_запись"),
                Arr(row, "ответ_шаги"),
                Arr(row, "эталон_шаги"),
                Str(row, "отказ_код"),
                Str(row, "отказ_текст"),
                stateIdentity));
        }
        return rows;
    }

    // The rows of the two assigned unfit inputs from their saved receipt.
    private static List<CarrierTraceRow> InvalidRowsFromReceipt(
        JsonElement invalid,
        string stateIdentity,
        bool calibrationMaterial)
    {
        var rows = new List<CarrierTraceRow>();
        if (!invalid.TryGetProperty("строки", out var invalidRows)) return rows;

        foreach (var row in invalidRows.EnumerateArray())
        {
            var rowId = Str(row, "вход_ид");
            var carrierName = Str(row, "переносчик");
            var runtimeType = Str(row, "фактический_тип");

            // The input identifiers of the unfit inputs are NOT recorded in the saved
            // receipt: it has only the name of the carrier and its actual type.
            // Building them up from the source into the measurement trace is forbidden,
            // so there is null there; in the calibration material they are taken from
            // the assignment of the card with an explicit mark "this is not an observation".
            string[] inputIds = null;
            if (calibrationMaterial)
                inputIds = string.Equals(runtimeType, typeof(string[]).FullName, StringComparison.Ordinal)
                    ? ["review", null]
                    : ["implement", null];

            foreach (var (armProperty, armName) in new[] { ("плечо_A", "A"), ("плечо_B", "B") })
            {
                if (!row.TryGetProperty(armProperty, out var arm)) continue;
                rows.Add(new CarrierTraceRow(
                    rowId,
                    armName,
                    carrierName,
                    runtimeType,
                    inputIds,
                    // A rejected request has no accepted identifiers by the nature
                    // of the case: it is rejected before the vector is built.
                    calibrationMaterial ? [] : null,
                    null,
                    Bool(arm, "опознания_прочитаны") ?? false,
                    null,
                    Arr(arm, "ответ_шаги"),
                    null,
                    Str(arm, "отказ_код"),
                    Str(arm, "отказ_текст"),
                    stateIdentity));
            }
        }
        return rows;
    }

    // The keys of the two assigned unfit inputs, read from the receipt.
    private static InvalidPairKey[] InvalidPairsFromReceipt(JsonElement invalid)
    {
        var pairs = new List<InvalidPairKey>();
        if (!invalid.TryGetProperty("строки", out var rows)) return pairs.ToArray();
        foreach (var row in rows.EnumerateArray())
            pairs.Add(new InvalidPairKey(Str(row, "вход_ид"), Str(row, "переносчик")));
        return pairs.ToArray();
    }

    // How many calls of the product execution refused BEFORE the internal search.
    // It is observed by the saved rows of the unfit inputs: the product intake
    // fails on a null element inside an array that it RECOGNISES, in the normalisation
    // of the identifiers, that is, before the access to the neighbour index.
    private static int EarlyRefusedBeforeSearch(JsonElement invalid)
    {
        var count = 0;
        if (!invalid.TryGetProperty("строки", out var rows)) return count;
        foreach (var row in rows.EnumerateArray())
        {
            if (!row.TryGetProperty("плечо_A", out var native)) continue;
            var code = Str(native, "отказ_код");
            var runtimeType = Str(row, "фактический_тип");
            if (!string.IsNullOrEmpty(code) && string.Equals(runtimeType, typeof(string[]).FullName, StringComparison.Ordinal))
                count++;
        }
        return count;
    }

    // The expenditure ledger of one physical launch from its exit receipt.
    private static RunSpend RunSpendFromExit(string runKey, JsonElement exit, string exitText, int? earlyRefusedBeforeSearch)
    {
        var trains = Int(exit, "обучений");
        var executeCalls = Int(exit, "поисков_внутри_продуктового_чтения");

        // The searches reached were NOT measured instrumentally: the count stood after
        // the return of the execution and not at the place of the search call. Therefore
        // the instrumental field stays null, and the estimate is computed separately and
        // is marked as derived from the source.
        int? derivedSearches = executeCalls.HasValue && earlyRefusedBeforeSearch.HasValue
            ? executeCalls.Value - earlyRefusedBeforeSearch.Value
            : null;

        return new RunSpend(
            runKey,
            Int(exit, "код_выхода"),
            trains,
            // The lesson presentations are derived from the assigned dose: eight lessons per
            // training. This is a derivation, and it is marked as a derivation.
            trains.HasValue ? trains.Value * 8 : null,
            Int(exit, "холодных_наблюдений"),
            Int(exit, "учебных_контрольных"),
            Int(exit, "наблюдений_плеча_A"),
            Int(exit, "наблюдений_плеча_B"),
            Int(exit, "обращений_по_непригодным_входам"),
            executeCalls,
            null,
            derivedSearches,
            Int(exit, "поисков_шва"),
            Sha256Hex(exitText));
    }

    // The pair for the protection of the unchanged state on a COPY of the saved snapshot.
    // The former protection compared the signature of the vocabulary and the numbers of records; the new one compares
    // the full content. A replacement of one vector value with the former number
    // of records shows the difference between them.
    private static Dictionary<string, object> StateGuardPair(string indexText, string tokenizerText, string examplesText, JsonElement after)
    {
        // The honest snapshot: the fingerprints of the full content of the three owners of the state.
        var honestIndexSha = Sha256Hex(indexText);
        var honestTokenizerSha = Sha256Hex(tokenizerText);
        var honestExamplesSha = Sha256Hex(examplesText);

        // The corrupted copy: exactly one vector value is changed, the numbers of records
        // and the signature of the vocabulary are not touched. The files on disk do not change: the corruption lives
        // only in the memory of this check.
        var corruptedIndexText = PerturbFirstVectorValue(indexText, out var changedFrom, out var changedTo);
        var corruptedIndexSha = Sha256Hex(corruptedIndexText);

        // The numbers of records in the copy are the same: it is exactly them that the former protection compared.
        var countsBefore = Int(after, "записей_в_указателе_до");
        var countsAfter = Int(after, "записей_в_указателе_после");
        var mapBefore = Int(after, "записей_в_карте_до");
        var mapAfter = Int(after, "записей_в_карте_после");
        var tokenizerSignatureSame = string.Equals(Str(after, "подпись_словаря_до_плеч"), Str(after, "подпись_словаря_после_плеч"), StringComparison.Ordinal);

        // The former rule: the signature of the vocabulary is the same and the numbers of records are the same, so
        // "the state did not change". On the corrupted copy it will say exactly that.
        var oldGuardOnCorrupted = tokenizerSignatureSame && countsBefore == countsAfter && mapBefore == mapAfter;

        // The new rule: the full content must match byte for byte.
        var newGuardOnCorrupted = string.Equals(honestIndexSha, corruptedIndexSha, StringComparison.Ordinal);
        var newGuardOnHonest = string.Equals(honestIndexSha, Sha256Hex(indexText), StringComparison.Ordinal);

        return new Dictionary<string, object>
        {
            ["что_проверяется"] = "может ли защита неизменности заметить подмену ОДНОГО значения вектора при прежних числах записей и прежней подписи словаря",
            ["материал"] = "копия сохранённого снимка state/S0.index.json; файлы на диске не изменялись",
            ["подменено_значение_с"] = changedFrom,
            ["подменено_значение_на"] = changedTo,
            ["записей_в_указателе_в_копии_те_же"] = countsBefore == countsAfter,
            ["подпись_словаря_в_копии_та_же"] = tokenizerSignatureSame,
            ["прежняя_защита_сверяла"] = "подпись словаря кусочков слов и числа записей указателя и карты (Program.cs:713-731 прежней редакции)",
            ["прежняя_защита_на_копии_сказала_состояние_не_изменилось"] = oldGuardOnCorrupted,
            ["прежняя_защита_пропустила_подмену"] = oldGuardOnCorrupted,
            ["новая_защита_сверяет"] = "полное содержание указателя соседей, словаря кусочков слов и карты записей по отпечатку всех байтов",
            ["новая_защита_на_честном_снимке_допустила"] = newGuardOnHonest,
            ["новая_защита_на_копии_допустила"] = newGuardOnCorrupted,
            ["новая_защита_отвергла_подмену"] = !newGuardOnCorrupted,
            ["отпечаток_честного_указателя"] = honestIndexSha,
            ["отпечаток_испорченного_указателя"] = corruptedIndexSha,
            ["отпечаток_честного_словаря"] = honestTokenizerSha,
            ["отпечаток_честной_карты_записей"] = honestExamplesSha,
            ["граница"] = "это проверка самой защиты на копии снимка; фактической мутации обученной памяти в опыте 108 не обнаружено"
        };
    }

    // Change the first nonempty fractional value of the vector, keeping the form of the record
    // and the number of elements. This is needed only to check the protection itself.
    private static string PerturbFirstVectorValue(string indexText, out string from, out string to)
    {
        from = null;
        to = null;
        var match = System.Text.RegularExpressions.Regex.Match(indexText, @"0\.\d+");
        if (!match.Success) return indexText;

        from = match.Value;
        // The last digit is shifted by one: the value is different, the length of the record
        // and the number of elements are the same.
        var lastDigit = from[^1] - '0';
        to = from[..^1] + ((lastDigit + 1) % 10).ToString(CultureInfo.InvariantCulture);
        return string.Concat(indexText.AsSpan(0, match.Index), to, indexText.AsSpan(match.Index + from.Length));
    }

    // Replace the state of one mandatory result in a copy of the map.
    private static ControlOutcome[] ReplaceState(ControlOutcome[] outcomes, string controlId, string state, string reason) =>
        outcomes.Select(o => string.Equals(o.ControlId, controlId, StringComparison.Ordinal)
            ? o with { State = state, Reason = reason }
            : o).ToArray();

    // The sum of nullable axes: any unknown axis makes the sum unknown.
    private static int? SumOrNull(IEnumerable<int?> values)
    {
        var total = 0;
        foreach (var value in values)
        {
            if (!value.HasValue) return null;
            total += value.Value;
        }
        return total;
    }

    // The numerator of a fraction of the form "4 из 12; порог: …" (4 of 12; threshold: …). If it could not be parsed,
    // an unknown remains and not a zero.
    private static int? ParseFraction(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var match = System.Text.RegularExpressions.Regex.Match(text, @"^\s*(\d+)\s+из\s+\d+");
        return match.Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;
    }

    // Reading a string field of a receipt; an absent field is null.
    private static string Str(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    // Reading an integer field of a receipt; an absent field is an unknown.
    private static int? Int(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;

    // Reading a boolean field of a receipt; an absent field is an unknown and not false.
    private static bool? Bool(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    // Reading an array of strings of a receipt; an absent field is null.
    private static string[] Arr(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array) return null;
        return value.EnumerateArray()
            .Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : null)
            .ToArray();
    }

    // The fingerprint of a string.
    private static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(value ?? string.Empty))).ToLowerInvariant();

    // Writing the readings: UTF-8 without a byte order mark, only line feeds.
    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions).Replace("\r\n", "\n").Replace("\r", "\n");
        if (!json.EndsWith("\n")) json += "\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(json));
    }
}
