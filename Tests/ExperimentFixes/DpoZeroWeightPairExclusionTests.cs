// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Layers;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

// What is checked here, in human terms.
//
// The preference training module receives a set of training pairs; each has a weight, the relative
// strength of its contribution. Weight zero means "this pair teaches nothing".
//
// What was wrong. The weight of each pair passed twice through a lower threshold of one hundredth: in
// the averaging denominator and in the weight of the pair itself. So a pair with a weight of EXACTLY zero contributed
// in two ways at once: it computed its own gradient and inflated the denominator, taking away from
// the needed pair almost a percent of its influence. And the set paid the full price for such a pair: four forward
// and two backward passes.
//
// What was measured. Experiment one hundred and fourteen (`experiments-v2/RP01-MICRO/P11401`) recorded this on two
// pairs from one restored trained start: the denominator 1.01 instead of 1.0; the relative
// weight of the needed pair 0.990099 instead of 1.0; the zero pair's own gradient minus 0.0053630364;
// a divergence of the trained weights from the control of 3.2 times ten to the minus seventh, with fingerprints that differ
// byte for byte. The arm with the exclusion of an exactly zero weight matched the control training WITHOUT the extra
// pair BYTE FOR BYTE: the same trained weights, the same optimizer moments, a value divergence of zero.
//
// What it became. A pair with a raw weight of exactly zero is excluded before the loss, the gradient and the averaging.
// The denominator and the normalised weights are computed only over the active pairs. A set in which no active
// pairs remain is a case without an update.
//
// What these checks do NOT prove. They do not prove an improvement in the quality of answers: the experiment directly
// recorded that with one update not a single answer of the panel moved and the degeneration threshold was not
// exceeded. They prove nothing about negative weights, not-a-number values and infinities:
// that is a separate subcase. And they do NOT cure the second half of the problem: the lower threshold still raises any
// POSITIVE weight below one hundredth to one hundredth, so a weight of one
// millionth and a weight of one hundredth remain indistinguishable. That is a separate work order.
//
// A named difference in behaviour. A set where ALL the weights equal zero used to train at full strength:
// the threshold raised each weight to one hundredth, and the pairs shared the influence equally. Now such a set
// teaches nothing. This is a correction of an error, not a deterioration.
//
// Sensitivity to a mutation. All three checks must fail on the former logic: there the trained
// state diverged from the control, the readings of the step were diluted by the weight of the zero pair, the cost of the step
// was twice as high, and a set of nothing but zeros published an ordinary trained step.
public sealed class DpoZeroWeightPairExclusionTests
{
    // A tiny model of the engineering harness: no training claims are made on it.
    private static readonly ModelConfig Config = new()
    {
        VocabSize = 256,
        ContextLen = 8,
        HiddenDim = 8,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 16
    };

    // The record of the step readings is compared as a whole, so its form is fixed once.
    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    // ── Requirement 1: a zero pair does not change the trained state ────────────

    [Fact]
    public void PairWithZeroWeight_LeavesTrainedStateIdenticalToTrainingWithoutThatPair()
    {
        var root = NewRoot("zero-weight-vs-without");

        // Two independent starts from one and the same construction: separate weights, a separate
        // frozen reference, separate optimizer moments. Otherwise the arms would influence each other.
        var withZero = Fixture();
        var without = Fixture();

        // Both starts must begin with one and the same bytes, otherwise there is nothing to compare.
        Assert.Equal(Bytes(without.Policy), Bytes(withZero.Policy));

        // The arm "as in production": the needed pair with weight one and the extra pair with a weight of exactly zero.
        var pairsWithZero = new[]
        {
            Pair(withZero.Tokenizer, "a", "b", "cc", weight: 1f),
            Pair(withZero.Tokenizer, "d", "ee", "f", weight: 0f)
        };

        // The control arm: the same needed pair and nothing more.
        var pairsWithout = new[]
        {
            Pair(without.Tokenizer, "a", "b", "cc", weight: 1f)
        };

        var trainerWithZero = Trainer(withZero, Path.Combine(root, "with-zero"), pairsWithZero[0].Batch);
        var trainerWithout = Trainer(without, Path.Combine(root, "without"), pairsWithout[0].Batch);

        var metricsWithZero = trainerWithZero.StepVector(pairsWithZero, 1);
        var metricsWithout = trainerWithout.StepVector(pairsWithout, 1);

        // THE MAIN POINT: the trained weights match byte for byte. The zero pair did not move a single bit.
        Assert.Equal(Bytes(without.Policy), Bytes(withZero.Policy));
        // The optimizer's accumulator of corrections matches byte for byte too.
        Assert.Equal(
            trainerWithout.ExportOptimizerState().ToBytes(),
            trainerWithZero.ExportOptimizerState().ToBytes());
        // An update took place in both arms: this is the exclusion of the pair's CONTRIBUTION, not of the whole step.
        Assert.Equal(1, trainerWithZero.ExportOptimizerState().Step);
        Assert.Equal(1, trainerWithout.ExportOptimizerState().Step);
        // The frozen reference did not change in either arm: only what is permitted is trained.
        Assert.Equal(Bytes(without.Reference), Bytes(withZero.Reference));
        // The readings of the step match as a whole too: not a single field is diluted by the zero pair.
        Assert.Equal(
            JsonSerializer.Serialize(metricsWithout, Json),
            JsonSerializer.Serialize(metricsWithZero, Json));
    }

    // ── Requirement 2: the denominator and weight of the needed pair are not diluted ──

    [Fact]
    public void ZeroWeightPair_NeitherDilutesTheNeededPairNorCostsAnyModelPass()
    {
        var root = NewRoot("no-dilution-and-no-price");
        var fixture = Fixture();

        var pairs = new[]
        {
            Pair(fixture.Tokenizer, "a", "b", "cc", weight: 1f),
            Pair(fixture.Tokenizer, "d", "ee", "f", weight: 0f)
        };

        var trainer = Trainer(fixture, root, pairs[0].Batch);
        // The observer of the step stages counts the actual passes of the model: this is what shows the cost.
        var timing = new DpoStepVectorTiming();

        var metrics = trainer.StepVector(pairs, 1, timing);

        // The needed pair received its WHOLE weight: with one active pair its normalised weight equals
        // one, so the share of pairs with a positive margin can only be zero or one.
        // Formerly it equalled 0.990099 or 0.00990099, the numbers of a diluted denominator.
        Assert.True(
            metrics.Accuracy is 0f or 1f,
            "доля пар с положительным запасом разбавлена весом нулевой пары: " + metrics.Accuracy);

        var snapshot = timing.Snapshot();
        // The step ended with an ordinary return, not with an exception.
        Assert.Equal("RETURNED", snapshot.Outcome);
        // EXACTLY ONE pair of the two is processed: the excluded pair did not enter the loop.
        Assert.Equal(1, snapshot.VectorBatchesCompleted);
        // The cost of the step: two sides of one pair for the reference, two for the trained model, two backward
        // passes. Formerly there were four of each, that is, twice as expensive with the same training result.
        Assert.Equal(2, snapshot.ReferenceForward.CompletedCalls);
        Assert.Equal(2, snapshot.PolicyForward.CompletedCalls);
        Assert.Equal(2, snapshot.Backward.CompletedCalls);
        // The weight optimizer is called once for the whole set: this did not change.
        Assert.Equal(1, snapshot.ApplyOptimizer.CompletedCalls);
    }

    // ── Requirement 3: an empty active set is a case without an update ──────────

    [Fact]
    public void SetWhereEveryWeightIsZero_ReportsNoUpdateInsteadOfTakingAStep()
    {
        var root = NewRoot("all-weights-zero");
        var fixture = Fixture();

        // The set is valid and admitted, but not one of its pairs asks to be counted.
        var pairs = new[]
        {
            Pair(fixture.Tokenizer, "a", "b", "cc", weight: 0f),
            Pair(fixture.Tokenizer, "d", "ee", "f", weight: 0f)
        };

        var trainer = Trainer(fixture, root, pairs[0].Batch);
        var weightsBefore = Bytes(fixture.Policy);
        var optimizerBefore = trainer.ExportOptimizerState().ToBytes();

        var metrics = trainer.StepVector(pairs, 1);

        // The result SAYS that there was no update: this is a separate field, not zeros in the readings.
        Assert.NotNull(metrics.UpdateApplied);
        Assert.False(metrics.UpdateApplied!.Value);
        // The step number in the receipt is kept: it shows exactly which step gave no update.
        Assert.Equal(1, metrics.Step);
        // There are no accumulated values, because not a single pair was counted.
        Assert.Equal(0f, metrics.Loss);
        Assert.Equal(0f, metrics.RewardMargin);

        // The weights did not change by a single bit.
        Assert.Equal(weightsBefore, Bytes(fixture.Policy));
        // The weight optimizer was not called: its state and step number are the former ones.
        Assert.Equal(optimizerBefore, trainer.ExportOptimizerState().ToBytes());
        Assert.Equal(0, trainer.ExportOptimizerState().Step);
        // There was no publication of a completed step: neither a checkpoint file nor a readings file.
        Assert.False(File.Exists(Path.Combine(root, DpoTrainer.BuildPolicyCheckpointFileName(1))));
        Assert.False(File.Exists(Path.Combine(root, DpoTrainer.BuildMetricsFileName(1))));
    }

    // ── Harness ─────────────────────────────────────────────────────────────────

    // Pair assembles one admitted training pair with an EXPLICITLY named weight. The admission is drawn up
    // by the product preparer of exact pairs: the weight does not replace the admission, and a pair excluded by weight
    // remains an admitted pair.
    private static DpoVectorBatch Pair(
        BpeTokenizer tokenizer,
        string prompt,
        string chosen,
        string rejected,
        float weight)
        => new(
            DpoExactPairMaterial.CreateBatch(
                tokenizer,
                prompt,
                chosen,
                rejected,
                DpoTrainerPairCustoms.CreateAdmitted(
                    prompt,
                    chosen,
                    rejected,
                    DpoPairSideAuthorKind.DeterministicGenerator,
                    DpoPairSideAuthorKind.DeterministicGenerator,
                    "simulation").Admission),
            [1f, 0f],
            weight);

    // Tokenizer builds a tiny vocabulary of word pieces for the engineering harness.
    private static BpeTokenizer Tokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("fixture", 256);
        return tokenizer;
    }

    // PlainModel builds a model with deterministic initial values: two starts
    // built this way are identical byte for byte.
    private static LlmModel PlainModel()
    {
        var model = new LlmModel(Config);
        var random = new Random(73);
        foreach (var parameter in model.Parameters())
            for (var i = 0; i < parameter.Value.Data.Length; i++)
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1
                    ? 1
                    : (float)(random.NextDouble() - .5) * .15f;

        return model;
    }

    // ModelFixture is one independent start: the trained model, the frozen reference, the vocabulary,
    // the adapter settings, the source of randomness and the adapters themselves.
    private sealed record ModelFixture(
        LlmModel Policy,
        LlmModel Reference,
        BpeTokenizer Tokenizer,
        LoraConfig Lora,
        LoraPairRandomSeedAuthority Seeds,
        IReadOnlyList<LoraLinear> Adapters);

    // Fixture builds such an independent start.
    private static ModelFixture Fixture()
    {
        var policy = PlainModel();
        var reference = PlainModel();
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy, reference, lora,
            seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain,
            seeds.ReferenceDropoutStreamDomain);
        // The reference is frozen: its parameters receive no gradient at any step.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        return new(policy, reference, Tokenizer(), lora, seeds, applied.FirstModelAdapters);
    }

    // Trainer assembles a product trainer for this start. The execution profile is taken from
    // THE SAME pair on which the step will train, so that the profile describes the real material.
    private static DpoTrainer Trainer(ModelFixture fixture, string path, DpoBatch profileBatch)
    {
        var recipient = DpoProjectLoraRecipient.Capture(
            fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        return DpoTrainer.CreateForProjectLora(
            fixture.Policy,
            fixture.Reference,
            path,
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient,
            DpoExecutionProfile.Capture(profileBatch, recipient.Bindings),
            null,
            null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)));
    }

    // Bytes takes a full snapshot of the model's state: it is by this snapshot that the arms are compared.
    private static byte[] Bytes(LlmModel model)
    {
        using var stream = new MemoryStream();
        model.SaveCheckpointToStream(stream);
        return stream.ToArray();
    }

    // NewRoot creates a separate directory of the engineering check under the training artifacts tree.
    private static string NewRoot(string name)
    {
        var repository = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        // The repository root is recognised by the preference training project file.
        Assert.True(File.Exists(Path.Combine(repository, "11.DPO", "DPO.csproj")));
        var root = Path.Combine(
            repository, "training-artifacts", "engineering-checks",
            "dpo-zero-weight-exclusion-20261102", name + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    // TestLease issues a permit to change the weights for the engineering harness.
    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();
        public void Dispose() { }
    }
}
