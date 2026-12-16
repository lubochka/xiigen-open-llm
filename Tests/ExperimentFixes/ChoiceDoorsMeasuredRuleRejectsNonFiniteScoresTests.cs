// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using AgentInfrastructure.Logical;
using ProjectWikiDomain;

/// <summary>
/// The product behaviour being checked: the CHOICE doors in the domain of the pages of knowledge about
/// the project must refuse when a trained number is not measured, and must
/// do this BEFORE the comparison with the threshold. This concerns three places of choice: the model
/// of grounding a flow from a prompt, the orchestration plan machine and the trainable
/// model of request routing.
///
/// Why this is not nitpicking. In this language any comparison with a "not-a-number" is false,
/// so a door of the kind "refuse if the metric is below the threshold", given an unmeasured
/// number, silently answers "the threshold is passed". With plus infinity the trouble is the mirror one:
/// it is larger than any threshold, so the positive form of the check declares it
/// a success. In request routing the trouble went furthest of all: the very choice of the best
/// route returned precisely the non-numeric route, because the displacement went by
/// the condition "strictly greater", and for a "not-a-number" it is false.
///
/// The honest boundary of these checks. Nobody has observed a non-numeric trained
/// weight. This is protection from a reachable input (the trained state comes with
/// a loaded checkpoint and goes through no check on the way),
/// not a description of a breakage that happened. The checks prove the decisions of the doors on
/// hostile numbers, not the fact of a past accident.
///
/// What these checks do NOT prove. The shared rule rejects exactly a "not-a-number" and
/// both infinities; a finite meaningless value stays measured and
/// passes the threshold, and this is a separate open finding. The door "the nearest neighbour is not
/// greater than zero" in the grounding model is not checked here at all: its number is
/// the Jaccard measure (the fraction of shared tokens among all) with explicit protections against division
/// by zero, it cannot become unmeasured, so the check of being measured
/// put there is protection for the future, not a proven repair, and
/// there is no failing check for it.
/// </summary>
public sealed class ChoiceDoorsMeasuredRuleRejectsNonFiniteScoresTests
{
    // The name of the flow on which the grounding model is trained and asked.
    private const string FlowRef = "project-wiki/orchestration-plan";

    // The prompt of the lesson and of the request: one and the same, so that the measure of closeness to the
    // trained example is certainly healthy and the refusal cannot be written off
    // to a poor match of the text.
    private const string Prompt = "построить план оркестрации страниц знаний о проекте";

    // Three hostile values, exactly the ones because of which the threshold stays silent.
    public static TheoryData<string, double> UnmeasuredValues() => new()
    {
        { "не-число", double.NaN },
        { "плюс бесконечность", double.PositiveInfinity },
        { "минус бесконечность", double.NegativeInfinity }
    };

    // ------------------------------------------------------------------
    // The neutral home of the rule and the publication-facing form of the same rule
    // ------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public void NeutralHomeRule_RejectsEveryUnmeasuredValue(string caseName, double value)
    {
        // The neutral home of the rule must name such a value unmeasured:
        // on this single definition the choice doors now stand too.
        Assert.False(
            ProjectWikiMeasuredNumberRule.IsMeasured(value),
            $"Значение «{caseName}» не является измерением и обязано быть отвергнуто правилом.");

        // The short form for doors that read several numbers must
        // answer the same, otherwise the two definitions would diverge.
        Assert.True(
            ProjectWikiMeasuredNumberRule.AnyNotMeasured(0.90, value),
            $"Набор со значением «{caseName}» обязан считаться содержащим неизмеренное число.");
    }

    [Theory]
    [InlineData("порог точности", 0.75)]
    [InlineData("ноль", 0.0)]
    [InlineData("отрицательный запас предпочтения", -0.30)]
    [InlineData("очень большое, но конечное число", 1.7e308)]
    public void HonestFiniteNumber_StaysMeasured_SoGoodRunsAreNotClosed(string caseName, double value)
    {
        // The reverse side of the rule: an honest finite number must pass,
        // otherwise the check of being measured would simply be a ban on work. This
        // check does not have to fail under any weakening; on the contrary, its
        // failure would mean that the rule closed valid runs.
        Assert.True(
            ProjectWikiMeasuredNumberRule.IsMeasured(value),
            $"Значение «{caseName}» измерено и обязано проходить правило.");
        Assert.False(ProjectWikiMeasuredNumberRule.AnyNotMeasured(value, 0.90, 0.42));
    }

    [Fact]
    public void PublicationDoor_AsksTheNeutralHome_AndKeepsNoCopyOfTheCondition()
    {
        // The publication door kept its public names, but the condition is no longer
        // written in it: one notion, two accesses, not a single copy.
        // This check fails not when the rule is weakened but when a copy of the condition
        // is returned into the publication door: then the weakened home and the unweakened
        // copy will answer differently. The weakening is what makes the copy
        // visible.
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.75, 0.0 })
        {
            Assert.Equal(
                ProjectWikiMeasuredNumberRule.IsMeasured(value),
                ProjectWikiDpoPublicationMetricGate.IsMeasured(value));
            Assert.Equal(
                ProjectWikiMeasuredNumberRule.AnyNotMeasured(value, 0.90),
                ProjectWikiDpoPublicationMetricGate.AnyNotMeasured(value, 0.90));
        }

        // A null reference: the same refusing fallback default for both names.
        Assert.Equal(
            ProjectWikiMeasuredNumberRule.AnyNotMeasured(null),
            ProjectWikiDpoPublicationMetricGate.AnyNotMeasured(null));

        // The human name of the disease is also one, and the publication door does not
        // keep it as a separate copy: otherwise the reports of the publication door and of the choice
        // doors would call one trouble by different words.
        Assert.Equal(
            ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix,
            ProjectWikiDpoPublicationMetricGate.NotMeasuredReasonSuffix);
    }

    // ------------------------------------------------------------------
    // The model of grounding a flow from a prompt: the door of the trained score
    // ------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public void UnmeasuredTrainedWeight_ClosesGrounding_BeforeTheThresholdComparison(
        string caseName,
        double unmeasuredWeight)
    {
        // Exactly one trained weight of an input feature is damaged, everything else
        // is healthy: this way it is visible that precisely it caused the refusal.
        var model = GroundingModelWithInputWeight((float)unmeasuredWeight);

        var grounding = model.TryGround(Prompt, HumanIntentContract.Empty);

        // The grounding must not take place: a score that does not exist
        // must not be trusted under any threshold.
        Assert.True(
            grounding is null,
            $"Обученный вес «{caseName}» обязан закрыть обоснование потока.");
    }

    [Fact]
    public void HonestTrainedWeight_StillGrounds_WithMeasuredConfidence()
    {
        // An honest trained weight: the door must open, otherwise the check
        // of being measured would be a ban on grounding in general.
        var model = GroundingModelWithInputWeight(2.0f);

        var grounding = model.TryGround(Prompt, HumanIntentContract.Empty);

        Assert.NotNull(grounding);
        Assert.Equal(FlowRef, grounding!.FlowRef);

        // And the confidence must be measured: a grounding with an unmeasured
        // confidence is what this whole edit repairs.
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasured(grounding.Confidence));
    }

    [Fact]
    public void TakingTheMinimumIsNotADefence_AgainstAnUnmeasuredScore()
    {
        // A property of arithmetic because of which the former confidence door was
        // powerless. This is an explanation of the cause, not the live path of the trouble: the live path
        // is checked above, through the trained weight. Therefore this check does not have to
        // fail under a weakening: it holds on to the arithmetic of the language.
        Assert.True(double.IsNaN(Math.Min(1.0, double.NaN)));

        // While with plus infinity taking the minimum silently gives exactly one,
        // that is, the largest possible confidence from an unmeasured weight.
        Assert.Equal(1.0, Math.Min(1.0, double.PositiveInfinity));
    }

    // ------------------------------------------------------------------
    // The orchestration plan machine: the door of accuracy from a foreign transfer record
    // ------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public async Task UnmeasuredImportedAccuracy_DoesNotBecomeAPassedTrainingGate(
        string caseName,
        double unmeasuredAccuracy)
    {
        var machine = new OrchestrationPlanMachine();

        var imported = await machine.ImportAsync(ExportWithAccuracy(unmeasuredAccuracy));

        // The import itself is still successful: this edit does not turn the import into
        // a refusal, it does not let an unmeasured accuracy become a passed threshold.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);

        // There must be no accepted training threshold: an accuracy that does not exist
        // proves nothing.
        Assert.True(
            machine.LastEvaluationGate is null,
            $"Точность «{caseName}» из чужой записи не имеет права стать пройденным порогом.");

        // And in the other direction the machine does not give out an unmeasured number as its own
        // accuracy: earlier it went both into the checkpoint reference and into the
        // model passport reference as "verified by evaluation".
        var exported = await machine.ExportAsync();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasured(exported.Value!.AccuracyAtExport));
    }

    [Fact]
    public async Task HonestImportedAccuracy_StillBecomesAPassedTrainingGate()
    {
        var machine = new OrchestrationPlanMachine();

        var imported = await machine.ImportAsync(ExportWithAccuracy(0.80));

        Assert.True(imported.IsSuccess, imported.ErrorMessage);

        // An honest accuracy must still be accepted, otherwise the check
        // of being measured would close a valid import.
        Assert.NotNull(machine.LastEvaluationGate);
        Assert.True(machine.LastEvaluationGate!.PassesGate);
        Assert.Equal(0.80, machine.LastEvaluationGate.Accuracy);
    }

    // ------------------------------------------------------------------
    // The trainable model of request routing: the choice, the margin and the confidence
    // ------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public void WhenNoRouteScoreIsMeasured_TheModelDefersWithItsOwnReason(
        string caseName,
        double unmeasuredScore)
    {
        // All the route scores are unmeasured. The check "all scores are zeros" does not
        // see this case: an unmeasured value is not zero.
        var model = RoutingModelWithBiases(Enumerable.Repeat(unmeasuredScore, 15).ToArray());

        var decision = model.Route(Prompt);

        // The decision must be deferred, and the route's executor must not
        // be started.
        Assert.True(
            decision.DecisionStatus == ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
            $"Оценки маршрутов «{caseName}» обязаны отложить решение, а не выбрать маршрут.");
        Assert.False(decision.CanStartTargetRunner);

        // The reason must be its own and distinguishable both from "the margin is below
        // the threshold" and from "all scores are zeros": a human must see that
        // there are no trained scores at all.
        Assert.Contains(
            "request_routing_scores_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix,
            decision.Warnings);

        // And the refusal itself must not carry an unmeasured confidence.
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasured(decision.Confidence));
        _ = caseName;
    }

    [Fact]
    public void AnUnmeasuredScore_MustNotWinTheSelection()
    {
        // The most important place. The non-number stands on route zero, the other
        // scores are healthy and give a lawful margin between the best two. The former
        // choice returned precisely route zero: the displacement went by the condition
        // "strictly greater", and for a "not-a-number" it is false. The margin door let this trouble
        // through lawfully, because in a descending sort a "not-a-number"
        // goes to the end and the top two values are finite.
        var model = RoutingModelWithBiases([double.NaN, 0.5, 0.1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

        var decision = model.Route(Prompt);

        // The choice must take place by the best MEASURED score: this is the second
        // route, not route zero.
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.Selected, decision.DecisionStatus);
        Assert.Equal(ProjectWikiRequestRouteKind.NegativeDpoTraining, decision.RouteKind);

        // And the confidence of the chosen route must be measured: earlier
        // a "not-a-number" went out here, because clamping a "not-a-number"
        // to an interval is again a "not-a-number".
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasured(decision.Confidence));
        Assert.True(decision.Confidence >= ProjectWikiRequestRoutingTrainableModel.MinimumSelectionConfidence);
    }

    [Fact]
    public void UnmeasuredMargin_ClosesTheRoute_EvenWhenAMeasuredScoreExists()
    {
        // Plus infinity on route zero. It no longer takes part in the choice,
        // so there is a best measured route, but in the computation of
        // the margin the infinity remains and gives an infinite margin. Earlier this
        // was a choice with a confidence of 0.99 on a route whose score does not exist.
        var model = RoutingModelWithBiases([double.PositiveInfinity, 0.5, 0.1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

        var decision = model.Route(Prompt);

        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, decision.DecisionStatus);
        Assert.False(decision.CanStartTargetRunner);

        // The reason must name precisely the unmeasured margin, not "the margin is below
        // the threshold": the first trouble is cured by repairing the trained state, the second
        // by improving the model.
        Assert.Contains(
            "request_routing_margin_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix,
            decision.Warnings);
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasured(decision.Confidence));
    }

    [Fact]
    public void HonestRouteScores_StillSelectARoute_WithMeasuredConfidence()
    {
        // Healthy scores: the choice must take place, otherwise the check
        // of being measured would close routing in general.
        var model = RoutingModelWithBiases([0.1, 0.5, 0.05, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

        var decision = model.Route(Prompt);

        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.Selected, decision.DecisionStatus);
        Assert.Equal(ProjectWikiRequestRouteKind.NegativeDpoTraining, decision.RouteKind);
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasured(decision.Confidence));
    }

    [Theory]
    [MemberData(nameof(UnmeasuredValues))]
    public void ADeferredDecision_NeverCarriesAnUnmeasuredConfidence(
        string caseName,
        double unmeasuredMargin)
    {
        // The public assembly of a deferred decision accepts the margin as an argument,
        // so an unmeasured number can reach it. Even a refusal must not
        // carry a confidence that cannot be compared with any
        // threshold.
        var decision = ProjectWikiRequestRoutingTrainableModel.BuildLowConfidenceDecision(
            "Request routing deferred for second pass in a measured-rule check.",
            ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
            gateEvidence: null,
            topTwoMargin: unmeasuredMargin);

        Assert.True(
            ProjectWikiMeasuredNumberRule.IsMeasured(decision.Confidence),
            $"Отказ с запасом «{caseName}» обязан нести измеренную уверенность.");
        Assert.Equal(0.0, decision.Confidence);

        // While the observed margin itself is kept in the decision as is: it matters to the reader
        // to see what exactly came, and this is not compared with a threshold.
        Assert.False(ProjectWikiMeasuredNumberRule.IsMeasured(decision.TopTwoMargin));
    }

    [Fact]
    public void AHonestSmallMargin_KeepsItsPreviousLowConfidenceValue()
    {
        // An honest small margin must give exactly the former value of low
        // confidence: half of the margin threshold gives half of the ceiling of low
        // confidence. This shows that the check of being measured did not rewrite
        // the formula and did not shift the thresholds.
        var decision = ProjectWikiRequestRoutingTrainableModel.BuildLowConfidenceDecision(
            "Request routing deferred for second pass in a measured-rule check.",
            ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
            gateEvidence: null,
            topTwoMargin: ProjectWikiRequestRoutingTrainableModel.MinimumTopTwoMargin / 2.0);

        Assert.Equal(0.245, decision.Confidence, 6);
    }

    // ------------------------------------------------------------------
    // Assembling the states under test
    // ------------------------------------------------------------------

    // A grounding model with one trained example and exactly one given
    // weight of an input feature: everything else in the trained state is healthy.
    private static PromptFlowGroundingModel GroundingModelWithInputWeight(float inputWeight)
    {
        var pair = Mode1Pair();
        var model = new PromptFlowGroundingModel();

        // Ordinary training: this is how a healthy example appears in the example store,
        // by which the measure of closeness is certainly positive.
        model.Train(pair);

        // Then exactly the trained weight is substituted: this is the path by which
        // an unmeasured number can really come into this model, together with
        // a loaded checkpoint.
        model.ImportState(
            [pair],
            new Dictionary<string, OrchestrationFlowGroundingWeights>(StringComparer.Ordinal)
            {
                [FlowRef] = WeightsWithInputWeight(inputWeight)
            });
        return model;
    }

    // A trained pair of the first mode: only such pairs does the grounding model
    // accept.
    private static OrchestrationTrainingPair Mode1Pair()
        => new(
            "choice-doors-measured-rule-pair",
            PairMode.Mode1LearnedFlowGrounding,
            Prompt,
            new OrchestrationPlanChosen(
                FlowRef,
                "План оркестрации страниц знаний о проекте",
                "docs/plans/choice-doors-measured-rule.md",
                "Шаг 1. Собрать замысел. Шаг 2. Проверить порог."),
            "Отвергнутый ответ без плана.",
            GenerationRouteMode.LearnedFlowGrounding,
            BoundarySource.Classifier,
            true,
            IntentKind.KnownFlowPlanning,
            FlowRef,
            "choice-doors-measured-rule-bundle",
            false);

    // Trained weights in which exactly one weight of an input feature is given:
    // the word "план" (plan) is in the prompt, so the score as a whole equals this weight.
    private static OrchestrationFlowGroundingWeights WeightsWithInputWeight(float inputWeight)
        => new(
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase) { ["план"] = inputWeight },
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase) { ["classification"] = 1.0f },
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase) { ["learned-flow-plan"] = 1.0f },
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase) { ["Gate B"] = 1.0f },
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase) { ["project-wiki"] = 1.0f });

    // A transfer record of a foreign trained machine with a given accuracy. The references
    // point to a passed evaluation, otherwise the refusal would come for a different
    // reason and the check would prove the wrong thing.
    private static LearningMachineExport ExportWithAccuracy(double accuracyAtExport)
        => new(
            OrchestrationPlanMachine.MachineId,
            OrchestrationPlanMachine.DomainTag,
            "1.0.0",
            $"{OrchestrationPlanMachine.MachineId}/1.0.0/eval/choice-doors-measured-rule/checkpoint",
            $"{OrchestrationPlanMachine.MachineId}/1.0.0/eval/choice-doors-measured-rule/manifest.json",
            accuracyAtExport,
            DateTimeOffset.UtcNow);

    // A trainable routing model with given route scores and with an already
    // passed held-out evaluation: without it the decision would refuse for a different
    // reason. The token weights are empty, so the route scores equal exactly
    // the given numbers.
    private static ProjectWikiRequestRoutingTrainableModel RoutingModelWithBiases(double[] routeScores)
        => ProjectWikiRequestRoutingTrainableModel
            .FromSnapshot(SnapshotWithBiases(routeScores))
            .WithGateEvidence(PassedGateEvidence());

    // The list of label names here is lawful, not empty, and the vector of scores has exactly its length.
    //
    // Why the helper changed. The product now rejects an empty list of labels as
    // a damaged state record, and this is right: the position of a label name in the list is
    // the very address of the learned weight of the corresponding route, so without the list
    // there is nothing to read a state with. Earlier the list was not looked at at all, and the length of the vector was silently fitted.
    //
    // What did NOT change in the process. Not a single assertion of the checks below is weakened or
    // rewritten. The scenarios give the route scores, not the set of labels: the score of the first
    // route stays first, that of the second stays second, and the choice must still take place on
    // the best measured score or refuse with its own reason.
    private static ProjectWikiRequestRoutingModelSnapshot SnapshotWithBiases(double[] routeScores)
        => new(
            "averaged-token-perceptron-v1",
            CurrentRouteLabelNames(),
            new Dictionary<string, double[]>(StringComparer.Ordinal),
            ExtendScoresToCurrentLabelCount(routeScores),
            18,
            0,
            120,
            40,
            "choice-doors-measured-rule-eval",
            0.96,
            1.0,
            0.90,
            false,
            true,
            ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy,
            ProjectWikiRequestRoutingTrainableModel.MinimumWrongAnnotationRate,
            ProjectWikiRequestRoutingTrainableModel.MinimumAverageConfidence,
            ProjectWikiRequestRoutingTrainableModel.MinimumTopTwoMargin,
            ProjectWikiRequestRoutingTrainableModel.MinimumSelectionConfidence,
            true,
            []);

    // The names of the route labels of this build, in the very order in which the product knows them.
    // They are taken from the product and not copied into the check: an own copy of the list would one day
    // diverge from the product one, and then the checks would prove behaviour on a foreign set
    // of labels. The untrained state is needed here only as a carrier of this list.
    private static string[] CurrentRouteLabelNames()
        => ProjectWikiRequestRoutingTrainableModel.Train([]).ToSnapshot().Labels;

    // Extends the scores given by the scenario to the full number of coordinates of this build.
    //
    // Why the extension is by the LAST value and not by zero. Zeros break the meaning of the scenario:
    // "not a single route score is measured" would turn into "a part is not measured and a part
    // equals zero", that is, measured scores would appear out of thin air and the refusal would come for
    // a different reason. Extending by the last value preserves exactly what the scenario
    // intended: a scenario with a tail of zeros gets more zeros, a scenario of only
    // unmeasured values stays entirely unmeasured.
    private static double[] ExtendScoresToCurrentLabelCount(double[] routeScores)
    {
        var labelCount = CurrentRouteLabelNames().Length;

        // An empty scenario cannot be extended with anything: such a vector is given to the product as is, and
        // the refusal over the length is named by the product itself, not by this helper.
        if (routeScores.Length == 0 || routeScores.Length >= labelCount)
            return routeScores;

        // The given scores move to their own positions.
        var extended = new double[labelCount];
        Array.Copy(routeScores, extended, routeScores.Length);

        // The remaining coordinates continue the last value of the scenario.
        for (var index = routeScores.Length; index < labelCount; index++)
            extended[index] = routeScores[^1];

        return extended;
    }

    // A passed held-out evaluation: all three of its numbers hold their thresholds,
    // so the evaluation door lets the decision through, and exactly what
    // is claimed is checked.
    private static ProjectWikiRequestRoutingGateEvidence PassedGateEvidence()
        => new(
            "choice-doors-measured-rule-eval",
            120,
            40,
            0.96,
            1.0,
            0.90,
            false,
            true,
            true,
            ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy,
            ProjectWikiRequestRoutingTrainableModel.MinimumWrongAnnotationRate,
            ProjectWikiRequestRoutingTrainableModel.MinimumAverageConfidence,
            ProjectWikiRequestRoutingTrainableModel.MinimumTopTwoMargin,
            ProjectWikiRequestRoutingTrainableModel.MinimumSelectionConfidence,
            []);
}
