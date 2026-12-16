// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

public sealed class TranslationMachine : ILearningMachine<TranslationDomain>
{
    public const string MachineId = "translation-machine";
    public const string DomainTag = "TranslationDomain";

    // StateVersionMetricKey — the name of the reading in which EVERY request reports
    // the number of the state version that served it. This is a real product trace
    // point, not report decoration: the number comes from the same single version
    // resolution by which the request also computed the translation. Through it an
    // ordinary consumer and acceptance see that the whole request went through one version.
    public const string StateVersionMetricKey = "state_version";
    private const double LegacyUnverifiedRewardMargin = 0.03d;

    // The initial state version number from which an untrained machine starts.
    private const string InitialSemanticVersion = "0.1.0";

    // _publishedVersion is THE ONLY mutable reference of this machine. It points
    // at one consistent published state version: the inference flow, the unit
    // trainers, the typed units, the version number, the accuracy, the training
    // history and the identities of the training rows. Previously the same data lay
    // in separate fields, and updating one field left the remaining parts of the
    // graph on the previous objects: a memory replacement did not reach an already
    // handed-out orchestrator. Now publishing a new version is one write of this reference.
    private TranslationPublishedVersion _publishedVersion;

    // Default constructor creates a fresh machine with a full runtime; supports checkpoint export/import.
    public TranslationMachine() : this(CreateRuntime()) { }

    // Runtime constructor publishes the first version from a CreateRuntime() result.
    private TranslationMachine(TranslationRuntime runtime)
    {
        // The first version is assembled entirely from one coherent runtime:
        // the flow, the trainers and the typed units all come from it together.
        _publishedVersion = CreateInitialVersion(runtime);
    }

    public TranslationMachine(TranslationRoutingFlow flow)
    {
        // The flow-injection path is used by checks: there is no typed runtime
        // here, so a state export will stay unavailable, and the number of unit
        // trainers in this version is zero.
        var injectedFlow = flow ?? throw new ArgumentNullException(nameof(flow));
        // The first version of this path carries only the inference flow and an empty
        // set of trainers: the remaining parts of the graph are absent by construction.
        _publishedVersion = new TranslationPublishedVersion(
            VersionNumber: 1,
            Flow: injectedFlow,
            UnitTrainers: new Dictionary<string, ITranslationUnitTrainer>(StringComparer.Ordinal),
            Runtime: null,
            SemanticVersion: InitialSemanticVersion,
            AccuracyAfterLastBatch: 0.0,
            HasStructuredTraining: false,
            TrainingHistory: [],
            StructuredTrainingIdentities: []);
    }

    // CreateInitialVersion assembles the first published version from a coherent
    // runtime. A separate method is needed both by the constructor and by copy preparation.
    private static TranslationPublishedVersion CreateInitialVersion(TranslationRuntime runtime)
        // All parts of the version are taken from one runtime, so the flow, the trainers
        // and the typed units point at one and the same objects by construction.
        => new(
            VersionNumber: 1,
            Flow: runtime.Flow,
            UnitTrainers: runtime.UnitTrainers,
            Runtime: runtime,
            SemanticVersion: InitialSemanticVersion,
            AccuracyAfterLastBatch: 0.0,
            HasStructuredTraining: false,
            TrainingHistory: [],
            StructuredTrainingIdentities: []);

    // CurrentVersion reads the current published version with one read of the reference.
    // Reading through Volatile guarantees that the caller sees exactly the latest
    // published version, and not a stale copy of the reference from the processor cache.
    private TranslationPublishedVersion CurrentVersion()
        // One read of the reference: the caller then works with an unchanging version.
        => System.Threading.Volatile.Read(ref _publishedVersion);

    // CurrentStateVersion is the published state version number, visible from outside.
    //
    // Why it is public. A caller that prepares a change from a particular version must be
    // able to name that version when publishing. Without this number a conditional publication
    // can neither be requested nor verified.
    // The type is a LONG integer, not an ordinary one, and this is not a matter of taste.
    //
    // What was wrong. The publication counter itself is declared as a long integer (the version record
    // below), while this property handed it out as an ordinary integer. In C# a long does not convert
    // to an ordinary integer implicitly, so the translation domain simply did not build; and had the
    // conversion been added by a cast, it would have silently truncated the number past the limit of
    // an ordinary integer — that is, two different publications would have received one number, and
    // conditional publication by version number would have stopped telling them apart. Silent truncation here is worse than a build failure.
    //
    // Why the reader is widened rather than a checked cast used. The publication number is a
    // monotonically growing quantity, and a long integer is the canon for it, already chosen in the
    // version record. A property cannot refuse honestly: a refusal out of a property is an exception,
    // and the project rule forbids exceptions for ordinary logic. So the reader is widened to the type
    // of the quantity itself, no new refusal paths appeared, and loss does not exist by type.
    public long CurrentStateVersion => CurrentVersion().VersionNumber;

    // HasStructuredTrainerFor answers one question: does the CURRENT published version have
    // a training recipient with such a unit identifier.
    //
    // Why this is needed in human terms. The training batch intake SILENTLY skips a row with an
    // unknown recipient: the batch is declared successful, the row counts as trained, while the
    // number of advanced units in the answer is zero — that is, the lesson reached nobody.
    // A calling side that wants to deliver a lesson to a named unit must be able to ask about
    // the recipient BEFORE the write, and not learn about an empty delivery from indirect signs
    // after it.
    //
    // This reader changes NOTHING: neither the state, nor the version, nor the memory of the units.
    // It does not change the behaviour of the batch intake itself either — existing callers work as before.
    // The version is read once, so the answer refers to exactly one state version.
    public bool HasStructuredTrainerFor(string unitId)
    {
        // An empty unit name cannot be a recipient, and there is nothing to ask about it.
        if (string.IsNullOrWhiteSpace(unitId))
            return false;

        // One read of the version: the answer refers to exactly the version the caller sees.
        return CurrentVersion().UnitTrainers.ContainsKey(unitId);
    }

    // StateVersionChangedErrorCode is the publication refusal code for when the state version has
    // moved forward since the moment the writer read its base.
    public const string StateVersionChangedErrorCode = "STATE_VERSION_CHANGED_DURING_TRAINING";

    // MeasuredVersionChangedErrorCode is the measurement-write refusal code for when one version was
    // measured, while the number is being written against another.
    public const string MeasuredVersionChangedErrorCode = "MEASURED_STATE_VERSION_CHANGED";

    // CandidatePersistenceFailedErrorCode is the refusal code for when a losing trained candidate
    // could not be saved. It differs from a publication refusal: the publication was refused lawfully,
    // but the paid-for trained work is NOT saved in that case, and this must not be kept silent.
    public const string CandidatePersistenceFailedErrorCode = "CANDIDATE_PERSISTENCE_FAILED";

    // _lostCandidateStore is the store of losing trained candidates.
    //
    // What was wrong. A publication refusal on a base mismatch said "the trained candidate is
    // saved", while the private copy of the trained state simply went out of scope: the paid-for
    // training was lost, and there was nothing to verify the promise with — neither a locator nor a path.
    //
    // What it became. When a store is assigned, the candidate is assembled from ITS OWN version
    // holder and ITS OWN private copy of the runtime and is saved as a record that can be re-read.
    // The ordinary save path is unfit here: it reads the current published version, while after a
    // loss the current one is the winner. While no store is assigned, the refusal says plainly that
    // the candidate is NOT saved, instead of the former false promise.
    private ITranslationLostCandidateStore? _lostCandidateStore;

    // BeforeConditionalPublishBarrier is the minimal observation barrier BEFORE the conditional
    // publication of a structured batch.
    //
    // Why it is needed. A late conflict of two writers arises only when another writer's
    // publication passes BETWEEN the read of the base and the compare-and-swap. Without a controlled
    // synchronization point this interval would have to be caught by waiting on time, that is by
    // chance, and the check would prove the weather rather than the rule.
    //
    // What it is not. It is not a fake writer and not a replacement of the working method: the
    // publication, the candidate assembly and the candidate write all go the real product path. The
    // barrier only gives an observer a point at which it can let another writer fire. In the product
    // it stays empty, so the behaviour of the product is not changed by it.
    internal Action? BeforeConditionalPublishBarrier;

    // BeforeMeasuredAccuracyPublishBarrier is the same kind of minimal observation barrier BEFORE
    // the conditional write of the measured number.
    //
    // Why it is needed. A requirement of the repair section: a measurement holds ONE version, and if
    // a new one was published while the measurement ran, the finished measurement may never change
    // the number and the identity of the new version. This interval — between taking the number and
    // writing it — would also have to be caught by waiting on time without a controlled synchronization point.
    //
    // What it is not. The measurement itself, the conditional write and the refusal go the real
    // product path; the barrier only gives an observer a point at which another writer's publication
    // can pass. In the product it is empty.
    internal Action? BeforeMeasuredAccuracyPublishBarrier;

    // Observation after a real failed compare-and-swap: a later publication does not change observed.
    internal Action<long>? AfterConditionalPublishConflictBarrier;

    // UseLostCandidateStore assigns the store of losing candidates.
    //
    // A separate method, not an argument of the training contract: the signature of an interface member
    // must not be widened — an extra argument, even an optional one, breaks the implementation of the
    // member. So store assignment lives at its own entry point, and every existing caller keeps working unedited.
    public OperationResult<bool> UseLostCandidateStore(ITranslationLostCandidateStore store)
    {
        if (store is null)
            return OperationResult<bool>.Fail(
                "Хранилище проигравших кандидатов обязательно.", "CANDIDATE_STORE_REQUIRED"); // An empty assignment is rejected.

        _lostCandidateStore = store; // The assigned store applies to all later publication refusals.
        return OperationResult<bool>.Ok(true); // The assignment took place.
    }

    // TryPublishVersion publishes a new version ONLY if the current one is still the one from which
    // the writer prepared its change. Returns true on success and false if the version moved forward.
    //
    // What was wrong. Publication used to be a blind write of the reference. The consistency of EVERY
    // individual publication was preserved by that — a reader never saw a half-built graph — but it
    // did not prevent lost updates: two writers that had read version seven each prepared their own
    // version eight and each published it, and the work of the first disappeared without a trace and
    // without a refusal. An atomic reference replacement does not by itself save from a lost update.
    //
    // What it became. The reference replacement is performed by comparison against the expected base:
    // if the version was already replaced while the writer worked, the write does NOT happen, the live
    // state stays as it was, and the caller gets a refusal and decides itself what to do. There is no
    // retraining here and there must be none: that would be self-action, not a decision.
    private bool TryPublishVersion(
        TranslationPublishedVersion expectedBase,
        TranslationPublishedVersion next,
        out TranslationPublishedVersion observed)
    {
        // The publication number grows here, in the only place of publication: any new
        // version is built as "the current one with changes", so adding one to the number
        // of the base gives the next number without a separate counter.
        var published = next with { VersionNumber = next.VersionNumber + 1 };

        // Compare and swap as one indivisible operation: the reference returned is the one that lay in
        // the field BEFORE the attempt. The comparison goes by the reference itself, not by content:
        // it is exactly that version instance the writer read when it began work.
        observed = System.Threading.Interlocked.CompareExchange(
            ref _publishedVersion,
            published,
            expectedBase);

        // Matching references mean that nobody published while the writer worked, and its version took
        // its place. A mismatch means a lost update, which we did not allow to happen.
        var succeeded = ReferenceEquals(observed, expectedBase);
        if (!succeeded)
            AfterConditionalPublishConflictBarrier?.Invoke(observed.VersionNumber);
        return succeeded;
    }

    // DescribeLostUpdate composes the human reason for a publication refusal with BOTH versions:
    // the one from which the change was prepared, and the one that lies there now.
    //
    // What was wrong. This same sentence said "the trained candidate is saved" on ANY refusal path,
    // although nobody was doing any saving: the private copy of the trained state simply went out of
    // scope. The message promised a checkpoint that did not exist.
    //
    // What it became. Only what is really observed at this point remains here: both versions, the
    // cancellation of the publication, the immutability of the live state and the absence of self-action.
    // The fate of the trained candidate is named by a SEPARATE sentence and only on the fact of the write.
    private static string DescribeLostUpdate(
        TranslationPublishedVersion expectedBase, TranslationPublishedVersion observed, string what)
        // Both quantities are named directly, so that it is visible how far the state has moved forward.
        => $"{what} готовилось от версии состояния номер {expectedBase.VersionNumber}, а CAS наблюдал " +
           $"опубликованную версию номер {observed.VersionNumber}. Публикация отменена: " +
           "живое состояние не менялось, повторное обучение автоматически не запускается.";

    // PersistLostCandidate saves a losing trained candidate and returns a sentence about its fate.
    // The word "saved" is pronounced ONLY when the write has been confirmed by re-reading.
    //
    // The candidate is assembled from ITS OWN version holder and ITS OWN private copy of the runtime,
    // not through the ordinary export: the ordinary export reads the current published version, while
    // after losing the compare-and-swap the current one is the winner, and then somebody else's state
    // would be written under the candidate's name.
    // The winner argument is named explicitly and may be empty: on the cancellation path there is no
    // competitor, and the record must say "there was no winner" rather than substitute the base number.
    private (string Sentence, string? Locator, bool PersistenceFailed, string? FailureReason) PersistLostCandidate(
        TranslationPublishedVersion expectedBase,
        TranslationPublishedVersion candidateVersion,
        TranslationRuntime? candidateRuntime,
        string candidateBatchId,
        LearningBatchResult candidateResult,
        string refusalErrorCode,
        string refusalReason,
        // The type is a LONG integer with a possible empty value: the number comes from the publication
        // counter, which is declared long. An ordinary integer would not build here, while a cast would
        // silently truncate the number.
        long? winningStateVersionNumber)
    {
        var store = _lostCandidateStore; // One read of the assigned store for the whole refusal.

        if (store is null)
            // No store assigned: we say plainly that the candidate is NOT saved, instead of a promise.
            return ("Обученный кандидат НЕ сохранён: хранилище записей проигравших кандидатов не " +
                    "назначено этой машине. Сохранить его нечем, поэтому оплаченная работа этой " +
                    "партии остаётся только в памяти вызывающего.", null, false, null);

        if (candidateRuntime is null)
            // No private copy of the runtime: there is nothing to save the actual state from.
            return ("Обученный кандидат НЕ сохранён: у этой партии нет закрытой копии исполнения, " +
                    "поэтому фактического обученного состояния для записи не существует.", null, false, null);

        // The actual state of the candidate: the same clean assembly as in the ordinary export, but by
        // the version holder of the CANDIDATE and its copy of the runtime.
        var candidateCheckpoint = BuildCheckpoint(candidateVersion, candidateRuntime);

        // State identity without the export time: the check of a restored state must not fail because of
        // a new wall clock.
        var stateIdentity = TranslationAtomicJsonWriter.CanonicalStateIdentity(candidateCheckpoint);

        // Provenance: the identities of the training rows added by exactly this candidate.
        var lineage = candidateVersion.StructuredTrainingIdentities
            .Where(identity => string.Equals(identity.BatchId, candidateBatchId, StringComparison.Ordinal))
            .Select(identity => identity.ExampleId)
            .OrderBy(exampleId => exampleId, StringComparer.Ordinal)
            .ToList();

        var artifact = new TranslationLostCandidateArtifact(
            SchemaVersion: 1,                                        // The version of the record format.
            MachineId: MachineId,                                    // The machine the candidate belongs to.
            DomainTag: DomainTag,                                    // The subject domain of the machine.
            BaseStateVersionNumber: expectedBase.VersionNumber,      // The base from which the candidate was prepared.
            BaseSemanticVersion: expectedBase.SemanticVersion,       // The semantic number of that same base.
            WinningStateVersionNumber: winningStateVersionNumber,     // The winner, or an empty value if there was none.
            CandidateBatchId: candidateBatchId,                      // The training batch of the candidate.
            CandidateSemanticVersion: candidateVersion.SemanticVersion, // The semantic number of the candidate itself.
            CandidateStateIdentity: stateIdentity,                   // The state identity of the candidate.
            CandidateCheckpoint: candidateCheckpoint,                // The ACTUAL state, not a log of lessons.
            LineageExampleIdentities: lineage,                       // The provenance of the candidate's training rows.
            Cost: new TranslationLostCandidateCost(
                candidateResult.RowsTrained,                         // How many rows have already been applied.
                candidateResult.CpuMs,                               // The processor time spent.
                candidateResult.ElapsedMs,                           // The elapsed working time.
                candidateResult.PeakRamMb),                          // The largest amount of memory occupied.
            RefusalErrorCode: refusalErrorCode,                      // The publication refusal code.
            RefusalReason: refusalReason,                            // The human reason for the refusal.
            BuiltAtUtc: DateTimeOffset.UtcNow);                      // The time the record was assembled.

        var saved = store.Save(artifact); // A write with confirmation by re-reading inside the store.

        if (!saved.IsSuccess)
            // The storage error is named separately, and the word "saved" is not pronounced here.
            return ("Обученный кандидат НЕ сохранён: " + saved.ErrorMessage +
                    " Живое состояние осталось целым, победившая версия не менялась.",
                    null, true, saved.ErrorMessage);

        var reference = saved.Value!; // A verifiable locator for the confirmed record.

        // Only now is "saved" truthful: the bytes are written and re-read, the locator is verifiable.
        return ("Обученный кандидат сохранён и доступен для чтения: " + reference.Locator +
                ". Свёртка записанных байтов " + reference.WrittenBytesHash +
                ", опознание состояния " + reference.CandidateStateIdentity +
                ". Повторное чтение этой записи обучения не запускает; применение её к другой " +
                "основе — отдельная операция с собственным допуском версии.",
                reference.Locator, false, null);
    }

    public Task<OperationResult<LearningBatchResult>> TrainBatchAsync(
        LearningBatch<TranslationDomain> batch,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail("Training cancelled.", "CANCELLED"));

        if (batch is null)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail("Training batch is required.", "BATCH_REQUIRED"));

        if (batch.TrainingItems.Count == 0)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                "Training batch must contain at least one item.", "BATCH_EMPTY"));

        var startMs = Environment.TickCount64;
        // The current version is read once: it will also become the base of the new version.
        var current = CurrentVersion();
        var accuracyBefore = current.AccuracyAfterLastBatch;

        // Legacy scaffold path: flat LearningTrainingItem rows are accepted for old tests,
        // but this path does not claim unit-level translation learning.
        var accuracyAfter = Math.Min(accuracyBefore + 0.01, 1.0);
        var result = new LearningBatchResult(
            BatchId: batch.BatchId,
            RowsTrained: batch.TrainingItems.Count,
            AccuracyBefore: accuracyBefore,
            AccuracyAfter: accuracyAfter,
            RewardMargin: 0.0,
            CpuMs: Environment.TickCount64 - startMs,
            PeakRamMb: GC.GetTotalMemory(forceFullCollection: false) / (1024 * 1024),
            ElapsedMs: Environment.TickCount64 - startMs,
            PromotedUnitIds: []);

        // This path does not change the memory of the units, so the flow and the trainers
        // stay the same objects; only the version number, the accuracy and the history
        // become new. The publication still goes through one replacement of the reference.
        // The publication is conditional on the read base on this path too: the version number, the
        // accuracy and the history are state as well, and another writer's record in them must not be lost either.
        if (!TryPublishVersion(current, current with
        {
            SemanticVersion = NextPatchVersion(current.SemanticVersion),
            AccuracyAfterLastBatch = accuracyAfter,
            TrainingHistory = [.. current.TrainingHistory, result]
        }, out var observed))
        {
            // The live state did not change; retraining is not started automatically.
            //
            // There is NO record of a losing candidate here, and this is said plainly. This path does not
            // change the memory of the units: it carries only the version number, the accuracy and the
            // history, while the runtime stays the same live object. To assemble a "candidate checkpoint"
            // from the live runtime would mean writing the state of the WINNER under the candidate's name —
            // exactly the lie about data because of which the ordinary save path is unfit here.
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                DescribeLostUpdate(current, observed, $"Партия обучения '{batch.BatchId}'") +
                " Обученного кандидата для записи здесь нет: этот путь не менял памяти единиц, " +
                "поэтому терять обученное состояние нечем, а записывать живое состояние под " +
                "именем кандидата запрещено.",
                StateVersionChangedErrorCode));
        }

        return Task.FromResult(OperationResult<LearningBatchResult>.Ok(result));
    }

    public Task<OperationResult<LearningBatchResult>> TrainStructuredBatchAsync(
        TranslationLearningBatch batch,
        CancellationToken ct = default,
        // expectedStateVersion is the number of the state version from which the caller prepared this
        // batch. The argument is optional and stands last, so every existing caller works without
        // edits. When it is named, training will not start if the state has already moved forward:
        // this is optimistic locking for a caller that read the version itself, gathered the material
        // against it and does not want to train on top of another writer's work.
        //
        // The type is a LONG integer, because the caller reads the number through the public version
        // property, and that property hands out a long: an ordinary integer would force it to truncate the number on input.
        long? expectedStateVersion = null)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail("Structured training cancelled.", "CANCELLED"));

        if (batch is null)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail("Structured training batch is required.", "BATCH_REQUIRED"));

        if (batch.Examples.Count == 0)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                "Structured training batch must contain at least one example.", "BATCH_EMPTY"));

        // The readability check of JSON (JavaScript Object Notation, a textual data
        // recording format) texts goes through ALL potentially trainable rows of the
        // batch and finishes COMPLETELY before the first update of the units' memory.
        // Without this pass an unreadable second row left the lesson of the first row
        // already written into the translator's memory, although the batch counted as not applied.
        // The current published version is read EXACTLY ONCE per batch. Every further
        // decision of this batch is taken relative to it, so another writer's
        // publication in the middle of the work cannot mix two states.
        var current = CurrentVersion();

        // The version condition named by the caller is checked BEFORE training: if the state has
        // already moved forward, there is nothing to train — the material was prepared from another
        // version. The refusal names both quantities, the live state does not change, retraining does not start by itself.
        if (expectedStateVersion is not null && expectedStateVersion.Value != current.VersionNumber)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                $"Партия обучения '{batch.BatchId}' готовилась от версии состояния номер " +
                $"{expectedStateVersion.Value}, а сейчас опубликована версия номер " +
                $"{current.VersionNumber}. Обучение не начиналось: живое состояние не менялось, " +
                "повторное обучение автоматически не запускается.",
                StateVersionChangedErrorCode));

        var readabilityCheck = ValidateStructuredBatchRowsReadable(current, batch);
        // An unreadable row gives a controlled refusal of the batch: not a single write
        // of state, version, training history or identities is made in that case.
        if (!readabilityCheck.IsSuccess)
            return Task.FromResult(readabilityCheck.MapError<LearningBatchResult>());

        // The working-key collision check goes BEFORE the copy is assembled and before any single write
        // to memory. Two rows of a batch may differ only by the training pair number: previously those
        // were two different keys, and the second lesson simply lay down beside the first. Now the pair
        // number does not live in the key, both keys become one, and if the content of the rows is
        // incompatible, the last lesson would silently overwrite the first. Such a batch is rejected entirely.
        var keyCollisionCheck = ValidateStructuredBatchKeysDoNotCollide(current, batch);
        // A collision refusal is an ordinary result with a code, not an exception: the live version
        // stays exactly as it was, because not a single write had yet been made.
        if (!keyCollisionCheck.IsSuccess)
            return Task.FromResult(keyCollisionCheck.MapError<LearningBatchResult>());

        // A check of the DECLARED key shape against the shape derived from the data itself. A row that
        // calls itself canonical but carries a provenance segment inside the key is a lie about the
        // data, and it must not be accepted. A row that does not name the shape is allowed: its shape
        // is derived from the content, and the former contract of the writers is not broken.
        var keySchemaCheck = ValidateStructuredBatchKeySchemaVersions(current, batch);
        // The refusal happens before the private copy is assembled, so the translator's state does not change.
        if (!keySchemaCheck.IsSuccess)
            return Task.FromResult(keySchemaCheck.MapError<LearningBatchResult>());

        var startMs = Environment.TickCount64;
        var accuracyBefore = current.AccuracyAfterLastBatch;

        // A private copy of all mutable parts of the graph. The training of this batch
        // will go ONLY through it, so the live published version is not changed by a
        // single row of the batch until the publication itself. This is exactly what
        // removes the former gap: earlier rows used to edit the live memory already,
        // while a later incompatible row left half of the batch accepted.
        // The runtime copy of the new version. Stays null on the flow-injection path,
        // where there are no typed units and there is nothing to change in the units' memory.
        TranslationRuntime? stagedRuntime = null;
        if (current.Runtime is not null)
        {
            var stagingResult = StageRuntimeCopy(current, current.Runtime);
            // An inability to assemble the copy is a refusal of the batch, not a quiet pass
            // over the live state: the reason for the refusal is named by a separate code.
            if (!stagingResult.IsSuccess)
                return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                    $"Structured training batch '{batch.BatchId}' could not prepare an isolated " +
                    $"state copy: {stagingResult.ErrorMessage}",
                    "BATCH_STAGING_FAILED"));

            // The copy is ready: from here on the training goes only through it.
            stagedRuntime = stagingResult.Value!;
        }
        // The trainers of the copy: the batch training goes through exactly them. On the
        // flow-injection path the former empty set is taken, and the behaviour stays the same.
        var stagedTrainers = stagedRuntime?.UnitTrainers ?? current.UnitTrainers;
        var trainedUnits = new HashSet<string>(StringComparer.Ordinal);
        // The working list of identities: a copy of the former one, so that the live list
        // of the version does not change before the publication, not even in the order of its rows.
        var stagedIdentities = current.StructuredTrainingIdentities.ToList();
        // The working SET of "example identity + unit identity" pairs of that same working list.
        // It answers the single question "is such a pair already recorded?" and replaces the full
        // scan of the log, which previously was redone for EVERY lesson of the batch.
        //
        // Why the set is LOCAL and not a field of the machine. It lives exactly as long as the copy of
        // the list above: on a refusal of a batch row and on a loss of the compare-and-publish both are
        // discarded together with the call frame. A field of the object would in these cases stay
        // changed while the log was UNPUBLISHED, that is, it would directly break the indivisibility of
        // the publication that the single replacement of the version reference holds.
        //
        // Why the key is a tuple of exactly two strings. Tuple comparison goes by default through the
        // default comparison of each part, and for a string that is an ordinal and case-sensitive
        // comparison — exactly the same comparison the former full scan made.
        // The source identity and the batch identity do not enter the key: they stay the metadata of
        // the FIRST recorded pair.
        var stagedIdentityKeys = new HashSet<(string ExampleId, string UnitId)>(
            // The set is filled from the ALREADY PREPARED copy of the list, not by a second scan of the
            // version field. Otherwise the very fix whose whole point is to remove an extra scan of the log
            // would itself leave an extra scan: the log would be read twice per batch, including when there
            // is nothing to train. The content is identical by construction, because the copy was made one
            // line above from the same field, and the source of truth stays single: if that field ever
            // becomes a lazy or shared mutable list, the list and the set will no longer be able to diverge.
            stagedIdentities.Select(
                identity => (identity.ExampleId, identity.UnitId)));

        foreach (var example in batch.Examples.Where(example => !example.HeldOut))
        {
            if (!stagedTrainers.TryGetValue(example.UnitId, out var trainer))
                continue;

            try
            {
                // The training recipient parses its own typed contract itself: only it knows
                // the enumeration names, the direction and the shape of the fields.
                // The parsing is not duplicated again in the machine, so the single owner of
                // the contract stays single, while a parsing failure is caught here.
                trainer.TrainOnExample(example);
            }
            catch (Exception trainingFailure)
            {
                // A row failure inside training is a controlled refusal of the whole batch, and
                // not an exception thrown outwards. The live version was not published, so there
                // is nothing to restore: the copy is simply discarded.
                return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                    DescribeRowTrainingFailure(batch, example, trainingFailure),
                    "BATCH_ROW_TRAINING_FAILED"));
            }

            trainedUnits.Add(example.UnitId);
            // Adding to the set ITSELF answers whether such a pair was already recorded, and does so in
            // one lookup instead of a scan of the whole log. True means "there was no such pair", and then
            // the record is appended to the log at exactly the same place as before. False means "the pair
            // already exists", and the log keeps the FIRST record and its original metadata. The training
            // above has already taken place in that case: the current contract trains a familiar lesson
            // again, but does not append the identity again, and this order does not change.
            if (stagedIdentityKeys.Add((example.ExampleId, example.UnitId)))
                stagedIdentities.Add(new TranslationStructuredTrainingIdentityCheckpoint(
                    example.ExampleId,
                    example.SourceId,
                    example.UnitId,
                    batch.BatchId));
        }

        var heldOut = batch.Examples.Where(example => example.HeldOut).ToArray();
        // The assigned measurement on held-out rows is performed against the COPY:
        // exactly the version that will be published is measured, and not the live one.
        var accuracyAfter = heldOut.Length > 0
            ? MeasureHeldOutAccuracy(stagedTrainers, heldOut)
            : MeasureUnitCoverage(trainedUnits);

        var result = new LearningBatchResult(
            BatchId: batch.BatchId,
            RowsTrained: batch.Examples.Count(example => !example.HeldOut),
            AccuracyBefore: accuracyBefore,
            AccuracyAfter: accuracyAfter,
            RewardMargin: 0.0,
            CpuMs: Environment.TickCount64 - startMs,
            PeakRamMb: GC.GetTotalMemory(forceFullCollection: false) / (1024 * 1024),
            ElapsedMs: Environment.TickCount64 - startMs,
            PromotedUnitIds: trainedUnits.Order(StringComparer.Ordinal).ToArray());

        // Publication: ONE write of the reference changes at once the inference flow,
        // the trainers, the typed units, the version number, the accuracy, the history and the identities.
        // Therefore both an orchestrator handed out earlier and a new one get this same
        // version, and a partially trained state does not exist for a single instant.
        // The publication is CONDITIONAL on the read base: it will happen only if the version is still
        // the one from which this batch was prepared. Otherwise another writer has already published
        // its version, and a blind write here would lose that writer's work silently.
        // The candidate is assembled as a SEPARATE quantity before the publication attempt. Previously
        // it existed only as an unnamed argument of the publication and on a refusal disappeared
        // together with the call frame, while the refusal message still called it saved. A named
        // quantity makes it possible to save the actual trained state of exactly this candidate.
        var candidateVersion = current with
        {
            Flow = stagedRuntime?.Flow ?? current.Flow,
            UnitTrainers = stagedRuntime?.UnitTrainers ?? current.UnitTrainers,
            Runtime = stagedRuntime ?? current.Runtime,
            SemanticVersion = NextPatchVersion(current.SemanticVersion),
            AccuracyAfterLastBatch = accuracyAfter,
            // The accumulated fact of training: either the base already had it, or this batch gave it.
            //
            // What was wrong. This said "training happened if this batch trained at least one unit". A
            // property of the whole machine was substituted by the number of trained rows of the LAST
            // batch: a normal batch without newly trained units wiped the accumulated fact, and the next
            // measurement fell onto the untrained-scaffold path — it did not call the trained reader at
            // all, the accuracy stayed zero, and the gate note carried the sign "there was no measurement".
            // The lessons themselves did not go anywhere in that case: what was lost was exactly the fact
            // that allows the ordinary meter to read the trained memory.
            //
            // What it became. The fact accumulates, because it is HISTORICAL and not a property of the
            // last batch. Therefore it is preserved in the second case of the same kind as well: when no
            // training recipient was found for a row and the training loop skipped it (the skip on an
            // unknown recipient is above in this same method). Such a batch also trained nothing, but past
            // training did not cease to exist. An initial untrained machine with an empty training part
            // stays untrained: there is nothing to accumulate yet.
            //
            // Why the base is read from current specifically. This is THE ONLY version from which this
            // batch was prepared, and it was read once for the whole batch. To take a fresh live version
            // here would mean reading another writer's publication and ascribing its fact to one's own
            // candidate — that is, mixing two states in one version.
            //
            // What this changes for the state file. A checkpoint export carries the accumulated fact into
            // the file, and a load brings it back; the contract of the file does not change, only the
            // honesty of the recorded value changes.
            HasStructuredTraining = current.HasStructuredTraining || trainedUnits.Count > 0,
            TrainingHistory = [.. current.TrainingHistory, result],
            StructuredTrainingIdentities = stagedIdentities
        };

        // The observation point before the conditional publication. In the product it is empty; an
        // observer can let another writer fire here, so that a late conflict happens definitely, and
        // not by a random coincidence of timing.
        BeforeConditionalPublishBarrier?.Invoke();

        // A late cancellation is checked BEFORE the publication, and this is the last thing that
        // happens before the compare-and-swap.
        //
        // What was wrong. Cancellation was checked only at the entry of the method. A cancellation that
        // arrived after the training of the private copy no longer stopped the publication: the state
        // took its place although the caller had cancelled the work. No partial state arose in that
        // case — the copy is applied entirely by one replacement of the reference — but publishing
        // cancelled work is wrong in itself.
        //
        // What it became. With cancelled work there is NO publication at all, the live state stays as
        // it was, and the fate of the already paid-for trained candidate is named by the same separate
        // sentence and on the same fact of the write: cancellation is not a reason to lose paid-for work silently.
        if (ct.IsCancellationRequested)
        {
            var cancelReason =
                $"Партия обучения '{batch.BatchId}' отменена ПОСЛЕ обучения закрытой копии и ДО " +
                "публикации. Публикации не было: живое состояние осталось прежним, частичного " +
                "состояния не возникает, повторное обучение автоматически не запускается.";

            var cancelledCandidate = PersistLostCandidate(
                current,            // The base from which the candidate was prepared.
                candidateVersion,   // The candidate itself with its own trained copy.
                stagedRuntime,      // The private copy of the candidate's runtime.
                batch.BatchId,      // The training batch of the candidate.
                result,             // The already paid-for cost of the candidate.
                "CANCELLED",        // The refusal code: cancellation, not a version conflict.
                cancelReason,       // The human reason for the refusal.
                // There is NO winner: the publication did not take place because of cancellation, and did not
                // lose to another writer's work. An empty value says this plainly; the base number would be a lie here.
                winningStateVersionNumber: null);

            // A storage refusal is named by its own code here too: cancelling the publication is lawful,
            // while the loss of already paid-for trained work is a separate misfortune.
            if (cancelledCandidate.PersistenceFailed)
                return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                    cancelReason + " " + cancelledCandidate.Sentence,
                    CandidatePersistenceFailedErrorCode));

            return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                cancelReason + " " + cancelledCandidate.Sentence,
                "CANCELLED"));
        }

        if (!TryPublishVersion(current, candidateVersion, out var observed))
        {
            // A publication refusal: the live state did not change by a single write, and retraining is
            // NOT started automatically — that is a separate decision of the caller.
            // The paid-for training of the candidate is no longer discarded silently: it is written from
            // ITS OWN private copy of the runtime, and the word "saved" sounds only on the fact of the write.
            var refusalReason = DescribeLostUpdate(current, observed, $"Партия обучения '{batch.BatchId}'");

            var candidate = PersistLostCandidate(
                current,                                  // The base from which the candidate was prepared.
                candidateVersion,                         // The candidate itself with its own trained copy.
                stagedRuntime,                            // The private copy of the candidate's runtime.
                batch.BatchId,                            // The training batch of the candidate.
                result,                                   // The already paid-for cost of the candidate.
                StateVersionChangedErrorCode,             // The publication refusal code.
                refusalReason,                            // The human reason for the refusal.
                // Here there IS a winner: it is the version that already lies in place of the base.
                winningStateVersionNumber: observed.VersionNumber);

            // A storage refusal is a separate named refusal: the publication was cancelled lawfully, but
            // the paid-for trained work is NOT saved in that case, and the refusal code says exactly that.
            if (candidate.PersistenceFailed)
                return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                    refusalReason + " " + candidate.Sentence,
                    CandidatePersistenceFailedErrorCode));

            return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                refusalReason + " " + candidate.Sentence,
                StateVersionChangedErrorCode));
        }

        return Task.FromResult(OperationResult<LearningBatchResult>.Ok(result));
    }

    // DescribeRowTrainingFailure composes the human reason for a batch refusal caused
    // by the failure of ONE row. The message names: the identity of the guilty row, its
    // training recipient, the batch, the kind of the original failure and its text, and
    // also a limited excerpt of the row texts themselves — by it one sees exactly which
    // value the recipient could not read as its own type. The identities of the lawful
    // rows of the batch do not get into the message: the refusal points at the guilty row.
    private static string DescribeRowTrainingFailure(
        TranslationLearningBatch batch,
        TranslationLearningExample example,
        Exception trainingFailure)
        // The word about an unreadable document is deliberately not used here: that is
        // a different illness with its own former refusal code.
        => $"Structured training row '{example.ExampleId}' of unit '{example.UnitId}' in batch " +
           $"'{batch.BatchId}' failed while that unit applied its own typed contract: " +
           $"{trainingFailure.GetType().Name}: {trainingFailure.Message} " +
           $"Row input excerpt: {ExcerptRowText(example.InputJson)} " +
           $"Row chosen output excerpt: {ExcerptRowText(example.ChosenOutputJson)}";

    // ExcerptRowText limits the length of the excerpt of a row text, so that the refusal
    // message stays readable by a human and does not turn into a dump of the batch.
    private static string ExcerptRowText(string rowText)
    {
        // An absent text is named directly, and not by an empty place in the message.
        if (rowText is null)
            return "(none)";

        // The excerpt limit: it is enough to see an unfit field value.
        const int excerptLimit = 512;
        // A short text is handed out entirely, a long one is truncated with a mark.
        return rowText.Length <= excerptLimit
            ? rowText
            : rowText[..excerptLimit] + "…(truncated)";
    }

    // StageRuntimeCopy prepares a private copy of all mutable parts of the state.
    // The copy is built THROUGH the product's own checkpoint: an export of the
    // current state, the creation of a fresh coherent runtime and a load into it.
    // Therefore the copy is consistent inside itself by construction — the flow, the
    // adapters, the trainers and the typed units point at one and the same objects.
    private static OperationResult<TranslationRuntime> StageRuntimeCopy(
        TranslationPublishedVersion current,
        TranslationRuntime currentRuntime)
    {
        // A snapshot of the current accepted state in the form of a checkpoint.
        var snapshot = BuildCheckpoint(current, currentRuntime);
        // A fresh coherent runtime: its units are still empty.
        var staged = CreateRuntime();
        // The full check of the snapshot against the copy goes before any write into it.
        var structureValidation = ValidateCheckpointStructure(staged, snapshot);
        // An unfit snapshot means the copy cannot be assembled.
        if (!structureValidation.IsSuccess)
            return OperationResult<TranslationRuntime>.Fail(
                structureValidation.ErrorMessage, structureValidation.ErrorCode);

        // Loading the snapshot into the copy: after it the copy repeats the accepted state.
        ApplyCheckpointToRuntime(staged, snapshot);
        // The copy is ready to accept the training of the batch.
        return OperationResult<TranslationRuntime>.Ok(staged);
    }

    // ValidateStructuredBatchRowsReadable checks the syntax of the input text and of
    // the correct-answer text of those batch rows that will really go into training.
    // The pass only reads the batch and changes nothing, so its refusal leaves the
    // translator in exactly the state it was in.
    private static OperationResult<bool> ValidateStructuredBatchRowsReadable(
        TranslationPublishedVersion current,
        TranslationLearningBatch batch)
    {
        // The rows are iterated in the same order in which the loop below would train them.
        foreach (var example in batch.Examples)
        {
            // A held-out row does not go into training: it serves only the measurement of
            // accuracy, and its syntax does not become an error of this batch.
            if (example.HeldOut)
                continue;

            // A row with an unknown training recipient was already skipped by the training
            // loop; the existing skip is preserved and will not become a new error.
            // The set of recipients is taken from the same version against which the batch
            // will be trained, so the pass and the training see one list.
            if (!current.UnitTrainers.ContainsKey(example.UnitId))
                continue;

            // The input text of the row: it is exactly what the unit trainer reads first.
            var inputFailure = DescribeUnreadableJson(example.InputJson);
            // An unreadable input means the lesson must not be applied, neither partially nor entirely.
            if (inputFailure is not null)
                return OperationResult<bool>.Fail(
                    $"Structured training row '{example.ExampleId}' has unreadable InputJson: {inputFailure}",
                    "BATCH_ROW_UNREADABLE");

            // The correct-answer text of the row: the translation and the mappings are taken from it.
            var chosenFailure = DescribeUnreadableJson(example.ChosenOutputJson);
            // The refusal message carries the real identifier of the row, and not an ordinal number.
            if (chosenFailure is not null)
                return OperationResult<bool>.Fail(
                    $"Structured training row '{example.ExampleId}' has unreadable ChosenOutputJson: {chosenFailure}",
                    "BATCH_ROW_UNREADABLE");
        }

        // All potentially trainable rows are readable: the training may begin.
        return OperationResult<bool>.Ok(true);
    }

    // KeySchemaVersionMismatchErrorCode is the refusal code for when a row has NAMED the shape of
    // the working key, while the key itself says the opposite: for example the canonical shape is
    // declared, but a provenance segment stands inside the key.
    public const string KeySchemaVersionMismatchErrorCode = "BATCH_ROW_KEY_SCHEMA_VERSION_MISMATCH";

    // ValidateStructuredBatchKeySchemaVersions checks the declared key shape against the one
    // derived from the data. The pass only reads the batch and changes nothing.
    //
    // Why this is needed. The shape can be declared incorrectly, and previously the shape field had
    // the default value "canonical": a row with an old key carrying a provenance segment was
    // silently marked canonical, and the loader counted it as already migrated. Neither a helper
    // calculator nor a new record field is a migration by itself.
    private static OperationResult<bool> ValidateStructuredBatchKeySchemaVersions(
        TranslationPublishedVersion current,
        TranslationLearningBatch batch)
    {
        // The rows are iterated in the same order in which the training loop would train them.
        foreach (var example in batch.Examples)
        {
            // A held-out row does not go into training and does not set the memory key shape.
            if (example.HeldOut)
                continue;

            // A row with an unknown training recipient is skipped by the training and here as well.
            if (!current.UnitTrainers.ContainsKey(example.UnitId))
                continue;

            // The shape is not named — an allowed case: it is derived from the content of the key, and
            // the former writers, which do not know about this field, work as before.
            if (example.KeySchemaVersion is null)
                continue;

            // The shape derived from the key itself: this is the only reliable quantity.
            var derived = TranslationSemanticKey.DeriveSchemaVersion(example.SemanticSignature);
            // The declared shape matched the derived one — the row is honest about its data.
            if (example.KeySchemaVersion.Value == derived)
                continue;

            // A divergence: BOTH quantities are named, so that it is visible what was declared and what is in the data.
            return OperationResult<bool>.Fail(
                $"Строка '{example.ExampleId}' партии '{batch.BatchId}' объявила форму рабочего ключа " +
                $"номер {example.KeySchemaVersion.Value}, а по самому ключу выведена форма номер " +
                $"{derived}: ключ " +
                (derived == TranslationSemanticKey.LegacySchemaVersion
                    ? "несёт отрезок происхождения внутри себя"
                    : "отрезка происхождения не несёт") +
                ". Партия не применена, состояние переводчика не менялось.",
                KeySchemaVersionMismatchErrorCode);
        }

        // All trainable rows are honest about the shape of their key: the training may begin.
        return OperationResult<bool>.Ok(true);
    }

    // ChosenOutputNotObjectErrorCode is the refusal code for when the correct-answer text of a
    // training row is valid as a document, but its root is not an object: an empty array, a number,
    // a string or true. The sentence pattern cannot be read from such a value, and this is a named
    // refusal of the batch, and not an exception thrown outwards.
    public const string ChosenOutputNotObjectErrorCode = "BATCH_ROW_CHOSEN_OUTPUT_NOT_OBJECT";

    // ValidateStructuredBatchKeysDoNotCollide checks that two different rows of a batch have not
    // occupied one working key with incompatible content. The pass only reads the batch and changes
    // nothing, so its refusal leaves the translator in exactly the state it was in.
    //
    // Why this is needed exactly now. While the training pair number sat inside the key, two rows
    // from different pairs always had different keys and could not collide. After the number was
    // moved into its own field both rows arrive under one canonical key. For the sentence pattern
    // cell this means that the second row will silently overwrite the first, and trained knowledge will be lost without a trace.
    private static OperationResult<bool> ValidateStructuredBatchKeysDoNotCollide(
        TranslationPublishedVersion current,
        TranslationLearningBatch batch)
    {
        // Occupied keys: for each one the first row that occupied it and its pattern are remembered.
        var occupiedKeys = new Dictionary<string, (string ExampleId, string? PairId, string Pattern)>(
            StringComparer.Ordinal);

        // The rows are iterated in the same order in which the training loop would train them.
        foreach (var example in batch.Examples)
        {
            // A held-out row does not go into training and does not occupy the cell.
            if (example.HeldOut)
                continue;

            // A row with an unknown training recipient is skipped by the training and here as well.
            if (!current.UnitTrainers.ContainsKey(example.UnitId))
                continue;

            // The collision is checked for the semantic tokenizer: only it puts the sentence pattern into
            // a cell BY KEY, that is, only there can the last lesson overwrite the previous one. The
            // nearest-neighbour memory and the checker requirements stack lessons as a list and
            // therefore do not lose one another.
            if (!string.Equals(example.UnitId, TranslationUnitIds.SemanticTokenizer, StringComparison.Ordinal))
                continue;

            // The sentence pattern of this row is read from the correct-answer text.
            var patternRead = DescribeChosenPattern(example.ChosenOutputJson);
            // An unfit value KIND is a controlled refusal of the whole batch, not an exception thrown out.
            // The reason and the code come from the read itself, here they are only supplemented by the row.
            if (!patternRead.IsSuccess)
                return OperationResult<bool>.Fail(
                    $"Строка '{example.ExampleId}' партии '{batch.BatchId}': {patternRead.ErrorMessage}",
                    patternRead.ErrorCode ?? ChosenOutputNotObjectErrorCode);

            // An empty value is an allowed case: the tokenizer trainer will skip such a row, and the batch
            // stays accepted. Such a row does not occupy the cell by key.
            var pattern = patternRead.Value;
            // A row without a readable pattern will be skipped by the tokenizer training anyway.
            if (pattern is null)
                continue;

            // The working key of the row in the shape in which the memory will see it.
            var key = TranslationSemanticKey.Canonicalize(example.SemanticSignature);
            // An empty key does not occupy a cell.
            if (key.Length == 0)
                continue;

            // The key is free: the row occupies it and is remembered as the first.
            if (!occupiedKeys.TryGetValue(key, out var first))
            {
                occupiedKeys[key] = (example.ExampleId, example.PairId, pattern);
                continue;
            }

            // The key is occupied by the same quantity: this is one and the same lesson, there is nothing to lose.
            if (string.Equals(first.Pattern, pattern, StringComparison.Ordinal))
                continue;

            // The key is occupied by a DIFFERENT pattern: both row numbers, both provenances and both
            // patterns are named, so that a human sees exactly which lessons collided and with what.
            return OperationResult<bool>.Fail(
                $"Рабочий ключ '{key}' занят двумя строками партии '{batch.BatchId}' с несовместимым " +
                $"содержимым: строка '{first.ExampleId}' (происхождение '{first.PairId ?? "не названо"}') " +
                $"учит образцу предложения '{first.Pattern}', а строка '{example.ExampleId}' " +
                $"(происхождение '{example.PairId ?? "не названо"}') учит образцу '{pattern}'. " +
                $"Партия не применена, состояние переводчика не менялось.",
                "TRANSLATION_SEMANTIC_KEY_COLLISION");
        }

        // No key is occupied twice incompatibly: the batch may be applied.
        return OperationResult<bool>.Ok(true);
    }

    // DescribeChosenPattern returns the sentence pattern from the correct-answer text of a row as
    // TEXT, and null when the field is absent. There is deliberately no parsing into the typed
    // contract here: this pass compares two rows of a batch with each other, while the owner of the
    // typed contract stays the unit trainer itself.
    private static OperationResult<string?> DescribeChosenPattern(string chosenOutputJson)
    {
        try
        {
            // The text is parsed as a document; by this point the syntax has already been checked.
            using var document = JsonDocument.Parse(chosenOutputJson);

            // The KIND of the root value is checked BEFORE any property read.
            //
            // What was wrong. Previously this pass read a property of the root
            // element straight away. For a valid but NOT object value — an empty array, a number, a
            // string — a property read throws, by the contract of the parsing library, an invalid
            // operation exception, while only the text parsing exception was caught here. Therefore
            // the whole pass fell on such an input, and the pass's own refusal on a key collision
            // simply never reached it.
            //
            // Why a kind check specifically, and not a widening of the catch. A catch masks: by it one
            // cannot see which value kind arrived and why it is unfit. A kind check explains and makes
            // it possible to name the actual kind in the reason for the refusal.
            var rootKind = document.RootElement.ValueKind;

            // The allowed empty value is the former quiet skip of the trainer. The semantic
            // tokenizer trainer will read nothing on such an input and will skip the row, while
            // the batch stays accepted. This is not a refusal.
            if (rootKind == JsonValueKind.Null)
                return OperationResult<string?>.Ok(null);

            // Any other NON-object kind is a controlled refusal. The live state stays as it was,
            // because this pass goes before the private copy is assembled and before the publication.
            if (rootKind != JsonValueKind.Object)
                return OperationResult<string?>.Fail(
                    $"Текст правильного ответа строки обучения имеет вид '{rootKind}', а не объект, " +
                    "поэтому образец предложения прочитать нельзя. Партия не применена, состояние " +
                    "переводчика не менялось.",
                    ChosenOutputNotObjectErrorCode);

            // The root kind is an object, so a property read is lawful. The field name in this contract
            // is written with a capital letter.
            if (document.RootElement.TryGetProperty("Pattern", out var pattern))
                return OperationResult<string?>.Ok(pattern.ToString());

            // A lower-case spelling is also accepted: this way the text stays readable for both ways of
            // writing field names, and the pass does not depend on the caller's writing settings.
            return OperationResult<string?>.Ok(
                document.RootElement.TryGetProperty("pattern", out var lowerCasePattern)
                    ? lowerCasePattern.ToString()
                    : null);
        }
        catch (JsonException)
        {
            // An unreadable text is the concern of the readability check, not of this pass: that check
            // goes earlier and gives its own refusal code.
            return OperationResult<string?>.Ok(null);
        }
    }

    // DescribeUnreadableJson returns a human reason when a text cannot be read as a
    // JSON document, and null when the syntax is correct. Only the syntax is checked:
    // this check does not promise that the text matches the type and the meaning of the
    // data structure, and it does not close that case.
    private static string? DescribeUnreadableJson(string json)
    {
        // An empty or whitespace text is not a JSON document: the unit trainer will
        // read nothing from it and would abort the work through the parser.
        if (string.IsNullOrWhiteSpace(json))
            return "value is empty";

        try
        {
            // Parsing without building an object: only the syntax of the document is checked.
            // The text "null" is syntactically correct and stays the former quiet skip of the
            // trainer, and does not turn into a new error of the batch.
            using var document = JsonDocument.Parse(json);
            // The document was parsed: there is no reason for a refusal.
            return null;
        }
        catch (JsonException ex)
        {
            // The parser message is preserved as the refusal reason of exactly this row.
            return ex.Message;
        }
    }

    // EvaluateAsync is a member of the trainable machine contract, and its signature must match
    // the one declared in the contract WORD FOR WORD: the evaluation set and the cancellation sign, exactly two arguments.
    //
    // What was broken and why it matters. A former edit added a third argument here — even if an
    // optional one. In C# a method with an extra argument does NOT implement an interface member:
    // the signature itself must match, not only the name. Therefore the class stopped satisfying
    // the trainable machine contract, and the translation domain stopped building. The build of
    // this domain is not checked by the experiments, so the breakage reached the branch unnoticed.
    public Task<OperationResult<LearningEvaluationResult>> EvaluateAsync(
        LearningEvaluationSet<TranslationDomain> evalSet,
        CancellationToken ct = default)
        // Delegation without a named version condition: the behaviour of the former callers does not
        // change, because no caller named this argument before.
        => EvaluateAtVersionAsync(evalSet, expectedStateVersion: null, ct);

    // EvaluateAtVersionAsync is the same measurement, but the caller NAMES the state version whose
    // quality it intended to measure.
    //
    // Why a separate name and not an overload by the number of arguments: optional arguments
    // together with overloads give call ambiguity, and then the choice of the method would depend
    // on whether the caller named the optional argument. A separate name creates no such ambiguity.
    //
    // When the version is named, the measurement will not start on another version: a number taken
    // not from the version that was meant to be measured must not be ascribed to either of them.
    public async Task<OperationResult<LearningEvaluationResult>> EvaluateAtVersionAsync(
        LearningEvaluationSet<TranslationDomain> evalSet,
        // The type is a LONG integer for the same reason as in batch training: the number comes from
        // the public version property, which hands out a long.
        long? expectedStateVersion,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return OperationResult<LearningEvaluationResult>.Fail("Evaluation cancelled.", "CANCELLED");

        if (evalSet is null)
            return OperationResult<LearningEvaluationResult>.Fail("Evaluation set is required.", "EVAL_SET_REQUIRED");

        if (evalSet.EvaluationItems.Count == 0)
            return OperationResult<LearningEvaluationResult>.Fail(
                "Evaluation set must contain at least one item.", "EVAL_SET_EMPTY");

        // The version is fixed once for the whole evaluation: all rows of the set are measured
        // by ONE state, even if a new version is published during the measurement.
        var measuredVersion = CurrentVersion();

        // The version condition named by the caller is checked BEFORE the measurement: if the state
        // has moved forward, there is nothing to measure — another version was meant. The refusal names both quantities.
        if (expectedStateVersion is not null && expectedStateVersion.Value != measuredVersion.VersionNumber)
            return OperationResult<LearningEvaluationResult>.Fail(
                $"Измерить собирались версию состояния номер {expectedStateVersion.Value}, а сейчас " +
                $"опубликована версия номер {measuredVersion.VersionNumber}. Измерение не " +
                "начиналось: число не той версии не приписывается ни к одной из них, повторное " +
                "измерение — отдельное решение вызывающего.",
                MeasuredVersionChangedErrorCode);

        var heldOutAccuracyMeasured = measuredVersion.HasStructuredTraining;
        var accuracy = 0.0;
        if (heldOutAccuracyMeasured)
        {
            var correct = 0;
            foreach (var item in evalSet.EvaluationItems)
            {
                var translated = await TranslateForEvaluationAsync(measuredVersion, item.Prompt, ct);
                // A cancellation is not an incorrect translation and does not publish the measured accuracy.
                if (ct.IsCancellationRequested || translated.ErrorCode == "CANCELLED")
                    return OperationResult<LearningEvaluationResult>.Fail("Evaluation cancelled.", "CANCELLED");
                if (translated.IsSuccess &&
                    string.Equals(translated.Value, item.ExpectedResponse, StringComparison.Ordinal))
                {
                    correct++;
                }
            }

            accuracy = correct / (double)evalSet.EvaluationItems.Count;
            // The measurement is bound to THAT VERSION which was measured.
            //
            // What was wrong. Previously the measured accuracy was written over the FRESHEST version. The
            // argument was "otherwise a publication that passed during the measurement would be thrown
            // back". The argument is correct in itself, but the consequence is worse than the illness: a
            // number taken from the OLD state was ascribed to the NEW version. That is, quality was
            // declared about something nobody had measured.
            //
            // What it became. The write is conditional on the measured version. If a new version was
            // published while the measurement ran, the number is NOT ascribed to it: the evaluation returns
            // a refusal naming both identities, and the caller itself decides whether to measure again. The
            // old version is not overwritten by anything in that case, because no write happens at all.
            // The observation point before the conditional write of the number. In the product it is empty;
            // an observer can let another writer's publication pass here, so that the case "one version was
            // measured, while another is published" happens definitely, and not by a coincidence of timing.
            BeforeMeasuredAccuracyPublishBarrier?.Invoke();

            // The last cancellation check immediately before the publication of the metric.
            if (ct.IsCancellationRequested)
                return OperationResult<LearningEvaluationResult>.Fail("Evaluation cancelled.", "CANCELLED");

            if (!TryPublishVersion(
                    measuredVersion,
                    measuredVersion with { AccuracyAfterLastBatch = accuracy }, out var observed))
            {
                // Both identities are named: the version that was measured, and the version that is published
                // now. To ascribe the number to the wrong version is a lie about the measurement.
                return OperationResult<LearningEvaluationResult>.Fail(
                    $"Измерение качества снято на версии состояния номер " +
                    $"{measuredVersion.VersionNumber}, а CAS наблюдал версию номер " +
                    $"{observed.VersionNumber}. Число к другой версии не приписывается: " +
                    "записи не было, прежнее состояние не менялось, повторное измерение — " +
                    "отдельное решение вызывающего.",
                    MeasuredVersionChangedErrorCode);
            }
        }

        const double gateThreshold = 0.75;
        var meetsAccuracyTarget = heldOutAccuracyMeasured && accuracy >= gateThreshold;
        var gateNote = heldOutAccuracyMeasured
            ? $"REWARD_MARGIN_UNAVAILABLE: preference comparison was not evaluated; " +
              $"structured unit held_out_accuracy_measured=true; " +
              $"accuracy_target_met={meetsAccuracyTarget}; " +
              $"accuracy={accuracy:F4}; threshold={gateThreshold:F4}"
            : "REWARD_MARGIN_UNAVAILABLE: preference comparison was not evaluated; " +
              "legacy scaffold held_out_accuracy_measured=false; " +
              "accuracy_target_met=false; accuracy=0.0000; threshold=unavailable";

        var result = new LearningEvaluationResult(
            EvaluationId: evalSet.EvaluationId,
            RowsEvaluated: evalSet.EvaluationItems.Count,
            Accuracy: accuracy,
            RewardMargin: 0.0,
            PassesGate: meetsAccuracyTarget,
            GateNote: gateNote);

        return OperationResult<LearningEvaluationResult>.Ok(result);
    }

    // ExportAsync returns a metadata-only LearningMachineExport record.
    // It does NOT persist trained unit state. For trained-state persistence use SaveCheckpointAsync.
    // CheckpointRef is a placeholder string — it does not point to a file containing weights.
    public Task<OperationResult<LearningMachineExport>> ExportAsync(CancellationToken ct = default)
    {
        // Return early if cancellation was requested before doing any work.
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<LearningMachineExport>.Fail("Export cancelled.", "CANCELLED"));

        // One read of the version: all fields of the metadata record are taken from it, so
        // the version number and the accuracy in one record refer to one state by construction.
        var current = CurrentVersion();

        // Build a metadata record. CheckpointRef here is not a file path — it is a placeholder.
        // For a real checkpoint that restores trained state, call SaveCheckpointAsync instead.
        var export = new LearningMachineExport(
            MachineId: MachineId,
            DomainTag: DomainTag,
            Version: current.SemanticVersion,
            CheckpointRef: $"{MachineId}/{current.SemanticVersion}/checkpoint",
            ManifestRef: $"{MachineId}/{current.SemanticVersion}/manifest.json",
            AccuracyAtExport: current.AccuracyAfterLastBatch,
            ExportedAtUtc: DateTimeOffset.UtcNow);

        return Task.FromResult(OperationResult<LearningMachineExport>.Ok(export));
    }

    // ImportAsync restores only scalar metadata (version, accuracy) from an export record.
    // It does NOT restore trained unit state. For full restore from disk use LoadCheckpointAsync.
    // This method is the metadata counterpart to ExportAsync — not a trained-model load path.
    public Task<OperationResult<bool>> ImportAsync(
        LearningMachineExport export,
        CancellationToken ct = default)
    {
        // Return early if cancellation was requested.
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<bool>.Fail("Import cancelled.", "CANCELLED"));

        // Validate the export record before reading any fields.
        if (export is null)
            return Task.FromResult(OperationResult<bool>.Fail("Export record is required.", "EXPORT_REQUIRED"));

        // Verify the machine identity before restoring any scalar fields.
        if (!string.Equals(export.MachineId, MachineId, StringComparison.Ordinal))
            return Task.FromResult(OperationResult<bool>.Fail(
                $"Export machine id '{export.MachineId}' does not match '{MachineId}'.", "MACHINE_ID_MISMATCH"));

        // Verify the domain tag before restoring any scalar fields.
        if (!string.Equals(export.DomainTag, DomainTag, StringComparison.Ordinal))
            return Task.FromResult(OperationResult<bool>.Fail(
                $"Export domain tag '{export.DomainTag}' does not match '{DomainTag}'.", "DOMAIN_TAG_MISMATCH"));

        // Restore only the scalar metadata — trained unit state is NOT restored here.
        // Both scalar quantities are published by one replacement of the version, so
        // a reader cannot see a new version number with the former accuracy.
        var current = CurrentVersion();
        // The publication is conditional on the read base: a load may never overwrite a version that
        // another writer published while this load was being prepared.
        if (!TryPublishVersion(current, current with
        {
            SemanticVersion = export.Version,
            AccuracyAfterLastBatch = export.AccuracyAtExport
        }, out var observed))
        {
            // The live state did not change; a repeated attempt is a separate decision of the caller.
            return Task.FromResult(OperationResult<bool>.Fail(
                DescribeLostUpdate(current, observed, "Загрузка выгрузки модели"),
                StateVersionChangedErrorCode));
        }

        return Task.FromResult(OperationResult<bool>.Ok(true));
    }

    // ExportCheckpoint builds a TranslationMachineCheckpoint from all current trained unit state.
    // This method does NOT write to disk. Call SaveCheckpointAsync to persist.
    // Returns RUNTIME_STATE_UNAVAILABLE if the machine was constructed via the flow-injection path.
    public OperationResult<TranslationMachineCheckpoint> ExportCheckpoint()
    {
        // One read of the version: the export describes exactly one state in its entirety.
        var current = CurrentVersion();

        // Verify that the machine has typed unit references required for checkpoint export.
        if (current.Runtime is null)
            return OperationResult<TranslationMachineCheckpoint>.Fail(
                "Runtime state is not available for this machine.", "RUNTIME_STATE_UNAVAILABLE");

        // The assembly of the record itself is factored out: the same assembly is used by
        // the preparation of the private copy of the state before batch training.
        return OperationResult<TranslationMachineCheckpoint>.Ok(
            BuildCheckpoint(current, current.Runtime));
    }

    // BuildCheckpoint assembles a checkpoint record from ONE state version and its
    // runtime. A pure function: it changes nothing and publishes nothing.
    private static TranslationMachineCheckpoint BuildCheckpoint(
        TranslationPublishedVersion version,
        TranslationRuntime runtime)
    {
        // Map the in-memory training history to checkpoint records.
        var historyEntries = version.TrainingHistory
            .Select(h => new TranslationTrainingHistoryEntryCheckpoint(
                BatchId: h.BatchId,
                RowsTrained: h.RowsTrained,
                AccuracyBefore: h.AccuracyBefore,
                AccuracyAfter: h.AccuracyAfter,
                RewardMargin: h.RewardMargin,
                CpuMs: h.CpuMs,
                PeakRamMb: h.PeakRamMb,
                ElapsedMs: h.ElapsedMs,
                PromotedUnitIds: h.PromotedUnitIds))
            .ToList();

        // Build the top-level checkpoint record from machine fields and all unit exports.
        return new TranslationMachineCheckpoint(
            SchemaVersion: 1,
            MachineId: MachineId,
            DomainTag: DomainTag,
            Version: version.SemanticVersion,
            AccuracyAfterLastBatch: version.AccuracyAfterLastBatch,
            HasStructuredTraining: version.HasStructuredTraining,
            ExportedAtUtc: DateTimeOffset.UtcNow,
            KnnStore: runtime.KnnStore.ExportCheckpoint(),
            SemanticTokenizer: runtime.SemanticTokenizer.ExportCheckpoint(),
            Executors: runtime.Executors.Values.Select(e => e.ExportCheckpoint()).ToList(),
            QualityVerifier: runtime.Verifier.ExportCheckpoint(),
            TrainingHistory: historyEntries,
            StructuredTrainingIdentities: version.StructuredTrainingIdentities
                .OrderBy(identity => identity.ExampleId, StringComparer.Ordinal)
                .ThenBy(identity => identity.UnitId, StringComparer.Ordinal)
                .ToList(),
            TatoebaLoop: null);  // Runner sets TatoebaLoop when it calls SaveCheckpointAsync.
    }

    // ImportCheckpoint restores all trained unit state from a checkpoint record into this machine.
    // The machine must have been constructed via the default constructor (not the flow-injection path).
    // Validates the complete checkpoint before mutation and returns a stable validation code on failure.
    public OperationResult<bool> ImportCheckpoint(TranslationMachineCheckpoint checkpoint)
    {
        // Validate the checkpoint record is not null.
        if (checkpoint is null)
            return OperationResult<bool>.Fail("Checkpoint is required.", "CHECKPOINT_REQUIRED");

        // Validate the schema version before reading any fields.
        if (checkpoint.SchemaVersion != 1)
            return OperationResult<bool>.Fail(
                $"Checkpoint schema version {checkpoint.SchemaVersion} is not supported.", "CHECKPOINT_SCHEMA_UNSUPPORTED");

        // Validate the machine identity to prevent loading a checkpoint from a different machine.
        if (!string.Equals(checkpoint.MachineId, MachineId, StringComparison.Ordinal))
            return OperationResult<bool>.Fail(
                $"Checkpoint machine id '{checkpoint.MachineId}' does not match '{MachineId}'.", "MACHINE_ID_MISMATCH");

        // Validate the domain tag to prevent loading a checkpoint from a different domain.
        if (!string.Equals(checkpoint.DomainTag, DomainTag, StringComparison.Ordinal))
            return OperationResult<bool>.Fail(
                $"Checkpoint domain tag '{checkpoint.DomainTag}' does not match '{DomainTag}'.", "DOMAIN_TAG_MISMATCH");

        // One read of the current version: it will become the base of the new publication.
        var current = CurrentVersion();

        // Verify typed unit references are present (requires default constructor path).
        if (current.Runtime is null)
            return OperationResult<bool>.Fail(
                "Runtime state is not available for this machine.", "RUNTIME_STATE_UNAVAILABLE");

        // The load goes into a fresh coherent runtime, and not into the live one. Therefore
        // a failure of the check or of the load does not leave the live version half-accepted,
        // while a successful load is published entirely by one replacement of the reference.
        var staged = CreateRuntime();

        // Complete every validation that can fail before mutating this machine or a nested unit.
        var structureValidation = ValidateCheckpointStructure(staged, checkpoint);
        if (!structureValidation.IsSuccess)
            return structureValidation;

        // The load of all trained parts into the runtime copy.
        ApplyCheckpointToRuntime(staged, checkpoint);

        // Rebuild the training history from checkpoint records.
        var restoredHistory = checkpoint.TrainingHistory
            .Select(entry => new LearningBatchResult(
                entry.BatchId,
                entry.RowsTrained,
                entry.AccuracyBefore,
                entry.AccuracyAfter,
                entry.RewardMargin == LegacyUnverifiedRewardMargin
                    ? 0.0
                    : entry.RewardMargin,
                entry.CpuMs,
                entry.PeakRamMb,
                entry.ElapsedMs,
                entry.PromotedUnitIds))
            .ToList();

        // Restore structured example identities for same-type no-replay checks.
        var restoredIdentities = (checkpoint.StructuredTrainingIdentities ?? []).ToList();

        // The publication of the loaded state: the version number, the accuracy, the
        // training sign, the units' memory, the history and the identities become visible together.
        // The publication is conditional on the read base: the loaded state may never overwrite a
        // version published by another writer during the check and the transfer of the values.
        if (!TryPublishVersion(current, current with
        {
            Flow = staged.Flow,
            UnitTrainers = staged.UnitTrainers,
            Runtime = staged,
            SemanticVersion = checkpoint.Version,
            AccuracyAfterLastBatch = checkpoint.AccuracyAfterLastBatch,
            HasStructuredTraining = checkpoint.HasStructuredTraining,
            TrainingHistory = restoredHistory,
            StructuredTrainingIdentities = restoredIdentities
        }, out var observed))
        {
            // The live state did not change; the loaded candidate stays in the private copy.
            return OperationResult<bool>.Fail(
                DescribeLostUpdate(current, observed, "Загрузка контрольной точки"),
                StateVersionChangedErrorCode);
        }

        return OperationResult<bool>.Ok(true);
    }

    // ApplyCheckpointToRuntime transfers all trained parts of a checkpoint record into
    // the PASSED-IN runtime. The caller must first check the record completely:
    // here there is already only the writing of values.
    private static void ApplyCheckpointToRuntime(
        TranslationRuntime runtime,
        TranslationMachineCheckpoint checkpoint)
    {
        // Restore the shared KNN store (all four executors share the same store reference).
        runtime.KnnStore.ImportCheckpoint(checkpoint.KnnStore);

        // Restore the semantic tokenizer corrections.
        runtime.SemanticTokenizer.ImportCheckpoint(checkpoint.SemanticTokenizer);

        // Restore each direction-specific executor by matching on Direction.
        foreach (var executorCheckpoint in checkpoint.Executors)
        {
            // Complete preflight proved that every direction exists exactly once.
            runtime.Executors[executorCheckpoint.Direction].ImportCheckpoint(executorCheckpoint);
        }

        // Restore the quality verifier rules.
        runtime.Verifier.ImportCheckpoint(checkpoint.QualityVerifier);
    }

    private static OperationResult<bool> ValidateCheckpointStructure(
        TranslationRuntime runtime,
        TranslationMachineCheckpoint checkpoint)
    {
        if (checkpoint.Version is null ||
            checkpoint.KnnStore is null ||
            checkpoint.SemanticTokenizer is null ||
            checkpoint.Executors is null ||
            checkpoint.QualityVerifier is null ||
            checkpoint.TrainingHistory is null ||
            !double.IsFinite(checkpoint.AccuracyAfterLastBatch))
        {
            return OperationResult<bool>.Fail(
                "Checkpoint contains a null or non-finite required top-level value.",
                "CHECKPOINT_STRUCTURE_INVALID");
        }

        if (checkpoint.Executors.Any(executor => executor is null))
            return OperationResult<bool>.Fail(
                "Checkpoint contains a null executor entry.", "CHECKPOINT_STRUCTURE_INVALID");

        foreach (var executorCheckpoint in checkpoint.Executors)
        {
            if (!runtime.Executors.ContainsKey(executorCheckpoint.Direction))
                return OperationResult<bool>.Fail(
                    $"Checkpoint contains unknown executor direction {executorCheckpoint.Direction}.",
                    "EXECUTOR_DIRECTION_UNKNOWN");
        }

        var duplicateDirection = checkpoint.Executors
            .GroupBy(executor => executor.Direction)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateDirection is not null)
            return OperationResult<bool>.Fail(
                $"Checkpoint contains duplicate executor direction {duplicateDirection.Key}.",
                "EXECUTOR_DIRECTION_DUPLICATE");

        var missingDirections = runtime.Executors.Keys
            .Except(checkpoint.Executors.Select(executor => executor.Direction))
            .Order()
            .ToArray();
        if (missingDirections.Length > 0)
            return OperationResult<bool>.Fail(
                $"Checkpoint missing executors for directions: {string.Join(", ", missingDirections)}",
                "EXECUTOR_DIRECTIONS_INCOMPLETE");

        if (checkpoint.KnnStore.Entries is null ||
            checkpoint.KnnStore.Entries.Any(entry =>
                entry is null ||
                entry.Signature is null ||
                entry.Source is null ||
                entry.Target is null))
        {
            return OperationResult<bool>.Fail(
                "Checkpoint KNN state is incomplete.", "CHECKPOINT_STRUCTURE_INVALID");
        }

        if (checkpoint.SemanticTokenizer.PatternCorrections is null ||
            checkpoint.SemanticTokenizer.SignatureCorrections is null ||
            checkpoint.SemanticTokenizer.PatternCorrections.Any(entry =>
                entry is null || entry.Signature is null) ||
            checkpoint.SemanticTokenizer.SignatureCorrections.Any(entry =>
                entry is null ||
                entry.NormalizedRawText is null ||
                entry.TokenizerSignature is null))
        {
            return OperationResult<bool>.Fail(
                "Checkpoint semantic-tokenizer state is incomplete.", "CHECKPOINT_STRUCTURE_INVALID");
        }

        // The record shape of the training annotation is checked BEFORE any write into the live state.
        // Otherwise a saved state with a contradictory tag set — for example one naming both the past
        // and the present tense of one record at once — would get into the trained machine and would
        // again drive the tags apart from the corrected answer.
        foreach (var entry in checkpoint.SemanticTokenizer.SignatureCorrections)
        {
            // An unknown record shape is not read: what the fields mean in it is not known here.
            if (entry.AnnotationVersion is not (TranslationTokenizerAnnotationVersions.Legacy
                or TranslationTokenizerAnnotationVersions.ConsistentTagSet))
                return OperationResult<bool>.Fail(
                    $"Сохранённая поправка разборщика смысла '{entry.NormalizedRawText}' объявляет " +
                    $"неизвестную форму записи учебной аннотации {entry.AnnotationVersion}. Загрузка " +
                    $"отменена, состояние переводчика не менялось.",
                    "CHECKPOINT_TOKENIZER_ANNOTATION_VERSION_UNSUPPORTED");

            // The former record shape cannot carry a tag set: such a record had nowhere to take it from,
            // and to declare it corrected means passing the old off as the new.
            if (entry.AnnotationVersion == TranslationTokenizerAnnotationVersions.Legacy &&
                entry.RuleTags is { Count: > 0 })
                return OperationResult<bool>.Fail(
                    $"Сохранённая поправка разборщика смысла '{entry.NormalizedRawText}' объявлена " +
                    $"прежней формой записи, но несёт набор учебных пометок. Загрузка отменена, " +
                    $"состояние переводчика не менялось.",
                    "CHECKPOINT_TOKENIZER_ANNOTATION_INVALID");

            // The new record shape must carry a tag set: otherwise there is nothing to reconcile the keys
            // with after the load.
            if (entry.AnnotationVersion == TranslationTokenizerAnnotationVersions.ConsistentTagSet &&
                entry.RuleTags is null)
                return OperationResult<bool>.Fail(
                    $"Сохранённая поправка разборщика смысла '{entry.NormalizedRawText}' объявлена " +
                    $"согласованной записью, но набора учебных пометок не несёт. Загрузка отменена, " +
                    $"состояние переводчика не менялось.",
                    "CHECKPOINT_TOKENIZER_ANNOTATION_INVALID");

            // The set itself is checked by the same measure as during training: there are no empty tags and
            // no two different tenses on one record.
            var annotation = TranslationVerifiedRuleTags.ValidateTrainedAnnotation(entry.RuleTags);
            if (!annotation.IsSuccess)
                return OperationResult<bool>.Fail(
                    $"Сохранённая поправка разборщика смысла '{entry.NormalizedRawText}' несёт " +
                    $"негодный набор учебных пометок: {annotation.ErrorMessage} Загрузка отменена, " +
                    $"состояние переводчика не менялось.",
                    "CHECKPOINT_TOKENIZER_ANNOTATION_INVALID");
        }

        // The migration of old saved memory to the canonical key shape is checked BEFORE any single
        // write into the live state. Two records of the former shape that differed only by the training
        // pair number converge into one canonical key; if their sentence patterns are different, the
        // migration would lose one of the lessons. Such a load is rejected entirely.
        var migratedPatternKeys =
            new Dictionary<string, (string LegacySignature, SentencePattern Pattern)>(StringComparer.Ordinal);

        // The records are iterated in the order in which the load would restore them.
        foreach (var entry in checkpoint.SemanticTokenizer.PatternCorrections)
        {
            // The key is brought to the shape in which it will stand in memory after the load.
            var migratedKey = TranslationSemanticKey.Canonicalize(entry.Signature);
            // An empty key does not occupy a cell and cannot collide.
            if (migratedKey.Length == 0)
                continue;

            // The key is free: the record occupies it and is remembered as the first.
            if (!migratedPatternKeys.TryGetValue(migratedKey, out var first))
            {
                migratedPatternKeys[migratedKey] = (entry.Signature, entry.Pattern);
                continue;
            }

            // The key is occupied by the same pattern: this is one and the same correction, there is nothing to lose.
            if (first.Pattern == entry.Pattern)
                continue;

            // The key is occupied by a DIFFERENT pattern: both former keys and both patterns are named, so
            // that it is visible exactly which saved lessons converged and in what they diverge.
            return OperationResult<bool>.Fail(
                $"Сохранённая память разборщика смысла не переносится: ключи '{first.LegacySignature}' и " +
                $"'{entry.Signature}' сходятся в один рабочий ключ '{migratedKey}', но учат разным " +
                $"образцам предложения — '{first.Pattern}' и '{entry.Pattern}'. Загрузка отменена, " +
                $"состояние переводчика не менялось.",
                "TRANSLATION_SEMANTIC_KEY_COLLISION");
        }

        foreach (var executor in checkpoint.Executors)
        {
            if (executor.WordMap is null ||
                executor.SurfaceWordMap is null ||
                executor.PhraseMap is null ||
                executor.ExactSourceMap is null ||
                executor.WordMap.Any(entry =>
                    entry is null || entry.Lemma is null || entry.Target is null) ||
                HasInvalidStringMapEntry(executor.SurfaceWordMap) ||
                HasInvalidStringMapEntry(executor.PhraseMap) ||
                HasInvalidStringMapEntry(executor.ExactSourceMap))
            {
                return OperationResult<bool>.Fail(
                    $"Checkpoint executor state for {executor.Direction} is incomplete.",
                    "CHECKPOINT_STRUCTURE_INVALID");
            }

            // Check the versioned exact translation memory of this executor. This runs inside
            // structure validation, which the importer calls before it touches any live state,
            // so a broken or ambiguous exact memory can never half-replace the accepted model.
            var exactMemoryValidation = ValidateExecutorExactSourceMemory(executor);
            if (!exactMemoryValidation.IsSuccess)
                return exactMemoryValidation;
        }

        if (checkpoint.QualityVerifier.ConceptRules is null ||
            checkpoint.QualityVerifier.RequiredTermsBySignature is null ||
            checkpoint.QualityVerifier.RequiredTermsBySourceMarker is null ||
            checkpoint.QualityVerifier.ConceptRules.Any(rule =>
                rule is null || rule.Required is null) ||
            HasInvalidVerifierStringList(checkpoint.QualityVerifier.RequiredTermsBySignature) ||
            HasInvalidVerifierStringList(checkpoint.QualityVerifier.RequiredTermsBySourceMarker))
        {
            return OperationResult<bool>.Fail(
                "Checkpoint quality-verifier state is incomplete.", "CHECKPOINT_STRUCTURE_INVALID");
        }

        if (checkpoint.TrainingHistory.Any(entry =>
                entry is null ||
                entry.BatchId is null ||
                entry.PromotedUnitIds is null ||
                entry.PromotedUnitIds.Any(unitId => unitId is null) ||
                !double.IsFinite(entry.AccuracyBefore) ||
                !double.IsFinite(entry.AccuracyAfter) ||
                !double.IsFinite(entry.RewardMargin)))
        {
            return OperationResult<bool>.Fail(
                "Checkpoint training history is incomplete or non-finite.",
                "CHECKPOINT_STRUCTURE_INVALID");
        }

        if (checkpoint.StructuredTrainingIdentities is not null &&
            checkpoint.StructuredTrainingIdentities.Any(identity =>
                identity is null ||
                identity.ExampleId is null ||
                identity.SourceId is null ||
                identity.UnitId is null ||
                identity.BatchId is null))
        {
            return OperationResult<bool>.Fail(
                "Checkpoint structured-training identity state is incomplete.",
                "CHECKPOINT_STRUCTURE_INVALID");
        }

        if (checkpoint.TatoebaLoop is not null &&
            (checkpoint.TatoebaLoop.PrivatePairsPath is null ||
             checkpoint.TatoebaLoop.AcceptedTrainingRows is null ||
             checkpoint.TatoebaLoop.SkippedRows is null ||
             checkpoint.TatoebaLoop.AcceptedTrainingRows.Any(IsInvalidPilotPairReference) ||
             checkpoint.TatoebaLoop.SkippedRows.Any(IsInvalidPilotPairReference) ||
             checkpoint.TatoebaLoop.BestRuntimeProductAccuracy is double bestAccuracy &&
             !double.IsFinite(bestAccuracy)))
        {
            return OperationResult<bool>.Fail(
                "Checkpoint Tatoeba loop state is incomplete or non-finite.",
                "CHECKPOINT_STRUCTURE_INVALID");
        }

        return OperationResult<bool>.Ok(true);
    }

    // ValidateExecutorExactSourceMemory checks the exact translation memory of one executor
    // checkpoint and names the exact reason for a refusal.
    //
    // Why this is strict. The exact memory holds "this source text in this topic translates to
    // this", and the address of a cell is the pair (topic, source). An old saved file addressed
    // the same memory by source text alone, so its topic is simply absent. Reconstructing it is
    // impossible: from the saved pair "bank -> берег" (river bank) nobody can tell whether the lesson was
    // taught in the river topic or in the finance topic. Therefore an old file whose exact
    // memory is non-empty is refused instead of being relabelled "general", guessed from the
    // translation, or quietly retrained. An old file whose exact memory is empty has no lost
    // topic and is accepted as an empty contextual memory.
    private static OperationResult<bool> ValidateExecutorExactSourceMemory(
        ExecutorUnitCheckpoint executor)
    {
        // The nested version of the exact memory is independent of the container's own version.
        var version = executor.ExactSourceKeyVersion;

        // A version this product cannot read is refused outright; guessing it would silently
        // reinterpret somebody else's saved memory as if it were ours.
        if (version != TranslationExactSourceKey.LegacySourceOnlyVersion &&
            version != TranslationExactSourceKey.ContextualTopicVersion)
        {
            return OperationResult<bool>.Fail(
                $"Checkpoint executor {executor.Direction} declares unsupported exact-source key " +
                $"version {version}; supported versions are " +
                $"{TranslationExactSourceKey.LegacySourceOnlyVersion} and " +
                $"{TranslationExactSourceKey.ContextualTopicVersion}.",
                "CHECKPOINT_EXACT_SOURCE_SCHEMA_UNSUPPORTED");
        }

        // The contextual entries of this executor, which legacy files do not have at all.
        var topicEntries = executor.TopicSourceMap;

        if (version == TranslationExactSourceKey.LegacySourceOnlyVersion)
        {
            // Legacy content carrying contextual entries contradicts its own declared version;
            // the two halves would disagree about which set is the authoritative memory.
            if (topicEntries is not null && topicEntries.Count > 0)
            {
                return OperationResult<bool>.Fail(
                    $"Checkpoint executor {executor.Direction} declares legacy exact-source key " +
                    "version but carries contextual topic entries.",
                    "CHECKPOINT_EXACT_SOURCE_STATE_INVALID");
            }

            // Legacy content with a non-empty source-only memory is refused on purpose: the lost
            // topic of each entry cannot be recovered. This is a deliberate compatibility
            // tightening named by the transfer plan, not a missing migration step.
            if (executor.ExactSourceMap.Count > 0)
            {
                return OperationResult<bool>.Fail(
                    $"Checkpoint executor {executor.Direction} carries a legacy source-only exact " +
                    "memory whose topic context cannot be recovered; migrating that content needs " +
                    "additional source data and is a separate assignment.",
                    "CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED");
            }

            // Legacy content with an empty exact memory loses nothing and is accepted.
            return OperationResult<bool>.Ok(true);
        }

        // From here the content declares the contextual version. A missing collection is not the
        // same thing as an empty collection: an untrained executor must still carry a real list.
        if (topicEntries is null)
        {
            return OperationResult<bool>.Fail(
                $"Checkpoint executor {executor.Direction} declares the contextual exact-source " +
                "key version but carries no topic-source collection.",
                "CHECKPOINT_EXACT_SOURCE_STATE_INVALID");
        }

        // Contextual content requires the legacy list to be empty. Two non-empty authoritative
        // sets are refused rather than silently merged or silently preferred one over the other.
        if (executor.ExactSourceMap.Count > 0)
        {
            return OperationResult<bool>.Fail(
                $"Checkpoint executor {executor.Direction} carries both a non-empty legacy " +
                "source-only exact memory and a contextual topic memory; exactly one " +
                "authoritative set is allowed.",
                "CHECKPOINT_EXACT_SOURCE_STATE_INVALID");
        }

        // Addresses already seen in this collection, used to catch two entries claiming one cell.
        var seenKeys = new HashSet<TranslationExactSourceKey>();
        foreach (var entry in topicEntries)
        {
            // A null row or an empty translation is not a usable cell of the memory.
            if (entry is null || string.IsNullOrWhiteSpace(entry.Target))
            {
                return OperationResult<bool>.Fail(
                    $"Checkpoint executor {executor.Direction} carries a contextual exact-memory " +
                    "entry with no translation.",
                    "CHECKPOINT_EXACT_SOURCE_STATE_INVALID");
            }

            // Both halves of the saved address must already be canonical. Re-normalizing them
            // here would move the lesson into a cell the file never named.
            if (!TranslationExactSourceKey.TryCreateFromStoredPair(
                    entry.TopicDomain, entry.Source, out var key))
            {
                return OperationResult<bool>.Fail(
                    $"Checkpoint executor {executor.Direction} carries a contextual exact-memory " +
                    "entry whose topic or source is empty or not in canonical form.",
                    "CHECKPOINT_EXACT_SOURCE_STATE_INVALID");
            }

            // Two entries that normalize to one address would make the restored memory depend on
            // collection order; that is refused instead of letting the last row win.
            if (!seenKeys.Add(key))
            {
                return OperationResult<bool>.Fail(
                    $"Checkpoint executor {executor.Direction} carries two contextual exact-memory " +
                    $"entries for one address (topic '{entry.TopicDomain}', source '{entry.Source}').",
                    "CHECKPOINT_EXACT_SOURCE_KEY_DUPLICATE");
            }
        }

        // Every entry carries a canonical unique address and a translation.
        return OperationResult<bool>.Ok(true);
    }

    private static bool HasInvalidStringMapEntry(
        IReadOnlyList<ExecutorStringMapEntryCheckpoint> entries)
        => entries.Any(entry =>
            entry is null || entry.Key is null || entry.Value is null);

    private static bool HasInvalidVerifierStringList(
        IReadOnlyList<QualityVerifierStringListCheckpoint> entries)
        => entries.Any(entry =>
            entry is null ||
            entry.Key is null ||
            entry.Values is null ||
            entry.Values.Any(value => value is null));

    private static bool IsInvalidPilotPairReference(TatoebaPilotPairRefCheckpoint entry)
        => entry is null ||
           entry.Direction is null ||
           entry.SourcePattern is null;

    // SaveCheckpointAsync serialises the machine to a JSON checkpoint file at checkpointPath.
    // Uses a tmp-then-move atomic write to avoid leaving a partially written file on crash.
    // Returns a LearningMachineExport whose CheckpointRef is the absolute checkpoint path.
    // loop is an optional TatoebaPilotLoopCheckpoint set by TatoebaPilotLoopRunner to embed cursor state.
    public async Task<OperationResult<LearningMachineExport>> SaveCheckpointAsync(
        string checkpointPath,
        TatoebaPilotLoopCheckpoint? loop = null,   // caller (TatoebaPilotLoopRunner) passes cursor/history
        CancellationToken ct = default)
    {
        // Validate the checkpoint path before any I/O.
        if (ct.IsCancellationRequested)
            return OperationResult<LearningMachineExport>.Fail("Save cancelled.", "CANCELLED");
        if (string.IsNullOrWhiteSpace(checkpointPath))
            return OperationResult<LearningMachineExport>.Fail(
                "Checkpoint path is required.", "CHECKPOINT_PATH_REQUIRED");

        // Build the in-memory checkpoint record from all trained unit state.
        var exportResult = ExportCheckpoint();
        if (!exportResult.IsSuccess)
            return OperationResult<LearningMachineExport>.Fail(exportResult.ErrorMessage, exportResult.ErrorCode);

        // Inject the optional loop cursor — create a with-copy if loop is provided, otherwise use as-is.
        var checkpointToWrite = loop is null
            ? exportResult.Value!
            : exportResult.Value! with { TatoebaLoop = loop };

        // The conversion to text and the indivisible write are factored out into a SHARED writer: the
        // same temporary-file naming rule and the same order "first the temporary file, then the move"
        // are applied by the write of a losing trained candidate. One rule lives in one place,
        // so it has no weak twin.
        var json = TranslationAtomicJsonWriter.Serialize(checkpointToWrite);
        var written = await TranslationAtomicJsonWriter.WriteAtomicallyAsync(checkpointPath, json, ct);

        // The former exit code is preserved: callers read exactly CHECKPOINT_WRITE_FAILED.
        if (!written.IsSuccess)
            return OperationResult<LearningMachineExport>.Fail(written.ErrorMessage, "CHECKPOINT_WRITE_FAILED");

        // The version number and the accuracy are taken from the record that was really
        // written to disk: otherwise the receipt would carry the numbers of another version.
        var writtenVersion = exportResult.Value!;

        // Return a LearningMachineExport whose CheckpointRef is the resolved absolute path.
        var export = new LearningMachineExport(
            MachineId: MachineId,
            DomainTag: DomainTag,
            Version: writtenVersion.Version,
            CheckpointRef: Path.GetFullPath(checkpointPath),
            ManifestRef: Path.GetFullPath(checkpointPath),
            AccuracyAtExport: writtenVersion.AccuracyAfterLastBatch,
            ExportedAtUtc: DateTimeOffset.UtcNow);

        return OperationResult<LearningMachineExport>.Ok(export);
    }

    // LoadCheckpointAsync reads a JSON checkpoint file and returns a fully restored TranslationMachineLoadResult.
    // This is the only valid post-restart load path. No replay or retraining is performed.
    // Returns CHECKPOINT_NOT_FOUND when the file is absent, CHECKPOINT_READ_FAILED on parse error.
    public static async Task<OperationResult<TranslationMachineLoadResult>> LoadCheckpointAsync(
        string checkpointPath,
        CancellationToken ct = default)
    {
        // Validate the checkpoint path and check file existence before reading.
        if (ct.IsCancellationRequested)
            return OperationResult<TranslationMachineLoadResult>.Fail("Load cancelled.", "CANCELLED");
        if (string.IsNullOrWhiteSpace(checkpointPath))
            return OperationResult<TranslationMachineLoadResult>.Fail(
                "Checkpoint path is required.", "CHECKPOINT_PATH_REQUIRED");
        if (!File.Exists(checkpointPath))
            return OperationResult<TranslationMachineLoadResult>.Fail(
                $"Checkpoint file not found: {checkpointPath}", "CHECKPOINT_NOT_FOUND");

        // Read and deserialise the checkpoint JSON.
        TranslationMachineCheckpoint checkpoint;
        try
        {
            var json = await File.ReadAllTextAsync(checkpointPath, System.Text.Encoding.UTF8, ct);
            var parsed = JsonSerializer.Deserialize<TranslationMachineCheckpoint>(
                json, TranslationCheckpointJsonOptions.Standard);
            if (parsed is null)
                return OperationResult<TranslationMachineLoadResult>.Fail(
                    "Checkpoint deserialisation returned null.", "CHECKPOINT_DESERIALIZE_FAILED");
            checkpoint = parsed;
        }
        catch (Exception ex)
        {
            return OperationResult<TranslationMachineLoadResult>.Fail(ex.Message, "CHECKPOINT_READ_FAILED");
        }

        // Create a fresh machine and restore all trained state from the checkpoint.
        var machine = new TranslationMachine();
        var importResult = machine.ImportCheckpoint(checkpoint);
        if (!importResult.IsSuccess)
            return OperationResult<TranslationMachineLoadResult>.Fail(importResult.ErrorMessage, importResult.ErrorCode);

        // Return the fully restored machine with the runner loop cursor — ready for inference without replay.
        return OperationResult<TranslationMachineLoadResult>.Ok(
            new TranslationMachineLoadResult(machine, checkpoint.TatoebaLoop));
    }

    public Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<ILogicalOrchestrator>.Fail("GetOrchestrator cancelled.", "CANCELLED"));

        // The orchestrator receives not a frozen flow, but a RESOLVER of the current version.
        // Therefore an orchestrator handed out before the publication of a new version works
        // with the new one after it: the former gap "we change one field, while the old
        // orchestrator looks into the former graph" is closed. It resolves the version once per request.
        ILogicalOrchestrator orchestrator = new InlineTranslationOrchestrator(CurrentVersion);
        return Task.FromResult(OperationResult<ILogicalOrchestrator>.Ok(orchestrator));
    }

    // MeasureHeldOutAccuracy measures the accuracy on held-out rows with the PASSED-IN
    // trainers. The batch passes the trainers of its private copy here, so exactly
    // the version that will be published is measured.
    private static double MeasureHeldOutAccuracy(
        IReadOnlyDictionary<string, ITranslationUnitTrainer> trainers,
        IReadOnlyList<TranslationLearningExample> heldOut)
    {
        var scored = heldOut
            .GroupBy(example => example.UnitId)
            .Select(group => trainers.TryGetValue(group.Key, out var trainer)
                ? trainer.MeasureAccuracy(group.ToArray())
                : 0.0)
            .ToArray();

        return scored.Length == 0 ? 0.0 : scored.Average();
    }

    private static double MeasureUnitCoverage(IReadOnlySet<string> trainedUnits)
    {
        var required = new[]
        {
            TranslationUnitIds.SemanticTokenizer,
            TranslationUnitIds.ExecutorRuEn,
            TranslationUnitIds.QualityVerifier
        };

        return required.Count(trainedUnits.Contains) / (double)required.Length;
    }

    // TranslateForEvaluationAsync translates one row of the evaluation set with the GIVEN
    // state version. The version is passed in from outside and does not change for the
    // whole set, so the measurement does not mix two versions between its rows.
    private static async Task<OperationResult<string>> TranslateForEvaluationAsync(
        TranslationPublishedVersion measuredVersion,
        string prompt,
        CancellationToken ct)
    {
        // The fixed version: the resolver always returns exactly it, so
        // all rows of the evaluation set are measured by one and the same state.
        var orchestrator = new InlineTranslationOrchestrator(() => measuredVersion);
        var request = new LogicalOrchestratorRequest(
            RunId: $"eval-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: prompt,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "ru",
                ["target_language"] = "en",
                ["topic_domain"] = "general"
            });

        var result = await orchestrator.RunAsync(request, ct);
        return result.IsSuccess
            ? OperationResult<string>.Ok(result.Value!.FinalHumanResult)
            : OperationResult<string>.Fail(result.ErrorMessage, result.ErrorCode);
    }

    // NextPatchVersion returns the next state version number. A pure
    // function: it changes nothing, and the new number gets into the state only
    // together with the publication of the whole new version, by one replacement of the reference.
    private static string NextPatchVersion(string currentVersion)
    {
        // The number is split into three parts by the former rule of the project.
        var parts = currentVersion.Split('.');
        // An unintelligible number stays as it was: its format must not be invented.
        return parts.Length == 3 && int.TryParse(parts[2], out var patch)
            ? $"{parts[0]}.{parts[1]}.{patch + 1}"
            : currentVersion;
    }

    private static TranslationRuntime CreateRuntime()
    {
        var knnStore = new TranslationKnnStore();
        var semanticTokenizer = new SemanticTokenizerUnit();
        var executorRuEn = new ExecutorUnit(TranslationDirection.RU_EN, knnStore);
        var executorEnRu = new ExecutorUnit(TranslationDirection.EN_RU, knnStore);
        var executorHeEn = new ExecutorUnit(TranslationDirection.HE_EN, knnStore);
        var executorEnHe = new ExecutorUnit(TranslationDirection.EN_HE, knnStore);
        var executorEsEn = new ExecutorUnit(TranslationDirection.ES_EN, knnStore);
        var executorEnEs = new ExecutorUnit(TranslationDirection.EN_ES, knnStore);
        var verifier = new QualityVerifierUnit();

        var adapters = new Dictionary<TranslationDirection, ITranslationDirectionAdapter>
        {
            [TranslationDirection.RU_EN] = new TrainedTranslationAdapter(
                TranslationDirection.RU_EN,
                semanticTokenizer,
                executorRuEn,
                verifier),
            [TranslationDirection.EN_RU] = new TrainedTranslationAdapter(
                TranslationDirection.EN_RU,
                semanticTokenizer,
                executorEnRu,
                verifier),
            [TranslationDirection.HE_EN] = new TrainedTranslationAdapter(
                TranslationDirection.HE_EN,
                semanticTokenizer,
                executorHeEn,
                verifier),
            [TranslationDirection.EN_HE] = new TrainedTranslationAdapter(
                TranslationDirection.EN_HE,
                semanticTokenizer,
                executorEnHe,
                verifier),
            [TranslationDirection.ES_EN] = new TrainedTranslationAdapter(
                TranslationDirection.ES_EN,
                semanticTokenizer,
                executorEsEn,
                verifier),
            [TranslationDirection.EN_ES] = new TrainedTranslationAdapter(
                TranslationDirection.EN_ES,
                semanticTokenizer,
                executorEnEs,
                verifier)
        };

        var trainers = new Dictionary<string, ITranslationUnitTrainer>(StringComparer.Ordinal)
        {
            [semanticTokenizer.UnitId] = semanticTokenizer,
            [executorRuEn.UnitId] = executorRuEn,
            [executorEnRu.UnitId] = executorEnRu,
            [executorHeEn.UnitId] = executorHeEn,
            [executorEnHe.UnitId] = executorEnHe,
            [executorEsEn.UnitId] = executorEsEn,
            [executorEnEs.UnitId] = executorEnEs,
            [verifier.UnitId] = verifier
        };

        // Collect direction → ExecutorUnit map so checkpoint export can access each executor.
        var executorsByDirection = new Dictionary<TranslationDirection, ExecutorUnit>
        {
            [TranslationDirection.RU_EN] = executorRuEn,
            [TranslationDirection.EN_RU] = executorEnRu,
            [TranslationDirection.HE_EN] = executorHeEn,
            [TranslationDirection.EN_HE] = executorEnHe,
            [TranslationDirection.ES_EN] = executorEsEn,
            [TranslationDirection.EN_ES] = executorEnEs
        };

        // Return the expanded runtime with all typed unit references for checkpoint access.
        return new TranslationRuntime(
            new TranslationRoutingFlow(adapters),
            trainers,
            knnStore,
            semanticTokenizer,
            executorsByDirection,
            verifier);
    }

    // TranslationRuntime holds both the inference graph (Flow) and typed concrete unit references.
    // The typed references are required for checkpoint export/import — the flow only exposes adapters.
    private sealed record TranslationRuntime(
        // Flow is the routing graph used for inference (TranslateAsync / GetOrchestratorAsync).
        TranslationRoutingFlow Flow,
        // UnitTrainers is the unit-id → trainer map used for training dispatch.
        IReadOnlyDictionary<string, ITranslationUnitTrainer> UnitTrainers,
        // KnnStore is the shared KNN bridge between training writes and inference reads.
        TranslationKnnStore KnnStore,
        // SemanticTokenizer is the tokenizer unit used during inference and exported in checkpoints.
        SemanticTokenizerUnit SemanticTokenizer,
        // Executors maps each TranslationDirection to its specific ExecutorUnit for checkpoint access.
        IReadOnlyDictionary<TranslationDirection, ExecutorUnit> Executors,
        // Verifier is the quality verifier unit used during inference and exported in checkpoints.
        QualityVerifierUnit Verifier);

    // TranslationPublishedVersion is one PUBLISHED state version of the translation
    // machine in its entirety. The record is immutable: a new version does not edit the
    // former one, but is created beside it and published by one replacement of the machine reference.
    //
    // Why this is needed in human terms. The translation machine holds a coherent graph: the
    // inference flow knows the adapters, the adapters know the same units against which the
    // training goes, and an orchestrator once handed outwards holds the flow. While these parts
    // lay in separate fields, a memory replacement did not reach all of them: the old orchestrator
    // kept answering by the former graph, while partially trained memory was already visible. The
    // version gathers all parts together, so a reader sees either the former state entirely, or the
    // new one entirely, and never a half of a batch.
    private sealed record TranslationPublishedVersion(
        // VersionNumber is the publication number, growing by one with each new
        // version. It is handed outwards in the request reading, so from the answer
        // one sees WHICH version served it.
        long VersionNumber,
        // Flow is the inference flow of this version: the orchestrators of this version answer by it.
        TranslationRoutingFlow Flow,
        // UnitTrainers are the unit trainers of THIS version: the batch training goes through them.
        IReadOnlyDictionary<string, ITranslationUnitTrainer> UnitTrainers,
        // Runtime holds the typed units of this version for state export and
        // load. Null only on the flow-injection path, which the checks apply.
        TranslationRuntime? Runtime,
        // SemanticVersion is the human state version number of the form "0.1.7".
        string SemanticVersion,
        // AccuracyAfterLastBatch is the accuracy measured for this version.
        double AccuracyAfterLastBatch,
        // HasStructuredTraining is the ACCUMULATED fact of this machine's training: whether structured
        // training ever happened by the moment of this version. This is not a property of the last
        // batch: a batch without newly trained units does not cancel the fact, because the former
        // lessons have not gone anywhere from the units' memory. By this field the measurement decides
        // whether to call the trained reader, so substituting it by the number of trained rows of the
        // last batch closed the measurement on a machine that was certainly trained.
        bool HasStructuredTraining,
        // TrainingHistory is the history of the accepted batches of this version.
        IReadOnlyList<LearningBatchResult> TrainingHistory,
        // StructuredTrainingIdentities are the identities of the training rows of this version.
        IReadOnlyList<TranslationStructuredTrainingIdentityCheckpoint> StructuredTrainingIdentities);

    private sealed class InlineTranslationOrchestrator : ILogicalOrchestrator
    {
        // _resolveVersion returns the CURRENT published version. A resolver is
        // stored, and not the flow itself: otherwise an orchestrator handed out before the
        // publication of a new version would stay on the former graph forever.
        private readonly Func<TranslationPublishedVersion> _resolveVersion;

        public InlineTranslationOrchestrator(Func<TranslationPublishedVersion> resolveVersion)
        {
            // The version resolver is mandatory: without it the orchestrator does not know what to read.
            _resolveVersion = resolveVersion ?? throw new ArgumentNullException(nameof(resolveVersion));
        }

        public async Task<OperationResult<LogicalOrchestratorResult>> RunAsync(
            LogicalOrchestratorRequest request,
            CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
                return OperationResult<LogicalOrchestratorResult>.Fail("Translation orchestrator cancelled.", "CANCELLED");

            if (request is null)
                return OperationResult<LogicalOrchestratorResult>.Fail("Orchestrator request is required.", "REQUEST_REQUIRED");

            // The version is resolved EXACTLY ONCE per request, and the whole further
            // request goes through this flow. Therefore the publication of a new version
            // in the middle of a request cannot mix two states in one answer: a started
            // request will finish on the former version, the next one will take the new one.
            var version = _resolveVersion();
            // The flow is taken from the same resolved version, there is no second read.
            var flow = version.Flow;

            var srcLang = ReadString(request.Metadata, "source_language", "en");
            var tgtLang = ReadString(request.Metadata, "target_language", "en");
            var topicDomain = ReadString(request.Metadata, "topic_domain", "general");

            var translationRequest = new TranslationRoutingRequest(
                SourceLanguage: srcLang ?? "en",
                TargetLanguage: tgtLang ?? "en",
                TopicDomain: topicDomain ?? "general",
                InputText: request.UserRequest);

            var flowRequest = new LogicalFlowRequest<TranslationRoutingRequest>(
                RunId: request.RunId,
                FlowId: TranslationRoutingFlow.FlowId,
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                Input: translationRequest,
                Flags: request.Flags ?? new LogicalExecutionFlags(),
                Metadata: request.Metadata);

            var flowResult = await flow.ExecuteAsync(flowRequest, cancellationToken);
            if (!flowResult.IsSuccess)
                return OperationResult<LogicalOrchestratorResult>.Fail(flowResult.ErrorMessage, flowResult.ErrorCode);

            // The version reading is added to the readings of the flow: the answer itself
            // reports the number of the version that served it. The number is taken from
            // the ONE version resolution at the start of the request, there is no second read,
            // so one answer cannot carry the numbers of two versions.
            var stampedMetrics = new Dictionary<string, string>(
                flowResult.Value!.Metrics, StringComparer.Ordinal)
            {
                [StateVersionMetricKey] =
                    version.VersionNumber.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
            // The flow result is copied with the added reading: the flow itself
            // does not lose its own readings and does not overwrite anything.
            var stampedFlowResult = flowResult.Value with { Metrics = stampedMetrics };

            var orchestratorResult = new LogicalOrchestratorResult(
                ScenarioId: request.ScenarioId,
                SelectedFlowId: TranslationRoutingFlow.FlowId,
                OverallVerdict: stampedFlowResult.OverallVerdict,
                FinalHumanResult: stampedFlowResult.FinalHumanResult,
                AppliedFlags: request.Flags ?? new LogicalExecutionFlags(),
                FlowResult: stampedFlowResult);

            return OperationResult<LogicalOrchestratorResult>.Ok(orchestratorResult);
        }

        private static string? ReadString(
            IReadOnlyDictionary<string, object> metadata,
            string key,
            string? defaultValue)
        {
            if (!metadata.TryGetValue(key, out var value))
                return defaultValue;

            return value?.ToString() ?? defaultValue;
        }
    }
}
