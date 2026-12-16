// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the intake of the request feature carrier by a trained nearest-neighbour
// memory (transfer card "Do not lose features when reading
// a trained KNN memory", number 126 in the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments; the work item "Request features reach the KNN
// without loss", number 143 of the register of the same folder).
//
// What is checked here, in human terms. A trained nearest-neighbour memory
// receives a question and together with it the request features, short marks about
// what exactly is asked to be done. These features take up the second half of the request
// vector, that is, they directly influence the choice of the nearest lesson. The question is simple:
// do the features reach the memory if the calling side passed them in any
// legitimate way: as an array, a list or a read-only collection.
//
// What was broken. Reading the features accepted exactly one carrier, an array
// of strings. The same values in a list or in a read-only collection were SILENTLY
// turned into an empty set: the answer was given out as successful, the features were
// lost meanwhile, and neither the calling side nor the log learned of it.
// Separately, the diagnostics of unfit input was lost too: a null element inside
// an array brought the reading down with a nameless "inference failure" error, while the same
// null element inside a list disappeared together with all the features and gave
// a successful answer. A quiet loss of data instead of a refusal is a logical error
// of diagnostics, not an inconvenience.
//
// How this is proved. One shared trained memory for the whole class: one
// real training pass on eight lessons of one topic, the orchestration of work
// with code. After that only standard reading through the ordinary public entry
// ExecuteAsync; the experimental reader of the past experiment is NOT transferred here
// and is not considered a product. The main check compares the answer on a list and on
// a read-only collection with the answer on an array of THE SAME trained
// object: the route, the steps, the evidence references,
// the confidence and the warnings must match. The expected route and steps are written out literally
// from the lesson set, not read from the answer itself.
//
// The budget of this class. Exactly one training on eight lessons, one nested
// fitting of the vocabulary of word pieces and one building of the neighbour index;
// thirty-five readings of the answer, eight of them early refusals. Not a single supervised
// training, not a single preference pair, not a single restoration of a state.
//
// What this coverage does NOT prove. It does not prove a growth of accuracy: the route
// and the steps are right both before the change and after it, and what is fixed is precisely the preservation
// of the features and the clarity of the refusal. It does not prove a cold restoration
// of the memory from a saved state: this block has no reading of a state
// of its own, and one live object is trained here. It does not prove
// the connection of the block to the ordinary product route of the application: the full path
// from a prompt to an answer stays open with another owner, and no
// test object closes it. The confidence here is a scale of the neighbour's
// closeness, not the probability that the answer is right.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Collections;
using System.Collections.ObjectModel;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// The answer of the topic "orchestration of work with code" belongs to this coverage, not
// to the product: a route and a mutable array of steps, as in the original experiment.
internal sealed record OrchestrationAnswer(string Route, string[] Steps);

// One lesson of the assigned set: the identity, the input, the route and the order of the steps.
internal sealed record CarrierLesson(string Id, string Input, string Route, string[] Steps);

// The shared trained memory for the whole class of checks. It is created exactly once,
// so there is one training in the class, not one for each check.
public sealed class KnnPredicateCarrierLearningFixture
{
    // The subject topic of the training: the orchestration of work with code.
    internal const string DomainTag = "orchestration-order";

    // The identity of the trainable block and its role among the logical units.
    internal const string UnitId = "p108-carrier-unit";
    internal const string UnitRole = "orchestration-order-selector";

    // The signature of the product source file at the card's slice: if the file
    // changes, the mismatch is visible at once and the line numbers are not applied blindly.
    internal const string SourceSha256 = "3dfc1e9f40f0800e6cb8b431efc1609dbce1d08a9fc35d1e8a5ea298b2b5d70a";

    // The eight lessons of the set "U-OR", word for word from the source of experiment P108
    // (experiments-v2/RP01-MICRO/P10801/Program.cs, lines 169–180).
    internal static readonly CarrierLesson[] Lessons =
    [
        new("u1", "review code then implement change", "review-first", ["review", "implement"]),
        new("u2", "inspect code then implement change", "review-first", ["review", "implement"]),
        new("u3", "review module before editing it", "review-first", ["review", "implement"]),
        new("u4", "inspect module before editing it", "review-first", ["review", "implement"]),
        new("u5", "implement change then review code", "build-first", ["implement", "review"]),
        new("u6", "implement change then inspect code", "build-first", ["implement", "review"]),
        new("u7", "edit module before reviewing it", "build-first", ["implement", "review"]),
        new("u8", "edit module before inspecting it", "build-first", ["implement", "review"])
    ];

    // The four exam inputs of the set "U-OR", word for word from the same
    // source (lines 224–229). They are not part of the training.
    internal static readonly CarrierLesson[] Exams =
    [
        new("e1", "review code before implementing change", "review-first", ["review", "implement"]),
        new("e2", "inspect code before implementing change", "review-first", ["review", "implement"]),
        new("e3", "implement change before reviewing code", "build-first", ["implement", "review"]),
        new("e4", "implement change before inspecting code", "build-first", ["implement", "review"])
    ];

    // The trained block shared by all the checks of the class.
    internal KnnLogicalUnit<string, OrchestrationAnswer> Unit { get; }

    // One training for the whole class: eight lessons in one batch.
    public KnnPredicateCarrierLearningFixture()
    {
        // The answer type is mutable, so the ownership policy is passed explicitly:
        // the memory copies the route and the array of steps both on intake and on output.
        var answerPolicy = KnnAnswerSnapshot.FromCopy<OrchestrationAnswer>(
            answer => new OrchestrationAnswer(answer.Route, (string[])answer.Steps.Clone()));

        // The identities of a lesson's features are its order of steps, as in the experiment.
        var examples = Lessons
            .Select(lesson => new LogicalKnnTrainingExample<string, OrchestrationAnswer>(
                lesson.Id,
                lesson.Input,
                new OrchestrationAnswer(lesson.Route, (string[])lesson.Steps.Clone()),
                (string[])lesson.Steps.Clone(),
                [DomainTag],
                [lesson.Id + "-ev"]))
            .ToList();

        // One real training pass: dimension 64, one neighbour, threshold 0.
        var trained = KnnLogicalUnit<string, OrchestrationAnswer>.Train(
            UnitId,
            UnitRole,
            DomainTag,
            examples,
            input => input,
            answerPolicy,
            vectorDimensions: 64,
            k: 1,
            lessonRequestConfidenceThreshold: 0.0);

        // A training refusal stops the class right here and does not pretend to be a memory.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        Unit = trained.Value!;
    }
}

public sealed class KnnPredicateCarrierLearningTests(KnnPredicateCarrierLearningFixture fixture)
    : IClassFixture<KnnPredicateCarrierLearningFixture>
{
    // The shared trained memory of the class: it must not be substituted inside the checks.
    private readonly KnnLogicalUnit<string, OrchestrationAnswer> _unit = fixture.Unit;

    // PC-LEARNED. The acquired knowledge is non-zero: all eight lessons give their own
    // full right answer, whereas a constant label does not pass.
    // Eight readings of the answer.
    [Fact]
    public async Task PcLearned_AllEightLessonsAnswerFully_AndConstantLabelFails()
    {
        // A counter of the fully right answers of the trained memory.
        var trainedCorrect = 0;

        foreach (var lesson in KnnPredicateCarrierLearningFixture.Lessons)
        {
            // The features of the lesson are passed as a legitimate array of strings.
            var answer = await ReadAsync(lesson.Input, true, (string[])lesson.Steps.Clone());

            // The reading must go through the common result envelope.
            Assert.True(answer.IsSuccess, answer.ErrorMessage);

            // The expectations are written out literally from the lesson set, not from the answer.
            Assert.Equal(lesson.Route, answer.Value!.Output.Route);
            Assert.Equal(lesson.Steps, answer.Value!.Output.Steps);

            // A full right answer is the route AND all the steps together.
            trainedCorrect++;
        }

        // The trained memory answers fully right on all eight lessons.
        Assert.Equal(8, trainedCorrect);

        // A degenerate constant label is counted without a single access to the memory:
        // the set has four lessons of one route and four of the other.
        var constantLabelCorrect = KnnPredicateCarrierLearningFixture.Lessons
            .Count(lesson => string.Equals(lesson.Route, "review-first", StringComparison.Ordinal));

        // The constant label gives 4 out of 8 and so does not explain the result of the memory.
        Assert.Equal(4, constantLabelCorrect);
        Assert.True(trainedCorrect > constantLabelCorrect);
    }

    // PC-CARRIERS. The main law of the transfer: an array, a list and a read-only
    // collection with THE SAME values give the same request and therefore
    // the same answer of the same trained object. Twelve readings of the answer.
    [Fact]
    public async Task PcCarriers_ListAndReadOnlyCollection_AnswerExactlyLikeTheArray()
    {
        // A counter of the fully right answers over all the carriers.
        var correct = 0;

        foreach (var exam in KnnPredicateCarrierLearningFixture.Exams)
        {
            // The features of the exam are set by separate literals, the reference steps
            // are not passed into building the request.
            var predicates = PredicatesFor(exam.Id);

            // The array carrier of the same trained object is the independent sample
            // of comparison for the two other carriers.
            var viaArray = await ReadAsync(exam.Input, true, predicates.ToArray());
            Assert.True(viaArray.IsSuccess, viaArray.ErrorMessage);

            // The list carrier: a separate real run-time type.
            var viaList = await ReadAsync(exam.Input, true, new List<string>(predicates));
            Assert.True(viaList.IsSuccess, viaList.ErrorMessage);

            // The "read-only collection" carrier: a separate type too.
            var viaReadOnly = await ReadAsync(
                exam.Input,
                true,
                new ReadOnlyCollection<string>(new List<string>(predicates)));
            Assert.True(viaReadOnly.IsSuccess, viaReadOnly.ErrorMessage);

            // The literal reference of the route and of the steps for all three carriers.
            foreach (var answer in new[] { viaArray.Value!, viaList.Value!, viaReadOnly.Value! })
            {
                Assert.Equal(exam.Route, answer.Output.Route);
                Assert.Equal(exam.Steps, answer.Output.Steps);
                correct++;
            }

            // The list must give exactly the same answer as the array of the same object.
            AssertSameAnswer(viaArray.Value!, viaList.Value!, exam.Id + ": список против массива");

            // And the read-only collection must give the same answer too.
            AssertSameAnswer(viaArray.Value!, viaReadOnly.Value!, exam.Id + ": закрытая коллекция против массива");
        }

        // Twelve fully right answers: four inputs times three carriers.
        Assert.Equal(12, correct);
    }

    // PC-NULL-ITEM. A null element inside any of the three carriers is
    // unfit input, and the refusal names both the carrier and the place of the element and does not
    // hide the loss of features behind a successful answer. Three readings of the answer.
    [Fact]
    public async Task PcNullItem_IsRefusedByNameAndIndex_ForAllThreeCarriers()
    {
        // The first exam input; the second element of the features is null.
        var exam = KnnPredicateCarrierLearningFixture.Exams[0];

        // The array carrier with a null at place number one.
        var viaArray = await ReadAsync(exam.Input, true, new[] { "review", null! });
        AssertNullElementRefusal(viaArray, 1, "массив строк");

        // The list carrier with a null at the same place.
        var viaList = await ReadAsync(exam.Input, true, new List<string> { "review", null! });
        AssertNullElementRefusal(viaList, 1, "список строк");

        // The "read-only collection" carrier with a null at the same place.
        var viaReadOnly = await ReadAsync(
            exam.Input,
            true,
            new ReadOnlyCollection<string>(new List<string> { "review", null! }));
        AssertNullElementRefusal(viaReadOnly, 1, "закрытая от записи коллекция строк");
    }

    // PC-ABSENT. A legitimate absence of features keeps the former behaviour:
    // an absent key, a null value, an empty array and an array of one
    // whitespace string mean one and the same thing. Four readings of the answer.
    [Fact]
    public async Task PcAbsent_FourLawfulWaysToSendNoPredicates_StayCompatible()
    {
        // The first exam input, whose route is known literally.
        var exam = KnnPredicateCarrierLearningFixture.Exams[0];

        // There is no feature key in the metadata at all.
        var absentKey = await ReadAsync(exam.Input, false, null);
        Assert.True(absentKey.IsSuccess, absentKey.ErrorMessage);

        // The key is there, but the value is null: this is still an absence of data.
        var nullValue = await ReadAsync(exam.Input, true, null);
        Assert.True(nullValue.IsSuccess, nullValue.ErrorMessage);

        // An empty array of features is permissible and is not a refusal.
        var emptyArray = await ReadAsync(exam.Input, true, Array.Empty<string>());
        Assert.True(emptyArray.IsSuccess, emptyArray.ErrorMessage);

        // An array of one whitespace string is discarded by the former normalisation.
        var blankOnly = await ReadAsync(exam.Input, true, new[] { "   " });
        Assert.True(blankOnly.IsSuccess, blankOnly.ErrorMessage);

        // The literal route is known in advance and does not depend on the features.
        Assert.Equal(exam.Route, absentKey.Value!.Output.Route);

        // All four legitimate ways of "there are no features" give one and the same answer.
        AssertSameAnswer(absentKey.Value!, nullValue.Value!, "значение-пустышка против отсутствующего ключа");
        AssertSameAnswer(absentKey.Value!, emptyArray.Value!, "пустой массив против отсутствующего ключа");
        AssertSameAnswer(absentKey.Value!, blankOnly.Value!, "пробельная строка против отсутствующего ключа");
    }

    // PC-UNSUPPORTED. An unsupported carrier ends the call with a named
    // refusal: neither a whole string nor an array of numbers becomes a list of strings.
    // Two readings of the answer.
    [Fact]
    public async Task PcUnsupported_SingleStringAndIntArray_AreRefusedByName()
    {
        // The first exam input.
        var exam = KnnPredicateCarrierLearningFixture.Exams[0];

        // A whole string is a sequence of letters, not of features.
        var viaBareString = await ReadAsync(exam.Input, true, "review");
        Assert.False(viaBareString.IsSuccess);
        Assert.Equal("PREDICATE_IDS_CARRIER_UNSUPPORTED", viaBareString.ErrorCode);
        Assert.Contains(typeof(string).FullName!, viaBareString.ErrorMessage);

        // An array of numbers is not turned into features by conversion to text.
        var viaIntArray = await ReadAsync(exam.Input, true, new[] { 1, 2 });
        Assert.False(viaIntArray.IsSuccess);
        Assert.Equal("PREDICATE_IDS_CARRIER_UNSUPPORTED", viaIntArray.ErrorCode);
        Assert.Contains(typeof(int[]).FullName!, viaIntArray.ErrorMessage);
    }

    // PC-OWNERSHIP. The request takes its own copy of the sequence:
    // a later edit of the list by the calling side changes neither the trained memory
    // nor the former answer. Two readings of the answer.
    [Fact]
    public async Task PcOwnership_CallerMutatesItsListAfterTheRead_MemoryAndAnswerStayPut()
    {
        // The first exam input and its features as separate literals.
        var exam = KnnPredicateCarrierLearningFixture.Exams[0];
        var callerList = new List<string>(PredicatesFor(exam.Id));

        // The first reading: the features came as a list of the calling side.
        var viaList = await ReadAsync(exam.Input, true, callerList);
        Assert.True(viaList.IsSuccess, viaList.ErrorMessage);
        Assert.Equal(exam.Route, viaList.Value!.Output.Route);
        Assert.Equal(exam.Steps, viaList.Value!.Output.Steps);

        // An attack from the input side: the calling side corrupts its list
        // already AFTER the answer was read, right in the same cells.
        callerList[0] = "СЛОМАНО-ПРИЗНАК";
        callerList.Add("СЛОМАНО-ДОБАВЛЕНО");

        // The second reading: the same input, the same original values as a fresh array.
        // Between the attack and the reading there is neither training nor a rebuilding of the index.
        var viaFreshArray = await ReadAsync(exam.Input, true, PredicatesFor(exam.Id).ToArray());
        Assert.True(viaFreshArray.IsSuccess, viaFreshArray.ErrorMessage);

        // The trained memory and the answer are as before: the corruption of the list did not leak anywhere.
        AssertSameAnswer(viaList.Value!, viaFreshArray.Value!, "свежий массив после порчи списка");

        // The answer shares the array of features neither with the calling side nor with the previous
        // answer: these are separate objects, not one shared cell.
        Assert.NotSame(viaList.Value!.PredicateIds, viaFreshArray.Value!.PredicateIds);
        Assert.DoesNotContain("СЛОМАНО-ПРИЗНАК", viaFreshArray.Value!.PredicateIds);
    }

    // PC-EARLY-REFUSAL. The former early refusals stay first: a cancelled
    // cancellation token and an absent input answer with their own codes even
    // when the feature carrier is known to be unfit. Two readings of the answer.
    [Fact]
    public async Task PcEarlyRefusal_CancelledAndMissingInput_KeepTheirOwnCodes()
    {
        // The first exam input.
        var exam = KnnPredicateCarrierLearningFixture.Exams[0];

        // The cancellation token is cancelled in advance.
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        // The cancellation must overtake the new check of the feature carrier.
        var afterCancel = await _unit.ExecuteAsync(
            BuildRequest(exam.Input, true, new[] { 1, 2 }),
            cancelled.Token);
        Assert.False(afterCancel.IsSuccess);
        Assert.Equal("CANCELLED", afterCancel.ErrorCode);

        // An absent input must overtake the check of the feature carrier too.
        var withoutInput = await _unit.ExecuteAsync(BuildRequest(null!, true, new[] { 1, 2 }));
        Assert.False(withoutInput.IsSuccess);
        Assert.Equal("INPUT_REQUIRED", withoutInput.ErrorCode);
    }

    // PC-ENUMERATION. The sequence is enumerated exactly once, and
    // an exception during the enumeration stays a refusal of the former envelope and does not
    // turn into a partial successful answer. Two readings of the answer.
    [Fact]
    public async Task PcEnumeration_OneShotSequenceIsReadOnce_AndThrowingSequenceRefuses()
    {
        // The first exam input and its features as separate literals.
        var exam = KnnPredicateCarrierLearningFixture.Exams[0];

        // A single-use sequence: a second enumeration brings itself down.
        var oneShot = new OneShotPredicateSequence(PredicatesFor(exam.Id));
        var viaOneShot = await ReadAsync(exam.Input, true, oneShot);

        // One pass is enough, so the reading is successful and the answer is right.
        Assert.True(viaOneShot.IsSuccess, viaOneShot.ErrorMessage);
        Assert.Equal(exam.Route, viaOneShot.Value!.Output.Route);
        Assert.Equal(exam.Steps, viaOneShot.Value!.Output.Steps);

        // The direct proof of a single use: it was enumerated exactly once.
        Assert.Equal(1, oneShot.EnumerationCount);

        // The second sequence breaks off with an exception on the second element.
        var throwing = await ReadAsync(exam.Input, true, new ThrowingPredicateSequence());

        // This is the former refusal of the inference envelope, not a partial successful answer.
        Assert.False(throwing.IsSuccess);
        Assert.Equal("KNN_LOGICAL_UNIT_INFERENCE_FAILED", throwing.ErrorCode);
    }

    // The request features as separate literals: the reference steps of the exam
    // are not passed into building the request, otherwise the reference would prompt the answer.
    private static string[] PredicatesFor(string examId)
    {
        // The first two exams ask for an inspection first, then an edit.
        if (string.Equals(examId, "e1", StringComparison.Ordinal)
            || string.Equals(examId, "e2", StringComparison.Ordinal))
            return ["review", "implement"];

        // The other two ask for an edit first, then an inspection.
        return ["implement", "review"];
    }

    // One standard request to the trained memory through the ordinary public entry.
    private Task<OperationResult<LogicalUnitResult<OrchestrationAnswer>>> ReadAsync(
        string input,
        bool keyPresent,
        object? predicateValue)
    {
        // The cancellation token is not cancelled: the early refusals are checked separately.
        return _unit.ExecuteAsync(BuildRequest(input, keyPresent, predicateValue));
    }

    // Assemble the request envelope with the needed feature carrier or without the key at all.
    private static LogicalUnitRequest<string> BuildRequest(
        string input,
        bool keyPresent,
        object? predicateValue)
    {
        // The metadata are assembled separately in order to distinguish an absent key from
        // a present key with a null value.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal);
        if (keyPresent)
            metadata["predicate_ids"] = predicateValue!;

        // The flags of the low confidence evaluation are off, so there are no warnings.
        return new LogicalUnitRequest<string>(
            "run-p108-carrier",
            KnnPredicateCarrierLearningFixture.UnitId,
            KnnPredicateCarrierLearningFixture.UnitRole,
            KnnPredicateCarrierLearningFixture.DomainTag,
            input,
            new LogicalExecutionFlags(),
            metadata);
    }

    // The two answers must match entirely: the route, the steps, the references, the confidence and
    // the warnings. It is exactly here that the loss of features in another carrier is visible.
    private static void AssertSameAnswer(
        LogicalUnitResult<OrchestrationAnswer> expected,
        LogicalUnitResult<OrchestrationAnswer> actual,
        string because)
    {
        // The route and the order of the steps match.
        Assert.Equal(expected.Output.Route, actual.Output.Route);
        Assert.Equal(expected.Output.Steps, actual.Output.Steps);

        // The evidence references point to the same neighbour.
        Assert.Equal(expected.EvidenceIds, actual.EvidenceIds);

        // The confidence is the same scale of closeness: a divergence means another request
        // vector, that is, lost features.
        Assert.True(
            expected.Confidence == actual.Confidence,
            $"{because}: уверенность {actual.Confidence} вместо {expected.Confidence} — вектор запроса отличается, признаки потеряны.");

        // The warnings and the features of the chosen neighbour match too.
        Assert.Equal(expected.Warnings, actual.Warnings);
        Assert.Equal(expected.PredicateIds, actual.PredicateIds);
    }

    // A refusal on a null element names the code, the place of the element and the carrier.
    private static void AssertNullElementRefusal(
        OperationResult<LogicalUnitResult<OrchestrationAnswer>> result,
        int expectedIndex,
        string carrierName)
    {
        // A successful answer here would be a quiet loss of features.
        Assert.False(result.IsSuccess, $"{carrierName}: ожидался отказ, а чтение вернуло успешный ответ.");

        // The refusal code is a named one, not the general "inference failure".
        Assert.Equal("PREDICATE_IDS_NULL_ELEMENT", result.ErrorCode);

        // The message names the place of the unfit element.
        Assert.Contains($"index {expectedIndex}", result.ErrorMessage);
    }

    // A single-use sequence of features: it counts the enumerations and brings down
    // the second one, so a repeated reading of the input cannot be hidden.
    private sealed class OneShotPredicateSequence(IReadOnlyList<string> values) : IEnumerable<string>
    {
        // How many times the sequence was asked for an enumerator.
        public int EnumerationCount { get; private set; }

        // Give out an enumerator and remember the access.
        public IEnumerator<string> GetEnumerator()
        {
            // Each access is counted before the enumerator is given out.
            EnumerationCount++;

            // A second access is not allowed: the source is single-use.
            if (EnumerationCount > 1)
                throw new InvalidOperationException("Эта последовательность признаков одноразовая и уже прочитана.");

            // The values are given as they are, without a copy of its own.
            return values.GetEnumerator();
        }

        // The old non-generic entry leads to the very same enumerator.
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    // A sequence that breaks off with an exception already during the enumeration.
    private sealed class ThrowingPredicateSequence : IEnumerable<string>
    {
        // The enumerator gives the first element and fails on the second.
        public IEnumerator<string> GetEnumerator() => Iterate();

        // The source of features breaks off after the first value.
        private static IEnumerator<string> Iterate()
        {
            // The first value still comes normally.
            yield return "review";

            // The second value can no longer be obtained: the source broke off.
            throw new InvalidOperationException("Источник признаков оборвался на втором элементе.");
        }

        // The old non-generic entry leads to the very same enumerator.
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
