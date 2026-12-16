// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// The extracted local part of the hierarchical experiment E05, lines 93–123 of the original
// 34.Experiments/Experiments/E05HierarchicalPrediction.cs (Git fingerprint
// a5ce1f42d708075a11dd32dced6c4b72a7c821eb). There is exactly one difference from the original:
// the membership of tokens in clusters and the composition of the clusters are given by parameters and are not
// obtained from kMeans. The mathematics of training the counters does not change: the same selection
// of the subsequence, the same threshold of two rows, the same native calls of Train.

namespace Experiments;

// The trained hierarchy of one condition: the cluster-level model and the models inside the clusters.
public sealed class HierarchyFit
{
    // The model of transitions between clusters, trained on the sequence of cluster numbers.
    public required BigramMarkov ClusterBigram { get; init; }

    // The models of transitions inside each cluster; null if the cluster has fewer than two observations.
    public required BigramMarkov?[] WithinBigrams { get; init; }

    // The membership of a global event identifier in a cluster.
    public required Dictionary<int, int> TokenToCluster { get; init; }

    // The composition of the clusters in the given order; the order sets the local numbers.
    public required Dictionary<int, List<int>> ClusterMembers { get; init; }

    // The local number of each global identifier inside its cluster.
    public required Dictionary<int, int> TokenToLocal { get; init; }

    // How many times the native Train was actually called in this training of the hierarchy.
    public required int NativeTrainCalls { get; init; }

    // Which clusters received their own trained model.
    public required int[] TrainedClusters { get; init; }

    // The length of the training subsequence of each cluster after the selection.
    public required Dictionary<int, int> LocalSequenceLengths { get; init; }
}

public static class E05LocalTraining
{
    // Repeats E05:93–123 with a clustering given in advance.
    // train is the sequence of global event identifiers;
    // tokenToCluster is the membership in a cluster; clusterMembers is the composition of the clusters in the needed order.
    public static HierarchyFit Fit(
        IReadOnlyList<int> train,
        Dictionary<int, int> tokenToCluster,
        Dictionary<int, List<int>> clusterMembers,
        int k)
    {
        int trainCalls = 0;                                        // an honest counter of native trainings

        // E05:93 is the sequence of cluster numbers of the same length as the training string.
        var trainClusters = train.Select(t => tokenToCluster.GetValueOrDefault(t, 0)).ToList();

        // E05:95–96 is the training of the model of transitions between clusters.
        var clusterBigram = new BigramMarkov();
        clusterBigram.Train(trainClusters);
        trainCalls++;

        // E05:103–106: the local numbers are set by the order of the cluster's composition.
        var tokenToLocal = new Dictionary<int, int>();
        foreach (var (c, members) in clusterMembers)
            for (int idx = 0; idx < members.Count; idx++)
                tokenToLocal[members[idx]] = idx;

        // E05:108–123 is the training of the model inside each cluster on its subsequence.
        var withinBigrams = new BigramMarkov?[k];
        var trained = new List<int>();
        var lengths = new Dictionary<int, int>();
        for (int c = 0; c < k; c++)
        {
            var localSeq = new List<int>();
            for (int i = 0; i < train.Count; i++)
            {
                if (tokenToCluster.GetValueOrDefault(train[i], -1) == c)
                    localSeq.Add(tokenToLocal[train[i]]);
            }
            lengths[c] = localSeq.Count;                            // the length of the selected subsequence
            if (localSeq.Count >= 2)
            {
                var wb = new BigramMarkov();
                wb.Train(localSeq);
                trainCalls++;
                withinBigrams[c] = wb;
                trained.Add(c);
            }
        }

        return new HierarchyFit
        {
            ClusterBigram = clusterBigram,
            WithinBigrams = withinBigrams,
            TokenToCluster = tokenToCluster,
            ClusterMembers = clusterMembers,
            TokenToLocal = tokenToLocal,
            NativeTrainCalls = trainCalls,
            TrainedClusters = trained.ToArray(),
            LocalSequenceLengths = lengths,
        };
    }
}
