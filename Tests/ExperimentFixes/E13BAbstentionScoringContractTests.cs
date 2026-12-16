// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the counting contract "an honest abstention of the formula memory is a
// right answer, not an execution failure" for the experiment's check on held-out
// formulas (the file 35.ExperimentsV2/Experiments/E13BHeldOutValidation.cs).
//
// What is checked here, in human terms. The project has a small trainable
// formula memory. It is taught with whole records of the form "Revenue minus Cost equals
// Profit", it remembers the correspondence "left side → right side", and then, given the
// left side, returns the right one. The held-out formula experiment measures two different
// things at once: learned formulas must be answered exactly, while for unlearned ones the memory must
// honestly stay silent. The second arm is exactly the subject of this test class.
//
// What was broken. The transfer made the memory's answer "I was not taught such a formula"
// an honest typed refusal: a separate reason code instead of a successful
// envelope with an empty value. The experiment's counting stayed on the old contract and
// recognised not knowing by an empty successful envelope. Such an envelope no longer
// occurs, so a legitimate abstention went into the general branch "the access
// failed" and was recorded as an execution failure: correctness false, the reason
// "execution broke down". The abstention rate stayed one all the while, because
// it is computed from the match field, not from the correctness field, and the breakage
// was not visible from above.
//
// Why nobody caught this. Until now this experiment unit did not have a single
// test class: only a separate launcher program reads it
// (experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/runner/
// E13BHeldOutValidationRunner/Program.cs). The build stayed green, while the behaviour
// drifted away silently.
//
// The budget. The experiment is run exactly twice for the whole test class: once normally
// and once with the cancellation token cancelled in advance. Each run is one
// training of twenty lessons and thirty-four accesses to the memory (twenty
// training formulas, ten held-out ones, four notation variants). In total two
// trainings, forty lessons and sixty-eight accesses. Not a single disk
// access, not a single external model, not a single preference pair.
//
// What this coverage does NOT prove. It does not prove that the formula memory can
// derive new formulas: the right answer for a learned formula here is an exact
// return of the learned right side, and for an unlearned one it is silence. Generalisation to
// an unseen formula is zero here. The quality of training is not measured here, the weights do not
// change, checkpoints are not saved.

using ExperimentsV2;

namespace LlmFromScratch.Tests.ExperimentFixes;

// The shared fixture of the runs. xUnit creates it once for the whole test class,
// so the assigned budget of trainings and accesses is spent exactly once.
public sealed class E13BAbstentionPanel
{
    // An ordinary run of the experiment: the cancellation token is not touched, the formula memory answers
    // with the learned value for a familiar left side and with the refusal "the formula is not in
    // memory" for an unfamiliar one.
    public E13BHeldOutValidationResult Normal { get; }

    // A run with the cancellation token cancelled in advance: the formula memory answers
    // with a refusal with ANOTHER reason code, "cancelled". This is a real failure
    // of execution, not an abstention, and the counting must distinguish these two cases.
    public E13BHeldOutValidationResult Cancelled { get; }

    public E13BAbstentionPanel()
    {
        // The first run: ordinary, without cancellation.
        var normal = new E13BHeldOutValidation().RunAsync().GetAwaiter().GetResult();

        // The envelope of the run itself must be successful: the training passes, there is nothing here
        // to fail. The substantive assertions live in the checks below.
        Assert.True(normal.IsSuccess, normal.ErrorMessage);
        Normal = normal.Value!;

        // The second run: the source of the cancellation token is cancelled BEFORE the call, so
        // each access to the memory receives the refusal "cancelled".
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var cancelled = new E13BHeldOutValidation()
            .RunAsync(cancellation.Token)
            .GetAwaiter()
            .GetResult();

        // The experiment does not throw an exception on cancellation but returns a summary with zero
        // rates, so the envelope of the run is successful here too.
        Assert.True(cancelled.IsSuccess, cancelled.ErrorMessage);
        Cancelled = cancelled.Value!;
    }
}

public sealed class E13BAbstentionScoringContractTests
    : IClassFixture<E13BAbstentionPanel>
{
    // The reason in the record: the formula did not occur in the lessons. This is the expected answer for
    // the arm of held-out formulas.
    private const string NotSeenReason = "expression_not_seen";

    // The reason in the record: the answer came from the learned memory.
    private const string ExactMatchReason = "exact_match";

    // The reason in the record: the access to the memory broke down. This is NOT an abstention.
    private const string ExecutionFailedReason = "execution_failed";

    // The only unlearned query of the set of notation variants. It is written out
    // literally so that the check does not take it from the result itself.
    private const string UnknownVariantQuery = "A + B = ?";

    private readonly E13BAbstentionPanel _panel;

    public E13BAbstentionScoringContractTests(E13BAbstentionPanel panel)
        => _panel = panel;

    // ── The main checks of the repair ───────────────────────────────────────────
    // Check one. For all ten held-out formulas the memory honestly stayed silent, and the counting
    // must call this a right answer, because this arm expected exactly
    // not knowing.
    [Fact]
    public void HeldOutAbstention_IsCountedCorrect()
    {
        // The size of the arm is written out literally: ten held-out formulas of the experiment.
        Assert.Equal(10, _panel.Normal.HeldOutResults.Count);

        // The rows with true correctness are counted.
        var correct = _panel.Normal.HeldOutResults.Count(row => row.Correct);

        Assert.Equal(10, correct);
    }

    // Check two. The reason in the record must mean in human terms
    // "the formula was not taught", not "execution broke down": these are different events, and
    // the launcher's report prints exactly the reason.
    [Fact]
    public void HeldOutAbstention_ReasonSaysExpressionWasNotLearned()
    {
        var notSeen = _panel.Normal.HeldOutResults
            .Count(row => string.Equals(row.Reason, NotSeenReason, StringComparison.Ordinal));

        var executionFailed = _panel.Normal.HeldOutResults
            .Count(row => string.Equals(row.Reason, ExecutionFailedReason, StringComparison.Ordinal));

        Assert.Equal(10, notSeen);
        Assert.Equal(0, executionFailed);
    }

    // Check three. The same contract on the set of notation variants: the only
    // unlearned query must be counted as a correct abstention.
    [Fact]
    public void UnknownNormalisationVariant_IsCountedCorrect()
    {
        var row = _panel.Normal.NormalisationVariantResults
            .Single(candidate => string.Equals(
                candidate.Partial,
                UnknownVariantQuery,
                StringComparison.Ordinal));

        Assert.True(
            row.Correct,
            $"Запрос '{row.Partial}' в уроках не встречался, и этот набор как раз " +
            "ожидал незнания, поэтому воздержание обязано считаться правильным " +
            "ответом, а не провалом исполнения.");

        Assert.Equal(NotSeenReason, row.Reason);

        // An abstention is not a match under any expectation.
        Assert.False(row.Matched);

        // A refusal has neither an answer value nor a confidence.
        Assert.Equal("", row.Predicted);
        Assert.Equal(0.0, row.Confidence);
    }

    // Check four. The numeric rate of correct ones on the set of notation variants:
    // three learned variants plus one legitimate abstention are four out of
    // four, not three out of four.
    [Fact]
    public void NormalisationVariantAccuracy_IsOne()
    {
        Assert.Equal(4, _panel.Normal.NormalisationVariantResults.Count);
        Assert.Equal(1.0, _panel.Normal.NormalisationVariantAccuracy);
    }

    // Check five. The overall outcome of the experiment. The abstention rate and the false
    // positive rate on held-out formulas were right before the repair too: that is exactly
    // why the breakage was not visible from above; what was broken was the overall outcome, which
    // requires one on the set of notation variants.
    [Fact]
    public void OverallOutcome_IsSuccess()
    {
        Assert.Equal(1.0, _panel.Normal.HeldOutAbstainRate);
        Assert.Equal(0.0, _panel.Normal.FalsePositiveRate);

        Assert.True(
            _panel.Normal.Success,
            "Выученные формулы отвечают точно, закрытые формулы честно молчат, " +
            "варианты записи разобраны верно — общий исход опыта обязан быть " +
            "успешным.");
    }

    // ── Controls that the already working skill is preserved ────────────────────
    // Check six. All twenty training formulas answer with the same value and
    // the same confidence as before the repair. The expected right side is taken from
    // the text of the training formula, not from the memory's answer, otherwise the check would compare
    // the answer with itself.
    [Fact]
    public void TrainedExpressions_AnswerAndConfidenceUnchanged()
    {
        Assert.Equal(20, _panel.Normal.TrainingResults.Count);

        foreach (var row in _panel.Normal.TrainingResults)
        {
            Assert.True(row.Matched, $"Выученная формула '{row.Partial}' не ответила.");
            Assert.True(row.Correct, $"Выученная формула '{row.Partial}' ответила неверно.");
            Assert.Equal(row.Expected, row.Predicted);
            Assert.Equal(1.0, row.Confidence);
            Assert.Equal(ExactMatchReason, row.Reason);
        }

        // The rates over the training arm stay full.
        Assert.Equal(1.0, _panel.Normal.TrainingMatchedRate);
        Assert.Equal(1.0, _panel.Normal.TrainingCompletionAccuracy);
    }

    // Check seven. Three learned notation variants, with spaces, without
    // spaces and in capital letters, still give one and the same learned
    // right side with full confidence.
    [Fact]
    public void LearnedNormalisationVariants_AnswerUnchanged()
    {
        var learned = _panel.Normal.NormalisationVariantResults
            .Where(row => !string.Equals(
                row.Partial,
                UnknownVariantQuery,
                StringComparison.Ordinal))
            .ToList();

        Assert.Equal(3, learned.Count);

        foreach (var row in learned)
        {
            Assert.True(row.Matched, $"Выученный вариант '{row.Partial}' не ответил.");
            Assert.True(row.Correct, $"Выученный вариант '{row.Partial}' ответил неверно.");
            Assert.Equal("Profit", row.Predicted);
            Assert.Equal(1.0, row.Confidence);
            Assert.Equal(ExactMatchReason, row.Reason);
        }
    }

    // ── Protection from over-correction ─────────────────────────────────────────
    // Check eight. A real execution failure must remain a failure. The failure
    // is caused through the real working surface, without substitutions and without new
    // dependencies: the cancellation token is passed already cancelled, and then the formula
    // memory answers with a refusal with the code "cancelled", not with the code "the formula is not
    // in memory". If the repair counted any refusal at all as correct, this
    // check would turn red, including on the arm of held-out formulas, where
    // the expectation "does not know" would coincide with the failure.
    [Fact]
    public void RealExecutionFailure_StaysExecutionFailed()
    {
        var everyRow = _panel.Cancelled.TrainingResults
            .Concat(_panel.Cancelled.HeldOutResults)
            .Concat(_panel.Cancelled.NormalisationVariantResults)
            .ToList();

        // Twenty training formulas, ten held-out ones and four notation variants.
        Assert.Equal(34, everyRow.Count);

        // Not a single row has the right to count as correct.
        Assert.Equal(0, everyRow.Count(row => row.Correct));

        // And for each row the reason is precisely an execution failure.
        Assert.Equal(
            34,
            everyRow.Count(row => string.Equals(
                row.Reason,
                ExecutionFailedReason,
                StringComparison.Ordinal)));

        Assert.False(
            _panel.Cancelled.Success,
            "Прогон, в котором ни одно обращение к памяти не состоялось, не " +
            "имеет права отчитаться успехом.");
    }
}
