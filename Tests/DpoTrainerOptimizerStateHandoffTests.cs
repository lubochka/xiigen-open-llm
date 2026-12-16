// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using ContinuousLearning;
using AgentInfrastructure;
using System.Security.Cryptography;
using System.Text.Json;
using TrainableRouter.Training;
using DPO;
using DPO.Models;
using AgentInfrastructure.Logical;
using LoRA;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using LlmFromScratch.Tests;
using TransformerModel;
using TransformerModel.Config;
using Xunit;

// The link between training and storage: the trainer gives out the memory of its optimizer, it
// goes into the attempt directory as a separate file and is opened back in a new
// trainer. This proves the transfer of state between training and disk, not
// the quality of the model's training.
//
// Work R2 of repair plan 98 (finding A29-02 of audit 97). Two checks of
// continuation from disk used to assemble the state description by hand as a record
// of the former fourth version and failed at the very opening of this description, without
// getting either to the continuation of training or to the comparison with the uninterrupted path.
// Now both work on a real exact training packet (prompt "a",
// chosen "b", rejected "cc", a byte-level tokenizer with a vocabulary of 256),
// on an installed project recipient with q_proj adapters, and the state
// description is written and read back by its regular owner with a valid
// artifact and profile. The check of the description's quality in the product is not weakened.
//
// What these two checks do NOT prove: they do not measure the quality of training, do not
// check compatibility with the former fourth version of the description (it needs
// a separate contract and a separate check) and do not claim product readiness.
public sealed class DpoTrainerOptimizerStateHandoffTests(Xunit.Abstractions.ITestOutputHelper output)
{
    [Fact]
    public void ExactRecipient_RejectsActiveBaseBeforeTrainerPermit()
    {
        var (policy, reference, adapters, lora, batch) = ExactRecipientFixture();
        policy.BaseParameters[0].Value.RequiresGrad = true;
        var before = SaveCheckpoint(policy);
        var exception = Assert.Throws<DpoMutationAdmissionException>(() =>
            DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora));
        Assert.Equal(DpoProjectLoraRecipient.InvalidErrorCode, exception.ErrorCode);
        Assert.Equal(before, SaveCheckpoint(policy));
    }

    [Fact]
    public void ExactRecipient_UpdatesOnlyInstalledAdaptersAndExportsActualProfile()
    {
        var (policy, reference, adapters, lora, batch) = ExactRecipientFixture();
        var root = CreateTemporaryDirectory("dpo-exact-recipient-");
        try
        {
            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
            var profile = DpoExecutionProfile.Capture(batch, recipient.Bindings);
            DpoTrainingPublicationBundle? bundle = null;
            var failPublication = false;
            var trainer = DpoTrainer.CreateForProjectLora(policy, reference, root,
                DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease()), recipient, profile, null,
                new DpoTrainerPublicationObserver { BeforePolicyFinalMove = b =>
                { bundle = b; if (failPublication) throw new IOException("synthetic publication failure"); } }, null, null);
            var baseBefore = policy.BaseParameters.Select(p => p.Value.Data.ToArray()).ToArray();
            var referenceBefore = SaveCheckpoint(reference);
            var adaptersBefore = recipient.Bindings.ToDictionary(x => x.Key, x => x.Parameter.Value.Data.ToArray());
            trainer.Step(batch, 1);
            Assert.NotNull(bundle);
            Assert.Same(profile, bundle!.ExecutionProfile);
            Assert.Equal(recipient.Bindings.Select(x => x.Key), profile.AllowedParameterMap.Select(x => x.Key));
            Assert.Equal(recipient.Bindings.Select(x => x.Parameter.Value.Data.Length), profile.AllowedParameterMap.Select(x => x.ElementCount));
            Assert.All(trainer.ExportOptimizerState().Entries, x => Assert.Contains(x.Key, adaptersBefore.Keys));
            Assert.Contains(recipient.Bindings, x => !adaptersBefore[x.Key].SequenceEqual(x.Parameter.Value.Data));
            for (var i = 0; i < baseBefore.Length; i++) Assert.Equal(baseBefore[i], policy.BaseParameters[i].Value.Data);
            Assert.Equal(referenceBefore, SaveCheckpoint(reference));
            Assert.False(policy.BaseParameters.Any(p => p.Value.RequiresGrad));
            Assert.False(reference.Parameters().Any(p => p.Value.RequiresGrad));
            var committedWeights = SaveCheckpoint(policy);
            var committedState = trainer.ExportOptimizerState().ToBytes();
            failPublication = true;
            Assert.Throws<IOException>(() => trainer.Step(batch, 2));
            Assert.Equal(committedWeights, SaveCheckpoint(policy));
            Assert.Equal(committedState, trainer.ExportOptimizerState().ToBytes());
            Assert.Equal(referenceBefore, SaveCheckpoint(reference));
            Assert.False(File.Exists(Path.Combine(root, DpoTrainer.BuildPolicyCheckpointFileName(2))));
            Assert.False(File.Exists(Path.Combine(root, DpoTrainer.BuildMetricsFileName(2))));
        }
        finally { DeleteDirectoryIfExists(root); }
    }

    [Fact]
    public void ExactRecipient_PermitCallbackCannotEnableBaseBeforeForwardOrReservation()
    {
        var (policy, reference, adapters, lora, batch) = ExactRecipientFixture();
        var root = CreateTemporaryDirectory("dpo-exact-permit-");
        try
        {
            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
            var permits = 0; var reservations = 0;
            var trainer = DpoTrainer.CreateForProjectLora(policy, reference, root,
                DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease(() =>
                { if (++permits == 2) policy.BaseParameters[0].Value.RequiresGrad = true; })),
                recipient, DpoExecutionProfile.Capture(batch, recipient.Bindings), null,
                new DpoTrainerPublicationObserver { AfterReservationAcquired = () => reservations++ }, null, null);
            var before = SaveCheckpoint(policy); var refBefore = SaveCheckpoint(reference);
            var exception = Assert.Throws<DpoMutationAdmissionException>(() => trainer.Step(batch, 1));
            Assert.Equal(DpoProjectLoraRecipient.InvalidErrorCode, exception.ErrorCode);
            Assert.Equal(2, permits); Assert.Equal(0, reservations);
            Assert.Equal(before, SaveCheckpoint(policy)); Assert.Equal(refBefore, SaveCheckpoint(reference));
            Assert.Empty(Directory.GetFiles(root));
        }
        finally { DeleteDirectoryIfExists(root); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExactRecipient_MomentAllowlistCheckedBeforeFirstRandomRestore(bool foreignKey)
    {
        var (policy, reference, adapters, lora, batch) = ExactRecipientFixture();
        var root = CreateTemporaryDirectory("dpo-exact-moments-");
        try
        {
            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
            var parameter = foreignKey ? policy.GetCheckpointParameterEntries().First(x => !recipient.Bindings.Any(b => b.Key == x.Key))
                : policy.GetCheckpointParameterEntries().Single(x => x.Key == recipient.Bindings[0].Key);
            var state = new AdamWPortableState(AdamWPortableState.CurrentFormatVersion, 1,
                [new AdamWPortableParameterState(parameter.Key, parameter.Parameter.Value.Shape.Dimensions,
                    new float[parameter.Parameter.Value.Data.Length], new float[parameter.Parameter.Value.Data.Length])]);
            var profile = DpoExecutionProfile.Capture(batch, recipient.Bindings);
            // A deliberately local issuer isolates the trainer boundary. Durable
            // source issuance is separately exercised through the real owner.
            var authority = new LoraPairRandomSeedAuthority(73, "policy", "reference");
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(policy.Config, lora, authority);
            var configuration = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, authority);
            var random = policy.CaptureRandomState(topology, configuration, 1);
            var proof = DpoContinuationProof.IssueVerified(profile, state, random, "synthetic-trainer-boundary", () => true);
            var restores = 0;
            var trainer = DpoTrainer.CreateForProjectLora(policy, reference, root,
                DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease()), recipient, profile, proof,
                null, step => policy.CaptureRandomState(topology, configuration, step), _ => restores++);
            if (foreignKey)
            {
                var exception = Assert.Throws<DpoMutationAdmissionException>(() => trainer.TryRestoreContinuationState(random, state));
                Assert.Equal(DpoProjectLoraRecipient.InvalidErrorCode, exception.ErrorCode);
                Assert.Equal(0, trainer.ExportOptimizerState().Step);
            }
            else
            {
                Assert.True(trainer.TryRestoreContinuationState(random, state));
                Assert.Single(trainer.ExportOptimizerState().Entries); // Sparse, not fabricated full-map moments.
                Assert.Equal(1, trainer.ExportOptimizerState().Step);
            }
            Assert.Equal(foreignKey ? 0 : 1, restores);
        }
        finally { DeleteDirectoryIfExists(root); }
    }

    // The transfer "reading the step number does not copy the whole optimizer state" (card 58
    // in the folder of transfers by experiments, work identifier FIX-OSR). What is checked: the snapshot
    // of the random number generator gets the right step number through an ordinary caller,
    // the public training step, and the full export of the optimizer state is not
    // called in the process.
    //
    // How the absence of the call is proven. What is measured is exactly the region where the full export used to stand:
    // from obtaining the publication reservation (the publication observer, the mark after the reservation) to entering
    // the snapshot callback, to which the step number is passed as an argument. Between these
    // two points the product performs only the reading of the step number: the body of the snapshot is computed
    // already after the return from the callback. What is measured is precisely the first callback
    // after the reservation: there are two per step, and the second comes from the assembly of the publication package, where
    // the full export is needed in its own right and, by the contract of the card, stays in place.
    // The counter of the thread's allocated memory is exact,
    // so the threshold is not invented: the full export must copy both sets of the accumulated
    // values of every parameter that has them, that is, no less than
    // 2 × (the count of numbers) × 4 bytes. The threshold is an eighth of this mandatory copy: the narrow
    // read passes with a large margin, while any full export certainly breaks through it.
    // Therefore the method is honest: it rests on a lower bound of the unavoidable work of the former
    // path, not on a fitted number.
    //
    // Why the adapter is wide. The model stayed tiny and the training material is the same
    // (one example, a vocabulary of 256, one layer, a hidden size of 8); only the rank of the
    // adapter is raised, so that the mandatory copy is of product scale, hundreds of kilobytes. Otherwise
    // there is nothing to measure: in a narrow test model the payload is smaller than the service
    // objects. This is not a new experiment and not a new training program.
    //
    // What the check does NOT prove: it does not measure the quality of training, does not measure and does not
    // remeasure the memory peak, does not refute the historical medians of the experiment over the whole
    // update loop and does not claim product readiness. The counter of allocated memory here is
    // only an instrument for the absence of a full export call, not a measurement of the price of the transfer.
    [Fact]
    public void ExactRecipient_RandomStateSnapshotReadsStepWithoutFullOptimizerExport()
    {
        var (policy, reference, adapters, lora, batch) = WideAdapterRecipientFixture();
        var root = CreateTemporaryDirectory("dpo-osr-step-read-");
        try
        {
            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
            var profile = DpoExecutionProfile.Capture(batch, recipient.Bindings);
            var authority = new LoraPairRandomSeedAuthority(73, "policy", "reference");
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(policy.Config, lora, authority);
            var configuration = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, authority);
            // The mark of allocated memory right after the publication reservation: the start of the measured region.
            long reservationMark = 0;
            // The region is open exactly until the first callback after the reservation: this is the
            // snapshot before the step. The second callback of the same step comes from the assembly of the
            // publication package, where the full export is needed in its own right and stays by the
            // contract of the card; it must not be measured, otherwise the whole step falls into the region.
            var preStepRegionOpen = false;
            // Step numbers received by the snapshot before the step.
            var preStepSteps = new List<int>();
            // Step numbers received by all the callbacks, in the order of the calls.
            var allCallbackSteps = new List<int>();
            // Allocated memory of the step number reading region, one value per step.
            var readRegionAllocated = new List<long>();
            var observer = new DpoTrainerPublicationObserver
            {
                AfterReservationAcquired = () =>
                {
                    reservationMark = GC.GetAllocatedBytesForCurrentThread();
                    preStepRegionOpen = true;
                }
            };
            var trainer = DpoTrainer.CreateForProjectLora(policy, reference, root,
                DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease()), recipient, profile, null,
                observer,
                step =>
                {
                    // The measurement is the first action, so that the work of the callback itself does not fall
                    // into the measured region, and it is taken only for the snapshot before the step.
                    if (preStepRegionOpen)
                    {
                        readRegionAllocated.Add(GC.GetAllocatedBytesForCurrentThread() - reservationMark);
                        preStepSteps.Add(step);
                        preStepRegionOpen = false;
                    }
                    allCallbackSteps.Add(step);
                    return policy.CaptureRandomState(topology, configuration, step);
                },
                _ => { });

            trainer.Step(batch, 1);
            trainer.Step(batch, 2);

            // The step number in the snapshot before the step is right: before the first update it is zero, before
            // the second it is one completed update.
            Assert.Equal(new[] { 0, 1 }, preStepSteps);
            // Per step the callback comes twice: the snapshot before the step and the assembly of the publication
            // package already after the update is applied. This is the former behaviour of the product,
            // not a consequence of the transfer, and it is fixed here explicitly.
            Assert.Equal(new[] { 0, 1, 1, 2 }, allCallbackSteps);
            // After both steps the optimizer stands at two completed updates.
            Assert.Equal(2, trainer.ExportOptimizerState().Step);

            // The mandatory copy of the former path: both sets of the accumulated values of every
            // parameter that already has them. This is a lower bound of the work of a full export.
            var momentPayloadBytes = 2L * sizeof(float) *
                trainer.ExportOptimizerState().Entries.Sum(x => (long)x.FirstMoment.Count);
            var allowedReadRegionBytes = momentPayloadBytes / 8;
            // The threshold makes sense only if the mandatory copy is larger than the service objects.
            Assert.True(momentPayloadBytes > 400_000,
                $"полезная нагрузка моментов {momentPayloadBytes} Б слишком мала для измерения");
            // The main assertion: the step number reading region on the second step, where the accumulated
            // values already exist, does not carry even an eighth of the mandatory copy.
            Assert.True(readRegionAllocated[1] < allowedReadRegionBytes,
                $"область чтения номера шага выделила {readRegionAllocated[1]} Б при пороге " +
                $"{allowedReadRegionBytes} Б; обязательная копия полной выгрузки — {momentPayloadBytes} Б");

            output.WriteLine($"обязательная копия моментов полной выгрузки, Б: {momentPayloadBytes}");
            output.WriteLine($"порог области чтения номера шага, Б: {allowedReadRegionBytes}");
            output.WriteLine($"область чтения номера шага, шаг 1, выделено Б: {readRegionAllocated[0]}");
            output.WriteLine($"область чтения номера шага, шаг 2, выделено Б: {readRegionAllocated[1]}");
            output.WriteLine($"номера шагов в снимке перед шагом: {string.Join(", ", preStepSteps)}");
            output.WriteLine($"номера шагов во всех обратных вызовах: {string.Join(", ", allCallbackSteps)}");
        }
        finally { DeleteDirectoryIfExists(root); }
    }

    // A trainer without a project recipient: the same narrow reading of the step number.
    //
    // What this check closes. The narrow reading already stood on the path with a project recipient, while
    // the path without a recipient, the ordinary public admitted trainer, still took the step
    // number by a full export of the portable state and copied all the accumulated values.
    // The work item "reading the step number does not copy the whole optimizer state" called this
    // closure partial. Here exactly the remainder is checked: the same step number comes into the snapshot of the random
    // number generator, but the reading region no longer carries the mandatory copy.
    //
    // Why the caller is ordinary. The trainer is built by the public admitted constructor, which
    // has no project recipient argument at all, so this is the very path without a recipient;
    // training goes by the ordinary public step, not by calling the private read directly.
    //
    // Why the adapter is wide: for the same reason as in the check above, the model and the training
    // material stayed tiny, and only the rank is raised, so that the mandatory copy is
    // of product scale and does not drown in service objects.
    //
    // What the check does NOT prove: it does not measure the quality of training, does not measure and does not
    // remeasure the memory peak, does not refute the historical medians of the experiment over the whole
    // update loop and does not claim product readiness. The counter of allocated memory here is
    // only an instrument for the absence of a full export call, not a measurement of the price of the transfer.
    [Fact]
    public void LegacyTrainer_RandomStateSnapshotReadsStepWithoutFullOptimizerExport()
    {
        // The same harness with a wide adapter, but the project recipient is deliberately not captured.
        var (policy, reference, _, lora, batch) = WideAdapterRecipientFixture();
        // A step directory of its own: the publication of both steps lives only inside this check.
        var root = CreateTemporaryDirectory("dpo-osr-legacy-step-read-");
        try
        {
            // The identity of the random state is the same pair of hashes as in the check with a recipient.
            var authority = new LoraPairRandomSeedAuthority(73, "policy", "reference");
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(policy.Config, lora, authority);
            var configuration = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, authority);
            // The mark of allocated memory right after the publication reservation: the start of the measured region.
            long reservationMark = 0;
            // The region is open exactly until the first callback after the reservation: this is the snapshot before the
            // step. The second callback of the same step comes from the assembly of the publication package,
            // where the full export is needed in its own right and stays by the contract of the card.
            var preStepRegionOpen = false;
            // Step numbers received by the snapshot before the step.
            var preStepSteps = new List<int>();
            // Step numbers received by all the callbacks, in the order of the calls.
            var allCallbackSteps = new List<int>();
            // Allocated memory of the step number reading region, one value per step.
            var readRegionAllocated = new List<long>();
            var observer = new DpoTrainerPublicationObserver
            {
                AfterReservationAcquired = () =>
                {
                    reservationMark = GC.GetAllocatedBytesForCurrentThread();
                    preStepRegionOpen = true;
                }
            };
            // The public admitted constructor: it has no project recipient argument at all.
            var trainer = new DpoTrainer(
                policy,
                reference,
                root,
                DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease()),
                publicationObserver: observer,
                captureRandomState: step =>
                {
                    // The measurement is the first action, so that the work of the callback itself does not fall
                    // into the measured region, and it is taken only for the snapshot before the step.
                    if (preStepRegionOpen)
                    {
                        readRegionAllocated.Add(GC.GetAllocatedBytesForCurrentThread() - reservationMark);
                        preStepSteps.Add(step);
                        preStepRegionOpen = false;
                    }
                    allCallbackSteps.Add(step);
                    return policy.CaptureRandomState(topology, configuration, step);
                },
                restoreRandomState: _ => { });

            trainer.Step(batch, 1);
            trainer.Step(batch, 2);

            // The step number in the snapshot before the step is right: before the first update it is zero, before
            // the second it is one completed update.
            Assert.Equal(new[] { 0, 1 }, preStepSteps);
            // Per step the callback comes twice: the snapshot before the step and the assembly of the publication
            // package already after the update is applied. This is the former behaviour of the product.
            Assert.Equal(new[] { 0, 1, 1, 2 }, allCallbackSteps);
            // After both steps the optimizer stands at two completed updates.
            Assert.Equal(2, trainer.ExportOptimizerState().Step);

            // This is really the path without a recipient: the reading walks ALL the values of the
            // checkpoint, while only the mutable adapters have accumulated values, so there are strictly more
            // names in the checkpoint than state entries.
            Assert.True(
                policy.GetCheckpointParameterEntries().Count > trainer.ExportOptimizerState().Entries.Count,
                "путь без получателя обходит все величины контрольной точки, записей должно быть меньше");

            // The mandatory copy of the former path: both sets of the accumulated values of every
            // parameter that already has them. This is a lower bound of the work of a full export.
            var momentPayloadBytes = 2L * sizeof(float) *
                trainer.ExportOptimizerState().Entries.Sum(x => (long)x.FirstMoment.Count);
            var allowedReadRegionBytes = momentPayloadBytes / 8;
            // The threshold makes sense only if the mandatory copy is larger than the service objects.
            Assert.True(momentPayloadBytes > 400_000,
                $"полезная нагрузка моментов {momentPayloadBytes} Б слишком мала для измерения");
            // The main assertion: the step number reading region on the second step, where the accumulated
            // values already exist, does not carry even an eighth of the mandatory copy.
            Assert.True(readRegionAllocated[1] < allowedReadRegionBytes,
                $"область чтения номера шага выделила {readRegionAllocated[1]} Б при пороге " +
                $"{allowedReadRegionBytes} Б; обязательная копия полной выгрузки — {momentPayloadBytes} Б");

            output.WriteLine($"обязательная копия моментов полной выгрузки, Б: {momentPayloadBytes}");
            output.WriteLine($"порог области чтения номера шага, Б: {allowedReadRegionBytes}");
            output.WriteLine($"область чтения номера шага, шаг 1, выделено Б: {readRegionAllocated[0]}");
            output.WriteLine($"область чтения номера шага, шаг 2, выделено Б: {readRegionAllocated[1]}");
            output.WriteLine($"номера шагов в снимке перед шагом: {string.Join(", ", preStepSteps)}");
            output.WriteLine($"номера шагов во всех обратных вызовах: {string.Join(", ", allCallbackSteps)}");
            output.WriteLine($"имён в контрольной точке: {policy.GetCheckpointParameterEntries().Count}; " +
                $"записей состояния оптимизатора: {trainer.ExportOptimizerState().Entries.Count}");
        }
        finally { DeleteDirectoryIfExists(root); }
    }

    // The same exact recipient as in ExactRecipientFixture, but with a wide adapter:
    // the training material and the model are the same, only the rank is raised, so that the mandatory copy
    // of the accumulated values is of product scale and the measurement does not drown in service objects.
    private static (LlmModel Policy, LlmModel Reference, IReadOnlyList<LoraLinear> Adapters, LoraConfig Config, DpoBatch Batch) WideAdapterRecipientFixture()
    {
        var config = CreateTinyConfig() with { VocabSize = 256, ContextLen = 8 };
        var policy = new LlmModel(config); var reference = new LlmModel(config);
        LoadCheckpoint(reference, SaveCheckpoint(policy));
        var lora = new LoraConfig { Rank = 2048, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        var applied = LoraApplicator.ApplyFreshSeededPair(policy, reference, lora, 73, "policy", "reference");
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        var admission = DpoTrainerPairCustoms.CreateAdmitted("a", "b", "cc", DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher, "optimizer-step-read-test").Admission;
        var tokenizer = new Tokenizer.BpeTokenizer(); tokenizer.Train("fixture", 256);
        var batch = DpoExactPairMaterial.CreateBatch(tokenizer, "a", "b", "cc", admission);
        return (policy, reference, applied.FirstModelAdapters, lora, batch);
    }

    // Replacement of the mechanism for comparing the bits of the frozen base (work item "the integrity
    // checks of preference training do not create extra objects").
    // Sensitivity: the base is compared by the bit pattern, so a pair of numbers with
    // an identical pattern must pass, and any pair with a different pattern must be
    // rejected before training begins. The pairs are chosen so that a numeric comparison
    // would let them through: "plus zero" against "minus zero", two different "not-a-number" values
    // (NaN, Not a Number) with a different payload, a signed infinity and
    // two neighbouring representations of one. The different values are laid out in
    // different places of the array: the signed zero into the first element, the payload of
    // the "not-a-number" into the middle, the rest into the last one; otherwise a comparison
    // of only the start of the array would go unnoticed.
    [Theory]
    [InlineData(0x00000000u, 0x00000000u, true)]
    [InlineData(0x00000000u, 0x80000000u, false)]
    [InlineData(0x80000000u, 0x80000000u, true)]
    [InlineData(0x7fc00001u, 0x7fc00001u, true)]
    [InlineData(0x7fc00001u, 0x7fc00002u, false)]
    [InlineData(0x7f800000u, 0x7f800000u, true)]
    [InlineData(0x7f800000u, 0xff800000u, false)]
    [InlineData(0x3f800000u, 0x3f800001u, false)]
    public void ExactRecipient_FrozenBaseBitPatternsMatchScalarOracle(
        uint policyBits, uint referenceBits, bool expectedValid)
    {
        var (policy, reference, adapters, lora, _) = ExactRecipientFixture();
        // We take one and the same frozen base tensor of both models: the check
        // itself compares them by name, so here too the name is the only link.
        var probe = FrozenBaseProbe(policy, reference);
        var index = FrozenBaseProbeIndex(policyBits, probe.Length);
        probe.Policy[index] = BitConverter.Int32BitsToSingle(unchecked((int)policyBits));
        probe.Reference[index] = BitConverter.Int32BitsToSingle(unchecked((int)referenceBits));
        var policyBefore = SaveCheckpoint(policy);
        var referenceBefore = SaveCheckpoint(reference);
        if (expectedValid)
        {
            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
            // A repeated call on the same recipient must be just as
            // successful: the answer does not depend on whether this is the first call or not.
            recipient.RequireValid();
        }
        else
        {
            var exception = Assert.Throws<DpoMutationAdmissionException>(() =>
                DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora));
            Assert.Equal(DpoProjectLoraRecipient.InvalidErrorCode, exception.ErrorCode);
        }
        // Neither a successful nor a refused check changes either of the two models.
        // The accepted "not-a-number" values and infinities are not sent into training: not
        // a single row of this check makes a training step.
        Assert.Equal(policyBefore, SaveCheckpoint(policy));
        Assert.Equal(referenceBefore, SaveCheckpoint(reference));
    }

    // A negative control of a mutation of the base: if the frozen base of the trained
    // model is changed by exactly one bit already after the recipient was captured, training
    // must refuse before the publication reservation, before the optimizer step and before
    // any file is written.
    [Fact]
    public void ExactRecipient_PermitCallbackCannotChangeFrozenBaseBits()
    {
        var (policy, reference, adapters, lora, batch) = ExactRecipientFixture();
        var root = CreateTemporaryDirectory("dpo-exact-base-bit-");
        try
        {
            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
            var permits = 0; var reservations = 0;
            byte[]? mutatedPolicy = null;
            var trainer = DpoTrainer.CreateForProjectLora(policy, reference, root,
                DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease(() =>
                {
                    // The second permit is the moment when the trainer is already inside its
                    // boundary. We change one low-order bit of one number of the base and
                    // remember the resulting bytes.
                    if (++permits != 2) return;
                    var data = policy.BaseParameters[0].Value.Data;
                    data[0] = BitConverter.Int32BitsToSingle(
                        BitConverter.SingleToInt32Bits(data[0]) ^ 1);
                    mutatedPolicy = SaveCheckpoint(policy);
                })),
                recipient, DpoExecutionProfile.Capture(batch, recipient.Bindings), null,
                new DpoTrainerPublicationObserver { AfterReservationAcquired = () => reservations++ }, null, null);
            var policyBefore = SaveCheckpoint(policy);
            var referenceBefore = SaveCheckpoint(reference);
            var optimizerBefore = trainer.ExportOptimizerState().ToBytes();
            var exception = Assert.Throws<DpoMutationAdmissionException>(() => trainer.Step(batch, 1));
            Assert.Equal(DpoProjectLoraRecipient.InvalidErrorCode, exception.ErrorCode);
            Assert.Equal(2, permits); Assert.Equal(0, reservations);
            Assert.NotNull(mutatedPolicy);
            // The trainer does not roll back an external edit that it did not make:
            // we compare with the bytes that the permit handler itself left.
            Assert.Equal(mutatedPolicy, SaveCheckpoint(policy));
            Assert.Equal(referenceBefore, SaveCheckpoint(reference));
            // While the base stays changed, any path through the
            // recipient refuses, including giving out the optimizer memory. This is stricter than
            // simply "the training step did not pass", and this behaviour is preserved.
            var exportRefusal = Assert.Throws<DpoMutationAdmissionException>(trainer.ExportOptimizerState);
            Assert.Equal(DpoProjectLoraRecipient.InvalidErrorCode, exportRefusal.ErrorCode);
            // We put the same single bit back in place. The recipient is valid again,
            // and now it is visible that training did not make a single optimizer step
            // and did not change the trained model.
            var restored = policy.BaseParameters[0].Value.Data;
            restored[0] = BitConverter.Int32BitsToSingle(
                BitConverter.SingleToInt32Bits(restored[0]) ^ 1);
            Assert.Equal(policyBefore, SaveCheckpoint(policy));
            Assert.Equal(optimizerBefore, trainer.ExportOptimizerState().ToBytes());
            Assert.Empty(Directory.GetFiles(root));
        }
        finally { DeleteDirectoryIfExists(root); }
    }

    // The second negative control: one changed bit of the frozen reference
    // after the recipient was captured must also be rejected. For the reference the first
    // to fire is the saved fingerprint of the reference: this is the same invariant of
    // immutability, protected one step earlier than the element-by-element comparison.
    [Fact]
    public void ExactRecipient_RejectsPostCaptureReferenceBitMutation()
    {
        var (policy, reference, adapters, lora, _) = ExactRecipientFixture();
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
        var policyBefore = SaveCheckpoint(policy);
        var data = reference.BaseParameters[0].Value.Data;
        data[0] = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(data[0]) ^ 1);
        var mutatedReference = SaveCheckpoint(reference);
        var exception = Assert.Throws<DpoMutationAdmissionException>(recipient.RequireValid);
        Assert.Equal(DpoProjectLoraRecipient.InvalidErrorCode, exception.ErrorCode);
        // The refusal makes neither a training step, nor a model pass, nor an optimizer
        // step, and does not edit the trained model.
        Assert.Equal(policyBefore, SaveCheckpoint(policy));
        Assert.Equal(mutatedReference, SaveCheckpoint(reference));
    }

    // Measurement of extra objects: how many bytes one call of the integrity
    // check allocates on one and the same path. This is a measurement, not a promise of
    // a percentage: the number is printed, and the "before/after" comparison is made separately.
    [Fact]
    public void ExactRecipient_FrozenBaseCheckAllocationCostIsMeasured()
    {
        var (policy, reference, adapters, lora, _) = ExactRecipientFixture();
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
        // Warm-up: the first calls pay for the one-time preparation of the code and are not
        // included in the measurement.
        for (var warm = 0; warm < 20; warm++) recipient.RequireValid();
        const int calls = 200;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var call = 0; call < calls; call++) recipient.RequireValid();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var baseTensors = policy.BaseParameters.Count;
        var baseNumbers = policy.BaseParameters.Sum(parameter => (long)parameter.Value.Data.Length);
        // Inside the measurement boundary is the whole call of the integrity check: the fingerprint of
        // the reference, the parameter sets, the lookup by names and the comparison of the base bits.
        // Outside are the creation of the models, the capture of the recipient and any weight snapshots.
        output.WriteLine($"FROZEN_BASE_CHECK_ALLOCATION calls={calls} allocated_bytes={allocated} " +
            $"bytes_per_call={allocated / (double)calls:F1} base_tensors={baseTensors} base_numbers={baseNumbers}");
        Assert.True(allocated > 0, $"allocated_bytes={allocated}");
    }

    // One and the same frozen base tensor of both models: the first base
    // parameter that has at least three numbers, so that the "first", "middle" and
    // "last" elements are different places.
    private static (float[] Policy, float[] Reference, int Length) FrozenBaseProbe(
        LlmModel policy, LlmModel reference)
    {
        var baseParameter = policy.BaseParameters.First(parameter => parameter.Value.Data.Length >= 3);
        var entry = policy.GetCheckpointParameterEntries()
            .Single(x => ReferenceEquals(x.Parameter, baseParameter));
        var peer = reference.GetCheckpointParameterEntries().Single(x => x.Key == entry.Key);
        Assert.Equal(entry.Parameter.Value.Data.Length, peer.Parameter.Value.Data.Length);
        return (entry.Parameter.Value.Data, peer.Parameter.Value.Data, entry.Parameter.Value.Data.Length);
    }

    // The place of the write is chosen by the class of the bit pattern itself, not by the number
    // of the data row: a signed zero is the first element, a "not-a-number" is the middle,
    // the rest (infinity and the neighbours of one) is the last element.
    private static int FrozenBaseProbeIndex(uint bits, int length)
    {
        var exponent = (bits >> 23) & 0xFFu;
        var mantissa = bits & 0x7FFFFFu;
        if (exponent == 0u && mantissa == 0u) return 0;
        if (exponent == 0xFFu && mantissa != 0u) return length / 2;
        return length - 1;
    }

    private static (LlmModel Policy, LlmModel Reference, IReadOnlyList<LoraLinear> Adapters, LoraConfig Config, DpoBatch Batch) ExactRecipientFixture()
    {
        var config = CreateTinyConfig() with { VocabSize = 256, ContextLen = 8 };
        var policy = new LlmModel(config); var reference = new LlmModel(config);
        LoadCheckpoint(reference, SaveCheckpoint(policy));
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        var applied = LoraApplicator.ApplyFreshSeededPair(policy, reference, lora, 73, "policy", "reference");
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        var admission = DpoTrainerPairCustoms.CreateAdmitted("a", "b", "cc", DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher, "exact-recipient-test").Admission;
        var tokenizer = new Tokenizer.BpeTokenizer(); tokenizer.Train("fixture", 256);
        var batch = DpoExactPairMaterial.CreateBatch(tokenizer, "a", "b", "cc", admission);
        return (policy, reference, applied.FirstModelAdapters, lora, batch);
    }

    private static ModelConfig CreateTinyConfig()
        => new()
        {
            VocabSize = 32,
            ContextLen = 8,
            HiddenDim = 8,
            NumLayers = 1,
            NumHeads = 2,
            NumKvHeads = 1,
            FfnHiddenDim = 16,
        };

    internal static DpoBatch CreateSinglePairBatch()
    {
        var admittedPair = DpoTrainerPairCustoms.CreateAdmitted(
            "handoff prompt",
            "handoff chosen",
            "handoff rejected",
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.OpenTeacher,
            "dpo-trainer-optimizer-state-handoff-tests");
        var chosenIds = new[] { 4f, 5f };
        var rejectedIds = new[] { 6f, 7f };
        var chosenMask = new[] { 1f, 1f };
        var rejectedMask = new[] { 1f, 1f };

        return new DpoBatch
        {
            ChosenIds = new Tensor(chosenIds, new TensorShape(1, chosenIds.Length)),
            RejectedIds = new Tensor(rejectedIds, new TensorShape(1, rejectedIds.Length)),
            ChosenMask = new Tensor(chosenMask, new TensorShape(1, chosenMask.Length)),
            RejectedMask = new Tensor(rejectedMask, new TensorShape(1, rejectedMask.Length)),
            Admission = admittedPair.Admission
        };
    }

    private static DpoTrainer CreateAdmittedTrainer(
        LlmModel policy,
        LlmModel reference,
        string checkpointDir)
        => new(
            policy,
            reference,
            checkpointDir,
            DpoMutationAdmissionCapability.Issue(
                new TestDpoMutationAdmissionLease()));

    private static string CreateTemporaryDirectory(string prefix)
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            prefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectoryIfExists(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }

    [Fact]
    public void FreshTrainer_BeforeAnyStep_ExportsEmptyOptimizerMemoryWithZeroStep()
    {
        var checkpointDir = CreateTemporaryDirectory("xiigen-dpo-ckpt-");
        try
        {
            var config = CreateTinyConfig();
            var trainer = CreateAdmittedTrainer(
                new LlmModel(config),
                new LlmModel(config),
                checkpointDir);

            var exported = trainer.ExportOptimizerState();

            // Before the first step the optimizer has no accumulated estimates, and zeros must not be
            // invented in their place.
            Assert.Empty(exported.Entries);
            Assert.Equal(0, exported.Step);
        }
        finally
        {
            DeleteDirectoryIfExists(checkpointDir);
        }
    }

    [Fact]
    public void TrainerOptimizerMemory_SurvivesAttemptFolderRoundTripIntoAnotherTrainer()
    {
        var checkpointDir = CreateTemporaryDirectory("xiigen-dpo-ckpt-");
        var attemptRoot = CreateTemporaryDirectory("xiigen-dpo-attempt-");
        var restartedCheckpointDir = CreateTemporaryDirectory(
            "xiigen-dpo-ckpt-restart-");
        try
        {
            var config = CreateTinyConfig();
            var trainer = CreateAdmittedTrainer(
                new LlmModel(config),
                new LlmModel(config),
                checkpointDir);

            // One real training step, so that the optimizer gets
            // accumulated gradient estimates and a non-zero step counter.
            trainer.Step(CreateSinglePairBatch(), step: 1);

            var exported = trainer.ExportOptimizerState();
            Assert.NotEmpty(exported.Entries);
            Assert.True(exported.Step > 0);

            // The state goes into the attempt directory as a separate file with its own checksum.
            var written = RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack(
                attemptRoot,
                step: 1,
                exported);
            Assert.True(written.IsSuccess);
            Assert.NotNull(written.Value);
            Assert.Equal(64, written.Value!.OptimizerStateSha256.Length);

            // The new trainer models the process after a restart: it has no optimizer
            // memory of its own.
            var restartedTrainer = CreateAdmittedTrainer(
                new LlmModel(config),
                new LlmModel(config),
                restartedCheckpointDir);
            Assert.Empty(restartedTrainer.ExportOptimizerState().Entries);

            var reopened = RepositoryOwnedDpoOptimizerStateFile.OpenExisting(
                attemptRoot,
                step: 1,
                written.Value.OptimizerStateSha256);
            Assert.True(reopened.IsSuccess);

            Assert.True(restartedTrainer.TryRestoreOptimizerState(reopened.Value!.State));

            // After the transfer the new trainer gives out the same bytes of the optimizer memory.
            var restoredExport = restartedTrainer.ExportOptimizerState();
            Assert.Equal(exported.Step, restoredExport.Step);
            Assert.Equal(exported.ToBytes(), restoredExport.ToBytes());
        }
        finally
        {
            DeleteDirectoryIfExists(checkpointDir);
            DeleteDirectoryIfExists(attemptRoot);
            DeleteDirectoryIfExists(restartedCheckpointDir);
        }
    }

    [Fact]
    public void RestoreOptimizerState_RefusesMissingStateAndIncompatibleModelShape()
    {
        var checkpointDir = CreateTemporaryDirectory("xiigen-dpo-ckpt-");
        var widerCheckpointDir = CreateTemporaryDirectory(
            "xiigen-dpo-ckpt-wide-");
        try
        {
            var config = CreateTinyConfig();
            var trainer = CreateAdmittedTrainer(
                new LlmModel(config),
                new LlmModel(config),
                checkpointDir);
            trainer.Step(CreateSinglePairBatch(), step: 1);
            var exported = trainer.ExportOptimizerState();

            // An absent state must be a refusal, not a silent continuation.
            Assert.False(trainer.TryRestoreOptimizerState(null));

            // A model of a different shape under the same parameter names: the transfer is forbidden.
            var widerConfig = CreateTinyConfig() with
            {
                HiddenDim = 16,
                FfnHiddenDim = 32,
                NumKvHeads = 1
            };
            var incompatibleTrainer = CreateAdmittedTrainer(
                new LlmModel(widerConfig),
                new LlmModel(widerConfig),
                widerCheckpointDir);

            Assert.False(incompatibleTrainer.TryRestoreOptimizerState(exported));

            // The refusal leaves no partially transferred state.
            Assert.Empty(incompatibleTrainer.ExportOptimizerState().Entries);
        }
        finally
        {
            DeleteDirectoryIfExists(checkpointDir);
            DeleteDirectoryIfExists(widerCheckpointDir);
        }
    }

    [Fact]
    public void ContinuationRestore_RejectingOptimizerRollsBackModelOptimizerAndRng()
    {
        var config = CreateTinyConfig();
        var loraConfig = new LoraConfig
        {
            Rank = 2,
            Alpha = 4f,
            Dropout = 0.25f,
            TargetModules = ["q_proj"]
        };
        var authority = new LoraPairRandomSeedAuthority(
            993UL,
            "policy.step",
            "reference.step");
        var topologyHash = LoraRandomStateIdentity.ComputeTopologySha256(
            config,
            loraConfig,
            authority);
        var loraHash = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(
            loraConfig,
            authority);
        var policy = new LlmModel(config);
        var reference = new LlmModel(config);
        LoraApplicator.ApplyFreshSeededPair(
            policy,
            reference,
            loraConfig,
            authority.RootInitializationSeed,
            authority.PolicyDropoutStreamDomain,
            authority.ReferenceDropoutStreamDomain);
        var checkpointDir = CreateTemporaryDirectory("xiigen-dpo-continuation-rollback-");
        try
        {
            var trainer = CreateSeededTrainer(
                policy,
                reference,
                checkpointDir,
                topologyHash,
                loraHash);
            var beforePolicy = SaveCheckpoint(policy);
            var beforeOptimizer = trainer.ExportOptimizerState().ToBytes();
            var beforeRandom = policy.CaptureRandomState(
                topologyHash,
                loraHash,
                randomStateStep: 0);
            var validRandomCandidate = beforeRandom with { RandomStateStep = 1 };
            var rejectedOptimizer = new AdamWPortableState(
                AdamWPortableState.CurrentFormatVersion,
                1,
                [new AdamWPortableParameterState("not-a-policy-key", [1], [0f], [0f])]);

            Assert.False(trainer.TryRestoreContinuationState(
                validRandomCandidate,
                rejectedOptimizer));

            Assert.Equal(beforePolicy, SaveCheckpoint(policy));
            Assert.Equal(beforeOptimizer, trainer.ExportOptimizerState().ToBytes());
            var afterRandom = policy.CaptureRandomState(
                topologyHash,
                loraHash,
                randomStateStep: 0);
            Assert.Equal(beforeRandom.FormatVersion, afterRandom.FormatVersion);
            Assert.Equal(beforeRandom.Algorithm, afterRandom.Algorithm);
            Assert.Equal(beforeRandom.TopologySha256, afterRandom.TopologySha256);
            Assert.Equal(
                beforeRandom.LoraConfigurationSha256,
                afterRandom.LoraConfigurationSha256);
            Assert.Equal(beforeRandom.RandomStateStep, afterRandom.RandomStateStep);
            Assert.Equal(beforeRandom.Entries.Count, afterRandom.Entries.Count);
            for (var index = 0; index < beforeRandom.Entries.Count; index++)
                Assert.Equal(beforeRandom.Entries[index], afterRandom.Entries[index]);
        }
        finally
        {
            DeleteDirectoryIfExists(checkpointDir);
        }
    }

    [Theory]
    [InlineData(DpoTrainer.ContinuationRestoreRollbackFailedErrorCode)]
    [InlineData(DpoTrainer.ContinuationRestoreOptimizerRollbackFailedErrorCode)]
    [InlineData(DpoTrainer.ContinuationRestoreRandomRollbackFailedErrorCode)]
    public void ContinuationRestoreFailureClassifier_PreservesDedicatedRollbackCode(
        string expectedErrorCode)
    {
        var exception = new AggregateException(
            "test continuation restore failure",
            new InvalidOperationException(expectedErrorCode + ": test"));

        Assert.True(LogicalDpoExceptionBoundary.ShouldNormalize(exception));
        Assert.True(
            LogicalDpoExceptionBoundary.TryGetContinuationRestoreFailureCode(
                exception,
                out var actualErrorCode));
        Assert.Equal(expectedErrorCode, actualErrorCode);
        Assert.NotEqual("DPO_RANDOM_STATE_RESTORE_FAILED", actualErrorCode);
    }

    // Training that was interrupted and restored from disk must give exactly the same
    // next lesson as the uninterrupted path: the same bytes of the trained model,
    // the same named moments of the optimizer, the same step counter and the same
    // state of the random number stream.
    [Fact]
    public void DropoutContinuationMatchesUninterruptedNextUpdateForPolicyOptimizerAndRng()
        => RunDiskContinuation(checkRuntimeShapeGuards: false);

    // The same path of restoring from disk, but additionally the refusal of the comparison of
    // the description with the live model is checked: a substituted parameter shape with the same
    // count of numbers must be rejected before the restore.
    [Fact]
    public void RuntimeIdentity_RejectsSameCountShapeBeforeRestore()
        => RunDiskContinuation(checkRuntimeShapeGuards: true);

    // The step at which the "before saving" branch is interrupted and goes to disk.
    private const int DiskContinuationSaveStep = 1;
    // The step that both branches make next and whose results are compared.
    private const int DiskContinuationNextStep = 2;

    // The memory of the frozen reference's answers is switched off in both compared
    // branches. It does not relate to continuation from disk, lives in its own
    // check and, if switched on, would make the number of reference passes different for
    // the uninterrupted and the restored branch.
    private const int DiskContinuationReferenceCacheCapacity = 0;

    private static void RunDiskContinuation(bool checkRuntimeShapeGuards)
    {
        // The smallest usable model: a byte-level vocabulary of 256 positions,
        // a short context, one layer.
        var config = CreateTinyConfig() with { VocabSize = 256 };
        var loraConfig = new LoraConfig
        {
            Rank = 2,
            Alpha = 4f,
            Dropout = 0.25f,
            TargetModules = ["q_proj"]
        };
        var authority = new LoraPairRandomSeedAuthority(
            991UL,
            "policy.step",
            "reference.step");
        var topologyHash = LoraRandomStateIdentity.ComputeTopologySha256(
            config,
            loraConfig,
            authority);
        var loraHash = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(
            loraConfig,
            authority);
        // A real exact training packet, not token numbers assembled by hand.
        var batch = CreateExactContinuationBatch();
        var uninterruptedRoot = CreateTemporaryDirectory("xiigen-dpo-uninterrupted-");
        var firstRoot = CreateTemporaryDirectory("xiigen-dpo-first-");
        var resumedRoot = CreateTemporaryDirectory("xiigen-dpo-resumed-");
        try
        {
            Directory.CreateDirectory(Path.Combine(firstRoot, "14.ContinuousLearning"));
            Directory.CreateDirectory(Path.Combine(firstRoot, "11.DPO"));
            File.WriteAllText(Path.Combine(firstRoot, "LlmFromScratch.sln"), string.Empty);
            var addressResult = RepositoryOwnedTrainingArtifactLayout.CreateModelTrainingAttemptAddress(
                firstRoot, CodeDocumentationRepositoryOwnedDpoDatasetAuthoring.CSharpDomainSlug,
                CodeDocumentationRepositoryOwnedDpoDatasetAuthoring.DesignPatternSlug,
                "disk-continuation", "v1", "disk-continuation:1");
            Assert.True(addressResult.IsSuccess, addressResult.ErrorMessage);
            var address = addressResult.Value!;
            Directory.CreateDirectory(address.AttemptRoot);

            // One initial base snapshot is copied into the trained and the reference
            // models of each branch. The project recipient requires bitwise equal
            // frozen base weights in the pair, and the comparison of branches requires
            // an identical start.
            var baseCheckpoint = SaveCheckpoint(new LlmModel(config));

            // Branch one: uninterrupted training, two steps in a row.
            var uninterruptedPair = CreateSeededContinuationPair(
                config, loraConfig, authority, baseCheckpoint);
            var uninterrupted = CreateExactContinuationTrainer(
                uninterruptedPair, CaptureRecipient(uninterruptedPair, loraConfig),
                batch, uninterruptedRoot, topologyHash, loraHash, proof: null, out _);
            var beforeAnyStepRandom = uninterruptedPair.Policy.CaptureRandomState(
                topologyHash, loraHash, randomStateStep: 0);
            uninterrupted.Step(batch, DiskContinuationSaveStep);
            var afterFirstOptimizer = uninterrupted.ExportOptimizerState();
            var afterFirstRandom = uninterruptedPair.Policy.CaptureRandomState(
                topologyHash,
                loraHash,
                afterFirstOptimizer.Step);
            uninterrupted.Step(batch, DiskContinuationNextStep);
            var uninterruptedPolicyBytes = SaveCheckpoint(uninterruptedPair.Policy);
            var uninterruptedOptimizer = uninterrupted.ExportOptimizerState();
            var uninterruptedOptimizerBytes = uninterruptedOptimizer.ToBytes();
            var uninterruptedFinalRandom = uninterruptedPair.Policy.CaptureRandomState(
                topologyHash, loraHash, uninterruptedOptimizer.Step);
            var uninterruptedRandomFile = WriteRandomStateFile(
                uninterruptedRoot,
                uninterruptedFinalRandom);
            var uninterruptedRandomBytes = File.ReadAllBytes(
                uninterruptedRandomFile.Path);

            // Branch two: one step, then saving the whole state to disk.
            var firstPair = CreateSeededContinuationPair(
                config, loraConfig, authority, baseCheckpoint);
            var first = CreateExactContinuationTrainer(
                firstPair, CaptureRecipient(firstPair, loraConfig), batch, address.AttemptRoot,
                topologyHash, loraHash, proof: null, out var firstProfile);
            first.Step(batch, DiskContinuationSaveStep);
            var firstOptimizer = first.ExportOptimizerState();
            var firstRandom = firstPair.Policy.CaptureRandomState(
                topologyHash,
                loraHash,
                firstOptimizer.Step);
            // The probe weights are exactly the file that the trainer itself wrote;
            // the fingerprint is computed over its actual bytes.
            var trialWeightsPath = Path.Combine(
                address.AttemptRoot,
                DpoTrainer.BuildPolicyCheckpointFileName(DiskContinuationSaveStep));
            Assert.True(File.Exists(trialWeightsPath));
            var trialWeights = File.ReadAllBytes(trialWeightsPath);
            Assert.Equal(SaveCheckpoint(firstPair.Policy), trialWeights);
            var referenceCheckpoint = SaveCheckpoint(firstPair.Reference);
            File.WriteAllBytes(
                Path.Combine(firstRoot, "reference-step-0.bin"),
                referenceCheckpoint);
            var firstOptimizerFile =
                RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack(
                    address.AttemptRoot,
                    firstOptimizer.Step,
                    firstOptimizer);
            Assert.True(firstOptimizerFile.IsSuccess,
                firstOptimizerFile.ErrorMessage);
            var firstRandomFile = WriteRandomStateFile(address.AttemptRoot, firstRandom);
            // The state description is written and read back by its regular owner;
            // not a single field of the current version is filled in by hand.
            var writtenManifest = PersistContinuationIdentity(address, config, firstProfile,
                firstOptimizerFile.Value!, firstRandomFile, firstRandom, trialWeights,
                referenceCheckpoint, batch);
            Assert.Equal(
                CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.CurrentFormatVersion,
                writtenManifest.FormatVersion);

            // Branch three: the whole state is opened from disk in a new trainer.
            var resumedPolicy = ReopenContinuationFromDisk(
                firstRoot, config, loraConfig, authority, resumedRoot, batch, out var resumed,
                checkRuntimeShapeGuards);
            var reopenedState = resumed.ExportOptimizerState();
            Assert.Equal(2, reopenedState.FormatVersion);
            // Opening from disk returned precisely the saved state, not an empty one.
            Assert.Equal(firstOptimizer.ToBytes(), reopenedState.ToBytes());
            Assert.Equal(DiskContinuationSaveStep, reopenedState.Step);
            Assert.NotEmpty(reopenedState.Entries);
            foreach (var entry in reopenedState.Entries)
                Assert.Equal(firstPair.Policy.GetCheckpointParameterEntries().Single(p => p.Key == entry.Key)
                    .Parameter.Value.Shape.Dimensions, entry.Dimensions);
            // The weights after opening from disk match the branch before saving.
            Assert.Equal(trialWeights, SaveCheckpoint(resumedPolicy));

            // The main point: the next identical lesson after opening from disk.
            resumed.Step(batch, DiskContinuationNextStep);

            // 1. The bytes of the trained model matched the uninterrupted path.
            Assert.Equal(uninterruptedPolicyBytes, SaveCheckpoint(resumedPolicy));
            var resumedOptimizer = resumed.ExportOptimizerState();
            // 2. The optimizer step counter matched.
            Assert.Equal(uninterruptedOptimizer.Step, resumedOptimizer.Step);
            Assert.Equal(DiskContinuationNextStep, resumedOptimizer.Step);
            // 3. The named moments of the optimizer matched for every name.
            Assert.Equal(
                uninterruptedOptimizer.Entries.Select(e => e.Key).Order(StringComparer.Ordinal),
                resumedOptimizer.Entries.Select(e => e.Key).Order(StringComparer.Ordinal));
            foreach (var expected in uninterruptedOptimizer.Entries)
            {
                var actual = resumedOptimizer.Entries.Single(e => e.Key == expected.Key);
                Assert.Equal(expected.Dimensions, actual.Dimensions);
                Assert.Equal(expected.FirstMoment, actual.FirstMoment);
                Assert.Equal(expected.SecondMoment, actual.SecondMoment);
            }
            // 4. The full bytes of the optimizer memory matched.
            Assert.Equal(uninterruptedOptimizerBytes, resumedOptimizer.ToBytes());
            // 5. The state of the random number stream matched by typed
            //    fields: the topology, the adapter configuration, the step and the entries themselves.
            //    An entry is identified by the adapter key, not by its place in the array;
            //    the comparison contract is shared by the whole test project, so that a second,
            //    incompatible contract does not appear.
            var resumedFinalRandom = resumedPolicy.CaptureRandomState(
                topologyHash, loraHash, resumedOptimizer.Step);
            RandomStateFieldAssertions.AssertEqual(uninterruptedFinalRandom, resumedFinalRandom);
            var resumedRandomFile = WriteRandomStateFile(resumedRoot, resumedFinalRandom);
            Assert.Equal(uninterruptedRandomBytes, File.ReadAllBytes(resumedRandomFile.Path));

            // 6. The stream position is really shifted by a training step, and the
            //    typed comparison rejects both the original and the shifted position,
            //    without a single additional training step.
            Assert.NotEmpty(afterFirstRandom.Entries);
            Assert.NotEqual(
                beforeAnyStepRandom.Entries[0].ConsumedCursor,
                afterFirstRandom.Entries[0].ConsumedCursor);
            Assert.NotEqual(
                afterFirstRandom.Entries[0].ConsumedCursor,
                resumedFinalRandom.Entries[0].ConsumedCursor);
            Assert.NotEqual(beforeAnyStepRandom.Entries[0], resumedFinalRandom.Entries[0]);
            Assert.NotEqual(afterFirstRandom.Entries[0], resumedFinalRandom.Entries[0]);
        }
        finally
        {
            DeleteDirectoryIfExists(uninterruptedRoot);
            DeleteDirectoryIfExists(firstRoot);
            DeleteDirectoryIfExists(resumedRoot);
        }
    }

    /// <summary>A real exact training packet on the already existing task example.</summary>
    private static DpoBatch CreateExactContinuationBatch()
    {
        // The same example as in the neighbouring exact harness of the file: prompt "a",
        // chosen answer "b", rejected answer "cc".
        var admission = DpoTrainerPairCustoms.CreateAdmitted(
            "a", "b", "cc", DpoPairSideAuthorKind.User, DpoPairSideAuthorKind.OpenTeacher,
            "dpo-trainer-disk-continuation-tests").Admission;
        // A byte-level tokenizer with a vocabulary of 256 positions.
        var tokenizer = new Tokenizer.BpeTokenizer();
        tokenizer.Train("fixture", 256);
        return DpoExactPairMaterial.CreateBatch(tokenizer, "a", "b", "cc", admission);
    }

    /// <summary>One compared branch: the trained and the reference models plus its adapters.</summary>
    private sealed record ContinuationPair(
        LlmModel Policy, LlmModel Reference, IReadOnlyList<LoraLinear> Adapters);

    /// <summary>
    /// Both models of a branch start from one base snapshot and get identically
    /// seeded adapters, and the reference is fully frozen.
    /// </summary>
    private static ContinuationPair CreateSeededContinuationPair(
        ModelConfig config, LoraConfig loraConfig,
        LoraPairRandomSeedAuthority authority, byte[] baseCheckpoint)
    {
        var policy = new LlmModel(config);
        var reference = new LlmModel(config);
        LoadCheckpoint(policy, baseCheckpoint);
        LoadCheckpoint(reference, baseCheckpoint);
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy,
            reference,
            loraConfig,
            authority.RootInitializationSeed,
            authority.PolicyDropoutStreamDomain,
            authority.ReferenceDropoutStreamDomain);
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        return new ContinuationPair(policy, reference, applied.FirstModelAdapters);
    }

    /// <summary>The project recipient of training: only the installed adapters of the pair.</summary>
    private static DpoProjectLoraRecipient CaptureRecipient(
        ContinuationPair pair, LoraConfig loraConfig)
        => DpoProjectLoraRecipient.Capture(pair.Policy, pair.Reference, pair.Adapters, loraConfig);

    /// <summary>
    /// A trainer with an installed project recipient: only the
    /// installed adapters are updated, the execution profile is captured from the real
    /// packet and bindings, and the ordinary optimizer step is preserved.
    /// </summary>
    private static DpoTrainer CreateExactContinuationTrainer(
        ContinuationPair pair, DpoProjectLoraRecipient recipient, DpoBatch batch,
        string checkpointDir, string topologyHash, string loraHash,
        DpoContinuationProof? proof, out DpoExecutionProfile profile)
    {
        // For the restored branch the profile comes from the description read from
        // disk; for the others it is captured from the packet and the bindings.
        profile = proof?.Profile ?? DpoExecutionProfile.Capture(batch, recipient.Bindings);
        return DpoTrainer.CreateForProjectLora(
            pair.Policy,
            pair.Reference,
            checkpointDir,
            DpoMutationAdmissionCapability.Issue(new TestDpoMutationAdmissionLease()),
            recipient,
            profile,
            proof,
            null,
            step => pair.Policy.CaptureRandomState(topologyHash, loraHash, step),
            state => pair.Policy.RestoreRandomState(
                state, new LlmModelRandomStateIdentity(topologyHash, loraHash)),
            DiskContinuationReferenceCacheCapacity);
    }

    private sealed record SavedReferenceIdentity(string Path, string Sha256, long ByteLength);

    /// <summary>The contents of the sealed exact pair over which its fingerprint is computed.</summary>
    private sealed record SavedExactPairIdentity(
        string Prompt, string Chosen, string Rejected, string AdmissionFingerprintSha256,
        string MaterialDigestSha256, string TokenizerSha256, int TokenizerVocabSize);

    /// <summary>The contents of the training set description over which its fingerprint is computed.</summary>
    private sealed record SavedExactDatasetIdentity(
        string DomainSlug, string DesignPatternSlug, string PairSha256);

    private static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>
    /// Writes the description of the training state by the regular owner of the record and
    /// returns the record read back. All the fingerprints and lengths are computed
    /// over the bytes actually written to disk.
    /// </summary>
    private static CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifest
        PersistContinuationIdentity(
            RepositoryOwnedModelTrainingAttemptAddress address, ModelConfig config,
            DpoExecutionProfile profile,
            RepositoryOwnedDpoOptimizerStateFileReadback optimizer,
            RepositoryOwnedDpoRandomStateWriteReadback randomFile,
            LlmModelRandomStateSnapshot random, byte[] trialWeights, byte[] reference,
            DpoBatch batch)
    {
        // The fingerprint of the reference weights and their manifest: these are real bytes on disk.
        var referenceSha = Sha256Hex(reference);
        var referenceIdentityPath = Path.Combine(address.RepositoryRoot, "reference-identity.json");
        File.WriteAllBytes(referenceIdentityPath, JsonSerializer.SerializeToUtf8Bytes(
            new SavedReferenceIdentity("reference-step-0.bin", referenceSha, reference.LongLength)));
        var referenceIdentityBytes = File.ReadAllBytes(referenceIdentityPath);

        // The sealed exact pair and its description also lie as real files,
        // so their fingerprints are measured, not invented.
        var material = batch.ExactMaterial!;
        Directory.CreateDirectory(Path.Combine(address.RepositoryRoot, "dpo"));
        var pairBytes = JsonSerializer.SerializeToUtf8Bytes(new SavedExactPairIdentity(
            material.Prompt, material.Chosen, material.Rejected,
            material.AdmissionFingerprintSha256, material.DigestSha256,
            material.TokenizerSha256, material.TokenizerVocabSize));
        File.WriteAllBytes(Path.Combine(address.RepositoryRoot, "dpo", "pair.json"), pairBytes);
        var pairSha = Sha256Hex(pairBytes);
        var datasetBytes = JsonSerializer.SerializeToUtf8Bytes(new SavedExactDatasetIdentity(
            address.DomainSlug, address.DesignPatternSlug, pairSha));
        File.WriteAllBytes(Path.Combine(address.RepositoryRoot, "dpo", "manifest.json"), datasetBytes);

        // The passport of the accepted parent model points to the really written
        // reference weights and to their manifest; the pair number is the fingerprint of the pair's contents.
        var passport = new CodeDocumentationSavedModelAssessmentModelPassport(
            address.DomainSlug, address.DesignPatternSlug, address.ModelIdSlug, address.ModelVersion,
            CheckpointStep: 1,
            RepositoryRelativeManifestPath: "reference-identity.json",
            ManifestSha256: Sha256Hex(referenceIdentityBytes),
            RepositoryRelativeWeightsPath: "reference-step-0.bin",
            WeightsSha256: referenceSha,
            WeightsByteLength: reference.LongLength,
            MaximumModelSerializationBytes: reference.LongLength);
        // The quality evaluation belongs to the checks of the training publisher: the owner
        // of the state description reads only the identification fields from the initial record.
        var baseline = new CodeDocumentationRepositoryOwnedDpoTrainingBaselineAttemptState(
            CodeDocumentationRepositoryOwnedDpoTrainingBaselineAttemptJournal.CurrentFormatVersion,
            address.TrainingRunId, address.TrainingRunIdSha256,
            address.AttemptRootRelativePath, address.AttemptClaimRelativePath,
            address.DomainSlug, address.DesignPatternSlug, address.ModelIdSlug, address.ModelVersion,
            passport, "dpo/manifest.json", Sha256Hex(datasetBytes),
            pairSha, "dpo/pair.json", pairSha, BaselineQuality: null!);

        var optimizerPath = Path.Combine(
            address.AttemptRoot,
            RepositoryOwnedDpoOptimizerStateFile.BuildFileName(optimizer.State.Step));
        var trialPath = Path.Combine(
            address.AttemptRoot,
            DpoTrainer.BuildPolicyCheckpointFileName(DiskContinuationSaveStep));
        var artifact = new DpoTrainingExecutionArtifact(
            ProcessedPairCount: 1,
            DpoStepCount: DiskContinuationSaveStep,
            PolicyCheckpointPath: trialPath,
            MetricsPath: Path.Combine(
                address.AttemptRoot, DpoTrainer.BuildMetricsFileName(DiskContinuationSaveStep)),
            LegalTeacherPolicyIdentityRef: "test:disk-continuation-exact-pair",
            PostStepOptimizerState: optimizer.State,
            PostStepOptimizerStateIdentity: new LogicalDpoTrainingOptimizerStateIdentity(
                optimizer.State.FormatVersion, optimizer.State.Step,
                optimizer.OptimizerStateSha256, optimizer.OptimizerStateByteLength),
            OptimizerStatePath: optimizerPath,
            OptimizerStateSha256: optimizer.OptimizerStateSha256,
            OptimizerStateByteLength: optimizer.OptimizerStateByteLength,
            OptimizerStateStep: optimizer.State.Step,
            OptimizerStateFormatVersion: optimizer.State.FormatVersion,
            OptimizerSettings: DpoTrainer.ProductionOptimizerSettings,
            PostStepRandomState: random,
            RandomStatePath: randomFile.Path,
            RandomStateSha256: randomFile.Sha256,
            RandomStateByteLength: randomFile.ByteLength,
            RandomStateStep: random.RandomStateStep,
            RandomStateFormatVersion: (int)random.FormatVersion,
            RandomStateRequired: true,
            RandomStateTopologySha256: random.TopologySha256,
            RandomStateLoraConfigurationSha256: random.LoraConfigurationSha256,
            TrialWeightsPath: trialPath,
            TrialWeightsSha256: Sha256Hex(trialWeights),
            TrialWeightsByteLength: trialWeights.LongLength,
            ExecutionProfile: profile);

        var written = CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile
            .WriteAndReadBack(address, baseline, artifact, config, DpoTrainer.ProductionOptimizerSettings);
        Assert.True(written.IsSuccess, written.ErrorMessage);
        return written.Value!.Manifest;
    }

    private static LlmModel ReopenContinuationFromDisk(
        string repositoryRoot, ModelConfig config, LoraConfig loraConfig,
        LoraPairRandomSeedAuthority authority, string resumedRoot, DpoBatch batch,
        out DpoTrainer resumed, bool checkRuntimeShapeGuards)
    {
        var address = RepositoryOwnedTrainingArtifactLayout.CreateModelTrainingAttemptAddress(
            repositoryRoot, CodeDocumentationRepositoryOwnedDpoDatasetAuthoring.CSharpDomainSlug,
            CodeDocumentationRepositoryOwnedDpoDatasetAuthoring.DesignPatternSlug,
            "disk-continuation", "v1", "disk-continuation:1").Value!;
        var reopenedManifest = CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile
            .OpenExisting(address);
        Assert.True(reopenedManifest.IsSuccess, reopenedManifest.ErrorMessage);
        var manifest = reopenedManifest.Value!.Manifest;
        // What was read from disk is a record of the current version with a real profile of the exact
        // material, not the former fourth version with empty fields.
        Assert.Equal(
            CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.CurrentFormatVersion,
            manifest.FormatVersion);
        Assert.Equal(DpoExactPairMaterial.Version, manifest.MaterialVersion);
        Assert.Equal(DpoExactPairMaterial.FramingVersion, manifest.FramingVersion);
        Assert.Equal(DpoExactPairMaterial.ObjectiveVersion, manifest.ObjectiveVersion);
        Assert.NotEmpty(manifest.AllowedParameterMap!);
        var savedReference = JsonSerializer.Deserialize<SavedReferenceIdentity>(
            File.ReadAllText(Path.Combine(repositoryRoot, "reference-identity.json")))!;
        var topologyHash = LoraRandomStateIdentity.ComputeTopologySha256(config, loraConfig, authority);
        var loraHash = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(loraConfig, authority);
        // The environment compatibility fingerprints belong only to this controlled
        // harness: the start service does not compare them with the state description.
        var fixtureSha = new string('a', 64);
        var startRequest = new CodeDocumentationRepositoryOwnedModelCheckpointStartRequest(
            repositoryRoot, address.DomainSlug, address.DesignPatternSlug,
            address.ModelIdSlug, address.ModelVersion, config,
            new RepositoryOwnedModelRuntimeCompatibility(
                TrainingSourceProvenance.Identify(config).Sha256,
                fixtureSha, fixtureSha, fixtureSha, fixtureSha, "disk-continuation-test"),
            RepositoryOwnedIncrementalTrainingColdStartPolicy.Denied,
            LoraConfig: loraConfig, AdapterSeedAuthority: authority);
        var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService
            .LoadTrainingAttemptCheckpoint(startRequest, address, manifest.DpoStepCount);
        Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
        var resumedPolicy = loaded.Value!.Model;
        var resumedReference = new LlmModel(config);
        var referenceTopologyPeer = new LlmModel(config);
        LoraApplicator.ApplyFreshSeededPair(
            referenceTopologyPeer,
            resumedReference,
            loraConfig,
            authority.RootInitializationSeed,
            authority.PolicyDropoutStreamDomain,
            authority.ReferenceDropoutStreamDomain);
        var trialValidation = CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinator
            .ValidateTrialCheckpointAgainstManifest(manifest, address, loaded.Value);
        Assert.True(trialValidation.IsSuccess, trialValidation.ErrorMessage);
        var referenceBytes = File.ReadAllBytes(Path.Combine(repositoryRoot, savedReference.Path));
        Assert.Equal(savedReference.ByteLength, referenceBytes.LongLength);
        Assert.Equal(savedReference.Sha256, Sha256Hex(referenceBytes));
        LoadCheckpoint(resumedReference, referenceBytes);
        foreach (var parameter in resumedReference.Parameters()) parameter.Value.RequiresGrad = false;
        var reopenedOptimizer =
            RepositoryOwnedDpoOptimizerStateFile.OpenExisting(
                address.AttemptRoot,
                manifest.OptimizerStateStep,
                manifest.OptimizerStateSha256);
        Assert.True(reopenedOptimizer.IsSuccess,
            reopenedOptimizer.ErrorMessage);
        Assert.Equal(manifest.OptimizerStateByteLength, reopenedOptimizer.Value!.OptimizerStateByteLength);
        var runtime = CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.MatchesRuntime(
            manifest, address, config, resumedPolicy.GetCheckpointParameterEntries()
                .Select(e => new AdamWParameterBinding(e.Key, e.Parameter)).ToArray(),
            DpoTrainer.ProductionOptimizerSettings, reopenedOptimizer.Value.State);
        Assert.True(runtime.IsSuccess, runtime.ErrorMessage);
        Assert.Equal(2, reopenedOptimizer.Value.State.FormatVersion);
        foreach (var entry in reopenedOptimizer.Value.State.Entries)
            Assert.Equal(resumedPolicy.GetCheckpointParameterEntries().Single(p => p.Key == entry.Key)
                .Parameter.Value.Shape.Dimensions, entry.Dimensions);
        if (checkRuntimeShapeGuards)
            AssertRuntimeShapeGuards(manifest, address, config, resumedPolicy,
                resumedReference, reopenedOptimizer.Value.State);
        var reopenedRandom = CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinator
            .OpenAndValidateExistingAttemptRandomState(config, loraConfig, authority, null,
                address, manifest, CancellationToken.None);
        Assert.True(reopenedRandom.IsSuccess,
            reopenedRandom.ErrorMessage);
        // The adapters of the restored model are taken from the installed places themselves.
        var canonicalLora = LoraApplicator.ValidateAndCanonicalize(loraConfig);
        var resumedAdapters = Enumerable.Range(0, resumedPolicy.Blocks.Count)
            .SelectMany(block => canonicalLora.TargetModules.Select(target =>
                (LoraLinear)resumedPolicy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        var resumedPair = new ContinuationPair(resumedPolicy, resumedReference, resumedAdapters);
        var resumedRecipient = CaptureRecipient(resumedPair, loraConfig);
        // The execution profile comes from the description read from disk and must
        // match the profile captured from the current packet and bindings.
        var profileFromDisk = DpoExecutionProfile.FromVerifiedManifest(
            manifest.MaterialVersion, manifest.FramingVersion, manifest.ObjectiveVersion,
            manifest.AllowedParameterMap!);
        Assert.True(profileFromDisk.Matches(
            DpoExecutionProfile.Capture(batch, resumedRecipient.Bindings)));
        // The proof of continuation is issued only after the canonical reading
        // from disk: its source is the path and the fingerprint of precisely this description.
        var manifestSha = reopenedManifest.Value.ManifestSha256;
        var proof = DpoContinuationProof.IssueVerified(
            profileFromDisk, reopenedOptimizer.Value.State, reopenedRandom.Value,
            address.RepositoryRoot + "|" + reopenedManifest.Value.ManifestRelativePath + "|" + manifestSha,
            () =>
            {
                var current = CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile
                    .OpenExisting(address);
                return current.IsSuccess && current.Value is not null &&
                    StringComparer.Ordinal.Equals(current.Value.ManifestSha256, manifestSha);
            });
        resumed = CreateExactContinuationTrainer(
            resumedPair, resumedRecipient, batch, resumedRoot, topologyHash, loraHash, proof, out _);
        Assert.True(resumed.TryRestoreContinuationState(reopenedRandom.Value, reopenedOptimizer.Value.State));
        return resumedPolicy;
    }

    private static void AssertRuntimeShapeGuards(
        CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifest manifest,
        RepositoryOwnedModelTrainingAttemptAddress address, ModelConfig config,
        LlmModel policy, LlmModel reference, AdamWPortableState state)
    {
        var bindings = policy.GetCheckpointParameterEntries()
            .Select(p => new AdamWParameterBinding(p.Key, p.Parameter)).ToArray();
        var changed = state.Entries.First(e => e.Dimensions.Count == 2 && e.Dimensions[0] != e.Dimensions[1]);
        var index = Array.FindIndex(bindings, b => b.Key == changed.Key);
        var weights = SaveCheckpoint(policy);
        var referenceWeights = SaveCheckpoint(reference);
        var bytes = state.ToBytes();
        var files = Directory.GetFiles(address.RepositoryRoot, "*", SearchOption.AllDirectories)
            .ToDictionary(p => p, File.ReadAllBytes);
        OperationResult<bool> Validate(AdamWParameterBinding[] candidates,
            CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifest? candidateManifest = null)
            => CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.MatchesRuntime(
                candidateManifest ?? manifest, address, config, candidates,
                DpoTrainer.ProductionOptimizerSettings, state);
        Assert.True(Validate(bindings).IsSuccess);
        Assert.True(bindings.Length > state.Entries.Count); // real sparse LoRA control
        var wrongShape = bindings.ToArray();
        wrongShape[index] = new AdamWParameterBinding(changed.Key, new Parameter(new Tensor(
            bindings[index].Parameter.Value.Data.ToArray(), new TensorShape(changed.Dimensions.Reverse().ToArray()))));
        Assert.Equal(changed.FirstMoment.Count, wrongShape[index].Parameter.Value.Data.Length);
        Assert.False(changed.Dimensions.SequenceEqual(wrongShape[index].Parameter.Value.Shape.Dimensions));
        var refused = Validate(wrongShape);
        Assert.False(refused.IsSuccess);
        Assert.Equal(CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.InvalidErrorCode, refused.ErrorCode);
        // A table of damaged binding sets. Each row has its own exact refusal
        // code: a violation of the identification of bindings gives the general comparison refusal, while
        // a missing permitted parameter gives a refusal by the map of permitted
        // parameters, because this map is checked before the shapes.
        foreach (var (reason, invalid, expectedErrorCode) in new (string, AdamWParameterBinding[], string)[]
        {
            ("тот же параметр добавлен дважды",
                bindings.Append(bindings[0]).ToArray(),
                CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.InvalidErrorCode),
            ("тот же параметр под чужим именем",
                bindings.Append(new AdamWParameterBinding("duplicate-parameter", bindings[0].Parameter)).ToArray(),
                CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.InvalidErrorCode),
            ("пустая привязка в списке",
                bindings.Append(null!).ToArray(),
                CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.InvalidErrorCode),
            ("привязка с пустым именем",
                bindings.Append(new AdamWParameterBinding("", new Parameter(new Tensor(new TensorShape(1))))).ToArray(),
                CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.InvalidErrorCode),
            ("разрешённый обучаемый параметр пропал из набора",
                bindings.Where(b => b.Key != changed.Key).ToArray(),
                DpoExecutionProfile.MismatchErrorCode)
        })
        {
            var result = Validate(invalid);
            Assert.False(result.IsSuccess, reason);
            Assert.Equal(expectedErrorCode, result.ErrorCode);
        }
        var legacy = Validate(bindings, manifest with { OptimizerStateFormatVersion = 1 });
        Assert.False(legacy.IsSuccess);
        Assert.Equal(CodeDocumentationRepositoryOwnedDpoTrainingOptimizerStateManifestFile.InvalidErrorCode, legacy.ErrorCode);
        Assert.Equal(weights, SaveCheckpoint(policy));
        Assert.Equal(referenceWeights, SaveCheckpoint(reference));
        Assert.Equal(bytes, state.ToBytes());
        Assert.Equal(files.Keys.Order(), Directory.GetFiles(address.RepositoryRoot, "*", SearchOption.AllDirectories).Order());
        foreach (var file in files) Assert.Equal(file.Value, File.ReadAllBytes(file.Key));
    }

    [Fact]
    public void RestoreOptimizerState_SameCountShapeMismatch_PreservesTrainedState()
    {
        var config = CreateTinyConfig();
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0.25f, TargetModules = ["q_proj"] };
        var authority = new LoraPairRandomSeedAuthority(994UL, "policy.step", "reference.step");
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(config, lora, authority);
        var configuration = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, authority);
        var policy = new LlmModel(config);
        var reference = new LlmModel(config);
        LoraApplicator.ApplyFreshSeededPair(policy, reference, lora, authority.RootInitializationSeed,
            authority.PolicyDropoutStreamDomain, authority.ReferenceDropoutStreamDomain);
        var root = CreateTemporaryDirectory("xiigen-dpo-shape-restore-");
        try
        {
            var trainer = CreateSeededTrainer(policy, reference, root, topology, configuration);
            // Three tokens score a position with two causal attention keys.
            // With only two tokens the scored first position has a singleton
            // softmax, so q_proj's gradient (and both moments) stays zero.
            var batch = CreateSinglePairBatch() with
            {
                ChosenIds = new Tensor([4f, 5f, 8f], new TensorShape(1, 3)),
                RejectedIds = new Tensor([6f, 7f, 9f], new TensorShape(1, 3)),
                ChosenMask = new Tensor([1f, 1f, 1f], new TensorShape(1, 3)),
                RejectedMask = new Tensor([1f, 1f, 1f], new TensorShape(1, 3))
            };
            trainer.Step(batch, 1);
            var state = trainer.ExportOptimizerState();
            Assert.True(state.Step > 0);
            Assert.Contains(state.Entries, e => e.FirstMoment.Any(v => v != 0f));
            var changed = state.Entries.First(e => e.Dimensions.Count == 2 &&
                e.Dimensions[0] != e.Dimensions[1] && e.FirstMoment.Any(v => v != 0f));
            var candidate = new AdamWPortableState(2, state.Step, state.Entries.Select(e =>
                new AdamWPortableParameterState(e.Key,
                    e == changed ? e.Dimensions.Reverse().ToArray() : e.Dimensions.ToArray(),
                    e.FirstMoment.ToArray(), e.SecondMoment.ToArray())).ToArray());
            var reopened = AdamWPortableState.FromBytes(candidate.ToBytes());
            Assert.NotNull(reopened);
            var modelBytes = new[] { SaveCheckpoint(policy), SaveCheckpoint(reference) };
            var models = new[] { policy, reference };
            var rng = models.Select(m => m.CaptureRandomState(topology, configuration, state.Step)).ToArray();
            var parameters = models.SelectMany(m => m.Parameters()).ToArray();
            var gradients = parameters.Select(p => p.Grad).ToArray();
            var gradientData = gradients.Select(g => g?.Data.ToArray()).ToArray();
            var flags = parameters.Select(p => p.Value.RequiresGrad).ToArray();
            Assert.False(trainer.TryRestoreOptimizerState(reopened));
            Assert.Equal(state.ToBytes(), trainer.ExportOptimizerState().ToBytes());
            for (var i = 0; i < models.Length; i++)
            {
                Assert.Equal(modelBytes[i], SaveCheckpoint(models[i]));
                Assert.Equal(rng[i].Entries, models[i].CaptureRandomState(topology, configuration, state.Step).Entries);
            }
            for (var i = 0; i < parameters.Length; i++)
            {
                Assert.Same(gradients[i], parameters[i].Grad);
                Assert.Equal(gradientData[i], parameters[i].Grad?.Data);
                Assert.Equal(flags[i], parameters[i].Value.RequiresGrad);
            }
        }
        finally
        {
            DeleteDirectoryIfExists(root);
            Assert.False(Directory.Exists(root));
        }
    }

    [Fact]
    public void PublicationFailureRestoresRngAndLeavesAcceptedParentUntouched()
    {
        var config = CreateTinyConfig();
        var loraConfig = new LoraConfig
        {
            Rank = 2,
            Alpha = 4f,
            Dropout = 0.25f,
            TargetModules = ["q_proj"]
        };
        var authority = new LoraPairRandomSeedAuthority(
            992UL,
            "policy.step",
            "reference.step");
        var topologyHash = LoraRandomStateIdentity.ComputeTopologySha256(
            config,
            loraConfig,
            authority);
        var loraHash = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(
            loraConfig,
            authority);
        var policy = new LlmModel(config);
        var reference = new LlmModel(config);
        LoraApplicator.ApplyFreshSeededPair(
            policy,
            reference,
            loraConfig,
            authority.RootInitializationSeed,
            authority.PolicyDropoutStreamDomain,
            authority.ReferenceDropoutStreamDomain);
        var checkpointRoot = CreateTemporaryDirectory("xiigen-dpo-rollback-");
        var beforePolicy = SaveCheckpoint(policy);
        var beforeRandom = policy.CaptureRandomState(topologyHash, loraHash, 0);
        try
        {
            var trainer = new DpoTrainer(
                policy,
                reference,
                checkpointRoot,
                DpoMutationAdmissionCapability.Issue(
                    new TestDpoMutationAdmissionLease()),
                captureRandomState: step => policy.CaptureRandomState(
                    topologyHash,
                    loraHash,
                    step),
                restoreRandomState: state => policy.RestoreRandomState(
                    state,
                    new LlmModelRandomStateIdentity(topologyHash, loraHash)),
                publicationObserver: new DpoTrainerPublicationObserver
                {
                    BeforePolicyFinalMove = _ => throw new InvalidOperationException(
                        "test publication failure")
                });

            Assert.Throws<InvalidOperationException>(() =>
                trainer.Step(CreateSinglePairBatch(), 1));

            Assert.Equal(beforePolicy, SaveCheckpoint(policy));
            var afterFailureRandom = policy.CaptureRandomState(
                topologyHash, loraHash, 0);
            Assert.Equal(
                beforeRandom.Entries[0].ConsumedCursor,
                afterFailureRandom.Entries[0].ConsumedCursor);
            Assert.Equal(beforeRandom.Entries[0], afterFailureRandom.Entries[0]);
            Assert.Empty(trainer.ExportOptimizerState().Entries);
            Assert.False(File.Exists(Path.Combine(
                checkpointRoot,
                DpoTrainer.BuildMetricsFileName(1))));
        }
        finally
        {
            DeleteDirectoryIfExists(checkpointRoot);
        }
    }

    internal static DpoTrainer CreateSeededTrainer(
        LlmModel policy,
        LlmModel reference,
        string checkpointDir,
        string topologyHash,
        string loraHash)
        => new(
            policy,
            reference,
            checkpointDir,
            DpoMutationAdmissionCapability.Issue(
                new TestDpoMutationAdmissionLease()),
            captureRandomState: step => policy.CaptureRandomState(
                topologyHash,
                loraHash,
                step),
            restoreRandomState: state => policy.RestoreRandomState(
                state,
                new LlmModelRandomStateIdentity(topologyHash, loraHash)));

    private static byte[] SaveCheckpoint(LlmModel model)
    {
        using var stream = new MemoryStream();
        model.SaveCheckpointToStream(stream);
        return stream.ToArray();
    }

    private static void LoadCheckpoint(LlmModel model, byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        model.LoadCheckpoint(stream);
    }

    private static RepositoryOwnedDpoRandomStateWriteReadback
        WriteRandomStateFile(
            string root,
            LlmModelRandomStateSnapshot state)
    {
        var path = Path.Combine(
            root,
            RepositoryOwnedDpoRandomStateFile.BuildFileName(
                state.RandomStateStep));
        var written = RepositoryOwnedDpoRandomStateFile.WriteCreateNew(
            path,
            state);
        Assert.True(written.IsSuccess, written.ErrorMessage);
        return written.Value!;
    }

    private sealed class TestDpoMutationAdmissionLease(Action? onAcquire = null) : IDpoMutationAdmissionIssuer
    {
        IDisposable IDpoMutationAdmissionIssuer
            .AcquireDpoTrainerMutationPermit()
        {
            onAcquire?.Invoke();
            return new CancellationTokenSource();
        }
    }
}
