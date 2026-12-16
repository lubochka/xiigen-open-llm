// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Checks of the transfer of successive cut-offs into the product (R28-S1, the second part).
//
// What is checked, in human terms. A user can set two limits on choosing
// the next token at once: how many candidates to keep and what total probability
// they must gather. Formerly, with the number of candidates set, the second limit silently
// disappeared. Now the mask by the number of candidates works first, and the cut-off by the probability
// sum computes the sum already over this short list.
//
// How the candidate composition is proved. The product choice function returns only
// a token number, so the composition is restored through its own public entry: a random
// value runs over the interval from zero to one, and which token came out
// shows both the set of candidates and the boundaries of their intervals. The expectation is computed by a separate
// independent reference, and for the real numbers of experiment eight also by the saved file
// of arm B, from which the numbers are READ and not typed into the code.
//
// The limit of these checks. Resources are not measured here at all: that is a separate work order,
// the status of the resource axis stays "not measured". The historical files of experiment eight,
// its receipts and the experimental copy of arm B are not changed and are only read.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Diagnostics;
using System.Text.Json;
using Inference;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TransformerModel;
using TransformerModel.Caching;
using TransformerModel.Config;

/// <summary>Checks of the successive cut-offs "first the number of candidates, then the probability sum".</summary>
public sealed class P08SamplerCompositionTests
{
    // The settings of comparing the arms of experiment eight: exactly those recorded in its evidence.
    private const float ArmTemperature = 1.0f; // The output temperature of both arms of the experiment.
    private const int ArmTopK = 2; // How many candidates the first rule keeps.
    private const float ArmTopP = 0.6f; // What total probability the second rule gathers.
    private const int ArmSeed = 20261027; // The random seed of each output of the experiment.

    // How close to the boundary of an interval the test random values are taken.
    private const double BoundaryProbe = 1e-6;
    // How many test points are taken in order to see the WHOLE set of reachable tokens.
    private const int SupportProbePoints = 512;
    // The tolerance of comparing the probabilities: the product computes in single precision, the reference in double.
    private const double ProbabilityTolerance = 1e-5;

    /// <summary>
    /// (a) The real numbers of experiment eight through the real text generator, on the HISTORICAL
    /// route WITHOUT the admission of a whole character. The product generator is really called, creates
    /// the random seed itself, decodes the output token itself; the expected token is read from
    /// the saved file of arm B.
    ///
    /// Why the route is named in the name of the check. The admission of a whole character became the default behaviour and
    /// legitimately forbids candidate 182, byte 0xB6, a lone continuation byte of a multi-byte
    /// sequence. The saved composition of arm B for this row of the experiment contains exactly it, and
    /// a saved measurement is not rewritten for a new behaviour. The name says this directly so that
    /// the check does not look like proof of the current default behaviour.
    /// </summary>
    [Theory]
    [InlineData("T1")]
    [InlineData("T2")]
    [InlineData("E1")]
    [InlineData("E2")]
    public void HistoricalRouteWithoutWholeCharacterAdmissionReproducesTheSavedArmBAnswerOfTheEighthExperiment(string rowIdentifier)
    {
        var savedRow = LoadSavedRow(rowIdentifier); // The saved reading of the experiment's row.
        var expected = LoadExpectedArmBSample(rowIdentifier); // The expectation of arm B from the saved file.
        var tokenizer = LoadExperimentTokenizer(); // The same byte-level text tokenizer as in the experiment.

        // The text tokenizer must give exactly the prompt's token numbers that are saved in the experiment:
        // this proves that the check works with the same string and not with a similar one.
        Assert.Equal(savedRow.PromptTokenIds, tokenizer.Encode(savedRow.Prompt));

        // Transfer R30-S1: the carrier model is replaced with the real restored state S1
        // of experiment eight. What goes into the product choice now is numbers received FROM THE MODEL;
        // the saved logits stay only the reference of the comparison.
        var model = RestoreEighthExperimentTrainedState();
        var trainableBefore = ParameterValuesHash(model, trainable: true); // The fingerprint of the trained arrays before the output.
        var frozenBefore = ParameterValuesHash(model, trainable: false); // The fingerprint of the frozen base before the output.

        int samplerCalls = 0; // How many times the generator called the token choice function.
        bool calledByProductGenerator = false; // Whether the product generator was in the call chain.
        float observedTemperature = float.NaN; // The temperature that the generator itself passed.
        int observedTopK = -1; // The number of candidates that the generator itself passed.
        float observedTopP = float.NaN; // The probability sum that the generator itself passed.
        float[] modelLogitValues = []; // The numbers that the model itself output.
        int samplerDraws = -1; // How many times the choice accessed the random number source.

        var generator = new TextGenerator(
            model,
            tokenizer,
            layers => new KvCache(layers),
            (modelLogits, random, temperature, topK, topP) =>
            {
                samplerCalls++; // We count actual calls: a created object is not considered a call.
                calledByProductGenerator = CallChainContainsProductGenerator(); // A snapshot of the chain of calling frames.
                observedTemperature = temperature; // We remember what exactly the generator brought.
                observedTopK = topK;
                observedTopP = topP;
                // The snapshot of the model's numbers is made before the choice: the comparison with the reference goes by them.
                modelLogitValues = [.. modelLogits.Data];
                // The expense of randomness is counted separately, but the random source stays the same one that the generator gave.
                var countingRandom = new CountingDrawRandom(random);
                var selected = Sampler.Sample(modelLogits, countingRandom, temperature, topK, topP);
                samplerDraws = countingRandom.Draws;
                return selected;
            });

        // THE HISTORICAL ROUTE IS CALLED EXPLICITLY, THE ADMISSION FLAG IS OFF. The generation core is called
        // directly because the experiment was measured on the route without the admission of a whole character, and only this way
        // is the saved composition of arm B reproduced bit for bit. The reference is not touched. The other parameters
        // repeat the entry that observes the first decision one to one: observing the first decision
        // gives the same prefill and continuation numbers that are checked below.
        var firstDecision = new TextGenerator.FirstDecisionCapture();
        var receipt = generator.GenerateCore(
            savedRow.Prompt, maxNewTokens: 1, ArmTemperature, ArmTopK, ArmTopP, ArmSeed,
            CancellationToken.None, detailed: true, verifiedEosToken: null,
            firstDecision: firstDecision, wholeCharacterAdmission: false);

        // The generator called the choice function exactly once: one new token, one choice.
        Assert.Equal(1, samplerCalls);
        // The call came precisely from the product generator, not from the body of the check.
        Assert.True(calledByProductGenerator, "Выбор знака обязан быть вызван продуктовым порождателем текста.");
        // The generator brought to the choice exactly the experiment's settings that were passed to it.
        Assert.Equal(ArmTemperature, observedTemperature);
        Assert.Equal(ArmTopK, observedTopK);
        Assert.Equal(ArmTopP, observedTopP);
        // The prefill is performed in one forward pass, there are no continuations.
        Assert.Equal(1, firstDecision.PrefillCalls);
        Assert.Equal(0, firstDecision.DecodeCalls);

        // The numbers of the model itself are compared with the saved reference over the whole length of the vocabulary.
        // The tolerance is fixed in advance and is not increased on a divergence.
        Assert.Equal(savedRow.Logits.Length, modelLogitValues.Length);
        Assert.Equal(256, modelLogitValues.Length);
        for (int index = 0; index < modelLogitValues.Length; index++)
        {
            Assert.True(float.IsFinite(modelLogitValues[index]),
                $"Число модели {index} не конечно: {modelLogitValues[index]}.");
            var allowed = LogitAbsoluteTolerance + (LogitRelativeTolerance * Math.Abs(savedRow.Logits[index]));
            Assert.True(
                Math.Abs(modelLogitValues[index] - savedRow.Logits[index]) <= allowed,
                $"Число модели {index}: ожидалось {savedRow.Logits[index]}, получено {modelLogitValues[index]}, допуск {allowed}.");
        }

        // The chosen token matched the saved answer of arm B for this row.
        Assert.Equal(expected.SelectedTokenId, firstDecision.Decision!.SelectedTokenId);
        // And the generator's decoded answer matched the saved answer of arm B.
        Assert.Equal(expected.DecodedAnswer, receipt.Text);
        // The stochastic choice spent exactly one random value.
        Assert.Equal(1, samplerDraws);
        // The output did not train anything: neither the trained arrays nor the frozen base moved.
        Assert.Equal(trainableBefore, ParameterValuesHash(model, trainable: true));
        Assert.Equal(frozenBefore, ParameterValuesHash(model, trainable: false));
        // The experiment's seed gives exactly the random value at which the saved answer was received.
        Assert.Equal(LoadSharedDraw(), new Random(ArmSeed).NextDouble(), 15);
    }

    /// <summary>
    /// (a) The candidate composition on the real numbers of experiment eight. This is exactly the distinguishing
    /// check: with the former "else if" two candidates remain on row T1 instead of one.
    /// </summary>
    [Theory]
    [InlineData("T1")]
    [InlineData("T2")]
    [InlineData("E1")]
    [InlineData("E2")]
    public void BothLimitsOnSavedExperimentLogitsNarrowTheCandidateSetToTheSavedArmBComposition(string rowIdentifier)
    {
        var savedRow = LoadSavedRow(rowIdentifier); // The saved logits of the experiment's row.
        var expected = LoadExpectedArmBSample(rowIdentifier); // The saved composition of arm B.

        // The independent reference computes the same composition by the description of the rules, without product code.
        var reference = P08SamplerCompositionReference.Compose(savedRow.Logits, ArmTemperature, ArmTopK, ArmTopP);

        // First the reference is compared with the saved file of the experiment: if they diverge, what is at fault
        // is the reference or the reading of the file, not the product, and this has to be seen separately.
        Assert.Equal(expected.SupportTokenIds, reference.TokenIds);
        AssertProbabilitiesClose(expected.SupportProbabilities, reference.Probabilities);

        // Then the product is compared with the reference through its public entry.
        AssertProductCompositionMatchesReference(savedRow.Logits, ArmTemperature, ArmTopK, ArmTopP, reference);

        // And the product's choice with the saved random value matches the saved token.
        Assert.Equal(
            expected.SelectedTokenId,
            SampleWithProduct(savedRow.Logits, LoadSharedDraw(), ArmTemperature, ArmTopK, ArmTopP));
    }

    /// <summary>
    /// (b) Both limits together on a small clear distribution: the composition must narrow
    /// exactly as the independent reference says and become narrower than with the number of candidates alone.
    /// </summary>
    [Fact]
    public void BothLimitsOnASmallDistributionNarrowTheCandidateSetExactlyAsTheReferenceSays()
    {
        // Four clear numbers: after division by a temperature of 1 they stay themselves.
        float[] logits = [4f, 3f, 2f, 1f];

        // Three candidates by the first rule, then a probability sum of 0.7 over the already selected ones.
        var reference = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 3, topP: 0.7f);
        // Only the number of candidates: this is the former behaviour with which the narrowing is compared.
        var candidateCountOnly = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 3, topP: 1f);

        // The reference must show precisely a narrowing: three candidates became two.
        Assert.Equal(new[] { 0, 1, 2 }, candidateCountOnly.TokenIds);
        Assert.Equal(new[] { 0, 1 }, reference.TokenIds);

        // The product with both limits must give the narrowed composition of the reference.
        AssertProductCompositionMatchesReference(logits, 1f, 3, 0.7f, reference);
        // With both limits the third candidate is not reachable with any random value.
        Assert.DoesNotContain(2, ProbeReachableTokens(logits, 1f, 3, 0.7f));
    }

    /// <summary>(c) Only the number of candidates is set: the composition is the former one, the second rule does not interfere.</summary>
    [Fact]
    public void CandidateCountAloneKeepsThePreviousCandidateSet()
    {
        float[] logits = [4f, 3f, 2f, 1f]; // The same clear numbers as in the case with two limits.

        var reference = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 3, topP: 1f);

        // The former behaviour: exactly the three largest candidates remain.
        Assert.Equal(new[] { 0, 1, 2 }, reference.TokenIds);
        AssertProductCompositionMatchesReference(logits, 1f, 3, 1f, reference);
    }

    /// <summary>(d) Only the probability sum is set: the composition is the former one, the first rule is off.</summary>
    [Fact]
    public void ProbabilitySumAloneKeepsThePreviousCandidateSet()
    {
        float[] logits = [4f, 3f, 2f, 1f]; // The same clear numbers for a direct comparison of the cases.

        var reference = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 0, topP: 0.7f);

        // The former behaviour: candidates are gathered in descending order while the sum before them is less than the threshold.
        Assert.Equal(new[] { 0, 1 }, reference.TokenIds);
        AssertProductCompositionMatchesReference(logits, 1f, 0, 0.7f, reference);
    }

    /// <summary>(e) Temperature zero: a greedy choice, no random value is taken at all.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void ZeroOrNegativeTemperatureKeepsTheGreedyChoiceAndDoesNotTouchTheRandomSource(float temperature)
    {
        float[] logits = [1f, 7f, 2f, 7f]; // The largest value occurs twice: equality is checked too.

        // The greedy branch does not depend on the two limits or on the random number source.
        Assert.Equal(
            P08SamplerCompositionReference.SelectGreedily(logits),
            Sampler.Sample(ToTensor(logits), new ThrowingRandom(), temperature, topK: 2, topP: 0.6f));
        Assert.Equal(1, Sampler.Sample(ToTensor(logits), new ThrowingRandom(), temperature, topK: 0, topP: 1f));
    }

    /// <summary>
    /// (f) The rule "at least one candidate remains" with a very small probability sum:
    /// the composition does not become empty, exactly the most probable token remains in it.
    /// </summary>
    [Theory]
    [InlineData(1e-6f)]
    [InlineData(0f)]
    public void AVanishinglySmallProbabilitySumStillLeavesExactlyTheMostLikelyCandidate(float topP)
    {
        float[] logits = [4f, 3f, 2f, 1f]; // The most probable candidate here is number zero.

        var reference = P08SamplerCompositionReference.Compose(logits, temperature: 1f, topK: 3, topP: topP);

        // The composition does not become empty and consists of exactly one most probable candidate.
        Assert.Equal(new[] { 0 }, reference.TokenIds);
        Assert.Equal(1d, Assert.Single(reference.Probabilities), 12);
        AssertProductCompositionMatchesReference(logits, 1f, 3, topP, reference);
    }

    // ── Comparing the product with the reference through the public entry of the product choice function ──

    /// <summary>
    /// Compares the product's candidate composition with the reference without looking inside the product: a random
    /// value runs over the interval, and the tokens that came out show both the set and the boundaries of the intervals.
    /// </summary>
    private static void AssertProductCompositionMatchesReference(
        float[] logits,
        float temperature,
        int topK,
        float topP,
        P08SamplerCompositionReference.Composition reference)
    {
        // The whole reachable set of tokens must match the set of the reference.
        Assert.Equal(reference.TokenIds.ToArray(), ProbeReachableTokens(logits, temperature, topK, topP));

        var boundaries = P08SamplerCompositionReference.CumulativeBoundaries(reference);
        double previousBoundary = 0d; // The left edge of the current candidate's interval.
        for (int position = 0; position < reference.TokenIds.Count; position++)
        {
            double boundary = boundaries[position]; // The right edge of the current candidate's interval.
            // The middle of the interval must choose precisely this candidate.
            Assert.Equal(
                reference.TokenIds[position],
                SampleWithProduct(logits, (previousBoundary + boundary) / 2d, temperature, topK, topP));

            // Slightly to the left of the right edge it is still this candidate: this is how its probability is checked.
            // Only the boundaries between candidates are checked; the last one has no right neighbour.
            if (position + 1 < reference.TokenIds.Count)
            {
                Assert.Equal(
                    reference.TokenIds[position],
                    SampleWithProduct(logits, boundary - BoundaryProbe, temperature, topK, topP));
                // And slightly to the right it is already the next candidate of the composition.
                Assert.Equal(
                    reference.TokenIds[position + 1],
                    SampleWithProduct(logits, boundary + BoundaryProbe, temperature, topK, topP));
            }

            previousBoundary = boundary; // We move to the interval of the next candidate.
        }
    }

    /// <summary>The set of tokens reachable in the product with an even sweep of the random value.</summary>
    private static int[] ProbeReachableTokens(float[] logits, float temperature, int topK, float topP)
    {
        var reachable = new SortedSet<int>(); // The token numbers that the product can output at all.
        for (int point = 0; point < SupportProbePoints; point++)
        {
            // The middles of equal parts of the interval are taken: the extreme point stays strictly less than one.
            double draw = (point + 0.5d) / SupportProbePoints;
            reachable.Add(SampleWithProduct(logits, draw, temperature, topK, topP));
        }

        return [.. reachable];
    }

    /// <summary>One call of the product choice function with a random value set in advance.</summary>
    private static int SampleWithProduct(float[] logits, double draw, float temperature, int topK, float topP)
        => Sampler.Sample(ToTensor(logits), new SingleDrawRandom(draw), temperature, topK, topP);

    /// <summary>Comparing probabilities with a tolerance: the product computes in single precision, the reference in double.</summary>
    private static void AssertProbabilitiesClose(IReadOnlyList<double> expected, IReadOnlyList<double> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (int index = 0; index < expected.Count; index++)
            Assert.True(
                Math.Abs(expected[index] - actual[index]) <= ProbabilityTolerance,
                $"Вероятность кандидата {index}: ожидалось {expected[index]}, получено {actual[index]}.");
    }

    // ── Reading the saved evidence of experiment eight ─────────────────────────────────────

    /// <summary>The saved reading of one row of the experiment: the prompt, its tokens and the logits after training.</summary>
    private sealed record SavedRow(string Prompt, List<int> PromptTokenIds, float[] Logits);

    /// <summary>The saved expectation of arm B: the candidate composition, the chosen token and its decoding.</summary>
    private sealed record ExpectedArmSample(
        int[] SupportTokenIds,
        double[] SupportProbabilities,
        int SelectedTokenId,
        string DecodedAnswer);

    /// <summary>Reads the logits and the prompt of the experiment's row from the reading saved after training.</summary>
    private static SavedRow LoadSavedRow(string rowIdentifier)
    {
        using var saved = JsonDocument.Parse(File.ReadAllText(ExperimentFile("results/attempt-0001/after.json")));
        // The row is chosen by its designation, not by its ordinal number in the file.
        var row = saved.RootElement.GetProperty("rows").EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == rowIdentifier);

        return new SavedRow(
            row.GetProperty("prompt").GetString()!,
            [.. row.GetProperty("prompt_token_ids").EnumerateArray().Select(value => value.GetInt32())],
            [.. row.GetProperty("logits").EnumerateArray().Select(value => value.GetSingle())]);
    }

    /// <summary>Reads the expectation of arm B from the saved comparison of the arms; the numbers are not typed into the code.</summary>
    private static ExpectedArmSample LoadExpectedArmBSample(string rowIdentifier)
    {
        using var arms = JsonDocument.Parse(File.ReadAllText(ExperimentFile("results/attempt-0001/arms.json")));
        // What is needed is the record of precisely arm B and precisely this row of the experiment.
        var sample = arms.RootElement.GetProperty("model_samples").EnumerateArray()
            .Single(candidate => candidate.GetProperty("arm").GetString() == "B" &&
                candidate.GetProperty("row_id").GetString() == rowIdentifier);

        return new ExpectedArmSample(
            [.. sample.GetProperty("support_token_ids").EnumerateArray().Select(value => value.GetInt32())],
            [.. sample.GetProperty("support_probabilities").EnumerateArray().Select(value => value.GetDouble())],
            sample.GetProperty("selected_token_id").GetInt32(),
            sample.GetProperty("decoded_answer").GetString()!);
    }

    /// <summary>Reads the random value common to both arms, recorded in the comparison of the arms.</summary>
    private static double LoadSharedDraw()
    {
        using var arms = JsonDocument.Parse(File.ReadAllText(ExperimentFile("results/attempt-0001/arms.json")));
        return arms.RootElement.GetProperty("shared_draw").GetDouble();
    }

    /// <summary>Loads the same byte-level text tokenizer that experiment eight used.</summary>
    private static BpeTokenizer LoadExperimentTokenizer()
        => BpeTokenizer.Load(ExperimentFile("src/byte-identity-tokenizer.json"));

    /// <summary>The path to a file of the host of experiment eight; the files themselves are only read and are not changed.</summary>
    private static string ExperimentFile(string relativePath)
        => Path.Combine(FindRepositoryRoot(), "experiments-v2", "RP01-MICRO", "P0801",
            relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Climbs from the build folder to the repository root so that the paths do not depend on the way of launching.</summary>
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln"))) return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("P08_SAMPLER_COMPOSITION_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }

    // ── Auxiliary constructions of the check ────────────────────────────────────────────────

    /// <summary>Turns a set of numbers into a one-dimensional tensor of the product form.</summary>
    private static Tensor ToTensor(float[] logits) => new((float[])logits.Clone(), new TensorShape(logits.Length));

    /// <summary>
    /// The generator's carrier model: its numbers do not take part in the choice, it is needed only so that
    /// the real product generator can perform its ordinary forward pass.
    /// It is not the trained state of experiment eight; that state lives in its receipt.
    /// It stays for the checks that do not need a real trained state.
    /// </summary>
    private static LlmModel CreateCarrierModel(int vocabSize, int contextLength)
    {
        var model = new LlmModel(new ModelConfig
        {
            VocabSize = vocabSize,
            ContextLen = contextLength,
            HiddenDim = 8,
            NumLayers = 1,
            NumHeads = 2,
            NumKvHeads = 1,
            FfnHiddenDim = 16
        });
        // All the weights are zeroed: the forward pass must be fully predictable and finite.
        foreach (var parameter in model.BaseParameters) Array.Clear(parameter.Value.Data);
        return model;
    }

    // ── Restoring the real trained state of experiment eight (transfer R30-S1) ──────────────

    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"; // The topology text of the set's producer.
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"; // The text of the adapter settings.
    private const string AdapterStream = "rms-row-reduce-probe-v1"; // The random number stream of the adapters.
    private const ulong SeedBase = 62001UL; // The seed of the initial values of the frozen base.
    private const ulong SeedLora = 62002UL; // The seed of the initial values of the adapters.
    // The tolerance of comparing the model's numbers with the saved reference, fixed by the repair plan.
    private const double LogitAbsoluteTolerance = 1e-5;
    private const double LogitRelativeTolerance = 1e-4;

    /// <summary>
    /// Restores exactly the state S1 from which experiment eight took its readings:
    /// the same numeric configuration of the donor, the same seed of the base, the same adapters and stream,
    /// the weights after training and the snapshot of the random number generator. The fingerprints of all three
    /// saved files are compared with the readings of the experiment BEFORE the state is read.
    /// No training optimizer is created here: what is checked is the output, not a continuation of training,
    /// and the step counter 404 from the readings is not passed off as a new update performed.
    /// </summary>
    private static LlmModel RestoreEighthExperimentTrainedState()
    {
        using var metrics = JsonDocument.Parse(File.ReadAllBytes(ExperimentFile("results/attempt-0001/metrics.json")));
        var savedState = metrics.RootElement.GetProperty("learning").GetProperty("saved_state");

        // First the fingerprints of the saved files are compared, and only then are they read.
        AssertDeclaredFileHash("results/attempt-0001/S1.weights.bin", savedState.GetProperty("weights_sha256").GetString()!);
        AssertDeclaredFileHash("results/attempt-0001/S1.optimizer.bin", savedState.GetProperty("optimizer_sha256").GetString()!);
        AssertDeclaredFileHash("results/attempt-0001/S1.rng.json", savedState.GetProperty("random_sha256").GetString()!);

        // The numeric configuration is taken from the description of the donor's generation and is not typed into the code.
        using var generation = JsonDocument.Parse(File.ReadAllBytes(DonorFile("generation.json")));
        var modelBlock = generation.RootElement.GetProperty("model");
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(),
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(),
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(),
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(),
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(),
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(),
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(),
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(),
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle()
        };

        var lora = new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
        var randomIdentity = new LlmModelRandomStateIdentity(Sha256OfText(TopologyLiteral), Sha256OfText(LoraLiteral));
        var randomSnapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes(ExperimentFile("results/attempt-0001/S1.rng.json")))
            ?? throw new InvalidOperationException("P08_S1_RANDOM_SNAPSHOT_UNREADABLE");

        LlmModel model;
        using (Initializers.UseDeterministicSeed(SeedBase)) model = new LlmModel(config); // The same base.
        LoraApplicator.ApplySeeded(model, lora, SeedLora, AdapterStream); // The same adapters and stream.
        model.LoadCheckpoint(ExperimentFile("results/attempt-0001/S1.weights.bin")); // The weights AFTER training.
        model.RestoreRandomState(randomSnapshot, randomIdentity); // The random generator with a check of the identifiers.

        // The bytes of the checkpoint in memory must match the saved weights file:
        // a match of one output token is not enough to prove the state.
        using var inMemory = new MemoryStream();
        model.SaveCheckpointToStream(inMemory);
        Assert.Equal(
            savedState.GetProperty("weights_sha256").GetString(),
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(inMemory.ToArray())).ToLowerInvariant());

        return model;
    }

    /// <summary>Compares the fingerprint of a saved file of the experiment with the one declared in its readings.</summary>
    private static void AssertDeclaredFileHash(string relativePath, string declaredSha256)
    {
        var actual = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(ExperimentFile(relativePath))))
            .ToLowerInvariant();
        Assert.Equal(declaredSha256, actual);
    }

    /// <summary>The fingerprint of all the values of the model's trained or frozen arrays.</summary>
    private static string ParameterValuesHash(LlmModel model, bool trainable)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            foreach (var parameter in model.Parameters().Where(p => p.Value.RequiresGrad == trainable))
                foreach (var value in parameter.Value.Data)
                    writer.Write(value);
        }

        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(buffer.ToArray())).ToLowerInvariant();
    }

    /// <summary>The fingerprint of the identifier string of the random number generator's snapshot.</summary>
    private static string Sha256OfText(string text)
        => Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)))
            .ToLowerInvariant();

    /// <summary>The path to a file of the donor's common trained start; the files are only read.</summary>
    private static string DonorFile(string relativePath)
        => Path.Combine(FindRepositoryRoot(), "experiments-v2", "RP01-MICRO", "_shared-learned-starts",
            "h64-rms-row", "v1", relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>A random source that counts the accesses and passes them to the generator's real random source.</summary>
    private sealed class CountingDrawRandom(Random inner) : Random
    {
        private readonly Random _inner = inner; // The real random source created by the product generator.

        public int Draws { get; private set; } // How many values the choice took.

        public override double NextDouble()
        {
            Draws++;
            return _inner.NextDouble();
        }
    }

    /// <summary>Checks that the call came from the product text generator and not from the body of the check.</summary>
    private static bool CallChainContainsProductGenerator()
        => new StackTrace(fNeedFileInfo: false).GetFrames()
            .Any(frame => frame.GetMethod()?.DeclaringType == typeof(TextGenerator));

    /// <summary>A random number source with one value set in advance.</summary>
    private sealed class SingleDrawRandom(double value) : Random
    {
        private readonly double _value = value; // The very value that the choice will receive.
        public override double NextDouble() => _value;
    }

    /// <summary>A random source that fails on access: a greedy choice must not touch it.</summary>
    private sealed class ThrowingRandom : Random
    {
        public override double NextDouble()
            => throw new InvalidOperationException("P08_GREEDY_MUST_NOT_USE_RANDOM");
    }
}
