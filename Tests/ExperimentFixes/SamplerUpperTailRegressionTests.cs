// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using Inference;
using TensorCore.Core;

// The repair of the upper numeric tail of the token sampler (section 2 of the targeted plan
// of fixing the transfers of 29 October, file 95 of the folder of transfer plans).
//
// What is checked, in human terms. The sampler divides the interval from zero to one
// between the candidates by their probabilities and throws a random number into this
// interval. The sum of the probabilities after the cut-off of candidates is stored in numbers
// of limited precision and can turn out slightly less than one. A random
// number from the gap that results formerly fell into not one interval, and
// the sampler returned a fallback answer, the last number of the vocabulary, whose
// probability is zero and which the selection had already thrown out.
//
// How this is repaired. The total mass of the probabilities is computed once in double
// precision, the random number is taken once and stretched to this mass,
// the walk goes over the same values with a strict comparison. A corrupted
// distribution is rejected before the random number generator is accessed.
// The protective return gives the last candidate with a positive probability.
//
// The dose of this check: zero training, zero forward and backward passes of the model,
// zero optimizer updates and no more than 64 accesses to the sampler.
public sealed class SamplerUpperTailRegressionTests
{
    private const int SamplerCallBudget = 64; // The limit of accesses to the sampler assigned by the plan.
    private const double ProbabilityTolerance = 1e-6; // The tolerance of comparing probabilities, assigned in advance.

    private int _samplerCalls; // The actual accesses to the sampler in one check.

    // The main regression of the defect: with a sum of probabilities less than one, a random
    // number from the upper tail must fall into the last live interval and not into a
    // candidate thrown out by the selection, with a zero probability.
    [Fact]
    public void UpperTailDraw_OnMassBelowOne_ChoosesLastPositiveCandidate()
    {
        // Two live candidates of a quarter each and two zeros thrown out: the total mass is 0.5.
        var probabilities = Probabilities(0.25f, 0.25f, 0f, 0f);
        var random = new CountingDrawRandom(Math.BitDecrement(1d)); // A random number right next to one.

        var chosen = Choose(probabilities, random); // One call of the sampler.

        // The last candidate with a positive probability is chosen and not the last number of the vocabulary.
        Assert.Equal(1, chosen);
        Assert.True(probabilities.Data[chosen] > 0f);
        // Exactly one access to the random number generator.
        Assert.Equal(1, random.DrawCount);
        AssertWithinBudget();
    }

    // The same picture from the other side: a mass slightly greater than one must not
    // take the choice outside the live candidates either.
    [Fact]
    public void UpperTailDraw_OnMassSlightlyAboveOne_StaysInsidePositiveCandidates()
    {
        var probabilities = Probabilities(0.5f, 0.5000001f, 0f); // The total mass is slightly greater than one.
        var random = new CountingDrawRandom(Math.BitDecrement(1d)); // A random number right next to one.

        var chosen = Choose(probabilities, random); // One call of the sampler.

        Assert.Equal(1, chosen); // The last live interval and not a zero candidate.
        Assert.True(probabilities.Data[chosen] > 0f);
        Assert.Equal(1, random.DrawCount);
        AssertWithinBudget();
    }

    // The zero and the middle random values and the neighbouring representable values at the
    // inner boundary: the former behaviour of the selection is preserved and matches the
    // independent composition and not the answer of the product itself.
    [Fact]
    public void BoundaryDraws_OnSimpleLogits_MatchIndependentComposition()
    {
        float[] logits = [2f, 0f, -5f]; // A simple input named by the repair plan.
        var composition = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 0, topP: 1f);
        var boundaries = P08SamplerCompositionReference.CumulativeBoundaries(composition);
        // Values far from any boundary: zero, the middle and right next to one.
        // Here both sides must match candidate for candidate, because
        // a divergence in precision at such a distance is not able to move the choice
        // over the boundary of an interval.
        double[] drawsFarFromBoundary = [0d, 0.5d, Math.BitDecrement(1d)];

        foreach (var draw in drawsFarFromBoundary)
        {
            var random = new CountingDrawRandom(draw); // Its own value for each case.
            var chosen = Sample(ToTensor(logits), random, temperature: 1f, topK: 0, topP: 1f);
            // The expectation is taken from the independent composition and not from the product.
            Assert.Equal(P08SamplerCompositionReference.Select(composition, draw), chosen);
            Assert.Equal(1, random.DrawCount); // Exactly one throw per admissible choice.
        }

        // The first boundary itself and its two neighbouring representable values. The equality
        // candidate for candidate is not checked here, and this is not a relaxation for the sake
        // of a green run: the independent reference adds the probabilities in double
        // precision, while the product does it in single precision, so their boundaries are apart from each
        // other by about one hundred-millionth, that is, by millions of representable
        // steps. Exactly at the boundary the reference names candidate 1 while the product names candidate
        // 0, and equally so both before the repair and after it: this divergence has no relation
        // to the upper numeric tail. What is checked is what does not depend
        // on the precision: the choice stays on one of the two neighbours of the boundary,
        // does not decrease as the random value grows, has a positive probability
        // and costs exactly one throw.
        int tokenBelowBoundary = composition.TokenIds[0]; // The candidate to the left of the first boundary.
        int tokenAboveBoundary = composition.TokenIds[1]; // The candidate to the right of the first boundary.
        double[] drawsAtBoundary =
        [
            Math.BitDecrement(boundaries[0]),
            boundaries[0],
            Math.BitIncrement(boundaries[0])
        ];
        int previousPosition = -1; // The position of the past choice: the choice has no right to decrease.

        foreach (var draw in drawsAtBoundary)
        {
            var random = new CountingDrawRandom(draw); // Its own value for each case.
            var chosen = Sample(ToTensor(logits), random, temperature: 1f, topK: 0, topP: 1f);
            // Not one third candidate can appear at the boundary.
            Assert.True(
                chosen == tokenBelowBoundary || chosen == tokenAboveBoundary,
                $"У границы {boundaries[0]} при величине {draw} выбран кандидат {chosen}, "
                + $"а допустимы только {tokenBelowBoundary} и {tokenAboveBoundary}.");

            int position = chosen == tokenBelowBoundary ? 0 : 1; // The place of the candidate in the composition.
            // A growth of the random value cannot return the choice back to the left neighbour.
            Assert.True(
                position >= previousPosition,
                $"При величине {draw} выбор вернулся назад: кандидат {chosen} стоит левее прошлого.");
            previousPosition = position;

            // A zero candidate at the boundary is as inadmissible as in the upper tail.
            Assert.True(composition.Probabilities[position] > 0d);
            Assert.Equal(1, random.DrawCount); // Exactly one throw per admissible choice.
        }

        AssertWithinBudget();
    }

    // The last number of the vocabulary, thrown out by the selection, must not appear with
    // any random value from the whole interval.
    [Fact]
    public void MaskedLastVocabularyId_IsNeverSelected()
    {
        // The last number of the vocabulary is knowingly worse than the others and is thrown out by the selection of the two best.
        float[] logits = [3f, 2.5f, 1f, -20f];
        var composition = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 2, topP: 1f);
        Assert.DoesNotContain(logits.Length - 1, composition.TokenIds); // The independent composition does not contain it.

        for (var step = 0; step < 24; step++)
        {
            var draw = step / 24d; // A uniform walk over the whole interval of the random value.
            var random = new CountingDrawRandom(draw);
            var chosen = Sample(ToTensor(logits), random, temperature: 1f, topK: 2, topP: 1f);
            Assert.NotEqual(logits.Length - 1, chosen); // A zero probability is never chosen.
            Assert.Contains(chosen, composition.TokenIds); // The choice stays inside the independent composition.
        }

        AssertWithinBudget();
    }

    // The same two rows of the eighth experiment and its own selection limits: a random
    // value right next to one stays inside the independently computed composition.
    [Theory]
    [InlineData("T1")]
    [InlineData("E1")]
    public void UpperTailDraw_OnSavedTrainedLogits_StaysInsideIndependentSupport(string rowIdentifier)
    {
        var logits = LoadSavedLogits(rowIdentifier); // The saved logits after training.
        var composition = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 2, topP: 1f);
        var draw = Math.BitDecrement(1d); // A random number right next to one.
        var random = new CountingDrawRandom(draw);

        var chosen = Sample(ToTensor(logits), random, temperature: 1f, topK: 2, topP: 1f);

        // The choice matched the independent composition and stayed inside its set.
        Assert.Equal(P08SamplerCompositionReference.Select(composition, draw), chosen);
        Assert.Contains(chosen, composition.TokenIds);
        // The chosen candidate has a positive probability and not zero.
        var position = composition.TokenIds.ToList().IndexOf(chosen);
        Assert.True(composition.Probabilities[position] > ProbabilityTolerance);
        Assert.Equal(1, random.DrawCount);
        AssertWithinBudget();
    }

    // A corrupted distribution is rejected before the random number generator is
    // accessed: not one throw and a separate stable message.
    [Fact]
    public void InvalidProbabilityMass_IsRejectedBeforeAnyRandomDraw()
    {
        var invalidDistributions = new[]
        {
            Probabilities(0.5f, -0.25f, 0.75f), // A negative probability.
            Probabilities(0.5f, float.NaN, 0.5f), // A non-numeric probability.
            Probabilities(0.5f, float.PositiveInfinity, 0.5f), // An infinite probability.
            Probabilities(0f, 0f, 0f) // A non-positive total mass.
        };

        foreach (var distribution in invalidDistributions)
        {
            var random = new CountingDrawRandom(0.5d); // A generator that must not be accessed.
            var error = Assert.Throws<InvalidOperationException>(() => Choose(distribution, random));
            Assert.Equal("SAMPLER_INVALID_PROBABILITY_MASS", error.Message); // A separate stable message.
            Assert.Equal(0, random.DrawCount); // Not one throw before the refusal.
        }

        AssertWithinBudget();
    }

    // The greedy choice with a zero temperature does not access the random number
    // generator at all; the ordinary choice accesses it exactly once.
    [Fact]
    public void GreedyChoiceDrawsNothing_AndStochasticChoiceDrawsOnce()
    {
        float[] logits = [2f, 0f, -5f];

        var greedyRandom = new CountingDrawRandom(0.5d);
        var greedy = Sample(ToTensor(logits), greedyRandom, temperature: 0f, topK: 0, topP: 1f);
        Assert.Equal(P08SamplerCompositionReference.SelectGreedily(logits), greedy);
        Assert.Equal(0, greedyRandom.DrawCount); // The greedy choice does not touch the generator.

        var stochasticRandom = new CountingDrawRandom(0.5d);
        _ = Sample(ToTensor(logits), stochasticRandom, temperature: 1f, topK: 0, topP: 1f);
        Assert.Equal(1, stochasticRandom.DrawCount); // The ordinary choice makes exactly one throw.

        AssertWithinBudget();
    }

    // ── Auxiliary constructions of the check ─────────────────────────────────────

    // An access to the product sampler with a count of the assigned dose.
    private int Sample(Tensor logits, Random random, float temperature, int topK, float topP)
    {
        _samplerCalls++; // One more access to the sampler.
        return Sampler.Sample(logits, random, temperature, topK, topP);
    }

    // An access to the narrow inner entry of the distribution: the public entry does not
    // allow a corrupted or incomplete total mass to be set directly.
    private int Choose(Tensor probabilities, Random random)
    {
        _samplerCalls++; // One more access to the sampler.
        return Sampler.MultinomialSample(probabilities, random);
    }

    // The assigned dose of accesses to the sampler is not exceeded.
    private void AssertWithinBudget()
        => Assert.True(
            _samplerCalls <= SamplerCallBudget,
            $"SAMPLER_UPPER_TAIL_BUDGET_EXCEEDED:{_samplerCalls}");

    // A ready probability distribution in the product form of a tensor.
    private static Tensor Probabilities(params float[] values) => ToTensor(values);

    // A set of numbers into a one-dimensional tensor of the product form.
    private static Tensor ToTensor(float[] values)
        => new((float[])values.Clone(), new TensorShape(values.Length));

    // The saved logits of a row of the eighth experiment after training: read only.
    private static float[] LoadSavedLogits(string rowIdentifier)
    {
        using var saved = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            FindRepositoryRoot(),
            "experiments-v2", "RP01-MICRO", "P0801", "results", "attempt-0001", "after.json")));
        var row = saved.RootElement.GetProperty("rows").EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == rowIdentifier);
        return [.. row.GetProperty("logits").EnumerateArray().Select(value => value.GetSingle())];
    }

    // The climb from the build folder to the repository root: the paths do not depend on the launch location.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory); // The folder of the built tests.
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName; // The root is found by the solution file.

            current = current.Parent; // Otherwise we climb one more level up.
        }

        throw new DirectoryNotFoundException("SAMPLER_UPPER_TAIL_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }

    // A generator with one value given in advance and a counter of accesses.
    private sealed class CountingDrawRandom(double value) : Random
    {
        private readonly double _value = value; // The very value that the choice will receive.

        public int DrawCount { get; private set; } // How many times the choice accessed the generator.

        public override double NextDouble()
        {
            DrawCount++; // An access is counted before the number is given out.
            return _value;
        }
    }
}
