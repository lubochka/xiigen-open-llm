// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the invariant "refusing a new batch preserves the accepted model"
// (the fourth work of repair plan 102 after the late audit of the twenty-ninth
// of October, the folder docs/plans/replanning-possible-diffs/fixes-based-on-experiments).
//
// What is checked here, in human terms. The dataset router is trained on
// batches of lessons: a batch arrives as a whole and as a whole becomes the new memory.
// This check has one question: what happens to the ALREADY ACCEPTED memory if the new
// batch turned out to be bad: it was not passed at all, or inside a lesson there is a null
// reference instead of an array, or the reading of the batch broke off halfway. A trained memory
// that nobody asked to discard must survive such a refusal intact.
//
// What was broken. The former acceptance of a batch first cleared the memory and only then
// tried to read the new batch. Any trouble with the new batch found the memory
// already empty: one failed training call silently erased everything the router
// had learned before, and the very next answer came out of emptiness. The third work of the
// same repair plan rebuilt the acceptance of a batch for another purpose, the ownership
// of the input arrays, and as a side effect closed this trouble too: the new table is now
// assembled aside and published by the last line. These checks pin down
// the resulting behaviour, so that the former order "clear, then read" cannot
// be brought back silently.
//
// How this is proved. First the router is trained on a valid batch,
// and its answer is taken as a snapshot: as a literal expectation, not as a copy of the
// answer itself. Then a bad batch is fed in. Exactly two outcomes are required at once:
// the call must refuse, and the next reading must return the same snapshot.
// For the broken reading a controllable batch was made, which returns the first row and
// throws an error before the end of the enumeration; its healthy variant works as
// a positive control, so that the refusal cannot be blamed on the fixture itself.
//
// What these checks do NOT do. They do not count a refusal on bad material as
// evidence that a valid replacement works: for that there are
// separate positive controls: a successful replacement, a successful reading through the
// same fixture, a short mask and a long mask. They do not pin down a PARTICULAR exception
// type: the contract of this work is "a refusal happens and the memory is intact", not
// "the refusal has such and such a name". Today all four refusals come as an access
// through a null reference; if the refusal later becomes a meaningful argument error, these
// checks will stay correct and will need no edits.
//
// The main property of a successful acceptance is pinned down separately: a batch REPLACES the whole
// set of lessons, it is not appended to it. The replacement case is chosen so that with
// appending the answer would stay the same, so it also catches a silent turning of
// the replacement into appending, because of which a repeated run would start duplicating
// the lessons.
//
// The number of buckets here is deliberately not six but two and three: the contract allows this, and
// a hard-wired six would check one particular product list of names.
//
// The budget of this check. Nine small memories of one or two lessons right in
// main memory. Not a single supervised training, not a single preference
// pair, not a single disk access.

using LogicExtractor = SemanticCompiler.LogicExtractor;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class DatasetRouterTrainingAtomicityTests
{
    // Exactly one nearest neighbour: the answer is determined entirely by one lesson,
    // so "before the refusal" and "after the refusal" are compared without an admixture of voting.
    private const int ExactNearestNeighbour = 1;

    // Two data buckets. The contract allows such a number, and the choice directly
    // shows that the check is not tied to the six product names.
    private const int TwoBuckets = 2;

    // THE MAIN POSITIVE CONTROL. A valid batch is accepted and
    // REPLACES the whole set of lessons. The case is chosen so that with appending
    // instead of replacement the former two lessons would outweigh the new one and the answer would NOT
    // change, so this same case catches a silent turning of the replacement into appending.
    [Fact]
    public void SuccessfulBatchReplacesTheWholeMemoryAndChangesTheAnswer()
    {
        // Three neighbours: with appending all three lessons would take part in the voting.
        var router = new AgentAlgorithms.PredicateDatasetRouter(k: 3, datasetCount: TwoBuckets);

        // The first batch: two lessons, both vote for the first bucket.
        router.Train(
        [
            (new[] { LogicExtractor.ITERATE }, new[] { true, false }),
            (new[] { LogicExtractor.ITERATE, LogicExtractor.BRANCH }, new[] { true, false })
        ]);

        // The query matches the features of the first lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The answer of the first memory: two votes out of two for the first bucket, there is a majority.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // The second batch: one lesson, voting for the second bucket.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { false, true })]);

        // The answer must become entirely the answer of the new memory: the only lesson is for
        // the second bucket. With appending, the former [yes, no] would have stayed here.
        Assert.Equal(new[] { false, true }, router.Predict(query));
    }

    // MAIN CASE ONE. There is no batch at all: a null reference stands in its place.
    // Training must refuse, and the former memory must stay in place.
    [Fact]
    public void BatchGivenAsANullReference_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson for the first bucket.
        var router = TrainedRouterWithFirstBucketLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The snapshot of the accepted memory before the bad batch, the expectation is written out literally.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // A bad batch: a null reference instead of a list of lessons.
        var rejection = Record.Exception(() => router.Train(null!));

        // The refusal must happen: silently accepting "nothing" instead of a batch is forbidden.
        Assert.NotNull(rejection);

        // The main point: the accepted memory survived the refusal and answers exactly as before.
        // With the former order "clear, then read" the memory would be empty, and
        // an empty memory answers "all buckets fit", that is, [yes, yes].
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // MAIN CASE TWO. There is a batch, but inside its only lesson a null reference stands
    // in place of the feature array.
    [Fact]
    public void BatchWhoseLessonHasANullFeatureArray_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson for the first bucket.
        var router = TrainedRouterWithFirstBucketLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The snapshot of the accepted memory before the bad batch.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // A bad batch: the lesson has no feature array, while its labels vote
        // for the second bucket, that is, accepting this lesson would be noticeable.
        var rejection = Record.Exception(
            () => router.Train([(null!, new[] { false, true })]));

        // The refusal must happen: a lesson without features cannot get into memory.
        Assert.NotNull(rejection);

        // The accepted memory is intact: the answer is the same as before the bad batch.
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // MAIN CASE THREE. There is a batch, but inside its only lesson a null reference stands
    // in place of the array of bucket labels.
    [Fact]
    public void BatchWhoseLessonHasANullLabelArray_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson for the first bucket.
        var router = TrainedRouterWithFirstBucketLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The snapshot of the accepted memory before the bad batch.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // A bad batch: the lesson has features but has no bucket mask.
        var rejection = Record.Exception(
            () => router.Train([(new[] { LogicExtractor.BRANCH }, null!)]));

        // The refusal must happen: a lesson without bucket labels teaches nothing.
        Assert.NotNull(rejection);

        // The accepted memory is intact: the answer is the same as before the bad batch.
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // MAIN CASE FOUR. The reading of the batch breaks off halfway: the first row
    // has already been returned, and the source could not return the second one. It is this case that
    // the former order survived worst of all: the memory was already cleared, while the new one was
    // accepted only halfway.
    [Fact]
    public void BatchThatFailsWhileBeingRead_IsRejectedAndKeepsTheAcceptedMemory()
    {
        // A router with an accepted memory of one lesson for the first bucket.
        var router = TrainedRouterWithFirstBucketLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The snapshot of the accepted memory before the bad batch.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // A controllable batch of two rows that breaks off after the first.
        // The first row votes for the second bucket: if half of the batch
        // had settled in memory, the answer to the same query would have become different.
        var batch = new BatchThatFailsWhileBeingRead(OppositeVotingRows(), failAfterRows: 1);

        // Training on such a batch must refuse.
        var rejection = Record.Exception(() => router.Train(batch));

        // The refusal must happen: a broken-off reading cannot count as a batch.
        Assert.NotNull(rejection);

        // The accepted memory is intact: not a single row of the broken-off batch got into it.
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // POSITIVE CONTROL OF THE FIXTURE. The same controllable batch, but without a break.
    // It is needed so that the preservation of the memory in the case above cannot be explained
    // by the fixture being unreadable in general.
    [Fact]
    public void BatchReadThroughTheSameHarnessWithoutAFailure_IsAcceptedNormally()
    {
        // A router with an accepted memory of one lesson for the first bucket.
        var router = TrainedRouterWithFirstBucketLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The snapshot of the accepted memory before the new batch.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // The same fixture and the same rows, but no break is assigned.
        var batch = new BatchThatFailsWhileBeingRead(OppositeVotingRows(), failAfterRows: -1);

        // This batch must be accepted as an ordinary one.
        router.Train(batch);

        // The answer became the answer of the new memory: the nearest lesson votes for the second bucket.
        Assert.Equal(new[] { false, true }, router.Predict(query));
    }

    // POSITIVE CONTROL OF THE WIDTH POLICY, A SHORT MASK. The mask of the new batch
    // is shorter than the number of buckets, but this is no reason for a refusal: the current policy
    // accepts it and pads the missing buckets with the value "no". The new
    // acceptance order has no right to tighten this policy.
    [Fact]
    public void ReplacementBatchWithAMaskShorterThanTheBucketCount_IsAcceptedAndPaddedWithNo()
    {
        // There are three buckets, while the mask of the new batch will be one long.
        const int threeBuckets = 3;

        // A router with one nearest neighbour and three buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: threeBuckets);

        // The first batch, of full width: only the third bucket is named.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { false, false, true })]);

        // The query matches the features of the lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The snapshot of the first memory, the expectation is written out literally.
        Assert.Equal(new[] { false, false, true }, router.Predict(query));

        // The second batch, with a short mask: only the first bucket is named.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { true })]);

        // The batch is accepted, the answer changed, the missing buckets are padded with "no".
        Assert.Equal(new[] { true, false, false }, router.Predict(query));
    }

    // POSITIVE CONTROL OF THE WIDTH POLICY, A LONG MASK. The mask of the new batch
    // is longer than the number of buckets. The current policy accepts it and ignores
    // the extra elements; the new acceptance order must preserve this too.
    [Fact]
    public void ReplacementBatchWithAMaskLongerThanTheBucketCount_IsAcceptedAndTheExtrasAreIgnored()
    {
        // A router with one nearest neighbour and two buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: TwoBuckets);

        // The first batch, of exactly the right width: the second bucket is named.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { false, true })]);

        // The query matches the features of the lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The snapshot of the first memory, the expectation is written out literally.
        Assert.Equal(new[] { false, true }, router.Predict(query));

        // The second batch, with a long mask: the third element is true, there is no bucket with such a number.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { true, false, true })]);

        // The batch is accepted, the answer changed, the extra element of the mask is not visible.
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // POSITIVE CONTROL AFTER A REFUSAL. A refusal must not leave
    // the router in a non-working state: the next valid batch
    // must be accepted as usual.
    [Fact]
    public void RouterRejectedANullBatch_StillAcceptsTheNextValidBatch()
    {
        // A router with an accepted memory of one lesson for the first bucket.
        var router = TrainedRouterWithFirstBucketLesson();

        // The query matches the features of the accepted lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The bad batch is rejected.
        Assert.NotNull(Record.Exception(() => router.Train(null!)));

        // The next valid batch: one lesson for the second bucket.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { false, true })]);

        // The answer became the answer of the new memory: the refusal did not break the acceptance of batches.
        Assert.Equal(new[] { false, true }, router.Predict(query));
    }

    // The common initial memory of all the refusal cases: one lesson voting for
    // the first bucket. It is moved into a helper so that the "before the refusal" snapshot in each
    // case is known to be one and the same.
    private static AgentAlgorithms.PredicateDatasetRouter TrainedRouterWithFirstBucketLesson()
    {
        // One nearest neighbour and two buckets: the answer is determined by one lesson.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: TwoBuckets);

        // The only accepted lesson: the loop feature, a vote for the first bucket.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { true, false })]);

        // A ready router with an accepted memory is returned to the test case.
        return router;
    }

    // The rows of the controllable batch: both vote AGAINST the accepted memory, for the second
    // bucket. So if even one of them gets into memory, the answer shows it at once.
    private static IReadOnlyList<(int[] Predicates, bool[] Datasets)> OppositeVotingRows() =>
    [
        (new[] { LogicExtractor.ITERATE }, new[] { false, true }),
        (new[] { LogicExtractor.BRANCH }, new[] { false, true })
    ];

    // A controllable batch source. It honestly reports the number of rows, but with an
    // assigned break it throws an error BEFORE the end of the enumeration: this reproduces
    // a source that broke halfway (a cut-off stream, a corrupted file,
    // a fetch that dropped out). The break assignment minus one means "do not break",
    // and then the same class serves as a positive control.
    private sealed class BatchThatFailsWhileBeingRead
        : IReadOnlyList<(int[] Predicates, bool[] Datasets)>
    {
        // The rows that the source is ready to return.
        private readonly IReadOnlyList<(int[] Predicates, bool[] Datasets)> _rows;

        // After how many returned rows to break the reading; minus one means not to break.
        private readonly int _failAfterRows;

        // The source is assembled from ready rows and the assigned place of the break.
        public BatchThatFailsWhileBeingRead(
            IReadOnlyList<(int[] Predicates, bool[] Datasets)> rows, int failAfterRows)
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
        public (int[] Predicates, bool[] Datasets) this[int index] => _rows[index];

        // The enumeration returns rows one at a time and breaks off at the assigned place.
        public IEnumerator<(int[] Predicates, bool[] Datasets)> GetEnumerator()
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
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() =>
            GetEnumerator();
    }
}
