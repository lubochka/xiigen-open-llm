// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Coverage of the DEFAULT OWNERSHIP RESOLVER of the trainable nearest-neighbour
// block (work C02 of the addressed repair plan 105, the audit of 30 October).
//
// What is checked here, in human terms. Training of the nearest-neighbour block has
// two doors. Through the first the calling side itself passes the answer ownership
// policy. Through the second, the former and convenient one, it does not pass a policy, and the block
// chooses the policy itself. The neighbouring work already closed the first door: on
// a mutable answer without a fitting policy training refuses. The second door
// stayed open before this work: for any unfamiliar answer type the block silently
// chose "ownership is declared shared" and trained. The memory and the calling side
// stayed on one reference, and the recipient of the answer could rewrite the trained
// memory without training it.
//
// What is required of the new behaviour. The default resolver accepts only
// explicitly supported immutable answer types. An unfamiliar mutable type
// receives a concrete named refusal BEFORE the memory is built at all:
// before the vocabulary of word pieces, before the neighbour index and before the trained block
// is given out. The shared access mode stays available, but now the caller itself
// names it, and it still does not count as successful ownership.
//
// How this is proved. The counter of calls to the text selector equals zero: the text
// selector is called only by the costly preparation of the vocabulary and of the lesson vector, so zero
// means that the refusal happened before the memory. The trained block is not given out
// at all. The positive cases read the memory AFTER the attack and without repeated
// training. A separate negative control check shows that the ownership
// oracle really catches a substituted reference and does not pass by itself.
//
// The budget of these checks. Small fixed sets: one or two lessons per training.
// Supervised trainings: zero, preference pairs: zero, writes to disk: zero.
//
// What this coverage does NOT prove. It does not improve the accuracy of the nearest neighbours:
// this is an ownership contract, not the quality of answers. It does not make any
// mutable answer type safe, it only forbids a silent consent to it. It
// says nothing about the nearest-neighbour block on transformer embeddings
// (TransformerEmbeddingKnnLogicalUnit) or about the path of saving the model to disk,
// which the ordinary block does not have today.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

public sealed class KnnDefaultAnswerOwnershipTests
{
    // The named refusal code of the DEFAULT RESOLVER: it is exactly what proves
    // that the second door is closed, not the already closed first one.
    private const string DefaultPolicyRefusalCode = "KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED";

    // The named refusal code of the BUILT-IN policy for immutable answers
    // applied by the calling side to an unfitting type. This is another case.
    private const string ImmutablePolicyMismatchCode = "KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED";

    // The named refusal code on an empty policy. This is a third case, separate too.
    private const string NullPolicyRefusalCode = "ANSWER_SNAPSHOT_REQUIRED";

    // The name of the lesson that must be found on the training question below.
    private const string ExpectedLessonId = "pair-security";

    // The literally expected destination of the saved answer.
    private const string ExpectedDestination = "SECURITY";

    // The literally expected fingerprint of the whole saved answer.
    private const string ExpectedFingerprint = "SECURITY|validate-token>check-scope>return-verdict";

    // The training question repeats the text of the winning lesson.
    private const string Question = "jwt oauth authorization token";

    // ACCEPTANCE 1. The former public overload without a policy on a mutable data
    // transfer object must refuse BEFORE the memory is created.
    [Fact]
    public void DefaultOverloadWithMutableAnswer_IsRefusedBeforeAnyMemoryIsBuilt()
    {
        // A counter of calls to the text selector: only the costly preparation
        // of the vocabulary of word pieces and of the lesson vector calls it. Zero will prove a refusal before the memory.
        var textSelectorCalls = 0;

        // The same text selector as in ordinary training, but with a count of the calls.
        string CountingSelector(string input)
        {
            // Each call means that the preparation of the memory has already begun.
            textSelectorCalls++;
            // For this set the input is the training text itself.
            return input;
        }

        // Training by the former overload: no ownership policy is passed at all.
        var trained = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-default-ownership-mutable",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer(ExpectedDestination, ["validate-token"]))],
            CountingSelector,
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the ordinary result envelope, not as an exception.
        Assert.False(trained.IsSuccess);

        // The refusal code belongs precisely to the default resolver.
        Assert.Equal(DefaultPolicyRefusalCode, trained.ErrorCode);

        // The message names the answer type itself so that it is visible what to repair.
        Assert.Contains(nameof(RouteAnswer), trained.ErrorMessage);

        // The message names both legitimate doors: a typed copy and explicitly
        // declared shared access. Otherwise the calling side would be left at a dead end.
        Assert.Contains(nameof(KnnAnswerSnapshot.FromCopy), trained.ErrorMessage);
        Assert.Contains(nameof(KnnAnswerSnapshot.DeclaredShared), trained.ErrorMessage);

        // The memory was not built: the text selector was not called even once.
        Assert.Equal(0, textSelectorCalls);

        // The trained block is not given out at all: there was nothing to publish.
        Assert.Null(trained.Value);
    }

    // ACCEPTANCE 1, the second facet. The refusal extends to ANY unfamiliar
    // mutable answer type, not only to one chosen data transfer
    // object. An array of strings is the most frequent silently shared answer.
    [Fact]
    public void DefaultOverloadWithMutableArrayAnswer_IsRefusedBeforeAnyMemoryIsBuilt()
    {
        // The counter of calls to the text selector proves the moment of the refusal.
        var textSelectorCalls = 0;

        // The text selector with a count of the calls.
        string CountingSelector(string input)
        {
            // Any call would mean that the preparation of the memory had begun.
            textSelectorCalls++;
            // The input is the training text itself.
            return input;
        }

        // Training by the former overload with an array answer and without a policy.
        var trained = KnnLogicalUnit<string, string[]>.Train(
            "unit-knn-default-ownership-array",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string[]>(
                    ExpectedLessonId,
                    Question,
                    ["validate-token", "check-scope"],
                    ["SECURITY"],
                    ["security"],
                    [ExpectedLessonId])
            ],
            CountingSelector,
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the same result envelope.
        Assert.False(trained.IsSuccess);

        // The refusal code belongs to the default resolver, not to another check.
        Assert.Equal(DefaultPolicyRefusalCode, trained.ErrorCode);

        // The memory was not built: the text selector was not called even once.
        Assert.Equal(0, textSelectorCalls);

        // The trained block is not given out.
        Assert.Null(trained.Value);
    }

    // ACCEPTANCE 2, the immutable half. The former overload stays convenient for
    // an immutable answer: a string is trained as before and carries no extra copy.
    [Fact]
    public async Task DefaultOverloadWithImmutableStringAnswer_KeepsWorkingWithoutExtraCopy()
    {
        // The literally expected answer of the lesson.
        const string expectedAnswer = ExpectedDestination;

        // The same string, assembled at run time: it does not get into the common
        // pool of literals, so the match of the REFERENCES below really proves
        // the absence of a copy, not a match of two identical literals.
        var answerText = new string(expectedAnswer.ToCharArray());

        // A check of the fixture itself: this is another object with the same content.
        Assert.NotSame(expectedAnswer, answerText);

        // Training by the former overload without a policy: a string is known to be immutable.
        var trained = KnnLogicalUnit<string, string>.Train(
            "unit-knn-default-ownership-string",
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

        // The model manifest calls the ownership state by its name: the memory owns the answer.
        Assert.Contains("knn-answer-snapshot:known-immutable", trained.Value!.Manifest.IngredientIds);

        // An ordinary reading of the trained block on the training question.
        var result = await trained.Value.ExecuteAsync(BuildRequest("unit-knn-default-ownership-string"));

        // The reading must go through the common result envelope.
        Assert.True(result.IsSuccess, result.ErrorMessage);

        // The answer is the same as it was: the behaviour of the former callers did not change.
        Assert.Equal(expectedAnswer, result.Value!.Output);

        // The same lesson name is found, not the neighbouring lesson about appearance.
        Assert.Contains(ExpectedLessonId, result.Value.EvidenceIds);

        // There is no extra copy: the very same string that was in training went out.
        Assert.Same(answerText, result.Value.Output);
    }

    // ACCEPTANCE 2, the mutable half. An explicit typed copy withstands
    // an attack from three sides at once: the source object, the object given out and its
    // nested list of steps. The reading goes right after the attack, without training.
    [Fact]
    public async Task ExplicitCopyPolicyWithMutableAnswer_SurvivesSourceReturnedAndNestedMutation()
    {
        // The answer object that the calling side gives into training and keeps for itself.
        var sourceAnswer = new RouteAnswer(ExpectedDestination, ["validate-token", "check-scope", "return-verdict"]);

        // Training with an explicit typed policy of copying the answer.
        var trained = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-default-ownership-copy",
            "test-classifier",
            "test-domain",
            [
                BuildSecurityLesson(sourceAnswer),
                new LogicalKnnTrainingExample<string, RouteAnswer>(
                    "pair-ui",
                    "layout screen accessibility design",
                    new RouteAnswer("UI", ["render-layout", "check-contrast", "return-view"]),
                    ["UI"],
                    ["ui"],
                    ["pair-ui"])
            ],
            input => input,
            BuildRouteCopyPolicy(),
            vectorDimensions: 32,
            k: 1);

        // The training must go through the common result envelope.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The model manifest names the ownership state: the policy is passed by the caller.
        Assert.Contains("knn-answer-snapshot:custom", trained.Value!.Manifest.IngredientIds);

        // The first reading: an ordinary answer before any attack.
        var first = await Ask(trained.Value, "unit-knn-default-ownership-copy");

        // The expected values are written out literally, not read from the object itself.
        AssertExpectedAnswer(first);

        // The first attack: the training side changes its source object.
        sourceAnswer.Destination = "СЛОМАНО-ВХОД";
        sourceAnswer.Steps[0] = "сломано-вход";

        // The second attack: the recipient changes the top field of the answer given out.
        first.Output.Destination = "СЛОМАНО-ВЫХОД";

        // The third attack: the recipient corrupts the nested list of steps in three ways.
        first.Output.Steps[0] = "сломано-шаг";
        first.Output.Steps.Add("лишний-шаг");
        first.Output.Steps.Clear();

        // The second reading: between the attack and this reading there was neither training,
        // nor a restoration of the values, nor a rebuilding of the neighbour index.
        var second = await Ask(trained.Value, "unit-knn-default-ownership-copy");

        // The owned memory changed neither in the top field nor in the nested list.
        AssertExpectedAnswer(second);

        // The same nearest lesson is found, not the neighbouring one.
        Assert.Contains(ExpectedLessonId, second.EvidenceIds);

        // No shared references remain either with the source object or between the two answers.
        Assert.NotSame(sourceAnswer, second.Output);
        Assert.NotSame(first.Output, second.Output);
        Assert.NotSame(first.Output.Steps, second.Output.Steps);
    }

    // ACCEPTANCE 3, the first half. A mismatch of the BUILT-IN policy for
    // immutable answers is a separate refusal of its own with its own code, and it does NOT
    // replace the check of the default resolver.
    [Fact]
    public void KnownImmutablePolicyMismatch_IsItsOwnRefusalAndNotTheDefaultCheck()
    {
        // The counter of calls to the text selector proves the moment of the refusal.
        var textSelectorCalls = 0;

        // The text selector with a count of the calls.
        string CountingSelector(string input)
        {
            // Any call would mean that the preparation of the memory had begun.
            textSelectorCalls++;
            // The input is the training text itself.
            return input;
        }

        // The calling side itself passed the built-in policy for immutable
        // answers and applied it to a mutable route answer.
        var refused = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-default-ownership-mismatch",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer(ExpectedDestination, ["validate-token"]))],
            CountingSelector,
            KnnAnswerSnapshot.KnownImmutable<RouteAnswer>(),
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the ordinary result envelope.
        Assert.False(refused.IsSuccess);

        // This is the code of a policy mismatch, not the code of the default resolver.
        Assert.Equal(ImmutablePolicyMismatchCode, refused.ErrorCode);

        // The two cases must differ, otherwise one check would stand in for the other.
        Assert.NotEqual(DefaultPolicyRefusalCode, refused.ErrorCode);

        // And this refusal too happens before the preparation of the memory.
        Assert.Equal(0, textSelectorCalls);
    }

    // ACCEPTANCE 3, the second half. An empty policy is a separate refusal of its own too, with
    // its own code, and it does NOT replace the check of the default resolver either.
    [Fact]
    public void NullPolicy_IsItsOwnRefusalAndNotTheDefaultCheck()
    {
        // The counter of calls to the text selector proves the moment of the refusal.
        var textSelectorCalls = 0;

        // The text selector with a count of the calls.
        string CountingSelector(string input)
        {
            // Any call would mean that the preparation of the memory had begun.
            textSelectorCalls++;
            // The input is the training text itself.
            return input;
        }

        // The calling side reached the overload with a policy but did not give a policy.
        var refused = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-default-ownership-null-policy",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer(ExpectedDestination, ["validate-token"]))],
            CountingSelector,
            null!,
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the ordinary result envelope.
        Assert.False(refused.IsSuccess);

        // This is the code of an empty policy, not the code of the default resolver.
        Assert.Equal(NullPolicyRefusalCode, refused.ErrorCode);

        // The three cases must differ from one another.
        Assert.NotEqual(DefaultPolicyRefusalCode, refused.ErrorCode);
        Assert.NotEqual(ImmutablePolicyMismatchCode, refused.ErrorCode);

        // And this refusal too happens before the preparation of the memory.
        Assert.Equal(0, textSelectorCalls);
    }

    // The explicit shared access mode stays available, but the caller itself
    // names it, it is marked as shared and does NOT count as successful ownership.
    [Fact]
    public void ExplicitlyDeclaredSharedPolicy_TrainsButIsNeverReportedAsOwnership()
    {
        // The calling side itself named the shared access mode.
        var shared = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-default-ownership-declared-shared",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer(ExpectedDestination, ["validate-token"]))],
            input => input,
            KnnAnswerSnapshot.DeclaredShared<RouteAnswer>(),
            vectorDimensions: 32,
            k: 1);

        // The training passes: shared access named by the caller is allowed.
        Assert.True(shared.IsSuccess, shared.ErrorMessage);

        // The state is named honestly: the access is shared, the memory does not own the answer.
        Assert.Contains("knn-answer-snapshot:declared-shared", shared.Value!.Manifest.IngredientIds);

        // The reverse assertion is checked too: there is no ownership mark in the manifest.
        Assert.DoesNotContain("knn-answer-snapshot:known-immutable", shared.Value.Manifest.IngredientIds);
        Assert.DoesNotContain("knn-answer-snapshot:custom", shared.Value.Manifest.IngredientIds);
    }

    // ACCEPTANCE 5. A behavioural NEGATIVE CONTROL. A copying
    // callback that returns the source reference replaces ownership
    // with the appearance of ownership. This check proves that the ownership oracle above
    // really would have caught such a policy and does not pass by itself.
    [Fact]
    public async Task AliasingCopyCallback_IsCaughtByTheSameOwnershipOracle()
    {
        // A copying policy that in fact copies nothing.
        var aliasingPolicy = KnnAnswerSnapshot.FromCopy<RouteAnswer>(answer => answer);

        // Training with this policy, which is known to be unfit.
        var trained = KnnLogicalUnit<string, RouteAnswer>.Train(
            "unit-knn-default-ownership-alias-control",
            "test-classifier",
            "test-domain",
            [BuildSecurityLesson(new RouteAnswer(ExpectedDestination, ["validate-token", "check-scope", "return-verdict"]))],
            input => input,
            aliasingPolicy,
            vectorDimensions: 32,
            k: 1);

        // The training passes: a substituted reference is not visible from the type of the policy.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The manifest calls it a policy passed by the caller: the name does not save it.
        Assert.Contains("knn-answer-snapshot:custom", trained.Value!.Manifest.IngredientIds);

        // The first reading: before the attack the answer looks right.
        var first = await Ask(trained.Value, "unit-knn-default-ownership-alias-control");
        AssertExpectedAnswer(first);

        // An attack on the same nested list of steps as in the main check.
        first.Output.Steps[0] = "подменённый-шаг";

        // The second reading right after the attack, without training and restoration.
        var second = await Ask(trained.Value, "unit-knn-default-ownership-alias-control");

        // The substituted reference is visible directly: both answers are one and the same object.
        Assert.Same(first.Output, second.Output);

        // The memory is corrupted: the fingerprint no longer matches the expected one.
        Assert.NotEqual(ExpectedFingerprint, second.Output.Fingerprint);

        // The main assertion of the control: THE SAME ownership oracle that accepts
        // the right policy above fails on this policy. So it is
        // sensitive to a substituted reference and does not pass by itself.
        var oracleFailure = Record.Exception(() => AssertExpectedAnswer(second));
        Assert.NotNull(oracleFailure);
    }

    // A typed policy of copying a route answer: a new top object
    // AND a copy of the nested list of steps. There is no universal cloning here.
    private static IKnnAnswerSnapshot<RouteAnswer> BuildRouteCopyPolicy()
    {
        // The copy is built by hand from the known fields, not by serialisation.
        return KnnAnswerSnapshot.FromCopy<RouteAnswer>(
            answer => new RouteAnswer(answer.Destination, [.. answer.Steps]));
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
    private static async Task<LogicalUnitResult<RouteAnswer>> Ask(
        KnnLogicalUnit<string, RouteAnswer> unit,
        string unitId)
    {
        // The request repeats the training input and its conditions.
        var result = await unit.ExecuteAsync(BuildRequest(unitId));

        // The reading must go through the common result envelope.
        Assert.True(result.IsSuccess, result.ErrorMessage);

        // The block's answer itself is given out for further assertions.
        return result.Value!;
    }

    // One and the same request for all the readings: only the block's name changes.
    private static LogicalUnitRequest<string> BuildRequest(string unitId)
    {
        // The question, the conditions and the features repeat the winning training row.
        return new LogicalUnitRequest<string>(
            "run-knn-default-answer-ownership",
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

    // The literal expected values of one answer of the trained block. This is
    // the shared ownership oracle: it is used both by the positive checks and by
    // the negative control of a substituted reference.
    private static void AssertExpectedAnswer(LogicalUnitResult<RouteAnswer> answer)
    {
        // The former answer: the destination is written out literally.
        Assert.Equal(ExpectedDestination, answer.Output.Destination);

        // The former answer: the list of steps is written out literally and in its own order.
        Assert.Equal(["validate-token", "check-scope", "return-verdict"], answer.Output.Steps);

        // The fingerprint of the answer's own value in full, as one string.
        Assert.Equal(ExpectedFingerprint, answer.Output.Fingerprint);
    }
}
