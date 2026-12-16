// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text;
using System.Reflection;
using AgentInfrastructure;
using ContinuousLearning;
using LoRA;
using TransformerModel;
using TransformerModel.Config;

namespace LlmFromScratch.Tests;

public sealed class DpoPairTransactionRegressionTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        $"dpo-transaction-regressions-{Guid.NewGuid():N}");

    [Fact]
    public void MutationStartedWithoutExactStage_RequiresRecoveryAndRejectsConsumedRequest()
    {
        var store = Store("recovery");
        Assert.True(store.Add(Pair("BUG", "recovery-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        var seed = Seed(FileDpoPairStore.NoParentAdapterIdentity);
        using (var prepared = transaction.PrepareCandidate("BUG", seed).Value!)
            Assert.Null(prepared.ExistingArtifact);

        Assert.True(transaction.BeginMutation("BUG").IsSuccess);

        var retried = transaction.PrepareCandidate("BUG", seed);
        Assert.False(retried.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_RECOVERY_REQUIRED", retried.ErrorCode);

        var snapshot = transaction.Read().Value!;
        var pairs = snapshot.Pairs.Select(static value => value.Pair).ToArray();
        var content = DpoPairTrainingContentAuthority.Project(pairs).Value!;
        var admission = transaction.ValidateTeacherBatch(
            "BUG",
            content,
            pairs.Select(static value => value.TeacherProvenance).ToArray());
        Assert.False(admission.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_RECOVERY_REQUIRED", admission.ErrorCode);
    }

    [Fact]
    public void CandidateSeed_RejectsDifferentExactParentAdapterIdentity()
    {
        var store = Store("parent-identity");
        Assert.True(store.Add(Pair("BUG", "parent-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        using (transaction.PrepareCandidate("BUG", Seed(new string('b', 64))).Value!)
        {
        }

        var changed = transaction.PrepareCandidate(
            "BUG",
            Seed(new string('c', 64)));

        Assert.False(changed.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_INPUT_CHANGED", changed.ErrorCode);
    }

    [Fact]
    public void CandidateSeed_WithSupervisedCorrection_IsReturnedByDomainSnapshot()
    {
        var store = Store("supervised-correction-snapshot");
        Assert.True(store.Add(
            Pair("BUG", "correction-snapshot-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        var projection = Projection(Correction(0), Correction(3));

        // The batch declares four lessons, so the replacements of lessons 0 and 3 point
        // inside it; the declared size covers the numbers used.
        using (var prepared = transaction.PrepareCandidate(
            "BUG",
            Seed(
                FileDpoPairStore.NoParentAdapterIdentity,
                projection,
                trainingExamples: 4)).Value!)
        {
            Assert.Null(prepared.ExistingArtifact);
        }

        // The snapshot is read in the ordinary way: Read() parses anew the transaction file written
        // to disk and compares its fingerprint, so the returned seed is
        // the saved bytes, not a copy in memory.
        var domain = Assert.Single(transaction.Read().Value!.Domains);
        Assert.NotNull(domain.CandidateSeed);
        var stored = domain.CandidateSeed!.SupervisedProjection;
        Assert.NotNull(stored);
        // The original fingerprint of the batch before the replacements is saved and returned to the outside.
        Assert.Equal(projection.Version, stored!.Version);
        Assert.Equal(projection.OriginalBatchSha256, stored.OriginalBatchSha256);
        // The replacements came back whole and exactly in the order in which they were written.
        Assert.Equal(projection.Bindings, stored.Bindings);
        Assert.Equal(
            new[] { 0, 3 },
            stored.Bindings.Select(static value => value.ExampleOrdinal)
                .ToArray());
    }

    [Fact]
    public void CandidateSeed_RejectsReorderedSupervisedCorrections()
    {
        var store = Store("supervised-correction-order");
        Assert.True(store.Add(
            Pair("BUG", "correction-order-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        var first = Correction(0);
        var second = Correction(3);
        // In all three seeds of this check the batch declares four lessons,
        // so the numbers 0 and 3 lie inside the batch, and the subject of the check
        // remains precisely the order of the replacements, not whether they fall within the bounds.
        using (transaction.PrepareCandidate(
            "BUG",
            Seed(
                FileDpoPairStore.NoParentAdapterIdentity,
                Projection(first, second),
                trainingExamples: 4)).Value!)
        {
        }

        // The same set of replacements in the same order is the same seed, so
        // the preparation is repeated without a refusal.
        var same = transaction.PrepareCandidate(
            "BUG",
            Seed(
                FileDpoPairStore.NoParentAdapterIdentity,
                Projection(first, second),
                trainingExamples: 4));
        Assert.True(same.IsSuccess, same.ErrorMessage);
        same.Value!.Dispose();

        // The same two replacements in the reverse order are no longer the same seed: the order
        // of the replacements is part of the identity record, so the preparation is rejected
        // by the comparison of values, without an exception.
        var reordered = transaction.PrepareCandidate(
            "BUG",
            Seed(
                FileDpoPairStore.NoParentAdapterIdentity,
                Projection(second, first),
                trainingExamples: 4));

        Assert.False(reordered.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_CANDIDATE_INVALID", reordered.ErrorCode);
    }

    [Fact]
    public void CandidateSeed_RejectsSupervisedCorrectionBeyondDeclaredBatch()
    {
        var store = Store("supervised-correction-bound");
        Assert.True(store.Add(
            Pair("BUG", "correction-bound-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);

        // The batch declares three lessons, so its lessons have the numbers 0, 1 and 2.
        // A replacement of lesson number 3 points to the lesson right past the end of the batch: this
        // is exactly the boundary at which the record stops being reproducible.
        var beyond = transaction.PrepareCandidate(
            "BUG",
            Seed(
                FileDpoPairStore.NoParentAdapterIdentity,
                Projection(Correction(3)),
                trainingExamples: 3));

        // We release the lease if the preparation unexpectedly passed: otherwise
        // a failure of this check would come together with an extraneous error on
        // the lock file, and it would not be visible that the failure is proven by the comparison
        // of values. The expectation itself below does not change because of this.
        beyond.Value?.Dispose();

        Assert.False(beyond.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_CANDIDATE_INVALID", beyond.ErrorCode);

        // A positive control of the same replacement: with a batch of four lessons
        // number 3 is its last lesson, and the preparation passes. So the refusal
        // above is given precisely by the boundary of the batch, not by the presence of a replacement record.
        var inside = transaction.PrepareCandidate(
            "BUG",
            Seed(
                FileDpoPairStore.NoParentAdapterIdentity,
                Projection(Correction(3)),
                trainingExamples: 4));

        Assert.True(inside.IsSuccess, inside.ErrorMessage);
        inside.Value!.Dispose();
    }

    [Fact]
    public void CandidateSeed_WithoutSupervisedCorrection_KeepsOriginalSemantics()
    {
        var store = Store("supervised-correction-absent");
        Assert.True(store.Add(
            Pair("BUG", "correction-absent-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        var original = Seed(FileDpoPairStore.NoParentAdapterIdentity);
        using (transaction.PrepareCandidate("BUG", original).Value!)
        {
        }

        // A seed without the identity record is read as before: there is no projection
        // field, and the former fields are in place.
        var domain = Assert.Single(transaction.Read().Value!.Domains);
        Assert.NotNull(domain.CandidateSeed);
        Assert.Null(domain.CandidateSeed!.SupervisedProjection);
        Assert.Equal(
            original.TrainingExampleBatchSha256,
            domain.CandidateSeed.TrainingExampleBatchSha256);

        // A repeated preparation with the same seed is restored as before.
        var repeated = transaction.PrepareCandidate("BUG", original);
        Assert.True(repeated.IsSuccess, repeated.ErrorMessage);
        Assert.Null(repeated.Value!.ExistingArtifact);
        repeated.Value.Dispose();

        // An already written first-edition seed does not turn into a corrected one
        // retroactively: a seed with the identity record is a different input.
        var corrected = transaction.PrepareCandidate(
            "BUG",
            Seed(
                FileDpoPairStore.NoParentAdapterIdentity,
                Projection(Correction(0))));

        Assert.False(corrected.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_INPUT_CHANGED", corrected.ErrorCode);
    }

    [Fact]
    public async Task Trainer_WithAdmittedCorrection_SeedsCandidateWithSupervisedProjection()
    {
        // The real training harness: a tiny model, a vocabulary and an adapter
        // directory. Without it the trainer does not get to the writing of a candidate. The model
        // window is taken with a margin: the vocabulary of the harness splits the text almost
        // byte by byte, so with the default window the training row does not fit, and
        // the trainer refuses even before the candidate is prepared, that is, before
        // the place being checked.
        using var fixture = new TinyTrainingFixtureCL(contextLength: 128);
        var store = Store("trainer-correction-projection");
        // A correction pair: the former answer of the model lies in the rejected side,
        // the correction in the chosen one.
        Assert.True(store.Add(
            Pair("BUG", "trainer-correction-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        // The pair number is taken from the transaction snapshot: the origin of the corrected lesson
        // must name the very pair that permitted the replacement.
        var storedPair = Assert.Single(transaction.Read().Value!.Pairs);
        // The answer of the lesson repeats the rejected text of the pair verbatim: this is the very
        // collision on which the product must assemble a projection record.
        var staleLesson = fixture.Example(
            "BUG",
            storedPair.Pair.Prompt,
            storedPair.Pair.Rejected);

        var result = await ((ITransactionalIncrementalTrainer)new IncrementalTrainer(
                new DpoTransactionNullStorage(),
                fixture.CreateFactory(),
                CorrectionAdmissionAuthority(),
                new RefusingDpoExecutorForSeedCheck(),
                new InertSupervisedStepExecutorForSeedCheck(),
                fixture.AdapterDirectory))
            .TrainTransactionAsync(
                "BUG",
                [staleLesson],
                [storedPair.Pair],
                transaction,
                CancellationToken.None);

        // The run stops at the preference comparison step: there is no real
        // training in this check. The candidate record is already on disk
        // by this moment, because the product prepares it BEFORE training starts.
        Assert.False(result.IsSuccess);
        Assert.Equal(RefusingDpoExecutorForSeedCheck.RefusalCode, result.ErrorCode);
        // The snapshot is read in the ordinary way: the transaction file is parsed anew, so
        // the saved bytes are checked, not a copy in memory.
        var domain = Assert.Single(transaction.Read().Value!.Domains);
        Assert.NotNull(domain.CandidateSeed);
        var projection = domain.CandidateSeed!.SupervisedProjection;
        // The main point of this check: on the corrected path the product really
        // passed the projection and did not leave the field empty.
        Assert.NotNull(projection);
        // The contract version is taken from the owner of the parsing, not typed anew.
        Assert.Equal(
            DpoSupervisedCorrectionProjection.Version,
            projection!.Version);
        // The fingerprint of the batch before the replacements is canonical: 64 lowercase characters.
        Assert.True(
            TrainingSourceProvenance.IsCanonicalSha256(
                projection.OriginalBatchSha256),
            projection.OriginalBatchSha256);
        // There is one replacement, and it points to lesson number 0, the only one in the batch.
        var binding = Assert.Single(projection.Bindings);
        Assert.Equal(0, binding.ExampleOrdinal);
        // The replacement names the pair that permitted it.
        Assert.Equal(storedPair.PairId, binding.TransactionPairId);
        // The fingerprints of both answer texts: the former rejected one and the new chosen one.
        Assert.Equal(
            Sha256Hex(storedPair.Pair.Rejected),
            binding.OriginalResponseSha256);
        Assert.Equal(
            Sha256Hex(storedPair.Pair.Chosen),
            binding.CorrectedResponseSha256);

        // The boundary of the replacement number in its product form. The seed taken is exactly the one
        // that the product wrote, and one value is changed in it: the number of the
        // replaced lesson is moved beyond the declared size of the batch. This cannot be checked
        // on an already started transaction: it would demand recovery without ever
        // getting to the parsing of the seed, so a clean transaction is taken.
        var boundStore = Store("trainer-correction-bound");
        Assert.True(boundStore.Add(
            Pair("BUG", "trainer-correction-bound-request")).IsSuccess);
        var boundTransaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            boundStore.PrepareTransaction(["BUG"]).Value);
        var productSeed = domain.CandidateSeed;
        // The batch declares one lesson, so its only lesson has number 0.
        // A number equal to the size of the batch points to the lesson right past its end.
        var beyond = boundTransaction.PrepareCandidate(
            "BUG",
            productSeed with
            {
                SupervisedProjection = projection with
                {
                    Bindings =
                    [
                        binding with
                        {
                            ExampleOrdinal = productSeed.TrainingExamples,
                        },
                    ],
                },
            });

        // We release the lease if the preparation unexpectedly passed: otherwise the failure
        // would come together with an extraneous error on the lock file.
        beyond.Value?.Dispose();
        Assert.False(beyond.IsSuccess);
        Assert.Equal("DPO_TRANSACTION_CANDIDATE_INVALID", beyond.ErrorCode);

        // A positive control: the same product seed without a single edit
        // is accepted. So the refusal above was given precisely by the boundary of the batch, not by the
        // mere presence of a replacement record.
        var inside = boundTransaction.PrepareCandidate("BUG", productSeed);
        Assert.True(inside.IsSuccess, inside.ErrorMessage);
        inside.Value!.Dispose();
    }

    [Fact]
    public async Task Trainer_WithoutAdmittedCorrection_KeepsSeedWithoutSupervisedProjection()
    {
        // The same harness with the same margin of the model window and the same ordinary
        // caller as in the check above: only the answer of the lesson differs.
        using var fixture = new TinyTrainingFixtureCL(contextLength: 128);
        var store = Store("trainer-correction-absent");
        Assert.True(store.Add(
            Pair("BUG", "trainer-absent-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        var storedPair = Assert.Single(transaction.Read().Value!.Pairs);
        // The answer of the lesson does NOT repeat the rejected text: there is no collision, so
        // the ordinary path must stay as it was.
        var ordinaryLesson = fixture.Example(
            "BUG",
            storedPair.Pair.Prompt,
            "ответ без столкновения");

        var result = await ((ITransactionalIncrementalTrainer)new IncrementalTrainer(
                new DpoTransactionNullStorage(),
                fixture.CreateFactory(),
                CorrectionAdmissionAuthority(),
                new RefusingDpoExecutorForSeedCheck(),
                new InertSupervisedStepExecutorForSeedCheck(),
                fixture.AdapterDirectory))
            .TrainTransactionAsync(
                "BUG",
                [ordinaryLesson],
                [storedPair.Pair],
                transaction,
                CancellationToken.None);

        // The run is again stopped at the preference comparison step, while the seed is already
        // written: it is precisely the seed that is checked.
        Assert.False(result.IsSuccess);
        Assert.Equal(RefusingDpoExecutorForSeedCheck.RefusalCode, result.ErrorCode);
        var domain = Assert.Single(transaction.Read().Value!.Domains);
        Assert.NotNull(domain.CandidateSeed);
        // Preservation of the former meaning: on the ordinary path the projection is still
        // empty, so the seed is read as a first-edition record.
        Assert.Null(domain.CandidateSeed!.SupervisedProjection);

        // And the former candidate record matches as before: the same seed is accepted in a clean
        // transaction, and a repeat with the same seed is restored without
        // a refusal and without a finished adapter.
        var replayStore = Store("trainer-correction-absent-replay");
        Assert.True(replayStore.Add(
            Pair("BUG", "trainer-absent-replay-request")).IsSuccess);
        var replayTransaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            replayStore.PrepareTransaction(["BUG"]).Value);
        var first = replayTransaction.PrepareCandidate(
            "BUG",
            domain.CandidateSeed);
        Assert.True(first.IsSuccess, first.ErrorMessage);
        first.Value!.Dispose();
        var repeated = replayTransaction.PrepareCandidate(
            "BUG",
            domain.CandidateSeed);
        Assert.True(repeated.IsSuccess, repeated.ErrorMessage);
        Assert.Null(repeated.Value!.ExistingArtifact);
        repeated.Value.Dispose();
    }

    [Fact]
    public async Task CorrectedCandidate_RestoresByStoredVersion_AndRefusesUnknownVersion()
    {
        // The same training harness and the same ordinary caller as in the accepted
        // filling check: the model window has a margin, otherwise the trainer would refuse
        // even before the candidate is written.
        using var fixture = new TinyTrainingFixtureCL(contextLength: 128);
        var store = Store("corrected-restore-source");
        Assert.True(store.Add(
            Pair("BUG", "corrected-restore-request")).IsSuccess);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction(["BUG"]).Value);
        var storedPair = Assert.Single(transaction.Read().Value!.Pairs);
        // The answer of the lesson repeats the rejected text of the pair verbatim: this is the very
        // corrected lesson on which the product assembles a replacement record.
        var staleLesson = fixture.Example(
            "BUG",
            storedPair.Pair.Prompt,
            storedPair.Pair.Rejected);

        var trained = await ((ITransactionalIncrementalTrainer)new IncrementalTrainer(
                new DpoTransactionNullStorage(),
                fixture.CreateFactory(),
                CorrectionAdmissionAuthority(),
                new RefusingDpoExecutorForSeedCheck(),
                new InertSupervisedStepExecutorForSeedCheck(),
                fixture.AdapterDirectory))
            .TrainTransactionAsync(
                "BUG",
                [staleLesson],
                [storedPair.Pair],
                transaction,
                CancellationToken.None);

        // The run stops at the preference comparison step: there is no real
        // training here, and the seed is already written to disk by this moment.
        Assert.False(trained.IsSuccess);
        Assert.Equal(RefusingDpoExecutorForSeedCheck.RefusalCode, trained.ErrorCode);
        // The snapshot is read in the ordinary way, so the seed below is the saved
        // bytes, parsed anew from the transaction file.
        var sourceDomain = Assert.Single(transaction.Read().Value!.Domains);
        var productSeed = sourceDomain.CandidateSeed;
        Assert.NotNull(productSeed);
        var productProjection = productSeed!.SupervisedProjection;
        Assert.NotNull(productProjection);
        // The version in the record is taken from the owner of the replacement parsing, not typed in
        // the check: it is by this version that the choice of behaviour will go further on.
        Assert.Equal(
            DpoSupervisedCorrectionProjection.Version,
            productProjection!.Version);

        // Bringing the candidate to a finished artifact is done in a clean transaction:
        // the original one has already begun the data mutation and would demand recovery
        // without getting to the parsing of the seed.
        var restoreStore = Store("corrected-restore-target");
        Assert.True(restoreStore.Add(
            Pair("BUG", "corrected-restore-target-request")).IsSuccess);
        var restoreTransaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            restoreStore.PrepareTransaction(["BUG"]).Value);
        var artifact = CompleteCandidate(restoreTransaction, productSeed);

        // The main point of this check: a repeated preparation with the same seed
        // restores the same finished candidate and does not train it anew.
        var restored = restoreTransaction.PrepareCandidate("BUG", productSeed);
        Assert.True(restored.IsSuccess, restored.ErrorMessage);
        using (var reservation = restored.Value!)
        {
            Assert.NotNull(reservation.ExistingArtifact);
            // The same adapter file and the same fingerprint of it: the already
            // accepted bytes came back, and no new ones appeared.
            Assert.Equal(
                artifact.AdapterPath,
                reservation.ExistingArtifact!.AdapterPath);
            Assert.Equal(
                artifact.Provenance.AdapterSha256,
                reservation.ExistingArtifact.Provenance.AdapterSha256);
        }

        // The negative case within the permissible bounds: exactly one
        // value changes, the version name of the replacement contract, and it changes at the
        // boundary being checked, that is, in the transaction SAVED on disk. The input
        // of the request below stays the same and supported, so the check of the
        // declared seed will pass, and only the check of the
        // saved seed of the domain can refuse: EnsureRestorableCandidateSeed(current.Seed)
        // in the product file 14.ContinuousLearning/Feedback/FileDpoPairStore.Transactions.cs.
        // This is precisely the guard that must refuse; the check of the declared
        // seed EnsureRestorableCandidateSeed(seed) stands earlier in the same place and
        // must let an unchanged input through.
        var storedPath = Assert.Single(Directory.EnumerateFiles(
            Path.Combine(_root, "corrected-restore-target"),
            "*.dpo-transaction.json"));
        var storedBytes = RewriteStoredSeedProjectionVersion(
            storedPath,
            DpoSupervisedCorrectionProjection.Version,
            DpoSupervisedCorrectionProjection.Version + "-next");

        // The opening goes by the ordinary reading path of the product: the same public candidate
        // preparation method and the same unchanged seed of the request.
        var unknownVersion = restoreTransaction.PrepareCandidate(
            "BUG",
            productSeed);

        // We release the lease if the preparation unexpectedly passed: otherwise the failure
        // would come together with an extraneous error on the lock file.
        unknownVersion.Value?.Dispose();
        Assert.False(unknownVersion.IsSuccess);
        // The refusal names precisely the unknown version of the saved record, not
        // a damaged file, not a changed input and not a demand for
        // recovery: on a record it does not understand the product refuses to continue
        // deliberately.
        Assert.Equal(
            "DPO_TRANSACTION_SUPERVISED_PROJECTION_VERSION_UNSUPPORTED",
            unknownVersion.ErrorCode);

        // We return to the saved transaction its own bytes: the former
        // positive control below is reused and must go by the very
        // record that the product wrote.
        File.WriteAllBytes(storedPath, storedBytes);

        // A positive control after the refusal: the same product seed without a single
        // edit restores the same candidate again. So the refusal above was given
        // precisely by the recorded version name, not by the presence of a replacement record.
        var again = restoreTransaction.PrepareCandidate("BUG", productSeed);
        Assert.True(again.IsSuccess, again.ErrorMessage);
        using var repeated = again.Value!;
        Assert.NotNull(repeated.ExistingArtifact);
        Assert.Equal(
            artifact.Provenance.AdapterSha256,
            repeated.ExistingArtifact!.Provenance.AdapterSha256);
    }

    [Fact]
    public void PrepareTransaction_FiltersUnroutablePairsBeforeBoundedSelection()
    {
        var store = Store("routing");
        Assert.True(store.Add(Pair("ORPHAN", "orphan-request")).IsSuccess);
        Assert.True(store.Add(Pair("BUG", "bug-request")).IsSuccess);

        var prepared = store.PrepareTransaction(["BUG"]);

        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);
        var transaction = Assert.IsType<FileDpoPairStore.TransactionHandle>(
            prepared.Value);
        var selected = Assert.Single(transaction.Read().Value!.Pairs);
        Assert.Equal("BUG", selected.Pair.Domain);
        var pending = Assert.Single(store.GetAll().Value!);
        Assert.Equal("ORPHAN", pending.Domain);
    }

    [Fact]
    public void FullPendingPairCapacity_CanStillReserveTransactionForDrain()
    {
        var store = new FileDpoPairStore(
            Path.Combine(_root, "capacity"),
            maximumRecordCount: 1);
        Assert.True(store.Add(Pair("BUG", "capacity-request")).IsSuccess);

        var prepared = store.PrepareTransaction(["BUG"]);

        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);
        Assert.NotNull(prepared.Value);
        Assert.Empty(store.GetAll().Value!);
    }

    [Fact]
    public void ReplayLedgerCapacity_IsReservedBeforeNewAdmission()
    {
        Assert.True(FileDpoPairStore.HasReplayLedgerEntryCapacity(
            FileDpoPairStore.MaximumReplayLedgerEntryCount - 1,
            requestedEntryCount: 1));
        Assert.False(FileDpoPairStore.HasReplayLedgerEntryCapacity(
            FileDpoPairStore.MaximumReplayLedgerEntryCount,
            requestedEntryCount: 1));
        Assert.False(FileDpoPairStore.HasReplayLedgerEntryCapacity(
            FileDpoPairStore.MaximumReplayLedgerEntryCount - 1,
            requestedEntryCount: 2));
    }

    [Fact]
    public void CandidatePreparation_ReservesLargerFutureDurableState()
    {
        var pair = Pair("BUG", "future-capacity-request");
        var seed = Seed(FileDpoPairStore.NoParentAdapterIdentity);
        var baseline = Store("future-capacity-baseline");
        Assert.True(baseline.Add(pair).IsSuccess);
        var baselineTransaction = Assert.IsType<
            FileDpoPairStore.TransactionHandle>(
            baseline.PrepareTransaction(["BUG"]).Value);
        using (var prepared = baselineTransaction.PrepareCandidate("BUG", seed).Value!)
        {
        }
        var candidatePreparedPath = Assert.Single(Directory.EnumerateFiles(
            Path.Combine(_root, "future-capacity-baseline"),
            "*.dpo-transaction.json"));
        var candidatePreparedLength = new FileInfo(candidatePreparedPath).Length;

        var constrained = new FileDpoPairStore(
            Path.Combine(_root, "future-capacity-constrained"),
            maximumTransactionRecordBytesForTesting: candidatePreparedLength);
        Assert.True(constrained.Add(pair).IsSuccess);
        var constrainedTransaction = Assert.IsType<
            FileDpoPairStore.TransactionHandle>(
            constrained.PrepareTransaction(["BUG"]).Value);

        var rejected = constrainedTransaction.PrepareCandidate("BUG", seed);

        Assert.False(rejected.IsSuccess);
        Assert.Equal("DPO_PAIR_STORE_CAPACITY", rejected.ErrorCode);
        var domain = Assert.Single(constrainedTransaction.Read().Value!.Domains);
        Assert.Equal(
            FileDpoPairStore.DpoTransactionDomainState.Prepared,
            domain.State);
        Assert.False(constrainedTransaction.Read().Value!.MutationStarted);
    }

    [Fact]
    public void PublishedTransaction_RestartRetainsReplayLedgerAndCandidate()
    {
        var pair = Pair("BUG", "lifecycle-request");
        var store = Store("lifecycle-pairs");
        var transaction = PrepareTransaction(store, pair);
        var artifact = CompleteCandidate(transaction);
        var adapter = Adapter(transaction, artifact);
        var registry = new DomainModelRegistry(
            new DpoTransactionNullStorage(),
            Path.Combine(_root, "lifecycle-registry"));

        var published = ((IDpoRegistryPublicationTransaction)registry)
            .PublishBatchAndCommit(
                [adapter],
                durable =>
                {
                    var exact = durable.Single();
                    var recorded = transaction.RecordPublished(
                        exact.Domain,
                        exact.Provenance!);
                    return recorded.IsSuccess
                        ? transaction.CommitDrain()
                        : recorded;
                });

        Assert.True(published.IsSuccess, published.ErrorMessage);
        Assert.True(File.Exists(artifact.AdapterPath));
        var restarted = Store("lifecycle-pairs");
        var pairId = restarted.Add(pair);
        Assert.True(pairId.IsSuccess, pairId.ErrorMessage);
        Assert.Empty(restarted.GetAll().Value!);
        var duplicateRequest = restarted.Add(
            Pair("BUG", "lifecycle-request", "-different-content"));
        Assert.False(duplicateRequest.IsSuccess);
        Assert.Equal(
            LegalTrainingTeacherAdmissionAuthority.DuplicateRequestIdErrorCode,
            duplicateRequest.ErrorCode);
        using var ledger = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(
            _root,
            "lifecycle-pairs",
            ".dpo-replay-ledger.json")));
        var entry = Assert.Single(
            ledger.RootElement.GetProperty("entries").EnumerateArray());
        Assert.Equal(pairId.Value, entry.GetProperty("pairId").GetString());
        Assert.Equal(
            pair.TeacherProvenance!.RequestId,
            entry.GetProperty("requestId").GetString());
        Assert.Equal(
            pair.TeacherProvenance.TrainingContentSha256,
            entry.GetProperty("contentSha256").GetString());
        Assert.NotNull(new DomainModelRegistry(
                new DpoTransactionNullStorage(),
                Path.Combine(_root, "lifecycle-registry"))
            .GetAdapter("BUG").Value);
    }

    [Fact]
    public void InterruptedCompaction_IdempotentRetryConverges()
    {
        var interrupt = 1;
        var pairRoot = Path.Combine(_root, "compaction-retry-pairs");
        var store = new FileDpoPairStore(
            pairRoot,
            afterReplayLedgerWrittenBeforePairCompactionForTesting: () =>
            {
                if (Interlocked.Exchange(ref interrupt, 0) == 1)
                    throw new IOException("Injected compaction interruption.");
            });
        var pair = Pair("BUG", "compaction-retry-request");
        var transaction = PrepareTransaction(store, pair);
        var artifact = CompleteCandidate(transaction);
        var adapter = Adapter(transaction, artifact);
        var registry = new DomainModelRegistry(
            new DpoTransactionNullStorage(),
            Path.Combine(_root, "compaction-retry-registry"));

        var interrupted = ((IDpoRegistryPublicationTransaction)registry)
            .PublishBatchAndCommit(
                [adapter],
                durable =>
                {
                    var exact = durable.Single();
                    var recorded = transaction.RecordPublished(
                        exact.Domain,
                        exact.Provenance!);
                    return recorded.IsSuccess
                        ? transaction.CommitDrain()
                        : recorded;
                });

        Assert.False(interrupted.IsSuccess);
        Assert.True(File.Exists(Path.Combine(
            pairRoot,
            ".dpo-replay-ledger.json")));
        Assert.Single(Directory.EnumerateFiles(
            pairRoot,
            "*.dpo-transaction.json"));
        Assert.True(File.Exists(artifact.AdapterPath));

        var retry = transaction.CommitDrain();

        Assert.True(retry.IsSuccess, retry.ErrorMessage);
        Assert.Empty(Directory.EnumerateFiles(
            pairRoot,
            "*.dpo-transaction.json"));
        Assert.True(File.Exists(artifact.AdapterPath));
        var restarted = new FileDpoPairStore(pairRoot);
        Assert.True(restarted.Add(pair).IsSuccess);
        Assert.Empty(restarted.GetAll().Value!);
    }

    [Fact]
    public void SchemaV3AdapterTransaction_RemainsReadableAsAdapterPublication()
    {
        var root = Path.Combine(_root, "schema-v3-adapter");
        var store = new FileDpoPairStore(root);
        var transaction = PrepareTransaction(
            store,
            Pair("BUG", "schema-v3-request"));
        var path = Assert.Single(Directory.EnumerateFiles(
            root,
            "*.dpo-transaction.json"));
        var json = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        json["schemaVersion"] = 3;
        json.Remove("kind");
        json.Remove("externalConsumption");
        foreach (var pair in json["pairs"]!.AsArray())
        {
            var value = pair!.AsObject();
            value.Remove("groupId");
            value.Remove("groupOrdinal");
            value.Remove("groupRole");
        }
        foreach (var request in json["requests"]!.AsArray())
        {
            var value = request!.AsObject();
            value.Remove("groupId");
            value.Remove("pairIds");
            value.Remove("contentSha256s");
        }
        RewriteHistoricalPreparedTransaction(path, json, atomicGroup: false);

        var resumed = new FileDpoPairStore(root).PrepareTransaction(["BUG"]);

        Assert.True(resumed.IsSuccess, resumed.ErrorMessage);
        Assert.Equal(transaction.TransactionId, resumed.Value!.TransactionId);
        Assert.Equal(
            FileDpoPairStore.DpoTransactionState.Prepared,
            resumed.Value.Read().Value!.State);
    }

    [Fact]
    public void ReplaySchemaV1_RemainsReadableAndReservesExactPair()
    {
        var root = Path.Combine(_root, "replay-v1");
        var store = new FileDpoPairStore(root);
        var pair = Pair("BUG", "replay-v1-request");
        var pairId = store.Add(pair).Value!;
        var replay = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["entries"] = new JsonArray
            {
                new JsonObject
                {
                    ["pairId"] = pairId,
                    ["requestId"] = pair.TeacherProvenance!.RequestId,
                    ["contentSha256"] =
                        pair.TeacherProvenance.TrainingContentSha256,
                },
            },
            ["recordSha256"] = string.Empty,
        };
        RewriteHashedJson(
            Path.Combine(root, ".dpo-replay-ledger.json"),
            replay);

        var prepared = new FileDpoPairStore(root).PrepareTransaction(["BUG"]);

        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);
        Assert.Null(prepared.Value);
    }

    [Fact]
    public void LegacyFixture_DoesNotCallCurrentTransactionHasher()
    {
        var fixture = typeof(DpoPairTransactionRegressionTests).GetMethod(
            nameof(RewriteHistoricalPreparedTransaction),
            BindingFlags.Static | BindingFlags.NonPublic)!;
        var productionHasher = typeof(FileDpoPairStore).GetMethod(
            "Compute" + "TransactionRecordSha256",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        var il = fixture.GetMethodBody()!.GetILAsByteArray()!;
        var token = BitConverter.GetBytes(productionHasher.MetadataToken);

        Assert.False(ContainsBytes(il, token));
        Assert.DoesNotContain(
            "Compute" + "TransactionRecordSha256",
            LoadedStrings(fixture));
    }

    private FileDpoPairStore Store(string name)
        => new(Path.Combine(_root, name));

    private FileDpoPairStore.TransactionHandle PrepareTransaction(
        FileDpoPairStore store,
        DpoPair pair)
    {
        Assert.True(store.Add(pair).IsSuccess);
        return Assert.IsType<FileDpoPairStore.TransactionHandle>(
            store.PrepareTransaction([pair.Domain]).Value);
    }

    private static TrainedAdapterArtifact CompleteCandidate(
        FileDpoPairStore.TransactionHandle transaction,
        // With which seed to bring the candidate to a finished artifact. The default is
        // the former first-edition seed, so all the former calls of this
        // helper stay exactly the same. The check of restoring the
        // corrected batch passes here the seed written by the product.
        FileDpoPairStore.CandidateProvenanceSeed? candidateSeed = null)
    {
        var seed = candidateSeed ?? Seed(FileDpoPairStore.NoParentAdapterIdentity);
        var prepared = transaction.PrepareCandidate("BUG", seed);
        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);
        // The file stream is closed inside the helper method before the data mutation
        // begins, but we hold the reservation of the candidate itself until the end of
        // the operation.
        using var reservation = prepared.Value!;
        var model = new LlmModel(ModelConfiguration());
        _ = LoraApplicator.Apply(model, LoraConfiguration());
        SaveAdapterCheckpointOwnerOnly(model, reservation.StagingPath);
        Assert.True(transaction.BeginMutation("BUG").IsSuccess);
        var completed = transaction.CompleteCandidate("BUG");
        Assert.True(completed.IsSuccess, completed.ErrorMessage);
        return completed.Value!;
    }

    private static ModelAdapter Adapter(
        FileDpoPairStore.TransactionHandle transaction,
        TrainedAdapterArtifact artifact)
    {
        var domain = Assert.Single(transaction.Read().Value!.Domains);
        return new ModelAdapter(
            domain.Domain,
            artifact.AdapterPath,
            domain.TrainingExamples,
            domain.TrainedAt,
            artifact.Provenance);
    }

    private static FileDpoPairStore.CandidateProvenanceSeed Seed(
        string parentAdapterIdentity,
        FileDpoPairStore.SupervisedProjectionIdentity? supervisedProjection = null,
        // How many lessons the batch of this seed declares. The replacement numbers in the
        // identity record point to lessons inside this batch,
        // so the checks with a replacement of lesson number 3 declare a size of no less
        // than four. The default is the former single lesson.
        int trainingExamples = 1)
    {
        var manifest = TrainingSourceProvenance.BuildManifest(
            [TrainingSourceProvenance.CreateSourceId(
                "tests/dpo-transaction",
                "exact supervised bytes")]).Value!;
        var model = TrainingSourceProvenance.Identify(ModelConfiguration());
        var lora = TrainingSourceProvenance.Identify(LoraConfiguration());
        return new FileDpoPairStore.CandidateProvenanceSeed(
            manifest,
            parentAdapterIdentity,
            new string('d', 64),
            new string('e', 64),
            model,
            lora,
            // The declared batch size: it is also the upper bound of the lesson numbers
            // in a replacement, so it is taken from the parameter, not from a literal.
            trainingExamples,
            new string('f', 64),
            // Without the identity record of the projection the seed stays the former one,
            // of the first edition; the checks of a corrected batch pass the record explicitly.
            supervisedProjection);
    }

    private static FileDpoPairStore.SupervisedProjectionIdentity Projection(
        params DpoSupervisedCorrectionBinding[] bindings)
        // The identity record of the corrected batch: the version of the projection contract,
        // the fingerprint of the batch before the replacements and the replacements themselves in the given order.
        => new("dpo-sft-correction-v1", new string('7', 64), bindings);

    private static DpoSupervisedCorrectionBinding Correction(int exampleOrdinal)
        // One replacement: the position of the lesson, the former and the derived sources, the pair
        // that permitted it, and the fingerprints of both answer texts.
        => new(
            exampleOrdinal,
            TrainingSourceProvenance.CreateSourceId(
                "tests/dpo-transaction",
                $"stale answer {exampleOrdinal}"),
            TrainingSourceProvenance.CreateSourceId(
                $"dpo-sft-correction-v1:tests/dpo-transaction:{exampleOrdinal}",
                $"corrected answer {exampleOrdinal}"),
            $"pair-{exampleOrdinal}",
            new string('9', 64),
            Sha256Hex($"stale answer {exampleOrdinal}"),
            Sha256Hex($"corrected answer {exampleOrdinal}"));

    private static string Sha256Hex(string value)
        // The canonical fingerprint of a text in the same form in which the store
        // checks it: 64 lowercase characters.
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();

    private static ModelConfig ModelConfiguration() => new()
    {
        VocabSize = 256,
        ContextLen = 16,
        HiddenDim = 8,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 16,
    };

    private static LoraConfig LoraConfiguration() => new()
    {
        Rank = 2,
        Alpha = 4f,
        Dropout = 0.05f,
        TargetModules = ["q_proj", "v_proj"],
    };

    private static DpoPair Pair(
        string domain,
        string requestId,
        string promptSuffix = "")
    {
        var pair = new DpoPair(
            $"prompt-{requestId}{promptSuffix}",
            "chosen",
            "rejected",
            domain,
            DateTimeOffset.UnixEpoch)
        {
            TeacherProvenance = new TrainingTeacherProvenance(
                TrainingTeacherSourceKind.ExternalTeacherOutput,
                OpenWeightTeacherFamily.Qwen,
                TrainingTeacherAccessMode.LocalHostedOpenWeight,
                TrainingTeacherHostingProvider.Ollama,
                "qwen3.5:9b",
                new string('a', 64),
                TrainingTeacherModelLicense.Apache20,
                ProviderTermsChecked: false,
                ProviderTermsAllowTraining: false,
                ClosedProprietaryModel: false,
                TeacherOutputUsedForTraining: true,
                requestId,
                InvocationCount: 1)
            {
                ModelArtifactDigestKind =
                    LegalTrainingTeacherAdmissionAuthority
                        .OllamaModelLayerSha256DigestKind,
                ModelArtifactDigest = new string('1', 64),
            },
            GovernanceDecision = new TrainingDataGovernanceDecision(
                true,
                false,
                [$"sha256:{new string('2', 64)}"]),
        };
        var bound = DpoPairTrainingContentAuthority.Bind(pair);
        Assert.True(bound.IsSuccess, bound.ErrorMessage);
        var boundPair = bound.Value!;
        return boundPair with
        {
            ChosenAuthorship = new DpoPairSideAuthorship(
                DPO.Models.DpoPairSideAuthorKind.OpenTeacher,
                boundPair.TeacherProvenance),
            RejectedAuthorship = new DpoPairSideAuthorship(
                DPO.Models.DpoPairSideAuthorKind.LocalModel),
        };
    }

    private static ServerOwnedLegalTrainingTeacherAdmissionAuthority
        CorrectionAdmissionAuthority()
    {
        // The server policy for the same teacher passport that Pair(...) puts in
        // above: the same local model, the same fingerprint of the layer of its file and the same
        // reference to the retention policy. Without a match the pair would not be admitted to
        // training, and the product would not get to the writing of a candidate.
        var configuration = ContinuousLearningTp1DpoConfiguration.Create(
            "qwen3.5:9b",
            new string('a', 64),
            new string('1', 64),
            LegalTrainingTeacherAdmissionAuthority.MaxBatchRows,
            $"sha256:{new string('2', 64)}",
            $"sha256:{new string('3', 64)}",
            Enumerable.Range(1, 32).Select(static value => (byte)value).ToArray(),
            StableDpoTrainingExecutor.DefaultDpoStepCount);
        Assert.True(configuration.IsSuccess, configuration.ErrorMessage);
        // The issued admission capability: it is what is passed to the trainer.
        var capability = ServerOwnedLegalTrainingTeacherAdmissionAuthority
            .IssueFromAdmittedConfiguration(
                configuration.Value!,
                static () => true);
        Assert.True(capability.IsAvailable);
        return capability;
    }

    private static void RewriteHashedJson(string path, JsonObject json)
    {
        json["recordSha256"] = string.Empty;
        var canonical = json.ToJsonString();
        json["recordSha256"] = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))
            .ToLowerInvariant();
        WriteOwnerOnlyText(path, json.ToJsonString());
    }

    private static byte[] RewriteStoredSeedProjectionVersion(
        string path,
        string fromVersion,
        string toVersion)
    {
        // The bytes of the saved transaction exactly in the form in which the product
        // wrote them. They are also returned to the caller, so that the record can be
        // put back byte for byte after the negative check.
        var original = File.ReadAllBytes(path);
        var text = Encoding.UTF8.GetString(original);
        // The version name of the replacement contract occurs in the record exactly once,
        // in the identity record of the saved seed. We check this so that
        // the substitution certainly does not touch any other field of the record.
        var versionMarker = $"\"version\":\"{fromVersion}\"";
        Assert.Equal(1, text.Split(versionMarker).Length - 1);
        // There is also only one record fingerprint field: the store verifies the integrity by it.
        const string digestMarker = "\"recordSha256\":\"";
        Assert.Equal(1, text.Split(digestMarker).Length - 1);
        var rewritten = text.Replace(versionMarker, $"\"version\":\"{toVersion}\"");
        // The preimage of the fingerprint is the same record with an empty fingerprint field: this is exactly how
        // the store itself computes it. Therefore the record stays correctly
        // serialized and intact, not damaged: one string value
        // changed, and the fingerprint agrees with the contents again.
        var digestStart = rewritten.IndexOf(digestMarker, StringComparison.Ordinal)
            + digestMarker.Length;
        var digestEnd = rewritten.IndexOf('"', digestStart);
        var preimage = rewritten.Remove(digestStart, digestEnd - digestStart);
        var digest = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(preimage)))
            .ToLowerInvariant();
        File.WriteAllBytes(
            path,
            Encoding.UTF8.GetBytes(preimage.Insert(digestStart, digest)));
        return original;
    }

    private static void WriteOwnerOnlyText(string path, string content)
    {
        // This test creates an old replay journal by hand. We write it to a
        // file with owner-only access, so that the check reads precisely
        // the historical JSON and does not fail earlier on the permissions of a temporary file.
        using var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            FileOptions.WriteThrough);
        var bytes = Encoding.UTF8.GetBytes(content);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static void SaveAdapterCheckpointOwnerOnly(LlmModel model, string path)
    {
        // The file of saved model parameters is afterwards checked by the protected
        // store. We write it into an already open protected stream and
        // close it before the data mutation begins, so that an ordinary write by name
        // does not leave a temporary file with unsuitable permissions.
        using var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
            path,
            FileMode.CreateNew,
            FileAccess.ReadWrite,
            FileShare.None,
            FileOptions.WriteThrough);
        model.SaveAdapterCheckpoint(stream);
        stream.Flush(flushToDisk: true);
    }

    internal static void RewriteHistoricalPreparedTransaction(
        string path,
        JsonObject json,
        bool atomicGroup)
    {
        json["recordSha256"] = string.Empty;
        var canonical = HistoricalPreparedTransactionBytes(json, atomicGroup);
        json["recordSha256"] = Convert.ToHexString(SHA256.HashData(canonical))
            .ToLowerInvariant();
        File.WriteAllBytes(path, HistoricalPreparedTransactionBytes(json, atomicGroup));
    }

    private static byte[] HistoricalPreparedTransactionBytes(
        JsonObject json,
        bool atomicGroup)
    {
        using var stream = new MemoryStream();
        using var writer = new Utf8JsonWriter(stream);
        writer.WriteStartObject();
        writer.WriteNumber("schemaVersion", json["schemaVersion"]!.GetValue<int>());
        writer.WriteString("transactionId", json["transactionId"]!.GetValue<string>());
        writer.WriteString("pairBatchSha256", json["pairBatchSha256"]!.GetValue<string>());
        writer.WriteString(
            "preparedAt",
            DateTimeOffset.Parse(
                json["preparedAt"]!.GetValue<string>(),
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind));
        writer.WriteNumber("state", json["state"]!.GetValue<int>());
        writer.WriteStartArray("pairs");
        foreach (var pairNode in json["pairs"]!.AsArray())
        {
            var pair = pairNode!.AsObject();
            writer.WriteStartObject();
            writer.WriteString("pairId", pair["pairId"]!.GetValue<string>());
            writer.WriteString("domain", pair["domain"]!.GetValue<string>());
            if (atomicGroup)
            {
                writer.WriteString("groupId", pair["groupId"]!.GetValue<string>());
                writer.WriteNumber("groupOrdinal", pair["groupOrdinal"]!.GetValue<int>());
                writer.WriteNumber("groupRole", pair["groupRole"]!.GetValue<int>());
            }
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteStartArray("domains");
        foreach (var domainNode in json["domains"]!.AsArray())
        {
            var domain = domainNode!.AsObject();
            writer.WriteStartObject();
            writer.WriteString("domain", domain["domain"]!.GetValue<string>());
            writer.WriteNumber("state", domain["state"]!.GetValue<int>());
            writer.WriteNull("seed");
            writer.WriteString("adapterSha256", domain["adapterSha256"]!.GetValue<string>());
            writer.WriteString(
                "trainedAt",
                DateTimeOffset.Parse(
                    domain["trainedAt"]!.GetValue<string>(),
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind));
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteStartArray("requests");
        foreach (var requestNode in json["requests"]!.AsArray())
        {
            var request = requestNode!.AsObject();
            writer.WriteStartObject();
            writer.WriteString("requestId", request["requestId"]!.GetValue<string>());
            writer.WriteString("contentSha256", request["contentSha256"]!.GetValue<string>());
            writer.WriteString("pairId", request["pairId"]!.GetValue<string>());
            writer.WriteNumber("state", request["state"]!.GetValue<int>());
            if (atomicGroup)
            {
                writer.WriteString("groupId", request["groupId"]!.GetValue<string>());
                writer.WriteStartArray("pairIds");
                foreach (var value in request["pairIds"]!.AsArray())
                    writer.WriteStringValue(value!.GetValue<string>());
                writer.WriteEndArray();
                writer.WriteStartArray("contentSha256s");
                foreach (var value in request["contentSha256s"]!.AsArray())
                    writer.WriteStringValue(value!.GetValue<string>());
                writer.WriteEndArray();
            }
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteString("recordSha256", json["recordSha256"]!.GetValue<string>());
        writer.WriteEndObject();
        writer.Flush();
        return stream.ToArray();
    }

    private static bool ContainsBytes(byte[] bytes, byte[] candidate)
    {
        for (var index = 0; index <= bytes.Length - candidate.Length; index++)
        {
            if (bytes.AsSpan(index, candidate.Length).SequenceEqual(candidate))
                return true;
        }
        return false;
    }

    private static IReadOnlyList<string> LoadedStrings(MethodInfo method)
    {
        var il = method.GetMethodBody()!.GetILAsByteArray()!;
        var values = new List<string>();
        for (var index = 0; index <= il.Length - 5; index++)
        {
            if (il[index] != 0x72)
                continue;
            try
            {
                values.Add(method.Module.ResolveString(
                    BitConverter.ToInt32(il, index + 1)));
            }
            catch (ArgumentException)
            {
                // Not an ldstr token boundary; continue the static scan.
            }
        }
        return values;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}

// The training step executor for the checks of the candidate record: it does not move the weights and
// remembers nothing. It is needed only so that the trainer gets to the writing of a
// candidate; there is no real training behind it.
file sealed class InertSupervisedStepExecutorForSeedCheck
    : ISupervisedTrainingStepExecutor
{
    public float Execute(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<TensorCore.Layers.Parameter> adapterParameters)
        // A finite loss: the trainer must accept it as a number, but there is not a single
        // weight update behind it.
        => 0.5f;
}

// The preference comparison step executor for the checks of the candidate record: it
// honestly refuses. The refusal comes already AFTER the candidate is prepared, so
// the seed is on disk by this moment, and there is no real training in the check.
file sealed class RefusingDpoExecutorForSeedCheck : IDpoTrainingExecutor
{
    // The refusal code: the check waits precisely for it, so as not to take someone else's trouble for success.
    internal const string RefusalCode = "TEST_DPO_EXECUTOR_REFUSED";

    public Task<OperationResult<DpoTrainingExecutionArtifact>> ExecuteAsync(
        DpoTrainingExecutionRequest request,
        CancellationToken cancellationToken = default)
        // The refusal is the whole body: not a single model pass and not a single update.
        => Task.FromResult(OperationResult<DpoTrainingExecutionArtifact>.Fail(
            "Шаг сравнения предпочтений в этой проверке не выполняется: проверяется только записанное зерно кандидата.",
            RefusalCode));
}

file sealed class DpoTransactionNullStorage : ISessionStorage
{
    public Task<OperationResult<bool>> SaveAsync(
        string sessionId,
        AgentState state)
        => Task.FromResult(OperationResult<bool>.Ok(true));

    public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
        => Task.FromResult(OperationResult<AgentState>.Fail(
            "Not persisted.",
            "NULL_STORAGE"));

    public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
        => Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok([]));
}
