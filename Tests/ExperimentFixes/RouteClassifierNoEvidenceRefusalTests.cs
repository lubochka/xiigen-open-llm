// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the change FIX-RF05, an early typed refusal in the trained
// overload of the route classifier of project 29. The source of the work order is the fifth row
// of the queue of targeted repairs (the plan file "108. The targeted repair plan after
// the check of the transfers", 1 November 2026), its first small change.
//
// What is checked here, in human terms. The route classifier decides to which
// of five topics a request belongs, and does it by a set of numeric features:
// it finds the most similar learned lessons and votes with their topics. The question is simple:
// what does it answer when the input has NOT a single feature.
//
// What was broken. There was exactly one check: whether the classifier is trained. A request
// without features went right into the neighbour search, and the dissimilarity measure gives an empty
// request EXACTLY ONE to each lesson: there are zero common features, the union
// equals the size of the lesson. All the distances came out equal, the ordering in this
// environment is stable, so the selection took the first stored rows of the memory and
// the voting returned the topic of the FIRST stored lesson. And it returned it as a
// SUCCESS, without a single sign that the decision is based on nothing. On the
// actual product lessons this is measured: the answer was "error" (BUG),
// simply because the lesson about an error is stored first. An absent array, instead of
// that, threw an exception from the construction of the set, which violates the first rule
// of the project: for business logic do not throw but return a refusal.
//
// What it became. A refusal with the named code "there is no evidence for a decision" is given out
// BEFORE the neighbour search, and an absent array receives the same refusal instead of an
// exception.
//
// THE SECOND HALF, added on 1 November 2026 by the same work order of the owner. The same
// refusal is given out with zero similarity too: when the BEST, that is, the smallest
// distance equals one, not one learned lesson shares a single
// feature with the request. This is the product-reachable half of the same defect: an empty and an
// absent profile are cut off by the consumer itself with its guard of a non-empty
// profile, while a request with unknown features passes this guard. One here is
// not a tuned threshold but the definition of an empty intersection, and the measure
// never goes above one; a general threshold of closeness stays separate unmeasured work.
// It is precisely the smallest distance that is compared: if the first one is compared, the refusal
// will fire wrongly on a request whose first lesson simply does not intersect.
//
// Why the order of the two checks is fixed separately here. Being untrained
// is checked first, as before. If the order is changed, an untrained
// classifier with an empty request will begin to answer with the new code instead of the former
// "not trained", that is, the change would silently alter an already accepted answer. A separate case
// of the check below guards this.
//
// What this coverage does NOT prove, and why exactly so.
// First: the third case of the same change, two sets without features, to which the measure
// formerly gave a distance of zero, that is, a perfect match, CANNOT be checked
// here. The measure is private, and after the early refusal this case is not reachable from the trained
// overload at all. It is proven by a checkable program next to it
// (`oracle-route-classifier-no-evidence.ps1`, panel 2), and this is said directly and
// not passed over in silence.
// Second: the remainder that the change does NOT repair is deliberately NOT fixed here
// by an assertion. A request with features none of which occurs in
// any lesson gives the same equal distances and the same topic of the first lesson.
// Fixing this by an assertion would mean declaring a broken invariant
// right, which is forbidden by the project rules. The fact is measured by the checkable
// program (panel 7) and recorded as a separate work item in the register.
// Third: this is a repair of recognition at the boundary of the node. The quality of routing on
// a live corpus, time and memory are not measured here.
// Fourth, about the second half: the price of this change is NOT measured here. The second
// half changes the product answer, so what exactly the refusal turns into, that is,
// which branch of the consumer's deterministic chain fires and which
// topic, confidence and arguments come out, is measured by a second checkable program
// (`oracle-route-classifier-zero-similarity.ps1`, panel 3) with a verbatim transfer
// of the consumer's chain. Only the refusal of the classifier itself is fixed here.
// Fifth: the control panel below shows that the answer to a request with an intersection
// did not change, but it does NOT prove that this answer makes sense. It is measured in the second
// checkable program: with five neighbours and seven lessons the vote is not weighted by
// distance, so seven requests out of the nine control ones receive one and the same
// topic "error", including requests that are word for word equal to lessons of other topics. This is a separate
// family of defects, not touched by the change.

using SemanticCompiler29;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class RouteClassifierNoEvidenceRefusalTests
{
    // The refusal code assigned by the work order: there is nothing to base a decision on.
    private const string NoEvidenceCode = "NO_EVIDENCE_FOR_DECISION";

    // The former refusal code of an untrained classifier: it must be preserved.
    private const string NotTrainedCode = "NOT_TRAINED";

    // The number of neighbours on the product path: this is how many the compatibility shell
    // of project 12 sets by default (12.SemanticCompiler/Routing/RouteClassifier.cs,
    // line 15), and the topic classification unit of project 23 creates it without an argument.
    private const int ProductionNeighbours = 5;

    // THE MAIN CASE. A request without features must receive a named refusal and not
    // the topic of the first stored lesson. With the former rule there was a success with the topic
    // "error" here.
    [Fact]
    public void EmptyProfile_GetsNamedRefusal_NotTheLabelOfTheFirstLesson()
    {
        // A classifier with the product number of neighbours and the actual product lessons.
        var classifier = TrainedOnSeededLessons();

        // Reading the answer to a request that has not a single feature. The type
        // of the array is named explicitly: the classifier has a second overload by
        // string words, and an empty set without a type would be ambiguous.
        var answer = classifier.Classify(Array.Empty<int>());

        // The expectations are written out literally: precisely a refusal and precisely with the assigned code.
        Assert.False(answer.IsSuccess, "Запрос без признаков не должен давать успешный ответ.");
        Assert.Equal(NoEvidenceCode, answer.ErrorCode);
    }

    // THE SECOND CASE OF THE CHANGE. An absent feature array must receive the same
    // refusal and not throw an exception: the project rule forbids throwing for
    // business logic.
    [Fact]
    public void MissingProfile_GetsNamedRefusal_InsteadOfThrowing()
    {
        // The same trained classifier.
        var classifier = TrainedOnSeededLessons();

        // Reading the answer to an absent feature array; the type is named explicitly for
        // the same reason: otherwise the absent value would fit both
        // overloads.
        var answer = classifier.Classify((int[])null!);

        // The expectations are written out literally: a refusal with the same code, without an exception.
        Assert.False(answer.IsSuccess, "Отсутствующий массив признаков не должен давать успешный ответ.");
        Assert.Equal(NoEvidenceCode, answer.ErrorCode);
    }

    // THE CONTROL OF THE ORDER OF THE CHECKS. An untrained classifier must answer
    // with the former code "not trained" even on an empty request: if the order of the two
    // checks is changed, this case will fail.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UntrainedClassifier_KeepsTheOldNotTrainedCode(bool emptyInsteadOfMissing)
    {
        // A classifier without a single lesson.
        var classifier = NewClassifier(ProductionNeighbours);

        // Both unfit inputs are given by one case of the check: an empty one and an
        // absent one. The type of the array is named explicitly in both branches of the choice.
        var answer = classifier.Classify(emptyInsteadOfMissing ? Array.Empty<int>() : (int[])null!);

        // The expectation is written out literally: the former code and not the new one.
        Assert.False(answer.IsSuccess);
        Assert.Equal(NotTrainedCode, answer.ErrorCode);
    }

    // THE MAIN CASE OF THE SECOND HALF. A request with features that are not in a single
    // lesson must receive the same named refusal. With the former rule there was
    // a success with the topic "error" here, the topic of the first stored lesson.
    [Theory]
    [InlineData(6)]
    [InlineData(11)]
    [InlineData(20)]
    public void ProfileWithoutAnySharedFeature_GetsNamedRefusal(int unknownSlot)
    {
        // The same trained classifier on the actual product lessons.
        var classifier = TrainedOnSeededLessons();

        // A feature that is in none of the seven lessons: the intersection is empty.
        var answer = classifier.Classify(new[] { unknownSlot });

        // The expectations are written out literally: a refusal and the same assigned code.
        Assert.False(answer.IsSuccess, "Запрос без общих признаков не должен давать успешный ответ.");
        Assert.Equal(NoEvidenceCode, answer.ErrorCode);
    }

    // THE CONTROL OF THE BEST AND NOT THE FIRST DISTANCE. With this request the first lesson
    // of the memory shares not a single feature, while the sixth one shares all three. If
    // the first distance is compared instead of the smallest one, there will be a wrong
    // refusal here: it is precisely this case that guards the choice of the "best distance".
    [Fact]
    public void ProfileSharingFeaturesOnlyWithALaterLesson_StillAnswers()
    {
        // The same trained classifier.
        var classifier = TrainedOnSeededLessons();

        // The feature set of the sixth lesson: the first lesson does not intersect with it.
        var answer = classifier.Classify(new[] { 12, 13, 14 });

        // The expectation is written out literally: this is a success and not a refusal.
        Assert.True(answer.IsSuccess, $"Запрос с общими признаками не должен отказывать, код отказа «{answer.ErrorCode}».");
    }

    // THE CONTROL OF THE UNTOUCHED PATH. A request that has a common feature with a
    // learned lesson must answer exactly as before the change. If the early refusal
    // touched a valid input, this case would fail.
    [Fact]
    public void ProfileWithOverlap_AnswersExactlyAsBefore()
    {
        // The same trained classifier.
        var classifier = TrainedOnSeededLessons();

        // The request matches the features of the second product lesson about an error;
        // the type of the array is named explicitly, as in the other cases of this file.
        var answer = classifier.Classify(new[] { 1 });

        // The expectation is written out literally and not taken from the answer itself.
        Assert.True(answer.IsSuccess, $"Годный запрос не должен отказывать, код отказа «{answer.ErrorCode}».");
        Assert.Equal(Domain.BUG, answer.Value);
    }

    // THE REACHABILITY OF THE CHANGE FOR THE ONLY CALLER. In the whole repository the trained overload
    // is called by exactly one side, the compatibility shell of project
    // 12 (its line 35), and it carries the refusal code over as it is. This case
    // checks that the new refusal is really visible to the caller and does not get lost
    // at the boundary of the two projects.
    [Fact]
    public void CompatibilityWrapper_PassesTheNamedRefusalThrough()
    {
        // The compatibility shell creates the canonical classifier itself.
        var wrapper = new SemanticCompiler.RouteClassifier(k: ProductionNeighbours);

        // The same actual product lessons are passed to the canon through the shell.
        wrapper.Train(SeededLessons());

        // Reading the shell's answer to a request without features. The shell has no second
        // overload by words, but the type is named explicitly for uniformity.
        var answer = wrapper.Classify(Array.Empty<int>());

        // The expectations are written out literally: a refusal and the same code as in the canon.
        Assert.False(answer.IsSuccess, "Оболочка не должна превращать отказ канона в успех.");
        Assert.Equal(NoEvidenceCode, answer.ErrorCode);
    }

    // The actual lessons with which the product seeds this classifier. The source is
    // 21.AgentInfrastructure/Logical/PromptDomainClassifier.cs, lines 79-87.
    // The order of the rows matters: it is what determined whose topic was given out for an empty
    // request before the change, so it is preserved verbatim.
    private static IReadOnlyList<(int[] Predicates, Domain Domain)> SeededLessons() =>
    [
        (new[] { 0, 1, 2 }, Domain.BUG),
        (new[] { 1 }, Domain.BUG),
        (new[] { 5, 8, 9, 10, 19 }, Domain.PLAN),
        (new[] { 0, 2 }, Domain.ARCH),
        (new[] { 0, 2, 3, 4, 21 }, Domain.ARCH),
        (new[] { 12, 13, 14 }, Domain.CODE_Q),
        (new[] { 5, 7 }, Domain.REFACTOR)
    ];

    // The canonical classifier trained with the actual product lessons.
    private static RouteClassifier TrainedOnSeededLessons()
    {
        // A classifier with the product number of neighbours.
        var classifier = NewClassifier(ProductionNeighbours);

        // Accepting the batch: the training here is real and not a substitution of a memory field.
        classifier.Train(SeededLessons());

        return classifier;
    }

    // Assembling the canonical classifier with an empty storage and an empty journal:
    // the check needs only the answer, there is nothing to save or write.
    private static RouteClassifier NewClassifier(int k) =>
        new(new NoopCompilerStorage(), new NoopCompilerEventLogger(), k);

    // An empty storage: the classifier needs it by the common design of the project's
    // services, not one check here saves anything.
    private sealed class NoopCompilerStorage : ICompilerStorage
    {
        // Saving does nothing: the check has nothing to store between calls.
        public void Save(string key, PipelineOutput output)
        {
        }

        // Reading always answers "there is nothing": there were no saves.
        public PipelineOutput? Load(string key) => null;
    }

    // An empty event journal: the check does not need audit records.
    private sealed class NoopCompilerEventLogger : ICompilerEventLogger
    {
        // Recording an event does nothing.
        public void Log(StandardEvent evt)
        {
        }
    }
}
