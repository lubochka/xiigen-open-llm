// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using ProjectWikiDomain;

// What is checked here, in human terms.
//
// This is a transfer from experiment one hundred and eighteen: the learned plan text must reach the answer in
// the generalized mode, not only in the learned one.
//
// What was wrong, by the code. The assembly of the answer of the generalized mode
// (42.ProjectWikiDomain/TrainedRouteComposerUnit.cs, the method RenderMode2Plan) ended with a line
// with the name of the mode and returned the text. Of the chosen lesson only its NUMBER got into the answer:
// the line style_source. Not a single word of its plan ever remained in the body, with any
// training. The neighbouring learned mode (RenderLearnedFlowPlan) in the same line of code puts the plan
// body in word for word through SerializeChosen, that is, the product already had a way of writing it; it simply
// was not applied on the generalized road.
//
// What the experiment measured about this. Experiment one hundred and eighteen checked it line by line on two arms: in the learned
// mode, replacing the plan text changed the body of the answer (0 answers out of 2 with the lesson text became 2 out of 2), while
// in the generalized mode the bodies of both arms matched for both queries, and the learned text did not reach them
// even once: 0 out of 2. A repair on a copy of one method brought the text to the body with an exact query
// match and showed not a single deterioration on the other queries.
//
// The trigger condition, named factually. In the experiment it is "an exact query match". Before this change the product
// had NO such notion at all: the only measure of closeness of a query to a lesson is the share
// of common words in the nearest example search (OrchestrationKnnStore, the method Jaccard). So the condition
// is introduced by a new method, IsExactPromptMatch: queries are compared as text after whitespace
// is collapsed to a single space and the text is brought to lower case. This is equivalent to the experiment's wording and
// is DELIBERATELY STRICTER than the existing closeness measure: a query with the same words in another order has a share
// of common words equal to one but no exact match, and it does not get the plan body. Exactly this
// is checked by a separate test below.
//
// What this change does NOT cure, and I do not claim it. First: the human explanation mode
// (RenderHumanExplanation) likewise names the lesson number instead of the content; this change does not
// affect it, and the experiment did not measure it. Second: a query without an exact match still gets
// only the lesson number; there is no generalisation here to queries that are similar but do not match. Third:
// the change does not promise subject accuracy of the answer: if a lesson teaches a wrong plan, now this
// will become visible in the body and will not hide behind the number.
//
// A separate finding for the owner's decision, NOT closed by the change: with an exact query match
// the generalized mode still calls itself generalized_non_lookup, that is, "generalized, not a lookup
// by match". In exactly the case that the change adds, this name becomes inaccurate.
// Renaming is the owner's product decision, and I do not make it.
//
// About the red run on the former logic. Red in substance, that is, on the former code they were bound
// to fail: "an exact query brings the plan text to the answer", "the change adds and does not replace" (on
// the former code there was not a single line after the mode label, and no appended body existed) and
// "extra spaces and upper case are the same query". The positive controls, green both before and
// after: a query without an exact match answers BYTE FOR BYTE with the former five-line form; the same
// words in another order do not get the plan body, although the chosen lesson is the same; the learned mode is not
// affected; a machine without lessons gets no body.
//
// There was no run: the build and the tests are forbidden by the policy in this environment; I did not launch them and
// do not call them green.
public sealed class GeneralizedModePlanBodyTests
{
    // The lesson query. Taken word for word from experiment one hundred and eighteen so that the check goes on the same text
    // on which it was measured. There are no digits or keywords in it, so the query boundary classifier
    // gives an ordinary execution intent without a flow scope, without a phase scope and without both requirements.
    private const string LessonPrompt = "validate payment ledger release";

    // A query that has no exact match: another set of words. This is the control query of the experiment.
    private const string OtherPrompt = "validate payment approval ledger";

    // The same words of the lesson in another order: the share of common words equals one, there is no exact match.
    private const string ReorderedPrompt = "release ledger payment validate";

    // The fields of the lesson that must end up in the body of the answer with an exact match.
    private const string LessonPairId = "00-b";
    private const string LessonFlowRef = "LAB-B";
    private const string LessonTitle = "Approval ledger plan";
    private const string LessonPlanText = "Validate payment, then save the ledger.";

    // A lesson of the generalized mode. Assembled by hand, because the check must depend only on
    // the content of the lesson, not on the composition of the project's training set.
    private static OrchestrationTrainingPair Mode2Lesson()
        => new(
            LessonPairId,
            PairMode.Mode2Generalization,
            LessonPrompt,
            new OrchestrationPlanChosen(LessonFlowRef, LessonTitle, "docs/lab/lab-b.md", LessonPlanText),
            "Release the receipt before validating payment.",
            GenerationRouteMode.Mode2Generalization,
            BoundarySource.Classifier,
            true,
            IntentKind.ImplementationExecutionRequest,
            LessonFlowRef,
            "lab-bundle",
            false);

    // A machine with exactly one lesson of the generalized mode. The model that binds a query to a flow stays
    // empty, so the route is guaranteed to be the generalized one: this lesson cannot train it at all.
    private static async Task<OrchestrationPlanMachine> MachineWithLessonAsync()
    {
        var machine = new OrchestrationPlanMachine();
        var trained = await machine.TrainOrchestrationBatchAsync(
            new OrchestrationTrainingBatch("p118-transfer", [Mode2Lesson()]));
        Assert.True(trained.IsSuccess);
        Assert.Equal(1, trained.Value!.Mode2RowsTrained);
        Assert.Equal(0, trained.Value.Mode1RowsTrained);
        return machine;
    }

    // The former form of the body of the generalized mode: five lines, the last is the name of the mode. Written here
    // by hand, not taken from the product, otherwise the check would compare the product with itself.
    private static string ExpectedBodyBeforeThisEdit(string prompt)
        => string.Join(Environment.NewLine, [
            "ORCHESTRATION_PLAN",
            "intent=" + IntentKind.ImplementationExecutionRequest,
            "prompt=" + prompt,
            "style_source=" + LessonPairId,
            "mode=generalized_non_lookup"
        ]);

    // How many times a substring occurs in a text. Needed to prove that the plan body is appended
    // EXACTLY once and the learned mode did not get a second one.
    private static int CountOccurrences(string text, string needle)
    {
        var count = 0;
        var at = text.IndexOf(needle, StringComparison.Ordinal);
        while (at >= 0)
        {
            count++;
            at = text.IndexOf(needle, at + needle.Length, StringComparison.Ordinal);
        }

        return count;
    }

    // RED on the former logic. The main assertion of the transfer: with an exact query match
    // the learned plan text reaches the body of the answer of the generalized mode.
    [Fact]
    public async Task ExactRequest_BringsTheLearnedPlanTextIntoTheAnswer()
    {
        var machine = await MachineWithLessonAsync();
        var result = await machine.GeneratePlanAsync(LessonPrompt);

        Assert.True(result.IsSuccess);
        Assert.Equal(GenerationRouteMode.Mode2Generalization, result.Value!.RouteMode);
        Assert.Contains(LessonPlanText, result.Value.PlanText, StringComparison.Ordinal);
        Assert.Contains("FLOW_REF=" + LessonFlowRef, result.Value.PlanText, StringComparison.Ordinal);
        Assert.Contains("TITLE=" + LessonTitle, result.Value.PlanText, StringComparison.Ordinal);
    }

    // POSITIVE CONTROL, green both before and after. "Zero deteriorations" is checked byte for byte:
    // a query without an exact match gets the former five-line form in full, character for character.
    [Fact]
    public async Task RequestWithoutExactMatch_AnswerStaysByteIdenticalToThePreviousShape()
    {
        var machine = await MachineWithLessonAsync();
        var result = await machine.GeneratePlanAsync(OtherPrompt);

        Assert.True(result.IsSuccess);
        Assert.Equal(GenerationRouteMode.Mode2Generalization, result.Value!.RouteMode);
        Assert.Equal(ExpectedBodyBeforeThisEdit(OtherPrompt), result.Value.PlanText);
        Assert.DoesNotContain(LessonPlanText, result.Value.PlanText, StringComparison.Ordinal);
        Assert.DoesNotContain("FLOW_REF=", result.Value.PlanText, StringComparison.Ordinal);
    }

    // RED on the former logic. The change ADDS and does not replace: the former five lines stand first
    // and did not change by a single character, the name of the mode and the reference to the lesson number stayed in their places, and
    // the plan body is appended after them, and exactly one.
    [Fact]
    public async Task TheEditAddsAndDoesNotReplace_MarkerAndLessonNumberStayAboveThePlanBody()
    {
        var machine = await MachineWithLessonAsync();
        var result = await machine.GeneratePlanAsync(LessonPrompt);

        Assert.True(result.IsSuccess);
        var previousShape = ExpectedBodyBeforeThisEdit(LessonPrompt);
        Assert.StartsWith(previousShape + Environment.NewLine, result.Value!.PlanText, StringComparison.Ordinal);

        var appended = result.Value.PlanText[(previousShape.Length + Environment.NewLine.Length)..];
        var expectedAppended = string.Join(Environment.NewLine, [
            "FLOW_REF=" + LessonFlowRef,
            "TITLE=" + LessonTitle,
            LessonPlanText
        ]);
        Assert.Equal(expectedAppended, appended);
        Assert.Equal(1, CountOccurrences(result.Value.PlanText, "FLOW_REF="));
    }

    // POSITIVE CONTROL, green both before and after, and it is also the proof that the condition is NOT
    // widened. The same words in another order: the nearest example search gives a share of common words of EXACTLY
    // one and chooses the same lesson, but there is no exact match, so the query does not get the plan
    // body and the answer stays in the former form.
    [Fact]
    public async Task SameWordsInAnotherOrder_GetNoPlanBodyAlthoughTheSameLessonIsChosen()
    {
        var store = new OrchestrationKnnStore();
        store.Add(Mode2Lesson());
        var nearest = store.FindNearestWithScore(ReorderedPrompt, PairMode.Mode2Generalization);
        Assert.NotNull(nearest);
        Assert.Equal(LessonPairId, nearest!.Pair.PairId);
        Assert.Equal(1.0, nearest.Score);
        Assert.False(TrainedRouteComposerUnit.IsExactPromptMatch(ReorderedPrompt, LessonPrompt));

        var machine = await MachineWithLessonAsync();
        var result = await machine.GeneratePlanAsync(ReorderedPrompt);

        Assert.True(result.IsSuccess);
        Assert.Contains("style_source=" + LessonPairId, result.Value!.PlanText, StringComparison.Ordinal);
        Assert.Equal(ExpectedBodyBeforeThisEdit(ReorderedPrompt), result.Value.PlanText);
        Assert.DoesNotContain(LessonPlanText, result.Value.PlanText, StringComparison.Ordinal);
    }

    // RED on the former logic. Extra spaces, tabs and upper case are the same query:
    // the comparison goes after collapsing spaces and bringing to lower case, exactly as in the experiment.
    [Fact]
    public async Task ExtraSpacesAndUpperCase_StillCountAsTheSameRequest()
    {
        var machine = await MachineWithLessonAsync();
        var result = await machine.GeneratePlanAsync("  VALIDATE   payment\tledger  RELEASE ");

        Assert.True(result.IsSuccess);
        Assert.Equal(GenerationRouteMode.Mode2Generalization, result.Value!.RouteMode);
        Assert.Contains(LessonPlanText, result.Value.PlanText, StringComparison.Ordinal);
        Assert.Contains("mode=generalized_non_lookup", result.Value.PlanText, StringComparison.Ordinal);
    }

    // POSITIVE CONTROL, green both before and after. The learned mode is not affected by the change: its plan
    // body comes as before, exactly one, and with a NON-matching query too: the exact match
    // condition was not moved onto this road.
    [Fact]
    public void LearnedModeAnswer_IsNotTouchedByThisEdit()
    {
        var composer = new TrainedRouteComposerUnit();
        var grounding = new FlowGroundingResult(LessonFlowRef, 1.0, [], [], [], []);
        var text = composer.RenderLearnedFlowPlan(
            Mode2Lesson(),
            grounding,
            HumanIntentContract.Empty,
            "a request that does not match the lesson at all");

        Assert.Contains("mode=learned_flow_grounding", text, StringComparison.Ordinal);
        Assert.DoesNotContain("mode=generalized_non_lookup", text, StringComparison.Ordinal);
        Assert.Contains(LessonPlanText, text, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(text, "FLOW_REF="));
    }

    // POSITIVE CONTROL, green both before and after. Without lessons there is nothing to choose from: the answer has neither
    // a reference to a lesson number nor a plan body, and the change appends nothing.
    [Fact]
    public async Task MachineWithoutLessons_HasNeitherLessonNumberNorPlanBody()
    {
        var result = await new OrchestrationPlanMachine().GeneratePlanAsync(LessonPrompt);

        Assert.True(result.IsSuccess);
        Assert.Equal(GenerationRouteMode.Mode2Generalization, result.Value!.RouteMode);
        Assert.DoesNotContain("style_source=", result.Value.PlanText, StringComparison.Ordinal);
        Assert.DoesNotContain("FLOW_REF=", result.Value.PlanText, StringComparison.Ordinal);
    }

    // POSITIVE CONTROL, green both before and after. The boundaries of the condition are named directly: an absent
    // text does not crash the comparison, because reduction to one string turns absence into an empty
    // string. Two empty strings are considered matching: this matters only for a lesson with an empty
    // query, and I name this behaviour and do not hide it.
    [Fact]
    public void TheConditionDoesNotThrowOnAbsentText()
    {
        Assert.True(TrainedRouteComposerUnit.IsExactPromptMatch(null!, null!));
        Assert.False(TrainedRouteComposerUnit.IsExactPromptMatch(LessonPrompt, null!));
        Assert.False(TrainedRouteComposerUnit.IsExactPromptMatch(null!, LessonPrompt));
    }
}
