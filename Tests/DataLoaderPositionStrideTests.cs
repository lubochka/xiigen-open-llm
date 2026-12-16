// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using DatasetPipeline;

namespace LlmFromScratch.Tests;

/// <summary>
/// Tests of the DEFAULT stride of the read position in the pretraining data
/// loader. The transfer of the result of experiment number 68 sets a default stride
/// equal to the window length instead of the former hard-coded stride of one token.
/// This set deliberately uses only the former three-argument
/// constructor, so it compiles on the code before the transfer as well: there it
/// fails with assertions, and this is the proof that the tests are sensitive.
/// In addition, two branches that the experiment did NOT measure are covered here: the boundary
/// between files (the end-of-file marker) and the tail of a shard shorter than the window. The tail
/// check requires the CORRECT behaviour, a complete reading of the shard, and does not
/// cement the loss of tokens: a green check must not redefine
/// a broken product invariant.
/// </summary>
public class DataLoaderPositionStrideTests
{
    /// <summary>
    /// The value of the end-of-file marker that the set builder
    /// (<c>DatasetBuilder</c>) appends between the source files.
    /// </summary>
    private const ushort EndOfFileToken = 1;

    [Fact]
    public void NextBatch_DefaultStride_UsesWindowLengthAsPositionStride()
    {
        using var directory = new TemporaryNpyDirectory();
        NpyTestFile.Write(directory.File("tokens.npy"), Sequence(100, 20));
        var loader = new DataLoader(directory.Path, batchSize: 4, seqLen: 4);

        var (inputs, targets) = loader.NextBatch();

        // Row 0 of the batch starts at the zero position of the stream.
        Assert.Equal(new long[] { 100, 101, 102, 103 }, Row(inputs, 0));
        Assert.Equal(new long[] { 101, 102, 103, 104 }, Row(targets, 0));
        // Row 1 of the batch is exactly one window length away from row zero, not one
        // token: this is the very behaviour being transferred.
        Assert.Equal(new long[] { 104, 105, 106, 107 }, Row(inputs, 1));
        Assert.Equal(new long[] { 105, 106, 107, 108 }, Row(targets, 1));
        Assert.Equal(new long[] { 108, 109, 110, 111 }, Row(inputs, 2));
        Assert.Equal(new long[] { 109, 110, 111, 112 }, Row(targets, 2));
        Assert.Equal(new long[] { 112, 113, 114, 115 }, Row(inputs, 3));
        Assert.Equal(new long[] { 113, 114, 115, 116 }, Row(targets, 3));
    }

    [Fact]
    public void NextBatch_DefaultStride_CrossesEndOfFileMarkerExactlyOnce()
    {
        using var directory = new TemporaryNpyDirectory();
        // The stream repeats the shape of the real set: the bytes of the first file, the end-of-file
        // marker, the bytes of the second file. The marker stands at position 8.
        ushort[] stream = [.. Sequence(10, 8), EndOfFileToken, .. Sequence(20, 9)];
        NpyTestFile.Write(directory.File("tokens.npy"), stream);
        var loader = new DataLoader(directory.Path, batchSize: 3, seqLen: 4);

        var (inputs, targets) = loader.NextBatch();

        // With a stride of the window length the windows follow one another, so the end-of-file marker
        // is presented as an input to exactly one window and as a target to exactly one.
        Assert.Equal(1, CountRowsContaining(inputs, EndOfFileToken));
        Assert.Equal(1, CountRowsContaining(targets, EndOfFileToken));
        // The marker is not skipped, the window is not cut at it, and the position is not
        // reset on it: it is simply an ordinary token inside the window.
        Assert.Equal(new long[] { 15, 16, 17, EndOfFileToken }, Row(targets, 1));
        Assert.Equal(new long[] { EndOfFileToken, 20, 21, 22 }, Row(inputs, 2));
        Assert.Equal(new long[] { 20, 21, 22, 23 }, Row(targets, 2));
    }

    [Fact]
    public void NextBatch_DefaultStride_ReadsEveryShardPositionIncludingTailShorterThanWindow()
    {
        using var directory = new TemporaryNpyDirectory();
        // Ten tokens with a window length of 4: the positions that are multiples of the stride give windows with
        // offsets 0 and 4, while at offset 8 the remainder is no longer long enough. The tail
        // of the shard must be read, not skipped.
        const int shardLength = 10;
        const int windowLength = 4;
        const int tokenBase = 200;
        NpyTestFile.Write(
            directory.File("tokens.npy"),
            Sequence(tokenBase, shardLength));
        var loader = new DataLoader(
            directory.Path,
            batchSize: 1,
            seqLen: windowLength);

        var observedStarts = new List<int>();
        var observedPositions = new HashSet<int>();
        // Eight calls are enough to go through a full cycle over the shard and
        // return to its start under any of the behaviours considered.
        for (int pass = 0; pass < 8; pass++)
        {
            var (inputs, targets) = loader.NextBatch();
            observedStarts.Add((int)(inputs[0, 0] - tokenBase));
            foreach (long token in Row(inputs, 0))
                observedPositions.Add((int)(token - tokenBase));
            foreach (long token in Row(targets, 0))
                observedPositions.Add((int)(token - tokenBase));
        }

        // The main requirement: not a single position of the shard is lost. When it fails, this
        // check prints the exact numbers of the unread positions, so that
        // the scale of the loss is visible at once.
        int[] unreadPositions = [.. Enumerable
            .Range(0, shardLength)
            .Where(position => !observedPositions.Contains(position))];
        Assert.True(
            unreadPositions.Length == 0,
            $"Непрочитанные позиции осколка: {string.Join(", ", unreadPositions)}. " +
            $"Длина осколка {shardLength}, длина окна {windowLength}, " +
            "шаг по умолчанию равен длине окна. " +
            $"Наблюдённые начала окон: {string.Join(", ", observedStarts.Distinct().Order())}. " +
            "Назначенное поведение: последнее окно осколка прижимается к его " +
            "концу с перекрытием предыдущего окна.");

        // The assigned method of coverage is pinned separately, so that the coverage cannot
        // be achieved by a shortened last window or by another workaround:
        // over a cycle the windows with offsets 0, 4 and 5, the one pressed to the end, are produced.
        Assert.Equal(
            new[] { 0, 4, shardLength - windowLength - 1 },
            observedStarts.Distinct().Order().ToArray());
    }

    [Fact]
    public void NextBatch_DefaultStride_CoversSixteenDistinctSourcePositionsWithoutRepeats()
    {
        using var directory = new TemporaryNpyDirectory();
        // The token value equals 300 plus its position in the stream, so the position of a
        // target can be restored from the value itself.
        NpyTestFile.Write(directory.File("tokens.npy"), Sequence(300, 24));
        var loader = new DataLoader(directory.Path, batchSize: 4, seqLen: 4);

        var (_, targets) = loader.NextBatch();

        var targetPositions = new List<long>();
        for (int row = 0; row < targets.GetLength(0); row++)
            foreach (long token in Row(targets, row))
                targetPositions.Add(token - 300);

        // Four training updates with a window length of 4 give 16 presentations
        // of a target. With the default stride all 16 hit different positions
        // of the source, and there are no repeated presentations: this is exactly what the experiment measured.
        Assert.Equal(16, targetPositions.Count);
        Assert.Equal(16, targetPositions.Distinct().Count());
        Assert.Equal(0, targetPositions.Count - targetPositions.Distinct().Count());
        Assert.Equal(Enumerable.Range(1, 16).Select(position => (long)position).ToArray(),
            targetPositions.Distinct().Order().ToArray());
    }

    [Fact]
    public void NextBatch_DefaultStride_KeepsTargetShiftedByExactlyOneToken()
    {
        using var directory = new TemporaryNpyDirectory();
        NpyTestFile.Write(directory.File("tokens.npy"), Sequence(400, 12));
        var loader = new DataLoader(directory.Path, batchSize: 2, seqLen: 3);

        var (inputs, targets) = loader.NextBatch();

        // The contract of shifting the target one token to the right is not changed by the transfer: it
        // holds both with the former stride of one token and with a stride of the window length.
        for (int row = 0; row < inputs.GetLength(0); row++)
            for (int position = 0; position < inputs.GetLength(1); position++)
                Assert.Equal(inputs[row, position] + 1, targets[row, position]);
    }

    /// <summary>
    /// Prepares consecutive token values: a value equals the start plus
    /// the position, so the position in the stream is visible from the value itself.
    /// </summary>
    private static ushort[] Sequence(int start, int count) =>
        [.. Enumerable.Range(start, count).Select(value => (ushort)value)];

    /// <summary>
    /// Returns one row of the batch as an ordinary array, to compare it
    /// as a whole with one assertion.
    /// </summary>
    private static long[] Row(long[,] values, int row)
    {
        var result = new long[values.GetLength(1)];
        for (int column = 0; column < result.Length; column++)
            result[column] = values[row, column];
        return result;
    }

    /// <summary>
    /// Counts how many rows of the batch contain the given token at least once.
    /// </summary>
    private static int CountRowsContaining(long[,] values, long token)
    {
        int matchingRows = 0;
        for (int row = 0; row < values.GetLength(0); row++)
            if (Row(values, row).Contains(token))
                matchingRows++;
        return matchingRows;
    }
}
