// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using ContinuousLearning;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the admission of already encoded rows.
// The short one and the one that is too long stay at their original indices.
// A list that has no admissible rows returns DEFERRED_ONLY and does not call the training.
public sealed class SupervisedContextAdmissionTests
{
    [Fact]
    public void LegalRowIsAdmitted_ShortAndLongAreDeferred_AllDeferredDoesNotTrain()
    {
        // The window of the chosen model. The admissible length is from 2 to 5 tokens.
        const int contextLength = 4;
        // Three already encoded rows in the original order: 1 token, 3 tokens, 6 tokens.
        var shortRow = new SupervisedEncodedRow("short", new[] { 7 });
        var legalRow = new SupervisedEncodedRow("legal", new[] { 1, 2, 3 });
        var longRow = new SupervisedEncodedRow("long", new[] { 4, 5, 6, 7, 8, 9 });
        var rows = new[] { shortRow, legalRow, longRow };

        // A counter of the calls of the training path. The fact itself does not train the model.
        var partialTrainCalls = 0;
        IReadOnlyList<SupervisedContextRowDecision>? handed = null;
        var mixed = SupervisedContextSftEntry.Enter(
            rows,
            contextLength,
            admitted =>
            {
                partialTrainCalls++;
                handed = admitted;
            });

        Assert.True(mixed.IsSuccess, mixed.ErrorMessage);
        Assert.NotNull(mixed.Value);
        Assert.Equal(1, partialTrainCalls);
        Assert.Equal(1, mixed.Value!.TrainCallCount);

        // Only the legitimate row is admitted, and the training received it once, at the same index.
        Assert.NotNull(handed);
        Assert.Single(handed!);
        Assert.Equal(1, handed![0].SourceIndex);
        Assert.Equal("legal", handed[0].SourceId);
        Assert.Equal(3, handed[0].EncodedLength);
        Assert.Equal("Admitted", handed[0].Status);
        Assert.Same(legalRow.TokenIds, handed[0].TokenIds);

        Assert.Single(mixed.Value.Admitted);
        Assert.Equal(1, mixed.Value.Admitted[0].SourceIndex);
        Assert.Equal("legal", mixed.Value.Admitted[0].SourceId);
        Assert.Equal(3, mixed.Value.Admitted[0].EncodedLength);
        Assert.Equal("Admitted", mixed.Value.Admitted[0].Status);
        Assert.Same(legalRow.TokenIds, mixed.Value.Admitted[0].TokenIds);

        // The short and the long one are deferred in the original order, with their indices.
        Assert.Equal(2, mixed.Value.Deferred.Count);
        Assert.Equal(0, mixed.Value.Deferred[0].SourceIndex);
        Assert.Equal("short", mixed.Value.Deferred[0].SourceId);
        Assert.Equal(1, mixed.Value.Deferred[0].EncodedLength);
        Assert.Equal("Deferred", mixed.Value.Deferred[0].Status);
        Assert.Equal(
            "Encoded length is shorter than 2 tokens.",
            mixed.Value.Deferred[0].Reason);
        Assert.Same(shortRow.TokenIds, mixed.Value.Deferred[0].TokenIds);

        Assert.Equal(2, mixed.Value.Deferred[1].SourceIndex);
        Assert.Equal("long", mixed.Value.Deferred[1].SourceId);
        Assert.Equal(6, mixed.Value.Deferred[1].EncodedLength);
        Assert.Equal("Deferred", mixed.Value.Deferred[1].Status);
        Assert.Equal(
            "Encoded length is longer than context length + 1.",
            mixed.Value.Deferred[1].Reason);
        Assert.Same(longRow.TokenIds, mixed.Value.Deferred[1].TokenIds);

        // A list of inadmissible lengths only. The training is not called.
        var allDeferredTrainCalls = 0;
        var allDeferred = SupervisedContextSftEntry.Enter(
            new[]
            {
                new SupervisedEncodedRow("too-short", new[] { 7 }),
                new SupervisedEncodedRow("too-long", new[] { 4, 5, 6, 7, 8, 9 }),
            },
            contextLength,
            _ => allDeferredTrainCalls++);

        Assert.False(allDeferred.IsSuccess);
        Assert.Equal(SupervisedContextSftEntry.DeferredOnlyCode, allDeferred.ErrorCode);
        Assert.Equal("DEFERRED_ONLY", allDeferred.ErrorCode);
        Assert.Equal(0, allDeferredTrainCalls);

        Console.WriteLine(
            "admittedIndex=" + mixed.Value.Admitted[0].SourceIndex
            + " deferredIndexes=" + mixed.Value.Deferred[0].SourceIndex
            + "," + mixed.Value.Deferred[1].SourceIndex
            + " partialTrainCalls=" + partialTrainCalls
            + " allDeferredCode=" + allDeferred.ErrorCode
            + " allDeferredTrainCalls=" + allDeferredTrainCalls);
    }
}
