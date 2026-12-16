// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// An independent oracle of the addition over the rows of the embedding table.
//
// It does NOT take a single number from the code being checked: it invents the upper gradient
// itself by a fixed rule, and adds up the expected gradient of the table
// itself, by a direct enumeration of the positions. The checked product backward
// pass of the embedding layer receives exactly the same upper gradient, and its
// result is compared with this expectation.
//
// Exactly three obligatory guards of the passport are checked:
//   1) the contributions of repeated tokens are added into ONE row of the table;
//   2) the rows of the tokens that are not in the presented sequence
//      stay exactly zero;
//   3) the numbers match within the declared tolerance.

namespace P1101Experiment;

/// <summary>The outcome of comparing the product backward pass with the independent expectation.</summary>
internal sealed record OracleComparison(
    int ComparedCoordinates, // How many numbers were compared.
    int MismatchedCoordinates, // How many numbers went beyond the tolerance.
    double MaxAbsoluteDifference, // The largest absolute difference.
    double MaxRelativeDifference, // The largest relative difference outside the near-zero region.
    int ExpectedNonZeroRows, // How many rows are expected nonzero.
    int ActualNonZeroRows, // How many rows came out nonzero in fact.
    int RepeatedIdRows, // How many rows received a contribution of more than one position.
    bool AbsentRowsAreExactlyZero, // Whether the rows of the absent tokens stayed exactly zero.
    bool Agrees); // Whether everything agreed within the tolerance.

/// <summary>An independent addition of the contributions over the rows of the embedding table.</summary>
internal static class ScatterAddOracle
{
    /// <summary>The upper gradient invented by the oracle itself: not a single number from outside.</summary>
    public static float[] Upstream(int positions, int hiddenDim)
    {
        var upstream = new float[positions * hiddenDim]; // One vector per every position of the sequence.
        for (var position = 0; position < positions; position++)
        for (var column = 0; column < hiddenDim; column++)
        {
            var wave = ((position * 31 + column * 7) % 13) - 6; // A fixed integer rule from -6 to 6.
            upstream[position * hiddenDim + column] = wave / 8f; // Small but different numbers over the positions.
        }

        return upstream; // The upper gradient is ready before the first call of the code being checked.
    }

    /// <summary>The expected gradient of the table: a direct enumeration of the positions and an addition into the row of the token.</summary>
    public static float[] Expected(int[] tokenIds, float[] upstream, int vocabSize, int hiddenDim)
    {
        var expected = new float[vocabSize * hiddenDim]; // The whole table, initially zero.
        for (var position = 0; position < tokenIds.Length; position++)
        {
            var rowOffset = tokenIds[position] * hiddenDim; // The beginning of the row of the token of this position.
            var sourceOffset = position * hiddenDim; // The beginning of the contribution of this position.
            for (var column = 0; column < hiddenDim; column++)
                expected[rowOffset + column] += upstream[sourceOffset + column]; // The contributions of one row are added.
        }

        return expected; // The expectation is ready independently of the code being checked.
    }

    /// <summary>The comparison of the actual gradient of the table with the independent expectation.</summary>
    public static OracleComparison Compare(
        float[] expected,
        float[] actual,
        int[] tokenIds,
        int vocabSize,
        int hiddenDim,
        double maxAbsolute,
        double maxRelative,
        double nearZero)
    {
        if (expected.Length != actual.Length)
            throw new InvalidOperationException("P1101_ORACLE_LENGTH_MISMATCH"); // Different lengths cannot be compared.

        var mismatched = 0; // The counter of the numbers outside the tolerance.
        var maxAbsoluteDifference = 0d; // The largest absolute difference.
        var maxRelativeDifference = 0d; // The largest relative difference.
        for (var index = 0; index < expected.Length; index++)
        {
            var difference = Math.Abs((double)expected[index] - actual[index]); // The absolute difference of a number.
            maxAbsoluteDifference = Math.Max(maxAbsoluteDifference, difference); // The worst absolute case.
            var scale = Math.Abs((double)expected[index]); // The scale of the expected number.
            var withinAbsolute = difference <= maxAbsolute; // Whether it passed by the absolute tolerance.
            var withinRelative = scale >= nearZero && difference <= maxRelative * scale; // Whether it passed by the relative one.
            if (scale >= nearZero)
                maxRelativeDifference = Math.Max(maxRelativeDifference, difference / scale); // The worst relative case.
            if (!withinAbsolute && !withinRelative)
                mismatched++; // The number did not pass either tolerance.
        }

        var presentRows = new HashSet<int>(tokenIds); // The tokens that were really presented.
        var repeatedRows = tokenIds.GroupBy(id => id).Count(group => group.Count() > 1); // The rows with repetitions.
        var expectedNonZeroRows = 0; // How many rows are expected nonzero.
        var actualNonZeroRows = 0; // How many rows came out nonzero.
        var absentAreZero = true; // Whether the absent rows stayed exactly zero.
        for (var row = 0; row < vocabSize; row++)
        {
            var expectedNonZero = false; // Whether there is a nonzero number in the expected row.
            var actualNonZero = false; // Whether there is a nonzero number in the actual row.
            for (var column = 0; column < hiddenDim; column++)
            {
                if (expected[row * hiddenDim + column] != 0f) expectedNonZero = true; // The expected row is not empty.
                if (actual[row * hiddenDim + column] != 0f) actualNonZero = true; // The actual row is not empty.
            }

            if (expectedNonZero) expectedNonZeroRows++; // The count of the expected nonzero rows.
            if (actualNonZero) actualNonZeroRows++; // The count of the actual nonzero rows.
            if (!presentRows.Contains(row) && actualNonZero) absentAreZero = false; // An absent token received a contribution.
        }

        return new OracleComparison(
            expected.Length,
            mismatched,
            maxAbsoluteDifference,
            maxRelativeDifference,
            expectedNonZeroRows,
            actualNonZeroRows,
            repeatedRows,
            absentAreZero,
            mismatched == 0 && absentAreZero && expectedNonZeroRows == actualNonZeroRows);
    }
}
