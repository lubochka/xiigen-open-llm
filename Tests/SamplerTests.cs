// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Text.Json;
using TensorCore.Core;
using Inference;

namespace LlmFromScratch.Tests;

// Unit tests for Sampler — greedy, temperature, top-k, top-p.
// Behavioral assertion gate: specific token IDs are checked, not just "returned an int".
public class SamplerTests
{
    [Fact]
    public void Greedy_Temperature0_ReturnsArgmax()
    {
        // Logits [0, 0, 10, 0, 0] — argmax at index 2
        var logits = new Tensor(new float[] { 0f, 0f, 10f, 0f, 0f }, new TensorShape(5));

        int token = Sampler.Sample(logits, temperature: 0f);

        Assert.Equal(2, token);
    }

    [Fact]
    public void Greedy_AllEqual_ReturnsSomeToken()
    {
        var logits = new Tensor(new float[10], new TensorShape(10)); // all zeros

        int token = Sampler.Sample(logits, temperature: 0f);

        Assert.InRange(token, 0, 9);
    }

    [Fact]
    public void TopK1_TemperaturePositive_AlwaysReturnsArgmax()
    {
        // With topK=1 only the argmax survives → the result is deterministic
        var logits = new Tensor(new float[] { 1f, 2f, 100f, 0f }, new TensorShape(4));

        int token = Sampler.Sample(logits, temperature: 1.0f, topK: 1);

        Assert.Equal(2, token);
    }

    [Fact]
    public void Sample_HighTemperature_StaysInRange()
    {
        var logits = new Tensor(new float[] { 1f, 1f, 1f, 1f, 1f }, new TensorShape(5));

        for (int i = 0; i < 20; i++)
        {
            int token = Sampler.Sample(logits, temperature: 2.0f);
            Assert.InRange(token, 0, 4);
        }
    }

    [Fact]
    public void TopP1_AllTokensEligible_ResultInRange()
    {
        var logits = new Tensor(new float[] { 1f, 2f, 3f, 4f, 5f }, new TensorShape(5));

        // topP=1.0 means all tokens are allowed
        int token = Sampler.Sample(logits, temperature: 1.0f, topP: 1.0f);

        Assert.InRange(token, 0, 4);
    }

    [Fact]
    public void TopP_VerySmall_ReturnsMostLikelyToken()
    {
        // Logit 100 at index 4 makes all the other probabilities ≈ 0
        var logits = new Tensor(new float[] { 0f, 0f, 0f, 0f, 100f }, new TensorShape(5));

        int token = Sampler.Sample(logits, temperature: 1.0f, topP: 0.01f);

        Assert.Equal(4, token);
    }

    [Fact]
    public void Sample_SeededRandom_ReturnsExactMultiDrawSequence()
    {
        var logits = new Tensor(new float[4], new TensorShape(4));
        var random = new SequenceRandom([0.10, 0.40, 0.60, 0.90]);

        var tokens = Enumerable.Range(0, 4)
            .Select(_ => Sampler.Sample(logits, random, temperature: 1f, topK: 0, topP: 1f))
            .ToArray();

        Assert.Equal([0, 1, 2, 3], tokens);
        Assert.Equal(4, random.NextDoubleCallCount);
    }

    [Fact]
    public void Sample_SeededRandom_IsolatedFromInterleavedUnseededSampling()
    {
        var logits = new Tensor(new float[4], new TensorShape(4));
        var expectedRandom = new CountingSeededRandom(1701);
        var actualRandom = new CountingSeededRandom(1701);
        int[] expected = SampleSequence(logits, expectedRandom);

        var tokens = new List<int>();
        for (int index = 0; index < 8; index++)
        {
            tokens.Add(Sampler.Sample(logits, actualRandom, temperature: 1f, topK: 0, topP: 1f));
            _ = Sampler.Sample(logits, temperature: 1f, topK: 0, topP: 1f);
        }

        Assert.Equal(expected, tokens);
        Assert.Equal(8, expectedRandom.NextDoubleCallCount);
        Assert.Equal(8, actualRandom.NextDoubleCallCount);
    }

    [Fact]
    public void Sample_Greedy_DoesNotConsumeTheProvidedRandom()
    {
        var logits = new Tensor(new float[] { 0f, 4f, 2f }, new TensorShape(3));
        var random = new ThrowingRandom();

        int token = Sampler.Sample(logits, random, temperature: 0f, topK: 0, topP: 1f);

        Assert.Equal(1, token);
    }

    [Fact]
    public void Sample_InternalRandomPath_RejectsNullRandom()
    {
        var logits = new Tensor(new float[4], new TensorShape(4));

        Assert.Throws<ArgumentNullException>(() => Sampler.Sample(
            logits,
            null!,
            temperature: 1f,
            topK: 0,
            topP: 1f));
    }

    // The main control of the boundary: the numbers are taken from the saved reading of a real training
    // and not copied into the code of the test. A zero random value is the lower edge of the interval.
    [Fact]
    public void ZeroDraw_LearnedTopOneDistribution_ReturnsTheOnlyTokenWithPositiveProbability()
    {
        var logits = LoadLearnedRowLogits("T1");
        var random = new SequenceRandom([0d]);

        int token = Sampler.Sample(logits, random, temperature: 1f, topK: 1, topP: 1f);

        // The saved row contains exactly 256 numbers: this is the proof that the vector is read from the file.
        Assert.Equal(256, logits.Shape.TotalElements);
        // With top-K equal to one the only admissible token is "plus" with the number 43.
        // The former non-strict comparison returned here the zeroth token with zero probability.
        Assert.Equal(43, token);
        // The random value is read exactly once: there are no extra accesses to the random number source.
        Assert.Equal(1, random.NextDoubleCallCount);
    }

    // An explanatory oracle: it explains the logic on three numbers but does not replace the training source above.
    [Fact]
    public void ZeroDraw_SimpleOracle_ReturnsTheOnlyTokenWithPositiveProbability()
    {
        var logits = new Tensor(new float[] { 0f, 3f, 1f }, new TensorShape(3));
        var random = new SequenceRandom([0d]);

        int token = Sampler.Sample(logits, random, temperature: 1f, topK: 1, topP: 1f);

        // The greatest number stands at position 1, so after the top-K selection only it has a weight.
        Assert.Equal(1, token);
    }

    // The junction of two positive intervals: an exact half already belongs to the second token,
    // while a slightly smaller value still belongs to the first. The fallback return of the last index does not take part here.
    [Theory]
    [InlineData(0.5d, 1)]
    [InlineData(0.49999999d, 0)]
    public void DrawAtTheBoundaryBetweenTwoPositiveIntervals_SelectsTheIntervalThatContainsIt(
        double draw,
        int expectedToken)
    {
        // Two equal numbers give after the normalisation exactly a half of the probability per token.
        var logits = new Tensor(new float[] { 0f, 0f }, new TensorShape(2));
        var random = new SequenceRandom([draw]);

        int token = Sampler.Sample(logits, random, temperature: 1f, topK: 0, topP: 1f);

        Assert.Equal(expectedToken, token);
    }

    // It reads the saved logits of one row of the sequential filtering experiment straight from disk.
    private static Tensor LoadLearnedRowLogits(string rowIdentifier)
    {
        // The path to the saved reading of the experiment: the state after four real lessons.
        string savedReadoutPath = Path.Combine(
            FindRepositoryRoot(),
            "experiments-v2",
            "RP01-MICRO",
            "P0801",
            "results",
            "attempt-0001",
            "after.json");
        // Parsing the saved file; in its absence the test must fail and not substitute numbers.
        using var savedReadout = JsonDocument.Parse(File.ReadAllText(savedReadoutPath));
        // The needed row is chosen by its designation and not by its ordinal number in the file.
        var row = savedReadout.RootElement
            .GetProperty("rows")
            .EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == rowIdentifier);
        // The numbers themselves are carried into the vector without rounding and without recomputation.
        float[] savedLogits = row.GetProperty("logits")
            .EnumerateArray()
            .Select(value => value.GetSingle())
            .ToArray();
        return new Tensor(savedLogits, new TensorShape(savedLogits.Length));
    }

    // It climbs from the build folder to the root of the repository, so that the path to the saved file does not depend on the launch.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("SAMPLER_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }

    private sealed class CountingSeededRandom : Random
    {
        public CountingSeededRandom(int seed)
            : base(seed)
        {
        }

        public int NextDoubleCallCount { get; private set; }

        public override double NextDouble()
        {
            NextDoubleCallCount++;
            return base.NextDouble();
        }
    }

    private sealed class ThrowingRandom : Random
    {
        public override double NextDouble()
        {
            throw new InvalidOperationException("SAMPLER_GREEDY_SHOULD_NOT_USE_RANDOM");
        }
    }

    private static int[] SampleSequence(Tensor logits, Random random) => Enumerable.Range(0, 8)
        .Select(_ => Sampler.Sample(logits, random, temperature: 1f, topK: 0, topP: 1f))
        .ToArray();

    private sealed class SequenceRandom : Random
    {
        private readonly Queue<double> _values;

        public SequenceRandom(IEnumerable<double> values)
        {
            _values = new Queue<double>(values);
        }

        public int NextDoubleCallCount { get; private set; }

        public override double NextDouble()
        {
            NextDoubleCallCount++;
            return _values.Dequeue();
        }
    }
}
