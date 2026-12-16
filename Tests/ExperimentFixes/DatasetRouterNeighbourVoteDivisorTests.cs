// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the invariant "the majority of votes is counted by the number of
// neighbours actually found" (the transfer of the thirty-fifth experiment, transfer plan 100
// from the folder docs/plans/replanning-possible-diffs/fixes-based-on-experiments).
//
// What is checked here, in human terms. The dataset router chooses
// a data bucket by a majority of votes of the nearest neighbours: it takes several
// of the most similar learned examples and looks at which buckets they vote for.
// The question is simple: what is this "majority" counted from, the configured number
// of neighbours or the number of neighbours that were actually found in memory.
//
// What was broken. The divisor was the CONFIGURED number of neighbours. When the memory
// held fewer examples than configured, the majority bar stayed high, while
// that many votes physically could not be collected. With three configured neighbours and
// one learned example the threshold required no fewer than two votes, while there was
// exactly one vote: the only right learned answer did not pass, and the router
// answered with a refusal, an empty set of buckets. The answer was in memory; it was lost
// during reading.
//
// How this is proved. The same four memories as in the experiment, with one and the same
// configured number of neighbours, three: an empty memory, one lesson, two opposing lessons and
// three lessons. The expected values are written out literally, not taken from the
// answer itself. The main case is a memory of one lesson: it is the one that fails on the old
// rule and passes on the new one. The other three cases are controls: they must
// answer the same both before the transfer and after it, otherwise the transfer would have affected
// more than the divisor alone.
//
// The budget of this check. Four memory fits and four answer readings, each
// on its own router instance. Not a single supervised training, not a single
// preference pair, not a single pass through a model.
//
// What this coverage does NOT prove. One value of the configured number of
// neighbours is checked: three. All the training rows here have the same features, so all
// the distances equal zero and the order of the neighbours is the order in which they were added; about
// a memory with different features this check says nothing. The query of the reading
// literally matches the features of the training rows, that is, the right answer here is
// an exact return of what was learned, not a generalisation to a new input. The cost of the change on
// large memories is not measured here.

using LogicExtractor = SemanticCompiler.LogicExtractor;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class DatasetRouterNeighbourVoteDivisorTests
{
    // The configured number of neighbours is one and the same in all four cases: three.
    private const int ConfiguredNeighbours = 3;

    // The feature of the query and of all the training rows: branching. It is the same everywhere,
    // so the neighbour selection does not bring its own difference into the result.
    private static readonly int[] Query = [LogicExtractor.BRANCH];

    // The bucket numbers are taken by name from the real product list
    // and are not written as numbers: the order of the names belongs to the product.
    private static readonly int CSharpBucket =
        Array.IndexOf(AgentAlgorithms.PredicateDatasetRouter.DatasetNames, "CSharp");

    private static readonly int BugFixBucket =
        Array.IndexOf(AgentAlgorithms.PredicateDatasetRouter.DatasetNames, "BugFix");

    // THE MAIN CASE of the transfer. The memory holds one lesson, while three neighbours are configured.
    // There is exactly one vote. On the old rule the bar was "more than half of three",
    // that is, no fewer than two votes, and the only learned answer was lost.
    // On the new rule the bar is counted from the one neighbour found, and the answer
    // is returned.
    [Fact]
    public void OneLessonAndThreeConfiguredNeighbours_ReturnsTheSingleLearnedLabel()
    {
        // A router with three configured neighbours and a memory of one lesson.
        var router = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours);
        router.Train([(Query, Bucket(CSharpBucket))]);

        // Reading the answer on the same feature as that of the training row.
        bool[] answer = router.Predict(Query);

        // The expectation is written out literally: exactly the "CSharp" bucket is true.
        Assert.Equal(Bucket(CSharpBucket), answer);
    }

    // CONTROL OF THE TIE. Two opposing lessons: one vote for "CSharp", one for
    // "BugFix". The bar is "strictly more than half", and half of two is
    // one, so no bucket passes. The refusal stays a refusal after the
    // transfer too: the integer division did not change.
    [Fact]
    public void TwoOpposingLessons_StayARefusalBecauseNeitherBucketHasAMajority()
    {
        // A memory of two lessons with the same features and different buckets.
        var router = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours);
        router.Train(
        [
            (Query, Bucket(CSharpBucket)),
            (Query, Bucket(BugFixBucket))
        ]);

        // Reading the answer on the same feature.
        bool[] answer = router.Predict(Query);

        // The expectation is written out literally: no bucket is chosen.
        Assert.Equal(Bucket(), answer);
    }

    // CONTROL OF THE EMPTY MEMORY BRANCH. The transfer did not touch this branch at all:
    // it does not get as far as counting votes. An untrained router still
    // answers with the default "take all buckets", and this is not a prediction.
    [Fact]
    public void EmptyMemory_StillAnswersWithTheUnchangedTakeEverythingDefault()
    {
        // A router without a single lesson.
        var router = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours);

        // Reading the answer on an empty memory.
        bool[] answer = router.Predict(Query);

        // The expectation is written out literally: all the buckets of the product list are true.
        Assert.Equal(
            Enumerable.Repeat(true, AgentAlgorithms.PredicateDatasetRouter.DatasetNames.Length).ToArray(),
            answer);
    }

    // CONTROL OF A FULL MEMORY. There are as many lessons as configured neighbours, so
    // the actual number equals the configured one and the divisor matches the old one. The answer
    // must stay the same, otherwise the transfer would have affected this case too.
    [Fact]
    public void MemoryAsLargeAsConfiguredNeighbours_KeepsTheAnswerItGaveBeforeTheTransfer()
    {
        // Three lessons: two for "CSharp", one for "BugFix".
        var router = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours);
        router.Train(
        [
            (Query, Bucket(CSharpBucket)),
            (Query, Bucket(CSharpBucket)),
            (Query, Bucket(BugFixBucket))
        ]);

        // Reading the answer on the same feature.
        bool[] answer = router.Predict(Query);

        // The expectation is written out literally: two votes against one give "CSharp".
        Assert.Equal(Bucket(CSharpBucket), answer);
    }

    // Builds a bucket vector of the product length: only the named numbers are true.
    private static bool[] Bucket(params int[] trueBuckets)
    {
        // The length of the vector belongs to the product, not to the check.
        var label = new bool[AgentAlgorithms.PredicateDatasetRouter.DatasetNames.Length];

        // We mark as true only the buckets named by the calling case.
        foreach (var bucket in trueBuckets)
            label[bucket] = true;

        return label;
    }
}
