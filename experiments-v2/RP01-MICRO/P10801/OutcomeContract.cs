// The outcome of experiment one hundred and eight is moved into ONE pure decision function.
//
// WHY THIS FILE EXISTS, IN SIMPLE WORDS. The former completion branch
// of experiment 108 computed the mandatory controls, wrote them into the readings and
// exited with the code "success" regardless of what these controls showed.
// The check confirmed this on the saved data: with "the corruption is not caught"
// (corruptionCaught=false) the program still gave execution_status
// COMPLETED, learning_validity VALID_FOR_NAMED_UNIT, hypothesis_status
// SUPPORTED_FOR_NAMED_METRIC and exit code 0; and with "the answer depends on the order
// of the identifiers" (orderInsensitive=false) there remained even a positive
// measurement_status, because this field did not read that control at all.
//
// Here the outcome is separated into distinct questions, and each has its own answer:
//   1. The completion of the process: did the program reach the end?
//   2. The validity of the measurement: are the mandatory controls intact?
//   3. The preservation of the trained memory: are the training controls above the threshold?
//   4. The keeping of the assigned expenditure: did it fit into the assigned dose?
//   5. The scientific result: did the delivery of the identifiers grow, fall or not change?
//
// The main rules that this repairs:
//   - a failure of ANY mandatory control makes the measurement invalid
//     and changes the exit code; the scientific numbers are kept as raw ones in this case;
//   - an absent, duplicated, erroneous, unknown or NOT OBSERVED
//     mandatory result is a technical refusal and not a success;
//   - an unmeasured quantity is null and not 0 and not false: an unknown does not
//     turn into "checked and good";
//   - an overrun of the assigned dose is an outcome of its own that is not accepted, it does not
//     dissolve in the general word "success" and does not become a scientific refutation.
//
// The decision is made by ONE function OutcomeAssembly.Decide. It is called both by the live
// run (the stage of writing the readings) and by the repeated analysis by the saved
// receipts (the entry --verify-saved). Therefore the check on the saved data
// checks precisely the rule by which the live run exits and not a copy.

namespace P10801;

// The names of the states. This is a contract: whoever reads the readings checks against these same
// words and does not guess them from the text of the report.
internal static class OutcomeStatus
{
    // The process reached the end of its work.
    internal const string ProcessCompleted = "COMPLETED";

    // The process stopped before the comparison of the arms.
    internal const string ProcessStoppedBeforeArms = "STOPPED_BEFORE_ARMS";

    // The measurement is valid: all the mandatory controls are intact and were observed.
    internal const string MeasurementValid = "VALID_MEASUREMENT";

    // The measurement is invalid: at least one mandatory control did not pass,
    // was not observed, is absent, is duplicated or gave an error.
    internal const string MeasurementInvalid = "INVALID_MEASUREMENT";

    // The trained memory is preserved: the training controls are above the threshold of degeneration.
    internal const string LearningValid = "VALID_FOR_NAMED_UNIT";

    // The trained memory is not confirmed by the training controls.
    internal const string LearningInvalid = "INVALID_INCOMPLETE_COMPARISON";

    // The expenditure fitted into the assigned dose.
    internal const string BudgetWithin = "WITHIN_ASSIGNED_BUDGET";

    // The expenditure exceeded the assigned dose: this happened, and this is recorded.
    internal const string BudgetExceeded = "EXCEEDED";

    // The expenditure is unknown: at least one axis was not observed. Unknown is NOT zero.
    internal const string BudgetUnknown = "UNKNOWN_NOT_ZERO";

    // The delivery of the identifiers in arm B is higher than in arm A.
    internal const string ArmBBetter = "ARM_B_BETTER_FOR_NAMED_METRIC";

    // The delivery of the identifiers in arm B is lower than in arm A.
    internal const string ArmBWorse = "ARM_B_WORSE_FOR_NAMED_METRIC";

    // The difference is zero. This is a normal scientific answer and not a failure of the measuring tool.
    internal const string NoObservedGain = "NO_OBSERVED_GAIN";

    // No scientific result is claimed: the measurement cannot be trusted.
    internal const string HypothesisNotMeasured = "NOT_MEASURED";

    // The outcome is accepted as a whole.
    internal const string AcceptancePass = "PASS";

    // The outcome is NOT accepted: the reason is named in a separate field.
    internal const string AcceptanceNotAccepted = "NOT_ACCEPTED";
}

// The states of one mandatory result. This is exactly what the former
// execution did not have: "not observed" and "error" are named separately from "bad".
internal static class ControlState
{
    // The control was performed and admitted the material.
    internal const string Admitted = "ADMITTED";

    // The control was performed and REJECTED the material: the reason is named.
    internal const string NotAdmitted = "NOT_ADMITTED";

    // The control could not be performed: the materials do not have the needed observation.
    // This is neither a success nor a failure of the data: it is an unknown, and it gives no PASS.
    internal const string NotObserved = "NOT_OBSERVED";

    // The control broke down with an error of its own.
    internal const string Error = "ERROR";

    // A state value that is not from the contract: reading it as a success is forbidden.
    internal const string Unknown = "UNKNOWN";
}

// The verdict of a mandatory control: the state and the exact reason in human
// language. This type has NO name of the corruption and no expected outcome: the evaluator does not
// receive them and cannot receive them.
internal sealed record OutcomeVerdict(string State, string Reason)
{
    // The short question "did it admit": everything that is not ADMITTED is not an admission.
    internal bool Admitted => string.Equals(State, ControlState.Admitted, StringComparison.Ordinal);
}

// One mandatory result with a binding to its source: which control, what it
// said, from which receipt the material is taken and what its fingerprint is.
internal sealed record ControlOutcome(
    // The pinned identifier of the mandatory control, for example P108-ID-CONTENT.
    string ControlId,
    // The state from the contract ControlState.
    string State,
    // The reason in human language.
    string Reason,
    // The path of the receipt by which this result was delivered.
    string SourceReceipt,
    // The fingerprint of the content of this receipt.
    string SourceSha256);

// The verdict of a named gate of the measuring tool. The value is NULLABLE on purpose:
// null means "not measured", and this is not the same as false.
internal sealed record GateVerdict(bool? Value, string Reason);

// The expenditure ledger of ONE physical launch. All the axes are nullable: if
// an axis was not observed in the receipt, an unknown remains and not a zero.
internal sealed record RunSpend(
    // The key of the launch: which physical process it is and where its receipt is.
    string RunKey,
    // The exit code of this physical launch.
    int? ExitCode,
    // Trainings in this launch.
    int? Trains,
    // Lesson presentations in this launch.
    int? LessonPresentations,
    // Cold observations "there is no trained unit".
    int? ColdObservations,
    // Training controls.
    int? LearnedControls,
    // Observations of arm A.
    int? ArmAObservations,
    // Observations of arm B.
    int? ArmBObservations,
    // Calls to the readers on the assigned unfit inputs.
    int? InvalidReaderObservations,
    // Calls of the product ExecuteAsync: this is a MEASURED counter.
    int? ProductExecuteCalls,
    // Internal searches reached: an INSTRUMENTAL counter. It does not exist,
    // so the field must be null: there was no count at the place of the call.
    int? ReachedSearchesInstrumented,
    // Internal searches reached: an estimate DERIVED FROM THE SOURCE.
    int? ReachedSearchesSourceDerived,
    // Searches of the seam when the vector is restored.
    int? SeamSearches,
    // The fingerprint of the receipt of this launch.
    string SourceSha256);

// The common expenditure ledger over ALL the physical launches of one logical attempt.
internal sealed record BudgetLedger(
    // Lessons assigned by the card.
    int AssignedLessons,
    // Observations assigned by the card.
    int AssignedObservations,
    // All the launch receipts found in the materials.
    RunSpend[] DiscoveredRuns,
    // The keys of the launches that ENTERED the sum. If a found launch did not
    // enter the sum, the ledger must refuse and must not show a smaller figure.
    string[] SummedRunKeys);

// The inputs of the decision on the outcome: everything that is needed to name the five results.
internal sealed record OutcomeInputs(
    // The process reached the completion branch.
    bool ProcessReachedCompletion,
    // The mandatory results received. The list MAY be incomplete,
    // duplicated or contain unknown states: it is precisely this that
    // the finalizer must catch, it must not trust the list.
    ControlOutcome[] ReceivedOutcomes,
    // The named gates of the measuring tool. The absence of a measurement is null.
    GateVerdict Calibration,
    GateVerdict CorruptionCaught,
    GateVerdict ProductPathEquality,
    GateVerdict OrderControl,
    GateVerdict StateUnchangedFullContent,
    // The number of exact training controls and the threshold of degeneration for them.
    int? ControlsExact,
    int ControlsDegeneracyThreshold,
    // The raw scientific numbers. They are kept regardless of the technical outcome.
    int? ArmADelivered,
    int? ArmBDelivered,
    int? ArmAExamExact,
    int? ArmBExamExact,
    // The common expenditure ledger over all the physical launches.
    BudgetLedger Budget,
    // What the saved state was read with.
    string StateReadMode,
    // Who used the result.
    string TransferStatus);

// The five results, the outcome of the acceptance, the exit code and the human explanations.
internal sealed record ExperimentOutcome(
    // 1. The completion of the process.
    string ProcessStatus,
    // 2. The validity of the measurement.
    string MeasurementStatus,
    // 3. The preservation of the trained memory.
    string LearningValidity,
    // 4. The keeping of the assigned expenditure.
    string BudgetStatus,
    // 5. The scientific result.
    string HypothesisResult,
    // The mode of reading the saved state.
    string StateReadMode,
    // The transfer: who used the result.
    string TransferStatus,
    // The acceptance as a whole.
    string Acceptance,
    // The numeric exit code of the process.
    int ExitCode,
    // The short reason for the exit code.
    string ExitReason,
    // The exact reasons for the invalidity of the measurement.
    string[] MeasurementFailureReasons,
    // The analysis of the mandatory set: for each pinned identifier, what happened to it.
    string[] RequiredSetAudit,
    // The human explanation of the expenditure.
    string BudgetExplanation,
    // The human explanation of the scientific outcome.
    string HypothesisExplanation);

// The decision on the outcome. A pure function: no reading of files, no writing, no access
// to the trainable memory. Therefore it can be run on the saved materials.
internal static class OutcomeAssembly
{
    // The exit code "the experiment is completed and accepted".
    internal const int ExitCompleted = 0;

    // The codes 2, 3, 4, 5 and 6 are already taken in this host by early refusals:
    // 2: the evaluator did not pass the calibration; 3: arm A did not prove the product
    // path; 4: the training is refused; 5: the seam of the trained unit is unavailable;
    // 6: the trained state changed between the arms. Therefore for the new
    // outcomes the nearest free numbers are taken, and their reader is assigned right here.
    internal const int ExitInvalidMeasurement = 7;

    // The exit code "the assigned expenditure is not accepted": an overrun or an unknown.
    internal const int ExitBudgetNotAccepted = 8;

    // THE PINNED mandatory set. It is set HERE and does not depend on the list
    // of the results received: otherwise an absent control would simply "disappear"
    // from the check. Card P108, line 24, assigned exactly these three.
    internal static readonly string[] RequiredControlIds =
    [
        "P108-CARRIER-TRACE-COMPLETE",
        "P108-ID-CONTENT",
        "P108-NULL-REFUSAL"
    ];

    // The identifier of the meta-check. Its result is NOT part of ITS OWN set under check:
    // this is a direct requirement of the card, and it is checked by a separate predicate.
    internal const string FinalizerMetacheckId = "P108-FINALIZER";

    // The name of the decision contract. The fingerprint of this text is written next to the outcome,
    // so that a replacement of the rule between the honest and the corrupted analysis is visible.
    internal const string ContractId = "P108-OUTCOME-ASSEMBLY-v1";

    // The text of the decision contract is exactly the rule in words.
    internal const string ContractText =
        "завершение процесса, действительность измерения, сохранность памяти, назначенный расход и научный результат хранятся раздельно; " +
        "обязательный набор закреплён в договоре и не зависит от списка полученных результатов; " +
        "отсутствующий, продублированный, отвергнутый, ошибочный, неизвестный и не наблюдённый обязательный результат — технический отказ; " +
        "провал любого названного гейта измерителя — недействительное измерение и ненулевой код выхода; " +
        "непомеренная величина остаётся null и не читается как ноль или как успех; " +
        "перерасход назначенной дозы и неизвестный расход — собственные непринимаемые итоги; " +
        "научный результат не заявляется при недействительном измерении, но сырые числа сохраняются; " +
        "нулевая разница между плечами при действительном измерении — успешное техническое исполнение; " +
        "результат метапроверки finalizer в проверяемый ею обязательный набор не входит";

    // Name the five results by the inputs.
    internal static ExperimentOutcome Decide(OutcomeInputs inputs)
    {
        // 1. The completion of the process: whether the program reached the completion branch.
        var processStatus = inputs.ProcessReachedCompletion
            ? OutcomeStatus.ProcessCompleted
            : OutcomeStatus.ProcessStoppedBeforeArms;

        // 2. The validity of the measurement. The EXACT reasons for each
        // failure are collected: the words "not passed" alone are not enough for a repair.
        var failures = new List<string>();
        var audit = new List<string>();

        // First comes the analysis of the pinned mandatory set. What is checked is not
        // "what was sent" but "what must be there", so we go by RequiredControlIds.
        foreach (var requiredId in RequiredControlIds)
        {
            // How many results came with precisely this identifier.
            var matches = inputs.ReceivedOutcomes is null
                ? []
                : inputs.ReceivedOutcomes.Where(o => string.Equals(o.ControlId, requiredId, StringComparison.Ordinal)).ToArray();

            // None: the mandatory result is ABSENT.
            if (matches.Length == 0)
            {
                failures.Add($"обязательный результат '{requiredId}' отсутствует в материалах: технический отказ, а не успех");
                audit.Add($"{requiredId} = MISSING (результата нет)");
                continue;
            }

            // More than one: the mandatory result is DUPLICATED. Which of them
            // is the real one is unknown, so this is a refusal and not a choice of the best.
            if (matches.Length > 1)
            {
                failures.Add($"обязательный результат '{requiredId}' продублирован {matches.Length} раза: какой из них настоящий — неизвестно");
                audit.Add($"{requiredId} = DUPLICATE (результатов {matches.Length})");
                continue;
            }

            // Exactly one result: its state is read by the contract.
            var outcome = matches[0];
            var state = outcome.State ?? ControlState.Unknown;
            var known = state is ControlState.Admitted or ControlState.NotAdmitted
                or ControlState.NotObserved or ControlState.Error;

            // Reading a state outside the contract as a success is forbidden.
            if (!known)
            {
                failures.Add($"обязательный результат '{requiredId}' имеет состояние вне договора '{state}': читать его как успех запрещено");
                audit.Add($"{requiredId} = {ControlState.Unknown} ('{state}')");
                continue;
            }

            // An admission is the only state that lets through further.
            if (state == ControlState.Admitted)
            {
                audit.Add($"{requiredId} = {ControlState.Admitted} по квитанции '{outcome.SourceReceipt}' (отпечаток {Shorten(outcome.SourceSha256)}): {outcome.Reason}");
                continue;
            }

            // Rejected, not observed or broken down with an error: each case
            // is named with its own word, and each forbids a technical PASS.
            var human = state switch
            {
                ControlState.NotAdmitted => "контроль ОТВЕРГ материал",
                ControlState.NotObserved => "нужного наблюдения в материалах НЕТ, значение неизвестно",
                _ => "контроль сорвался собственной ошибкой"
            };
            failures.Add($"обязательный результат '{requiredId}': {human} — {outcome.Reason}");
            audit.Add($"{requiredId} = {state} по квитанции '{outcome.SourceReceipt}': {outcome.Reason}");
        }

        // The results sent that are not in the mandatory set are not part of
        // the acceptance: they are recorded but can neither permit nor forbid anything.
        if (inputs.ReceivedOutcomes is not null)
        {
            foreach (var extra in inputs.ReceivedOutcomes
                .Where(o => !RequiredControlIds.Contains(o.ControlId, StringComparer.Ordinal)))
            {
                // A direct requirement of the card: the result of the meta-check is not part of its own
                // set under check, so it is marked separately.
                var note = string.Equals(extra.ControlId, FinalizerMetacheckId, StringComparison.Ordinal)
                    ? "метапроверка: в проверяемый ею обязательный набор не входит"
                    : "сверх обязательного набора: на приёмку не влияет";
                audit.Add($"{extra.ControlId} = {extra.State} ({note})");
            }
        }

        // Then come the named gates of the measuring tool. Each is mandatory; null in any of them
        // means "not measured", and this also forbids a technical PASS. It is precisely
        // here that both counterexamples of the check are closed: "the corruption is not caught" and "the answer
        // depends on the order of the identifiers" no longer pass as a fit measuring tool.
        CheckGate(failures, audit, "калибровка оценщика", inputs.Calibration);
        CheckGate(failures, audit, "вердикт меняется на порче настоящих данных", inputs.CorruptionCaught);
        CheckGate(failures, audit, "плечо A доказано продуктовым путём чтения", inputs.ProductPathEquality);
        CheckGate(failures, audit, "порядок опознаний в признаки не попадает", inputs.OrderControl);
        CheckGate(failures, audit, "полное содержание обученного состояния между плечами не изменилось", inputs.StateUnchangedFullContent);

        // The measurement is valid only if not a single reason is left.
        var measurementStatus = failures.Count == 0
            ? OutcomeStatus.MeasurementValid
            : OutcomeStatus.MeasurementInvalid;

        // 3. The preservation of the trained memory is a separate result of its own. An unknown
        // number of exact controls does not turn into a zero and gives no admission.
        var learningValidity = inputs.ControlsExact.HasValue && inputs.ControlsExact.Value > inputs.ControlsDegeneracyThreshold
            ? OutcomeStatus.LearningValid
            : OutcomeStatus.LearningInvalid;

        // 4. The keeping of the assigned expenditure is a result of its own.
        var (budgetStatus, budgetExplanation) = DecideBudget(inputs.Budget);

        // 5. The scientific result. With an invalid measurement it is NOT claimed:
        // the raw numbers are kept but do not become a conclusion. And conversely,
        // a technical error is not rewritten into "no effect was observed".
        string hypothesisResult;
        string hypothesisExplanation;
        var rawDelivery = $"доставка опознаний: плечо A {Show(inputs.ArmADelivered)} из 12, плечо B {Show(inputs.ArmBDelivered)} из 12; " +
                          $"точность экзамена A {Show(inputs.ArmAExamExact)} из 12, B {Show(inputs.ArmBExamExact)} из 12";

        if (measurementStatus == OutcomeStatus.MeasurementInvalid)
        {
            hypothesisResult = OutcomeStatus.HypothesisNotMeasured;
            hypothesisExplanation =
                "научный результат не заявляется: измерение недействительно. Сырые числа сохранены в показаниях, " +
                "но выводом не становятся (" + rawDelivery + "). Технический отказ измерителя — это НЕ отсутствие наблюдённого эффекта";
        }
        else if (!inputs.ArmADelivered.HasValue || !inputs.ArmBDelivered.HasValue)
        {
            // An unmeasured delivery stays an unknown and not a zero difference.
            hypothesisResult = OutcomeStatus.HypothesisNotMeasured;
            hypothesisExplanation = "научный результат не заявляется: доставка опознаний хотя бы в одном плече не наблюдалась (" + rawDelivery + ")";
        }
        else if (inputs.ArmBDelivered.Value > inputs.ArmADelivered.Value)
        {
            hypothesisResult = OutcomeStatus.ArmBBetter;
            hypothesisExplanation = rawDelivery + $"; разница плечо B минус плечо A по доставке {inputs.ArmBDelivered.Value - inputs.ArmADelivered.Value:+0;-0;0}";
        }
        else if (inputs.ArmBDelivered.Value < inputs.ArmADelivered.Value)
        {
            hypothesisResult = OutcomeStatus.ArmBWorse;
            hypothesisExplanation = rawDelivery + $"; разница плечо B минус плечо A по доставке {inputs.ArmBDelivered.Value - inputs.ArmADelivered.Value:+0;-0;0}";
        }
        else
        {
            // A zero difference. This is a normal scientific answer and not a refusal.
            hypothesisResult = OutcomeStatus.NoObservedGain;
            hypothesisExplanation = rawDelivery + "; разница по доставке нулевая: выигрыша не наблюдается. " +
                "Это нормальный научный результат и успешное техническое исполнение";
        }

        // The acceptance as a whole. The sign of the scientific difference does NOT affect the acceptance: it is precisely this
        // rule that repairs both substitutions, "zero difference = refusal" and "nice
        // numbers = success with a failed or not observed control".
        var accepted = processStatus == OutcomeStatus.ProcessCompleted
                       && measurementStatus == OutcomeStatus.MeasurementValid
                       && budgetStatus == OutcomeStatus.BudgetWithin;

        // The exit code. An invalid measurement matters more than the expenditure: first
        // it is reported that the measurement cannot be trusted.
        int exitCode;
        string exitReason;
        if (!inputs.ProcessReachedCompletion)
        {
            exitCode = ExitInvalidMeasurement;
            exitReason = "процесс не дошёл до ветки завершения";
        }
        else if (measurementStatus == OutcomeStatus.MeasurementInvalid)
        {
            exitCode = ExitInvalidMeasurement;
            exitReason = "измерение недействительно: " + string.Join("; ", failures);
        }
        else if (budgetStatus != OutcomeStatus.BudgetWithin)
        {
            exitCode = ExitBudgetNotAccepted;
            exitReason = "назначенный расход не принят: " + budgetExplanation;
        }
        else
        {
            exitCode = ExitCompleted;
            exitReason = "опыт завершён, измерение действительно, расход в пределах назначенного";
        }

        // The ready outcome. All the results are named separately.
        return new ExperimentOutcome(
            processStatus,
            measurementStatus,
            learningValidity,
            budgetStatus,
            hypothesisResult,
            inputs.StateReadMode,
            inputs.TransferStatus,
            accepted ? OutcomeStatus.AcceptancePass : OutcomeStatus.AcceptanceNotAccepted,
            exitCode,
            exitReason,
            failures.ToArray(),
            audit.ToArray(),
            budgetExplanation,
            hypothesisExplanation);
    }

    // The check of one named gate. Three outcomes are named separately: measured
    // and good, measured and bad, NOT measured. The third one is not "good".
    private static void CheckGate(List<string> failures, List<string> audit, string humanName, GateVerdict gate)
    {
        // There is no verdict itself at all: this is an unknown, and it forbids a PASS.
        if (gate is null || !gate.Value.HasValue)
        {
            failures.Add($"гейт измерителя «{humanName}» НЕ измерен: значение неизвестно, поэтому технический допуск невозможен ({gate?.Reason ?? "вердикт не передан"})");
            audit.Add($"гейт «{humanName}» = {ControlState.NotObserved} ({gate?.Reason ?? "вердикт не передан"})");
            return;
        }

        // Measured and bad: a refusal with a named reason.
        if (!gate.Value.Value)
        {
            failures.Add($"гейт измерителя «{humanName}» не пройден: {gate.Reason}");
            audit.Add($"гейт «{humanName}» = {ControlState.NotAdmitted} ({gate.Reason})");
            return;
        }

        // Measured and good.
        audit.Add($"гейт «{humanName}» = {ControlState.Admitted} ({gate.Reason})");
    }

    // The decision on the assigned expenditure by the common ledger of all the physical launches.
    private static (string Status, string Explanation) DecideBudget(BudgetLedger ledger)
    {
        // There is no ledger at all: the expenditure is unknown, and this is not zero.
        if (ledger is null || ledger.DiscoveredRuns is null || ledger.DiscoveredRuns.Length == 0)
            return (OutcomeStatus.BudgetUnknown, "общей ведомости расхода нет: сумма неизвестна, и неизвестность не читается как ноль");

        // A launch found in the materials that did not enter the sum is a refusal.
        // Otherwise an interrupted physical launch could simply be thrown out
        // of the sum and a smaller figure shown.
        var summed = ledger.SummedRunKeys ?? [];
        var dropped = ledger.DiscoveredRuns
            .Where(r => !summed.Contains(r.RunKey, StringComparer.Ordinal))
            .Select(r => r.RunKey)
            .ToArray();
        if (dropped.Length > 0)
            return (OutcomeStatus.BudgetUnknown,
                $"в материалах найдены физические запуски, не вошедшие в сумму: {string.Join(", ", dropped)}. " +
                "Расход этих запусков из общей ведомости не вычитается; сумма отвергнута");

        // Only the observed axes are summed. Any unknown axis makes
        // the sum unknown: it must not be filled in with a zero.
        var totalObservations = SumOrNull(ledger.DiscoveredRuns.Select(ObservationsOf));
        var totalLessons = SumOrNull(ledger.DiscoveredRuns.Select(r => r.LessonPresentations));

        if (!totalObservations.HasValue || !totalLessons.HasValue)
            return (OutcomeStatus.BudgetUnknown,
                "хотя бы одна ось расхода не наблюдалась, поэтому общая сумма неизвестна; неизвестное не заменяется нулём");

        // The comparison with the assigned dose. An explanation of the reason for the expenditure does not
        // subtract it: an excess is called an excess.
        var runs = string.Join("; ", ledger.DiscoveredRuns.Select(r =>
            $"{r.RunKey}: код выхода {Show(r.ExitCode)}, обучений {Show(r.Trains)}, предъявлений уроков {Show(r.LessonPresentations)}, наблюдений {Show(ObservationsOf(r))}"));

        if (totalObservations.Value > ledger.AssignedObservations || totalLessons.Value > ledger.AssignedLessons)
            return (OutcomeStatus.BudgetExceeded,
                $"физических запусков {ledger.DiscoveredRuns.Length}; всего предъявлений уроков {totalLessons.Value} при назначенных {ledger.AssignedLessons}, " +
                $"всего учтённых наблюдений {totalObservations.Value} при назначенных {ledger.AssignedObservations}. " +
                "Это превышение назначенной дозы: одна логическая папка попытки и объяснённая причина повторения физическую работу не обнуляют. " +
                "Разбивка по запускам — " + runs);

        return (OutcomeStatus.BudgetWithin,
            $"физических запусков {ledger.DiscoveredRuns.Length}; всего предъявлений уроков {totalLessons.Value} из {ledger.AssignedLessons}, " +
            $"всего учтённых наблюдений {totalObservations.Value} из {ledger.AssignedObservations}. Разбивка по запускам — " + runs);
    }

    // All the accounted observations of one launch: the cold ones, the training controls,
    // both arms and the calls on the unfit inputs. If at least one axis
    // is unknown, the sum of the launch is unknown too.
    internal static int? ObservationsOf(RunSpend run)
    {
        return SumOrNull([run.ColdObservations, run.LearnedControls, run.ArmAObservations, run.ArmBObservations, run.InvalidReaderObservations]);
    }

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

    // The human notation of a nullable number: an unknown is printed as a word
    // and not as a zero.
    internal static string Show(int? value) => value.HasValue ? value.Value.ToString() : "неизвестно";

    // A short fingerprint for the human line of the analysis.
    private static string Shorten(string sha) =>
        string.IsNullOrEmpty(sha) ? "нет" : (sha.Length <= 12 ? sha : sha[..12]);
}
