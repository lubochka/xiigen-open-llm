// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

// Q25 / FIX-PD. One unequal exact pair, lengths 5 and 8, on the same tiny seeded
// model the shifted-context checks already build. This is not a new training
// campaign and it does not rerun the historical H512 peak.
//
// The profile under test is the already accepted shifted profile. That profile
// still drops the last token of a side. It must drop the last token of EACH
// side's own length: the short side is 5-1, the long side is 8-1. Giving both
// sides the shared length minus one (7 and 7) is the old remainder, not this fix.
//
// The call is DpoTrainer.ForwardPolicyBatchLogProbs, the method the training
// step uses for the policy forward. The model returns one logit row per input
// position, so that row count is the Forward length.
public sealed class DpoValidLengthForwardTests(ITestOutputHelper output) : IDisposable
{
    // Same tiny shape as the shifted-context fixture. The window is wider than 8
    // so this check is about the side length, not about the context-capacity edge.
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
        Path.GetTempPath(), $"dpo-valid-length-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ShiftedUnequalPair_ForwardsEachSidesOwnLengthAndKeepsFullTargets()
    {
        // Byte tokenizer: one letter is one token, so the lengths below are the token lengths.
        var tokenizer = Tokenizer();
        // Prompt "a" is 1. Chosen "bcde" is 4, so the chosen side is 5.
        // Rejected "fghijkl" is 7, so the rejected side is 8. The shared row is 8.
        var batch = Pair(tokenizer, "a", "bcde", "fghijkl");
        var material = batch.ExactMaterial!;
        Assert.Equal(5, material.ChosenLength);
        Assert.Equal(8, material.RejectedLength);
        Assert.Equal(8, material.SequenceLength);

        var fixture = Fixture();
        var trainer = Trainer(fixture, Path.Combine(_root, "valid-length"), batch);

        // The measured region is the two policy forwards of this one pair.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var chosenGraph = PolicyGraph(trainer, fixture.Policy, batch, chosen: true);
        var rejectedGraph = PolicyGraph(trainer, fixture.Policy, batch, chosen: false);
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        // FIX-NH: the graph records the width of the token tensor the trainer handed to
        // the model, which is this side's input length. Chosen own length 5, shifted, so 4.
        var chosenForward = GraphForwardRowCount(chosenGraph);
        // Rejected own length 8, shifted, so 7. Not the short side's pad, and not 7 for both.
        var rejectedForward = GraphForwardRowCount(rejectedGraph);
        Assert.Equal(material.ChosenLength - 1, chosenForward);
        Assert.Equal(material.RejectedLength - 1, rejectedForward);
        Assert.NotEqual(material.SequenceLength - 1, chosenForward);

        // FIX-NH: the row count of the projection result is now the number of answer
        // targets of this side, not the number of input positions. For this pair the
        // prompt is one token, so the two numbers happen to coincide on the chosen
        // side; the assertion is written against the answer targets, which is what the
        // shortened projection actually computes.
        Assert.Equal(material.ChosenLength - material.PromptLength,
            GraphLogits(chosenGraph).Shape.Dimensions[1]);
        Assert.Equal(material.RejectedLength - material.PromptLength,
            GraphLogits(rejectedGraph).Shape.Dimensions[1]);

        // Targets and answer masks stay the full shared row, including each side's last real token.
        AssertFullSide(chosenGraph, batch.ChosenIds, batch.ChosenResponseMask!, material.ChosenLength, material.SequenceLength);
        AssertFullSide(rejectedGraph, batch.RejectedIds, batch.RejectedResponseMask!, material.RejectedLength, material.SequenceLength);

        var chosenActive = ActiveCount(GraphMask(chosenGraph));
        var rejectedActive = ActiveCount(GraphMask(rejectedGraph));
        output.WriteLine(
            $"chosen useful {material.ChosenLength}, forward {chosenForward}; " +
            $"rejected useful {material.RejectedLength}, forward {rejectedForward}; " +
            $"shared material {material.SequenceLength}; shifted profile on.");
        output.WriteLine(
            $"chosen ids {GraphIds(chosenGraph).Shape.Dimensions[1]}, chosen mask {GraphMask(chosenGraph).Shape.Dimensions[1]}, " +
            $"chosen active targets {chosenActive}; " +
            $"rejected ids {GraphIds(rejectedGraph).Shape.Dimensions[1]}, rejected mask {GraphMask(rejectedGraph).Shape.Dimensions[1]}, " +
            $"rejected active targets {rejectedActive}.");
        output.WriteLine($"allocated bytes {allocatedBytes}.");
        output.WriteLine(
            "historical peak 1348935680 -> 1714892800 (+27.13%) was not rerun.");
    }

    // The graph must still hold the full stored row. The last real token of this side
    // stays an active target, and the padding past that token stays in the mask as zeros.
    private static void AssertFullSide(object graph, Tensor ids, Tensor responseMask, int usefulLength, int sharedLength)
    {
        var graphIds = GraphIds(graph);
        var graphMask = GraphMask(graph);
        Assert.Equal(sharedLength, graphIds.Shape.Dimensions[1]);
        Assert.Equal(sharedLength, graphMask.Shape.Dimensions[1]);
        // The graph reads the original full token row and the original full answer mask.
        Assert.Equal(ids.Data, graphIds.Data);
        Assert.Equal(responseMask.Data, graphMask.Data);
        // The last real token of this side is still an active target.
        Assert.Equal(1f, graphMask.Data[usefulLength - 1]);
        // A tail that exists only because the other side is longer stays a zero, not a cut-off mask.
        if (usefulLength < sharedLength)
            Assert.Equal(0f, graphMask.Data[usefulLength]);
    }

    private static int ActiveCount(Tensor mask) => mask.Data.Count(value => value != 0f);

    private static readonly MethodInfo ProductForwardPolicyBatchLogProbs =
        typeof(DpoTrainer).GetMethod("ForwardPolicyBatchLogProbs", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException("DPO_VALID_LENGTH_FORWARD_MISSING");

    private static readonly Type GraphType =
        typeof(DpoTrainer).GetNestedType("PolicyLogProbGraph", BindingFlags.NonPublic)
        ?? throw new MissingMethodException("DPO_VALID_LENGTH_GRAPH_MISSING");

    private static object PolicyGraph(DpoTrainer trainer, LlmModel model, DpoBatch batch, bool chosen)
        => Unwrap<object>(() => ProductForwardPolicyBatchLogProbs.Invoke(trainer, [model, batch, chosen]))!;

    private static Tensor GraphLogits(object graph) => (Tensor)GraphType.GetProperty("Logits")!.GetValue(graph)!;

    // FIX-NH: the measured width of the input the model received for this side.
    private static int GraphForwardRowCount(object graph)
        => (int)GraphType.GetProperty("ForwardRowCount", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(graph)!;

    private static Tensor GraphIds(object graph) => (Tensor)GraphType.GetProperty("Ids")!.GetValue(graph)!;
    private static Tensor GraphMask(object graph) => (Tensor)GraphType.GetProperty("Mask")!.GetValue(graph)!;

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
                "valid-length-forward").Admission);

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

    private static (LlmModel Policy, LlmModel Reference, LoraConfig Lora, LoraPairRandomSeedAuthority Seeds,
        IReadOnlyList<LoraLinear> Adapters) Fixture()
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
