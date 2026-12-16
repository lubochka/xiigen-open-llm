// The five results of experiment one hundred and seven are separated into fields of their own, and the decision on
// the outcome is moved into ONE pure function.
//
// WHY THIS FILE EXISTS, IN SIMPLE WORDS. The former completion branch
// computed the three mandatory controls, wrote them into the readings and exited
// with the code "success" regardless of what these controls showed. That is,
// the program could end "successfully" with an invalid measurement. It also
// recorded that the budget was not kept and still exited successfully.
//
// Here this is split into five different questions, each with its own answer:
//   1. The completion of the process: did the program reach the end?
//   2. The validity of the measurement: are the evaluator and the mandatory controls in order?
//   3. The keeping of the budget: did all the actions fit into the assigned cost?
//   4. The scientific result: is there an improvement, a harm or a zero difference?
//   5. The mode of reading the state and the transfer: what exactly the memory was read with and who
//      used the result.
//
// The main rule that this repairs: a zero difference between the arms is a NORMAL
// scientific result and a successful technical execution. And a failure of a mandatory
// control is a technical refusal, even if the scientific numbers look nice.
// An overrun of the budget is an outcome of its own that is not accepted, it does not dissolve
// in the general word "success".
//
// The decision is made by ONE function OutcomeAssembly.Decide. It is called both by the live
// run and by the repeated analysis by the saved materials. Therefore the check on
// the saved data checks precisely the rule by which the live run
// exits and not a copy of it.

namespace P10701;

// The names of the states. This is a contract: whoever reads the readings checks against these same
// words and does not guess them from the text of the report.
internal static class OutcomeStatus
{
    // The process reached the end of its work.
    internal const string ProcessCompleted = "COMPLETED";

    // The process stopped before the arms: there was no comparison at all.
    internal const string ProcessStoppedBeforeArms = "STOPPED_BEFORE_ARMS";

    // The measurement is valid: the evaluator is calibrated, the mandatory controls are intact.
    internal const string MeasurementValid = "VALID_MEASUREMENT";

    // The measurement is invalid: at least one mandatory control failed.
    internal const string MeasurementInvalid = "INVALID_MEASUREMENT";

    // The expenditure fitted into the assigned cost.
    internal const string BudgetWithin = "WITHIN_ASSIGNED_BUDGET";

    // The expenditure exceeded the assigned cost: this happened.
    internal const string BudgetOverrun = "BUDGET_OVERRUN";

    // A paid call was rejected by the check of the remainder BEFORE it was issued.
    internal const string BudgetOverrunPrevented = "BUDGET_OVERRUN_PREVENTED";

    // Arm B showed no gain: the difference is zero. This is a normal scientific answer.
    internal const string NoObservedGain = "NO_OBSERVED_GAIN";

    // Arm B turned out better than arm A on at least one half of the panel.
    internal const string ArmBBetter = "ARM_B_BETTER";

    // Arm B turned out worse than arm A on at least one half of the panel.
    internal const string ArmBWorse = "ARM_B_WORSE";

    // No scientific result is claimed: the measurement is invalid or incomplete.
    internal const string HypothesisNotMeasured = "NOT_MEASURED";

    // The saved state was read by THE SAME live object after the saving.
    internal const string SameLiveObjectRead = "SAME_LIVE_OBJECT_READ";

    // The ordinary product consumer used the result only in arm A.
    internal const string TransferArmAOnly = "ORDINARY_CONSUMER_USED_FOR_ARM_A_ONLY";

    // The outcome is accepted as a whole.
    internal const string AcceptancePass = "PASS";

    // The outcome is NOT accepted: the reason is named in a separate field.
    internal const string AcceptanceNotAccepted = "NOT_ACCEPTED";
}

// The verdict of a mandatory control: admitted or rejected, and the exact reason.
// This type has neither the name of the corruption nor the expected outcome: the evaluator does not receive them.
internal sealed record OutcomeVerdict(bool Admitted, string Reason);

// The inputs of the decision on the outcome. This is everything that is needed to name the five results.
internal sealed record OutcomeInputs(
    // The process reached the completion branch.
    bool ProcessReachedCompletion,
    // Arm A is proven to be the product reading path on all the panel inputs.
    bool ArmAIsProductPath,
    // The mandatory control of the stability against a permutation of equal candidates.
    OutcomeVerdict PermutationControl,
    // The mandatory control of the controlled calls of the reader on equal candidates.
    OutcomeVerdict ControlledReaderControl,
    // The mandatory control of the deduplication of the technical duplicates of one lesson.
    OutcomeVerdict DuplicateDedupControl,
    // The calls assigned by the budget that were actually spent.
    int BudgetSpent,
    // The cost in calls assigned by the budget.
    int BudgetAssigned,
    // How many paid calls the check of the remainder rejected before the issue.
    int RefusedPaidCalls,
    // The difference "arm B minus arm A" on the training control inputs.
    int ArmBMinusArmAControl,
    // The difference "arm B minus arm A" on the exam.
    int ArmBMinusArmAExam,
    // What the saved state was read with.
    string StateReadMode,
    // Who used the result.
    string TransferStatus);

// The five results plus the outcome of the acceptance, the exit code and the human explanations.
internal sealed record ExperimentOutcome(
    // 1. The completion of the process.
    string ProcessStatus,
    // 2. The validity of the measurement.
    string MeasurementStatus,
    // 3. The keeping of the budget.
    string BudgetStatus,
    // 4. The scientific result.
    string HypothesisResult,
    // 5a. The mode of reading the saved state.
    string StateReadMode,
    // 5b. The transfer: who used the result.
    string TransferStatus,
    // The acceptance as a whole: accepted or not.
    string Acceptance,
    // The numeric exit code of the process.
    int ExitCode,
    // The short reason for the exit code.
    string ExitReason,
    // The exact reasons for the invalidity of the measurement, if there are any.
    string[] MeasurementFailureReasons,
    // The human explanation of the budget outcome.
    string BudgetExplanation,
    // The human explanation of the scientific outcome.
    string HypothesisExplanation);

// The decision on the outcome. A pure function: no reading of files, no writing, no access to
// the trainable memory. Therefore it can be run on the saved materials.
internal static class OutcomeAssembly
{
    // The exit code "the experiment is completed and accepted".
    internal const int ExitCompleted = 0;

    // The exit code "the measurement is invalid": a mandatory control failed.
    // The codes 2, 3, 4 and 5 are already taken in this host by early refusals, so
    // the nearest free numbers are taken. The value and its reader are assigned here
    // together: the report does not guess them.
    internal const int ExitInvalidMeasurement = 6;

    // The exit code "the expenditure is not accepted": an overrun of the budget or a rejected call.
    internal const int ExitBudgetNotAccepted = 7;

    // The name of the decision contract. Its fingerprint is written next to the outcome, so that a replacement
    // of the rule between the honest and the corrupted run is visible.
    internal const string ContractId = "P107-OUTCOME-ASSEMBLY-v1";

    // The text of the decision contract. This is exactly the rule in words.
    internal const string ContractText =
        "завершение процесса, валидность измерения, соблюдение бюджета, научный результат и режим чтения состояния хранятся раздельно; " +
        "нулевая разница между плечами при действительном измерении — успешное техническое исполнение с научным нулём; " +
        "провал любого обязательного контроля — недействительное измерение и ненулевой код выхода; " +
        "перерасход бюджета или отклонённый оплачиваемый вызов — собственный непринимаемый итог; " +
        "научный результат не заявляется при недействительном измерении; " +
        "приёмка целиком не зависит от знака научной разницы";

    // Name the five results by the inputs.
    internal static ExperimentOutcome Decide(OutcomeInputs inputs)
    {
        // 1. The completion of the process: whether the program reached the completion branch.
        var processStatus = inputs.ProcessReachedCompletion
            ? OutcomeStatus.ProcessCompleted
            : OutcomeStatus.ProcessStoppedBeforeArms;

        // 2. The validity of the measurement. The EXACT reasons for each failure are collected;
        // the words "not passed" alone are not enough for a repair.
        var failures = new List<string>();

        // Arm A must be the product reading path, otherwise the wrong readers
        // were compared and the measurement is invalid.
        if (!inputs.ArmAIsProductPath)
            failures.Add("плечо A не доказано продуктовым путём чтения: сравнение плеч недействительно");

        // The stability against a permutation of equal candidates.
        if (!inputs.PermutationControl.Admitted)
            failures.Add("контроль перестановки равных кандидатов: " + inputs.PermutationControl.Reason);

        // The controlled calls of the reader on declared equal candidates.
        if (!inputs.ControlledReaderControl.Admitted)
            failures.Add("контроль управляемых вызовов читателя: " + inputs.ControlledReaderControl.Reason);

        // The deduplication of the technical duplicates of one lesson.
        if (!inputs.DuplicateDedupControl.Admitted)
            failures.Add("контроль дубликатов одного урока: " + inputs.DuplicateDedupControl.Reason);

        // The measurement is valid only if not a single reason is left.
        var measurementStatus = failures.Count == 0
            ? OutcomeStatus.MeasurementValid
            : OutcomeStatus.MeasurementInvalid;

        // 3. The keeping of the budget is a result of its own. An overrun and
        // a prevented overrun are named with different words: one describes
        // an expenditure that happened, the other a call rejected before its issue.
        string budgetStatus;
        string budgetExplanation;
        if (inputs.BudgetSpent > inputs.BudgetAssigned)
        {
            budgetStatus = OutcomeStatus.BudgetOverrun;
            budgetExplanation =
                $"израсходовано {inputs.BudgetSpent} назначенных вызовов при назначенных {inputs.BudgetAssigned}: " +
                "перерасход, расход не принят отдельно от научного результата";
        }
        else if (inputs.RefusedPaidCalls > 0)
        {
            budgetStatus = OutcomeStatus.BudgetOverrunPrevented;
            budgetExplanation =
                $"проверка остатка отклонила оплачиваемых вызовов: {inputs.RefusedPaidCalls}; " +
                $"израсходовано {inputs.BudgetSpent} из {inputs.BudgetAssigned}: панель неполна, расход не принят";
        }
        else
        {
            budgetStatus = OutcomeStatus.BudgetWithin;
            budgetExplanation = $"израсходовано {inputs.BudgetSpent} из {inputs.BudgetAssigned} назначенных вызовов";
        }

        // 4. The scientific result. With an invalid measurement a scientific result
        // is NOT claimed: the numbers are kept but do not become a conclusion.
        string hypothesisResult;
        string hypothesisExplanation;
        if (measurementStatus == OutcomeStatus.MeasurementInvalid)
        {
            hypothesisResult = OutcomeStatus.HypothesisNotMeasured;
            hypothesisExplanation =
                "научный результат не заявляется: измерение недействительно. Сырые разницы сохранены в показаниях, " +
                $"но выводом не становятся (контрольные {inputs.ArmBMinusArmAControl:+0;-0;0}, экзамен {inputs.ArmBMinusArmAExam:+0;-0;0})";
        }
        else if (inputs.ArmBMinusArmAControl > 0 || inputs.ArmBMinusArmAExam > 0)
        {
            // A gain on at least one half of the panel and not a single loss.
            hypothesisResult = inputs.ArmBMinusArmAControl < 0 || inputs.ArmBMinusArmAExam < 0
                ? OutcomeStatus.ArmBWorse
                : OutcomeStatus.ArmBBetter;
            hypothesisExplanation =
                $"разница плечо B минус плечо A: контрольные {inputs.ArmBMinusArmAControl:+0;-0;0}, экзамен {inputs.ArmBMinusArmAExam:+0;-0;0}";
        }
        else if (inputs.ArmBMinusArmAControl < 0 || inputs.ArmBMinusArmAExam < 0)
        {
            // A loss on at least one half of the panel is also a scientific result.
            hypothesisResult = OutcomeStatus.ArmBWorse;
            hypothesisExplanation =
                $"разница плечо B минус плечо A: контрольные {inputs.ArmBMinusArmAControl:+0;-0;0}, экзамен {inputs.ArmBMinusArmAExam:+0;-0;0}";
        }
        else
        {
            // A zero difference. This is a normal scientific answer and not a refusal.
            hypothesisResult = OutcomeStatus.NoObservedGain;
            hypothesisExplanation =
                "разница плечо B минус плечо A равна нулю на обеих половинах панели: выигрыша не наблюдается. " +
                "Это нормальный научный результат и успешное техническое исполнение";
        }

        // The acceptance as a whole. The sign of the scientific difference does NOT affect the acceptance: it is precisely this
        // rule that repairs the former substitution "zero difference = refusal" and the reverse
        // substitution "nice numbers = success with a failed control".
        var accepted = processStatus == OutcomeStatus.ProcessCompleted
                       && measurementStatus == OutcomeStatus.MeasurementValid
                       && budgetStatus == OutcomeStatus.BudgetWithin;

        // The exit code. An invalid measurement matters more than the budget: first
        // it is reported that the measurement cannot be trusted.
        int exitCode;
        string exitReason;
        if (!inputs.ProcessReachedCompletion)
        {
            // This path is left to the early refusals of the host with their own codes.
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
            exitReason = "расход не принят: " + budgetExplanation;
        }
        else
        {
            exitCode = ExitCompleted;
            exitReason = "опыт завершён, измерение действительно, расход в пределах назначенного";
        }

        // The ready outcome. All five results are named separately.
        return new ExperimentOutcome(
            processStatus,
            measurementStatus,
            budgetStatus,
            hypothesisResult,
            inputs.StateReadMode,
            inputs.TransferStatus,
            accepted ? OutcomeStatus.AcceptancePass : OutcomeStatus.AcceptanceNotAccepted,
            exitCode,
            exitReason,
            failures.ToArray(),
            budgetExplanation,
            hypothesisExplanation);
    }
}
