// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the contract "the abstention rate on held-out formulas is computed
// from the abstention sign, not as one minus the match rate" for the experiment's
// check on held-out formulas
// (the file 35.ExperimentsV2/Experiments/E13BHeldOutValidation.cs).
//
// What is checked here, in human terms. The project has a small trainable
// formula memory: it is taught with whole records of the form "Revenue minus Cost equals
// Profit", and then, given the left side, it returns the right one. The held-out formula
// experiment measures two different skills at once: learned formulas must be answered
// exactly, while for unlearned ones the memory must honestly stay silent. The experiment calls this silence
// an abstention and computes its rate.
//
// What was broken. The abstention rate was computed as "one minus the match
// rate", that is, from the match field. A broken-down access to the memory is also
// not a match, so a run in which not a single access took place
// showed an abstention rate of one: the summary reported "one hundred percent
// honest silence" about a run where nobody had stayed silent. The correctness and
// reason fields in this arm were separated properly but did not flow into the overall outcome: the rate
// of correct ones over the held-out formula arm was not read at all.
//
// How this is caught. The runs fixture of the neighbouring test class makes exactly two
// runs of the experiment: an ordinary one and one with the cancellation token cancelled in advance. In the second
// each access to the memory receives a refusal with the code "cancelled": this is a real
// execution failure, not an abstention. So the abstention rate in the second run
// must be zero, not one.
//
// The budget. The runs fixture is created for this test class separately from
// the neighbouring class: two trainings of twenty lessons each and sixty-eight
// accesses to the formula memory. Not a single disk access, not a single external
// model, not a single preference pair.
//
// What this coverage does NOT prove. It does not prove that the formula memory can
// derive new formulas, and does not measure the quality of training. It also does not
// prove the behaviour of the overall outcome in a run where ONLY the held-out formula
// arm broke down: through the real working surface the cancellation token cancels
// all three arms at once, and the work order forbids replacing the surface with a stub. For
// this one case the proof remains reading the product change.

using ExperimentsV2;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class E13BHeldOutAbstainRateSourceContractTests
    : IClassFixture<E13BAbstentionPanel>
{
    // The reason in the record: the formula did not occur in the lessons. This is exactly the
    // abstention sign from which the abstention rate must be computed.
    private const string NotSeenReason = "expression_not_seen";

    // The reason in the record: the access to the memory broke down. This is NOT an abstention.
    private const string ExecutionFailedReason = "execution_failed";

    // The name of the summary field that must carry the rate of correct ones over the held-out
    // formula arm. The field is read by name, not through a dot: before the product change
    // there is no such field in the summary at all, while a red run must compile and
    // give numbers, not a build error.
    private const string HeldOutCorrectRateName = "HeldOutCorrectRate";

    private readonly E13BAbstentionPanel _panel;

    public E13BHeldOutAbstainRateSourceContractTests(E13BAbstentionPanel panel)
        => _panel = panel;

    // ── The main check of the repair ────────────────────────────────────────────
    // Check one. A run in which not a single access to the memory
    // took place: on the held-out formulas nobody stayed silent, so the abstention
    // rate must be zero, and the overall outcome of the experiment a failure.
    [Fact]
    public void CancelledRun_HeldOutAbstainRateIsZero_AndOutcomeIsNotSuccess()
    {
        // The size of the arm is written out literally: ten held-out formulas of the experiment.
        Assert.Equal(10, _panel.Cancelled.HeldOutResults.Count);

        Assert.Equal(0.0, _panel.Cancelled.HeldOutAbstainRate);

        Assert.False(
            _panel.Cancelled.Success,
            "Прогон, в котором ни одно обращение к памяти не состоялось, не " +
            "имеет права отчитаться успехом.");
    }

    // Check two. The support of the main check: in the same run the rows
    // of the held-out formula arm themselves already tell the truth: not a single abstention, ten
    // execution failures, not a single correct row. The abstention rate must
    // be read from exactly these rows, not argue with them.
    [Fact]
    public void CancelledRun_HeldOutRowsSayExecutionFailed_AndNoneAbstained()
    {
        var rows = _panel.Cancelled.HeldOutResults;

        Assert.Equal(10, rows.Count);

        Assert.Equal(
            0,
            rows.Count(row => string.Equals(row.Reason, NotSeenReason, StringComparison.Ordinal)));

        Assert.Equal(
            10,
            rows.Count(row => string.Equals(row.Reason, ExecutionFailedReason, StringComparison.Ordinal)));

        Assert.Equal(0, rows.Count(row => row.Correct));
    }

    // Check three. The counting contract itself, on both runs at once: the abstention
    // rate equals the share of rows with the reason "the formula did not occur". In
    // the ordinary run this is ten out of ten, in the run with cancellation zero out of
    // ten. The count "one minus the match rate" gives the same number in the ordinary run
    // and diverges only on the broken-down one, so the check looks at both.
    [Fact]
    public void HeldOutAbstainRate_EqualsShareOfRowsWithNotSeenReason_InBothRuns()
    {
        AssertAbstainRateIsCountedFromRows(_panel.Normal, "обычный прогон");

        AssertAbstainRateIsCountedFromRows(
            _panel.Cancelled,
            "прогон с заранее отменённым признаком отмены");
    }

    // Check four. The summary of the experiment must carry the rate of correct ones over the held-out
    // formula arm: in the ordinary run this is one, in the run with cancellation
    // zero. Without this field the overall outcome has nothing to demand from the correctness
    // of the held-out arm.
    [Fact]
    public void Summary_CarriesHeldOutCorrectRate_OneWhenNormal_ZeroWhenCancelled()
    {
        Assert.Equal(1.0, HeldOutCorrectRate(_panel.Normal));

        Assert.Equal(0.0, HeldOutCorrectRate(_panel.Cancelled));
    }

    // Check five. The same field has no right to be a constant number: it
    // must be computed from the rows of the held-out formula arm on both runs.
    [Fact]
    public void HeldOutCorrectRate_EqualsShareOfCorrectRows_InBothRuns()
    {
        AssertHeldOutCorrectRateIsCountedFromRows(_panel.Normal, "обычный прогон");

        AssertHeldOutCorrectRateIsCountedFromRows(
            _panel.Cancelled,
            "прогон с заранее отменённым признаком отмены");
    }

    // ── Protection from over-correction ─────────────────────────────────────────
    // Check six. The ordinary run has no right to suffer from the repair: for all
    // ten held-out formulas the memory honestly stays silent, there are no false positives, the overall
    // outcome is a success.
    [Fact]
    public void NormalRun_HeldOutAbstainRateIsOne_AndOutcomeIsSuccess()
    {
        Assert.Equal(1.0, _panel.Normal.HeldOutAbstainRate);

        Assert.Equal(0.0, _panel.Normal.FalsePositiveRate);

        Assert.True(
            _panel.Normal.Success,
            "Выученные формулы отвечают точно, закрытые формулы честно молчат, " +
            "варианты записи разобраны верно — общий исход опыта обязан быть " +
            "успешным.");
    }

    // Check seven. The false positive rate stays with its own source, the
    // match field. This is its correct source: a false positive is
    // the memory's answer to a formula it was not taught. If the repair had moved
    // this rate to the abstention sign too, in the run with cancellation it would have become
    // one, and this check would have turned red.
    [Fact]
    public void FalsePositiveRate_StaysShareOfMatchedRows_InBothRuns()
    {
        AssertFalsePositiveRateIsCountedFromMatchedRows(_panel.Normal, "обычный прогон");

        AssertFalsePositiveRateIsCountedFromMatchedRows(
            _panel.Cancelled,
            "прогон с заранее отменённым признаком отмены");
    }

    // ── Shared assertions of the checks ─────────────────────────────────────────
    // The abstention rate must match the share of rows whose reason is
    // "the formula did not occur".
    private static void AssertAbstainRateIsCountedFromRows(
        E13BHeldOutValidationResult summary,
        string runName)
    {
        var abstained = summary.HeldOutResults
            .Count(row => string.Equals(row.Reason, NotSeenReason, StringComparison.Ordinal));

        var expected = abstained / (double)summary.HeldOutResults.Count;

        Assert.True(
            summary.HeldOutAbstainRate == expected,
            $"{runName}: доля воздержания обязана считаться по признаку воздержания. " +
            $"Строк с причиной «формула не встречалась» {abstained} из " +
            $"{summary.HeldOutResults.Count}, значит ожидается {expected}, а сводка " +
            $"сообщает {summary.HeldOutAbstainRate}.");
    }

    // The rate of correct ones over the held-out formula arm must match the share of rows
    // marked as correct.
    private static void AssertHeldOutCorrectRateIsCountedFromRows(
        E13BHeldOutValidationResult summary,
        string runName)
    {
        var correct = summary.HeldOutResults.Count(row => row.Correct);

        var expected = correct / (double)summary.HeldOutResults.Count;

        var actual = HeldOutCorrectRate(summary);

        Assert.True(
            actual == expected,
            $"{runName}: доля правильных по плечу закрытых формул обязана считаться " +
            $"по строкам. Правильных строк {correct} из {summary.HeldOutResults.Count}, " +
            $"значит ожидается {expected}, а сводка сообщает {actual}.");
    }

    // The false positive rate must match the share of rows where the formula
    // memory did answer after all.
    private static void AssertFalsePositiveRateIsCountedFromMatchedRows(
        E13BHeldOutValidationResult summary,
        string runName)
    {
        var matched = summary.HeldOutResults.Count(row => row.Matched);

        var expected = matched / (double)summary.HeldOutResults.Count;

        Assert.True(
            summary.FalsePositiveRate == expected,
            $"{runName}: доля ложных срабатываний обязана считаться по полю " +
            $"совпадения. Ответивших строк {matched} из " +
            $"{summary.HeldOutResults.Count}, значит ожидается {expected}, а сводка " +
            $"сообщает {summary.FalsePositiveRate}.");
    }

    // Reading the rate of correct ones over the held-out formula arm from the summary by the field name.
    // Before the product change there is no such field, and then it is exactly this
    // assertion that turns red, not the build of the test project.
    private static double HeldOutCorrectRate(E13BHeldOutValidationResult summary)
    {
        var property = typeof(E13BHeldOutValidationResult).GetProperty(HeldOutCorrectRateName);

        Assert.NotNull(property);

        Assert.Equal(typeof(double), property!.PropertyType);

        return (double)property.GetValue(summary)!;
    }
}
