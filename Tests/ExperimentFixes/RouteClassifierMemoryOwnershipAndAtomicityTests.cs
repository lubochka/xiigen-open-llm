// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of two invariants of the memory of the CANONICAL REQUEST
// ROUTER (the file 29.SemanticCompiler/Routing/RouteClassifier.cs): "the memory
// belongs to the router" and "a refusal of a new batch preserves the accepted memory".
//
// What is checked here, in human terms. By the features of a request the request router
// decides to which area the task belongs: an error, a plan, an architecture, a
// question about the code, a rework. It is taught by a batch of lessons: each lesson is
// an array of features plus the right label of the area. These checks have exactly
// two questions. The first: whose is this memory after training, the router's or that of the one
// who passed the batch. The second: what happens to the already accepted memory if
// a new batch turns out to be unfit.
//
// What was broken. The former acceptance of a batch consisted of two lines: first
// "clear the table", then "add the passed lessons to it". Hence both troubles
// at once. The first: the caller's feature arrays THEMSELVES went into the table
// and not their copies, so any later change of these arrays from outside silently
// changed the trained memory: after such a change one and the same request
// began to be answered with another area. The second: the clearing went BEFORE the parsing of the new
// batch, so an unfit batch found the memory already empty: one unsuccessful
// training call erased everything that the router had learned before, and the very next
// answer came as the refusal "not trained".
//
// These same two troubles were already found and closed in the neighbouring owner,
// the dataset router (22.AgentAlgorithms/Context/
// PredicateDatasetRouter.cs). There the contract of accepting a batch is right and serves
// as a proven sample; here it is exactly that contract that is transferred, to another owner.
//
// How this is proven. First the router is trained with a valid batch,
// and its answer is taken as a snapshot, by a literal expectation and not by a copy of the
// answer itself. Then exactly one harmful event happens: an outside change of a
// training array, or an unfit batch. What is required is that the answer stay the
// former one and, in the case of an unfit batch, also that the call refuse. For a break
// of the reading a controlled batch is made, which gives out the first row and throws an
// error before the end of the enumeration; its own sound variant works as a
// positive control, so that the refusal could not be blamed on the fixture itself.
//
// Sensitivity. The number of lessons is compared nowhere: what is compared is the router's ACTUAL
// answers to one and the same request. The cases are picked so that with the
// former edition of the code the answer is knowingly different: when the memory shares arrays with the
// caller, another lesson becomes the nearest neighbour and the area
// changes from "plan" to "question about the code"; and with the clearing before the parsing of a new batch
// the answer becomes the refusal "not trained".
//
// What these checks do NOT do. They do not fix a SPECIFIC type of exception:
// the contract of this work is "a refusal happens and the memory is intact" and not "the refusal
// is called so-and-so". They do not measure and do not claim any gain in the accuracy
// of recognising the area: this is a contract of memory ownership and not an improvement of quality.
// They do not prove that the trained path is ready to be connected to the public
// facade; they only remove what made such a connection unsafe.
//
// The budget of this check. Ten or so small memories of one to three lessons right in
// main memory. Not a single weight update, not a single preference pair,
// not a single access to the disk or to an external model.

using SemanticCompiler29;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class RouteClassifierMemoryOwnershipAndAtomicityTests
{
    // Exactly one nearest neighbour: the answer is wholly determined by one lesson,
    // so the comparison of "before the event" and "after the event" goes without an admixture of voting.
    private const int ExactNearestNeighbour = 1;

    // Two features common to the request and the first lesson. The numbers here are the numbers of the
    // cells of the feature profile; which ones exactly is indifferent to the router, it
    // compares the sets of numbers with each other.
    private const int SharedSlotOne = 1;
    private const int SharedSlotTwo = 2;

    // Only the second lesson has the third feature: it makes the second lesson slightly
    // farther from the request than the first one, and so the first lesson wins.
    private const int ExtraSlotThree = 3;

    // Two knowingly distant features. From outside they replace the first training
    // array: after the replacement the first lesson would have to become farther than the second one,
    // if the router's memory were really someone else's.
    private const int FarSlotFifty = 50;
    private const int FarSlotFiftyOne = 51;

    // ACCEPTANCE ITEM ONE. A foreign memory in the canonical router.
    // Two lessons, one nearest neighbour. The request first answers "plan". Then
    // the first training feature array is changed from outside. The same request must
    // still answer "plan" and not "question about the code".
    [Fact]
    public void ExternalChangeOfTheFirstLessonFeatures_DoesNotChangeTheTrainedAnswer()
    {
        // A router with one nearest neighbour: the answer will be given by exactly one lesson.
        var classifier = NewClassifier(ExactNearestNeighbour);

        // The feature array of the first lesson stays in the caller's hands:
        // it is precisely what we will change from outside after the training.
        var firstLessonFeatures = new[] { SharedSlotOne, SharedSlotTwo };

        // A batch of two lessons: the first one teaches the area "plan", the second one "question about the code".
        classifier.Train(
        [
            (firstLessonFeatures, Domain.PLAN),
            (new[] { SharedSlotOne, SharedSlotTwo, ExtraSlotThree }, Domain.CODE_Q)
        ]);

        // The request matches the features of the first lesson exactly, so it is nearer than the second one.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // A snapshot of the accepted memory: the expectation is written out literally and not taken from the answer itself.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ сразу после обучения");

        // The harmful event: the owner of the array changes it on its own side, without thinking about the router.
        firstLessonFeatures[0] = FarSlotFifty;

        // The second element is changed in the same way: now the caller's array is far from the request.
        firstLessonFeatures[1] = FarSlotFiftyOne;

        // The main requirement: the trained memory does not belong to the caller,
        // so the answer must stay the former one. With the former edition of the code the
        // memory held a REFERENCE to this array, the first lesson became farther than
        // the second one, and the answer changed to "question about the code".
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ после внешнего изменения учебного массива");
    }

    // ACCEPTANCE ITEM TWO, AN EMPTY BATCH. Training with an empty batch after an accepted
    // training must refuse, and the former answer must be preserved. For this owner an empty
    // table means "not trained", that is, a silent
    // acceptance of an empty batch is equivalent to the loss of the whole memory.
    [Fact]
    public void EmptyBatchAfterAcceptedTraining_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson of the area "plan".
        var classifier = TrainedClassifierWithPlanLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The snapshot of the accepted memory before the bad batch.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ до пустой партии");

        // An unfit batch: there are no lessons in it at all.
        var rejection = Record.Exception(() => classifier.Train([]));

        // The refusal must happen: a batch without lessons teaches nothing and cannot become a memory.
        Assert.True(rejection is not null, "Обучение пустой партией обязано отказать, а оно прошло молча.");

        // The main thing: the accepted memory survived the refusal and answers exactly as before.
        // With the former edition of the code there would be a refusal with the code "not trained" here.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ после отказа на пустой партии");
    }

    // ACCEPTANCE ITEM TWO, AN ABSENT BATCH. An empty reference is passed instead of a
    // batch: the same invariant.
    [Fact]
    public void BatchGivenAsANullReference_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson of the area "plan".
        var classifier = TrainedClassifierWithPlanLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The snapshot of the accepted memory before the bad batch.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ до отсутствующей партии");

        // A bad batch: a null reference instead of a list of lessons.
        var rejection = Record.Exception(() => classifier.Train(null!));

        // The refusal must happen: silently accepting "nothing" instead of a batch is forbidden.
        Assert.True(rejection is not null, "Обучение отсутствующей партией обязано отказать, а оно прошло молча.");

        // The accepted memory is intact: the answer is the same as before the bad batch.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ после отказа на отсутствующей партии");
    }

    // ACCEPTANCE ITEM THREE. There is a batch, but inside its only lesson there is an empty
    // reference instead of a feature array.
    [Fact]
    public void BatchWhoseLessonHasANullFeatureArray_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson of the area "plan".
        var classifier = TrainedClassifierWithPlanLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The snapshot of the accepted memory before the bad batch.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ до партии с пустой ссылкой вместо признаков");

        // An unfit batch: the lesson has no feature array, and the area label is another one,
        // that is, the acceptance of such a lesson would be noticeable at once by the answer.
        var rejection = Record.Exception(
            () => classifier.Train([(null!, Domain.CODE_Q)]));

        // The refusal must happen: a lesson without features cannot get into memory.
        Assert.True(rejection is not null, "Урок без массива признаков обязан быть отвергнут, а он был принят молча.");

        // The accepted memory is intact: the answer is the same as before the bad batch.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ после отказа на уроке без признаков");
    }

    // ACCEPTANCE ITEM FOUR. The reading of the batch breaks off halfway: the first row
    // has already been given out, the second one the source could not give. It is precisely this case that the former
    // order survived worst of all: the memory was already cleared, while the new one was accepted
    // only by half.
    [Fact]
    public void BatchThatFailsWhileBeingRead_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson of the area "plan".
        var classifier = TrainedClassifierWithPlanLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The snapshot of the accepted memory before the bad batch.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ до оборванной партии");

        // A controlled batch of two rows that breaks off after the first one.
        // The first row teaches another area: if half of the batch settled in the
        // memory, the answer to the same request would become different.
        var batch = new BatchThatFailsWhileBeingRead(OppositeTeachingRows(), failAfterRows: 1);

        // Training on such a batch must refuse.
        var rejection = Record.Exception(() => classifier.Train(batch));

        // The refusal must happen: a broken-off reading cannot count as a batch.
        Assert.True(rejection is not null, "Оборванное чтение партии обязано отказать, а обучение завершилось успехом.");

        // The accepted memory is intact: not a single row of the broken-off batch got into it.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ после отказа на оборванной партии");
    }

    // POSITIVE CONTROL OF THE FIXTURE. The same controllable batch, but without a break.
    // It is needed so that the preservation of the memory in the case above cannot be explained
    // by the fixture being unreadable in general.
    [Fact]
    public void BatchReadThroughTheSameHarnessWithoutAFailure_IsAcceptedNormally()
    {
        // A router with an accepted memory of one lesson of the area "plan".
        var classifier = TrainedClassifierWithPlanLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The snapshot of the accepted memory before the new batch.
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ до партии через ту же заготовку");

        // The same fixture and the same rows, but no break is assigned.
        var batch = new BatchThatFailsWhileBeingRead(OppositeTeachingRows(), failAfterRows: -1);

        // This batch must be accepted as an ordinary one.
        classifier.Train(batch);

        // The answer became the answer of the new memory: the nearest lesson teaches the area "question about the code".
        AssertAnswer(Domain.CODE_Q, classifier.Classify(query), "ответ после исправной партии через ту же заготовку");
    }

    // ACCEPTANCE ITEM FIVE. A valid new batch REPLACES the whole set
    // of lessons and changes the answer. The case is picked so that with appending instead of
    // replacement the former two lessons would outweigh the new one and the answer would NOT change;
    // so this same case catches a quiet turning of the replacement into appending.
    [Fact]
    public void ValidReplacementBatchChangesTheAnswerAndDoesNotAppend()
    {
        // Three neighbours: with appending all three lessons would take part in the voting.
        var classifier = NewClassifier(k: 3);

        // The first batch: two lessons, both teach the area "plan".
        classifier.Train(
        [
            (new[] { SharedSlotOne, SharedSlotTwo }, Domain.PLAN),
            (new[] { SharedSlotOne, SharedSlotTwo, ExtraSlotThree }, Domain.PLAN)
        ]);

        // The query matches the features of the first lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The answer of the first memory: both lessons are for "plan".
        AssertAnswer(Domain.PLAN, classifier.Classify(query), "ответ первой памяти");

        // The second batch: one lesson that teaches the area "architecture".
        classifier.Train([(new[] { SharedSlotOne, SharedSlotTwo }, Domain.ARCH)]);

        // The answer must become wholly the answer of the new memory: the only lesson is for
        // "architecture". With appending the former "plan" would stay here.
        AssertAnswer(Domain.ARCH, classifier.Classify(query), "ответ после действительной замены партии");
    }

    // POSITIVE CONTROL AFTER A REFUSAL. A refusal must not leave
    // the router in a non-working state: the next valid batch
    // must be accepted as usual.
    [Fact]
    public void ClassifierRejectedABadBatch_StillAcceptsTheNextValidBatch()
    {
        // A router with an accepted memory of one lesson of the area "plan".
        var classifier = TrainedClassifierWithPlanLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The bad batch is rejected.
        Assert.True(
            Record.Exception(() => classifier.Train(null!)) is not null,
            "Обучение отсутствующей партией обязано отказать, а оно прошло молча.");

        // The next valid batch: one lesson of the area "architecture".
        classifier.Train([(new[] { SharedSlotOne, SharedSlotTwo }, Domain.ARCH)]);

        // The answer became the answer of the new memory: the refusal did not break the acceptance of batches.
        AssertAnswer(Domain.ARCH, classifier.Classify(query), "ответ после отказа и следующей действительной партии");
    }

    // ACCEPTANCE ITEM SIX, THE COMPATIBILITY SHELL. The same invariant of memory
    // ownership must hold through the shell 12.SemanticCompiler too, because
    // all its work is passing the batch to the canon.
    [Fact]
    public void CompatibilityWrapper_ExternalChangeOfLessonFeatures_DoesNotChangeTheAnswer()
    {
        // A shell with one nearest neighbour: the answer will be given by exactly one lesson.
        var wrapper = new SemanticCompiler.RouteClassifier(ExactNearestNeighbour);

        // The feature array of the first lesson stays in the caller's hands.
        var firstLessonFeatures = new[] { SharedSlotOne, SharedSlotTwo };

        // A batch of two lessons: the first one teaches "plan", the second one "question about the code".
        wrapper.Train(
        [
            (firstLessonFeatures, Domain.PLAN),
            (new[] { SharedSlotOne, SharedSlotTwo, ExtraSlotThree }, Domain.CODE_Q)
        ]);

        // The query matches the features of the first lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // A snapshot of the accepted memory through the shell.
        AssertAnswer(Domain.PLAN, wrapper.Classify(query), "ответ оболочки сразу после обучения");

        // An outside change of the first training array.
        firstLessonFeatures[0] = FarSlotFifty;

        // The second element is changed in the same way.
        firstLessonFeatures[1] = FarSlotFiftyOne;

        // The shell's answer must stay the former one: the memory belongs to the canon and not to the caller.
        AssertAnswer(Domain.PLAN, wrapper.Classify(query), "ответ оболочки после внешнего изменения учебного массива");
    }

    // ACCEPTANCE ITEM SIX, THE COMPATIBILITY SHELL, A REFUSAL. An empty batch through
    // the shell must refuse and preserve the accepted memory.
    [Fact]
    public void CompatibilityWrapper_EmptyBatch_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A shell with one nearest neighbour.
        var wrapper = new SemanticCompiler.RouteClassifier(ExactNearestNeighbour);

        // An accepted memory of one lesson of the area "plan".
        wrapper.Train([(new[] { SharedSlotOne, SharedSlotTwo }, Domain.PLAN)]);

        // The query matches the features of the accepted lesson.
        var query = new[] { SharedSlotOne, SharedSlotTwo };

        // The snapshot of the accepted memory before the bad batch.
        AssertAnswer(Domain.PLAN, wrapper.Classify(query), "ответ оболочки до пустой партии");

        // An unfit batch through the shell.
        var rejection = Record.Exception(() => wrapper.Train([]));

        // The refusal must reach the caller and not dissolve in the shell.
        Assert.True(rejection is not null, "Пустая партия через оболочку обязана отказать, а она прошла молча.");

        // The accepted memory is intact.
        AssertAnswer(Domain.PLAN, wrapper.Classify(query), "ответ оболочки после отказа на пустой партии");
    }

    // ACCEPTANCE ITEM SIX, THE CONSUMER. The same invariant of memory ownership
    // must hold in the consumer 23.SemanticCompilerAdapter: it trains the
    // router and reads its answer itself.
    [Fact]
    public void ConsumerUnit_ExternalChangeOfLessonFeatures_DoesNotChangeTheAnswer()
    {
        // A consumer on top of a shell with one nearest neighbour.
        var unit = new SemanticCompilerAdapter.DomainClassifierUnit(
            new SemanticCompiler.RouteClassifier(ExactNearestNeighbour));

        // The feature array of the first lesson stays in the caller's hands.
        var firstLessonFeatures = new[] { SharedSlotOne, SharedSlotTwo };

        // A batch of two lessons: the first one teaches "plan", the second one "question about the code".
        unit.Train(
        [
            (firstLessonFeatures, Domain.PLAN),
            (new[] { SharedSlotOne, SharedSlotTwo, ExtraSlotThree }, Domain.CODE_Q)
        ]);

        // The consumer's request: a text without keywords plus the same feature profile.
        var request = ConsumerRequest();

        // A snapshot of the consumer's answer: it goes by the trained path of nearest neighbours.
        AssertConsumerAnswer(Domain.PLAN, unit.Classify(request), "ответ потребителя сразу после обучения");

        // An outside change of the first training array.
        firstLessonFeatures[0] = FarSlotFifty;

        // The second element is changed in the same way.
        firstLessonFeatures[1] = FarSlotFiftyOne;

        // The consumer's answer must stay the former one.
        AssertConsumerAnswer(Domain.PLAN, unit.Classify(request), "ответ потребителя после внешнего изменения учебного массива");
    }

    // ACCEPTANCE ITEM SIX, THE CONSUMER, A REFUSAL. An empty batch in the consumer
    // must refuse, and the former trained answer must be preserved. With the former
    // edition of the code the consumer here silently considered itself untrained and answered
    // by the fallback path of feature similarity, that is, with another area.
    [Fact]
    public void ConsumerUnit_EmptyBatch_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A consumer on top of a shell with one nearest neighbour.
        var unit = new SemanticCompilerAdapter.DomainClassifierUnit(
            new SemanticCompiler.RouteClassifier(ExactNearestNeighbour));

        // An accepted memory of one lesson of the area "plan".
        unit.Train([(new[] { SharedSlotOne, SharedSlotTwo }, Domain.PLAN)]);

        // The consumer's request: a text without keywords plus the same feature profile.
        var request = ConsumerRequest();

        // A snapshot of the consumer's answer before the unfit batch.
        AssertConsumerAnswer(Domain.PLAN, unit.Classify(request), "ответ потребителя до пустой партии");

        // An unfit batch in the consumer.
        var rejection = Record.Exception(() => unit.Train([]));

        // The refusal must reach the caller.
        Assert.True(rejection is not null, "Пустая партия у потребителя обязана отказать, а она прошла молча.");

        // The accepted memory is intact, the trained path still answers "plan".
        AssertConsumerAnswer(Domain.PLAN, unit.Classify(request), "ответ потребителя после отказа на пустой партии");
    }

    // The common request of the consumer. The text is picked so that it has neither
    // keywords of the areas nor a direct interrogative phrase: then
    // the difference between the trained path and the fallback one is visible without admixtures.
    private static SemanticCompilerAdapter.DomainClassifierRequest ConsumerRequest() =>
        new("tvoi tekst bez klyuchevyh slov", new[] { SharedSlotOne, SharedSlotTwo });

    // The common original memory of all the refusal cases: one lesson of the area "plan".
    // It is moved into a helper so that the snapshot "before the event" is in each case
    // knowingly one and the same.
    private static RouteClassifier TrainedClassifierWithPlanLesson()
    {
        // One nearest neighbour: the answer is determined by one lesson.
        var classifier = NewClassifier(ExactNearestNeighbour);

        // The only accepted lesson: two common features and the label of the area "plan".
        classifier.Train([(new[] { SharedSlotOne, SharedSlotTwo }, Domain.PLAN)]);

        // A ready router with an accepted memory is returned to the test case.
        return classifier;
    }

    // Assembling the canonical router with an empty storage and an empty journal:
    // the check needs only the parsing of the batch, nothing has to be saved or written.
    private static RouteClassifier NewClassifier(int k) =>
        new(new NoopCompilerStorage(), new NoopCompilerEventLogger(), k);

    // The rows of the controlled batch: both teach the area "question about the code", that is,
    // AGAINST the accepted memory. So even one of them getting into the memory
    // is visible at once by the answer.
    private static IReadOnlyList<(int[] Predicates, Domain Domain)> OppositeTeachingRows() =>
    [
        (new[] { SharedSlotOne, SharedSlotTwo }, Domain.CODE_Q),
        (new[] { ExtraSlotThree }, Domain.CODE_Q)
    ];

    // The common check of the router's answer with a human-readable error message.
    private static void AssertAnswer(Domain expected, OperationResult<Domain> actual, string what)
    {
        // First the success itself is required: the refusal "not trained" is a loss of memory and not another answer.
        Assert.True(
            actual.IsSuccess,
            $"{what}: ожидалась область «{expected}», а маршрутизатор отказал с кодом «{actual.ErrorCode}» и сообщением «{actual.ErrorMessage}».");

        // Then precisely the area that the accepted memory learned is required.
        Assert.True(
            actual.Value == expected,
            $"{what}: ожидалась область «{expected}», а получена «{actual.Value}».");
    }

    // The same check for the compatibility shell: project 12 has its own type
    // of result envelope, so a separate overload with the same meaning is needed.
    private static void AssertAnswer(
        Domain expected, SemanticCompiler.OperationResult<Domain> actual, string what)
    {
        // First the success itself is required: the refusal "not trained" is a loss of memory and not another answer.
        Assert.True(
            actual.IsSuccess,
            $"{what}: ожидалась область «{expected}», а оболочка отказала с кодом «{actual.ErrorCode}» и сообщением «{actual.ErrorMessage}».");

        // Then precisely the area that the accepted memory learned is required.
        Assert.True(
            actual.Value == expected,
            $"{what}: ожидалась область «{expected}», а получена «{actual.Value}».");
    }

    // The common check of the consumer's answer with a human-readable error message.
    private static void AssertConsumerAnswer(
        Domain expected, SemanticCompilerAdapter.DomainClassification actual, string what)
    {
        // The consumer has no refusal: it always names an area, so it is the area itself that is compared.
        Assert.True(
            actual.Label == expected,
            $"{what}: ожидалась область «{expected}», а получена «{actual.Label}» с доводами «{string.Join(", ", actual.Evidence)}».");
    }

    // A controllable batch source. It honestly reports the number of rows, but with an
    // assigned break it throws an error BEFORE the end of the enumeration: this reproduces
    // a source that broke halfway (a cut-off stream, a corrupted file,
    // a fetch that dropped out). The break assignment minus one means "do not break",
    // and then the same class serves as a positive control.
    private sealed class BatchThatFailsWhileBeingRead : IReadOnlyList<(int[] Predicates, Domain Domain)>
    {
        // The rows that the source is ready to return.
        private readonly IReadOnlyList<(int[] Predicates, Domain Domain)> _rows;

        // After how many returned rows to break the reading; minus one means not to break.
        private readonly int _failAfterRows;

        // The source is assembled from ready rows and the assigned place of the break.
        public BatchThatFailsWhileBeingRead(
            IReadOnlyList<(int[] Predicates, Domain Domain)> rows, int failAfterRows)
        {
            // The rows are remembered as they are: substituting the test material is forbidden.
            _rows = rows;

            // The place of the break is remembered separately from the rows.
            _failAfterRows = failAfterRows;
        }

        // The number of rows is reported honestly and without an error: the break is checked precisely
        // at reading, not at querying the size.
        public int Count => _rows.Count;

        // Access by number returns the source row unchanged.
        public (int[] Predicates, Domain Domain) this[int index] => _rows[index];

        // The enumeration returns rows one at a time and breaks off at the assigned place.
        public IEnumerator<(int[] Predicates, Domain Domain)> GetEnumerator()
        {
            // The rows are returned in order, as with an ordinary list.
            for (var index = 0; index < _rows.Count; index++)
            {
                // At the assigned place the source breaks without reaching the end of the batch.
                if (_failAfterRows >= 0 && index == _failAfterRows)
                    throw new InvalidOperationException(
                        "Чтение партии уроков оборвалось: источник отдал не все строки.");

                // Up to the place of the break the rows are returned in the ordinary way.
                yield return _rows[index];
            }
        }

        // The untyped enumeration reduces to the typed one: there is no other behaviour.
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    // An empty storage: the router needs it only by the common design of
    // the project's services, not one check here saves anything.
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
