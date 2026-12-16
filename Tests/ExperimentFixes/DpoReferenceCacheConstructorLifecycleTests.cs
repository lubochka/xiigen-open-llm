// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the invariant "the reference answer memory is created on every
// path of creating a preference trainer" (work R1 of repair plan 98 from the folder
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments, finding
// A29-01 of audit 97).
//
// What is checked here, in human terms. The preference trainer keeps next to
// itself a small memory of the frozen reference's answers: the reference does not change,
// so for a question already asked it will return the same two numbers, and a repeated pass
// through it is not needed. When training is continued from a saved state, this
// memory must be cleared: the former answers were computed for another state and
// do not belong to the new move.
//
// What was broken. The memory was created only in the private constructor. One of the
// public constructors did not create it at all: the field stayed empty. As long as
// there was no clearing after a successful restoration, nobody touched the emptiness.
// After the clearing was added, an ordinary public trainer stopped
// surviving its own restoration: an access to the empty field gave
// an error, the handler went into a rollback, the rollback accessed the same empty field
// again, and instead of an honest result a secondary rollback failure was returned.
//
// How this is proved. A table of all six ways to create a trainer: three
// public constructors, two internal creators and the shared private
// constructor; for each the actual capacity of the answer memory is read. Then
// an ordinary public trainer goes through four restoration scenarios and
// an attempt to change the weights without the server's permission.
//
// The budget of this check. Not a single training step, not a single forward pass, not
// a single backward pass, not a single optimizer update. Only the contract
// of creation and restoration is checked. The former warmed-up scenario of the answer
// memory lives separately in `Tests/DpoReferenceScoreCacheTests.cs`; it has its own
// non-zero training dose, and it is not moved here and not mixed with this.
//
// What this coverage does NOT prove. It does not measure the quality of training, does not
// check hits and misses of a warmed-up memory, does not check continuation from
// disk and does not assert that the original defect stopped any live
// work process: the audit did not establish this, and the check does not claim it.

namespace LlmFromScratch.Tests.ExperimentFixes;

using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

/// <summary>One row of the table of ways to create a preference trainer.</summary>
/// <param name="Family">The human-readable name of the creation family.</param>
/// <param name="AssignedCapacity">The capacity of the answer memory assigned to this path.</param>
public sealed record ReferenceCacheConstructorFamily(string Family, int AssignedCapacity);

public sealed class DpoReferenceCacheConstructorLifecycleTests
{
    // The smallest usable model: a byte vocabulary, a short context, one layer.
    private static readonly ModelConfig Config = new()
    {
        VocabSize = 256, ContextLen = 8, HiddenDim = 8,
        NumLayers = 1, NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 16
    };

    // A sweep over the related paths: no way of creating a trainer may leave
    // the reference answer memory empty. The table lists all six paths, not
    // only the one on which the defect was noticed.
    [Fact]
    public void EveryConstructorFamily_CreatesReferenceScoreCacheWithItsAssignedCapacity()
    {
        // Temporary results directories: two paths create the directory at once.
        using var roots = new TempRoots();

        // Family 1: the short public constructor, which redirects the call.
        var delegatingPublic = new DpoTrainer(
            PlainModel(), PlainModel(), roots.Next("delegating-public"), DpoTrainer.DefaultLearningRate);

        // Family 2: the public constructor with a publication observer, the very
        // place where the answer memory was formerly not created at all.
        var observerPublic = new DpoTrainer(
            PlainModel(), PlainModel(), roots.Next("observer-public"),
            DpoTrainer.DefaultLearningRate, publicationObserver: null);

        // Family 3: the public constructor with the server's permission (the legacy path):
        // it redirects the call to the shared private constructor without a recipient.
        var admittedLegacy = new DpoTrainer(
            PlainModel(), PlainModel(), roots.Next("admitted-legacy"),
            DpoMutationAdmissionCapability.Issue(new TestLease()));

        // Family 4: the internal creator of a prepared continuation, the same
        // private constructor but without a recipient and with a postponed directory.
        var preparedContinuation = DpoTrainer.CreateForPreparedContinuation(
            PlainModel(), PlainModel(), roots.Next("prepared-continuation"),
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            DpoTrainer.DefaultLearningRate, null, null, null);

        // Family 5: the internal creator of a project recipient with the answer
        // memory switched off: this is a comparison arm, not a broken memory.
        var projectWithoutCache = ProjectTrainer(roots.Next("project-off"), capacity: 0);

        // Family 6: the same creator with an assigned capacity of two, exactly the one
        // that was measured in the experiment and accepted as the working one.
        var projectWithCache = ProjectTrainer(
            roots.Next("project-on"), DpoTrainer.DefaultReferenceScoreCacheCapacity);

        // The actual capacities are read from the created objects, not assumed.
        var observed = new[]
        {
            new ReferenceCacheConstructorFamily(
                "короткий публичный конструктор", delegatingPublic.ReferenceScoreCacheCounters.Capacity),
            new ReferenceCacheConstructorFamily(
                "публичный конструктор с наблюдателем", observerPublic.ReferenceScoreCacheCounters.Capacity),
            new ReferenceCacheConstructorFamily(
                "публичный конструктор с разрешением", admittedLegacy.ReferenceScoreCacheCounters.Capacity),
            new ReferenceCacheConstructorFamily(
                "подготовленное продолжение", preparedContinuation.ReferenceScoreCacheCounters.Capacity),
            new ReferenceCacheConstructorFamily(
                "проектный получатель, память выключена", projectWithoutCache.ReferenceScoreCacheCounters.Capacity),
            new ReferenceCacheConstructorFamily(
                "проектный получатель, память включена", projectWithCache.ReferenceScoreCacheCounters.Capacity)
        };

        // The expectation is written out literally: five paths without a training recipient give
        // zero, and only the path with a recipient and an assigned capacity gives two.
        var expected = new[]
        {
            new ReferenceCacheConstructorFamily("короткий публичный конструктор", 0),
            new ReferenceCacheConstructorFamily("публичный конструктор с наблюдателем", 0),
            new ReferenceCacheConstructorFamily("публичный конструктор с разрешением", 0),
            new ReferenceCacheConstructorFamily("подготовленное продолжение", 0),
            new ReferenceCacheConstructorFamily("проектный получатель, память выключена", 0),
            new ReferenceCacheConstructorFamily("проектный получатель, память включена", 2)
        };

        // The comparison goes by one table: a skip of any row will be visible at once.
        Assert.Equal(expected, observed);

        // None of the six paths has had time to ask the reference anything or to remember anything.
        foreach (var trainer in new[]
                 {
                     delegatingPublic, observerPublic, admittedLegacy,
                     preparedContinuation, projectWithoutCache, projectWithCache
                 })
        {
            var counters = trainer.ReferenceScoreCacheCounters;
            Assert.Equal((0, 0, 0, 0), (counters.Lookups, counters.Hits, counters.Misses, counters.Stores));
        }
    }

    // The main counterexample of the audit: an ordinary public trainer gives out its own
    // optimizer memory and accepts it back. This branch must end in
    // success, not in a secondary rollback failure on an empty field.
    [Fact]
    public void PublicTrainer_AcceptedOwnOptimizerRestore_SucceedsWithoutRollbackFailure()
    {
        // One temporary results directory for this check.
        using var roots = new TempRoots();
        // The trainer is built by the ordinary public path, without the server's permission.
        var policy = PlainModel();
        var trainer = new DpoTrainer(policy, PlainModel(), roots.Next("accepted-restore"),
            DpoTrainer.DefaultLearningRate, publicationObserver: null);
        // A snapshot of the weights before the restoration: the proof that the weights are untouched.
        var weightsBefore = Weights(policy);

        // Its own optimizer state is a snapshot that is known to be valid.
        var ownState = trainer.ExportOptimizerState();

        // Restoring the same state must be accepted.
        Assert.True(trainer.TryRestoreContinuationState(null, ownState));

        // The answer memory stayed switched off and healthy: it can be read.
        Assert.Equal(0, trainer.ReferenceScoreCacheCounters.Capacity);
        // The optimizer step counter returned to the same value that was given out.
        Assert.Equal(ownState.Step, trainer.ExportOptimizerState().Step);
        // The weights of the trained model did not change from restoring its own state.
        Assert.Equal(weightsBefore, Weights(policy));
    }

    // A formerly valid empty restoration request goes through the same place and
    // therefore failed too. It must return success and break nothing.
    [Fact]
    public void PublicTrainer_EmptyRestoreRequest_SucceedsWithoutRollbackFailure()
    {
        // One temporary results directory for this check.
        using var roots = new TempRoots();
        // An ordinary public trainer without the server's permission.
        var policy = PlainModel();
        var trainer = new DpoTrainer(policy, PlainModel(), roots.Next("empty-restore"),
            DpoTrainer.DefaultLearningRate, publicationObserver: null);
        // A snapshot of the weights before the call: an empty request has no right to touch them.
        var weightsBefore = Weights(policy);

        // Neither a generator state nor an optimizer state: a formerly valid call.
        Assert.True(trainer.TryRestoreContinuationState(null, null));

        // The answer memory is intact, the weights are intact.
        Assert.Equal(0, trainer.ReferenceScoreCacheCounters.Capacity);
        Assert.Equal(weightsBefore, Weights(policy));
    }

    // An unsuitable snapshot must be rejected with an honest "no", not turn
    // into a secondary rollback failure on an empty answer memory.
    [Fact]
    public void PublicTrainer_UnsuitableSnapshot_IsRejectedWithoutSecondaryRollbackFailure()
    {
        // One temporary results directory for this check.
        using var roots = new TempRoots();
        // An ordinary public trainer without the server's permission.
        var policy = PlainModel();
        var trainer = new DpoTrainer(policy, PlainModel(), roots.Next("unsuitable-snapshot"),
            DpoTrainer.DefaultLearningRate, publicationObserver: null);
        // A snapshot of the weights before the call: a rejected restoration does not change them.
        var weightsBefore = Weights(policy);

        // A snapshot with the name of a parameter that this model does not have at all.
        var foreignState = new AdamWPortableState(
            AdamWPortableState.CurrentFormatVersion,
            7,
            [new AdamWPortableParameterState("не-наш-параметр", [2, 2], new float[4], new float[4])]);

        // The refusal must be an ordinary "no", without an exception and without a rollback failure code.
        Assert.False(trainer.TryRestoreContinuationState(null, foreignState));

        // The rollback returned the former step counter, not the foreign seven.
        Assert.Equal(0, trainer.ExportOptimizerState().Step);
        // The answer memory is intact, the weights are intact.
        Assert.Equal(0, trainer.ReferenceScoreCacheCounters.Capacity);
        Assert.Equal(weightsBefore, Weights(policy));
    }

    // Repairing the answer memory does not soften admission: a public trainer without
    // a permission issued by the server still cannot change the weights.
    [Fact]
    public void PublicTrainer_WeightMutationWithoutAdmission_StaysForbidden()
    {
        // One temporary results directory for this check.
        using var roots = new TempRoots();
        // The directory path is taken in advance: after the refusal it must not appear.
        var checkpointDirectory = Path.Combine(roots.Root, "mutation-refused");
        // An ordinary public trainer without the server's permission.
        var policy = PlainModel();
        var trainer = new DpoTrainer(policy, PlainModel(), checkpointDirectory,
            DpoTrainer.DefaultLearningRate, publicationObserver: null);
        // A snapshot of the weights before the attempt: the refusal must leave them the same byte for byte.
        var weightsBefore = Weights(policy);

        // An attempt at a training step is rejected before the forward pass and before any mutation.
        var refusal = Assert.Throws<DpoMutationAdmissionException>(
            () => trainer.Step(AdmittedLegacyBatch(), step: 1));

        // The refusal code is precisely about the missing server permission.
        Assert.Equal(DpoMutationAdmissionCapability.RequiredErrorCode, refusal.ErrorCode);
        // The weights did not change, the results directory is not created.
        Assert.Equal(weightsBefore, Weights(policy));
        Assert.False(Directory.Exists(checkpointDirectory));
    }

    // A project trainer is assembled from a real adapter recipient and
    // a real execution profile: there is not a single call of the model here.
    private static DpoTrainer ProjectTrainer(string checkpointDirectory, int capacity)
    {
        // The trained and the frozen models have the same size.
        var policy = PlainModel();
        var reference = PlainModel();
        // A small adapter configuration: exactly the one used in the neighbouring check.
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        // Fixed seeds: the pair of adapters is created reproducibly.
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");
        // Creating the pair of adapters is preparation, not training.
        var applied = LoraApplicator.ApplyFreshSeededPair(policy, reference, lora, seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain, seeds.ReferenceDropoutStreamDomain);
        // The reference is frozen: its parameters receive no gradient.
        foreach (var parameter in reference.Parameters())
            parameter.Value.RequiresGrad = false;
        // The training recipient is precisely these adapters of the trained model.
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, applied.FirstModelAdapters, lora);
        // The execution profile is taken from a real pair of exact material.
        var profile = DpoExecutionProfile.Capture(ExactVectorBatch().Batch, recipient.Bindings);
        // Creating a trainer of a project recipient with an assigned memory capacity.
        return DpoTrainer.CreateForProjectLora(
            policy, reference, checkpointDirectory,
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient, profile, null, null, null, null, capacity);
    }

    // One pair of exact material for taking the execution profile.
    private static DpoVectorBatch ExactVectorBatch()
    {
        // The tokenizer is trained on a tiny string: this is data preparation.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("fixture", 256);
        // The admission of the pair is issued in the ordinary project way.
        var admission = DpoTrainerPairCustoms.CreateAdmitted(
            "a", "b", "cc",
            DpoPairSideAuthorKind.DeterministicGenerator,
            DpoPairSideAuthorKind.DeterministicGenerator,
            "r1-constructor-lifecycle").Admission;
        // A ready pair with a training weight and a comparison weight.
        return new DpoVectorBatch(
            DpoExactPairMaterial.CreateBatch(tokenizer, "a", "b", "cc", admission), [1f, 0f]);
    }

    // A minimal admitted pair of the former format for checking the admission refusal.
    private static DpoBatch AdmittedLegacyBatch()
    {
        // Three permitted identifiers on each side of the pair.
        float[] chosen = [1f, 2f, 3f];
        float[] rejected = [1f, 4f, 3f];
        // The masks are fully filled: all the positions take part.
        float[] chosenMask = [1f, 1f, 1f];
        float[] rejectedMask = [1f, 1f, 1f];
        // The pair is assembled with an ordinary issued admission.
        return new DpoBatch
        {
            ChosenIds = new Tensor(chosen, new TensorShape(1, 3)),
            RejectedIds = new Tensor(rejected, new TensorShape(1, 3)),
            ChosenMask = new Tensor(chosenMask, new TensorShape(1, 3)),
            RejectedMask = new Tensor(rejectedMask, new TensorShape(1, 3)),
            Admission = DpoTrainerPairCustoms.CreateAdmitted(
                "r1 prompt", "r1 chosen", "r1 rejected",
                DpoPairSideAuthorKind.User,
                DpoPairSideAuthorKind.OpenTeacher,
                "r1-constructor-lifecycle").Admission
        };
    }

    // All the numbers of the model in declaration order as one flat list.
    private static List<float> Weights(LlmModel model)
    {
        // The list is assembled parameter by parameter so that the comparison is byte for byte by value.
        var values = new List<float>();
        foreach (var parameter in model.Parameters())
            values.AddRange(parameter.Value.Data);
        return values;
    }

    // A small model with a reproducible fill of numbers.
    private static LlmModel PlainModel()
    {
        // Creating a model of the given configuration.
        var model = new LlmModel(Config);
        // A fixed seed: the same numbers in each run.
        var random = new Random(73);
        // Bias vectors are filled with ones, matrices with small numbers around zero.
        foreach (var parameter in model.Parameters())
            for (var i = 0; i < parameter.Value.Data.Length; i++)
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1 ? 1 : (float)(random.NextDouble() - .5) * .15f;
        return model;
    }

    // A server-issued permission in the test: a real external admission is not needed here.
    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        // The permission is issued as an ordinary releasable object.
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();

        // This issue has no resources of its own.
        public void Dispose()
        {
        }
    }

    // Temporary results directories that are cleaned up after the check.
    private sealed class TempRoots : IDisposable
    {
        // The common root of all the directories of one check.
        public string Root { get; } =
            Path.Combine(Path.GetTempPath(), "r1-ctor-" + Guid.NewGuid().ToString("N"));

        // The next named directory inside the common root.
        public string Next(string name)
        {
            // The full path is assembled from the common root.
            var path = Path.Combine(Root, name);
            // The directory is created in advance: the constructor may expect it to exist.
            Directory.CreateDirectory(path);
            return path;
        }

        // Cleaning up the common root after the check.
        public void Dispose()
        {
            try
            {
                // The root is deleted entirely together with all its content.
                if (Directory.Exists(Root))
                    Directory.Delete(Root, recursive: true);
            }
            catch (IOException)
            {
                // A temporary directory must not make the check fail.
            }
        }
    }
}
