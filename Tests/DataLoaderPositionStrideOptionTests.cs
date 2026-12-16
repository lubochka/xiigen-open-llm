// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using DatasetPipeline;

namespace LlmFromScratch.Tests;

/// <summary>
/// Tests of the CONFIGURABILITY of the read position stride in the pretraining data
/// loader. The transfer of the result of experiment number 68 adds a fourth
/// constructor argument, so this set deliberately does not compile on the code before
/// the transfer: the absence of the argument is also a proof of sensitivity, but
/// it is expressed as a compiler error and not as a failed assertion.
/// The former behaviour, a stride of one token, stays available through an explicit argument,
/// so that former runs and ablations can be reproduced.
/// </summary>
public class DataLoaderPositionStrideOptionTests
{
    [Fact]
    public void NextBatch_ExplicitSingleTokenStride_ReproducesOverlappingWindows()
    {
        using var directory = new TemporaryNpyDirectory();
        NpyTestFile.Write(directory.File("tokens.npy"), 10, 11, 12, 13, 14);
        var loader = new DataLoader(
            directory.Path,
            batchSize: 2,
            seqLen: 3,
            positionStride: 1);

        var (inputs, targets) = loader.NextBatch();

        // This is literally the former behaviour of the product: neighbouring windows overlap
        // by the window length minus one token.
        Assert.Equal(new long[] { 10, 11, 12 }, Row(inputs, 0));
        Assert.Equal(new long[] { 11, 12, 13 }, Row(targets, 0));
        Assert.Equal(new long[] { 11, 12, 13 }, Row(inputs, 1));
        Assert.Equal(new long[] { 12, 13, 14 }, Row(targets, 1));
    }

    [Fact]
    public void NextBatch_ExplicitStride_UsesGivenStrideNotWindowLength()
    {
        using var directory = new TemporaryNpyDirectory();
        NpyTestFile.Write(directory.File("tokens.npy"), Sequence(300, 24));
        var loader = new DataLoader(
            directory.Path,
            batchSize: 3,
            seqLen: 4,
            positionStride: 2);

        var (inputs, _) = loader.NextBatch();

        // A given stride of two tokens is respected and is not silently replaced with the
        // window length: the window offsets are 0, 2 and 4.
        Assert.Equal(new long[] { 300, 301, 302, 303 }, Row(inputs, 0));
        Assert.Equal(new long[] { 302, 303, 304, 305 }, Row(inputs, 1));
        Assert.Equal(new long[] { 304, 305, 306, 307 }, Row(inputs, 2));
    }

    [Fact]
    public void Constructor_NegativePositionStride_ThrowsArgumentOutOfRangeExceptionBeforeFilesystemAccess()
    {
        string missingPath = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"missing-npy-directory-{Guid.NewGuid():N}");

        // The new argument is checked before the file system is accessed, in exactly
        // the same way as the batch size and the window length are already checked. Therefore
        // an exception about the argument is expected, not one about an absent directory.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DataLoader(
                missingPath,
                batchSize: 1,
                seqLen: 1,
                positionStride: -1));
    }

    [Fact]
    public void Constructor_ZeroPositionStride_MeansDefaultWindowLengthStride()
    {
        using var directory = new TemporaryNpyDirectory();
        NpyTestFile.Write(directory.File("tokens.npy"), Sequence(300, 24));
        var loader = new DataLoader(
            directory.Path,
            batchSize: 2,
            seqLen: 4,
            positionStride: 0);

        var (inputs, _) = loader.NextBatch();

        // Zero means "the default stride", that is, exactly the window length: the window
        // offsets are 0 and 4, the same as without an explicit argument.
        Assert.Equal(new long[] { 300, 301, 302, 303 }, Row(inputs, 0));
        Assert.Equal(new long[] { 304, 305, 306, 307 }, Row(inputs, 1));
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
}
