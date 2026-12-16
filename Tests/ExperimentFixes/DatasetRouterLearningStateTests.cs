// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the invariant "a query without features does not choose an arbitrary
// learned bucket" (work R32-DQ of additions plan 99 from the folder
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments; the ground is
// the thirty-seventh experiment "a query without features gets the label of the first stored
// lesson", P37-PRIMARY-01).
//
// What is checked here, in human terms. The dataset router remembers
// lessons of the form "such features → such a data bucket" and for a query returns the label
// of the nearest lesson. The question is simple: what must it answer if the query has not
// a single feature? There is nothing to compare with: from an empty query all lessons are
// equally far.
//
// What was broken. It still gave out somebody's label, and that was the label of the
// lesson that had been put into memory first. The Jaccard distance from an empty feature
// set to any non-empty training row equals one, so all the lessons
// turned out to be "equally close", and the neighbour selection uses a stable
// sort: with equal distances it keeps the storage order. As a result
// the "nearest" one was simply the first stored lesson. The experiment shows this directly:
// on one and the same three lessons the forward storing order gave "CSharp", the reverse one
// gave "Tests". For the calling side this is worse than a refusal: it receives the appearance
// of a meaningful decision where there was no ground for a decision at all.
//
// How this is proved. Two clean routers are trained on one and the same
// three lessons, but in forward and reverse storing order, with one configured
// neighbour, exactly as in the experiment. First, three informative queries are checked on
// each arm: they must be read correctly both before the transfer and after it. This
// is protection from a false red: if the check failed because of an untrained memory and
// not because of the empty query, these six assertions would fail first. And only
// then is the empty query itself checked.
//
// The budget of this check. Two trainings, six presented lessons, eight answer
// readings in the main check and one reading in the cold memory control. Not a single
// supervised training, not a single preference pair, not a single pass through
// a model, not a single write to disk.
//
// What this coverage does NOT prove. The configured number of neighbours here is exactly one, as
// in the experiment; with larger values an empty query would select several
// first rows and voting would switch on: this is not checked. The three lessons
// do not overlap pairwise; duplicate features, overlapping sets and a memory
// of a larger size are not checked. Generalisation is not checked at all: each
// informative query literally matches the features of one lesson, so
// the right answer here is an exact return of what was learned, not an answer to a new input.
// This check does not touch the behaviour with a null reference instead of a feature array and
// asserts nothing about it.

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class DatasetRouterLearningStateTests
{
    // The configured number of neighbours is one, exactly as in the thirty-seventh experiment.
    private const int ConfiguredNeighbours = 1;

    // The bucket numbers are taken by name from the real product list
    // and are not written as numbers: the order of the names belongs to the product.
    private static readonly int CSharpBucket =
        Array.IndexOf(AgentAlgorithms.PredicateDatasetRouter.DatasetNames, "CSharp");

    private static readonly int BugFixBucket =
        Array.IndexOf(AgentAlgorithms.PredicateDatasetRouter.DatasetNames, "BugFix");

    private static readonly int TestsBucket =
        Array.IndexOf(AgentAlgorithms.PredicateDatasetRouter.DatasetNames, "Tests");

    // The features of the three lessons of the experiment: one number per lesson, the sets do not overlap.
    private static readonly int[] CSharpFeatures = [10];
    private static readonly int[] BugFixFeatures = [20];
    private static readonly int[] TestsFeatures = [30];

    // A query without a single feature: the very input the whole transfer revolves around.
    private static readonly int[] NoFeatures = [];

    // THE MAIN CHECK of the transfer. On the old rule it fails at the very first
    // assertion about the empty query: instead of a refusal the label of the first
    // stored lesson is returned, and for the two storing orders this label is different.
    [Fact]
    public void EmptyQuery_DoesNotDependOnLessonOrder()
    {
        // The first arm: the same three lessons stored in forward order.
        var forwardOrder = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours);
        forwardOrder.Train(
        [
            (CSharpFeatures, Bucket(CSharpBucket)),
            (BugFixFeatures, Bucket(BugFixBucket)),
            (TestsFeatures, Bucket(TestsBucket))
        ]);

        // The second arm: the same three lessons stored in reverse order.
        var reverseOrder = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours);
        reverseOrder.Train(
        [
            (TestsFeatures, Bucket(TestsBucket)),
            (BugFixFeatures, Bucket(BugFixBucket)),
            (CSharpFeatures, Bucket(CSharpBucket))
        ]);

        // Six informative readings go FIRST: they prove that the memory
        // really is trained and that the transfer did not affect ordinary queries. If there
        // were no trained state, it is they that would fail, not the empty query.
        Assert.Equal(Mask(CSharpBucket), Read(forwardOrder, CSharpFeatures));
        Assert.Equal(Mask(BugFixBucket), Read(forwardOrder, BugFixFeatures));
        Assert.Equal(Mask(TestsBucket), Read(forwardOrder, TestsFeatures));
        Assert.Equal(Mask(CSharpBucket), Read(reverseOrder, CSharpFeatures));
        Assert.Equal(Mask(BugFixBucket), Read(reverseOrder, BugFixFeatures));
        Assert.Equal(Mask(TestsBucket), Read(reverseOrder, TestsFeatures));

        // The invariant itself: on a query without features the trained router
        // refuses to choose a bucket, and the answer is the same for any storing order.
        Assert.Equal(Mask(), Read(forwardOrder, NoFeatures));
        Assert.Equal(Mask(), Read(reverseOrder, NoFeatures));
    }

    // CONTROL OF THE BOUNDARY BETWEEN THE TWO BRANCHES. An empty query to an UNtrained router
    // must still receive the former default "take all buckets": the refusal
    // to choose concerns only a trained memory. If the new check
    // stood above the empty memory branch, this control would fail.
    [Fact]
    public void EmptyQueryOnEmptyMemory_KeepsTheUnchangedTakeEverythingDefault()
    {
        // A router without a single lesson: there is no trained memory at all.
        var untrained = new AgentAlgorithms.PredicateDatasetRouter(k: ConfiguredNeighbours);

        // Reading the answer to a query without features from a cold memory.
        string answer = Read(untrained, NoFeatures);

        // The expectation is written out literally: all the buckets of the product list are true.
        Assert.Equal(new string('1', AgentAlgorithms.PredicateDatasetRouter.DatasetNames.Length), answer);
    }

    // Reads the answer of the router and converts it into a human-readable mask of the form
    // "010000": this way a mismatch message shows at once which bucket is chosen.
    private static string Read(AgentAlgorithms.PredicateDatasetRouter router, int[] queryPredicates)
    {
        // A real product reading of the trained memory.
        bool[] answer = router.Predict(queryPredicates);

        // Each bucket turns into one character: one means chosen, zero means not.
        return string.Concat(answer.Select(selected => selected ? '1' : '0'));
    }

    // Builds the expected mask of the product length: ones stand only at the named buckets.
    private static string Mask(params int[] selectedBuckets)
    {
        // The length of the mask belongs to the product, not to the check.
        var mask = new char[AgentAlgorithms.PredicateDatasetRouter.DatasetNames.Length];

        // By default no bucket is chosen.
        Array.Fill(mask, '0');

        // We mark with a one only the buckets named by the calling case.
        foreach (var bucket in selectedBuckets)
            mask[bucket] = '1';

        return new string(mask);
    }

    // Builds the label vector of a lesson, of the product length: only the named buckets are true.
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
