// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using ProjectWikiDomain;

/// <summary>
/// The behaviour of the product under check: the acceptance door of a trained model must
/// refuse when a metric is not measured, and must do so BEFORE the comparison with the
/// threshold.
///
/// Why this is not nitpicking. In C# any comparison with "not a number" is false, so
/// the check "refuse if the metric is below the threshold" silently answers
/// "the threshold is passed" on an unmeasured number and lets an unfit trained model into
/// publication. With plus infinity the trouble is mirrored: it is greater than any
/// threshold, so the positive form of the check declares it a success.
///
/// Where this is most likely. In the preference margin and in the initial divergence
/// of the trained and the reference model: these are differences of log probabilities, their
/// range of values is not bounded by meaning, a zero probability gives
/// an infinity, and subtracting infinities gives a not-a-number. Accuracy by its meaning
/// must lie on the interval from zero to one, but there is no range check in this
/// domain, so this is an expectation and not a guarantee of the code.
///
/// What the check does NOT assert. The common rule rejects exactly "not a number" and both
/// infinities. A finite meaningless value, for example an accuracy of the order of
/// 1e308, stays measured and passes the threshold; this is a separate open
/// finding and not a closed case. For an average over the diagnostics this means that
/// what is closed is the overflow of the sum into infinity, which needs TWO huge
/// terms; one huge term with small others gives a finite average and
/// stays uncaught.
///
/// The boundary of the statement of these checks. What is proven here is exactly the common rule
/// of measuredness of the publication door and its decision on hostile numbers. That
/// each of the fourteen doors of the training pipelines asks this same rule
/// before the comparison with the threshold is NOT proven by a run: to reach those doors,
/// a full training run of the pipeline is needed, which is not part of this piece of
/// work. That layer is proven by the diff and the compiler.
/// </summary>
public sealed class PublicationGateMeasuredRuleRejectsNonFiniteMetricsTests
{
    // Three hostile values, exactly those because of which the threshold stays silent: "not
    // a number", plus infinity and minus infinity.
    public static TheoryData<string, double> UnmeasuredValues() => new()
    {
        { "не-число", double.NaN },
        { "плюс бесконечность", double.PositiveInfinity },
        { "минус бесконечность", double.NegativeInfinity }
    };

    // The same three values multiplied by the three fields read by the publication door:
    // the final accuracy on the training set, the final preference margin and
    // the final accuracy on the held-out sample.
    public static TheoryData<string, string, double> UnmeasuredFieldCases()
    {
        // The set of cases is assembled by enumeration so that not one field and not one
        // hostile value stays unchecked through forgetfulness.
        var cases = new TheoryData<string, string, double>();
        foreach (var field in new[]
                 {
                     "конечная точность на обучающем наборе",
                     "конечный запас предпочтения",
                     "конечная точность на отложенной выборке"
                 })
        {
            // Each field is checked with all three hostile values.
            cases.Add(field, "не-число", double.NaN);
            cases.Add(field, "плюс бесконечность", double.PositiveInfinity);
            cases.Add(field, "минус бесконечность", double.NegativeInfinity);
        }

        return cases;
    }

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public void UnmeasuredValue_IsNotAcceptedAsMeasurement(
        string caseName,
        double value)
    {
        // The common rule must call such a value unmeasured: it is on
        // this definition that all the acceptance doors of this domain stand.
        Assert.False(
            ProjectWikiDpoPublicationMetricGate.IsMeasured(value),
            $"Значение «{caseName}» не является измерением и обязано быть отвергнуто общим правилом.");

        // And the short form for the doors that read several numbers must
        // answer the same, otherwise the two definitions would diverge.
        Assert.True(
            ProjectWikiDpoPublicationMetricGate.AnyNotMeasured(0.90, value),
            $"Набор с значением «{caseName}» обязан считаться содержащим неизмеренное число.");
    }

    [Theory]
    [InlineData("порог точности", 0.75)]
    [InlineData("ноль", 0.0)]
    [InlineData("отрицательный запас предпочтения", -0.30)]
    [InlineData("очень большое, но конечное число", 1.7e308)]
    public void HonestFiniteNumber_IsAcceptedAsMeasurement(
        string caseName,
        double value)
    {
        // The reverse side of the rule: an honest finite number must pass,
        // otherwise the measuredness check would close the good runs too.
        Assert.True(
            ProjectWikiDpoPublicationMetricGate.IsMeasured(value),
            $"Значение «{caseName}» измерено и обязано проходить общее правило.");

        // And a set of such numbers contains no unmeasured ones.
        Assert.False(
            ProjectWikiDpoPublicationMetricGate.AnyNotMeasured(value, 0.90, 0.42));
    }

    [Fact]
    public void EmptySetOfNumbers_HasNothingUnmeasured()
    {
        // An empty set has nothing to recognise as unmeasured: this matters because
        // otherwise a door that has read no numbers would always refuse.
        Assert.False(ProjectWikiDpoPublicationMetricGate.AnyNotMeasured());
    }

    [Fact]
    public void NullSetOfNumbers_IsRefused_BecauseMeasurementCannotBeConfirmed()
    {
        // An empty reference is not "there is nothing to check" but "there is nothing
        // to confirm the measuredness with". For an acceptance door the default answer must be a
        // refusing one: a permitting answer would open the door exactly when
        // the check did not take place, that is, would repeat the illness against which
        // this whole rule stands.
        Assert.True(ProjectWikiDpoPublicationMetricGate.AnyNotMeasured(null));
    }

    [Theory]
    [MemberData(nameof(UnmeasuredFieldCases))]
    public void UnmeasuredPublicationMetric_IsRefusedBeforeTheThresholdComparison(
        string fieldName,
        string valueName,
        double unmeasuredValue)
    {
        // A healthy run in which exactly one number is corrupted: this way it is visible that
        // it is precisely that number that caused the refusal and not something else.
        var candidate = HealthyRun();
        candidate = fieldName switch
        {
            "конечная точность на обучающем наборе" =>
                candidate with { FinalAccuracy = unmeasuredValue },
            "конечный запас предпочтения" =>
                candidate with { FinalRewardMargin = unmeasuredValue },
            _ => candidate with { HeldOutAccuracy = unmeasuredValue }
        };

        var gate = ProjectWikiDpoPublicationMetricGate.Evaluate(candidate);

        // The refusal is mandatory: a model whose metric we do not have
        // must not be published with any threshold.
        Assert.False(
            gate.IsSuccess,
            $"Поле «{fieldName}» со значением «{valueName}» обязано закрыть дверь публикации.");

        // And the reason must be distinguishable from "did not reach the threshold": a human
        // must see that there simply is no number, otherwise he will go and improve the model
        // instead of repairing the measurement.
        Assert.Equal(
            ProjectWikiDpoPublicationMetricGate.MetricsNotMeasuredErrorCode,
            gate.ErrorCode);

        // The short answer "yes or no" must agree with the refusal code, otherwise
        // the places that assemble the decision from several conditions would diverge from
        // the places that print the reason.
        Assert.False(ProjectWikiDpoPublicationMetricGate.Allows(candidate));
    }

    [Fact]
    public void HonestRun_PassesTheGate_SoTheMeasuredCheckDoesNotCloseGoodRuns()
    {
        // An honest run: all three numbers read are measured and stand up to the threshold.
        var candidate = HealthyRun();

        var gate = ProjectWikiDpoPublicationMetricGate.Evaluate(candidate);

        // The door must open, otherwise the measuredness check would simply be
        // a ban on publication altogether.
        Assert.True(gate.IsSuccess, gate.ErrorMessage);
        Assert.True(ProjectWikiDpoPublicationMetricGate.Allows(candidate));
    }

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public void ThresholdComparisonAlone_CannotRefuseUnmeasuredRewardMargin(
        string caseName,
        double unmeasuredValue)
    {
        // This case explains why a separate check is needed at all. We take the
        // preference margin, since it is its range of values that is not bounded, and
        // look at what the comparison with the threshold does on its own.
        var candidate = HealthyRun() with { FinalRewardMargin = unmeasuredValue };

        // The former form of refusal "the metric is not greater than zero" stays silent on "not a number" and on
        // plus infinity: the comparison is false, so there is no refusal.
        var thresholdFormRefuses =
            candidate.FinalRewardMargin
                <= ProjectWikiDpoPublicationMetricGate
                    .ExclusiveFloorForFinalTrainingRewardMargin;
        var expectedThresholdFormRefuses = double.IsNegativeInfinity(unmeasuredValue);
        Assert.Equal(expectedThresholdFormRefuses, thresholdFormRefuses);

        // And the common rule closes the door in all three cases, including those where
        // the comparison with the threshold is powerless.
        Assert.False(
            ProjectWikiDpoPublicationMetricGate.Allows(candidate),
            $"Запас предпочтения «{caseName}» обязан закрывать дверь независимо от порога.");
    }

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public void AverageOfDiagnostics_InheritsUnmeasuredValueFromOneMember(
        string caseName,
        double unmeasuredValue)
    {
        // An arithmetic property on which the six doors with
        // averages rest: one unmeasured member of a group makes the whole
        // average unmeasured. This is a property of arithmetic and not a live path of the trouble: neither
        // "not a number" nor an infinity can get into the diagnostics file, because
        // the parsing goes without permission for named not-a-number literals.
        // The live path is an overflow of the sum, it is checked separately below.
        var average = new[] { 0.90, unmeasuredValue, 0.95 }.Average();

        Assert.False(
            ProjectWikiDpoPublicationMetricGate.IsMeasured(average),
            $"Среднее с членом «{caseName}» не измерено и обязано быть отвергнуто.");
    }

    [Fact]
    public void AverageOfHugeFiniteMembers_OverflowsToInfinity_AndIsRefused()
    {
        // The most plausible path of the trouble in a live run: only finite numbers get
        // into the diagnostics file, but two huge finite terms
        // overflow the sum into infinity, and the average becomes greater than any
        // threshold. It is exactly this entrance that the six doors with averages close.
        var hugeFiniteMembers = new[] { 1.7e308, 1.7e308 };
        Assert.All(
            hugeFiniteMembers,
            member => Assert.True(
                ProjectWikiDpoPublicationMetricGate.IsMeasured(member),
                "Члены группы обязаны быть конечными, иначе проверка доказывала бы другое."));

        var average = hugeFiniteMembers.Average();

        // The average of two finite numbers turned out to be infinite, and it must be
        // rejected by the common rule.
        Assert.True(double.IsPositiveInfinity(average));
        Assert.False(ProjectWikiDpoPublicationMetricGate.IsMeasured(average));
    }

    // A healthy run of preference training: all the numbers are measured and stand up to
    // the threshold. The corrupted case is obtained from it by one substitution of a field.
    private static ProjectWikiDpoMetricRunResult HealthyRun()
        => new(
            "publication-gate-measured-rule-run",
            "publication-gate-measured-rule-unit",
            "publication-gate-measured-rule-batch",
            "",
            "",
            "",
            1,
            0.01,
            "deterministic_fresh_policy",
            "copied_from_deterministic_fresh_policy",
            0,
            "",
            "",
            50,
            50,
            0.10,
            0.95,
            0.50,
            0.12,
            0.90,
            0.40,
            0,
            0,
            1,
            0,
            "",
            []);
}
