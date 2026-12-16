// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ModelServer;

using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;
using LoRA;
using TransformerModel;

/// <summary>
/// The ordinal steps of the coordinator of supervised-only training continuation. The order
/// is fixed by numbers, because the order itself is the subject of the contract: the transaction
/// of the selection is opened BEFORE the admission to a new edit is checked, otherwise an already accepted
/// repeat of the same selection would wrongly be considered stale.
/// </summary>
internal enum CodeDocumentationSupervisedContinuationStep
{
    /// <summary>The opaque selection is resolved to a verified grant.</summary>
    ResolveGrant = 1,

    /// <summary>The own training transaction of this selection is opened.</summary>
    OpenOwnTransaction = 2,

    /// <summary>The admission to a new edit is checked: parent, cursor, kind of work.</summary>
    VerifyNewMutationAdmission = 3,

    /// <summary>The start request is assembled from the already verified grant.</summary>
    BuildStartRequest = 4,

    /// <summary>An independent supervised continuation session is created.</summary>
    CreateSession = 5,

    /// <summary>A real training step of the supervised training transaction is performed.</summary>
    TrainSupervisedTransaction = 6,

    /// <summary>The four state parts are written and reread by the store.</summary>
    AcceptCandidate = 7,
    /// <summary>The full model and the accepted state parts are published.</summary>
    PublishCheckpoint = 8,
    /// <summary>The own completed publication is strictly verified.</summary>
    VerifyPublishedCheckpoint = 9,
    /// <summary>The full model is restored from the exact parent and the accepted adapter.</summary>
    RecoverAcceptedModel = 10,
}

/// <summary>
/// How the call ended: a new publication, a verified repeat or an unfinished recovery.
/// </summary>
internal enum CodeDocumentationSupervisedContinuationOutcome
{
    /// <summary>A historical outcome; new successful lessons return TrainedAndPublished.</summary>
    TrainedPublicationNotImplemented = 1,

    /// <summary>
    /// The transaction is already accepted and not published: there is no training, only its
    /// publication is resumed, and that is not yet implemented.
    /// </summary>
    AcceptedAwaitingPublicationNotImplemented = 2,
    /// <summary>The lesson is trained, the full model and the state parts are published.</summary>
    TrainedAndPublished = 3,
    /// <summary>The own publication is verified without new training or writing.</summary>
    AlreadyPublished = 4,
    /// <summary>The accepted lesson is published after recovery, without training.</summary>
    RecoveredAndPublished = 5,
    /// <summary>All presented lessons are deferred; training and publication were not started.</summary>
    DeferredOnly = 6,
    /// <summary>Execution or publication failed; completed native steps remain observable.</summary>
    Failed = 7,
}

/// <summary>
/// Receipt of one coordinator call: exactly what was done, in what
/// order and what the three different step scales turned out to be.
/// </summary>
/// <remarks>
/// The receipt exists so that the order from sections 3.2 and 3.3 of the card
/// can be checked from outside and is not merely promised by a comment. The flag
/// of an unfinished publication recovery applies only to an accepted
/// candidate without a published manifest; a new publication and a repeat are told apart.
/// </remarks>
internal sealed class CodeDocumentationSupervisedContinuationReceipt
{
    // The receipt is assembled only by the coordinator itself and only after its steps.
    internal CodeDocumentationSupervisedContinuationReceipt(
        string selector,
        IReadOnlyList<CodeDocumentationSupervisedContinuationStep> completedSteps,
        CodeDocumentationSupervisedContinuationOutcome outcome,
        string transactionId,
        int parentCheckpointStep,
        int? childCheckpointStep,
        int cursor,
        int performedSupervisedUpdateCount,
        SupervisedTransactionTrainingReceipt? trainingReceipt,
        RepositoryOwnedSupervisedAdmissionReport? admissionReport = null,
        SupervisedTrainingExecutionReport? executionReport = null,
        string errorCode = "", string errorMessage = "")
    {
        // The opaque selection by which this call was named.
        Selector = selector;
        // The completed steps in the order in which they actually went.
        CompletedSteps = completedSteps;
        // How the call ended.
        Outcome = outcome;
        // The training transaction identity of this selection.
        TransactionId = transactionId;
        // The parent step in the scale of the checkpoint store.
        ParentCheckpointStep = parentCheckpointStep;
        // The step of the child checkpoint: the parent step plus one.
        ChildCheckpointStep = childCheckpointStep;
        // The cursor of the sealed set on this call.
        Cursor = cursor;
        // How many training updates of the model were actually performed.
        PerformedSupervisedUpdateCount = performedSupervisedUpdateCount;
        // The receipt of the training step, if it was performed on this call.
        TrainingReceipt = trainingReceipt;
        AdmissionReport = admissionReport; // A repeat of an accepted transaction is not passed off as a new admission run.
        ExecutionReport = executionReport;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    /// <summary>The opaque selection of this call.</summary>
    internal string Selector { get; }

    /// <summary>The completed steps in the actual order.</summary>
    internal IReadOnlyList<CodeDocumentationSupervisedContinuationStep>
        CompletedSteps { get; }

    /// <summary>How the call ended.</summary>
    internal CodeDocumentationSupervisedContinuationOutcome Outcome { get; }

    /// <summary>Identity of the supervised training transaction.</summary>
    internal string TransactionId { get; }

    /// <summary>The parent step in the scale of the checkpoint store.</summary>
    internal int ParentCheckpointStep { get; }

    /// <summary>Step of the child checkpoint on the same scale.</summary>
    internal int? ChildCheckpointStep { get; }

    /// <summary>The actual admission result of this call; null if the admission was not performed on a replay.</summary>
    internal RepositoryOwnedSupervisedAdmissionReport? AdmissionReport { get; }
    internal SupervisedTrainingExecutionReport? ExecutionReport { get; }
    internal string ErrorCode { get; }
    internal string ErrorMessage { get; }

    /// <summary>The cursor of the sealed set on this call.</summary>
    internal int Cursor { get; }

    /// <summary>Number of training updates of the model performed.</summary>
    internal int PerformedSupervisedUpdateCount { get; }

    /// <summary>The receipt of the training step, when it was performed.</summary>
    internal SupervisedTransactionTrainingReceipt? TrainingReceipt { get; }

    /// <summary>
    /// Recovery of an accepted candidate without a published manifest is not yet implemented.
    /// </summary>
    internal bool PublicationNotImplemented => Outcome ==
        CodeDocumentationSupervisedContinuationOutcome.AcceptedAwaitingPublicationNotImplemented;

    /// <summary>The named code of the unimplemented publication.</summary>
    internal string PublicationNotImplementedCode
        => PublicationNotImplemented ? CodeDocumentationSupervisedContinuationCoordinator
            .PublicationNotImplementedCode : string.Empty;

    /// <summary>
    /// How many new checkpoints were published on exactly this call.
    /// </summary>
    internal int PublishedCheckpointCount => Outcome is
        CodeDocumentationSupervisedContinuationOutcome.TrainedAndPublished
        or CodeDocumentationSupervisedContinuationOutcome.RecoveredAndPublished ? 1 : 0;

    /// <summary>
    /// How many preference training transactions this path opened. There are zero: the preference
    /// training queue is not taken, not reordered and not suppressed.
    /// </summary>
    internal int OpenedPreferenceTransactionCount => 0;
}

/// <summary>
/// The byte reader of the artifacts of the supervised training path that already lie on disk.
/// This is an external dependency of the coordinator, so it arrives as an interface.
/// </summary>
internal interface ICodeDocumentationSupervisedArtifactReader
{
    /// <summary>Whether there is an artifact at the named path.</summary>
    bool ArtifactExists(string absolutePath);

    /// <summary>Reads the bytes of the artifact at the named path.</summary>
    OperationResult<byte[]> ReadArtifact(string absolutePath);
}

/// <summary>
/// The file-based artifact reader: it only reads bytes and parses nothing.
/// Strict parsing belongs to the accepted owners of the manifest and the state.
/// </summary>
internal sealed class FileCodeDocumentationSupervisedArtifactReader
    : ICodeDocumentationSupervisedArtifactReader
{
    // The limit on the number of bytes of one state or set artifact being read.
    private const long MaximumArtifactBytes = 1024L * 1024L * 1024L;

    /// <summary>Whether there is a file at the named path.</summary>
    public bool ArtifactExists(string absolutePath)
        => !string.IsNullOrEmpty(absolutePath) && File.Exists(absolutePath);

    /// <summary>Reads the bytes of the file at the named path.</summary>
    public OperationResult<byte[]> ReadArtifact(string absolutePath)
    {
        // A missing artifact does not become bytes.
        if (!ArtifactExists(absolutePath))
        {
            return OperationResult<byte[]>.Fail(
                "Артефакта пути обучения с учителем нет по названному пути.",
                CodeDocumentationSupervisedContinuationCoordinator
                    .ParentStateMissingCode);
        }

        // An artifact that is too long is not read into memory as a whole.
        if (new FileInfo(absolutePath).Length > MaximumArtifactBytes)
        {
            return OperationResult<byte[]>.Fail(
                "Артефакт пути обучения с учителем длиннее допустимого предела.",
                CodeDocumentationSupervisedContinuationCoordinator
                    .ParentStateMissingCode);
        }

        // The bytes are returned as is.
        return OperationResult<byte[]>.Ok(File.ReadAllBytes(absolutePath));
    }
}

/// <summary>
/// The coordinator of supervised-only training continuation. It accepts ONLY
/// an opaque selection and, from the already verified grant of the configuration owner,
/// assembles the path up to a real training step.
/// </summary>
/// <remarks>
/// The order is mandatory and is taken from sections 3.2 and 3.3 of the card. First the selection
/// is resolved to a grant; an absent configuration leaves the route unavailable
/// with a named code, without a model and without training. Then, and this is the main thing, the own
/// transaction of this selection is opened FIRST: if it is already accepted, its
/// result is checked and returned BEFORE any check of the admission to a new
/// edit, otherwise its own already accepted repeat would wrongly be considered
/// stale. Only if the transaction is new are the following checked: the exact bound parent
/// against the current canonical latest compatible checkpoint,
/// the provenance and the cursor, the unchanged framing and optimizer settings, and
/// the kind of work "supervised only".
///
/// After a new candidate is accepted, the full trained model is saved.
/// A published repeat is strictly verified without a session and without training.
/// An accepted candidate without a manifest is recovered separately, without new training.
///
/// This path does not take, reorder or suppress the preference training
/// queue: a preference request remains a preference request, no empty or
/// zero preference transaction is created, and its guards remain its own.
/// </remarks>
internal sealed class CodeDocumentationSupervisedContinuationCoordinator
    : IServerOwnedSupervisedContinuationProvider
{
    /// <summary>Checkpoint publication is not yet implemented.</summary>
    internal const string PublicationNotImplementedCode =
        "SFT_CONTINUATION_PUBLICATION_NOT_IMPLEMENTED";

    /// <summary>The bound parent has moved relative to the grant.</summary>
    internal const string ParentConflictCode =
        "SFT_CONTINUATION_PARENT_CONFLICT";

    /// <summary>Someone else's edit landed between the grant and the call.</summary>
    internal const string InterleavedMutationCode =
        "SFT_CONTINUATION_INTERLEAVED_MUTATION_UNSUPPORTED";

    /// <summary>The parent's state parts are missing or cannot be read.</summary>
    internal const string ParentStateMissingCode =
        "SFT_CONTINUATION_PARENT_STATE_MISSING";

    /// <summary>The sealed lesson set is missing or cannot be read.</summary>
    internal const string DatasetMissingCode =
        "SFT_CONTINUATION_DATASET_MISSING";

    /// <summary>The parent's continuation descriptor speaks of different material.</summary>
    internal const string ParentContinuationMismatchCode =
        "SFT_CONTINUATION_PARENT_CONTINUATION_MISMATCH";

    /// <summary>The parent's random number generator snapshot cannot be read.</summary>
    internal const string RandomStateUnreadableCode =
        "SFT_CONTINUATION_RANDOM_STATE_UNREADABLE";

    /// <summary>There is not exactly one grant in the directory for this domain.</summary>
    internal const string DomainSelectorAmbiguousCode =
        "SFT_CONTINUATION_DOMAIN_SELECTOR_AMBIGUOUS";

    /// <summary>The lesson weight in the grant and in the sealed set differs.</summary>
    internal const string LessonWeightMismatchCode =
        "SFT_CONTINUATION_LESSON_WEIGHT_MISMATCH";

    /// <summary>The actual learning rate is higher than the budget of this lesson.</summary>
    internal const string LearningRateBudgetExceededCode =
        "SFT_CONTINUATION_LEARNING_RATE_BUDGET_EXCEEDED";

    // The server configuration: it is what owns the grants directory.
    private readonly CodeDocumentationSupervisedContinuationConfiguration
        _configuration;

    // The root of the repository in which the training artifacts lie.
    private readonly string _repositoryRoot;

    // The accepted owner of supervised training transactions.
    private readonly FileSupervisedTrainingTransactionStore _transactionStore;

    // The incremental trainer with its new supervised training transaction method.
    private readonly IncrementalTrainer _trainer;

    // Creation of an independent continuation session: the accepted way of the session factory
    // that accepts a continuation descriptor arrives here as a dependency.
    private readonly Func<
        SupervisedContinuationSessionDescriptor,
        CancellationToken,
        OperationResult<IncrementalTrainingSession>> _createSession;

    // Recovery accepts only an open accepted bundle, not an HTTP path/bytes.
    private readonly Func<SupervisedTrainingTransactionLeaf,
        RepositoryOwnedModelRuntimeCompatibility, CancellationToken,
        OperationResult<SupervisedAcceptedPublicationRecovery>>? _recoverAcceptedPublication;
    // A controlled failure for the acceptance test: called only after the durable acceptance record is written.
    private readonly Action<SupervisedTrainingTransactionLeaf>? _afterCandidateAcceptedForTesting;
    internal Action<SupervisedTransactionTrainingReceipt>? TrainingCompletedForTesting { get; set; }
    private readonly Func<CancellationToken, Task<OperationResult<IDisposable>>>? _acquireOperation;

    // The byte reader of the parent's artifacts and of the lesson set.
    private readonly ICodeDocumentationSupervisedArtifactReader _artifactReader;

    // Strict search for the latest compatible checkpoint: the same owner
    // by which the neighbouring server configurations look for it.
    private readonly RepositoryOwnedModelCheckpointLoader _checkpointLoader
        = new();

    /// <summary>
    /// Assembles the coordinator from its dependencies. Nothing is read and nothing is
    /// created in the constructor: it only ties together already existing owners.
    /// </summary>
    internal CodeDocumentationSupervisedContinuationCoordinator(
        CodeDocumentationSupervisedContinuationConfiguration configuration,
        string repositoryRoot,
        FileSupervisedTrainingTransactionStore transactionStore,
        IncrementalTrainer trainer,
        Func<
            SupervisedContinuationSessionDescriptor,
            CancellationToken,
            OperationResult<IncrementalTrainingSession>> createSession,
        ICodeDocumentationSupervisedArtifactReader? artifactReader = null,
        Func<SupervisedTrainingTransactionLeaf, RepositoryOwnedModelRuntimeCompatibility,
            CancellationToken, OperationResult<SupervisedAcceptedPublicationRecovery>>? recoverAcceptedPublication = null,
        Action<SupervisedTrainingTransactionLeaf>? afterCandidateAcceptedForTesting = null,
        Func<CancellationToken, Task<OperationResult<IDisposable>>>? acquireOperation = null)
    {
        // The server configuration of supervised continuation.
        _configuration = configuration;
        // The root of the training artifact repository.
        _repositoryRoot = repositoryRoot;
        // The owner of supervised training transactions.
        _transactionStore = transactionStore;
        // The incremental trainer.
        _trainer = trainer;
        // The way of creating an independent continuation session.
        _createSession = createSession;
        _recoverAcceptedPublication = recoverAcceptedPublication;
        _afterCandidateAcceptedForTesting = afterCandidateAcceptedForTesting;
        _acquireOperation = acquireOperation;
        // The artifact byte reader; file-based by default.
        _artifactReader = artifactReader
            ?? new FileCodeDocumentationSupervisedArtifactReader();
    }

    /// <summary>
    /// Performs the continuation of supervised training by one opaque
    /// selection. This is the coordinator's only entry: from outside it accepts neither a domain, nor
    /// paths, nor a model, nor a mode, nor raw lessons, nor optimizer
    /// flags.
    /// </summary>
    internal async Task<OperationResult<
        CodeDocumentationSupervisedContinuationReceipt>> ExecuteAsync(
            string? selector,
            CancellationToken cancellationToken = default)
    {
        if (_acquireOperation is null)
            return await ExecuteCoreAsync(selector, cancellationToken).ConfigureAwait(false);
        var acquired = await _acquireOperation(cancellationToken).ConfigureAwait(false);
        if (!acquired.IsSuccess || acquired.Value is null)
            return acquired.MapError<CodeDocumentationSupervisedContinuationReceipt>();
        using (acquired.Value)
            return await ExecuteCoreAsync(selector, cancellationToken).ConfigureAwait(false);
    }

    private async Task<OperationResult<CodeDocumentationSupervisedContinuationReceipt>> ExecuteCoreAsync(
        string? selector, CancellationToken cancellationToken)
    {
        // Cancellation is checked before any read of the input.
        cancellationToken.ThrowIfCancellationRequested();

        // The completed steps are collected in their actual order.
        var completedSteps =
            new List<CodeDocumentationSupervisedContinuationStep>();

        // STEP 1. The selection is resolved to the already verified grant. An absent
        // configuration is a typed refusal with the named code of an unconfigured
        // continuation, without a model and without a single training update.
        var binding = _configuration.ResolveGrant(selector);
        if (!binding.IsSuccess || binding.Value is null)
        {
            return binding.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // The grant is found: the first step is passed.
        completedSteps.Add(
            CodeDocumentationSupervisedContinuationStep.ResolveGrant);
        var grantBinding = binding.Value;
        var grant = grantBinding.Grant;

        // STEP 1a. The two constraints of this lesson named by the grants directory:
        // its weight and its learning rate budget. The directory kept both numbers, but not
        // a single consumer read them, so a mismatch passed silently.
        // The comparison stands here, before the transaction is opened, so an unusable grant does not
        // take the child slot, and the sealed set is not rewritten.
        var lessons = ReadNextLessonRows(grantBinding, out var sealedDataset);
        // The lesson is read once per call; the same list then goes into the admission.
        if (!lessons.IsSuccess || lessons.Value is null)
        {
            return lessons.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // A violated constraint refuses the call and changes nothing.
        var constraints = EnforceNextLessonConstraints(
            grantBinding,
            lessons.Value);
        if (!constraints.IsSuccess)
        {
            return constraints.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // STEP 2. The own transaction of this selection is opened FIRST. This is
        // deliberately done before the admission to a new edit is checked: an already accepted
        // transaction of the same selection must be checked and returned earlier,
        // otherwise its own accepted repeat would be considered stale.
        RepositoryOwnedSupervisedBatchIdentity? batchIdentity = grantBinding.IsOrderedBatch
            ? new(RepositoryOwnedSupervisedBatchIdentity.Version, grant.Domain!, grant.ContinuationMode,
                grant.ParentManifestSha256!, grant.ParentWeightsSha256!, grant.TokenizerSha256!,
                grant.SealedDatasetManifestSha256!, grant.ContextLength, grantBinding.MaterialFraming,
                grant.TargetMode, grant.ExpectedCursor, lessons.Value.Select((row, index) =>
                    new SupervisedBatchRowIdentity(row.RowId, row.Lesson.SourceId!,
                        sealedDataset!.Lessons.Single(stored => stored.RowId == row.RowId).ContentSha256,
                        row.Lesson.Weight, grantBinding.OrderedLessons[index].LearningRateBudget)).ToArray())
            : null;
        SupervisedTrainingTransactionRequest CreateTransactionRequest() => new(
            _repositoryRoot,
            grant.Domain,
            grantBinding.DesignPatternSlug,
            grantBinding.ModelIdSlug,
            grantBinding.ModelVersion,
            grantBinding.TransactionId,
            grantBinding.ParentCheckpointStep,
            grant.ParentManifestSha256,
            grant.ParentWeightsSha256,
            grant.SealedDatasetManifestSha256,
            grantBinding.MaterialFraming,
            grant.TargetMode,
            grantBinding.IsOrderedBatch ? null : new RepositoryOwnedSupervisedGrantRow(
                lessons.Value[0].RowId,
                lessons.Value[0].Lesson.SourceId,
                sealedDataset!.Lessons.Single(row => row.RowId == lessons.Value[0].RowId).ContentSha256), batchIdentity);
        var transactionRequest = CreateTransactionRequest();
        var leaf = _transactionStore.ReadExisting(transactionRequest);
        if (!leaf.IsSuccess && leaf.ErrorCode != FileSupervisedTrainingTransactionStore.ReservationNotFoundCode)
        {
            return leaf.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // Existing identity and parts are checked before the stale-parent gate; absence reserves nothing.
        var transaction = leaf.IsSuccess ? leaf.Value : null;
        if (transaction is not null)
            completedSteps.Add(CodeDocumentationSupervisedContinuationStep.OpenOwnTransaction);

        // An accepted repeat is not trained. A ready publication is verified strictly;
        // when the manifest is missing, only the full model is restored for writing.
        if (transaction?.IsCandidateAccepted == true)
        {
            var child = RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(
                _repositoryRoot, grant.Domain!, grantBinding.DesignPatternSlug,
                grantBinding.ModelIdSlug, grantBinding.ModelVersion,
                transaction.Reservation.ChildCheckpointStep);
            if (!child.IsSuccess || child.Value is null)
                return child.MapError<CodeDocumentationSupervisedContinuationReceipt>();
            CodeDocumentationSupervisedContinuationOutcome outcome;
            // The presence of a manifest selects the check but does not by itself prove success.
            if (_artifactReader.ArtifactExists(child.Value.ManifestPath))
            {
                var opened = RepositoryOwnedSupervisedModelCheckpointManifestSealer
                    .OpenSealedSupervised(child.Value);
                if (!opened.IsSuccess || opened.Value is null)
                    return opened.MapError<CodeDocumentationSupervisedContinuationReceipt>();
                var published = opened.Value;
                var repeated = PublishAccepted(grantBinding, transaction, sealedDataset!,
                    _ => throw new InvalidOperationException("Повтор публикации не вправе записывать модель."),
                    published.Manifest.ParentCheckpoint);
                if (!repeated.IsSuccess)
                    return repeated.MapError<CodeDocumentationSupervisedContinuationReceipt>();
                outcome = CodeDocumentationSupervisedContinuationOutcome.AlreadyPublished;
                completedSteps.Add(CodeDocumentationSupervisedContinuationStep.VerifyPublishedCheckpoint);
            }
            else
            {
                if (_recoverAcceptedPublication is null)
                    return OperationResult<CodeDocumentationSupervisedContinuationReceipt>.Fail(
                        "Восстановление принятой публикации не подключено к фабрике.",
                        SupervisedAcceptedPublicationRecovery.NotConfiguredCode);
                var recovered = _recoverAcceptedPublication(transaction,
                    grantBinding.RuntimeCompatibility, cancellationToken);
                if (!recovered.IsSuccess || recovered.Value is null)
                    return recovered.MapError<CodeDocumentationSupervisedContinuationReceipt>();
                completedSteps.Add(CodeDocumentationSupervisedContinuationStep.RecoverAcceptedModel);
                // While the model was being assembled, another branch could have taken the slot. The repeated
                // check uses the same accepted reservation and the same exact-parent entry.
                var currentParent = _checkpointLoader.LoadAcceptedPublicationParent(
                    transaction, grantBinding.RuntimeCompatibility);
                if (!currentParent.IsSuccess || currentParent.Value is null)
                    return currentParent.MapError<CodeDocumentationSupervisedContinuationReceipt>();
                using var verifiedParent = currentParent.Value;
                var recoveredPublication = PublishAccepted(grantBinding, transaction, sealedDataset!,
                    recovered.Value.Model.SaveCheckpointToStream, verifiedParent.ParentIdentity);
                if (!recoveredPublication.IsSuccess)
                    return recoveredPublication.MapError<CodeDocumentationSupervisedContinuationReceipt>();
                completedSteps.Add(CodeDocumentationSupervisedContinuationStep.PublishCheckpoint);
                outcome = CodeDocumentationSupervisedContinuationOutcome.RecoveredAndPublished;
            }
            return OperationResult<
                CodeDocumentationSupervisedContinuationReceipt>.Ok(
                    new CodeDocumentationSupervisedContinuationReceipt(
                        grantBinding.Selector,
                        completedSteps,
                        outcome,
                        transaction.Reservation.TransactionId,
                        transaction.Reservation.ParentCheckpointStep,
                        transaction.Reservation.ChildCheckpointStep,
                        transaction.AcceptedCandidate!.Continuation.Cursor,
                        performedSupervisedUpdateCount: 0,
                        trainingReceipt: null, transaction.Reservation.BatchIdentity?.ToReport().Value));
        }

        // STEP 3. Only now is the admission to a new edit checked.
        var admitted = VerifyNewMutationAdmission(grantBinding);
        if (!admitted.IsSuccess)
        {
            return admitted.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // The admission to a new edit is obtained: the third step is passed.
        completedSteps.Add(
            CodeDocumentationSupervisedContinuationStep
                .VerifyNewMutationAdmission);

        // STEP 4. The start request is assembled by a SEPARATE accepted builder
        // that accepts only an already verified grant.
        var startRequest = RepositorySupervisedContinuationStart
            .CreateRepositorySupervisedStartRequest(
                grant,
                _repositoryRoot,
                grantBinding.DesignPatternSlug,
                grantBinding.ModelIdSlug,
                grantBinding.ModelVersion,
                grantBinding.RuntimeCompatibility);
        if (!startRequest.IsSuccess || startRequest.Value is null)
        {
            return startRequest.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // The request is assembled: the fourth step is passed.
        completedSteps.Add(
            CodeDocumentationSupervisedContinuationStep.BuildStartRequest);

        // STEP 5. The continuation descriptor is assembled from the parent's state parts, and
        // the session is created by the accepted way of the factory that accepts this descriptor.
        var descriptor = BuildSessionDescriptor(
            grantBinding,
            startRequest.Value);
        if (!descriptor.IsSuccess || descriptor.Value is null)
        {
            return descriptor.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // The session is created outside by the accepted way of the session factory.
        var session = _createSession(descriptor.Value, cancellationToken);
        if (!session.IsSuccess || session.Value is null)
        {
            return session.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        // The session is created: the fifth step is passed.
        completedSteps.Add(
            CodeDocumentationSupervisedContinuationStep.CreateSession);

        // STEP 6. The lessons are presented to the accepted admission: the length of each lesson
        // is counted by the parent's real vocabulary, loaded by the session itself, and not by
        // a separate count of this coordinator.
        // The list of lessons has already been read and checked above, before the transaction was opened: it is
        // the very same list, the sealed set is not read again here.
        // The admission is issued by the accepted owner of supervised training admission.
        var admission = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            grant,
            lessons.Value,
            (prompt, response) => SupervisedTextSequence.EncodeJointLf(
                session.Value.Tokenizer,
                prompt,
                response),
            out var admissionReport); // One producer keeps both the executable plan and the full admission receipt.
        if (!admission.IsSuccess && admission.ErrorCode == RepositoryOwnedSupervisedTrainingAdmission.DeferredOnlyCode
            && admissionReport is not null) // A legitimate deferral differs from a material error and does not lose its rows.
        {
            return OperationResult<CodeDocumentationSupervisedContinuationReceipt>.Ok(
                new CodeDocumentationSupervisedContinuationReceipt(grantBinding.Selector, completedSteps,
                    CodeDocumentationSupervisedContinuationOutcome.DeferredOnly, grantBinding.TransactionId,
                    grantBinding.ParentCheckpointStep, childCheckpointStep: null, grant.ExpectedCursor,
                    performedSupervisedUpdateCount: 0, trainingReceipt: null, admissionReport)); // The cursor and the parent are preserved without Train/Capture/Publish.
        }
        if (!admission.IsSuccess || admission.Value is null)
        {
            return admission.MapError<
                CodeDocumentationSupervisedContinuationReceipt>();
        }

        if (batchIdentity is not null)
        {
            var boundBatch = batchIdentity.Bind(admission.Value);
            if (!boundBatch.IsSuccess || boundBatch.Value is null)
                return boundBatch.MapError<CodeDocumentationSupervisedContinuationReceipt>();
            batchIdentity = boundBatch.Value;
            transactionRequest = CreateTransactionRequest();
        }

        // Only a validated, nonempty executable plan may reserve a new child slot.
        if (transaction is null)
        {
            var reserved = _transactionStore.OpenOrCreate(transactionRequest);
            if (!reserved.IsSuccess || reserved.Value is null)
                return reserved.MapError<CodeDocumentationSupervisedContinuationReceipt>();
            transaction = reserved.Value;
            completedSteps.Add(CodeDocumentationSupervisedContinuationStep.OpenOwnTransaction);
        }

        // The real training step is made by the new supervised training transaction method.
        var trainingRequest = new SupervisedTransactionTrainingRequest(admission.Value, transaction, session.Value);
        OperationResult<CodeDocumentationSupervisedContinuationReceipt> ExecutionFailure(string code, string message)
            => OperationResult<CodeDocumentationSupervisedContinuationReceipt>.Ok(new(grantBinding.Selector,
                completedSteps, CodeDocumentationSupervisedContinuationOutcome.Failed, grantBinding.TransactionId,
                grantBinding.ParentCheckpointStep, null, grant.ExpectedCursor,
                trainingRequest.Progress.Snapshot().CompletedUpdateCount, null, admissionReport,
                trainingRequest.Progress.Snapshot(), code, message));
        var trained = await _trainer.TrainSupervisedTransactionAsync(trainingRequest, cancellationToken);
        if (!trained.IsSuccess || trained.Value is null)
        {
            return ExecutionFailure(trained.ErrorCode, trained.ErrorMessage);
        }

        TrainingCompletedForTesting?.Invoke(trained.Value);
        // The training step is performed: the sixth step is passed.
        completedSteps.Add(
            CodeDocumentationSupervisedContinuationStep
                .TrainSupervisedTransaction);

        var candidate = CaptureAndAcceptCandidate(
            grantBinding, transactionRequest, transaction, session.Value, trained.Value);
        if (!candidate.IsSuccess || candidate.Value is null)
            return ExecutionFailure(candidate.ErrorCode, candidate.ErrorMessage);
        completedSteps.Add(CodeDocumentationSupervisedContinuationStep.AcceptCandidate);
        _afterCandidateAcceptedForTesting?.Invoke(transaction);

        // The full trained model, not an adapter snapshot. The method returns void;
        // a write exception is handled by the existing publisher as a refusal.
        var publication = PublishAccepted(grantBinding, transaction, sealedDataset!,
            session.Value.Model.SaveCheckpointToStream);
        if (!publication.IsSuccess)
            return ExecutionFailure(publication.ErrorCode, publication.ErrorMessage);
        completedSteps.Add(CodeDocumentationSupervisedContinuationStep.PublishCheckpoint);

        // The receipt tells apart a performed lesson and a completed publication.
        return OperationResult<
            CodeDocumentationSupervisedContinuationReceipt>.Ok(
                new CodeDocumentationSupervisedContinuationReceipt(
                    grantBinding.Selector,
                    completedSteps,
                    CodeDocumentationSupervisedContinuationOutcome
                        .TrainedAndPublished,
                    trained.Value.TransactionId,
                    trained.Value.ParentCheckpointStep,
                    trained.Value.ChildCheckpointStep,
                    candidate.Value.Continuation.Cursor,
                    trained.Value.PerformedSupervisedUpdateCount,
                    trained.Value,
                    admissionReport, trainingRequest.Progress.Snapshot())); // Execution and admission have different producers.
    }

    // The publisher compares the parent's fields with the accepted reservation and verifies the bundle.
    private OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest> PublishAccepted(
        CodeDocumentationSupervisedContinuationGrantBinding binding,
        SupervisedTrainingTransactionLeaf transaction,
        RepositoryOwnedSupervisedSealedDataset dataset,
        Action<Stream> writer,
        RepositoryOwnedModelCheckpointParentIdentity? publishedParent = null)
    {
        var parent = RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(
            _repositoryRoot, binding.Grant.Domain!, binding.DesignPatternSlug,
            binding.ModelIdSlug, binding.ModelVersion, transaction.Reservation.ParentCheckpointStep);
        if (!parent.IsSuccess || parent.Value is null)
            return parent.MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        try
        {
            var identity = publishedParent ?? new RepositoryOwnedModelCheckpointParentIdentity(
                parent.Value.ManifestRelativePath, transaction.Reservation.ParentCheckpointStep,
                transaction.AcceptedCandidate!.Continuation.WeightsSha256,
                new FileInfo(parent.Value.WeightsPath).Length);
            return RepositoryOwnedIncrementalTrainingCheckpointPublisher.PublishSupervisedNext(
                new RepositoryOwnedSupervisedModelCheckpointPublicationRequest(
                    transaction, dataset, identity, binding.Grant.ParentManifestSha256,
                    binding.RuntimeCompatibility, transaction.Reservation.CreatedAt,
                    [dataset.Address.ManifestRelativePath]), writer);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>.Fail(
                "Родитель публикации недоступен: " + exception.Message, ParentStateMissingCode);
        }
    }

    // Captures the live state after the lesson; only the store accepts the bundle.
    private OperationResult<SupervisedTrainingCandidateEnvelope> CaptureAndAcceptCandidate(
        CodeDocumentationSupervisedContinuationGrantBinding binding,
        SupervisedTrainingTransactionRequest request,
        SupervisedTrainingTransactionLeaf transaction,
        IncrementalTrainingSession session,
        SupervisedTransactionTrainingReceipt trained)
    {
        // Persist the actual settings verified before this step, not the next scheduled rate or catalog declarations.
        var verifiedSettings = session.VerifiedSupervisedOptimizerSettings;
        if (verifiedSettings is null) // An unverified execution cannot produce a continuation claiming admitted settings.
            return OperationResult<SupervisedTrainingCandidateEnvelope>.Fail(
                "Нет проверенных фактических настроек выполненного урока.",
                SupervisedContinuationSessionDescriptor.OptimizerSettingsMismatchCode);
        var saved = session.SaveSupervisedOnlyContinuation();
        if (!saved.IsSuccess || saved.Value is null)
            return saved.MapError<SupervisedTrainingCandidateEnvelope>();
        try
        {
            var optimizer = saved.Value.OptimizerState;
            if (optimizer.Step != trained.OptimizerStepAfterTraining)
                return OperationResult<SupervisedTrainingCandidateEnvelope>.Fail(
                    "Шаг живого оптимизатора изменился после урока.", ParentContinuationMismatchCode);

            // The configuration is captured from the layers actually attached, including
            // for a new epoch, which does not yet have a saved descriptor.
            LoraLinear? first = null;
            var targets = new List<string>();
            foreach (var projection in new[] { "q_proj", "k_proj", "v_proj", "o_proj" })
            {
                var attached = 0;
                for (var block = 0; block < session.Model.Blocks.Count; block++)
                {
                    var adapter = session.Model.GetAttachedProjectionAdapter(block, projection);
                    if (adapter is null) continue;
                    if (adapter is not LoraLinear lora)
                        throw new InvalidOperationException("Неизвестный вид приспособления.");
                    first ??= lora;
                    if (lora.Rank != first.Rank || lora.Alpha != first.Alpha
                        || lora.DropoutProbability != first.DropoutProbability)
                        throw new InvalidOperationException("Настройки приспособлений неоднородны.");
                    attached++;
                }
                if (attached == 0) continue;
                if (attached != session.Model.Blocks.Count)
                    throw new InvalidOperationException("Приспособление присоединено не ко всем слоям.");
                targets.Add(projection);
            }
            if (first is null)
                throw new InvalidOperationException("Нет присоединённого приспособления.");
            var identity = TrainingSourceProvenance.Identify(new LoraConfig
            {
                Rank = first.Rank, Alpha = first.Alpha,
                Dropout = first.DropoutProbability, TargetModules = targets.ToArray(),
            });
            var optimizerBytes = optimizer.ToBytes();
            var randomBytes = JsonSerializer.SerializeToUtf8Bytes(session.Model.CaptureRandomState(
                session.ModelIdentity.Sha256, identity.Sha256, optimizer.Step));
            using var adapterStream = new MemoryStream();
            session.Model.SaveAdapterCheckpoint(adapterStream);
            var continuation = RepositoryOwnedSupervisedContinuationState.Create(
                binding.Grant.Domain, binding.DesignPatternSlug, binding.ModelIdSlug,
                binding.ModelVersion, trained.ParentCheckpointStep, trained.ChildCheckpointStep,
                binding.Grant.ParentWeightsSha256, optimizer.Step, optimizerBytes,
                verifiedSettings, optimizer.Entries.Select(entry => entry.Key).ToArray(), // Same pre-step snapshot used by admission.
                randomBytes, session.TokenizerSha256, binding.RuntimeConfigSha256,
                session.ModelIdentity, identity, binding.Grant.SealedDatasetManifestSha256,
                checked(trained.Cursor + (binding.IsOrderedBatch ? trained.PresentedLessonCount : trained.PerformedSupervisedUpdateCount)),
                binding.Grant.TargetMode, binding.MaterialFraming);
            if (!continuation.IsSuccess || continuation.Value is null)
                return continuation.MapError<SupervisedTrainingCandidateEnvelope>();
            var descriptorBytes = RepositoryOwnedSupervisedContinuationState.WriteCanonicalBytes(continuation.Value);
            if (!descriptorBytes.IsSuccess || descriptorBytes.Value is null)
                return descriptorBytes.MapError<SupervisedTrainingCandidateEnvelope>();
            foreach (var part in new[]
            {
                (SupervisedTrainingTransactionPart.AdapterSnapshot, adapterStream.ToArray()),
                (SupervisedTrainingTransactionPart.OptimizerState, optimizerBytes),
                (SupervisedTrainingTransactionPart.RandomState, randomBytes),
                (SupervisedTrainingTransactionPart.ContinuationDescriptor, descriptorBytes.Value),
            })
            {
                var written = _transactionStore.WritePart(transaction, part.Item1, part.Item2);
                if (!written.IsSuccess) return written.MapError<SupervisedTrainingCandidateEnvelope>();
            }
            // The parent could have changed during the lesson or while the four parts were being written.
            var parent = VerifyNewMutationAdmission(binding);
            if (!parent.IsSuccess) return parent.MapError<SupervisedTrainingCandidateEnvelope>();
            return _transactionStore.CompleteCandidate(transaction, request);
        }
        catch (Exception exception) when (exception is InvalidOperationException
            or ArgumentException or IOException or OverflowException)
        {
            return OperationResult<SupervisedTrainingCandidateEnvelope>.Fail(
                "Состояние после урока не удалось сохранить: " + exception.Message,
                "SFT_CONTINUATION_CANDIDATE_CAPTURE_FAILED");
        }
    }

    /// <summary>
    /// Returns the session initialisation descriptor for continuing supervised training
    /// by domain. In this way the coordinator is registered in the composition plan
    /// of continuous learning for the model server.
    /// </summary>
    /// <remarks>
    /// The domain by itself does not replace a selection: if not exactly one grant is issued
    /// for the domain in the directory, the answer will be a typed refusal about
    /// ambiguity, not a guess. The request path always carries an explicit
    /// opaque selection.
    /// </remarks>
    public OperationResult<SupervisedContinuationSessionDescriptor>
        ResolveSupervisedContinuationSessionDescriptor(string domain)
    {
        // The grants of this domain are looked up by the configuration itself.
        var bindings = _configuration.ResolveGrantsForDomain(domain);
        if (!bindings.IsSuccess || bindings.Value is null)
        {
            return bindings.MapError<SupervisedContinuationSessionDescriptor>();
        }

        // Not a single grant for the domain: the path is not configured for it.
        if (bindings.Value.Count <= 0)
        {
            return OperationResult<SupervisedContinuationSessionDescriptor>.Fail(
                "Для этого предмета продолжение обучения с учителем не настроено.",
                CodeDocumentationSupervisedContinuationConfiguration
                    .NotConfiguredCode);
        }

        // More than one grant for the domain: a selection is mandatory, there are no guesses.
        if (bindings.Value.Count > 1)
        {
            return OperationResult<SupervisedContinuationSessionDescriptor>.Fail(
                "На этот предмет выдано больше одного разрешения: нужен явный выбор.",
                DomainSelectorAmbiguousCode);
        }

        // The single grant of the domain: the request is assembled from it.
        var grantBinding = bindings.Value[0];
        var startRequest = RepositorySupervisedContinuationStart
            .CreateRepositorySupervisedStartRequest(
                grantBinding.Grant,
                _repositoryRoot,
                grantBinding.DesignPatternSlug,
                grantBinding.ModelIdSlug,
                grantBinding.ModelVersion,
                grantBinding.RuntimeCompatibility);
        if (!startRequest.IsSuccess || startRequest.Value is null)
            return startRequest.MapError<SupervisedContinuationSessionDescriptor>();

        // The initialisation descriptor is assembled from the parent's state parts.
        return BuildSessionDescriptor(grantBinding, startRequest.Value);
    }

    // Check of the admission to a new edit: the exact bound parent against the current
    // canonical latest compatible checkpoint, the kind of work, and
    // that what is part of the continuation identity is unchanged.
    private OperationResult<bool> VerifyNewMutationAdmission(
        CodeDocumentationSupervisedContinuationGrantBinding grantBinding)
    {
        // The kind of work must be supervised-only training: neither a research
        // right, nor a preference reservation, nor the first update of a preference
        // root issues this admission.
        if (!StringComparer.Ordinal.Equals(
                grantBinding.Grant.OperationKind,
                RepositoryOwnedSupervisedTrainingAdmission
                    .SupervisedOnlyOperationKind))
        {
            return OperationResult<bool>.Fail(
                "Разрешение названо не тем видом работы, что требует продолжение с учителем.",
                RepositoryOwnedSupervisedTrainingAdmission.AdmissionRequiredCode);
        }

        // The current canonical latest compatible checkpoint is looked up
        // by the same strict owner by which the neighbouring configurations look for it.
        var loaded = _checkpointLoader.LoadLatestCompatible(
            _repositoryRoot,
            grantBinding.Grant.Domain!,
            grantBinding.DesignPatternSlug,
            grantBinding.ModelIdSlug,
            grantBinding.ModelVersion,
            grantBinding.RuntimeCompatibility);
        // The latest v3 checkpoint has already been recognised by the ordinary search. It is opened by
        // its own strict reader: a refusal does not permit a rollback to v1/v2.
        if (!loaded.IsSuccess && StringComparer.Ordinal.Equals(
                loaded.ErrorCode,
                RepositoryOwnedModelCheckpointLoader.SupervisedLoadRequiredErrorCode))
        {
            if (grantBinding.Grant.ContinuationMode == RepositoryOwnedSupervisedContinuationMode.NewSftEpoch)
                return OperationResult<bool>.Fail(
                    "Новая эпоха требует родителя v1/v2; опубликованный SFT продолжается через ResumeSft.",
                    ParentContinuationMismatchCode);
            var supervised = _checkpointLoader.LoadLatestSupervisedCompatible(
                _repositoryRoot,
                grantBinding.Grant.Domain!,
                grantBinding.DesignPatternSlug,
                grantBinding.ModelIdSlug,
                grantBinding.ModelVersion,
                grantBinding.RuntimeCompatibility);
            if (!supervised.IsSuccess || supervised.Value is null)
                return supervised.MapError<bool>();

            // It is precisely the published weights, manifest and step that are checked; the parent
            // of the manifest itself and the adapter snapshot do not replace these three values.
            using var latestSupervised = supervised.Value;
            if (!StringComparer.Ordinal.Equals(
                    latestSupervised.Manifest.ManifestSha256,
                    grantBinding.Grant.ParentManifestSha256)
                || !StringComparer.Ordinal.Equals(
                    latestSupervised.WeightsSha256,
                    grantBinding.Grant.ParentWeightsSha256)
                || latestSupervised.Manifest.Step != grantBinding.ParentCheckpointStep)
            {
                return OperationResult<bool>.Fail(
                    "Связанный родитель сместился относительно разрешения.",
                    ParentConflictCode);
            }

            return OperationResult<bool>.Ok(true);
        }
        if (!loaded.IsSuccess || loaded.Value is null)
            return loaded.MapError<bool>();

        // The weights stream is released at once: only the manifest is needed here.
        using var latest = loaded.Value;
        var manifest = latest.Manifest;

        // The parent is in place when the manifest, the weights and the step all match.
        var manifestMatches = StringComparer.Ordinal.Equals(
            manifest.ManifestSha256,
            grantBinding.Grant.ParentManifestSha256);
        var weightsMatch = StringComparer.Ordinal.Equals(
            latest.WeightsSha256,
            grantBinding.Grant.ParentWeightsSha256);
        var stepMatches = manifest.Step == grantBinding.ParentCheckpointStep;
        if (!manifestMatches || !weightsMatch || !stepMatches)
        {
            // If the latest checkpoint has moved ahead and it is an ordinary manifest of an applied
            // preference edit, then someone else's edit landed between the grant and the call:
            // this is a separate named refusal about interleaving.
            var interleaved = manifest.Step > grantBinding.ParentCheckpointStep
                && manifest.DpoApplication is null;
            return interleaved
                ? OperationResult<bool>.Fail(
                    "Между разрешением и вызовом легла правка обучения предпочтений.",
                    InterleavedMutationCode)
                : OperationResult<bool>.Fail(
                    "Связанный родитель сместился относительно разрешения.",
                    ParentConflictCode);
        }

        // The parent is the right one: a new edit is admissible.
        return OperationResult<bool>.Ok(true);
    }

    // Assembles the session initialisation descriptor from the parent's state parts.
    private OperationResult<SupervisedContinuationSessionDescriptor>
        BuildSessionDescriptor(
            CodeDocumentationSupervisedContinuationGrantBinding grantBinding,
            RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest)
    {
        if (grantBinding.Grant.ContinuationMode == RepositoryOwnedSupervisedContinuationMode.NewSftEpoch)
            return SupervisedContinuationSessionDescriptor.CreateNewEpoch(
                grantBinding.Grant, grantBinding.ParentCheckpointStep,
                grantBinding.OptimizerSettings, startRequest);

        // The address of the three state parts in the parent's canonical branch is built by the
        // same accepted naming layer, not by this coordinator.
        var publishedAddress = RepositoryOwnedSupervisedStateFiles
            .CreatePublishedStateAddress(
                _repositoryRoot,
                grantBinding.Grant.Domain!,
                grantBinding.DesignPatternSlug,
                grantBinding.ModelIdSlug,
                grantBinding.ModelVersion,
                grantBinding.ParentCheckpointStep);
        if (!publishedAddress.IsSuccess || publishedAddress.Value is null)
        {
            return publishedAddress.MapError<
                SupervisedContinuationSessionDescriptor>();
        }

        // The bytes of the three state parts are read from disk as is.
        var descriptorBytes = _artifactReader.ReadArtifact(
            publishedAddress.Value.ContinuationDescriptorPath);
        if (!descriptorBytes.IsSuccess || descriptorBytes.Value is null)
        {
            return descriptorBytes.MapError<
                SupervisedContinuationSessionDescriptor>();
        }

        var optimizerStateBytes = _artifactReader.ReadArtifact(
            publishedAddress.Value.OptimizerStatePath);
        if (!optimizerStateBytes.IsSuccess || optimizerStateBytes.Value is null)
        {
            return optimizerStateBytes.MapError<
                SupervisedContinuationSessionDescriptor>();
        }

        var randomStateBytes = _artifactReader.ReadArtifact(
            publishedAddress.Value.RandomStatePath);
        if (!randomStateBytes.IsSuccess || randomStateBytes.Value is null)
        {
            return randomStateBytes.MapError<
                SupervisedContinuationSessionDescriptor>();
        }

        // The three parts are bound by the accepted naming layer of the canonical branch, and the same
        // layer compares the presented bytes: first the byte count, then the fingerprint.
        var stateFiles = RepositoryOwnedSupervisedStateFiles.BindStateFiles(
            RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf,
            descriptorBytes.Value,
            optimizerStateBytes.Value,
            randomStateBytes.Value);
        if (!stateFiles.IsSuccess || stateFiles.Value is null)
            return stateFiles.MapError<SupervisedContinuationSessionDescriptor>();

        var verified = RepositoryOwnedSupervisedStateFiles.VerifyPresentedBytes(
            stateFiles.Value,
            descriptorBytes.Value,
            optimizerStateBytes.Value,
            randomStateBytes.Value);
        if (!verified.IsSuccess)
            return verified.MapError<SupervisedContinuationSessionDescriptor>();

        // The parent's continuation descriptor is read by its own strict reader.
        var parentContinuation = RepositoryOwnedSupervisedContinuationState
            .ReadStrict(
                descriptorBytes.Value,
                optimizerStateBytes.Value,
                randomStateBytes.Value,
                grantBinding.MaterialFraming,
                grantBinding.Grant.TargetMode);
        if (!parentContinuation.IsSuccess || parentContinuation.Value is null)
        {
            return parentContinuation.MapError<
                SupervisedContinuationSessionDescriptor>();
        }

        // What is part of the continuation identity must be unchanged: the lesson set,
        // the cursor and the optimizer settings must match the grant.
        var parent = parentContinuation.Value;
        if (!StringComparer.Ordinal.Equals(
                parent.SealedDatasetManifestSha256,
                grantBinding.Grant.SealedDatasetManifestSha256)
            || parent.Cursor != grantBinding.Grant.ExpectedCursor
            || !StringComparer.Ordinal.Equals(
                parent.TokenizerSha256,
                grantBinding.Grant.TokenizerSha256)
            || !StringComparer.Ordinal.Equals(
                parent.RuntimeConfigSha256,
                grantBinding.RuntimeConfigSha256)
            || !SameOptimizerSettings(
                parent.OptimizerSettings,
                grantBinding.OptimizerSettings))
        {
            return OperationResult<SupervisedContinuationSessionDescriptor>.Fail(
                "Описание продолжения родителя и разрешение названы разным материалом.",
                ParentContinuationMismatchCode);
        }

        // The record of "what to continue the lesson with" for THIS call: the parent step is taken from
        // the grant, the child checkpoint step is the parent step plus one, and the optimizer
        // step comes from the transferred state. Three different scales.
        var continuation = RepositoryOwnedSupervisedContinuationState.Create(
            grantBinding.Grant.Domain,
            grantBinding.DesignPatternSlug,
            grantBinding.ModelIdSlug,
            grantBinding.ModelVersion,
            grantBinding.ParentCheckpointStep,
            grantBinding.ParentCheckpointStep + 1,
            grantBinding.Grant.ParentWeightsSha256,
            parent.OptimizerStep,
            optimizerStateBytes.Value,
            grantBinding.OptimizerSettings,
            parent.OrderedOptimizerBindingKeys,
            randomStateBytes.Value,
            grantBinding.Grant.TokenizerSha256,
            grantBinding.RuntimeConfigSha256,
            parent.Topology,
            parent.Lora,
            grantBinding.Grant.SealedDatasetManifestSha256,
            grantBinding.Grant.ExpectedCursor,
            grantBinding.Grant.TargetMode,
            grantBinding.MaterialFraming);
        if (!continuation.IsSuccess || continuation.Value is null)
            return continuation.MapError<SupervisedContinuationSessionDescriptor>();

        // The typed generator snapshot is read from the same bytes by its
        // own type: this coordinator does not rewrite the byte format.
        var randomState = ReadRandomStateSnapshot(randomStateBytes.Value);
        if (!randomState.IsSuccess || randomState.Value is null)
            return randomState.MapError<SupervisedContinuationSessionDescriptor>();

        // The initialisation descriptor is assembled by its own accepted owner.
        return SupervisedContinuationSessionDescriptor.Create(
            continuation.Value,
            startRequest,
            optimizerStateBytes.Value,
            randomStateBytes.Value,
            randomState.Value);
    }

    // Compares the two constraints of the next lesson named by the grant: its weight
    // and its learning rate budget. It is called before admission and before any mutation,
    // so a refusal changes nothing and does not rewrite the sealed material.
    private static OperationResult<bool> EnforceNextLessonConstraints(
        CodeDocumentationSupervisedContinuationGrantBinding grantBinding,
        IReadOnlyList<RepositoryOwnedSupervisedLessonRow> lessonRows)
    {
        if (lessonRows.Count != grantBinding.OrderedLessons.Count)
        {
            return OperationResult<bool>.Fail(
                "Запечатанный урок разрешения не предъявлен для сверки ограничений.",
                DatasetMissingCode);
        }

        for (var index = 0; index < lessonRows.Count; index++)
        {
        var lesson = lessonRows[index].Lesson;
        var constraint = grantBinding.OrderedLessons[index];
        if (lessonRows[index].RowId != constraint.RowId)
            return OperationResult<bool>.Fail("Порядок уроков не совпадает с разрешением.", DatasetMissingCode);
        // The lesson weight in the sealed set and the weight named by the grant are compared
        // by the bits of the number: two different numbers mean different lesson material, and
        // then the lesson named by the grant owner is not the one that lies in the set.
        if (BitConverter.DoubleToInt64Bits(lesson.Weight)
            != BitConverter.DoubleToInt64Bits(constraint.Weight))
        {
            return OperationResult<bool>.Fail(
                $"Вес урока в запечатанном наборе {lesson.Weight} и вес разрешения "
                + $"{constraint.Weight} названы разными числами.",
                LessonWeightMismatchCode);
        }

        // The budget limits the actual learning rate from above and assigns nothing to
        // it: the rate does not have to equal the budget, but it must not exceed
        // it. The condition is written through the negation "not higher", because in this way
        // a not-a-number rate is rejected as well: it is neither less than nor equal to the budget.
        if (!(grantBinding.OptimizerSettings.LearningRate
            <= constraint.LearningRateBudget))
        {
            return OperationResult<bool>.Fail(
                "Фактическая скорость обучения "
                + $"{grantBinding.OptimizerSettings.LearningRate} выше бюджета "
                + $"этого урока {constraint.LearningRateBudget}.",
                LearningRateBudgetExceededCode);
        }

        }
        // Both constraints hold for every presented row, including the deferred ones.
        return OperationResult<bool>.Ok(true);
    }

    // Reads the rows of the single next lesson from the sealed set.
    private OperationResult<IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>
        ReadNextLessonRows(
            CodeDocumentationSupervisedContinuationGrantBinding grantBinding,
            out RepositoryOwnedSupervisedSealedDataset? publicationDataset)
    {
        publicationDataset = null;
        // The address of the lesson set is built by its own accepted manifest owner.
        var address = RepositoryOwnedSupervisedDatasetManifest
            .CreateDatasetAddress(
                _repositoryRoot,
                grantBinding.Grant.Domain!,
                grantBinding.DesignPatternSlug,
                grantBinding.DatasetVersion);
        if (!address.IsSuccess || address.Value is null)
        {
            return address.MapError<
                IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>();
        }

        // The bytes of the manifest and of the row file are read from disk as is.
        var manifestBytes = _artifactReader.ReadArtifact(
            address.Value.ManifestPath);
        if (!manifestBytes.IsSuccess || manifestBytes.Value is null)
        {
            return OperationResult<
                IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>.Fail(
                    "Описи запечатанного набора уроков нет по названному пути.",
                    DatasetMissingCode);
        }

        var lessonsBytes = _artifactReader.ReadArtifact(address.Value.LessonsPath);
        if (!lessonsBytes.IsSuccess || lessonsBytes.Value is null)
        {
            return OperationResult<
                IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>.Fail(
                    "Файла строк запечатанного набора уроков нет по названному пути.",
                    DatasetMissingCode);
        }

        // The set is read by its own strict reader, not by this coordinator.
        var sealedDataset = RepositoryOwnedSupervisedDatasetManifest.ReadSealed(
            address.Value,
            manifestBytes.Value,
            lessonsBytes.Value,
            grantBinding.MaterialFraming,
            grantBinding.Grant.TargetMode);
        if (!sealedDataset.IsSuccess || sealedDataset.Value is null)
        {
            return sealedDataset.MapError<
                IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>();
        }

        // The set manifest must be exactly the one for which the grant was issued.
        if (!StringComparer.Ordinal.Equals(
                sealedDataset.Value.ManifestSha256,
                grantBinding.Grant.SealedDatasetManifestSha256))
        {
            return OperationResult<
                IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>.Fail(
                    "Опись запечатанного набора уроков не та, на которую выдано разрешение.",
                    DatasetMissingCode);
        }

        // Exactly one next lesson is presented: the one named by
        // the grant, found by its fixed number.
        var selected = grantBinding.OrderedLessons.Select(constraint => sealedDataset.Value.Lessons.FirstOrDefault(
            row => StringComparer.Ordinal.Equals(row.RowId, constraint.RowId))).ToArray();
        if (selected.Any(row => row is null))
        {
            return OperationResult<
                IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>.Fail(
                    "Следующего урока разрешения в запечатанном наборе нет.",
                    DatasetMissingCode);
        }

        // The lesson is presented to the admission in the admission's own row type.
        publicationDataset = sealedDataset.Value;
        return OperationResult<
            IReadOnlyList<RepositoryOwnedSupervisedLessonRow>>.Ok(
                Array.AsReadOnly(selected.Select(lesson => new RepositoryOwnedSupervisedLessonRow(
                    lesson!.RowId, lesson.Lesson)).ToArray()));
    }

    // Reads the typed random number generator snapshot from its bytes.
    private static OperationResult<LlmModelRandomStateSnapshot>
        ReadRandomStateSnapshot(byte[] randomStateBytes)
    {
        // Parsing is strict: unusable text does not become a snapshot.
        LlmModelRandomStateSnapshot? snapshot;
        try
        {
            snapshot = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                randomStateBytes);
        }
        catch (JsonException)
        {
            // Unusable bytes do not become a snapshot.
            return OperationResult<LlmModelRandomStateSnapshot>.Fail(
                "Снимок генератора случайных чисел родителя не читается.",
                RandomStateUnreadableCode);
        }

        // An empty snapshot, a foreign format, a foreign algorithm or empty entries
        // are not a continuation snapshot.
        if (snapshot is null
            || snapshot.Entries is null
            || snapshot.Entries.Count <= 0
            || snapshot.FormatVersion
                != LlmModelRandomStateSnapshot.CurrentFormatVersion
            || !StringComparer.Ordinal.Equals(
                snapshot.Algorithm,
                LlmModelRandomStateSnapshot.CurrentAlgorithm))
        {
            return OperationResult<LlmModelRandomStateSnapshot>.Fail(
                "Снимок генератора случайных чисел родителя непригоден по составу.",
                RandomStateUnreadableCode);
        }

        // The verified snapshot is returned as is.
        return OperationResult<LlmModelRandomStateSnapshot>.Ok(snapshot);
    }

    // Whether the optimizer settings of the grant and of the parent match bit by bit.
    private static bool SameOptimizerSettings(
        RepositoryOwnedSupervisedOptimizerSettings left,
        RepositoryOwnedSupervisedOptimizerSettings right)
        // The setting numbers are compared by bits, not with a tolerance: the settings are part
        // of the continuation identity, and "almost the same" settings are different ones.
        => BitConverter.SingleToInt32Bits(left.LearningRate)
                == BitConverter.SingleToInt32Bits(right.LearningRate)
            && BitConverter.SingleToInt32Bits(left.Beta1)
                == BitConverter.SingleToInt32Bits(right.Beta1)
            && BitConverter.SingleToInt32Bits(left.Beta2)
                == BitConverter.SingleToInt32Bits(right.Beta2)
            && BitConverter.SingleToInt32Bits(left.WeightDecay)
                == BitConverter.SingleToInt32Bits(right.WeightDecay)
            && BitConverter.SingleToInt32Bits(left.Epsilon)
                == BitConverter.SingleToInt32Bits(right.Epsilon)
            && BitConverter.SingleToInt32Bits(left.GradientClipNorm)
                == BitConverter.SingleToInt32Bits(right.GradientClipNorm);
}
