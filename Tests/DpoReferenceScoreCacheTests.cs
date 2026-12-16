// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Globalization;
using ContinuousLearning;
using DPO;
using DPO.Models;
using LoRA;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

// FIX-LC transfer, plan 13-dpo-reference-cache.md, from LC-REF-CACHE.
//
// The reference model in preference training is frozen. Asked about the same
// pair twice it must return the same two numbers, because nothing about it has
// changed. The trainer nevertheless ran a full forward pass through it every
// time. Remembering the last two answers removes those passes.
//
// The thing that has to be true, and is checked here: the remembered answer
// produces exactly the same step as recomputing it. A cache that changed the
// result would be a silent corruption of training, not an optimisation.
//
// Tiny engineering fixtures only: no published training set, no checkpoint, no
// learning claim.
public sealed class DpoReferenceScoreCacheTests
{
    private static readonly ModelConfig Config = new()
    {
        VocabSize = 256, ContextLen = 8, HiddenDim = 8,
        NumLayers = 1, NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 16
    };

    [Fact]
    public void RememberedReferenceScoresProduceTheSameStepAsRecomputingThem()
    {
        using var roots = new TempRoots();
        var withoutCache = Trainer(Fixture(), roots.Next("plain"), capacity: 0);
        var withCache = Trainer(Fixture(), roots.Next("cached"), capacity: 2);

        // Step one teaches from two pairs; step two repeats the same two pairs.
        var plainStepOne = withoutCache.Trainer.StepVector(Batches(withoutCache.Fixture.Tokenizer), 1);
        var cachedStepOne = withCache.Trainer.StepVector(Batches(withCache.Fixture.Tokenizer), 1);
        var plainStepTwo = withoutCache.Trainer.StepVector(Batches(withoutCache.Fixture.Tokenizer), 2);
        var cachedStepTwo = withCache.Trainer.StepVector(Batches(withCache.Fixture.Tokenizer), 2);

        // The whole point: identical numbers on both steps.
        AssertSameMetrics(plainStepOne, cachedStepOne);
        AssertSameMetrics(plainStepTwo, cachedStepTwo);
    }

    [Fact]
    public void TheSecondStepStopsAskingTheFrozenReferenceAgain()
    {
        using var roots = new TempRoots();
        var plain = Trainer(Fixture(), roots.Next("plain"), capacity: 0);
        var cached = Trainer(Fixture(), roots.Next("cached"), capacity: 2);

        var plainFirst = new DpoStepVectorTiming();
        var cachedFirst = new DpoStepVectorTiming();
        plain.Trainer.StepVector(Batches(plain.Fixture.Tokenizer), 1, plainFirst);
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 1, cachedFirst);

        var plainSecond = new DpoStepVectorTiming();
        var cachedSecond = new DpoStepVectorTiming();
        plain.Trainer.StepVector(Batches(plain.Fixture.Tokenizer), 2, plainSecond);
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 2, cachedSecond);

        // Two pairs, two sides each: four reference passes on the first step in
        // both arms, because nothing is remembered yet.
        Assert.Equal(4L, plainFirst.Snapshot().ReferenceForward.CompletedCalls);
        Assert.Equal(4L, cachedFirst.Snapshot().ReferenceForward.CompletedCalls);

        // On the second step the arm without memory asks all four times again;
        // the arm with memory asks none. That difference is the whole saving.
        Assert.Equal(4L, plainSecond.Snapshot().ReferenceForward.CompletedCalls);
        Assert.Equal(0L, cachedSecond.Snapshot().ReferenceForward.CompletedCalls);

        // The trainable side is recomputed every step in both arms: the policy
        // changes, so its scores cannot be remembered.
        Assert.Equal(4L, plainSecond.Snapshot().PolicyForward.CompletedCalls);
        Assert.Equal(4L, cachedSecond.Snapshot().PolicyForward.CompletedCalls);

        var counters = cached.Trainer.ReferenceScoreCacheCounters;
        Assert.Equal(2, counters.Capacity);
        Assert.Equal(2, counters.Hits);
        Assert.Equal(2, counters.Misses);
        Assert.Equal(2, counters.Stores);
        Assert.Equal(0, plain.Trainer.ReferenceScoreCacheCounters.Capacity);
        Assert.Equal(0, plain.Trainer.ReferenceScoreCacheCounters.Lookups);
    }

    [Fact]
    public void TimingPhasesStillCountOnlyRealCalls()
    {
        using var roots = new TempRoots();
        var cached = Trainer(Fixture(), roots.Next("cached"), capacity: 2);

        var first = new DpoStepVectorTiming();
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 1, first);
        var second = new DpoStepVectorTiming();
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 2, second);

        // A remembered answer is not a model call, so it must not open the
        // reference phase at all — started and completed stay equal and no
        // phase is left half-open.
        foreach (var timing in new[] { first, second })
        {
            var phases = timing.Snapshot();
            Assert.Equal(phases.ReferenceForward.StartedCalls, phases.ReferenceForward.CompletedCalls);
            Assert.Equal(phases.PolicyForward.StartedCalls, phases.PolicyForward.CompletedCalls);
            Assert.Equal(0L, phases.ReferenceForward.IncompleteCalls);
        }

        Assert.Equal(0L, second.Snapshot().ReferenceForward.StartedCalls);
    }

    [Fact]
    public void ADifferentPairIsADifferentQuestion()
    {
        using var roots = new TempRoots();
        var cached = Trainer(Fixture(), roots.Next("cached"), capacity: 2);

        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 1);
        var other = new DpoStepVectorTiming();
        cached.Trainer.StepVector(OtherBatches(cached.Fixture.Tokenizer), 2, other);

        // Unseen pairs must go to the reference, all four sides of them.
        Assert.Equal(4L, other.Snapshot().ReferenceForward.CompletedCalls);
        var counters = cached.Trainer.ReferenceScoreCacheCounters;
        Assert.Equal(0, counters.Hits);
        Assert.Equal(4, counters.Misses);
    }

    [Fact]
    public void CapacityHoldsExactlyTwoPairsAndEvictsTheOldest()
    {
        using var roots = new TempRoots();
        var cached = Trainer(Fixture(), roots.Next("cached"), capacity: 2);

        // Two pairs fill the memory, two more push them out, and the first two
        // then have to be asked again.
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 1);
        cached.Trainer.StepVector(OtherBatches(cached.Fixture.Tokenizer), 2);
        var back = new DpoStepVectorTiming();
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 3, back);

        Assert.Equal(4L, back.Snapshot().ReferenceForward.CompletedCalls);
        Assert.Equal(0, cached.Trainer.ReferenceScoreCacheCounters.Hits);
    }

    [Fact]
    public void CapacityOutsideTheMeasuredChoiceIsRefused()
    {
        using var roots = new TempRoots();
        var fixture = Fixture();
        // Only the two measured values are allowed; anything else is a guess,
        // and a guess about capacity is a separate decision after a measurement.
        Assert.Throws<ArgumentOutOfRangeException>(() => Trainer(fixture, roots.Next("bad"), capacity: 5));
    }

    [Fact]
    public void TheWholeStateAfterTwoStepsIsTheSameWithAndWithoutTheCache()
    {
        // Repair R4 of the 27.10 transfer audit, LC row. Every other case here
        // compares the four numbers a step reports. Equal numbers are not equal
        // state: a cache hit that returned before the optimizer ran would leave
        // the loss exactly as it is and simply skip the last update. What is
        // compared below is the state itself — the trained weights, the frozen
        // reference, the optimizer moments with its step counter, and the
        // random state.
        using var roots = new TempRoots();
        var plain = Trainer(Fixture(), roots.Next("plain"), capacity: 0);
        var cached = Trainer(Fixture(), roots.Next("cached"), capacity: 2);

        var referenceAtStart = Values(plain.Fixture.Reference);
        var policyAtStart = Values(plain.Fixture.Policy);

        plain.Trainer.StepVector(Batches(plain.Fixture.Tokenizer), 1);
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 1);
        plain.Trainer.StepVector(Batches(plain.Fixture.Tokenizer), 2);
        cached.Trainer.StepVector(Batches(cached.Fixture.Tokenizer), 2);

        // Training really moved the policy; otherwise everything below would be
        // trivially equal and would prove nothing.
        var plainPolicy = Values(plain.Fixture.Policy);
        Assert.NotEqual(policyAtStart, plainPolicy);

        // The trained weights agree value for value.
        Assert.Equal(plainPolicy, Values(cached.Fixture.Policy));

        // The frozen side is frozen in both arms, not merely equal to each other.
        Assert.Equal(referenceAtStart, Values(plain.Fixture.Reference));
        Assert.Equal(referenceAtStart, Values(cached.Fixture.Reference));

        // The optimizer carries the moments and the step counter. Pinning the
        // counter at two is what catches a skipped last update.
        var plainOptimizer = plain.Trainer.ExportOptimizerState();
        var cachedOptimizer = cached.Trainer.ExportOptimizerState();
        Assert.Equal(2, plainOptimizer.Step);
        Assert.Equal(2, cachedOptimizer.Step);
        Assert.Equal(plainOptimizer.ToBytes(), cachedOptimizer.ToBytes());

        // And the random state, which is part of the mechanism rather than a
        // by-product: a different draw would mean a different next step.
        //
        // The fields of the snapshot are compared, not its text form. For a list of entries the text
        // form prints only the name of its type, so the former
        // comparison through ToString saw neither the stream position, nor the seeds, nor
        // the set of keys itself, and let any substitution inside the entries through.
        // There is one comparison contract for the whole test project: RandomStateFieldAssertions.
        RandomStateFieldAssertions.AssertEqual(
            plain.Fixture.Policy.CaptureRandomState(plain.Topology, plain.Identity, 2),
            cached.Fixture.Policy.CaptureRandomState(cached.Topology, cached.Identity, 2));
    }

    // Transfer of section 4 of the targeted plan for correcting the transfers, dated 29 October (file 95).
    //
    // The rollback already cleared the memory of the reference's answers: after a continuation is restored
    // this is no longer the same course of training, and the former answers do not belong to it. The successful
    // branch of the same restore did not do this and returned success with a warmed-up
    // memory. The next step then took answers computed for a different state.
    //
    // The phase boundary is checked: the same owner warms up, accepts its own
    // permitted snapshot, and the next step must ask the reference again.
    [Fact]
    public void AcceptedContinuationRestore_OnWarmedSameOwner_RequiresReferenceMiss()
    {
        using var roots = new TempRoots();
        var fixture = Fixture();
        var recipient = DpoProjectLoraRecipient.Capture(fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        var profile = DpoExecutionProfile.Capture(Batches(fixture.Tokenizer)[0].Batch, recipient.Bindings);

        // The snapshot and the proof are made before the warm-up: this is a really admissible
        // saved state of the same recipient, not an empty stub.
        var savedRandom = fixture.Policy.CaptureRandomState(topology, identity, 1);
        var savedOptimizer = SavedOptimizerSnapshot(recipient);
        var proof = DpoContinuationProof.IssueVerified(
            profile, savedOptimizer, savedRandom, "kdp-lc-accepted-restore", () => true);

        // There is one owner for the whole check: it must not be replaced with a new instance,
        // because a new one's memory of answers is empty anyway and would prove nothing.
        var owner = DpoTrainer.CreateForProjectLora(
            fixture.Policy, fixture.Reference, roots.Next("warmed"),
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient, profile, proof, null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)),
            2);

        // Warm-up: the first step asks the reference about two pairs, the second takes them from memory.
        var warmUp = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 1, warmUp);
        var warmHit = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 2, warmHit);

        Assert.Equal(4L, warmUp.Snapshot().ReferenceForward.CompletedCalls);
        Assert.Equal(0L, warmHit.Snapshot().ReferenceForward.CompletedCalls);
        var warmed = owner.ReferenceScoreCacheCounters;
        Assert.Equal(2, warmed.Hits);

        // The state before the restore is certainly different, otherwise the "accepted restore"
        // would change nothing and the check would be empty.
        var beforeRestore = owner.ExportOptimizerState();
        Assert.Equal(2, beforeRestore.Step);
        Assert.True(beforeRestore.Entries.Count > savedOptimizer.Entries.Count);

        // The permitted restore of the same owner is accepted.
        Assert.True(owner.TryRestoreContinuationState(savedRandom, savedOptimizer));

        // The optimizer is compared by fields: the step, the set of bindings and both moments.
        var afterRestore = owner.ExportOptimizerState();
        Assert.Equal(savedOptimizer.Step, afterRestore.Step);
        Assert.Equal(
            savedOptimizer.Entries.Select(entry => entry.Key),
            afterRestore.Entries.Select(entry => entry.Key));
        foreach (var expected in savedOptimizer.Entries)
        {
            var actual = afterRestore.Entries.Single(entry => entry.Key == expected.Key);
            Assert.Equal(expected.Dimensions, actual.Dimensions);
            Assert.Equal(expected.FirstMoment, actual.FirstMoment);
            Assert.Equal(expected.SecondMoment, actual.SecondMoment);
        }

        // The state of the random number generator is compared by the fields of the entries, not
        // through ToString: the string would hide the divergence of a single cursor. The comparison
        // contract here is the same shared one as above in the file; there must be no second,
        // incompatible contract in the test project.
        var randomAfterRestore = fixture.Policy.CaptureRandomState(topology, identity, savedRandom.RandomStateStep);
        RandomStateFieldAssertions.AssertEqual(savedRandom, randomAfterRestore);

        // The frozen reference stayed frozen: the restore did not touch it.
        Assert.All(fixture.Reference.Parameters(), parameter => Assert.False(parameter.Value.RequiresGrad));

        // The third step over the same two pairs must ask the reference again: the former answers
        // belonged to a different state and are no longer valid.
        var afterRestoreStep = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 3, afterRestoreStep);
        Assert.Equal(4L, afterRestoreStep.Snapshot().ReferenceForward.CompletedCalls);

        // The counters are compared by deltas: they themselves accumulate over the whole life of the owner.
        var afterThird = owner.ReferenceScoreCacheCounters;
        Assert.Equal(2, afterThird.Misses - warmed.Misses);
        Assert.Equal(0, afterThird.Hits - warmed.Hits);
        Assert.Equal(2, afterThird.Stores - warmed.Stores);

        // The dose is exactly the one assigned by section 4: three steps, six presentations of pairs,
        // eight calls to the reference, twelve to the trained model and the same number of
        // backward passes, three optimizer updates.
        var phases = new[] { warmUp.Snapshot(), warmHit.Snapshot(), afterRestoreStep.Snapshot() };
        Assert.Equal(6L, phases.Sum(phase => phase.VectorBatchesCompleted));
        Assert.Equal(8L, phases.Sum(phase => phase.ReferenceForward.CompletedCalls));
        Assert.Equal(12L, phases.Sum(phase => phase.PolicyForward.CompletedCalls));
        Assert.Equal(12L, phases.Sum(phase => phase.Backward.CompletedCalls));
        Assert.Equal(3L, phases.Sum(phase => phase.ApplyOptimizer.CompletedCalls));
    }

    // The second of the three phases of the same section 4 is already covered by the check above. Here
    // the FIRST is covered: the admission refusal happens BEFORE any mutation, and the warmed-up
    // memory of the reference's answers stays untouched on such a refusal.
    //
    // Why this matters in human terms. If the clearing stood before the checks,
    // any rejected continuation request would silently devalue the legitimate
    // memory of the owner: the reference's answers would have to be computed anew, although not a
    // single state changed. A rejected call must not cost anything.
    //
    // The refusal is taken with exactly the negative example that is named in the plan:
    // everything is as before, only one stream cursor is changed. This is a copy of the already taken
    // snapshot, not a new training trajectory.
    //
    // The dose: three steps, six presentations of pairs, four calls to the reference,
    // twelve to the trained model, twelve backward passes, three
    // optimizer updates. The rejected call itself adds not a single
    // pass and not a single update.
    [Fact]
    public void RejectedContinuationRestore_OnWarmedSameOwner_LeavesTheRememberedAnswersUntouched()
    {
        using var roots = new TempRoots();
        var fixture = Fixture();
        var recipient = DpoProjectLoraRecipient.Capture(fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        var profile = DpoExecutionProfile.Capture(Batches(fixture.Tokenizer)[0].Batch, recipient.Bindings);

        var savedRandom = fixture.Policy.CaptureRandomState(topology, identity, 1);
        var savedOptimizer = SavedOptimizerSnapshot(recipient);
        var proof = DpoContinuationProof.IssueVerified(
            profile, savedOptimizer, savedRandom, "kdp-lc-rejected-restore", () => true);

        var owner = DpoTrainer.CreateForProjectLora(
            fixture.Policy, fixture.Reference, roots.Next("warmed-rejected"),
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient, profile, proof, null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)),
            2);

        // Warm-up: the first step asks the reference about two pairs, the second takes them from memory.
        var warmUp = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 1, warmUp);
        var warmHit = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 2, warmHit);
        Assert.Equal(4L, warmUp.Snapshot().ReferenceForward.CompletedCalls);
        Assert.Equal(0L, warmHit.Snapshot().ReferenceForward.CompletedCalls);
        var warmed = owner.ReferenceScoreCacheCounters;
        Assert.Equal(2, warmed.Hits);

        // A copy of the saved snapshot with one changed stream cursor.
        var rejectedCopy = savedRandom with
        {
            Entries = savedRandom.Entries
                .Select((entry, index) => index == 0
                    ? entry with { ConsumedCursor = entry.ConsumedCursor + 1 }
                    : entry)
                .ToList()
        };

        // The same substitution that the shared state comparer must name: this
        // ties the negative example of the refusal to the typed comparison and
        // does not leave them as two unrelated assertions.
        Assert.Contains(
            RandomStateFieldAssertions.Differences(savedRandom, rejectedCopy),
            difference => difference.Contains("израсходованная позиция потока", StringComparison.Ordinal));

        // The state before the rejected call: it must not be touched.
        var optimizerBeforeRejection = owner.ExportOptimizerState().ToBytes();
        var policyBeforeRejection = Values(fixture.Policy);

        // The admission must refuse precisely with the refusal of the continuation contract.
        Assert.Throws<DpoMutationAdmissionException>(
            () => owner.TryRestoreContinuationState(rejectedCopy, savedOptimizer));

        // The refusal happened before the mutation: neither the weights nor the optimizer moved.
        Assert.Equal(optimizerBeforeRejection, owner.ExportOptimizerState().ToBytes());
        Assert.Equal(policyBeforeRejection, Values(fixture.Policy));
        Assert.All(fixture.Reference.Parameters(), parameter => Assert.False(parameter.Value.RequiresGrad));

        // The main point: the warmed-up memory is alive. The third step over the same two pairs must again
        // hit the memory and not ask the reference even once.
        var afterRejection = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 3, afterRejection);
        Assert.Equal(0L, afterRejection.Snapshot().ReferenceForward.CompletedCalls);

        // The counters are compared by deltas: two hits and not a single miss.
        var afterThird = owner.ReferenceScoreCacheCounters;
        Assert.Equal(2, afterThird.Hits - warmed.Hits);
        Assert.Equal(0, afterThird.Misses - warmed.Misses);
        Assert.Equal(0, afterThird.Stores - warmed.Stores);

        // The assigned dose, counted over the actual phases.
        var phases = new[] { warmUp.Snapshot(), warmHit.Snapshot(), afterRejection.Snapshot() };
        Assert.Equal(6L, phases.Sum(phase => phase.VectorBatchesCompleted));
        Assert.Equal(4L, phases.Sum(phase => phase.ReferenceForward.CompletedCalls));
        Assert.Equal(12L, phases.Sum(phase => phase.PolicyForward.CompletedCalls));
        Assert.Equal(12L, phases.Sum(phase => phase.Backward.CompletedCalls));
        Assert.Equal(3L, phases.Sum(phase => phase.ApplyOptimizer.CompletedCalls));
    }

    // And the THIRD phase of the same section 4: a failure of an ALREADY STARTED restore. Here
    // the admission boundary is already passed and the state is touched, so the former rollback
    // must both return the state back and forget the reference's answers.
    //
    // Why this matters in human terms. After a restore has begun, nobody
    // knows to whose state the former answers belong, so they must not be
    // kept: the next step would take numbers computed for a different state, and
    // that would be a silent corruption of the training, not a saving.
    //
    // The failure is introduced into the very seam of restoring the random state that
    // the creator of the trainer already accepts from outside: there is no need to forge the product code
    // for this. The seam refuses once, so the rollback itself goes through
    // normally, and what comes out is the original error, not a secondary failure of the rollback.
    //
    // The dose: three steps, six presentations of pairs, eight calls to the reference,
    // twelve to the trained model, twelve backward passes, three
    // optimizer updates.
    [Fact]
    public void FailureAfterRestoreBegan_RollsBackAndForgetsTheRememberedAnswers()
    {
        const string failureMarker = "KDP_LC_RESTORE_SEAM_FAILED_ON_PURPOSE";
        using var roots = new TempRoots();
        var fixture = Fixture();
        var recipient = DpoProjectLoraRecipient.Capture(fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        var profile = DpoExecutionProfile.Capture(Batches(fixture.Tokenizer)[0].Batch, recipient.Bindings);

        var savedRandom = fixture.Policy.CaptureRandomState(topology, identity, 1);
        var savedOptimizer = SavedOptimizerSnapshot(recipient);
        var proof = DpoContinuationProof.IssueVerified(
            profile, savedOptimizer, savedRandom, "kdp-lc-failed-restore", () => true);

        // The restore seam refuses exactly once, at the command of the check.
        var failNextRestore = false;
        var restoreCalls = 0;
        void Restore(LlmModelRandomStateSnapshot state)
        {
            restoreCalls++;
            if (failNextRestore)
            {
                // One refusal: the next call is already the rollback, and it must pass.
                failNextRestore = false;
                throw new InvalidOperationException(failureMarker);
            }

            fixture.Policy.RestoreRandomState(state, new(topology, identity));
        }

        var owner = DpoTrainer.CreateForProjectLora(
            fixture.Policy, fixture.Reference, roots.Next("warmed-failed"),
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient, profile, proof, null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            Restore,
            2);

        // The warm-up is the same: the second step already takes the answers from memory.
        var warmUp = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 1, warmUp);
        var warmHit = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 2, warmHit);
        Assert.Equal(4L, warmUp.Snapshot().ReferenceForward.CompletedCalls);
        Assert.Equal(0L, warmHit.Snapshot().ReferenceForward.CompletedCalls);
        var warmed = owner.ReferenceScoreCacheCounters;
        Assert.Equal(2, warmed.Hits);

        var optimizerBeforeFailure = owner.ExportOptimizerState().ToBytes();

        // The permitted restore begins and fails inside the seam.
        failNextRestore = true;
        var failure = Assert.Throws<InvalidOperationException>(
            () => owner.TryRestoreContinuationState(savedRandom, savedOptimizer));

        // The original error came out: so the rollback went through normally, and there was no secondary
        // failure of the rollback. The seam was called twice: the attempt and the rollback.
        Assert.Equal(failureMarker, failure.Message);
        Assert.Equal(2, restoreCalls);

        // The rollback returned the former state of the optimizer.
        Assert.Equal(optimizerBeforeFailure, owner.ExportOptimizerState().ToBytes());
        Assert.All(fixture.Reference.Parameters(), parameter => Assert.False(parameter.Value.RequiresGrad));

        // The main point: the memory of answers is forgotten. The third step over the same two pairs must
        // ask the reference all four times anew.
        var afterFailure = new DpoStepVectorTiming();
        owner.StepVector(Batches(fixture.Tokenizer), 3, afterFailure);
        Assert.Equal(4L, afterFailure.Snapshot().ReferenceForward.CompletedCalls);

        // The counters by deltas: two misses, not a single hit, two stores.
        var afterThird = owner.ReferenceScoreCacheCounters;
        Assert.Equal(2, afterThird.Misses - warmed.Misses);
        Assert.Equal(0, afterThird.Hits - warmed.Hits);
        Assert.Equal(2, afterThird.Stores - warmed.Stores);

        // The assigned dose, counted over the actual phases.
        var phases = new[] { warmUp.Snapshot(), warmHit.Snapshot(), afterFailure.Snapshot() };
        Assert.Equal(6L, phases.Sum(phase => phase.VectorBatchesCompleted));
        Assert.Equal(8L, phases.Sum(phase => phase.ReferenceForward.CompletedCalls));
        Assert.Equal(12L, phases.Sum(phase => phase.PolicyForward.CompletedCalls));
        Assert.Equal(12L, phases.Sum(phase => phase.Backward.CompletedCalls));
        Assert.Equal(3L, phases.Sum(phase => phase.ApplyOptimizer.CompletedCalls));
    }

    // An admissible saved optimizer snapshot of the same recipient: the real binding
    // key and the real shape of the parameter, the moments are zero.
    private static AdamWPortableState SavedOptimizerSnapshot(DpoProjectLoraRecipient recipient)
    {
        var binding = recipient.Bindings[0];
        var length = binding.Parameter.Value.Data.Length;
        return new AdamWPortableState(
            AdamWPortableState.CurrentFormatVersion,
            1,
            [new AdamWPortableParameterState(
                binding.Key,
                binding.Parameter.Value.Shape.Dimensions,
                new float[length],
                new float[length])]);
    }

    // Every parameter value of a model, in declaration order, as one flat list.
    private static List<float> Values(LlmModel model)
    {
        var values = new List<float>();
        foreach (var parameter in model.Parameters())
            values.AddRange(parameter.Value.Data);
        return values;
    }

    private static void AssertSameMetrics(DpoMetrics expected, DpoMetrics actual)
    {
        Assert.Equal(expected.Loss, actual.Loss, 6);
        Assert.Equal(expected.RewardMargin, actual.RewardMargin, 6);
        Assert.Equal(expected.ChosenReward, actual.ChosenReward, 6);
        Assert.Equal(expected.RejectedReward, actual.RejectedReward, 6);
    }

    private sealed record ModelFixture(
        LlmModel Policy, LlmModel Reference, BpeTokenizer Tokenizer,
        LoraConfig Lora, LoraPairRandomSeedAuthority Seeds, IReadOnlyList<LoraLinear> Adapters);

    private sealed record TrainerFixture(DpoTrainer Trainer, ModelFixture Fixture, string Topology, string Identity);

    private static ModelFixture Fixture()
    {
        var policy = PlainModel();
        var reference = PlainModel();
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");
        var applied = LoraApplicator.ApplyFreshSeededPair(policy, reference, lora, seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain, seeds.ReferenceDropoutStreamDomain);
        foreach (var parameter in reference.Parameters())
            parameter.Value.RequiresGrad = false;
        return new(policy, reference, Tokenizer(), lora, seeds, applied.FirstModelAdapters);
    }

    private static TrainerFixture Trainer(ModelFixture fixture, string path, int capacity)
    {
        var recipient = DpoProjectLoraRecipient.Capture(fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        var trainer = DpoTrainer.CreateForProjectLora(
            fixture.Policy, fixture.Reference, path,
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient,
            DpoExecutionProfile.Capture(Batches(fixture.Tokenizer)[0].Batch, recipient.Bindings),
            null, null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)),
            capacity);
        return new(trainer, fixture, topology, identity);
    }

    private static IReadOnlyList<DpoVectorBatch> Batches(BpeTokenizer tokenizer)
        => Build(tokenizer, [("a", "b", "cc"), ("d", "ee", "f")]);

    private static IReadOnlyList<DpoVectorBatch> OtherBatches(BpeTokenizer tokenizer)
        => Build(tokenizer, [("g", "h", "ii"), ("j", "kk", "l")]);

    private static IReadOnlyList<DpoVectorBatch> Build(BpeTokenizer tokenizer, (string Prompt, string Chosen, string Rejected)[] rows)
        => rows.Select(row => new DpoVectorBatch(
            DpoExactPairMaterial.CreateBatch(tokenizer, row.Prompt, row.Chosen, row.Rejected,
                DpoTrainerPairCustoms.CreateAdmitted(row.Prompt, row.Chosen, row.Rejected,
                    DpoPairSideAuthorKind.DeterministicGenerator,
                    DpoPairSideAuthorKind.DeterministicGenerator, "simulation").Admission), [1f, 0f])).ToArray();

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
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1 ? 1 : (float)(random.NextDouble() - .5) * .15f;
        return model;
    }


    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();

        public void Dispose()
        {
        }
    }

    private sealed class TempRoots : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "kdp-lc-" + Guid.NewGuid().ToString("N"));

        public string Next(string name)
        {
            var path = Path.Combine(_root, name);
            Directory.CreateDirectory(path);
            return path;
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_root))
                    Directory.Delete(_root, recursive: true);
            }
            catch (IOException)
            {
                // The temporary directory of the experiment must not bring the check down.
            }
        }
    }
}

// A cheap acceptance of the shared contract for comparing the state of the random stream
// (the work "Check the RNG state, not the name of its collection", section five of the plan
// for repairing the late transfers dated 29 October, file 102).
//
// What is checked here. The comparison helper itself, not training: the helper must
// be sensitive to a substitution inside the entries of a snapshot. Therefore the snapshots are assembled
// directly from entries, without a model, without a disk and without a single training step.
//
// And separately the former comparison by text is MEASURED: the very same substitutions
// are run through `ToString()` of both snapshots. This is a measurement, not an
// assumption, and precisely it proves that the former defect was real.
//
// What these checks do NOT prove: they say nothing about the quality of training and
// do not claim equality of the consumed random trajectory.
public sealed class RandomStateFieldComparisonSensitivityTests
{
    // The output of the check: the measured table goes into the run log, not only
    // into the executor's head.
    private readonly ITestOutputHelper _output;

    public RandomStateFieldComparisonSensitivityTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void AnUnchangedCopyPassesBothComparisons()
    {
        // Two separate instances with equal values: a comparison by fields,
        // not a coincidence of references.
        var expected = Reference();
        var actual = Reference();

        // The new helper: not a single divergence and not a single refusal.
        Assert.Empty(RandomStateFieldAssertions.Differences(expected, actual));
        RandomStateFieldAssertions.AssertEqual(expected, actual);

        // The former comparison by text also agrees on an unchanged copy,
        // so this case by itself does not show the defect.
        Assert.Equal(expected.ToString(), actual.ToString());
    }

    [Fact]
    public void EverySubstitutionInsideTheEntriesIsRejectedByTheFieldComparison()
    {
        // There is one original snapshot for all the substitutions.
        var expected = Reference();
        _output.WriteLine("| подмена | расхождений у помощника | названное поле |");

        foreach (var (name, field, mutated) in Substitutions())
        {
            // The helper must name at least one divergence.
            var differences = RandomStateFieldAssertions.Differences(expected, mutated);
            Assert.NotEmpty(differences);
            // And it must be precisely the field that was substituted, not some other random one.
            Assert.Contains(differences, difference => difference.Contains(field, StringComparison.Ordinal));
            // The asserting wrapper must refuse on this substitution, and the refusal
            // must be precisely a contract refusal, not a crash of the helper.
            var failure = Assert.ThrowsAny<Exception>(
                () => RandomStateFieldAssertions.AssertEqual(expected, mutated));
            Assert.StartsWith("Состояние случайного потока различается по полям:", failure.Message, StringComparison.Ordinal);
            _output.WriteLine($"| {name} | {differences.Count} | {field} |");
        }
    }

    [Fact]
    public void TheOldTextComparisonMissedEveryOneOfThoseSubstitutions()
    {
        // The same original snapshot and the same substitutions as in the check above.
        var expected = Reference();
        // For a list of entries the text form prints only the name of its type, not its
        // contents: there is not a single value from the entries themselves in it. The string itself
        // is printed to the log, so that the measurement is visible and not only claimed.
        var referenceText = expected.ToString();
        _output.WriteLine($"текстовая запись снимка: {referenceText}");
        Assert.DoesNotContain(expected.Entries[0].AdapterKey, referenceText, StringComparison.Ordinal);
        Assert.DoesNotContain(expected.Entries[0].StreamDomain, referenceText, StringComparison.Ordinal);
        Assert.DoesNotContain(
            expected.Entries[0].ConsumedCursor.ToString(CultureInfo.InvariantCulture),
            referenceText,
            StringComparison.Ordinal);
        _output.WriteLine("| подмена | старое сравнение по тексту |");

        foreach (var (name, _, mutated) in Substitutions())
        {
            // The harness must be honest: both sides of the measurement hold the entries
            // in a set of the same kind as the product snapshot. Otherwise what would diverge in
            // the text is the type names of the harness, not the state.
            Assert.Equal(expected.Entries.GetType(), mutated.Entries.GetType());
            // The measurement: the former comparison considered the substituted snapshot to be the same one.
            var oldComparisonSawThemAsEqual = string.Equals(
                expected.ToString(), mutated.ToString(), StringComparison.Ordinal);
            Assert.True(
                oldComparisonSawThemAsEqual,
                $"подмена «{name}»: прежнее сравнение по тексту её всё-таки поймало, запись измерения нужно поправить");
            _output.WriteLine($"| {name} | пропустило |");
        }
    }

    [Fact]
    public void TheSameEntriesInAnotherOrderAreAcceptedBecauseIdentityIsTheAdapterKey()
    {
        // This is the only place where the contract by key is softer than the former comparison
        // by the place in the array, and it is named here directly, not passed over in silence: the same
        // set of entries with swapped places is considered the same state.
        // The permutation does not change a single field of a single entry, and the identity
        // of an entry is set by the adapter key, not by its position.
        var expected = Reference();
        var swapped = WithEntries(expected, expected.Entries[1], expected.Entries[0]);

        // The order of the entries is really different, otherwise the check would be empty.
        Assert.NotEqual(expected.Entries[0].AdapterKey, swapped.Entries[0].AdapterKey);
        // And at the same time there are no divergences of the state.
        Assert.Empty(RandomStateFieldAssertions.Differences(expected, swapped));
    }

    [Fact]
    public void ADuplicatedAdapterKeyIsRejectedBecauseEntryIdentityBecomesAmbiguous()
    {
        // The compensation for that single softness: the comparison by the place in the array
        // silently let a repeated key through, while the contract by key must reject it:
        // with a repeated key the identity of an entry stops being unambiguous.
        var expected = Reference();
        var duplicated = WithEntries(expected, expected.Entries[0], expected.Entries[0]);

        var differences = RandomStateFieldAssertions.Differences(expected, duplicated);
        Assert.Contains(differences, difference => difference.Contains("неоднозначно", StringComparison.Ordinal));
        _output.WriteLine($"повтор ключа адаптера: расхождений {differences.Count}");
    }

    /// <summary>The original snapshot: a header and two entries of two installed adapters.</summary>
    private static LlmModelRandomStateSnapshot Reference() => new(
        LlmModelRandomStateSnapshot.CurrentFormatVersion,
        LlmModelRandomStateSnapshot.CurrentAlgorithm,
        Entries(
            new LlmModelRandomStateEntry("blocks.0.attn.q_proj", "policy.dropout", 11UL, 22UL, 33UL),
            new LlmModelRandomStateEntry("blocks.0.attn.v_proj", "policy.dropout", 44UL, 55UL, 66UL)),
        "topology-sha256-of-the-fixture",
        "lora-configuration-sha256-of-the-fixture",
        2);

    /// <summary>A snapshot with the same header and a different set of entries.</summary>
    private static LlmModelRandomStateSnapshot WithEntries(
        LlmModelRandomStateSnapshot source,
        params LlmModelRandomStateEntry[] entries)
        => source with { Entries = Entries(entries) };

    /// <summary>
    /// A set of entries of exactly the same kind that the product snapshot builds:
    /// `LlmModel.CaptureRandomState` puts the entries into a `List`. This is important for
    /// measuring the former comparison by text: for a list the text form prints
    /// THE NAME OF ITS TYPE, so on both sides of the measurement the type of the set must
    /// match the product one. Otherwise the type names of the harness would diverge, not the
    /// states, and the measurement would show a sensitivity that does not exist.
    /// </summary>
    private static IReadOnlyList<LlmModelRandomStateEntry> Entries(
        params LlmModelRandomStateEntry[] entries)
        => new List<LlmModelRandomStateEntry>(entries);

    /// <summary>
    /// The five substitution cases named by the work order: the stream position, the seed (as two
    /// separate seeds), the stream scope, the adapter key, an added and a
    /// removed entry.
    /// </summary>
    private static IReadOnlyList<(string Name, string Field, LlmModelRandomStateSnapshot Mutated)> Substitutions()
    {
        // The original entries from which the substitutions are counted.
        var reference = Reference();
        var first = reference.Entries[0];
        var second = reference.Entries[1];
        return
        [
            ("изменена израсходованная позиция потока", "израсходованная позиция потока",
                WithEntries(reference, first with { ConsumedCursor = first.ConsumedCursor + 1 }, second)),
            ("изменено зерно начальной установки", "зерно начальной установки",
                WithEntries(reference, first with { InitializationSeed = first.InitializationSeed + 1 }, second)),
            ("изменено зерно отсева", "зерно отсева",
                WithEntries(reference, first with { DropoutSeed = first.DropoutSeed + 1 }, second)),
            ("изменена область потока", "область потока",
                WithEntries(reference, first with { StreamDomain = first.StreamDomain + ".changed" }, second)),
            ("изменён ключ адаптера", "отсутствует в полученном состоянии",
                WithEntries(reference, first with { AdapterKey = first.AdapterKey + ".changed" }, second)),
            ("добавлена запись", "число записей",
                WithEntries(reference, first, second,
                    new LlmModelRandomStateEntry("blocks.1.attn.q_proj", "policy.dropout", 77UL, 88UL, 99UL))),
            ("удалена запись", "число записей", WithEntries(reference, first))
        ];
    }
}
