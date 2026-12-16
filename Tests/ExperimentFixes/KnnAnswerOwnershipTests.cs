// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the ownership of the ANSWER in the trainable nearest-neighbour block
// (work R2 of repair plan 102, the late audit of 29 October).
//
// What is checked here, in human terms. The nearest-neighbour block is trained on
// labelled lessons and then answers with the saved answer of the nearest lesson.
// It already copied the descriptions of a lesson (conditions, subject labels, evidence references)
// for itself before. The question of this work is another one: to whom does the ANSWER itself belong.
//
// What was broken. The answer was stored and given out by the same reference that the
// calling side had given. If the answer is mutable, for example a route answer with
// a list of steps, then both the training side and the recipient of the answer could change
// this object and thereby silently rewrite the trained memory. The second time the same
// question returned an already corrupted answer, although there had been no training between the two
// readings. For a trained memory this is quiet corruption, not a convenience.
//
// How this is proved. Two clearly distinguishable lessons, training once, then
// attacks from both sides. After EACH change the memory is read at once: without
// repeated training, without restoring the values and without rebuilding the neighbour
// index, otherwise the check would simply hide the corruption. The expected values are written out
// literally, not read from the object itself, and three things are compared:
// the former answer, the same lesson name found and the fingerprint of the answer's own value.
//
// The budget of these checks. One tokenizer preparation for each successful
// training on a very small set (two lessons), several readings of the answer and two
// rejected training attempts that stop before the tokenizer.
// Not a single supervised training, not a single preference pair, not a single write
// to disk.
//
// What this coverage does NOT prove. It does not make any mutable answer
// type safe: the memory owns the answer only when this type has
// a set typed policy or the type is known to be immutable. For other
// types the calling side must name the shared access mode itself, and this
// state is visible in the model manifest: the check below requires exactly such an honest
// mark, not a silent promise of ownership. The ban on a SILENT choice
// of shared access by the former overload is checked by the neighbouring owner file
// KnnDefaultAnswerOwnershipTests, not by this one. The result of this class does not
// extend to neighbouring blocks of another design or to the path of saving
// a model to disk.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

// A mutable route answer: a mutable top field plus a nested mutable
// list of steps. It is exactly this form of the answer that the attack in the checks uses.
public sealed class RouteAnswer
{
    // A route is assembled from the name of the destination and the list of steps.
    public RouteAnswer(string destination, List<string> steps)
    {
        // The destination is stored as an ordinary mutable field.
        Destination = destination;
        // The list of steps is stored by reference: it is exactly the nested collection.
        Steps = steps;
    }

    // The mutable top field of the answer: the attack on the top object changes it.
    public string Destination { get; set; }

    // The nested mutable list of steps: a separate attack changes it.
    public List<string> Steps { get; }

    // The fingerprint of the answer's own value: one string that shows at once both
    // the destination and the whole list of steps in their order.
    public string Fingerprint => $"{Destination}|{string.Join(">", Steps)}";
}

public sealed class KnnAnswerOwnershipTests
{
    // The name of the lesson that must be found on the training question below.
    private const string ExpectedLessonId = "pair-security";

    // The literally expected destination of the saved answer.
    private const string ExpectedDestination = "SECURITY";

    // The literally expected fingerprint of the whole saved answer.
    private const string ExpectedFingerprint = "SECURITY|validate-token>check-scope>return-verdict";

    // The training question repeats the text of the winning lesson.
    private const string Question = "jwt oauth authorization token";

    // An attack from the INPUT side: the training side changes its answer object
    // already after training. The memory must stay as before.
    [Fact]
    public async Task SourceAnswerMutatedAfterTraining_DoesNotChangeMemory()
    {
        // The answer object that the calling side gives into training and
        // goes on holding: it is precisely the one that will be changed later.
        var sourceAnswer = new RouteAnswer("SECURITY", ["validate-token", "check-scope", "return-verdict"]);

        // Training with an explicit typed answer ownership policy.
        var unit = TrainRouteUnit(sourceAnswer);

        // The first reading: an ordinary answer before any attack.
        var first = await Ask(unit);
        AssertExpectedAnswer(first);

        // The attack: the training side changes both the top field and the nested
        // list right in the object that it passed into training.
        sourceAnswer.Destination = "СЛОМАНО-ВХОД";
        sourceAnswer.Steps[0] = "сломано-вход";
        sourceAnswer.Steps.Add("лишний-шаг-входа");

        // The second reading: between the attack and this reading there was neither training,
        // nor a restoration of the values, nor a rebuilding of the neighbour index.
        var second = await Ask(unit);
        AssertExpectedAnswer(second);

        // The memory and the object of the training side are two different objects.
        Assert.NotSame(sourceAnswer, second.Output);
        Assert.NotSame(sourceAnswer.Steps, second.Output.Steps);
    }

    // An attack from the OUTPUT side, the top object: the recipient of the answer changes
    // a field in the object that the block gave it. The memory must stay as before.
    [Fact]
    public async Task ReturnedAnswerTopLevelMutation_DoesNotChangeMemory()
    {
        // Training on one and the same set as in the other checks.
        var unit = TrainRouteUnit(new RouteAnswer("SECURITY", ["validate-token", "check-scope", "return-verdict"]));

        // The first reading: an ordinary answer before the attack.
        var first = await Ask(unit);
        AssertExpectedAnswer(first);

        // The attack: the recipient changes the top field of the received answer.
        first.Output.Destination = "СЛОМАНО-ВЫХОД";

        // The second reading right after the change, without restoration and training.
        var second = await Ask(unit);
        AssertExpectedAnswer(second);

        // Two different answers do not share one and the same top object.
        Assert.NotSame(first.Output, second.Output);
    }

    // An attack from the OUTPUT side, the nested list of steps: this is a separate
    // check, because a copy of only the top object would not withstand it.
    [Fact]
    public async Task ReturnedAnswerNestedStepListMutation_DoesNotChangeMemory()
    {
        // Training on one and the same set as in the other checks.
        var unit = TrainRouteUnit(new RouteAnswer("SECURITY", ["validate-token", "check-scope", "return-verdict"]));

        // The first reading: an ordinary answer before the attack.
        var first = await Ask(unit);
        AssertExpectedAnswer(first);

        // An attack precisely on the nested list: a substituted step, an extra step and
        // a complete clearing, three different ways to corrupt one and the same memory.
        first.Output.Steps[0] = "сломано-шаг";
        first.Output.Steps.Add("лишний-шаг-выхода");
        first.Output.Steps.Clear();

        // The second reading right after the change, without restoration and training.
        var second = await Ask(unit);
        AssertExpectedAnswer(second);

        // The nested list is not shared either: each answer receives its own list.
        Assert.NotSame(first.Output.Steps, second.Output.Steps);
    }

    // An immutable string as the answer: everything works as before and no extra copies
    // are created, the memory gives back the very same string.
    [Fact]
    public async Task ImmutableStringAnswer_KeepsWorkingAndNeedsNoExtraCopy()
    {
        // The literally expected answer of the lesson.
        const string expectedAnswer = "SECURITY";

        // The same string but assembled at run time: it does not get into
        // the common pool of literals, so the match of the REFERENCES below really
        // proves that there was no copy, and not a match of two literals.
        var answerText = new string(expectedAnswer.ToCharArray());

        // A check of the fixture itself: this is another object with the same content.
        Assert.NotSame(expectedAnswer, answerText);

        // Training by the former overload, without passing a policy: a string is known to be
        // immutable, so the policy is chosen by itself and makes no copies.
        var trained = KnnLogicalUnit<string, string>.Train(
            "unit-knn-answer-ownership-string",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    ExpectedLessonId, Question, answerText,
                    ["SECURITY", "AUTHORIZATION"], ["security"], [ExpectedLessonId]),
                new LogicalKnnTrainingExample<string, string>(
                    "pair-ui", "layout screen accessibility design", "UI",
                    ["UI"], ["ui"], ["pair-ui"])
            ],
            input => input,
            vectorDimensions: 32,
            k: 1);

        // The training must go through the common result envelope.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The model manifest calls the answer ownership state by its name.
        Assert.Contains("knn-answer-snapshot:known-immutable", trained.Value!.Manifest.IngredientIds);

        // An ordinary reading of the trained block on the training question.
        var result = await trained.Value.ExecuteAsync(BuildRequest("unit-knn-answer-ownership-string"));

        // The reading must go through the common result envelope.
        Assert.True(result.IsSuccess, result.ErrorMessage);
        // The answer is the same as it was: the behaviour did not change.
        Assert.Equal(expectedAnswer, result.Value!.Output);
        // The same lesson name is found.
        Assert.Contains(ExpectedLessonId, result.Value.EvidenceIds);
        // There is no extra copy: the very same string that was in training went out.
        Assert.Same(answerText, result.Value.Output);
    }

    // No typed policy for an unsupported mutable type means
    // a clear refusal instead of silently accepting someone else's reference.
    [Fact]
    public void UnsupportedMutableAnswerWithoutTypedPolicy_IsRefusedAndNeverClaimedAsOwned()
    {
        // A counter of the calls to the text selector: only the costly preparation of
        // the tokenizer and of the lesson vector calls it. Zero will prove that the refusal came earlier.
        var textSelectorCalls = 0;
        // The same text selector but with a count of the calls.
        string CountingSelector(string input)
        {
            textSelectorCalls++;
            return input;
        }

        // The built-in policy for answers known to be immutable is exactly the
        // policy by which the memory declares ownership. On a mutable route
        // answer it must refuse and not accept someone else's reference silently.
        var refused = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-answer-ownership-refusal",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer("SECURITY", ["validate-token"]))],
            CountingSelector,
            KnnAnswerSnapshot.KnownImmutable<RouteAnswer>(),
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the ordinary envelope with a named code.
        Assert.False(refused.IsSuccess);
        Assert.Equal("KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED", refused.ErrorCode);
        // The message names the answer type itself so that it is clear what to repair.
        Assert.Contains(nameof(RouteAnswer), refused.ErrorMessage);
        // The refusal happened before the preparation of the tokenizer and of the neighbour index.
        Assert.Equal(0, textSelectorCalls);

        // An empty policy is a refusal too, not a quiet consent.
        var noPolicy = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-answer-ownership-null-policy",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer("SECURITY", ["validate-token"]))],
            CountingSelector,
            null!,
            vectorDimensions: 32,
            k: 1);

        // The same common envelope, its own named code.
        Assert.False(noPolicy.IsSuccess);
        Assert.Equal("ANSWER_SNAPSHOT_REQUIRED", noPolicy.ErrorCode);
        // And this refusal too came before any costly preparation.
        Assert.Equal(0, textSelectorCalls);

        // The shared access mode stayed possible, but now the CALLER ITSELF
        // names it: the former overload without a policy no longer substitutes
        // it silently (this is checked separately by the owner of the checks of the default
        // resolver). Shared access named by the caller is trained and still
        // does not promise ownership: the state is written directly into the model manifest, and
        // there is no mark of its own ownership there.
        var declaredShared = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-answer-ownership-declared-shared",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer("SECURITY", ["validate-token"]))],
            input => input,
            KnnAnswerSnapshot.DeclaredShared<RouteAnswer>(),
            vectorDimensions: 32,
            k: 1);

        // The training passes: the former calling sides do not break.
        Assert.True(declaredShared.IsSuccess, declaredShared.ErrorMessage);
        // The state is named honestly: the memory does not own this answer.
        Assert.Contains("knn-answer-snapshot:declared-shared", declaredShared.Value!.Manifest.IngredientIds);
        // And the reverse assertion is checked too: there is no ownership of its own.
        Assert.DoesNotContain("knn-answer-snapshot:known-immutable", declaredShared.Value.Manifest.IngredientIds);
    }

    // Training on two clearly distinguishable lessons with an explicit typed policy.
    private static KnnLogicalUnit<string, RouteAnswer> TrainRouteUnit(RouteAnswer securityAnswer)
    {
        // Two lessons: one about security, the second about appearance. The winner
        // on the training question is always the first, so the choice of the neighbour is checkable.
        var trained = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-answer-ownership",
            "test-classifier",
            "test-domain",
            [
                BuildSecurityLesson(securityAnswer),
                new LogicalKnnTrainingExample<string, RouteAnswer>(
                    "pair-ui",
                    "layout screen accessibility design",
                    new RouteAnswer("UI", ["render-layout", "check-contrast", "return-view"]),
                    ["UI"],
                    ["ui"],
                    ["pair-ui"])
            ],
            input => input,
            new RouteAnswerSnapshot(),
            vectorDimensions: 32,
            k: 1);

        // The training must go through the common result envelope.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        // The model manifest calls the answer ownership state by its name.
        Assert.Contains("knn-answer-snapshot:custom", trained.Value!.Manifest.IngredientIds);
        return trained.Value;
    }

    // One training lesson about security with a given answer object.
    private static LogicalKnnTrainingExample<string, RouteAnswer> BuildSecurityLesson(RouteAnswer answer)
    {
        // The text, the conditions, the labels and the references repeat an already checked set.
        return new LogicalKnnTrainingExample<string, RouteAnswer>(
            ExpectedLessonId,
            Question,
            answer,
            ["SECURITY", "AUTHORIZATION"],
            ["security"],
            [ExpectedLessonId]);
    }

    // One ordinary reading of the trained block on the same question as the lesson.
    private static async Task<LogicalUnitResult<RouteAnswer>> Ask(KnnLogicalUnit<string, RouteAnswer> unit)
    {
        // The request repeats the training input and its conditions.
        var result = await unit.ExecuteAsync(BuildRequest("unit-knn-answer-ownership"));

        // The reading must go through the common result envelope.
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!;
    }

    // One and the same request for all the readings: only the block's name changes.
    private static LogicalUnitRequest<string> BuildRequest(string unitId)
    {
        // The question, the conditions and the features repeat the winning training row.
        return new LogicalUnitRequest<string>(
            "run-knn-answer-ownership",
            unitId,
            "test-classifier",
            "test-domain",
            Question,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>
            {
                ["predicate_ids"] = new[] { "SECURITY", "AUTHORIZATION" }
            });
    }

    // The literal expected values of one answer of the trained block.
    private static void AssertExpectedAnswer(LogicalUnitResult<RouteAnswer> answer)
    {
        // The same lesson name is found, not the neighbouring lesson about appearance.
        Assert.Contains(ExpectedLessonId, answer.EvidenceIds);
        // The former answer: the destination is written out literally.
        Assert.Equal(ExpectedDestination, answer.Output.Destination);
        // The former answer: the list of steps is written out literally and in its own order.
        Assert.Equal(["validate-token", "check-scope", "return-verdict"], answer.Output.Steps);
        // The fingerprint of the answer's own value in full, as one string.
        Assert.Equal(ExpectedFingerprint, answer.Output.Fingerprint);
    }

    // A typed policy of owning a route answer: a new top object
    // AND a copy of the nested list of steps. There is no universal cloning here.
    private sealed class RouteAnswerSnapshot : IKnnAnswerSnapshot<RouteAnswer>
    {
        // Taking a lesson into the memory: the memory receives its own answer object.
        public OperationResult<RouteAnswer> ForStorage(RouteAnswer value)
        {
            // One and the same way of copying on intake and on output.
            return Own(value);
        }

        // Giving the answer out: a separate object goes out, not the memory.
        public OperationResult<RouteAnswer> ForRead(RouteAnswer ownedValue)
        {
            // One and the same way of copying on intake and on output.
            return Own(ownedValue);
        }

        // The only place where an independent copy of a route answer is built.
        private static OperationResult<RouteAnswer> Own(RouteAnswer source)
        {
            // An empty answer is an error of the set, and it is named directly.
            if (source is null)
                return OperationResult<RouteAnswer>.Fail("Route answer is required.", "ROUTE_ANSWER_REQUIRED");

            // A new top object and a new list of steps: no shared references remain.
            return OperationResult<RouteAnswer>.Ok(new RouteAnswer(source.Destination, [.. source.Steps]));
        }
    }
}
