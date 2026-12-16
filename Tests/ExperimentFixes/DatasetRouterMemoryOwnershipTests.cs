// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the invariant "the memory of the dataset router owns
// both input arrays of a lesson" (the third work of repair plan 102 after the late
// audit of the twenty-ninth of October, the folder
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments).
//
// What is checked here, in human terms. The dataset router remembers
// lessons: each lesson has the query features and a mask of the data buckets that
// fit this query. The question is simple: after a lesson is accepted into memory,
// do these two arrays belong to the router itself, or does it go on
// looking into the same arrays that stayed in the hands of the calling side.
//
// What was broken. Accepting a batch put into memory the very references that
// the caller gave. After training the calling side could change its feature
// array or its label array, and the trained memory changed together with it,
// silently. Not a single lesson was added between two readings, yet the answer to the same
// query already came back different. This is a silent corruption of the trained memory.
//
// How this is proved. Two mutation cases, the feature array separately and
// the label array separately, and each is compared with the answer taken before the mutation.
// The expected values are written out literally, not taken from the answer itself.
// To keep the comparison clean, exactly one nearest neighbour is taken in both cases
// and the distances are chosen to be strictly different: a tie is impossible in these two cases,
// so a change of the answer can mean only memory corruption. The tie is moved into
// a separate fixture below and serves as a positive control.
//
// Positive controls that must stay green. The output array
// of a reading belongs to the caller anyway: corrupting this array must not reach
// the memory. The current mask width policy does not change either: a reading
// pads a short mask with "no" values and ignores the elements beyond the number of buckets.
//
// The number of buckets here is deliberately not six. The contract allows two and three, and it is
// precisely on such values that the cases are built: a hard-wired six would check not
// the contract but one particular product list of names.
//
// The budget of this check. Six small memories of one or two lessons right in
// main memory, with one or two answer readings on each. Not a single
// supervised training, not a single preference pair, not a single disk access.
//
// What this coverage does NOT prove. It proves that the state of the
// mechanism is preserved, not the quality of its generalisation: all the queries here match
// the features of learned rows, so the right answer is an exact return of what was learned.
// It says nothing about the behaviour when a new batch is refused (a null reference,
// a batch reading error): that is a separate repair work, not yet done.
// The cost of copying on large memories is not measured here.

using LogicExtractor = SemanticCompiler.LogicExtractor;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class DatasetRouterMemoryOwnershipTests
{
    // Exactly one nearest neighbour: the answers before and after the mutation are compared without
    // an admixture of voting by several neighbours.
    private const int ExactNearestNeighbour = 1;

    // The number of buckets in the ownership cases is two. The contract allows this, and such
    // a choice shows directly that the check is not tied to the six names of the product.
    private const int TwoBuckets = 2;

    // MAIN CASE ONE. After training the calling side changes ITS OWN feature
    // array. If the memory stores a reference, the features of the nearer lesson get corrupted,
    // another lesson becomes the nearest and the answer changes. If the memory owns
    // its own copy, the answer must stay the same.
    [Fact]
    public void CallerFeatureArrayMutatedAfterTraining_KeepsTheAnswerTheMemoryLearned()
    {
        // The feature array of the nearer lesson stays in the hands of the calling side.
        var callerNearFeatures = new[] { LogicExtractor.ITERATE };

        // The second lesson is needed as a rival: if the nearer one is corrupted, this is the one that becomes the nearest.
        var rivalFeatures = new[] { LogicExtractor.ITERATE, LogicExtractor.BRANCH };

        // A router with one nearest neighbour and two buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: TwoBuckets);

        // A memory of two lessons: the nearer one votes for the first bucket, the rival for the second.
        router.Train(
        [
            (callerNearFeatures, new[] { true, false }),
            (rivalFeatures, new[] { false, true })
        ]);

        // The query literally matches the features of the nearer lesson: the distance to it is zero,
        // to the rival it is one half, so the nearest one is chosen unambiguously, without a tie.
        var query = new[] { LogicExtractor.ITERATE };

        // The answer before the mutation: the expectation is written out literally, the first bucket and only it.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // The calling side changes its feature array to one that does not occur in the query.
        // With a shared reference this would push the nearer lesson behind the rival.
        callerNearFeatures[0] = LogicExtractor.CALL;

        // The answer after the mutation must match the answer before it: the memory owns its own copy.
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // MAIN CASE TWO. After training the calling side changes ITS OWN label
    // array. If the memory stores a reference, the same query will now return other buckets.
    [Fact]
    public void CallerLabelArrayMutatedAfterTraining_KeepsTheAnswerTheMemoryLearned()
    {
        // The label array of the lesson stays in the hands of the calling side.
        var callerLabels = new[] { true, false };

        // A router with one nearest neighbour and two buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: TwoBuckets);

        // A memory of one lesson: the only neighbour is the answer.
        router.Train([(new[] { LogicExtractor.ITERATE }, callerLabels)]);

        // The query matches the features of the lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The answer before the mutation: the expectation is written out literally.
        Assert.Equal(new[] { true, false }, router.Predict(query));

        // The calling side flips both labels in its array.
        callerLabels[0] = false;
        callerLabels[1] = true;

        // The answer after the mutation must match the answer before it: the memory owns its own copy.
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // POSITIVE CONTROL OF THE OUTPUT. The returned answer array belongs to the
    // caller anyway. This change did not touch it, and corrupting the returned answer must not
    // reach the memory.
    [Fact]
    public void ReturnedAnswerMutatedByTheCaller_DoesNotReachTheMemory()
    {
        // A router with one nearest neighbour and two buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: TwoBuckets);

        // A memory of one lesson for the first bucket.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { true, false })]);

        // The query matches the features of the lesson.
        var query = new[] { LogicExtractor.ITERATE };

        // The first reading of the answer.
        bool[] firstAnswer = router.Predict(query);

        // The expectation of the first reading is written out literally.
        Assert.Equal(new[] { true, false }, firstAnswer);

        // The receiver corrupts the whole array returned to it.
        firstAnswer[0] = false;
        firstAnswer[1] = true;

        // The second reading must return the former learned answer.
        Assert.Equal(new[] { true, false }, router.Predict(query));
    }

    // POSITIVE CONTROL OF THE WIDTH POLICY, A SHORT MASK. The mask of the lesson is shorter than
    // the number of buckets. The current policy accepts it and pads the missing
    // buckets with the value "no". Copying must not adjust the length to the number
    // of buckets: otherwise this control will fail.
    [Fact]
    public void LessonWithAMaskShorterThanTheBucketCount_IsStillAcceptedAndPaddedWithNo()
    {
        // There are three buckets, while the mask of the lesson will be one long.
        const int threeBuckets = 3;

        // A router with one nearest neighbour and three buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: threeBuckets);

        // A lesson with a short mask: only the first bucket is named.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { true })]);

        // Reading the answer on the features of the lesson.
        bool[] answer = router.Predict([LogicExtractor.ITERATE]);

        // The expectation is written out literally: the first bucket is true, the missing two are padded with "no".
        Assert.Equal(new[] { true, false, false }, answer);
    }

    // POSITIVE CONTROL OF THE WIDTH POLICY, A LONG MASK. The mask of the lesson is longer than
    // the number of buckets. The current policy accepts it and ignores the extra
    // elements. Copying must keep this length as it is too.
    [Fact]
    public void LessonWithAMaskLongerThanTheBucketCount_IsStillAcceptedAndTheExtrasAreIgnored()
    {
        // A router with one nearest neighbour and two buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: ExactNearestNeighbour, datasetCount: TwoBuckets);

        // A lesson with a long mask: the third element is true, but there is no bucket with such a number.
        router.Train([(new[] { LogicExtractor.ITERATE }, new[] { true, false, true })]);

        // Reading the answer on the features of the lesson.
        bool[] answer = router.Predict([LogicExtractor.ITERATE]);

        // The expectation is written out literally: the answer is as long as the number of buckets, the extra element is not visible.
        Assert.Equal(new[] { true, false }, answer);
    }

    // A SEPARATE FIXTURE FOR THE CASE OF A TIE. It is deliberately moved out of the ownership
    // cases: there the distances are strictly different, while here, on the contrary, both lessons
    // are equally close and the votes oppose each other. The memory ownership repair has no
    // right to change this outcome.
    [Fact]
    public void TwoEquallyCloseOpposingLessons_StayARefusalAfterTheOwnershipRepair()
    {
        // Two neighbours, two buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(
            k: 2, datasetCount: TwoBuckets);

        // Both lessons have the same features, so the distances are equal: this is exactly what a tie is.
        router.Train(
        [
            (new[] { LogicExtractor.ITERATE }, new[] { true, false }),
            (new[] { LogicExtractor.ITERATE }, new[] { false, true })
        ]);

        // Reading the answer on the same features.
        bool[] answer = router.Predict([LogicExtractor.ITERATE]);

        // The expectation is written out literally: one vote per bucket, there is no majority, a refusal.
        Assert.Equal(new[] { false, false }, answer);
    }
}
