// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using P11701;

// What is checked here, in human terms.
//
// This is the section about a run completion that proves the result and the whole expense: plan
// one hundred and thirty-nine, section R117-02; audit one hundred and thirty-eight, findings F06 (unaccounted
// expense) and F07 (false terminality of the launch shells).
//
// What was wrong, by the code.
//
// The first is a string instead of a logical value. In the launch shell
// experiments-v2/RP01-MICRO/P11701/Run-Experiment.ps1 before this change there stood:
//   line 91: terminal = [bool]$o.terminal
// In this shell ANY non-empty string is cast to true, so a receipt with
// the value "false" was read as "the run is completed". Further on line 121 checked
// ($existing.usable -and $existing.terminal) and line 123 exited with the code from this same
// receipt, that is, an uncompleted run was declared completed. The acceptance on lines
// 70-92 looked only at the PRESENCE of fields, the constant schema string and the numeric exit code:
// there was neither the kind of values, nor a list of permissible states, nor a comparison of the experiment, the attempt, the source
// and the phase with the assignment there; the receipt did not carry such fields at all.
//
// The second is an empty value instead of an error. In the shell of experiment one hundred and sixteen
// experiments-v2/RP01-MICRO/P11601/Run-Experiment.ps1 before this change there stood:
//   line 331: $outcome = Get-Content -LiteralPath $exitPath -Raw | ConvertFrom-Json
// Parsing a literal null returns an empty value and does NOT throw an error, so the whole
// block of object checks on lines 337-348 was skipped entirely, the list of reasons
// stayed empty, and line 353 wrote the state COMPLETED_AND_PARSED, while
// line 354 in the same receipt wrote receipt_parsed = false. The exit code stayed zero.
//
// The third is an outcome from the return code of the last command and a constant terminality. In
// the shell of experiment one hundred and seventeen lines 153, 161, 171, 183, 196, 202, 228, 237, 247 and 260
// wrote terminal = $true on every path, while the final receipt on lines 258-266 derived
// the state from $runExit and contained neither the composition of the assigned stages, nor their separate
// states, nor the full cost. In the experiment's program
// experiments-v2/RP01-MICRO/P11701/Program.cs lines 482-483 and 589-590 wrote
// execution_status = "COMPLETED" and learning_validity = "VALID_FOR_NAMED_UNIT"
// as constant strings, while the overrun on line 520 was counted by one category and was never
// added up over all the categories and physical attempts.
//
// The fourth: the completion of the root was taken for the completion of the tree: lines 157, 175, 232 and
// 251 wrote process_tree_exited = ...HasExited, that is, the children and grandchildren were not observed.
//
// What it became. The outcome is determined by the OBSERVATION. The composition of the stages to be executed comes from
// the run's trusted passport, not from the receipt being checked. A stage is accepted when
// the observation matched an expectation SET IN ADVANCE; a negative stage has the expectation
// FALSE, and it is passed exactly when the assigned action correctly did not take place.
// The validity is revoked by eight reasons, each with its own name. The receipt acceptance
// rejects BEFORE conversions an empty value, an array, a string, a number, a repeat
// of a mandatory field, a missing member, the string "false" and a mismatch of the experiment, the attempt,
// the source, the phase and the stage with the passport. The expense is added up over all the categories and all
// the physical attempts, where the scientific column and the implementation control column are different
// columns of ONE sum. The process tree is identified by the number TOGETHER with the start time, while
// an error of the enumeration gives an unknown and not an empty successful set.
//
// About the red run on the former logic. The former rules lived in a shell in a command-line
// language, so below each of them is written as a separate named function with
// the prefix Prior: this is a REPRODUCTION of the former defect, not a copy of the new rule.
// The check requires two things at once: the former rule on the same input gives a WRONG
// answer, while the current function gives the right one. If somebody brings back the former behaviour,
// it is exactly this comparison that fails.
//
// Red in substance, that is, on the former code they were bound to fail:
//   1. "the string false is not considered terminality": the former cast of a string to
//      a logical value (line 91) returned true on the string "false";
//   2. "an empty root of a receipt is not considered a parsed success": the former parsing
//      of a literal null (line 331) did not throw an error and left the list of reasons empty;
//   3. "a zero return code does not close an unexecuted stage": the former outcome
//      (lines 258-266) was derived from the return code of the last command and did not look at
//      the composition of the assigned stages;
//   4. "a constant validity is revoked by an overrun": the former lines 482-483 and
//      589-590 wrote the validity as a string constant regardless of the expense.
// The positive controls "an honest full receipt is accepted" and "an honest full run
// is accepted by observation" are green both before and after: the former logic let them through too, and
// the change does not break them. The expectation was not fitted to the new code in a single case:
// the expected answer of each check is named before its input and matches the text
// of the requirement of section R117-02.
//
// What this change does NOT cure, and I do not claim it. First: the enumeration of the process tree
// in the shell of experiment one hundred and sixteen; by its code I proved only the parsing of an empty value
// (line 331) and the contradiction between the state and the parsing flag (lines 353-354), so its
// observation of children stayed as it was. Second: a separate mode of checking an already saved
// attempt (--validate-saved) from the same section of the plan is not created here. Third: this is not
// a scientific recomputation of the experiment; I did not rewrite the saved raw evidence and the recorded
// result lines of the past experiments. Fourth: the live dummy processes for
// checking a child, a grandchild and a reused number are replaced here with a snapshot of the tree,
// because processes were not launched in this environment.
//
// The checks call the CURRENT functions, compiled both into the experiment's host and here: the same
// file src/RunCompletionFinalizer.cs is called by the experiment's program. There is not a single copy of the new
// rule in the test. There are zero accesses to a model and to training.
//
// There was no run: the build and the tests are forbidden by the policy in this environment; I did not launch them and
// do not call them green.
public sealed class P11701RunCompletionFinalizerTests
{
    /// <summary>The experiment's identity from the passport, not from the answer being checked.</summary>
    private const string ExperimentId = "P117-PRIMARY-01";

    /// <summary>The attempt fixed by the results directory of the experiment's host.</summary>
    private const string AttemptId = "attempt-0001";

    /// <summary>The data source of the run from the passport.</summary>
    private const string Source = "D05 — направление русский→английский";

    /// <summary>The phase of the run from the passport.</summary>
    private const string Phase = "P117.1 — шлюз поиска по семантическому понятию";

    /// <summary>The identity of the scientific stage of the run.</summary>
    private const string ScientificStage = "scientific-run";

    /// <summary>The state of an accepted scientific run.</summary>
    private const string StateAccepted = "научный прогон завершён и принят";

    /// <summary>The state of a scientific run that is not accepted.</summary>
    private const string StateNotAccepted = "научный прогон не принят";

    /// <summary>The name of the expense unit of executions.</summary>
    private const string ExecuteUnit = "исполнение единицы (Execute)";

    /// <summary>The name of the expense unit of trainings.</summary>
    private const string TrainUnit = "обучение единицы (TrainOnExample)";

    // ── The former rules, reproduced to prove the redness ───────────────────────

    /// <summary>
    /// THE FORMER rule of line 91 of the launch shell: the terminality flag was obtained
    /// by casting a value to the logical type, and in that shell any non-empty string
    /// is cast to true. Reproduced here only for comparison.
    /// </summary>
    private static bool PriorTruthinessOfTerminal(string rawValue)
        => !string.IsNullOrEmpty(rawValue); // The string "false" is non-empty too, so formerly this was true.

    /// <summary>
    /// THE FORMER rule of lines 331 and 353 of the shell of experiment one hundred and sixteen: parsing a literal
    /// empty value did not throw an error, so the list of reasons stayed empty, and the outcome
    /// was declared a parsed success. Reproduced here only for comparison.
    /// </summary>
    private static bool PriorEmptyRootCountedAsParsedSuccess(string receiptJson)
        => string.Equals(receiptJson.Trim(), "null", StringComparison.Ordinal); // Not a single reason was added.

    /// <summary>
    /// THE FORMER rule of lines 258-266 of the launch shell: the state of the outcome was derived from the
    /// return code of the last command. Reproduced here only for comparison.
    /// </summary>
    private static bool PriorOutcomeFromLastExitCode(int processExitCode)
        => processExitCode == 0; // The composition of the assigned stages was not part of the decision.

    /// <summary>
    /// THE FORMER rule of lines 482-483 and 589-590 of the experiment's program: the validity was written
    /// as a string constant. Reproduced here only for comparison.
    /// </summary>
    private static string PriorConstantLearningValidity()
        => "VALID_FOR_NAMED_UNIT"; // Neither the expense nor the composition of the stages influenced this.

    // ── Closing the inventory gaps in the run completion section (3 November 2026) ─
    //
    // Three gaps of the first independent check are closed here because they are proved WITHOUT
    // launching real processes: a saved non-zero exit code without a separate named
    // check, half of the re-entry check and a late failure after a saved stage.
    // The other gaps of the inventory require either a change of the shells under the experiment nodes, which are
    // not assigned to me, or a real launch of processes; they are named open in the plan's note, and
    // no imitations of them are invented here.

    /// <summary>
    /// THE FORMER rule of reading the exit code in the shell: an absent or unreadable value
    /// was brought to zero, that is, to a success. A real function of the input: the answer is computed from
    /// the supplied text of the value. Reproduced here only for comparison.
    /// </summary>
    private static int PriorAbsentOrUnreadableExitCountedAsZero(string? rawExitCode)
        => int.TryParse(rawExitCode, out var parsed) ? parsed : 0; // The unreadable became zero.

    [Fact]
    public void Saved_nonzero_exit_code_is_read_as_nonzero_and_a_text_exit_code_is_refused()
    {
        // The former rule on the input "there is no value" answers WRONGLY: zero, that is, a success.
        Assert.Equal(0, PriorAbsentOrUnreadableExitCountedAsZero(null));
        // And on an unreadable value it is zero too.
        Assert.Equal(0, PriorAbsentOrUnreadableExitCountedAsZero("не число"));
        // Dependence on the input: on a real number its answer is different, so the defect is precisely in
        // bringing the absent and the unreadable to zero, not in the reading itself.
        Assert.Equal(3, PriorAbsentOrUnreadableExitCountedAsZero("3"));

        // The current acceptance reads a SAVED non-zero code as non-zero, not as zero.
        var savedNonzero = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(state: StateNotAccepted, exitCode: "3"));
        Assert.Equal(3, savedNonzero.ExitCode);

        // And the state "the scientific run is not accepted" stays an unaccepted state: a non-zero
        // exit code does not turn into a success and is not lost.
        Assert.Equal(StateNotAccepted, savedNonzero.State);

        // An exit code given as TEXT is rejected before conversions and is not silently brought to zero.
        var textExit = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(exitCode: "\"3\""));
        Assert.False(textExit.Admitted);
        Assert.NotEmpty(textExit.RejectionReasons);
    }

    [Fact]
    public void Re_entry_admission_accepts_an_honest_terminal_receipt_and_refuses_a_text_false_one()
    {
        // A re-entry in the shell reads an already existing receipt and decides whether to exit with its
        // outcome. What is closed here is the DECIDING PART of this decision: the acceptance of the receipt. The re-entry
        // branch itself is written in the shell's language under the experiment nodes, it is not assigned to me and
        // is NOT closed by this check; the plan's note says so too.

        // The former rule on the same input answers WRONGLY: the string "false" was considered true,
        // so a re-entry declared an uncompleted run completed.
        Assert.True(PriorTruthinessOfTerminal("false"));
        // Dependence on the input: on an empty value its answer is different.
        Assert.False(PriorTruthinessOfTerminal(string.Empty));

        // The current acceptance accepts an honest terminal receipt: a re-entry has the right
        // to exit with its outcome without launching the run anew.
        var honest = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        Assert.True(honest.Admitted);
        Assert.True(honest.TerminalObserved);

        // And it rejects a receipt where the terminality is written as the TEXT "false".
        var textFalse = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(terminal: "\"false\""));
        Assert.False(textFalse.Admitted);
        Assert.False(textFalse.TerminalObserved);

        // The text "true" is not terminality either: a re-entry must not exit by it too.
        var textTrue = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(terminal: "\"true\""));
        Assert.False(textTrue.Admitted);
    }

    [Fact]
    public void Late_failure_after_a_saved_stage_keeps_that_stage_accepted_and_does_not_close_the_run()
    {
        // The former rule on the same input answers WRONGLY: the outcome was derived from the return code
        // of the last command, so a zero exit AFTER a late failure closed the run.
        Assert.True(PriorOutcomeFromLastExitCode(0));
        // Dependence on the input: on a non-zero code its answer is different.
        Assert.False(PriorOutcomeFromLastExitCode(1));

        // The observations: the early stages are observed as having taken place, their result is already saved,
        // while the scientific stage failed later.
        var lateFailure = new List<RunStageObservation>
        {
            new("cold-memory-silent", true, true, "из пустой памяти отвечено строк: 0"),
            new("copy-faithful-all-rows", true, true, "точных строк копии: 5 из 5"),
            new("blindness-control", true, true, "протёкших терминов: 0"),
            new("unrelated-row-false-hit", false, false, "ложного попадания не наблюдено"),
            new(ScientificStage, true, false, "после сохранения состояния запись отчёта упала")
        };

        var verdict = RunCompletionFinalizer.Finalize(
            Passport(),
            lateFailure,
            HonestCost(),
            RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson()),
            ExitedTree());

        // The late failure is named by its own stage, and the run is not closed.
        Assert.Contains(ScientificStage, verdict.FailedStageIds);
        Assert.False(verdict.RunCompletionValid);
        Assert.Equal(RunCompletionFinalizer.InvalidLearningValidity, verdict.LearningValidity);

        // And the already saved early stages are NOT devalued after the fact: they are neither among
        // the failed ones, nor among the absent ones, nor among the unknown ones.
        Assert.DoesNotContain("copy-faithful-all-rows", verdict.FailedStageIds);
        Assert.DoesNotContain("copy-faithful-all-rows", verdict.MissingStageIds);
        Assert.DoesNotContain("copy-faithful-all-rows", verdict.UnknownStageIds);

        // The named boundary of this check: it closes the ACCOUNTING of a late failure. The actual writing
        // of the saved state to disk before the failure happens in the experiment's program under the experiment
        // nodes; it is not assigned to me and is not observed by this check.
    }

    // ── The trusted passport and honest observations ────────────────────────────

    /// <summary>
    /// The run's trusted passport of exactly the same composition as in the experiment's program: seven
    /// positive stages, one negative one and the scientific stage itself.
    /// </summary>
    private static RunPassport Passport()
        => new(
            ExperimentId,
            AttemptId,
            Source,
            Phase,
            new RunStageExpectation[]
            {
                new("cold-memory-silent", true, new[] { "наблюдено" }),
                new("copy-faithful-all-rows", true, new[] { "наблюдено" }),
                new("blindness-control", true, new[] { "наблюдено" }),
                new("unrelated-row-false-hit", false, new[] { "наблюдено" }),
                new(ScientificStage, true, new[] { StateAccepted, StateNotAccepted })
            },
            new RunCostAssignment[]
            {
                new(ExecuteUnit, 23),
                new(TrainUnit, 9)
            });

    /// <summary>
    /// The observations of an honest run. The negative stage has the expectation false, and an observation
    /// of false passes it: a correct non-execution is a success.
    /// </summary>
    private static List<RunStageObservation> HonestObservations()
        => new()
        {
            new RunStageObservation("cold-memory-silent", true, true, "из пустой памяти отвечено строк: 0"),
            new RunStageObservation("copy-faithful-all-rows", true, true, "точных строк копии: 5 из 5"),
            new RunStageObservation("blindness-control", true, true, "протёкших терминов: 0"),
            new RunStageObservation("unrelated-row-false-hit", false, false, "ложного попадания не наблюдено"),
            new RunStageObservation(ScientificStage, true, true, "программа дошла до конечного состояния")
        };

    /// <summary>
    /// The expense records of an honest run: eighteen scientific executions plus five
    /// executions of the implementation control, and six scientific trainings plus three trainings of the implementation
    /// control. These are the plan's saved corrections for this experiment.
    /// </summary>
    private static List<RunCostRecord> HonestCost()
        => new()
        {
            new RunCostRecord(AttemptId, ScientificStage, ExecuteUnit, RunCompletionFinalizer.ScientificColumn, 18, true),
            new RunCostRecord(AttemptId, ScientificStage, ExecuteUnit, RunCompletionFinalizer.ImplementationControlColumn, 5, true),
            new RunCostRecord(AttemptId, ScientificStage, TrainUnit, RunCompletionFinalizer.ScientificColumn, 6, true),
            new RunCostRecord(AttemptId, ScientificStage, TrainUnit, RunCompletionFinalizer.ImplementationControlColumn, 3, true)
        };

    /// <summary>The process tree observed as completed.</summary>
    private static RunProcessTreeVerdict ExitedTree()
        => RunProcessTreeObserver.Classify(
            1000,
            new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc),
            true,
            Array.Empty<ObservedProcessRecord>());

    /// <summary>
    /// Assembles the text of a receipt from parts so that each check corrupts exactly one place.
    /// The values of the terminality and of the exit code are substituted as TEXT, so a check
    /// can pass a real logical value, a string and a fractional number.
    /// </summary>
    private static string ReceiptJson(
        string schema = "p117-receipt-v1",
        string experiment = ExperimentId,
        string attempt = AttemptId,
        string source = Source,
        string phase = Phase,
        string stage = ScientificStage,
        string terminal = "true",
        string state = StateAccepted,
        string exitCode = "0",
        string extraMembers = "")
        => "{"
            + "\"receipt_schema\": \"" + schema + "\", "
            + "\"experiment\": \"" + experiment + "\", "
            + "\"attempt\": \"" + attempt + "\", "
            + "\"source\": \"" + source + "\", "
            + "\"phase\": \"" + phase + "\", "
            + "\"stage\": \"" + stage + "\", "
            + "\"terminal\": " + terminal + ", "
            + "\"state\": \"" + state + "\", "
            + "\"exit_code\": " + exitCode
            + extraMembers
            + "}";

    // ── Positive controls: green both before the change and after ───────────────

    [Fact]
    public void Honest_full_receipt_is_admitted()
    {
        // The expected answer is named before the input: an honest full receipt is accepted.
        var verdict = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());

        Assert.True(verdict.Admitted);
        Assert.Empty(verdict.RejectionReasons);
        Assert.True(verdict.TerminalObserved);
        Assert.Equal(StateAccepted, verdict.State);
        Assert.Equal(0, verdict.ExitCode);

        // The former rule accepted this input too: a positive control, green before and after.
        Assert.True(PriorTruthinessOfTerminal("true"));
    }

    [Fact]
    public void Honest_full_run_is_accepted_by_observation()
    {
        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());

        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), HonestCost(), receipt, ExitedTree());

        Assert.True(verdict.RunCompletionValid);
        Assert.Equal(RunCompletionFinalizer.ValidLearningValidity, verdict.LearningValidity);
        Assert.Empty(verdict.MissingStageIds);
        Assert.Empty(verdict.UnknownStageIds);
        Assert.Empty(verdict.FailedStageIds);
        Assert.Empty(verdict.DuplicateStageIds);
        Assert.Empty(verdict.UnassignedStageIds);
        Assert.True(verdict.ScientificReceiptAdmitted);
        Assert.Equal(RunProcessTreeObserver.TreeExited, verdict.ProcessTreeState);

        // The former outcome by a zero return code was a success too: the control is green before and after.
        Assert.True(PriorOutcomeFromLastExitCode(0));
    }

    // ── Red case 1: the string "false" ──────────────────────────────────────────

    [Fact]
    public void Terminal_as_string_false_is_rejected_while_prior_rule_accepted_it()
    {
        // The former rule of line 91: a non-empty string was cast to true.
        Assert.True(PriorTruthinessOfTerminal("false"));

        // The current rule: this is not a logical value but a string.
        var verdict = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(terminal: "\"false\""));

        Assert.False(verdict.Admitted);
        Assert.False(verdict.TerminalObserved);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("терминальность не логическое значение"));
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("строка"));
    }

    [Fact]
    public void Terminal_as_string_true_is_also_rejected()
    {
        // The string "true" is equally not permissible: it is the KIND of the value that is checked, not its text.
        var verdict = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(terminal: "\"true\""));

        Assert.False(verdict.Admitted);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("терминальность не логическое значение"));
    }

    // ── Red case 2: an empty root instead of an error ───────────────────────────

    [Fact]
    public void Null_root_is_rejected_while_prior_rule_counted_it_as_parsed_success()
    {
        // The former rule of lines 331 and 353: parsing an empty value did not give a single reason.
        Assert.True(PriorEmptyRootCountedAsParsedSuccess("null"));

        // The current rule: the root must be an object, and this is checked before the fields.
        var verdict = RunReceiptAdmission.Admit(Passport(), ScientificStage, "null");

        Assert.False(verdict.Admitted);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("корень расписки не объект"));
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("пустое значение"));
    }

    [Fact]
    public void Array_root_is_rejected()
    {
        var verdict = RunReceiptAdmission.Admit(Passport(), ScientificStage, "[]");

        Assert.False(verdict.Admitted);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("массив"));
    }

    [Fact]
    public void String_root_is_rejected()
    {
        var verdict = RunReceiptAdmission.Admit(Passport(), ScientificStage, "\"готово\"");

        Assert.False(verdict.Admitted);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("строка"));
    }

    [Fact]
    public void Missing_receipt_is_rejected_and_is_not_success()
    {
        var absent = RunReceiptAdmission.Admit(Passport(), ScientificStage, null);
        var empty = RunReceiptAdmission.Admit(Passport(), ScientificStage, "   ");

        Assert.False(absent.Admitted);
        Assert.False(empty.Admitted);
        Assert.Contains(absent.RejectionReasons, reason => reason.Contains("расписки нет"));
    }

    // ── Red case 3: a zero return code with an unexecuted stage ─────────────────

    [Fact]
    public void Zero_exit_code_does_not_close_an_unobserved_stage()
    {
        // The former outcome was derived from the return code of the last command and was a success.
        Assert.True(PriorOutcomeFromLastExitCode(0));

        // The current rule: an assigned stage was not observed, so the run is not accepted.
        var withoutBlindness = HonestObservations()
            .Where(observation => observation.StageId != "blindness-control")
            .ToList();

        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), withoutBlindness, HonestCost(), receipt, ExitedTree());

        Assert.False(verdict.RunCompletionValid);
        Assert.Equal(RunCompletionFinalizer.InvalidLearningValidity, verdict.LearningValidity);
        Assert.Contains("blindness-control", verdict.MissingStageIds);

        // The former validity was a string constant and would have matched the accepted one.
        Assert.NotEqual(PriorConstantLearningValidity(), verdict.LearningValidity);
    }

    [Fact]
    public void Successful_process_exit_without_scientific_receipt_stays_not_accepted()
    {
        // There is no receipt at all: a successful exit of the process does not replace it.
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), HonestCost(), null, ExitedTree());

        Assert.False(verdict.RunCompletionValid);
        Assert.False(verdict.ScientificReceiptAdmitted);
        Assert.Contains(verdict.ReceiptRejectionReasons, reason => reason.Contains("научной расписки нет"));
    }

    // ── Red case 4: an overrun revokes a constant validity ──────────────────────

    [Fact]
    public void Cost_overrun_revokes_validity_while_prior_validity_was_a_constant()
    {
        // The former validity was a string constant regardless of the expense.
        Assert.Equal("VALID_FOR_NAMED_UNIT", PriorConstantLearningValidity());

        // Sixteen extra executions beyond the assigned twenty-three.
        var overrunCost = HonestCost();
        overrunCost.Add(new RunCostRecord(
            AttemptId, ScientificStage, ExecuteUnit, RunCompletionFinalizer.ScientificColumn, 16, true));

        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), overrunCost, receipt, ExitedTree());

        Assert.False(verdict.RunCompletionValid);
        Assert.Equal(RunCompletionFinalizer.InvalidLearningValidity, verdict.LearningValidity);
        Assert.Contains(verdict.Cost.OverrunUnits, unit => unit.Contains(ExecuteUnit));
        Assert.Contains(verdict.Cost.OverrunUnits, unit => unit.Contains("39 против назначенных 23"));
    }

    // ── The passport: the experiment, the attempt, the source, the phase and the stage ──

    [Fact]
    public void Wrong_attempt_source_and_phase_are_each_rejected_against_the_passport()
    {
        var wrongAttempt = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(attempt: "attempt-0002"));
        var wrongSource = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(source: "D09 — другое направление"));
        var wrongPhase = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(phase: "P117.9 — чужая фаза"));
        var wrongExperiment = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(experiment: "P116-PRIMARY-01"));

        Assert.False(wrongAttempt.Admitted);
        Assert.False(wrongSource.Admitted);
        Assert.False(wrongPhase.Admitted);
        Assert.False(wrongExperiment.Admitted);
        Assert.Contains(wrongAttempt.RejectionReasons, reason => reason.Contains("attempt"));
        Assert.Contains(wrongSource.RejectionReasons, reason => reason.Contains("source"));
        Assert.Contains(wrongPhase.RejectionReasons, reason => reason.Contains("phase"));
        Assert.Contains(wrongExperiment.RejectionReasons, reason => reason.Contains("experiment"));
    }

    [Fact]
    public void Build_receipt_cannot_close_the_scientific_stage()
    {
        // A receipt of the build stage does not complete the experiment, even when it is perfectly sound.
        var verdict = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(stage: "build", state: StateAccepted));

        Assert.False(verdict.Admitted);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("не завершает стадию"));
    }

    [Fact]
    public void State_outside_the_allowed_list_is_rejected()
    {
        // An arbitrary human-readable text is not considered a state of the needed stage.
        var verdict = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(state: "всё хорошо"));

        Assert.False(verdict.Admitted);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("не входит в допустимый перечень"));
    }

    [Fact]
    public void Repeated_required_member_and_non_integer_exit_code_are_rejected()
    {
        var duplicated = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(extraMembers: ", \"terminal\": false"));
        var fractional = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(exitCode: "0.5"));
        var textualExit = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(exitCode: "\"0\""));

        Assert.False(duplicated.Admitted);
        Assert.Contains(duplicated.RejectionReasons, reason => reason.Contains("повторён"));
        Assert.False(fractional.Admitted);
        Assert.False(textualExit.Admitted);
        Assert.Contains(textualExit.RejectionReasons, reason => reason.Contains("код выхода не целое число"));
    }

    [Fact]
    public void Missing_typed_member_is_rejected_before_any_conversion()
    {
        // A receipt without the stage member: the refusal comes on the composition, before conversions.
        var withoutStage = "{"
            + "\"receipt_schema\": \"p117-receipt-v1\", "
            + "\"experiment\": \"" + ExperimentId + "\", "
            + "\"attempt\": \"" + AttemptId + "\", "
            + "\"source\": \"" + Source + "\", "
            + "\"phase\": \"" + Phase + "\", "
            + "\"terminal\": true, "
            + "\"state\": \"" + StateAccepted + "\", "
            + "\"exit_code\": 0"
            + "}";

        var verdict = RunReceiptAdmission.Admit(Passport(), ScientificStage, withoutStage);

        Assert.False(verdict.Admitted);
        Assert.Contains(verdict.RejectionReasons, reason => reason.Contains("нет обязательного члена stage"));
    }

    // ── An expectation set in advance and a negative stage ──────────────────────

    [Fact]
    public void Negative_stage_passes_on_false_and_fails_on_true()
    {
        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());

        // A correct non-execution passes: the expectation of a negative stage is false.
        var correct = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), HonestCost(), receipt, ExitedTree());
        Assert.DoesNotContain("unrelated-row-false-hit", correct.FailedStageIds);

        // A false hit fails the negative stage, although the observation is "true".
        var withFalseHit = HonestObservations();
        withFalseHit.RemoveAll(observation => observation.StageId == "unrelated-row-false-hit");
        withFalseHit.Add(new RunStageObservation(
            "unrelated-row-false-hit", false, true, "наблюдено ложное попадание в память"));

        var broken = RunCompletionFinalizer.Finalize(
            Passport(), withFalseHit, HonestCost(), receipt, ExitedTree());

        Assert.False(broken.RunCompletionValid);
        Assert.Contains("unrelated-row-false-hit", broken.FailedStageIds);
    }

    [Fact]
    public void All_true_fields_is_not_the_rule()
    {
        // The requirement "all the logical fields are true" would break the negative stage:
        // its observation is false, and it is exactly this that is a success.
        var negative = HonestObservations()
            .Single(observation => observation.StageId == "unrelated-row-false-hit");

        Assert.False(negative.ObservedCompleted);
        Assert.True(negative.Accepted);
        Assert.True(negative.Observed);
    }

    [Fact]
    public void Unknown_observation_is_not_success_and_is_named_separately()
    {
        var unknown = HonestObservations();
        unknown.RemoveAll(observation => observation.StageId == "copy-faithful-all-rows");
        unknown.Add(new RunStageObservation(
            "copy-faithful-all-rows", true, null, "наблюдение не состоялось"));

        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), unknown, HonestCost(), receipt, ExitedTree());

        Assert.False(verdict.RunCompletionValid);
        Assert.Contains("copy-faithful-all-rows", verdict.UnknownStageIds);
        Assert.DoesNotContain("copy-faithful-all-rows", verdict.FailedStageIds);
        Assert.DoesNotContain("copy-faithful-all-rows", verdict.MissingStageIds);
    }

    [Fact]
    public void Duplicate_and_unassigned_stages_are_named_separately()
    {
        var messy = HonestObservations();
        messy.Add(new RunStageObservation("blindness-control", true, true, "повтор того же опознания"));
        messy.Add(new RunStageObservation("tidy-up", true, true, "стадии нет в паспорте"));

        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), messy, HonestCost(), receipt, ExitedTree());

        Assert.False(verdict.RunCompletionValid);
        Assert.Contains("blindness-control", verdict.DuplicateStageIds);
        Assert.Contains("tidy-up", verdict.UnassignedStageIds);
        Assert.Empty(verdict.MissingStageIds);
    }

    // ── The full cost ───────────────────────────────────────────────────────────

    [Fact]
    public void Full_cost_sums_every_category_and_every_physical_attempt()
    {
        // Two physical attempts must go into one sum.
        var twoAttempts = HonestCost();
        twoAttempts.Add(new RunCostRecord(
            "attempt-0002", ScientificStage, ExecuteUnit, RunCompletionFinalizer.ScientificColumn, 4, true));

        var summary = RunCompletionFinalizer.SummarizeCost(Passport(), twoAttempts);

        Assert.Equal(28, summary.ScientificTotal);           // 18 + 6 + 4.
        Assert.Equal(8, summary.ImplementationControlTotal);  // 5 + 3.
        Assert.Equal(36, summary.GrandTotal);                 // The mandatory sum of all the categories.
        Assert.Equal(2, summary.AttemptIds.Count);
        Assert.Contains("attempt-0002", summary.AttemptIds);
    }

    [Fact]
    public void Implementation_control_is_a_separate_column_of_one_sum_not_a_way_to_zero_the_price()
    {
        var summary = RunCompletionFinalizer.SummarizeCost(Passport(), HonestCost());
        var execute = summary.Units.Single(unit => unit.Unit == ExecuteUnit);

        Assert.Equal(18, execute.ScientificCount);
        Assert.Equal(5, execute.ImplementationControlCount);
        Assert.Equal(23, execute.TotalCount);     // Both columns are added into one sum.
        Assert.Equal(23, execute.AssignedCount);
        Assert.Equal(0, execute.Overrun);         // Exactly within the assigned.
    }

    [Fact]
    public void Unobserved_cost_is_not_silently_counted_as_zero()
    {
        var partlyObserved = HonestCost();
        partlyObserved.Add(new RunCostRecord(
            AttemptId, ScientificStage, TrainUnit, RunCompletionFinalizer.ScientificColumn, 0, false));

        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), partlyObserved, receipt, ExitedTree());

        Assert.False(verdict.RunCompletionValid);
        Assert.Contains(TrainUnit, verdict.Cost.UnobservedUnits);
        Assert.Contains(verdict.Cost.Units, unit => unit.Unit == TrainUnit && !unit.FullyObserved);
    }

    [Fact]
    public void A_rejected_receipt_does_not_increase_the_train_or_execute_ledger()
    {
        // A refusal of the acceptance and a refusal of the finalizer do not add a single pass of training or
        // execution: the sum after the refusal equals the sum of the input.
        var before = RunCompletionFinalizer.SummarizeCost(Passport(), HonestCost());

        var rejected = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(terminal: "\"false\""));
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), HonestCost(), rejected, ExitedTree());

        Assert.False(rejected.Admitted);
        Assert.False(verdict.RunCompletionValid);
        Assert.Equal(before.GrandTotal, verdict.Cost.GrandTotal);
        Assert.Equal(before.ScientificTotal, verdict.Cost.ScientificTotal);
        Assert.Equal(before.ImplementationControlTotal, verdict.Cost.ImplementationControlTotal);
        Assert.Equal(32, verdict.Cost.GrandTotal); // 18 + 5 + 6 + 3, not a single extra pass.
    }

    // ── The process tree ────────────────────────────────────────────────────────

    [Fact]
    public void Root_exit_does_not_prove_a_live_grandchild_has_exited()
    {
        // The root is dead, the child is dead, while the grandchild is alive: the former sign of the root's exit would have
        // declared the tree completed.
        var start = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);
        var snapshot = new[]
        {
            new ObservedProcessRecord(2000, 1, start, false),
            new ObservedProcessRecord(2001, 2000, start, false),
            new ObservedProcessRecord(2002, 2001, start, true)
        };

        var verdict = RunProcessTreeObserver.Classify(2000, start, true, snapshot);

        Assert.Equal(RunProcessTreeObserver.TreeAlive, verdict.State);
        Assert.Contains(2002, verdict.AliveProcessIds);
    }

    [Fact]
    public void Enumeration_failure_is_unknown_and_never_an_empty_success()
    {
        var failed = RunProcessTreeObserver.Classify(
            3000, new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc), false, null);
        var absentSnapshot = RunProcessTreeObserver.Classify(
            3000, new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc), true, null);

        Assert.Equal(RunProcessTreeObserver.TreeUnknown, failed.State);
        Assert.Equal(RunProcessTreeObserver.TreeUnknown, absentSnapshot.State);
        Assert.Empty(failed.AliveProcessIds);
        Assert.Contains(failed.Reasons, reason => reason.Contains("неизвестно"));
    }

    [Fact]
    public void Reused_process_number_is_not_mistaken_for_the_former_root()
    {
        // The same number, another start time: this is another process, and it does not prove an exit.
        var rootStart = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);
        var laterStart = new DateTime(2026, 11, 3, 11, 30, 0, DateTimeKind.Utc);
        var snapshot = new[] { new ObservedProcessRecord(4000, 1, laterStart, true) };

        var verdict = RunProcessTreeObserver.Classify(4000, rootStart, true, snapshot);

        Assert.NotEqual(RunProcessTreeObserver.TreeExited, verdict.State);
        Assert.Contains(verdict.Reasons, reason => reason.Contains("переиспользован"));
    }

    [Fact]
    public void An_unexited_tree_revokes_run_completion()
    {
        var start = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);
        var aliveTree = RunProcessTreeObserver.Classify(
            5000, start, true, new[] { new ObservedProcessRecord(5000, 1, start, true) });

        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), HonestCost(), receipt, aliveTree);

        Assert.False(verdict.RunCompletionValid);
        Assert.Equal(RunProcessTreeObserver.TreeAlive, verdict.ProcessTreeState);
    }

    [Fact]
    public void Absent_tree_observation_is_unknown_and_revokes_run_completion()
    {
        var receipt = RunReceiptAdmission.Admit(Passport(), ScientificStage, ReceiptJson());
        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), HonestCost(), receipt, null);

        Assert.False(verdict.RunCompletionValid);
        Assert.Equal(RunProcessTreeObserver.TreeUnknown, verdict.ProcessTreeState);
    }

    // ── A receipt that is not accepted means the run is not closed ──────────────

    [Fact]
    public void A_not_accepted_scientific_state_revokes_run_completion()
    {
        // The receipt is sound in form, but its state is "not accepted".
        var receipt = RunReceiptAdmission.Admit(
            Passport(), ScientificStage, ReceiptJson(state: StateNotAccepted, exitCode: "7"));

        Assert.True(receipt.Admitted);              // The form is right: there is no refusal of the acceptance.
        Assert.Equal(StateNotAccepted, receipt.State);
        Assert.Equal(7, receipt.ExitCode);

        // But the observation of the scientific stage must then be false, and the run is not accepted.
        var notCompleted = HonestObservations();
        notCompleted.RemoveAll(observation => observation.StageId == ScientificStage);
        notCompleted.Add(new RunStageObservation(
            ScientificStage, true, false, "научная стадия не закрылась"));

        var verdict = RunCompletionFinalizer.Finalize(
            Passport(), notCompleted, HonestCost(), receipt, ExitedTree());

        Assert.False(verdict.RunCompletionValid);
        Assert.Contains(ScientificStage, verdict.FailedStageIds);
    }

    [Fact]
    public void Stage_ledger_and_full_completion_share_one_rule()
    {
        // The accounting of the composition and of the expense is the common part of the decision for the writer and the reader of a receipt.
        // A full completion is strictly stronger: it adds the acceptance of the receipt and the tree.
        var ledger = RunCompletionFinalizer.FinalizeStages(
            Passport(), HonestObservations(), HonestCost());

        Assert.True(ledger.StagesAndCostValid);
        Assert.Equal(RunCompletionFinalizer.ValidLearningValidity, ledger.LearningValidity);

        var withoutReceipt = RunCompletionFinalizer.Finalize(
            Passport(), HonestObservations(), HonestCost(), null, ExitedTree());

        Assert.False(withoutReceipt.RunCompletionValid);
        Assert.Equal(ledger.Cost.GrandTotal, withoutReceipt.Cost.GrandTotal);
    }
}
