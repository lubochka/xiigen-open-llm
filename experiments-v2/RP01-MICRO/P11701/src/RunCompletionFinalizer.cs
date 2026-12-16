// Experiment one hundred and seventeen. A completion of a run that proves the result and the whole expense.
//
// WHAT THIS REPAIRS, BY THE CODE.
// The assignment: plan one hundred and thirty-nine, section R117-02; audit one hundred and thirty-eight,
// the findings F06 (an unaccounted expense) and F07 (a false terminality of the launch shells).
//
// The first defect is a string instead of a logical value. In the launch shell of this experiment,
// Run-Experiment.ps1, at line 91 the mark of terminality was read as
//   terminal = [bool]$o.terminal
// In this shell any non-empty string is converted to true, so a receipt with
// the value "false" was read as "the run is complete". At line 121 the repeated entry
// checked ($existing.usable -and $existing.terminal) and at line 123 exited with the code from
// the same receipt, that is, an incomplete run was declared complete.
//
// The second defect is an empty value instead of an error. In the shell of experiment one hundred and sixteen,
// Run-Experiment.ps1, at line 331 the parse of a literal null returns an empty value and
// does not throw an error. The whole block of the object checks was skipped, the list of problems stayed
// empty, and line 353 wrote the state "complete and parsed", while line 354 in
// the same receipt wrote "the receipt is parsed = false". The exit code is zero.
//
// The third defect is an outcome from the return code of the last command and a constant terminality.
// In Run-Experiment.ps1 of this experiment lines 153, 161, 171, 183, 196, 202, 228, 237, 247 and
// 260 wrote terminal = $true on every path, and the final receipt on lines 258-266
// derived the state from $runExit, the return code of the last command, and contained neither
// the composition of the assigned stages, nor their separately observed states, nor the full cost.
//
// The fourth defect is that the outcome of the program is set by a constant. In Program.cs lines 482-483 and
// 589-590 wrote execution_status = "COMPLETED" and
// learning_validity = "VALID_FOR_NAMED_UNIT" by constant strings, and the overspending at
// line 520 was counted over one category and was not summed up over all categories and
// physical attempts.
//
// The fifth defect is that the completion of the root was taken for the completion of the tree. Lines 157, 175,
// 232 and 251 wrote process_tree_exited = ...HasExited, that is, they proved the exit only
// of the root process; the children and grandchildren were not observed at all.
//
// WHAT IS DONE HERE.
// The first: the outcome is determined BY AN OBSERVATION. The composition of the executed stages comes from
// the trusted passport of the run and is not read from the receipt being checked.
// The second: a stage is accepted when the observation matched THE EXPECTATION GIVEN IN ADVANCE.
// The expectation of a negative stage is false: it is passed exactly when the assigned
// action rightly did not take place.
// The third: the fitness is withdrawn by eight reasons, each with its own name: the absence
// of a stage, an unknown state, a failure, a duplicate, a stage outside the assignment, an unacceptable
// scientific receipt, an overspending against what was assigned and an unobserved cost.
// The fourth: the acceptance of a receipt rejects before conversions an empty value, an array,
// a string, a number, a repetition of an obligatory field, a missed typed member, a string
// "false" and a mismatch of the experiment, the attempt, the source, the phase and the stage with the passport.
// The fifth: the expense is summed up over all categories and all physical attempts; the scientific
// column and the column of the control of the implementation are different columns of ONE sum and not a way
// to zero the price.
// The sixth: the process tree is observed by the identification "the number of the process plus the start time",
// so a reused number is not passed off as the former process, and an error of the enumeration
// gives an unknown and not an empty successful set.
//
// There are no calls of the model, of training, of the file system and of processes here: these are pure
// functions over already recorded observations, so a refusal of the acceptance or of the finalizer does not
// increase the counters of training and execution. Old saved receipts and recorded
// rows of the results of past experiments are not rewritten by this file.

using System.Text.Json; // A strict parse of the receipt by the kinds of values and not by a conversion of types.

namespace P11701;

/// <summary>
/// An assigned stage of the run from the trusted passport: its identification, the expectation
/// given in advance and the admissible list of the states of exactly this stage.
/// </summary>
public sealed record RunStageExpectation(
    string StageId,                        // The identification of the stage: the build, the launch, the scientific outcome.
    bool ExpectedCompleted,                // The expectation given in advance; for a negative stage it is false.
    IReadOnlyList<string> AllowedStates);  // The admissible list of the states of the needed stage.

/// <summary>
/// The assigned price of one unit of the expense: how many passes of this unit are permitted.
/// </summary>
public sealed record RunCostAssignment(
    string Unit,          // The name of the unit of the expense: an update of a weight, a training of a memory, a forward pass.
    long AssignedCount);  // The assigned number of passes of this unit.

/// <summary>
/// The trusted passport of the run. It is taken from the assignment of the experiment and is never copied from
/// the receipt being checked: exactly this distinguishes an observation from a self-confirmation.
/// </summary>
public sealed record RunPassport(
    string ExperimentId,                                // The experiment to which the run belongs.
    string AttemptId,                                   // The attempt to which the run belongs.
    string Source,                                      // The source of the data of the run.
    string Phase,                                       // The phase of the run.
    IReadOnlyList<RunStageExpectation> AssignedStages,  // The full composition of the assigned stages.
    IReadOnlyList<RunCostAssignment> AssignedCost);     // The assigned price by units of the expense.

/// <summary>
/// One observation of an assigned stage. An absent observation is expressed as
/// <c>null</c>, that is, "unknown", and is never replaced by false.
/// </summary>
public sealed record RunStageObservation(
    string StageId,           // The identification of the observed stage.
    bool ExpectedCompleted,   // The expectation with which the observation is compared.
    bool? ObservedCompleted,  // The observed state; an unknown differs from a refusal.
    string Evidence)          // A human indication of what confirms the observation.
{
    /// <summary>The observation is recorded, that is, the state of the stage is known.</summary>
    public bool Observed => ObservedCompleted.HasValue; // An unknown differs from a refusal.

    /// <summary>
    /// A stage is accepted only with a match of the observation with the expectation given in advance.
    /// For a negative stage this means that a right non-execution is a success.
    /// </summary>
    public bool Accepted => ObservedCompleted.HasValue && ObservedCompleted.Value == ExpectedCompleted; // Not "everything is true".
}

/// <summary>
/// One record of the expense on a real operation and not on a declared stage.
/// </summary>
public sealed record RunCostRecord(
    string AttemptId,  // The physical attempt in which the expense happened.
    string StageId,    // The stage in which the expense happened.
    string Unit,       // The unit of the expense.
    string Column,     // The column of the sum: the scientific one or the control of the implementation.
    long Count,        // The number of passes of this unit in this record.
    bool Observed);    // Whether the record is observed; an unobserved one is not counted as zero.

/// <summary>
/// The outcome over one unit of the expense: the scientific column, the column of the control of the implementation, their
/// sum, the assignment and the overspending.
/// </summary>
public sealed record RunCostUnitTotal(
    string Unit,                      // The unit of the expense.
    long ScientificCount,             // The scientific column of the sum.
    long ImplementationControlCount,  // The column of the control of the implementation of the same sum.
    long AssignedCount,               // The assigned price of this unit.
    long Overrun,                     // The overspending against what was assigned; zero if there is none.
    bool FullyObserved)               // All records of this unit are observed.
{
    /// <summary>The full price of the unit: both columns are added into one sum.</summary>
    public long TotalCount => ScientificCount + ImplementationControlCount; // The control of the implementation does not zero the price.
}

/// <summary>
/// The full cost of the run: by units, by columns and by the total sum over all physical
/// attempts.
/// </summary>
public sealed record RunCostSummary(
    IReadOnlyList<RunCostUnitTotal> Units,  // The outcome over every unit of the expense.
    long ScientificTotal,                   // The sum of the scientific column.
    long ImplementationControlTotal,        // The sum of the column of the control of the implementation.
    long GrandTotal,                        // The obligatory sum of all categories.
    IReadOnlyList<string> OverrunUnits,     // The units that went beyond the assignment, by names.
    IReadOnlyList<string> UnobservedUnits,  // The units with unobserved records, by names.
    IReadOnlyList<string> AttemptIds);      // The physical attempts that entered the sum.

/// <summary>
/// The outcome of the acceptance of a receipt. The reasons of a refusal are named by text so that the refusal is explainable without
/// reading the code.
/// </summary>
public sealed record RunReceiptAdmissionVerdict(
    bool Admitted,                           // The receipt is accepted as a whole or is not accepted at all.
    string StageId,                          // The stage that the receipt declares its own.
    string State,                            // The state that the receipt declares.
    bool TerminalObserved,                   // The terminality read as a real logical value.
    int ExitCode,                            // The exit code read as an integer.
    IReadOnlyList<string> RejectionReasons,  // All reasons of the refusal, each by its own text.
    string Human);                           // A human explanation of the outcome of the acceptance.

/// <summary>
/// The strict acceptance of a receipt of a run. It rejects before conversions everything that the former code
/// silently converted to true or to a success.
/// </summary>
public static class RunReceiptAdmission
{
    /// <summary>The schema of a receipt that this acceptance recognizes as its own.</summary>
    public const string ExpectedSchema = "p117-receipt-v1";

    /// <summary>The obligatory members of a receipt; a miss of any of them is a refusal.</summary>
    private static readonly string[] RequiredMembers =
    {
        "receipt_schema", // The schema of the receipt.
        "experiment",     // The experiment that must match the passport.
        "attempt",        // The attempt that must match the passport.
        "source",         // The source that must match the passport.
        "phase",          // The phase that must match the passport.
        "stage",          // The stage that the receipt declares its own.
        "terminal",       // The terminality by a real logical value.
        "state",          // The state from the admissible list of this stage.
        "exit_code"       // The exit code by an integer.
    };

    /// <summary>
    /// Accepts a receipt only as an object of the expected schema that matches the trusted
    /// passport by the experiment, the attempt, the source, the phase and the expected stage.
    /// </summary>
    public static RunReceiptAdmissionVerdict Admit(
        RunPassport? passport,
        string expectedStageId,
        string? receiptJson)
    {
        var reasons = new List<string>(); // All reasons of the refusal are gathered and not the first one met.

        if (passport is null)
            return Reject(reasons, "доверенного паспорта прогона нет: приёмка невозможна"); // Without a passport there is nothing to compare with.

        if (string.IsNullOrWhiteSpace(receiptJson))
            return Reject(reasons, "расписки нет или она пуста"); // The absence of a receipt does not equal a success.

        JsonDocument document; // The parsed text of the receipt.
        try
        {
            document = JsonDocument.Parse(receiptJson!); // A parse without a conversion of types.
        }
        catch (JsonException error)
        {
            return Reject(reasons, "расписка не разбирается: " + error.Message); // An unreadable receipt is not considered a success.
        }

        using (document) // The parsed text is released right after the comparison.
        {
            var root = document.RootElement; // The root of the receipt.

            if (root.ValueKind != JsonValueKind.Object)
                return Reject(reasons, "корень расписки не объект, а " + HumanKind(root.ValueKind)); // Here the parse of an empty value as a success dies.

            var seen = new Dictionary<string, int>(StringComparer.Ordinal); // How many times every member was met.
            foreach (var member in root.EnumerateObject())
                seen[member.Name] = seen.TryGetValue(member.Name, out var already) ? already + 1 : 1; // The repetitions must be counted.

            foreach (var required in RequiredMembers)
            {
                if (!seen.ContainsKey(required))
                    reasons.Add("в расписке нет обязательного члена " + required); // A miss of a named member.
                else if (seen[required] > 1)
                    reasons.Add("обязательный член " + required + " повторён в расписке"); // A repetition of an obligatory field.
            }

            if (reasons.Count > 0)
                return Reject(reasons, null); // The composition of the receipt is violated: we do not convert further.

            var schema = root.GetProperty("receipt_schema"); // The member of the schema.
            if (schema.ValueKind != JsonValueKind.String)
                reasons.Add("схема расписки не строка, а " + HumanKind(schema.ValueKind)); // The schema must be a string.
            else if (!string.Equals(schema.GetString(), ExpectedSchema, StringComparison.Ordinal))
                reasons.Add("чужая схема расписки: " + schema.GetString()); // A foreign schema is not accepted.

            var terminal = root.GetProperty("terminal"); // The member of the terminality.
            if (terminal.ValueKind != JsonValueKind.True && terminal.ValueKind != JsonValueKind.False)
                reasons.Add("терминальность не логическое значение, а " + HumanKind(terminal.ValueKind)); // Here the string "false" dies.

            var exit = root.GetProperty("exit_code"); // The member of the exit code.
            var exitCode = 0; // The exit code read as an integer.
            if (exit.ValueKind != JsonValueKind.Number || !exit.TryGetInt32(out exitCode))
                reasons.Add("код выхода не целое число, а " + HumanKind(exit.ValueKind)); // A string with digits is not considered a number.

            var stage = ReadText(root, "stage", reasons); // The stage declared by the receipt.
            var state = ReadText(root, "state", reasons); // The state declared by the receipt.

            MatchPassport(root, "experiment", passport.ExperimentId, reasons); // The experiment must match.
            MatchPassport(root, "attempt", passport.AttemptId, reasons);       // The attempt must match.
            MatchPassport(root, "source", passport.Source, reasons);           // The source must match.
            MatchPassport(root, "phase", passport.Phase, reasons);             // The phase must match.

            if (!string.Equals(stage, expectedStageId, StringComparison.Ordinal))
                reasons.Add("расписка стадии «" + stage + "» не завершает стадию «" + expectedStageId + "»"); // A receipt of the build does not complete the experiment.

            var expectation = passport.AssignedStages.FirstOrDefault(assigned =>
                string.Equals(assigned.StageId, expectedStageId, StringComparison.Ordinal)); // The assignment of the needed stage.

            if (expectation is null)
                reasons.Add("стадия «" + expectedStageId + "» не значится в доверенном паспорте"); // A stage outside the assignment.
            else if (!expectation.AllowedStates.Contains(state, StringComparer.Ordinal))
                reasons.Add("состояние «" + state + "» не входит в допустимый перечень стадии «" + expectedStageId + "»"); // The state must be from the list.

            if (reasons.Count > 0)
                return Reject(reasons, null); // Any reason of a refusal forbids the acceptance as a whole.

            return new RunReceiptAdmissionVerdict(
                true,                                      // The receipt is accepted as a whole.
                stage,                                     // The stage confirmed by the receipt.
                state,                                     // The state confirmed by the receipt.
                terminal.ValueKind == JsonValueKind.True,   // The terminality by a real logical value.
                exitCode,                                  // The exit code by an integer.
                Array.Empty<string>(),                     // There are no reasons of a refusal.
                "расписка принята: схема, паспорт, стадия, состояние, терминальность и код выхода сверены"); // The human outcome.
        }
    }

    /// <summary>Reads an obligatory text member and names a violation of the kind of the value.</summary>
    private static string ReadText(JsonElement root, string member, List<string> reasons)
    {
        var value = root.GetProperty(member); // The requested member of the receipt.
        if (value.ValueKind != JsonValueKind.String)
        {
            reasons.Add("член " + member + " не строка, а " + HumanKind(value.ValueKind)); // The kind of the value must be checked.
            return string.Empty; // An empty string is not passed off as a read value.
        }
        return value.GetString() ?? string.Empty; // The read text of the member.
    }

    /// <summary>Compares one member of the receipt with the trusted passport and names the divergence.</summary>
    private static void MatchPassport(JsonElement root, string member, string expected, List<string> reasons)
    {
        var actual = ReadText(root, member, reasons); // The value of the member from the receipt.
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            reasons.Add("член " + member + " расписки («" + actual + "») не совпал с паспортом («" + expected + "»)"); // A divergence from the assignment.
    }

    /// <summary>Names the kind of a value in human terms so that a refusal is readable without the code.</summary>
    private static string HumanKind(JsonValueKind kind) => kind switch
    {
        JsonValueKind.Null => "пустое значение",    // A literal null.
        JsonValueKind.Array => "массив",            // An array instead of an object.
        JsonValueKind.String => "строка",           // A string instead of the needed kind.
        JsonValueKind.Number => "число",            // A number instead of the needed kind.
        JsonValueKind.True => "логическая истина",  // A logical value.
        JsonValueKind.False => "логическая ложь",   // A logical value.
        JsonValueKind.Object => "объект",           // An object where it was not expected.
        _ => "неопределённый вид значения"          // An unknown kind is not passed off as the expected one.
    };

    /// <summary>Assembles a refusal of the acceptance with the full list of reasons.</summary>
    private static RunReceiptAdmissionVerdict Reject(List<string> reasons, string? added)
    {
        if (!string.IsNullOrEmpty(added))
            reasons.Add(added!); // The reason named at the place of the refusal.

        return new RunReceiptAdmissionVerdict(
            false,                                                  // The receipt is not accepted.
            string.Empty,                                           // The stage is not confirmed.
            string.Empty,                                           // The state is not confirmed.
            false,                                                  // The terminality is not confirmed.
            0,                                                      // The exit code is not confirmed.
            reasons,                                                // All reasons of the refusal.
            "расписка не принята: " + string.Join("; ", reasons));  // A human explanation of the refusal.
    }
}

/// <summary>
/// One observed process from a snapshot of the tree. The identification is the number of the process together with
/// the start time because a number can be reused.
/// </summary>
public sealed record ObservedProcessRecord(
    int ProcessId,        // The number of the process.
    int ParentProcessId,  // The number of the parent process.
    DateTime StartedUtc,  // The start time: the second half of the identification.
    bool Alive);          // Whether the process is alive at the moment of the snapshot.

/// <summary>
/// The outcome of the observation of the process tree. An unknown is named by a separate state and
/// is never passed off as an empty successful set.
/// </summary>
public sealed record RunProcessTreeVerdict(
    string State,                        // The state of the tree: finished, alive or unknown.
    IReadOnlyList<int> AliveProcessIds,  // The numbers of the live processes of the assigned tree.
    IReadOnlyList<string> Reasons);      // The human reasons of the state.

/// <summary>
/// The observation of the assigned process tree: recursively over the descendants, with an identification by
/// the number and the start time. The completion of the root does not prove the completion of the tree.
/// </summary>
public static class RunProcessTreeObserver
{
    /// <summary>The whole assigned tree is observed finished.</summary>
    public const string TreeExited = "TREE_EXITED";

    /// <summary>A live process is observed in the assigned tree.</summary>
    public const string TreeAlive = "TREE_ALIVE";

    /// <summary>The observation did not take place: the state of the tree is unknown.</summary>
    public const string TreeUnknown = "TREE_UNKNOWN";

    /// <summary>
    /// Analyses a snapshot of the processes and decides the state of the assigned tree.
    /// </summary>
    public static RunProcessTreeVerdict Classify(
        int rootProcessId,
        DateTime rootStartedUtc,
        bool enumerationSucceeded,
        IReadOnlyList<ObservedProcessRecord>? snapshot)
    {
        var reasons = new List<string>(); // The human reasons of the outcome.

        if (!enumerationSucceeded)
        {
            reasons.Add("перечисление процессов не удалось: состояние дерева неизвестно"); // An error of the enumeration is not a success.
            return new RunProcessTreeVerdict(TreeUnknown, Array.Empty<int>(), reasons); // An unknown instead of an empty success.
        }

        if (snapshot is null)
        {
            reasons.Add("снимка процессов нет: состояние дерева неизвестно"); // The absence of a snapshot is not a success.
            return new RunProcessTreeVerdict(TreeUnknown, Array.Empty<int>(), reasons); // An unknown instead of an empty success.
        }

        var root = snapshot.FirstOrDefault(process =>
            process.ProcessId == rootProcessId && process.StartedUtc == rootStartedUtc); // The root is identified by the number and the start time.

        var reused = snapshot.FirstOrDefault(process =>
            process.ProcessId == rootProcessId && process.StartedUtc != rootStartedUtc); // The same number with another start time.

        if (reused is not null)
            reasons.Add("номер процесса " + rootProcessId + " переиспользован другим процессом: он не считается прежним корнем"); // The reuse of the number is named.

        var alive = new List<int>(); // The live processes of the assigned tree.
        if (root is not null && root.Alive)
            alive.Add(root.ProcessId); // A live root belongs to the tree.

        var frontier = new List<int> { rootProcessId }; // The level of the traversal: we begin with the root.
        var walked = new HashSet<int> { rootProcessId }; // The numbers already passed: a protection from a cycle.

        while (frontier.Count > 0)
        {
            var next = new List<int>(); // The next level of descendants.
            foreach (var parent in frontier)
            {
                foreach (var child in snapshot.Where(process => process.ParentProcessId == parent))
                {
                    if (!walked.Add(child.ProcessId))
                        continue; // The number is already passed: we do not repeat the cycle.

                    if (child.Alive)
                        alive.Add(child.ProcessId); // A live child or grandchild forbids the terminality.

                    next.Add(child.ProcessId); // The traversal goes recursively in depth.
                }
            }
            frontier = next; // We go to the next level of descendants.
        }

        if (alive.Count > 0)
        {
            reasons.Add("в назначенном дереве живы процессы: " + string.Join(", ", alive)); // The reason is named by the numbers.
            return new RunProcessTreeVerdict(TreeAlive, alive, reasons); // A live tree is not considered terminal.
        }

        if (root is null && reused is not null)
            return new RunProcessTreeVerdict(TreeUnknown, Array.Empty<int>(), reasons); // The former root is not found, the number is occupied by another process.

        reasons.Add("назначенное дерево наблюдено завершённым, включая потомков и внуков"); // A positive reason is named too.
        return new RunProcessTreeVerdict(TreeExited, Array.Empty<int>(), reasons); // The completion is proven over the whole tree.
    }
}

/// <summary>
/// The accounting of the assigned stages and of the full expense. This is a common part of the decision: it is computed both by
/// the program that WRITES the receipt and by the shell that READS the receipt, so
/// the rule exists in one place and has no weak double.
/// </summary>
public sealed record RunStageLedger(
    IReadOnlyList<string> MissingStageIds,     // An assigned stage for which there is no observation at all.
    IReadOnlyList<string> UnknownStageIds,     // There is an observation, but the state is not recorded.
    IReadOnlyList<string> FailedStageIds,      // The observation did not match the given expectation.
    IReadOnlyList<string> DuplicateStageIds,   // One identification of a stage is recorded more than once.
    IReadOnlyList<string> UnassignedStageIds,  // A stage is recorded that is not in the assignment.
    RunCostSummary Cost,                       // The full cost of the run.
    bool StagesAndCostValid,                   // The composition of the stages and the expense are accepted by an observation.
    string LearningValidity,                   // The fitness by the composition of the stages and the expense.
    string Human);                             // A human explanation of the accounting.

/// <summary>
/// The outcome of the completion of a run. The eight reasons of withdrawing the fitness are named separately
/// so that an absence is not passed off as a refusal, and a refusal as an unknown.
/// </summary>
public sealed record RunCompletionVerdict(
    IReadOnlyList<string> MissingStageIds,          // An assigned stage for which there is no observation at all.
    IReadOnlyList<string> UnknownStageIds,          // There is an observation, but the state is not recorded.
    IReadOnlyList<string> FailedStageIds,           // The observation did not match the given expectation.
    IReadOnlyList<string> DuplicateStageIds,        // One identification of a stage is recorded more than once.
    IReadOnlyList<string> UnassignedStageIds,       // A stage is recorded that is not in the assignment.
    bool ScientificReceiptAdmitted,                 // The scientific receipt is accepted by the strict acceptance.
    IReadOnlyList<string> ReceiptRejectionReasons,  // The reasons of the refusal of the scientific receipt.
    string ProcessTreeState,                        // The observed state of the process tree.
    RunCostSummary Cost,                            // The full cost of the run.
    bool RunCompletionValid,                        // The outcome is determined by an observation and not by a constant.
    string LearningValidity,                        // The fitness for the named unit of training.
    string Human);                                  // A human explanation of the outcome.

/// <summary>
/// The completion of a run computed from the observations, the trusted passport, the strict acceptance
/// of the receipt, the observation of the process tree and the full cost.
/// </summary>
public static class RunCompletionFinalizer
{
    /// <summary>The fitness that the former code gave by a constant.</summary>
    public const string ValidLearningValidity = "VALID_FOR_NAMED_UNIT";

    /// <summary>The fitness is withdrawn: the completion of the run is not proven by an observation.</summary>
    public const string InvalidLearningValidity = "NOT_VALID_RUN_COMPLETION_UNRESOLVED";

    /// <summary>The scientific column of the common sum of the expense.</summary>
    public const string ScientificColumn = "scientific";

    /// <summary>The column of the control of the implementation of the same common sum of the expense.</summary>
    public const string ImplementationControlColumn = "implementation-control";

    /// <summary>
    /// Compares the observations with the trusted passport, adds up the full cost and decides
    /// whether the run is complete. The return code of the last command does not enter the decision.
    /// </summary>
    public static RunCompletionVerdict Finalize(
        RunPassport? passport,
        IReadOnlyList<RunStageObservation>? observations,
        IReadOnlyList<RunCostRecord>? costRecords,
        RunReceiptAdmissionVerdict? scientificReceipt,
        RunProcessTreeVerdict? processTree)
    {
        var ledger = FinalizeStages(passport, observations, costRecords); // The composition of the stages and the full expense are computed by one common accounting.

        var missing = ledger.MissingStageIds;        // The absent stages from the common accounting.
        var unknown = ledger.UnknownStageIds;        // The stages with an unknown state from the common accounting.
        var failed = ledger.FailedStageIds;          // The failed stages from the common accounting.
        var duplicate = ledger.DuplicateStageIds;    // The duplicated stages from the common accounting.
        var unassigned = ledger.UnassignedStageIds;  // The stages outside the assignment from the common accounting.
        var cost = ledger.Cost;                      // The full cost from the common accounting.

        var receipt = scientificReceipt ?? new RunReceiptAdmissionVerdict(
            false,                                                                      // There is no receipt: the acceptance did not take place.
            string.Empty,                                                               // The stage is not confirmed.
            string.Empty,                                                               // The state is not confirmed.
            false,                                                                      // The terminality is not confirmed.
            0,                                                                          // The exit code is not confirmed.
            new[] { "научной расписки нет: успешный выход процесса её не заменяет" },    // The named reason of the refusal.
            "расписка не принята: научной расписки нет");                               // A human explanation.

        var tree = processTree ?? new RunProcessTreeVerdict(
            RunProcessTreeObserver.TreeUnknown,                                   // There is no observation of the tree: the state is unknown.
            Array.Empty<int>(),                                                   // The live processes are not listed.
            new[] { "наблюдения дерева процессов нет: состояние неизвестно" });    // The named reason of the unknown.

        var valid = missing.Count == 0
            && unknown.Count == 0
            && failed.Count == 0
            && duplicate.Count == 0
            && unassigned.Count == 0
            && receipt.Admitted
            && cost.OverrunUnits.Count == 0
            && cost.UnobservedUnits.Count == 0
            && string.Equals(tree.State, RunProcessTreeObserver.TreeExited, StringComparison.Ordinal); // Any of the eight reasons forbids the fitness.

        var human = valid
            ? "прогон завершён по наблюдению: все назначенные стадии совпали с ожиданиями, научная расписка принята, дерево процессов завершено, расход в пределах назначенного, полная сумма проходов "
                + cost.GrandTotal
            : "пригодность отозвана: стадий отсутствует " + missing.Count
                + ", неизвестно " + unknown.Count
                + ", провалено " + failed.Count
                + ", дублировано " + duplicate.Count
                + ", вне назначения " + unassigned.Count
                + ", научная расписка принята: " + (receipt.Admitted ? "да" : "нет")
                + ", перерасход по единицам " + cost.OverrunUnits.Count
                + ", ненаблюдённая стоимость по единицам " + cost.UnobservedUnits.Count
                + ", дерево процессов " + tree.State; // The reason is readable without the code.

        return new RunCompletionVerdict(
            missing,                                                  // The absent stages.
            unknown,                                                  // The stages with an unknown state.
            failed,                                                   // The failed stages.
            duplicate,                                                // The duplicated stages.
            unassigned,                                               // The stages outside the assignment.
            receipt.Admitted,                                         // Whether the scientific receipt is accepted.
            receipt.RejectionReasons,                                 // The reasons of the refusal of the receipt.
            tree.State,                                               // The state of the process tree.
            cost,                                                     // The full cost of the run.
            valid,                                                    // The outcome by the observation.
            valid ? ValidLearningValidity : InvalidLearningValidity,   // The fitness instead of a constant.
            human);                                                   // A human explanation.
    }

    /// <summary>
    /// Compares the composition of the assigned stages with the observations and adds up the full expense. This is
    /// a common part of the decision for the writer of the receipt and for its reader; the full completion
    /// of the run adds to this accounting the acceptance of the scientific receipt and the observation of the process
    /// tree, so there is no weak double of the rule here.
    /// </summary>
    public static RunStageLedger FinalizeStages(
        RunPassport? passport,
        IReadOnlyList<RunStageObservation>? observations,
        IReadOnlyList<RunCostRecord>? costRecords)
    {
        IReadOnlyList<RunStageExpectation> assigned =
            passport?.AssignedStages ?? Array.Empty<RunStageExpectation>(); // An empty assignment does not bring the comparison down.
        IReadOnlyList<RunStageObservation> recorded =
            observations ?? Array.Empty<RunStageObservation>(); // The absence of observations means that all stages are "absent".

        var missing = new List<string>();     // An assigned stage without an observation.
        var unknown = new List<string>();     // An observation without a state.
        var failed = new List<string>();      // An observation against the expectation.
        var duplicate = new List<string>();   // A repetition of the identification of a stage.
        var unassigned = new List<string>();  // A stage outside the trusted assignment.

        var seen = new Dictionary<string, int>(StringComparer.Ordinal); // How many times the identification of a stage was met.
        foreach (var observation in recorded)
        {
            var id = observation?.StageId ?? string.Empty; // A nameless observation is not lost.
            seen[id] = seen.TryGetValue(id, out var already) ? already + 1 : 1; // We count the repetitions.
        }

        foreach (var pair in seen)
        {
            if (pair.Value > 1 && !duplicate.Contains(pair.Key, StringComparer.Ordinal))
                duplicate.Add(pair.Key); // A repetition must be named: the exact composition is violated.
        }

        foreach (var id in seen.Keys)
        {
            if (!assigned.Any(stage => string.Equals(stage.StageId, id, StringComparison.Ordinal)))
                unassigned.Add(id); // An extra stage outside the trusted assignment.
        }

        foreach (var stage in assigned)
        {
            var match = recorded.FirstOrDefault(observation =>
                string.Equals(observation?.StageId, stage.StageId, StringComparison.Ordinal)); // The first observation of this stage.

            if (match is null)
            {
                missing.Add(stage.StageId); // The assigned stage was not observed.
                continue;
            }

            if (!match.Observed)
            {
                unknown.Add(stage.StageId); // The state is unknown, and this is not a success.
                continue;
            }

            if (match.ExpectedCompleted != stage.ExpectedCompleted)
            {
                failed.Add(stage.StageId); // The expectation of the observation diverged from the expectation of the passport.
                continue;
            }

            if (!match.Accepted)
                failed.Add(stage.StageId); // The observation diverged from the expectation given in advance.
        }

        var cost = SummarizeCost(passport, costRecords); // The full cost over all categories and attempts.

        var valid = missing.Count == 0
            && unknown.Count == 0
            && failed.Count == 0
            && duplicate.Count == 0
            && unassigned.Count == 0
            && cost.OverrunUnits.Count == 0
            && cost.UnobservedUnits.Count == 0; // The seven reasons of the composition and the expense, each with its own name.

        var human = valid
            ? "состав назначенных стадий совпал с наблюдениями, расход в пределах назначенного, полная сумма проходов " + cost.GrandTotal
            : "учёт стадий и расхода отозвал пригодность: отсутствует " + missing.Count
                + ", неизвестно " + unknown.Count
                + ", провалено " + failed.Count
                + ", дублировано " + duplicate.Count
                + ", вне назначения " + unassigned.Count
                + ", перерасход по единицам " + cost.OverrunUnits.Count
                + ", ненаблюдённая стоимость по единицам " + cost.UnobservedUnits.Count; // The reason is readable without the code.

        return new RunStageLedger(
            missing,                                                  // The absent stages.
            unknown,                                                  // The stages with an unknown state.
            failed,                                                   // The failed stages.
            duplicate,                                                // The duplicated stages.
            unassigned,                                               // The stages outside the assignment.
            cost,                                                     // The full cost of the run.
            valid,                                                    // The outcome of the composition and the expense by the observation.
            valid ? ValidLearningValidity : InvalidLearningValidity,   // The fitness instead of a constant.
            human);                                                   // A human explanation of the accounting.
    }

    /// <summary>
    /// Adds up the full cost: by units, by the two columns of one sum and over all
    /// physical attempts, with the overspending against what was assigned.
    /// </summary>
    public static RunCostSummary SummarizeCost(
        RunPassport? passport,
        IReadOnlyList<RunCostRecord>? costRecords)
    {
        IReadOnlyList<RunCostRecord> records = costRecords ?? Array.Empty<RunCostRecord>(); // The absence of records is a zero sum but not a zero price.
        IReadOnlyList<RunCostAssignment> assignedCost =
            passport?.AssignedCost ?? Array.Empty<RunCostAssignment>(); // The assigned price by units.

        var units = new List<RunCostUnitTotal>();  // The outcome over every unit of the expense.
        var overrun = new List<string>();          // The units that went beyond the assignment.
        var unobserved = new List<string>();       // The units with unobserved records.
        var attempts = new List<string>();         // The physical attempts that entered the sum.

        foreach (var record in records)
        {
            var attempt = record?.AttemptId ?? string.Empty; // The attempt of a record of the expense.
            if (!attempts.Contains(attempt, StringComparer.Ordinal))
                attempts.Add(attempt); // Every physical attempt enters the sum once.
        }

        var unitNames = new List<string>(); // All met and assigned units of the expense.
        foreach (var record in records)
        {
            var unit = record?.Unit ?? string.Empty; // The unit of a record of the expense.
            if (!unitNames.Contains(unit, StringComparer.Ordinal))
                unitNames.Add(unit); // A unit from the actual records.
        }
        foreach (var assignment in assignedCost)
        {
            if (!unitNames.Contains(assignment.Unit, StringComparer.Ordinal))
                unitNames.Add(assignment.Unit); // An assigned unit is accounted for even without records.
        }

        foreach (var unit in unitNames)
        {
            var unitRecords = records
                .Where(record => string.Equals(record?.Unit, unit, StringComparison.Ordinal))
                .ToList(); // All records of this unit over all attempts.

            var scientific = unitRecords
                .Where(record => string.Equals(record.Column, ScientificColumn, StringComparison.Ordinal))
                .Sum(record => record.Count); // The scientific column of the sum.

            var control = unitRecords
                .Where(record => string.Equals(record.Column, ImplementationControlColumn, StringComparison.Ordinal))
                .Sum(record => record.Count); // The column of the control of the implementation of the same sum.

            var assignedCount = assignedCost
                .Where(assignment => string.Equals(assignment.Unit, unit, StringComparison.Ordinal))
                .Sum(assignment => assignment.AssignedCount); // The assigned price of this unit.

            var fullyObserved = unitRecords.All(record => record.Observed);  // All records of the unit are observed.
            var total = scientific + control;                               // The full price of the unit by one sum.
            var over = total > assignedCount ? total - assignedCount : 0;   // The overspending against what was assigned.

            if (over > 0)
                overrun.Add(unit + ": " + total + " против назначенных " + assignedCount); // The overspending is named by the unit and the numbers.

            if (!fullyObserved)
                unobserved.Add(unit); // An unobserved cost is not passed off as zero.

            units.Add(new RunCostUnitTotal(
                unit,             // The unit of the expense.
                scientific,       // The scientific column.
                control,          // The column of the control of the implementation.
                assignedCount,    // The assigned price.
                over,             // The overspending.
                fullyObserved));  // The completeness of the observation.
        }

        var scientificTotal = units.Sum(total => total.ScientificCount);           // The sum of the scientific column.
        var controlTotal = units.Sum(total => total.ImplementationControlCount);    // The sum of the column of the control of the implementation.

        return new RunCostSummary(
            units,                            // The outcome by units.
            scientificTotal,                  // The sum of the scientific column.
            controlTotal,                     // The sum of the column of the control of the implementation.
            scientificTotal + controlTotal,   // The obligatory sum of all categories.
            overrun,                          // The units with an overspending.
            unobserved,                       // The units with an unobserved cost.
            attempts);                        // The physical attempts of the sum.
    }
}
