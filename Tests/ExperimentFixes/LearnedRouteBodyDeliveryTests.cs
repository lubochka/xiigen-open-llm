// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using ProjectWikiDomain;

// What is checked here, in human terms.
//
// This is the named acceptance of the transfer "the chosen route is given its own learned plan"
// (row R02 of the transfer register, fix code FIX-IM; the card is file 48 "identity of the learned
// route and the plan body" in the folder of fixes from the experiments). The mechanism is already accepted in the product and
// is not changed here by a single character: the second search of the body is limited to the already chosen route
// (42.ProjectWikiDomain/PromptFlowGroundingModel.cs, the method FindLearnedPair, lines 154–169).
//
// What was missing. The five former checks of the identity of the route and the body stand at the level of the model itself:
// they call the search directly and look at the identifier of the found pair and at its plan field. They do not read
// the whole text given to the user and its heading at all. And in printing the heading and the body
// are taken from TWO DIFFERENT sources in neighbouring lines of one method
// (42.ProjectWikiDomain/TrainedRouteComposerUnit.cs, the method RenderLearnedFlowPlan: line 19 prints
// the route from grounding.FlowRef, line 34 prints the body from learned.Chosen). So the right
// heading can stand above someone else's body, and a check of the heading alone will not see this.
//
// So the acceptance goes through the actual recipient, the product method of giving out a plan
// (42.ProjectWikiDomain/OrchestrationPlanMachine.cs, the method GeneratePlanAsync, lines 66–138), and
// on a RESTORED state: training, exporting a checkpoint, loading into a clean machine
// (the method ImportCheckpoint, lines 383–418), and only then a query.
//
// Which numbers are confirmed by observation and which are calculated.
// Confirmed by a reference to the source: the recipient admits a learned route with a confidence no lower than
// 0.75 (OrchestrationPlanMachine.cs, line 107). This is NOT the same threshold as the model's own
// threshold of 0.50 (PromptFlowGroundingModel.cs, line 142), and not the evaluation accuracy threshold of 0.75
// (OrchestrationPlanMachine.cs, line 17): three different numbers in three different places.
// Confirmed by a run of these checks: the chosen route is the long one, and the printed confidence
// equals one (this is read in the comparison of the whole text below).
// Calculated as a hypothesis, NOT measured separately by a run: the intermediate weight scores
// (the long route has four matching words, the short one three). These values do not go out,
// and not a single assertion here relies on them.
//
// The limit of the three substitutions is mandatory reading, otherwise the acceptance will be overrated.
// The three corrupted states below prove EXACTLY ONE thing: the acceptance contract sees a substituted body and
// turns red on it, that is, the check is sensitive. They do NOT prove that the product is protected from
// such a state, and this change does not cure that: the filter is narrow, it selects pairs by the chosen
// route, and if the memory holds a pair of the route LAB-A whose body has the text of another
// route written in it, the search will return it legitimately. Whether the product rejects a corrupted checkpoint with
// mismatching fields is not checked and is not cured by this change; the transfer card
// says this directly too. Below this is also recorded as an assertion, so that the limit is visible and not hidden.
//
// The two training lessons are taken word for word from the published state of the experiment on the identity of the route and the body
// (docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/A/states.json,
// the record phase="after-lessons", section flow_grounding_knn). There are no new training data here, and
// the numbers of that experiment (the accuracy of the second arm three out of three, the state of 3801 bytes) were NOT measured again.
public sealed class LearnedRouteBodyDeliveryTests
{
    // The short route: its lesson is a short plan about giving out a receipt.
    private const string ShortRouteId = "LAB-B";

    // The long route: its lesson is a plan about checking the approval before writing the ledger.
    private const string LongRouteId = "LAB-A";

    // The first query of the experiment: it is exactly on it that the route and the body diverged before the change.
    private const string ApprovalQuery = "validate payment approval ledger";

    // The query of the short lesson; it is also the lesson's own query text.
    private const string ReleaseQuery = "validate payment ledger release";

    // The names of the lessons: the body in the printout is recognised by them too.
    private const string ShortTitle = "Receipt plan";
    private const string LongTitle = "Approval ledger plan";

    // The plan bodies are literal string constants. The expected value is NOWHERE taken from
    // the product's serializer or from the same object that is being checked: otherwise this would be
    // a comparison of a copy with itself.
    private const string ShortPlanText =
        "Validate payment, persist the ledger, then release the receipt.";

    private const string LongPlanText =
        "Validate approval before writing the ledger; preserve the approval record.";

    // The old body of THE SAME long route: the first half of the right body without the second. The substitution
    // is deliberately chosen to be the most dangerous: it repeats the whole first phrase, so a check "the text
    // contains such a substring" or "starts with it" would have LET IT THROUGH. Only a word-for-word
    // comparison of the whole body rejects it, and this is exactly the named gap of the acceptance.
    private const string StaleBodyOfTheLongRoute =
        "Validate approval before writing the ledger.";

    // The name of a route under which the neighbour memory has not a single lesson.
    private const string RouteWithoutLesson = "LAB-MISSING";

    // The whole text that the recipient must give out on the genuine restored state.
    // Assembled here by hand, line by line, and not taken from the product. The line separator is the same
    // platform line break with which the printing joins; the confidence number is written as
    // the literal "one" in the product's printed notation so that the check does not depend on the local
    // settings of the decimal separator, not in order to take the value from the product.
    private static string ExpectedDeliveredPlanText => string.Join(Environment.NewLine, [
        "LEARNED_FLOW_GROUNDING_PLAN",
        "flow_ref=" + LongRouteId,
        "confidence=" + 1.0.ToString("0.000"),
        "intent=" + IntentKind.ImplementationExecutionRequest,
        "prompt=" + ApprovalQuery,
        "title=" + LongTitle,
        "mode=learned_flow_grounding",
        "FLOW_REF=" + LongRouteId,
        "TITLE=" + LongTitle,
        LongPlanText
    ]);

    // Exactly the last three lines of the previous text: the heading of the body and the body itself. Needed separately
    // in order to say "the body is given in full and belongs to the same pair as the heading".
    private static string ExpectedDeliveredBody => string.Join(Environment.NewLine, [
        "FLOW_REF=" + LongRouteId,
        "TITLE=" + LongTitle,
        LongPlanText
    ]);

    // The whole text of the generalized answer that the recipient must give out when the chosen route
    // has no lesson. There cannot be a single line of someone else's body in it: the generalized memory is empty here,
    // so the printing adds neither a reference to a lesson number nor a plan body.
    private static string ExpectedFallbackPlanText => string.Join(Environment.NewLine, [
        "ORCHESTRATION_PLAN",
        "intent=" + IntentKind.ImplementationExecutionRequest,
        "prompt=" + ApprovalQuery,
        "mode=generalized_non_lookup"
    ]);

    // The acceptance contract is gathered in ONE place: it is precisely this method that must turn red on each of the three
    // wrong outputs, and it is precisely its sensitivity that the three checks at the end of the file prove.
    private static void AssertDeliveredPlanIsTheLongRoutesOwnPlan(OrchestrationGenerationResult delivered)
    {
        // The route of the output is the learned one, not the generalized fallback.
        Assert.Equal(GenerationRouteMode.LearnedFlowGrounding, delivered.RouteMode);

        // The chosen route is named, and it is the long route.
        Assert.NotNull(delivered.FlowGrounding);
        Assert.Equal(LongRouteId, delivered.FlowGrounding!.FlowRef);

        // The whole text given out is compared word for word: the heading and the body in one comparison, so
        // the right heading above someone else's body cannot pass.
        Assert.Equal(ExpectedDeliveredPlanText, delivered.PlanText);
    }

    // THE FIRST ASSERTION. The positive case goes on the GENUINE historical state, separately
    // from all the corrupted ones: a query whose route is chosen by training receives through the recipient
    // the heading of its own route and the full word-for-word text of the body of its own pair.
    [Fact]
    public async Task RestoredHistoricalState_DeliversItsOwnRouteHeadingAndItsOwnWholeBody()
    {
        var restored = await RestoredFromHistoricalStateAsync();
        var result = await restored.GeneratePlanAsync(ApprovalQuery);

        // The output took place without a refusal.
        Assert.True(result.IsSuccess);

        // The whole acceptance contract.
        AssertDeliveredPlanIsTheLongRoutesOwnPlan(result.Value!);

        // The body is given in full and stands last: this is the same comparison but named separately so that
        // the report shows that it was precisely the full body that was checked, not its beginning.
        Assert.EndsWith(ExpectedDeliveredBody, result.Value!.PlanText, StringComparison.Ordinal);

        // There is not a single letter of someone else's body in the answer.
        Assert.DoesNotContain(ShortPlanText, result.Value.PlanText, StringComparison.Ordinal);
        Assert.DoesNotContain(ShortTitle, result.Value.PlanText, StringComparison.Ordinal);
    }

    // THE FIRST ASSERTION, the second half: the route, the pair identifier and the body belong to ONE
    // pair. The owner of the body is found in the restored memory by the literal constant of the body, and its
    // number and route are compared with literal constants too. The expected value is not
    // taken from the product here: only the identification of the owner is done by the constant.
    [Fact]
    public async Task RestoredHistoricalState_HeadingPairIdAndBodyAreOneAndTheSamePair()
    {
        var restored = await RestoredFromHistoricalStateAsync();

        // In the restored memory exactly one pair carries this body, otherwise the identification would be
        // ambiguous and the check would fail here.
        var owner = restored.ExportCheckpoint().FlowGroundingKnn
            .Single(pair => string.Equals(pair.Chosen.PlanText, LongPlanText, StringComparison.Ordinal));

        // Its number and its route are the very ones that the experiment named.
        Assert.Equal("10-a", owner.PairId);
        Assert.Equal(LongRouteId, owner.FlowRef);
        Assert.Equal(LongRouteId, owner.Chosen.FlowRef);
        Assert.Equal(LongTitle, owner.Chosen.Title);

        // And exactly this body under exactly this heading reaches the recipient.
        var result = await restored.GeneratePlanAsync(ApprovalQuery);
        Assert.True(result.IsSuccess);
        Assert.Contains("flow_ref=" + LongRouteId, result.Value!.PlanText, StringComparison.Ordinal);
        Assert.EndsWith(ExpectedDeliveredBody, result.Value.PlanText, StringComparison.Ordinal);
    }

    // THE SECOND ASSERTION, the first half. An absent route: the trained weights name a route
    // under which the neighbour memory has no lesson. Through the recipient this must give a generalized answer
    // without someone else's pair, not someone else's pair under a foreign heading.
    [Fact]
    public async Task MissingRouteAfterRestore_DeliversNoOtherRoutesPairThroughTheReceiver()
    {
        var restored = await RestoredWithLearnedWeightsRenamedToAsync(RouteWithoutLesson);
        var result = await restored.GeneratePlanAsync(ApprovalQuery);

        Assert.True(result.IsSuccess);
        AssertFallbackCarriesNoOtherRoutesPair(result.Value!);
    }

    // THE SECOND ASSERTION, the second half. An empty route is a name that not a single
    // lesson bears, not a wildcard: there cannot be a quiet widening of the search back to the global one.
    [Fact]
    public async Task EmptyRouteAfterRestore_DeliversNoOtherRoutesPairThroughTheReceiver()
    {
        var restored = await RestoredWithLearnedWeightsRenamedToAsync(string.Empty);
        var result = await restored.GeneratePlanAsync(ApprovalQuery);

        Assert.True(result.IsSuccess);
        AssertFallbackCarriesNoOtherRoutesPair(result.Value!);
    }

    // THE THIRD ASSERTION, the first substitution: the right route identifier with an EMPTY body.
    // It proves the sensitivity of the acceptance contract and nothing more.
    [Fact]
    public async Task EmptyBodyUnderItsOwnHeading_MakesTheAcceptanceCheckRed()
    {
        var delivered = await DeliverWithSubstitutedLongRouteBodyAsync(string.Empty);

        // The heading stayed its own: the error is exactly in the body, and this is the main condition of the substitution.
        Assert.Equal(LongRouteId, delivered.FlowGrounding!.FlowRef);
        Assert.Contains("flow_ref=" + LongRouteId, delivered.PlanText, StringComparison.Ordinal);

        // The acceptance contract must turn red.
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(
            () => AssertDeliveredPlanIsTheLongRoutesOwnPlan(delivered));
    }

    // THE THIRD ASSERTION, the second substitution: the right route identifier with the body of ANOTHER
    // route. This is exactly the trouble for which the transfer was made, but here it is introduced into
    // the state by hand, so it proves only the sensitivity of the check.
    [Fact]
    public async Task AnotherRoutesBodyUnderItsOwnHeading_MakesTheAcceptanceCheckRed()
    {
        var delivered = await DeliverWithSubstitutedLongRouteBodyAsync(ShortPlanText);

        Assert.Equal(LongRouteId, delivered.FlowGrounding!.FlowRef);
        Assert.Contains("flow_ref=" + LongRouteId, delivered.PlanText, StringComparison.Ordinal);

        Assert.ThrowsAny<Xunit.Sdk.XunitException>(
            () => AssertDeliveredPlanIsTheLongRoutesOwnPlan(delivered));

        // A NAMED LIMIT, not a desired behaviour. The narrow filter selects pairs by the chosen
        // route, so a pair of the route LAB-A with someone else's body is returned LEGITIMATELY, and the foreign text
        // reaches the answer. Whether the product rejects such a corrupted restored state is
        // not checked and is not cured by this change; the decision about a separate check of the integrity
        // of the state is made by the owner. The assertion stands here so that the limit is visible.
        Assert.Contains(ShortPlanText, delivered.PlanText, StringComparison.Ordinal);
    }

    // THE THIRD ASSERTION, the third substitution: the right route identifier with the OLD body of the same
    // route. The old body repeats the whole first phrase of the right one, so a check by
    // a substring or by the beginning of the text would have let it through; it turns red only because
    // the whole body is compared word for word.
    [Fact]
    public async Task StaleBodyOfTheSameRouteUnderItsOwnHeading_MakesTheAcceptanceCheckRed()
    {
        var delivered = await DeliverWithSubstitutedLongRouteBodyAsync(StaleBodyOfTheLongRoute);

        Assert.Equal(LongRouteId, delivered.FlowGrounding!.FlowRef);
        Assert.Contains("flow_ref=" + LongRouteId, delivered.PlanText, StringComparison.Ordinal);

        Assert.ThrowsAny<Xunit.Sdk.XunitException>(
            () => AssertDeliveredPlanIsTheLongRoutesOwnPlan(delivered));

        // The proof that a weak check would have passed here: the common first phrase is in the text,
        // while the right body in full is not. So the comparison of the whole body is mandatory.
        Assert.Contains("Validate approval before writing the ledger", delivered.PlanText, StringComparison.Ordinal);
        Assert.DoesNotContain(LongPlanText, delivered.PlanText, StringComparison.Ordinal);
    }

    // The common part of the second assertion: the generalized answer carries neither someone else's body nor someone
    // else's body heading, and it is compared in full, character for character.
    private static void AssertFallbackCarriesNoOtherRoutesPair(OrchestrationGenerationResult delivered)
    {
        // The output went onto the generalized road: the answer has no learned route.
        Assert.Equal(GenerationRouteMode.Mode2Generalization, delivered.RouteMode);
        Assert.Null(delivered.FlowGrounding);

        // The whole text of the answer is the former generalized form, without a single extra line.
        Assert.Equal(ExpectedFallbackPlanText, delivered.PlanText);

        // The answer has neither a body heading, nor a reference to a lesson number, nor either of the two bodies.
        Assert.DoesNotContain("FLOW_REF=", delivered.PlanText, StringComparison.Ordinal);
        Assert.DoesNotContain("style_source=", delivered.PlanText, StringComparison.Ordinal);
        Assert.DoesNotContain(ShortPlanText, delivered.PlanText, StringComparison.Ordinal);
        Assert.DoesNotContain(LongPlanText, delivered.PlanText, StringComparison.Ordinal);

        // And there is no warning about a fallback: the flow scope is not named in the query.
        Assert.Empty(delivered.Warnings);
    }

    // Training on the genuine lessons and exporting a checkpoint. The trained memory is created exactly
    // once per call and from the same two historical lessons; there are no new training data here.
    private static async Task<OrchestrationPlanMachineCheckpoint> TrainedCheckpointAsync()
    {
        var trainer = new OrchestrationPlanMachine();
        var trained = await trainer.TrainOrchestrationBatchAsync(
            new OrchestrationTrainingBatch("fix-im-identity-delivery", LearnedPairs()));

        // The training passed, and both lessons are lessons that bind a query to a route.
        Assert.True(trained.IsSuccess);
        Assert.Equal(2, trained.Value!.Mode1RowsTrained);
        Assert.Equal(0, trained.Value.Mode2RowsTrained);

        return trainer.ExportCheckpoint();
    }

    // Restoring the state into a CLEAN machine. It is exactly this that "after restoring
    // the state" means: the machine that answers is not the one that was trained.
    private static async Task<OrchestrationPlanMachine> RestoredFromHistoricalStateAsync()
        => Restore(await TrainedCheckpointAsync());

    // Restoring the same state, but the trained weights name a route under which there is no lesson.
    // This is how a partially restored or thinned-out checkpoint looks: the weights know the route,
    // while the neighbour memory has nothing for it.
    private static async Task<OrchestrationPlanMachine> RestoredWithLearnedWeightsRenamedToAsync(string routeName)
    {
        var checkpoint = await TrainedCheckpointAsync();

        // The weights of the long route are taken and put under another route name; the weights themselves
        // do not change, so the choice of the route by the score stays the same.
        var renamed = checkpoint.FlowGroundingWeights
            .Where(entry => string.Equals(entry.Key, LongRouteId, StringComparison.Ordinal))
            .ToDictionary(_ => routeName, entry => entry.Value, StringComparer.Ordinal);

        // The renaming took place: otherwise it would not be the right state that is checked further on.
        Assert.Single(renamed);

        return Restore(checkpoint with
        {
            FlowGroundingWeights = renamed
        });
    }

    // Restoring a state in which ONLY the plan body of the long route's pair is substituted, and
    // giving out an answer through the recipient. The weights are not touched, so the same route is chosen, and
    // the divergence stays exactly in the body.
    private static async Task<OrchestrationGenerationResult> DeliverWithSubstitutedLongRouteBodyAsync(string body)
    {
        var checkpoint = await TrainedCheckpointAsync();

        var substituted = checkpoint.FlowGroundingKnn
            .Select(pair => string.Equals(pair.FlowRef, LongRouteId, StringComparison.Ordinal)
                ? pair with { Chosen = pair.Chosen with { PlanText = body } }
                : pair)
            .ToArray();

        // The substitution took place exactly in the pair of the long route, while the pair of the short route is not
        // touched. The substituted pair must not be identified by the text of the body: when the substitute is
        // the body of another route, both pairs carry this text, and such a guard would be false by
        // construction. So the pairs are identified by the route, and the bodies are compared separately.
        Assert.Equal(2, substituted.Length);
        var longRoutePair = Assert.Single(
            substituted,
            pair => string.Equals(pair.FlowRef, LongRouteId, StringComparison.Ordinal));
        Assert.Equal(body, longRoutePair.Chosen.PlanText);
        var shortRoutePair = Assert.Single(
            substituted,
            pair => string.Equals(pair.FlowRef, ShortRouteId, StringComparison.Ordinal));
        Assert.Equal(ShortPlanText, shortRoutePair.Chosen.PlanText);

        var restored = Restore(checkpoint with { FlowGroundingKnn = substituted });
        var result = await restored.GeneratePlanAsync(ApprovalQuery);

        // There is no output refusal: it is the state that is substituted, not the recipient's ability to work.
        Assert.True(result.IsSuccess);
        return result.Value!;
    }

    // Loading a checkpoint into a clean machine with a check that the load is accepted.
    private static OrchestrationPlanMachine Restore(OrchestrationPlanMachineCheckpoint checkpoint)
    {
        var restored = new OrchestrationPlanMachine();
        var imported = restored.ImportCheckpoint(checkpoint);

        // The load must be accepted: otherwise an empty machine would answer and the check would become
        // meaninglessly green.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        Assert.Equal(2, restored.Mode1FlowGroundingKnnSize);

        return restored;
    }

    // The two lessons of the experiment, word for word. The long query is deliberately kept at full length: its length is the second
    // half of the reason why the former global search answered with someone else's body.
    private static IReadOnlyList<OrchestrationTrainingPair> LearnedPairs() =>
    [
        new OrchestrationTrainingPair(
            PairId: "00-b",
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: ReleaseQuery,
            Chosen: new OrchestrationPlanChosen(
                ShortRouteId,
                ShortTitle,
                "simulation:IDENTITY/00-b",
                ShortPlanText),
            RejectedText: "Release the receipt before validating payment.",
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: ShortRouteId,
            SourceBundleId: "simulation:IDENTITY/00-b",
            IsHeldOut: false),
        new OrchestrationTrainingPair(
            PairId: "10-a",
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: "validate payment approval ledger archive audit compliance evidence journal "
                + "record retention reconciliation balance account transaction customer invoice "
                + "consent signature security trace backup version timestamp report settlement "
                + "currency receipt notification queue pending review deadline exception checksum "
                + "authorization persist recovery replica durability log history status monitoring "
                + "integrity",
            Chosen: new OrchestrationPlanChosen(
                LongRouteId,
                LongTitle,
                "simulation:IDENTITY/10-a",
                LongPlanText),
            RejectedText: "Write the ledger without validating approval.",
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: LongRouteId,
            SourceBundleId: "simulation:IDENTITY/10-a",
            IsHeldOut: false)
    ];
}
