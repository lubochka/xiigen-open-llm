// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

// Q25 / FIX-PD, area of applicability only. The shortened per-side forward was measured
// with every neuron-dropout probability (dropout in the LoRA overlay) at zero. The card
// limits it to that area: nonzero or unknown dropout keeps the previous padded forward,
// because dropout draws one random number per input element, so a shorter input changes
// the whole following random stream and with it the model's own answer.
//
// This is a path-selection check on one minimal pair through the ordinary caller
// DpoTrainer.ForwardPolicyBatchLogProbs, the method the training step uses for the policy
// forward. It is not a scientific rerun: no training campaign, no memory-peak measurement,
// no bitwise comparison.
public sealed class DpoValidLengthDropoutScopeTests(ITestOutputHelper output) : IDisposable
{
    // The same tiny shape the shifted-context and valid-length checks already use, so the
    // window is wider than the pair and this check is about dropout, not about capacity.
    private static readonly ModelConfig Config = new()
    {
        VocabSize = 256,
        ContextLen = 16,
        HiddenDim = 8,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 16
    };

    private readonly string _root = Path.Combine(
        Path.GetTempPath(), $"dpo-dropout-scope-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ZeroDropoutTakesOwnSideLengthWhileNonzeroDropoutKeepsThePaddedRow()
    {
        // Byte tokenizer: one letter is one token, so the lengths below are the token lengths.
        var tokenizer = Tokenizer();
        // Prompt "a" is 1. Chosen "b" is 1, so the chosen side is 2. Rejected "cd" is 2,
        // so the rejected side is 3. The shared padded row of the pair is therefore 3.
        var batch = Pair(tokenizer, "a", "b", "cd");
        var material = batch.ExactMaterial!;
        Assert.Equal(2, material.ChosenLength);
        Assert.Equal(3, material.RejectedLength);
        Assert.Equal(3, material.SequenceLength);

        // Success case: dropout off, so the short side enters with its own useful length.
        var (zeroChosen, zeroRejected) = ForwardLengths(batch, dropout: 0f, "zero-dropout");
        Assert.Equal(material.ChosenLength - 1, zeroChosen);
        Assert.Equal(material.RejectedLength - 1, zeroRejected);
        // The short side is the discriminating one: its own length is not the shared row.
        Assert.NotEqual(material.SequenceLength - 1, zeroChosen);

        // The failure that must disappear: with dropout on, the short side must NOT be shortened.
        var (dropChosen, dropRejected) = ForwardLengths(batch, dropout: .1f, "positive-dropout");
        Assert.Equal(material.SequenceLength - 1, dropChosen);
        Assert.Equal(material.SequenceLength - 1, dropRejected);
        // Both sides are back on the shared padded row, exactly as before this optimization.
        Assert.Equal(dropChosen, dropRejected);
        // And the two modes really differ on the short side, so the gate is doing the work.
        Assert.NotEqual(zeroChosen, dropChosen);

        output.WriteLine(
            $"pair: chosen useful {material.ChosenLength}, rejected useful {material.RejectedLength}, " +
            $"shared material {material.SequenceLength}; shifted profile on in both runs.");
        output.WriteLine(
            $"dropout 0: chosen forward {zeroChosen}, rejected forward {zeroRejected} " +
            "-> each side's own useful length minus the shifted token.");
        output.WriteLine(
            $"dropout 0.1: chosen forward {dropChosen}, rejected forward {dropRejected} " +
            "-> previous padded row minus the shifted token, for both sides.");
        output.WriteLine(
            "historical peak 1348935680 -> 1714892800 (+27.13%) was not remeasured and is not closed.");
    }

    // Build a trainer for the given dropout probability and return the number of input
    // positions each side's policy forward actually received.
    private (int Chosen, int Rejected) ForwardLengths(DpoBatch batch, float dropout, string folder)
    {
        var fixture = Fixture(dropout);
        var trainer = Trainer(fixture, Path.Combine(_root, folder), batch);
        // FIX-NH: the graph records the width of the token tensor the trainer actually
        // handed to the model, which is the input length this check is about. The logit
        // row count is no longer that number: since FIX-NH the output projection
        // computes only the scored rows, so a shorter projection result would otherwise
        // be mistaken for a shorter input.
        var chosen = GraphForwardRowCount(PolicyGraph(trainer, fixture.Policy, batch, chosen: true));
        var rejected = GraphForwardRowCount(PolicyGraph(trainer, fixture.Policy, batch, chosen: false));
        return (chosen, rejected);
    }

    private static readonly MethodInfo ProductForwardPolicyBatchLogProbs =
        typeof(DpoTrainer).GetMethod("ForwardPolicyBatchLogProbs", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException("DPO_VALID_LENGTH_FORWARD_MISSING");

    private static readonly Type GraphType =
        typeof(DpoTrainer).GetNestedType("PolicyLogProbGraph", BindingFlags.NonPublic)
        ?? throw new MissingMethodException("DPO_VALID_LENGTH_GRAPH_MISSING");

    private static object PolicyGraph(DpoTrainer trainer, LlmModel model, DpoBatch batch, bool chosen)
        => Unwrap<object>(() => ProductForwardPolicyBatchLogProbs.Invoke(trainer, [model, batch, chosen]))!;

    // FIX-NH: the measured width of the input the model received for this side.
    private static int GraphForwardRowCount(object graph)
        => (int)GraphType.GetProperty("ForwardRowCount", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(graph)!;

    private static T Unwrap<T>(Func<object?> call)
    {
        try { return (T)call()!; }
        catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
        {
            throw wrapped.InnerException;
        }
    }

    private static DpoBatch Pair(BpeTokenizer tokenizer, string prompt, string chosen, string rejected)
        => DpoExactPairMaterial.CreateBatch(tokenizer, prompt, chosen, rejected,
            DpoTrainerPairCustoms.CreateAdmitted(prompt, chosen, rejected,
                DpoPairSideAuthorKind.DeterministicGenerator,
                DpoPairSideAuthorKind.DeterministicGenerator,
                "dropout-scope").Admission);

    private static BpeTokenizer Tokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("fixture", 256);
        return tokenizer;
    }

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

    // One independent policy/reference pair with its own overlay, so the two dropout runs
    // never share weights, adapters or random streams.
    private static (LlmModel Policy, LlmModel Reference, LoraConfig Lora, LoraPairRandomSeedAuthority Seeds,
        IReadOnlyList<LoraLinear> Adapters) Fixture(float dropout)
    {
        var policy = PlainModel();
        var reference = PlainModel();
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = dropout, TargetModules = ["q_proj", "v_proj"] };
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy, reference, lora,
            seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain,
            seeds.ReferenceDropoutStreamDomain);
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        return (policy, reference, lora, seeds, applied.FirstModelAdapters);
    }

    private static DpoTrainer Trainer(
        (LlmModel Policy, LlmModel Reference, LoraConfig Lora, LoraPairRandomSeedAuthority Seeds,
            IReadOnlyList<LoraLinear> Adapters) fixture,
        string path,
        DpoBatch batch)
    {
        var recipient = DpoProjectLoraRecipient.Capture(fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        return DpoTrainer.CreateForProjectLora(
            fixture.Policy,
            fixture.Reference,
            path,
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient,
            DpoExecutionProfile.Capture(batch, recipient.Bindings, DpoExecutionProfile.ShiftedPrefixInputVersion),
            null,
            null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)),
            DpoTrainer.DefaultReferenceScoreCacheCapacity,
            DpoExecutionProfile.ShiftedPrefixInputVersion);
    }

    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();
        public void Dispose() { }
    }
}
