// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using LoRA;
using TensorCore.Layers;
using TransformerModel;

/// <summary>
/// Runs isolated, supervised LoRA updates and publishes an adapter only after
/// proving that base weights stayed byte-identical and adapter weights changed.
/// Non-empty DPO input is admitted by immutable server-owned legal policy and
/// routed through the stable 11.DPO capability before publication.
/// </summary>
public sealed class IncrementalTrainer : BaseService, IIncrementalTrainer,
    ITransactionalIncrementalTrainer
{
    private const int MaximumTransactionalTrainingExampleCount = 100_000;
    private const long MaximumTransactionalTrainingExampleUtf8Bytes =
        64L * 1024L * 1024L;
    private const string DpoTransactionRequiredErrorCode =
        "DPO_TRANSACTION_REQUIRED";

    /// <summary>
    /// The session model carries only a part of the adapter names expected by the
    /// continuation record: the absent part would have to be created anew, and the
    /// carried-over moments would land on unlearned weights.
    /// </summary>
    public const string SupervisedPartialAdapterTopologyCode =
        "SFT_TRAINING_PARTIAL_ADAPTER_TOPOLOGY";

    /// <summary>
    /// An already restored topology turned out to have two sources of adapter
    /// weights: the restored parent weights themselves and a separate adapter
    /// snapshot. Which of them is right is not decided by the continuation record.
    /// </summary>
    public const string SupervisedRestoredAdapterSourceConflictCode =
        "SFT_TRAINING_RESTORED_ADAPTER_SOURCE_CONFLICT";

    /// <summary>
    /// The attachment to an already restored topology changed the composition of the
    /// names of the model parameters, that is, it created a second adapter.
    /// </summary>
    public const string SupervisedRestoredTopologyChangedCode =
        "SFT_TRAINING_RESTORED_TOPOLOGY_CHANGED";

    /// <summary>
    /// The names expected by the continuation record point not to the parameters of
    /// the adapter of this trainer.
    /// </summary>
    public const string SupervisedRestoredTopologyIdentityMismatchCode =
        "SFT_TRAINING_RESTORED_TOPOLOGY_IDENTITY_MISMATCH";

    /// <summary>
    /// The attachment replaced the already loaded parent weights: this is a silent loss
    /// of previously performed training, so the training does not go any further.
    /// </summary>
    public const string SupervisedRestoredParentWeightsReplacedCode =
        "SFT_TRAINING_RESTORED_PARENT_WEIGHTS_REPLACED";

    public static LoraConfig DefaultConfig => CreateDefaultConfig();

    private readonly IIncrementalTrainingSessionFactory? _sessionFactory;
    private readonly string _adapterDir;
    private readonly LoraConfig _loraConfig;
    private readonly ServerOwnedLegalTrainingTeacherAdmissionAuthority?
        _legalTeacherAdmissionAuthority;
    private readonly IDpoTrainingExecutor? _dpoTrainingExecutor;
    private readonly int _dpoMaxStepCount;
    private readonly ISupervisedTrainingStepExecutor _supervisedTrainingStepExecutor;
    private readonly SemaphoreSlim _trainingGate = new(1, 1);

    // Compatibility constructor retained for callers that only exercise
    // pre-session validation. A real training call requires the factory overload.
    public IncrementalTrainer(ISessionStorage storage, string adapterDir = "adapters")
        : base(storage)
    {
        _adapterDir = adapterDir;
        _loraConfig = LoraApplicator.ValidateAndCanonicalize(CreateDefaultConfig());
        _dpoMaxStepCount = StableDpoTrainingExecutor.DefaultDpoStepCount;
        _supervisedTrainingStepExecutor = new ProductionSupervisedTrainingStepExecutor();
    }

    public IncrementalTrainer(
        ISessionStorage storage,
        IIncrementalTrainingSessionFactory sessionFactory,
        string adapterDir = "adapters",
        LoraConfig? loraConfig = null)
        : base(storage)
    {
        _loraConfig = LoraApplicator.ValidateAndCanonicalize(
            loraConfig ?? CreateDefaultConfig());
        _sessionFactory = sessionFactory
            ?? throw new ArgumentNullException(nameof(sessionFactory));
        _adapterDir = adapterDir
            ?? throw new ArgumentNullException(nameof(adapterDir));
        _dpoMaxStepCount = StableDpoTrainingExecutor.DefaultDpoStepCount;
        _supervisedTrainingStepExecutor = new ProductionSupervisedTrainingStepExecutor();
    }

    internal IncrementalTrainer(
        ISessionStorage storage,
        IIncrementalTrainingSessionFactory sessionFactory,
        ServerOwnedLegalTrainingTeacherAdmissionAuthority?
            legalTeacherAdmissionAuthority,
        string adapterDir = "adapters",
        LoraConfig? loraConfig = null,
        int dpoMaxStepCount = StableDpoTrainingExecutor.DefaultDpoStepCount)
        : this(
            storage,
            sessionFactory,
            legalTeacherAdmissionAuthority,
            new StableDpoTrainingExecutor(),
            adapterDir,
            loraConfig,
            dpoMaxStepCount)
    {
    }

    internal IncrementalTrainer(
        ISessionStorage storage,
        IIncrementalTrainingSessionFactory sessionFactory,
        ServerOwnedLegalTrainingTeacherAdmissionAuthority?
            legalTeacherAdmissionAuthority,
        IDpoTrainingExecutor dpoTrainingExecutor,
        string adapterDir = "adapters",
        LoraConfig? loraConfig = null,
        int dpoMaxStepCount = StableDpoTrainingExecutor.DefaultDpoStepCount)
        : this(
            storage,
            sessionFactory,
            legalTeacherAdmissionAuthority,
            dpoTrainingExecutor,
            new ProductionSupervisedTrainingStepExecutor(),
            adapterDir,
            loraConfig,
            dpoMaxStepCount)
    {
    }

    internal IncrementalTrainer(
        ISessionStorage storage,
        IIncrementalTrainingSessionFactory sessionFactory,
        ServerOwnedLegalTrainingTeacherAdmissionAuthority?
            legalTeacherAdmissionAuthority,
        IDpoTrainingExecutor dpoTrainingExecutor,
        ISupervisedTrainingStepExecutor supervisedTrainingStepExecutor,
        string adapterDir = "adapters",
        LoraConfig? loraConfig = null,
        int dpoMaxStepCount = StableDpoTrainingExecutor.DefaultDpoStepCount)
        : base(storage)
    {
        _loraConfig = LoraApplicator.ValidateAndCanonicalize(
            loraConfig ?? CreateDefaultConfig());
        _sessionFactory = sessionFactory
            ?? throw new ArgumentNullException(nameof(sessionFactory));
        _legalTeacherAdmissionAuthority = legalTeacherAdmissionAuthority;
        _dpoTrainingExecutor = dpoTrainingExecutor
            ?? throw new ArgumentNullException(nameof(dpoTrainingExecutor));
        var validatedDpoStepCount =
            StableDpoTrainingExecutor.ValidateDpoStepCount(dpoMaxStepCount);
        if (!validatedDpoStepCount.IsSuccess)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dpoMaxStepCount),
                validatedDpoStepCount.ErrorMessage);
        }

        _dpoMaxStepCount = validatedDpoStepCount.Value;
        _supervisedTrainingStepExecutor = supervisedTrainingStepExecutor
            ?? throw new ArgumentNullException(nameof(supervisedTrainingStepExecutor));
        _adapterDir = adapterDir
            ?? throw new ArgumentNullException(nameof(adapterDir));
    }

    public Task<OperationResult<TrainedAdapterArtifact>> TrainAsync(
        string domain,
        IReadOnlyList<TrainingExample> examples,
        IReadOnlyList<DpoPair> dpoPairs,
        CancellationToken cancellationToken = default)
        => TrainCoreAsync(
            domain,
            examples,
            dpoPairs,
            transaction: null,
            cancellationToken);

    Task<OperationResult<TrainedAdapterArtifact>>
        ITransactionalIncrementalTrainer.TrainTransactionAsync(
            string domain,
            IReadOnlyList<TrainingExample> examples,
            IReadOnlyList<DpoPair> dpoPairs,
            FileDpoPairStore.TransactionHandle transaction,
            CancellationToken cancellationToken)
        => TrainCoreAsync(
            domain,
            examples,
            dpoPairs,
            transaction ?? throw new ArgumentNullException(nameof(transaction)),
            cancellationToken);

    /// <summary>
    /// Performs one real training step of supervised-only training by an already
    /// verified typed admission and by the own handle of the supervised training
    /// transaction.
    /// </summary>
    /// <remarks>
    /// This is a method that is a neighbour of the former <see cref="TrainAsync"/> and
    /// <c>TrainTransactionAsync</c>, and not a new mode of theirs. It goes its own way and
    /// does NOT call the former training core with substitute arguments of
    /// preferences: an empty or zero preference transaction is not created, and the
    /// requirement of a preference transaction for the former path is not lifted by a
    /// single line.
    ///
    /// The order of the common part of the real work is taken from item 1 of section 3.3
    /// of the card about saving the optimizer state of supervised training
    /// (number 21 in the folder of fixes based on experiments) and is followed literally:
    /// first what is presented is verified without mutation, then the adapter
    /// is attached finally and loaded, then the accepted resumption builds and
    /// verifies stable named bindings, then it atomically imports the optimizer
    /// state and restores the random number generator. For an explicitly allowed
    /// new epoch a fresh optimizer is verified instead of the import. Only then
    /// is the training step performed. An import earlier than the final
    /// attachment is impossible: before the attachment the model has no names
    /// that the continuation record expects, and the resumption rejects with its
    /// own named code.
    ///
    /// There is no new executor of the step and no new format of the portable
    /// state here: the step is done by the already existing executor of the
    /// supervised training step, and through it — by the existing training step of
    /// the trainer; the bytes of the optimizer state are read and accepted by the existing portable format.
    /// The optimizer algorithm is not rewritten.
    ///
    /// The two step scales do not merge. The step of the checkpoint store is the
    /// parent step plus one; it comes from the reservation of the transaction. The
    /// scheduler step inside the trainer stays its own, per-session one, and this
    /// method does not touch it. The optimizer step is a third value of its own. All
    /// three land in the receipt as separate fields.
    ///
    /// The limit of one lesson per call is kept by the admission: the method trains
    /// exactly the admitted subset and not a single row more.
    /// </remarks>
    public async Task<OperationResult<SupervisedTransactionTrainingReceipt>>
        TrainSupervisedTransactionAsync(
            SupervisedTransactionTrainingRequest? request,
            CancellationToken cancellationToken = default)
    {
        // Cancellation is checked before any read of the input.
        cancellationToken.ThrowIfCancellationRequested();

        // The admission is mandatory: without the permission of the settings owner for
        // this material the training does not start at all, neither of the model nor of the step.
        var admission = request?.Admission;
        if (admission is null)
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Обучение только с учителем требует уже проверенного допуска владельца настройки.",
                SupervisedTransactionTrainingReceipt.AdmissionRequiredCode);
        }

        // The handle of the supervised training transaction is mandatory: without it the
        // training step has no durable owner and no scale of the steps of the store.
        var transaction = request!.Transaction;
        if (transaction is null)
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Обучение только с учителем требует собственной ручки сделки обучения с учителем.",
                SupervisedTransactionTrainingReceipt.TransactionRequiredCode);
        }

        // The session is mandatory: without a model, a trainer and an optimizer there is nothing to train with.
        var session = request.Session;
        if (session is null)
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Обучение только с учителем требует созданной сессии пошагового обучения.",
                SupervisedTransactionTrainingReceipt.SessionRequiredCode);
        }

        // The session must be initialized exactly by a supervised continuation
        // description. The former two kinds of initialization are not suitable for this
        // path: there is nothing to continue with supervision, and the path stays unavailable.
        var sessionDescriptor = session.CheckpointStart?.SupervisedContinuation;
        if (sessionDescriptor is null
            || session.CheckpointStart!.Source
                != IncrementalTrainingCheckpointStartSource.SupervisedContinuation)
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Эта сессия не инициализирована описанием продолжения обучения с учителем.",
                SupervisedContinuationSessionDescriptor.NotConfiguredCode);
        }

        // The accepted record "what to continue the lesson with": everything else is checked against it.
        var continuation = sessionDescriptor.Continuation;
        var newEpoch = sessionDescriptor.NewEpoch;
        var grant = newEpoch?.Grant;

        // The admission mode must not be substituted by a fresh epoch at the same bytes and cursor.
        var initializationMode = newEpoch is null
            ? RepositoryOwnedSupervisedContinuationMode.ResumeSft
            : RepositoryOwnedSupervisedContinuationMode.NewSftEpoch;
        if (admission.ContinuationMode != initializationMode)
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Режим допуска не совпадает с режимом инициализации сессии.",
                SupervisedTransactionTrainingReceipt.ContinuationMismatchCode);
        }

        // The admission and the continuation record must speak about one material.
        // A divergence of the domain, the framing of the material, the parent, the
        // vocabulary, the lesson set or the cursor means that what is not admitted would be trained.
        if (!StringComparer.Ordinal.Equals((continuation?.DomainSlug ?? grant!.Domain), admission.Domain)
            || (continuation?.TargetMode ?? grant!.TargetMode) != admission.TargetMode
            || !StringComparer.Ordinal.Equals(
                (continuation?.WeightsSha256 ?? grant!.ParentWeightsSha256),
                admission.ParentWeightsSha256)
            || !StringComparer.Ordinal.Equals(
                (continuation?.TokenizerSha256 ?? grant!.TokenizerSha256),
                admission.TokenizerSha256)
            || !StringComparer.Ordinal.Equals(
                (continuation?.SealedDatasetManifestSha256 ?? grant!.SealedDatasetManifestSha256),
                admission.SealedDatasetManifestSha256)
            || (continuation?.Cursor ?? grant!.ExpectedCursor) != admission.Cursor)
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Допуск обучения с учителем и запись продолжения названы разным материалом.",
                SupervisedTransactionTrainingReceipt.ContinuationMismatchCode);
        }

        // The window of the session model must be the same window by which the admission
        // split the lessons by length: otherwise the admitted length is measured by the wrong window.
        if (session.Model.Config.ContextLen != admission.ContextLength)
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Окно модели сессии не совпадает с окном, по которому допуск считал длину уроков.",
                SupervisedTransactionTrainingReceipt.ContinuationMismatchCode);
        }

        // The session must hold those very bytes of the parent and that very vocabulary
        // that are named by the continuation record.
        if (!StringComparer.Ordinal.Equals(
                session.BaseCheckpointSha256,
                (continuation?.WeightsSha256 ?? grant!.ParentWeightsSha256))
            || !StringComparer.Ordinal.Equals(
                session.TokenizerSha256,
                (continuation?.TokenizerSha256 ?? grant!.TokenizerSha256)))
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Сессия открыта не на тех весах или не на том словаре, что названы записью продолжения.",
                SupervisedTransactionTrainingReceipt.ContinuationMismatchCode);
        }

        // The reservation of the transaction must be a reservation of the same domain and
        // of the same parent, and its scale of steps must coincide with the continuation record.
        var reservation = transaction.Reservation;
        if (reservation?.BatchIdentity is { } boundBatch && !boundBatch.MatchesPlan(admission))
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Допуск не совпадает с полным пакетом и решениями долговечной брони.", RepositoryOwnedSupervisedBatchIdentity.InvalidCode);
        if (reservation?.LessonIdentity is { } boundLesson
            && (admission.AdmittedLessons.Count != 1
                || admission.AdmittedLessons[0].RowId != boundLesson.RowId
                || admission.AdmittedLessons[0].Lesson.SourceId != boundLesson.SourceId
                || admission.AdmittedLessons[0].ContentSha256 != boundLesson.ContentSha256))
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Допущенный урок не совпадает с бронью сделки.",
                FileSupervisedTrainingTransactionStore.LessonIdentityConflictCode);
        if (reservation is null
            || !StringComparer.Ordinal.Equals(reservation.DomainSlug, admission.Domain)
            || !StringComparer.Ordinal.Equals(
                reservation.ParentManifestSha256,
                admission.ParentManifestSha256)
            || reservation.ParentCheckpointStep != (continuation?.ParentCheckpointStep ?? newEpoch!.ParentCheckpointStep)
            || reservation.ChildCheckpointStep != (continuation?.CheckpointStep ?? (newEpoch!.ParentCheckpointStep + 1)))
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Ручка сделки обучения названа другим предметом, другим родителем или другой шкалой шагов.",
                SupervisedTransactionTrainingReceipt.TransactionMismatchCode);
        }

        // The adapter of this trainer must be the same one under which the carried-over
        // state was written: otherwise the names and the shapes will diverge.
        if (continuation is not null && !LoraIdentityEquals(
                continuation.Lora,
                TrainingSourceProvenance.Identify(_loraConfig)))
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Приспособление обучателя не то, при котором писалось перенесённое состояние оптимизатора.",
                SupervisedTransactionTrainingReceipt.AdapterIdentityMismatchCode);
        }

        // The executor of the step must be able to do the assigned framing of the
        // material. The question is asked here, before any mutation: an unsupported
        // framing costs zero model passes and zero updates, and training over all targets silently is forbidden.
        if (!_supervisedTrainingStepExecutor.SupportsTargetMode(admission.TargetMode))
        {
            return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                "Исполнитель учебного шага не поддерживает назначенную рамку подачи, поэтому обучение не выполняется.",
                ISupervisedTrainingStepExecutor.MaskedStepUnsupportedErrorCode);
        }

        // The training steps of this trainer go one at a time: that same single gate
        // that holds the former path holds this one too.
        var gateAcquired = false;
        try
        {
            await _trainingGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            gateAcquired = true;

            // Bind admission to the actual next Trainer step before attachment, optimizer import, RNG restore or Forward.
            var effectiveSettings = session.VerifySupervisedOptimizerSettings();
            if (!effectiveSettings.IsSuccess) // A catalog match alone cannot authorize a differently configured Trainer.
                return effectiveSettings.MapError<SupervisedTransactionTrainingReceipt>();

            // The names of the model parameters BEFORE the final attachment.
            var bindingsBeforeAttachment =
                CreateSupervisedOptimizerBindings(session.Model);

            // The names that the session model carries right now.
            var keysBeforeAttachment = new HashSet<string>(
                bindingsBeforeAttachment.Select(binding => binding.Key),
                StringComparer.Ordinal);

            // The names that the continuation record expects, without repetitions. A
            // repetition by itself rejects the resumption of the session with its own code;
            // here this set is needed only to tell the state of the topology apart.
            var expectedBindingKeys = new HashSet<string>(
                continuation?.OrderedOptimizerBindingKeys
                    ?? bindingsBeforeAttachment.Where(binding => !session.Model.BaseParameters.Contains(binding.Parameter))
                        .Select(binding => binding.Key).ToArray(),
                StringComparer.Ordinal);

            // The expected names that the model already carries, together with their own
            // parameters. Their number is exactly the discriminator of the three states.
            var restoredExpectedBindings = bindingsBeforeAttachment
                .Where(binding => expectedBindingKeys.Contains(binding.Key))
                .ToArray();

            // The third state — the mixed one — is forbidden right here, before a single
            // mutation. A part of the names is there, a part is not: the absent part would
            // have to be created anew with random values, the carried-over moments would
            // land on unlearned weights, and the previously performed training of this
            // part would disappear silently.
            if (restoredExpectedBindings.Length != 0
                && restoredExpectedBindings.Length != expectedBindingKeys.Count)
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Модель сессии несёт только часть ожидаемых записью продолжения имён приспособления, поэтому отсутствующую часть пришлось бы создать заново.",
                    SupervisedPartialAdapterTopologyCode);
            }

            // The first state — an already restored topology: the full bytes of the
            // parent came from disk together with their own adapters, and there is
            // nothing for this trainer to attach. The second state — not one
            // expected name on the model, that is, there is no adapter, and it has to
            // be attached. The former rejection "already attached" referred to
            // both of the first states at once and therefore ran the legitimately
            // restored session of the real disk factory into a prohibition.
            var topologyAlreadyRestored =
                expectedBindingKeys.Count != 0
                && restoredExpectedBindings.Length == expectedBindingKeys.Count;

            // The header of the live optimizer state is read without copying the
            // moments: it shows that the assembly of the session imported nothing.
            var metadataBeforeAttachment = session.Optimizer.ReadPortableMetadata(
                bindingsBeforeAttachment);
            if (!metadataBeforeAttachment.IsSuccess
                || metadataBeforeAttachment.Value is null)
            {
                return metadataBeforeAttachment
                    .MapError<SupervisedTransactionTrainingReceipt>();
            }

            // Accumulated state before the attachment means a foreign session that has
            // already been working: it cannot be a continuation.
            if (metadataBeforeAttachment.Value.Step != 0
                || metadataBeforeAttachment.Value.Entries.Count != 0)
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Живой оптимизатор сессии уже что-то накопил до присоединения приспособления.",
                    SupervisedTransactionTrainingReceipt
                        .SessionOptimizerNotFreshCode);
            }

            // This is the last boundary of cancellation: the mutation of the model begins
            // further on, and it must not be interrupted in the middle — the state would be left half-done.
            cancellationToken.ThrowIfCancellationRequested();

            // The parameters of the adapter and the bitwise snapshots before the training.
            IReadOnlyList<Parameter> adapterParameters;
            Dictionary<Parameter, int[]> baseSnapshot;
            Dictionary<Parameter, int[]> adapterSnapshot;
            try
            {
                // The already restored parent weights, one object each.
                // For the state "there is no adapter" this list is empty.
                var restoredParentParameters = restoredExpectedBindings
                    .Select(binding => binding.Parameter)
                    .Distinct<Parameter>(ReferenceEqualityComparer.Instance)
                    .ToArray();

                // The bitwise snapshot of the already loaded parent weights. It is taken
                // BEFORE the attachment and is checked after it, so the preservation
                // of these weights becomes an observable number and not a promise.
                var restoredParentSnapshot = topologyAlreadyRestored
                    ? SnapshotBits(restoredParentParameters)
                    : null;

                // For an already restored topology a second source of adapter
                // weights is forbidden: an adapter snapshot from the registry of the
                // domain would replace the already loaded parent weights, and the
                // continuation record does not allow proving their common origin — it
                // names the hash of the full weights, and not a separate hash of the
                // adapter. Therefore a named rejection stands here, and not a
                // silent replacement and not a silent skip of the presented input.
                if (topologyAlreadyRestored
                    && session.ParentAdapterCheckpoint is not null)
                {
                    return OperationResult<SupervisedTransactionTrainingReceipt>
                        .Fail(
                            "Сессия принесла и уже восстановленные веса родителя, и отдельный слепок приспособления, поэтому источник весов приспособления неоднозначен.",
                            SupervisedRestoredAdapterSourceConflictCode);
                }

                // The FINAL ATTACHMENT of the adapter to the session model.
                // The existing applier itself distinguishes an empty slot from an occupied
                // one: an occupied compatible slot it accepts as it is and does NOT
                // fill it again, while an incompatible one it rejects by rank, by gain,
                // by scale and by the probability of dropping. Therefore exactly what is
                // absent gets attached, and a second implementation of attachment does
                // not appear here.
                // Only absent SFT slots use the startup-owned seeds, after the existing settings gate.
                // Restored slots retain their loaded weights and RNG identity through idempotent Apply.
                var adapters = !topologyAlreadyRestored && session.SupervisedAdapterSeedAuthority is { } seeds
                    ? LoraApplicator.ApplySeeded(session.Model, _loraConfig,
                        seeds.RootInitializationSeed, seeds.PolicyDropoutStreamDomain)
                    : LoraApplicator.Apply(session.Model, _loraConfig);

                // The adapter snapshot of the parent, if the session brought it, is
                // loaded immediately after the attachment and before any bindings.
                var parentAdapterCheckpoint = session.ParentAdapterCheckpoint;
                if (parentAdapterCheckpoint is not null)
                {
                    using var parentStream = parentAdapterCheckpoint.OpenRead();
                    session.Model.LoadAdapterCheckpoint(parentStream);
                }

                // The parameters of the adapter themselves, one time each.
                adapterParameters = adapters
                    .SelectMany(adapter => adapter.AdapterParameters)
                    .Select(entry => entry.Parameter)
                    .Distinct<Parameter>(ReferenceEqualityComparer.Instance)
                    .ToArray();

                // An attachment without parameters has nothing to train.
                if (adapterParameters.Count == 0)
                {
                    return OperationResult<SupervisedTransactionTrainingReceipt>
                        .Fail(
                            "Присоединение приспособления не дало ни одного параметра для обучения.",
                            SupervisedTransactionTrainingReceipt
                                .NoAdapterParameterCode);
                }

                // The check of the already restored topology by names, by composition
                // and bitwise. It stands after the attachment, because only here
                // is it visible that the applier really created nothing
                // and replaced nothing.
                if (topologyAlreadyRestored)
                {
                    var preserved = VerifyRestoredAdapterTopologyPreserved(
                        session,
                        expectedBindingKeys,
                        keysBeforeAttachment,
                        restoredParentParameters,
                        restoredParentSnapshot!,
                        adapterParameters);
                    // Any divergence stops the path before the training step.
                    if (!preserved.IsSuccess)
                    {
                        return preserved
                            .MapError<SupervisedTransactionTrainingReceipt>();
                    }
                }

                // The snapshot of the frozen base: it must stay bitwise the same.
                baseSnapshot = SnapshotBits(session.Model.BaseParameters);
                // The snapshot of the adapter: it must change.
                adapterSnapshot = SnapshotBits(adapterParameters);
            }
            catch (Exception exception)
                when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Приспособление не присоединилось или слепок приспособления родителя непригоден.",
                    SupervisedTransactionTrainingReceipt.AttachmentFailedCode);
            }

            // RESUMPTION by the accepted owner of the order: it builds and verifies
            // stable named bindings, atomically imports the optimizer state
            // and restores the random number generator. There is no second
            // order here, and no fresh moments are created on a rejection.
            var resumed = newEpoch is null
                ? session.ResumeSupervisedContinuationAfterFinalAttachment()
                : session.VerifyNewSupervisedEpochAfterFinalAttachment();
            if (!resumed.IsSuccess || resumed.Value is null)
                return resumed.MapError<SupervisedTransactionTrainingReceipt>();
            var resumeReceipt = resumed.Value;

            // The names of the parameters after the attachment: the optimizer step
            // before and after the training step is read by them.
            var bindingsAfterResume =
                CreateSupervisedOptimizerBindings(session.Model);

            // The optimizer step BEFORE the training step: the carried-over value.
            var metadataBeforeTraining = session.Optimizer.ReadPortableMetadata(
                bindingsAfterResume);
            if (!metadataBeforeTraining.IsSuccess
                || metadataBeforeTraining.Value is null)
            {
                return metadataBeforeTraining
                    .MapError<SupervisedTransactionTrainingReceipt>();
            }
            var optimizerStepBeforeTraining = metadataBeforeTraining.Value.Step;

            // The series of lessons and the training step itself.
            float[] losses;
            try
            {
                // The framing of the material is converted into the framing carrier of the
                // step by the names of the values: an unknown value would get a loud
                // rejection, and not a silent fallback to training over all targets.
                var stepTargetMode = SupervisedTargetModeSeam.ToStepTargetMode(
                    admission.TargetMode);

                // The series is assembled from exactly the admitted subset of lessons.
                var series = new TrainingLoop.SupervisedTokenStep[
                    admission.AdmittedLessons.Count];
                for (var index = 0; index < admission.AdmittedLessons.Count; index++)
                {
                    // The admitted lesson: its tokens are already counted by the vocabulary
                    // of the captured parent, so there is no second encoding.
                    var admitted = admission.AdmittedLessons[index];
                    // The signs of the lesson and its weight — as their own copy for the step.
                    var step = new TrainingLoop.SupervisedTokenStep(
                        admitted.TokenIds.ToArray(),
                        checked((float)admitted.Lesson.Weight))
                    {
                        // The selected framing reaches every step of the series.
                        TargetMode = stepTargetMode,
                    };
                    // In the framing "the answer only" the lesson gets a mask of its own,
                    // built by the owner of the format of the training row.
                    if (admission.TargetMode == SupervisedTargetMode.ResponseTargets)
                    {
                        var responseTargetMask = BuildResponseTargetMask(
                            session,
                            admitted.Lesson,
                            admitted.TokenIds);
                        // An unparsed boundary of the answer is a training rejection, and not
                        // a silent fallback to training over all targets.
                        if (!responseTargetMask.IsSuccess
                            || responseTargetMask.Value is null)
                        {
                            return responseTargetMask
                                .MapError<SupervisedTransactionTrainingReceipt>();
                        }

                        // The mask of this lesson, and not of the set, as its own copy.
                        step = step with
                        {
                            ResponseTargetMask =
                                responseTargetMask.Value.ToArray(),
                        };
                    }

                    series[index] = step;
                }

                // A REAL TRAINING STEP: the series goes to the existing executor
                // of the supervised training step, and through it to the existing
                // training step of the trainer. The right to change the model before
                // the lesson is not taken here: that right belongs to the admission
                // of preference training, and this path has an admission of its own.
                losses = _supervisedTrainingStepExecutor.ExecuteSeries(
                    session,
                    series,
                    adapterParameters,
                    CancellationToken.None,
                    acquireStepMutationPermit: null,
                    stepCompleted: request.Progress.StepCompleted);
            }
            catch (Exception exception)
                when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Учебный шаг обучения с учителем не выполнен.",
                    SupervisedTransactionTrainingReceipt.StepFailedCode);
            }

            // The frozen base must stay bitwise the same.
            if (!MatchesSnapshot(session.Model.BaseParameters, baseSnapshot))
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Замороженная основа изменилась во время учебного шага обучения с учителем.",
                    SupervisedTransactionTrainingReceipt.BaseMutationCode);
            }

            // A non-finite value in the adapter does not count as training.
            if (!AllFinite(adapterParameters))
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Учебный шаг обучения с учителем дал неконечное значение в параметре приспособления.",
                    SupervisedTransactionTrainingReceipt.NonFiniteCode);
            }

            // An unchanged adapter means that there was no training.
            if (MatchesSnapshot(adapterParameters, adapterSnapshot))
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Параметры приспособления не изменились во время учебного шага обучения с учителем.",
                    SupervisedTransactionTrainingReceipt.NoAdapterUpdateCode);
            }

            // The optimizer step AFTER the training step is read by the same header.
            var metadataAfterTraining = session.Optimizer.ReadPortableMetadata(
                bindingsAfterResume);
            if (!metadataAfterTraining.IsSuccess
                || metadataAfterTraining.Value is null)
            {
                return metadataAfterTraining
                    .MapError<SupervisedTransactionTrainingReceipt>();
            }
            var optimizerStepAfterTraining = metadataAfterTraining.Value.Step;

            // There must be exactly as many updates as there are admitted lessons:
            // not one extra update and not one missed one.
            if (optimizerStepAfterTraining
                != optimizerStepBeforeTraining + admission.AdmittedCount)
            {
                return OperationResult<SupervisedTransactionTrainingReceipt>.Fail(
                    "Шаг оптимизатора после обучения не вырос ровно на число допущенных уроков.",
                    SupervisedTransactionTrainingReceipt
                        .OptimizerStepNotAdvancedCode);
            }

            // The receipt is assembled only after all the checks. The three step scales
            // land in it as separate fields and do not merge anywhere.
            return OperationResult<SupervisedTransactionTrainingReceipt>.Ok(
                new SupervisedTransactionTrainingReceipt(
                    resumeReceipt,
                    reservation.TransactionId,
                    admission.AdmittedBatchSha256,
                    admission.PresentedCount,
                    admission.AdmittedCount,
                    admission.DeferredCount,
                    // The number of updates is taken as measured: it is the difference of the
                    // optimizer step before and after, and not a promise by the number of lessons.
                    optimizerStepAfterTraining - optimizerStepBeforeTraining,
                    reservation.ParentCheckpointStep,
                    reservation.ChildCheckpointStep,
                    admission.Cursor,
                    optimizerStepBeforeTraining,
                    optimizerStepAfterTraining,
                    adapterParameters.Count,
                    Array.AsReadOnly(losses)));
        }
        finally
        {
            // The gate is always released, as it is on the former path too.
            if (gateAcquired)
                _trainingGate.Release();
        }
    }

    // Stable named bindings of the model parameters for reading and accepting the
    // portable optimizer state. The names are taken from the model itself, and are not
    // written alongside: a second way to name a parameter does not appear here.
    private static IReadOnlyList<TrainingLoop.Optimizers.AdamWParameterBinding>
        CreateSupervisedOptimizerBindings(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Select(entry => new TrainingLoop.Optimizers.AdamWParameterBinding(
                entry.Key,
                entry.Parameter))
            .ToArray();

    // The check of the already restored compatible topology of the adapter after
    // the final attachment: the composition of the names, the identity of the parameters
    // themselves and the bitwise preservation of the already loaded parent weights. The
    // shapes and the numbers themselves of the carried-over state are verified further on by
    // the existing atomic import of the optimizer inside the resumption of the session; a
    // second check of the shapes does not appear here.
    private static OperationResult<bool>
        VerifyRestoredAdapterTopologyPreserved(
            IncrementalTrainingSession session,
            IReadOnlySet<string> expectedBindingKeys,
            IReadOnlySet<string> keysBeforeAttachment,
            IReadOnlyList<Parameter> restoredParentParameters,
            IReadOnlyDictionary<Parameter, int[]> restoredParentSnapshot,
            IReadOnlyList<Parameter> adapterParameters)
    {
        // The names of the model parameters AFTER the final attachment.
        var keysAfterAttachment = new HashSet<string>(
            CreateSupervisedOptimizerBindings(session.Model)
                .Select(binding => binding.Key),
            StringComparer.Ordinal);
        // For an already restored topology the attachment must neither add a
        // name nor lose a name: an added name would mean a second adapter created
        // anew instead of the accepted restored one.
        if (!keysAfterAttachment.SetEquals(keysBeforeAttachment))
        {
            return OperationResult<bool>.Fail(
                "Присоединение к уже восстановленной топологии изменило состав имён параметров модели.",
                SupervisedRestoredTopologyChangedCode);
        }

        // The parameters of the adapter of this trainer, identified by reference.
        var adapterParameterSet = new HashSet<Parameter>(
            adapterParameters,
            ReferenceEqualityComparer.Instance);
        // Every name expected by the continuation record must point exactly to a
        // parameter of the adapter of this trainer, and not to a foreign model
        // parameter of the same name: otherwise the moments would land in the wrong place.
        if (restoredParentParameters.Count != expectedBindingKeys.Count
            || restoredParentParameters.Any(
                parameter => !adapterParameterSet.Contains(parameter)))
        {
            return OperationResult<bool>.Fail(
                "Ожидаемые записью продолжения имена указывают не на параметры приспособления этого обучателя.",
                SupervisedRestoredTopologyIdentityMismatchCode);
        }

        // The parent weights must stay the same objects and the same bits.
        // The check goes by reference and by bits at once, so both a substitution of the
        // object and a change of the value give one and the same named rejection.
        if (!MatchesSnapshot(restoredParentParameters, restoredParentSnapshot))
        {
            return OperationResult<bool>.Fail(
                "Присоединение заменило уже загруженные веса родителя в уже восстановленной топологии.",
                SupervisedRestoredParentWeightsReplacedCode);
        }

        // All three checks have passed: the parent weights are preserved, no new
        // adapter has been created, the names point to this trainer.
        return OperationResult<bool>.Ok(true);
    }

    private async Task<OperationResult<TrainedAdapterArtifact>> TrainCoreAsync(
        string domain,
        IReadOnlyList<TrainingExample> examples,
        IReadOnlyList<DpoPair> dpoPairs,
        FileDpoPairStore.TransactionHandle? transaction,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var exampleSnapshotResult = CaptureTrainingExamples(examples);
        if (!exampleSnapshotResult.IsSuccess
            || exampleSnapshotResult.Value is null)
        {
            return exampleSnapshotResult.MapError<TrainedAdapterArtifact>();
        }
        examples = exampleSnapshotResult.Value;
        var validationFailure = ValidateRequest(domain, examples);
        if (validationFailure is not null)
            return validationFailure;

        var dpoSnapshotResult = DpoPairBatchSnapshot.Capture(dpoPairs);
        if (!dpoSnapshotResult.IsSuccess || dpoSnapshotResult.Value is null)
            return dpoSnapshotResult.MapError<TrainedAdapterArtifact>();
        var dpoSnapshot = dpoSnapshotResult.Value;

        if (dpoSnapshot.Any(pair => pair is null
                                    || string.IsNullOrWhiteSpace(pair.Prompt)
                                    || string.IsNullOrWhiteSpace(pair.Chosen)
                                    || string.IsNullOrWhiteSpace(pair.Rejected)
                                    || !StringComparer.Ordinal.Equals(pair.Domain, domain)))
        {
            return OperationResult<TrainedAdapterArtifact>.Fail(
                "Every DPO pair must be complete and belong to the training domain.",
                "INVALID_DPO_PAIR");
        }
        ServerOwnedLegalTrainingTeacherAdmissionLease?
            legalTeacherAdmissionLease = null;
        // The stale-lesson correction projection. While it is empty, the lesson batch
        // and its fingerprint remain identical down to the byte; it is populated only
        // when an admitted preference pair actually corrects
        // the answer of a lesson in this domain.
        ProjectedSupervisedBatch? supervisedCorrection = null;
        if (dpoSnapshot.Count > 0)
        {
            var trainingContent = DpoPairTrainingContentAuthority
                .Project(dpoSnapshot);
            if (!trainingContent.IsSuccess || trainingContent.Value is null)
                return trainingContent.MapError<TrainedAdapterArtifact>();

            var governanceResult = TrainingDataGovernanceAdmission.Validate(dpoSnapshot);
            if (!governanceResult.IsSuccess)
                return governanceResult.MapError<TrainedAdapterArtifact>();

            if (dpoSnapshot.Any(static pair => pair.TeacherProvenance is null))
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Typed teacher provenance is required before DPO training.",
                    LegalTrainingTeacherAdmissionAuthority
                        .ProvenanceRequiredErrorCode);
            }

            if (_legalTeacherAdmissionAuthority is null
                || !_legalTeacherAdmissionAuthority.IsAvailable)
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Server-owned legal teacher policy is required for DPO training.",
                    LegalTrainingTeacherAdmissionAuthority.ConfigurationRequiredErrorCode);
            }

            var provenanceAdmission = _legalTeacherAdmissionAuthority
                .ValidateBatch(dpoSnapshot.Select(static pair =>
                    pair.TeacherProvenance));
            if (!provenanceAdmission.IsSuccess)
                return provenanceAdmission.MapError<TrainedAdapterArtifact>();

            if (transaction is null)
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Durable DPO transaction authority is required before training.",
                    DpoTransactionRequiredErrorCode);
            }

            if (_dpoTrainingExecutor is null)
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Server-owned legal teacher policy is required for DPO training.",
                    LegalTrainingTeacherAdmissionAuthority.ConfigurationRequiredErrorCode);
            }

            var admissionResult = _legalTeacherAdmissionAuthority
                .AcquireTrainingLease(
                    trainingContent.Value,
                    dpoSnapshot
                        .Select(static pair => pair.TeacherProvenance)
                        .ToArray(),
                    transaction,
                    domain);
            if (!admissionResult.IsSuccess || admissionResult.Value is null)
                return admissionResult.MapError<TrainedAdapterArtifact>();
            legalTeacherAdmissionLease = admissionResult.Value;

            // The replacement of an outdated answer of a lesson is performed below, right
            // after the creation of the session, and not here. The reason is exactly one: the
            // fingerprint of the set being replaced must name that training objective which
            // this set really learns, and the assigned mode of the objective lives in the request
            // of the session and is not yet known before the session is created. The port mutates
            // nothing: the parsing only compares the texts and either replaces one
            // answer or refuses, so all the former boundaries are preserved —
            // the pair is already admitted, while the provenance, the signs of the training rows and the
            // fingerprint of the candidate are still not built yet.
        }
        using var admissionLeaseScope = legalTeacherAdmissionLease;

        if (_sessionFactory is null)
        {
            return OperationResult<TrainedAdapterArtifact>.Fail(
                "An incremental training session factory is required.",
                "TRAINING_SESSION_CREATION_FAILED");
        }

        var gateAcquired = false;
        try
        {
            await _trainingGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            gateAcquired = true;

            var sessionPermit = AcquireMutationPermit(
                legalTeacherAdmissionLease);
            if (!sessionPermit.IsSuccess || sessionPermit.Value is null)
                return sessionPermit.MapError<TrainedAdapterArtifact>();
            OperationResult<IncrementalTrainingSession> sessionResult;
            using (sessionPermit.Value)
            {
                cancellationToken.ThrowIfCancellationRequested();
                sessionResult = _sessionFactory.Create(domain, cancellationToken);
            }

            var postSessionPermit = AcquireMutationPermit(
                legalTeacherAdmissionLease);
            if (!postSessionPermit.IsSuccess
                || postSessionPermit.Value is null)
            {
                return postSessionPermit.MapError<TrainedAdapterArtifact>();
            }

            IncrementalTrainingSession session;
            using (postSessionPermit.Value)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!sessionResult.IsSuccess || sessionResult.Value is null)
                {
                    return OperationResult<TrainedAdapterArtifact>.Fail(
                        sessionResult.ErrorMessage,
                        sessionResult.ErrorCode);
                }

                session = sessionResult.Value;
            }

            // The assigned mode of the objective is read from the request of the session — from that
            // single place where the composition of the server can set it. There is no
            // request (former sessions on a saved base) or the mode in it is not
            // filled in — that means the former training objective: all the shifted targets.
            var supervisedTargetMode =
                session.CheckpointStart?.RepositoryStartRequest
                    ?.SupervisedTargetMode
                ?? SupervisedTargetMode.AllTargets;

            // The support of the mode is asked here, and this is the earliest place where
            // the mode is known at all: the session is already created, but the durable
            // transaction has not yet begun the mutation, the adapters are not yet attached,
            // and not one training step has been made yet. Therefore an executor that cannot
            // do the assigned mode costs zero model passes and zero
            // updates. Training over all targets silently instead of the assigned mode
            // is forbidden: that would substitute the training objective behind the caller's back.
            if (!_supervisedTrainingStepExecutor.SupportsTargetMode(
                    supervisedTargetMode))
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Исполнитель учебного шага не поддерживает назначенный режим цели, поэтому обучение не выполняется.",
                    ISupervisedTrainingStepExecutor
                        .MaskedStepUnsupportedErrorCode);
            }

            // The order of training is this: first one step of comparing preferences
            // leads the model away from the rejected text, then the supervised lessons
            // consolidate the answers. If the answer of the lesson still verbatim contains
            // the rejected text, the training step would cancel the correction just obtained.
            // Therefore the replacement is made here: the pair is already admitted, the mode
            // of the objective is already known, while the provenance, the signs of the training rows and the
            // fingerprint of the candidate are not built yet. As long as the pair is not admitted, it has no
            // right to change the lesson.
            if (dpoSnapshot.Count > 0
                && DpoSupervisedCorrectionProjection.HasCorrectionCandidate(
                    domain,
                    examples,
                    dpoSnapshot))
            {
                // The fingerprint of the set before the replacement is computed by its existing owner,
                // so the corrected fingerprint refers to the exact value
                // that the set would have without the replacement. The training objective is passed
                // as the actual one — the one that this set really learns.
                var originalExampleBatch =
                    BuildTrainingExampleBatchSha256(
                        examples,
                        supervisedTargetMode);
                if (!originalExampleBatch.IsSuccess
                    || originalExampleBatch.Value is null)
                {
                    return originalExampleBatch
                        .MapError<TrainedAdapterArtifact>();
                }

                // The numbers of the pairs are taken from the durable transaction: the pair itself does
                // not store its own number, while the provenance of the corrected lesson must
                // name the exact pair that allowed it.
                var identifiedPairs = IdentifyAdmittedTransactionPairs(
                    domain,
                    dpoSnapshot,
                    transaction!);
                if (!identifiedPairs.IsSuccess || identifiedPairs.Value is null)
                    return identifiedPairs.MapError<TrainedAdapterArtifact>();

                // The parsing compares verbatim and either replaces exactly one answer,
                // or refuses on ambiguity — before any mutation of the model
                // and before the start of the mutation of the transaction.
                var projection = DpoSupervisedCorrectionProjection.Project(
                    domain,
                    examples,
                    identifiedPairs.Value,
                    originalExampleBatch.Value);
                if (!projection.IsSuccess || projection.Value is null)
                    return projection.MapError<TrainedAdapterArtifact>();

                // The corrected set becomes the only training input:
                // the signs, the fingerprint and the training further on use only it.
                supervisedCorrection = projection.Value;
                examples = supervisedCorrection.Examples;
            }

            if (RequiresRepositoryOwnedCheckpointPublication(session)
                && transaction is null)
            {
                // WHY: a repository-owned session, including the first
                // authorized cold start, must publish its full-model
                // checkpoint only after transaction.CompleteCandidate accepts
                // the adapter candidate. Otherwise an adapter-only success
                // could leave no step 000001 for the next process to load.
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "A repository-owned training session requires a durable DPO transaction before training.",
                    DpoTransactionRequiredErrorCode);
            }

            RepositoryOwnedDpoDatasetManifestIdentity?
                currentRepositoryOwnedDpoDatasetManifest = null;
            if (RequiresRepositoryOwnedCheckpointPublication(session))
            {
                var currentDpoDatasetManifest =
                    ResolveCurrentRepositoryOwnedDpoDatasetManifest(
                        session,
                        dpoSnapshot);
                if (!currentDpoDatasetManifest.IsSuccess
                    || currentDpoDatasetManifest.Value is null)
                {
                    return currentDpoDatasetManifest
                        .MapError<TrainedAdapterArtifact>();
                }

                currentRepositoryOwnedDpoDatasetManifest =
                    currentDpoDatasetManifest.Value;
            }

            // Without correction, provenance is built in the existing way from
            // the lessons' own source identities. With correction, use the already
            // validated projection lineage: it includes both the original and
            // derived source identity of each replaced lesson, so provenance
            // shows both what was taught previously and what replaced it.
            var currentManifestResult = supervisedCorrection is null
                ? TrainingSourceProvenance.BuildManifest(
                    examples.Select(static example => example.SourceId))
                : OperationResult<TrainingSourceManifest>.Ok(
                    supervisedCorrection.TrainingSources);
            if (!currentManifestResult.IsSuccess || currentManifestResult.Value is null)
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    currentManifestResult.ErrorMessage,
                    currentManifestResult.ErrorCode);
            }

            var parentAdapterCheckpoint = session.ParentAdapterCheckpoint;
            if (parentAdapterCheckpoint?.Provenance is { } parentProvenance)
            {
                var expectedLora = TrainingSourceProvenance.Identify(_loraConfig);
                if (!StringComparer.Ordinal.Equals(
                        parentProvenance.BaseCheckpointSha256,
                        session.BaseCheckpointSha256)
                    || !StringComparer.Ordinal.Equals(
                        parentProvenance.TokenizerSha256,
                        session.TokenizerSha256)
                    || parentProvenance.Model != session.ModelIdentity
                    || !LoraIdentityEquals(parentProvenance.Lora, expectedLora))
                {
                    return OperationResult<TrainedAdapterArtifact>.Fail(
                        "The parent adapter provenance is incompatible with the training session.",
                        "ADAPTER_PROVENANCE_MISMATCH");
                }
            }

            var combinedManifestResult = TrainingSourceProvenance.Combine(
                parentAdapterCheckpoint?.Provenance.TrainingSources,
                currentManifestResult.Value);
            if (!combinedManifestResult.IsSuccess || combinedManifestResult.Value is null)
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    combinedManifestResult.ErrorMessage,
                    combinedManifestResult.ErrorCode);
            }
            var combinedManifest = combinedManifestResult.Value;
            var tokenSequences = new List<IReadOnlyList<int>>(examples.Count);
            // The masks of the answer targets are needed only by the assigned mode. In the former
            // mode the list stays an empty reference, so not one row below
            // does extra work for the former path and does not change its behaviour.
            var responseTargetMasks =
                supervisedTargetMode == SupervisedTargetMode.ResponseTargets
                    ? new List<IReadOnlyList<float>>(examples.Count)
                    : null;
            foreach (var example in examples)
            {
                var tokenizationContinuationPermit = AcquireMutationPermit(
                    legalTeacherAdmissionLease);
                if (!tokenizationContinuationPermit.IsSuccess
                    || tokenizationContinuationPermit.Value is null)
                {
                    return tokenizationContinuationPermit
                        .MapError<TrainedAdapterArtifact>();
                }

                using (tokenizationContinuationPermit.Value)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }

                // The training-row format comes from its sole owner,
                // SupervisedTextSequence: prompt, one newline, response,
                // one tokenizer call. The tokens remain the same as before, but
                // saved-state answer checking and stop diagnostics now read
                // the same format.
                var tokenIds = SupervisedTextSequence.EncodeJointLf(
                    session.Tokenizer,
                    example.Prompt,
                    example.Response);
                if (tokenIds.Count < 2)
                {
                    return OperationResult<TrainedAdapterArtifact>.Fail(
                        "A training example must encode to at least two tokens.",
                        "INVALID_TRAINING_EXAMPLE");
                }

                if (tokenIds.Count > session.Model.Config.ContextLen + 1)
                {
                    return OperationResult<TrainedAdapterArtifact>.Fail(
                        "A training example exceeds the model context.",
                        "TRAINING_EXAMPLE_CONTEXT_EXCEEDED");
                }

                tokenSequences.Add(tokenIds);
                // In the assigned mode every lesson gets a mask of its own of the
                // answer targets, built by the owner of the format of the training row.
                if (responseTargetMasks is not null)
                {
                    var responseTargetMask = BuildResponseTargetMask(
                        session,
                        example,
                        tokenIds);
                    // An unparsed boundary of the answer in the assigned mode is a rejection
                    // of training with zero updates, and not a silent fallback to
                    // training over all targets: a fallback would substitute the training objective.
                    if (!responseTargetMask.IsSuccess
                        || responseTargetMask.Value is null)
                    {
                        return responseTargetMask
                            .MapError<TrainedAdapterArtifact>();
                    }

                    responseTargetMasks.Add(responseTargetMask.Value);
                }
            }

            FileDpoPairStore.CandidateReservation? transactionCandidate = null;
            if (transaction is not null)
            {
                // Without correction, the batch fingerprint remains at the existing first
                // version, so previous candidate records and their recovery
                // do not change. With correction, the second version is computed:
                // it binds the same lesson fields, the pre-replacement batch fingerprint,
                // and ordered replacement records, and is computed after projection.
                // Both fingerprints are asked about that training objective which this
                // run really learns: the mode is taken from the request of the session.
                // Therefore one and the same set of lessons in two different modes gives
                // two different fingerprints and cannot be accepted as already accepted, while
                // the former mode still adds zero bytes to the fingerprint and
                // leaves all the former candidate records matching.
                var exactExampleBatch = supervisedCorrection is null
                    ? BuildTrainingExampleBatchSha256(
                        examples,
                        supervisedTargetMode)
                    : BuildCorrectedTrainingExampleBatchSha256(
                        examples,
                        supervisedCorrection,
                        supervisedTargetMode);
                if (!exactExampleBatch.IsSuccess
                    || exactExampleBatch.Value is null)
                {
                    return exactExampleBatch.MapError<TrainedAdapterArtifact>();
                }
                var preparedCandidate = transaction.PrepareCandidate(
                    domain,
                    new FileDpoPairStore.CandidateProvenanceSeed(
                        combinedManifest,
                        parentAdapterCheckpoint is null
                            ? FileDpoPairStore.NoParentAdapterIdentity
                            : parentAdapterCheckpoint.Provenance.AdapterSha256,
                        session.BaseCheckpointSha256,
                        session.TokenizerSha256,
                        session.ModelIdentity,
                        TrainingSourceProvenance.Identify(_loraConfig),
                        examples.Count,
                        exactExampleBatch.Value,
                        // The identifying record of the corrected batch. Without a replacement
                        // it stays empty, so the seed keeps its
                        // original meaning and every former candidate record
                        // still matches, and the recovery by it does not
                        // change. With a replacement the record names the version of the contract
                        // of projection at its owner, the fingerprint of the batch before the replacements and
                        // those very same replacements in the order in which the parsing
                        // collected them. The store itself will verify this record: the numbers
                        // of the lessons must go strictly in ascending order, without
                        // repetitions and within the declared size of the batch.
                        supervisedCorrection is null
                            ? null
                            : new FileDpoPairStore.SupervisedProjectionIdentity(
                                DpoSupervisedCorrectionProjection.Version,
                                supervisedCorrection.OriginalBatchSha256,
                                supervisedCorrection.Corrections)));
                if (!preparedCandidate.IsSuccess
                    || preparedCandidate.Value is null)
                {
                    return preparedCandidate.MapError<TrainedAdapterArtifact>();
                }
                transactionCandidate = preparedCandidate.Value;
                if (transactionCandidate.ExistingArtifact is not null)
                {
                    // WHY: an existing durable adapter candidate is a valid
                    // idempotent adapter result, but a repository-owned run
                    // also owes the sealed full-model checkpoint. The retry
                    // may therefore reuse only these already accepted bytes to
                    // finish publication, never a second DPO/supervised pass.
                    if (RequiresRepositoryOwnedCheckpointPublication(session))
                    {
                        var recoveredCheckpoint =
                            PublishRepositoryOwnedCheckpointFromExistingCandidate(
                                session,
                                transactionCandidate,
                                currentRepositoryOwnedDpoDatasetManifest,
                                legalTeacherAdmissionLease);
                        if (!recoveredCheckpoint.IsSuccess)
                            return recoveredCheckpoint
                                .MapError<TrainedAdapterArtifact>();
                    }

                    return OperationResult<TrainedAdapterArtifact>.Ok(
                        transactionCandidate.ExistingArtifact);
                }
            }
            using var transactionCandidateScope = transactionCandidate;

            var trainingCancellationToken = cancellationToken;
            if (transaction is not null)
            {
                // This is the last cancellable boundary. The durable state is
                // changed before the first model mutation; every later step
                // must finish or leave an exact recoverable candidate stage.
                cancellationToken.ThrowIfCancellationRequested();
                var mutation = transaction.BeginMutation(domain);
                if (!mutation.IsSuccess)
                    return mutation.MapError<TrainedAdapterArtifact>();
                trainingCancellationToken = CancellationToken.None;
            }

            IReadOnlyList<Parameter> adapterParameters;
            Dictionary<Parameter, int[]> baseSnapshot;
            Dictionary<Parameter, int[]> adapterSnapshot;
            DpoReferenceSnapshot? dpoReference = null;
            // The original rejection of the grant of the right to change the model before the lesson of the series
            // is remembered HERE, outside the attempt, and only then is the series
            // interrupted by a throw. The reason is exactly this: the rejection is born inside
            // the series, and the series can report trouble only by a throw, while the catch
            // of non-fatal rejections below turns ANY throw into the common code
            // of a training failure. Without this memory the caller would lose its own
            // rejection code of the admission — that is exactly how it was lost while the right was taken
            // once for the whole series.
            OperationResult<TrainedAdapterArtifact>? supervisedStepPermitRefusal =
                null;
            try
            {
                var preparationPermit = AcquireMutationPermit(
                    legalTeacherAdmissionLease);
                if (!preparationPermit.IsSuccess
                    || preparationPermit.Value is null)
                {
                    return preparationPermit.MapError<TrainedAdapterArtifact>();
                }

                using (preparationPermit.Value)
                {
                    trainingCancellationToken.ThrowIfCancellationRequested();
                    var adapters = LoraApplicator.Apply(
                        session.Model,
                        _loraConfig);
                    if (parentAdapterCheckpoint is not null)
                    {
                        try
                        {
                            using var parentStream = parentAdapterCheckpoint.OpenRead();
                            session.Model.LoadAdapterCheckpoint(parentStream);
                        }
                        catch (Exception exception)
                            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
                        {
                            return OperationResult<TrainedAdapterArtifact>.Fail(
                                "The parent adapter checkpoint is invalid.",
                                "ADAPTER_CHECKPOINT_INVALID");
                        }
                    }
                    trainingCancellationToken.ThrowIfCancellationRequested();

                    var baseParameters = session.Model.BaseParameters;
                    adapterParameters = adapters
                        .SelectMany(adapter => adapter.AdapterParameters)
                        .Select(entry => entry.Parameter)
                        .Distinct<Parameter>(ReferenceEqualityComparer.Instance)
                        .ToArray();

                    if (adapterParameters.Count == 0)
                    {
                        return OperationResult<TrainedAdapterArtifact>.Fail(
                            "LoRA application produced no adapter parameters.",
                            "NO_ADAPTER_UPDATE");
                    }

                    baseSnapshot = SnapshotBits(baseParameters);
                    adapterSnapshot = SnapshotBits(adapterParameters);

                    if (legalTeacherAdmissionLease is not null)
                    {
                        var reference = CreateDpoReferenceSnapshot(
                            session.Model,
                            _loraConfig);
                        if (!reference.IsSuccess || reference.Value is null)
                            return reference.MapError<TrainedAdapterArtifact>();
                        dpoReference = reference.Value;
                    }
                }

                if (legalTeacherAdmissionLease is not null)
                {
                    string dpoCheckpointDirectory;
                    var checkpointDirectoryPermit = AcquireMutationPermit(
                        legalTeacherAdmissionLease);
                    if (!checkpointDirectoryPermit.IsSuccess
                        || checkpointDirectoryPermit.Value is null)
                    {
                        return checkpointDirectoryPermit
                            .MapError<TrainedAdapterArtifact>();
                    }
                    try
                    {
                        using (checkpointDirectoryPermit.Value)
                        {
                            dpoCheckpointDirectory = BuildDpoCheckpointDirectory(
                                _adapterDir,
                                domain);
                        }
                    }
                    catch (Exception exception)
                        when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
                    {
                        return OperationResult<TrainedAdapterArtifact>.Fail(
                            "The DPO checkpoint path is invalid.",
                            "DPO_EXECUTION_ARTIFACT_INCOMPLETE");
                    }

                    OperationResult<DpoTrainingExecutionArtifact> dpoResult;
                    try
                    {
                        dpoResult = await _dpoTrainingExecutor!.ExecuteAsync(
                            new DpoTrainingExecutionRequest(
                                domain,
                                dpoSnapshot,
                                session.Model,
                                dpoReference!.Model,
                                session.Tokenizer,
                                _loraConfig,
                                dpoCheckpointDirectory,
                                legalTeacherAdmissionLease,
                                _dpoMaxStepCount),
                            trainingCancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception exception)
                        when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
                    {
                        if (!DpoReferenceIsUnchanged(dpoReference!))
                        {
                            return OperationResult<TrainedAdapterArtifact>.Fail(
                                "The frozen DPO reference model changed during execution.",
                                "DPO_REFERENCE_MODEL_MUTATION_DETECTED");
                        }
                        return OperationResult<TrainedAdapterArtifact>.Fail(
                            "DPO execution failed.",
                            "DPO_EXECUTION_FAILED");
                    }

                    if (!DpoReferenceIsUnchanged(dpoReference!))
                    {
                        return OperationResult<TrainedAdapterArtifact>.Fail(
                            "The frozen DPO reference model changed during execution.",
                            "DPO_REFERENCE_MODEL_MUTATION_DETECTED");
                    }

                    var postDpoPermit = AcquireMutationPermit(
                        legalTeacherAdmissionLease);
                    if (!postDpoPermit.IsSuccess
                        || postDpoPermit.Value is null)
                    {
                        return postDpoPermit.MapError<TrainedAdapterArtifact>();
                    }

                    using (postDpoPermit.Value)
                    {
                        if (!dpoResult.IsSuccess || dpoResult.Value is null)
                            return dpoResult.MapError<TrainedAdapterArtifact>();
                        trainingCancellationToken.ThrowIfCancellationRequested();
                        if (!IsCompleteDpoArtifact(
                                dpoResult.Value,
                                dpoSnapshot.Count,
                                legalTeacherAdmissionLease.Admission.PolicyIdentityRef,
                                _dpoMaxStepCount,
                                dpoCheckpointDirectory))
                        {
                            return OperationResult<TrainedAdapterArtifact>.Fail(
                                "DPO execution did not publish a complete durable artifact.",
                                "DPO_EXECUTION_ARTIFACT_INCOMPLETE");
                        }
                    }
                }

                // Port of FIX-LFT, the card
                // docs/plans/replanning-possible-diffs/fixes-based-on-experiments/55-frozen-linear-transpose-cache.md:
                // the ordinary training loop no longer spins single steps per lesson, but
                // gives the whole series of lessons to the accepted owner of the series. The meaning for
                // the product is one: ONE freeze region covers all the lessons of the series,
                // so the transposed immutable base is materialized one
                // time per series, and not anew for every lesson.
                //
                // A deliberately named NARROWING of the former behaviour: the permit to
                // change the model is now taken ONCE per series, and not for
                // every lesson. The reason is exactly architectural: one freeze region
                // covers the series, so the caller holds exclusive
                // ownership of the model for the whole series, and there is nothing to grant a permit per lesson
                // for inside that ownership. For one lesson the number of permits
                // has not changed. For a caller that needs the former step-by-step
                // grant of the permit, the former single paths of the step remain: they are not
                // touched by a single line.
                //
                // The selected mode of the objective is converted into the mode carrier of the step by an explicit
                // mapping by the names of the values; an unknown value gets
                // a loud rejection instead of a silent fallback to training over all targets.
                var stepTargetMode = SupervisedTargetModeSeam.ToStepTargetMode(
                    supervisedTargetMode);

                // The material of the series is fixed ONCE, here, at the boundary of
                // preparation: every step gets ITS OWN copies of the signs of the lesson and of its
                // mask. The copy is needed not for the sake of checking the shape, but for the sake of the immutability
                // of the selected targets: the check of the length, of being binary and of being non-zero
                // equally passes both [0,0,1] and [1,0,0], that is a penalty of different
                // positions. The signs come from the parser of signs, the mask — from
                // the owner of the format of the training row; the snapshot at this boundary
                // detaches the series from any external owner of their collections.
                // There is no copying on every model pass here: exactly one
                // snapshot per lesson before the start of the series.
                var series = new TrainingLoop.SupervisedTokenStep[examples.Count];
                for (var index = 0; index < examples.Count; index++)
                {
                    // The signs of the lesson and its weight — the same values that went by the former
                    // single call, only as their own copy of the signs.
                    var step = new TrainingLoop.SupervisedTokenStep(
                        tokenSequences[index].ToArray(),
                        checked((float)examples[index].Weight))
                    {
                        // The selected mode reaches EVERY step of the series.
                        TargetMode = stepTargetMode,
                    };
                    if (responseTargetMasks is not null)
                    {
                        // The mask of the assigned mode — also as its own copy, one
                        // per lesson: the mask of this lesson, and not of the set.
                        step = step with
                        {
                            ResponseTargetMask =
                                responseTargetMasks[index].ToArray(),
                        };
                    }

                    series[index] = step;
                }

                // The boundary of cancellation BEFORE the series — by the same means as before.
                trainingCancellationToken.ThrowIfCancellationRequested();
                // The losses of the series are deliberately not read here: the ready single
                // steps reject by a throw even before a number is returned, while the seam
                // of execution holds the same rejection for an executor that
                // would return a non-finite number itself. An own check of
                // finiteness over the returned array would be an
                // unreachable branch here, and an unreachable branch in this project
                // counts as a defect.
                _ = _supervisedTrainingStepExecutor.ExecuteSeries(
                    session,
                    series,
                    adapterParameters,
                    trainingCancellationToken,
                    // The right to change the model is taken BEFORE EVERY lesson
                    // of the series and is released after the lesson: this is exactly what brought back
                    // the former boundary, lost by a common right for the whole series.
                    // The policy of the admission stays with the former owner of the admission —
                    // here there is only a call to its very own grant method, there is not a
                    // single line of a policy of its own.
                    () =>
                    {
                        var stepPermit = AcquireMutationPermit(
                            legalTeacherAdmissionLease);
                        if (stepPermit.IsSuccess && stepPermit.Value is not null)
                            return stepPermit.Value;

                        // The rejection is remembered as the ORIGINAL one, with its own code, and only
                        // after that is the series interrupted: the catch below will return
                        // exactly it, and not the common code of a training failure.
                        supervisedStepPermitRefusal =
                            stepPermit.MapError<TrainedAdapterArtifact>();
                        throw new SupervisedStepMutationPermitRefusedException();
                    });
                // The boundary of cancellation AFTER the series — by the same means as before.
                trainingCancellationToken.ThrowIfCancellationRequested();
            }
            catch (Exception exception)
                when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
            {
                // The rejection of the grant of the right to change the model reaches the caller
                // by its OWN original code, and not by the common code of a training failure: so it
                // was when the right was taken in a loop per lesson and the rejection was returned
                // straight out of the loop, and so it stays now.
                if (supervisedStepPermitRefusal is not null)
                    return supervisedStepPermitRefusal;

                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Supervised adapter training failed.",
                    "SUPERVISED_ADAPTER_TRAINING_FAILED");
            }

            if (!MatchesSnapshot(session.Model.BaseParameters, baseSnapshot))
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "A frozen base parameter changed during adapter training.",
                    "BASE_PARAMETER_MUTATION_DETECTED");
            }

            if (!AllFinite(adapterParameters))
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Adapter training produced a non-finite parameter.",
                    "SUPERVISED_ADAPTER_TRAINING_FAILED");
            }

            if (MatchesSnapshot(adapterParameters, adapterSnapshot))
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "Adapter parameters did not change during training.",
                    "NO_ADAPTER_UPDATE");
            }

            var finalAdapterPermit = AcquireMutationPermit(
                legalTeacherAdmissionLease);
            if (!finalAdapterPermit.IsSuccess
                || finalAdapterPermit.Value is null)
            {
                return finalAdapterPermit.MapError<TrainedAdapterArtifact>();
            }
            using var finalAdapterPermitScope = finalAdapterPermit.Value;

            string adapterPath;
            try
            {
                trainingCancellationToken.ThrowIfCancellationRequested();
                if (transactionCandidate is null)
                {
                    var fullDirectory = Path.TrimEndingDirectorySeparator(
                        Path.GetFullPath(_adapterDir));
                    Directory.CreateDirectory(fullDirectory);
                    adapterPath = Path.GetFullPath(
                        Path.Combine(fullDirectory, $"{domain}.lora"));
                    if (!StringComparer.OrdinalIgnoreCase.Equals(
                            Path.GetDirectoryName(adapterPath),
                            fullDirectory))
                    {
                        return OperationResult<TrainedAdapterArtifact>.Fail(
                            "The adapter path is not contained by the adapter directory.",
                            "ADAPTER_CHECKPOINT_SAVE_FAILED");
                    }
                }
                else
                {
                    adapterPath = Path.GetFullPath(
                        transactionCandidate.StagingPath);
                }

                trainingCancellationToken.ThrowIfCancellationRequested();
                if (transactionCandidate is null)
                {
                    session.Model.SaveAdapterCheckpoint(adapterPath);
                    if (!File.Exists(adapterPath)
                        || new FileInfo(adapterPath).Length <= 0)
                    {
                        return OperationResult<TrainedAdapterArtifact>.Fail(
                            "The adapter checkpoint was not completed.",
                            "ADAPTER_CHECKPOINT_INCOMPLETE");
                    }
                }
                else
                {
                    // Within a transaction, the trained-weight candidate staging
                    // file belongs to the protected FileDpoPairStore.
                    // IncrementalTrainer passes only the model to
                    // CandidateReservation.SaveAdapterCheckpoint; file creation,
                    // owner-only access, verification that the open
                    // file handle points to the expected file, and
                    // forced flushing to disk remain with the lease granting permission
                    // to mutate this domain.
                    var savedCandidate =
                        transactionCandidate.SaveAdapterCheckpoint(session.Model);
                    if (!savedCandidate.IsSuccess)
                        return savedCandidate.MapError<TrainedAdapterArtifact>();
                }
            }
            catch (Exception exception)
                when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "The adapter checkpoint could not be saved.",
                    "ADAPTER_CHECKPOINT_SAVE_FAILED");
            }

            if (transaction is not null)
            {
                var completed = transaction.CompleteCandidate(domain);
                if (!completed.IsSuccess || completed.Value is null)
                    return completed.MapError<TrainedAdapterArtifact>();

                // WHY: the durable adapter candidate is the existing acceptance
                // boundary for transactional training. The repository-owned
                // full-model checkpoint is published only after that boundary
                // succeeds, so rejected/no-op/failing updates cannot create a
                // child checkpoint.
                var repositoryCheckpoint =
                    PublishRepositoryOwnedCheckpointAfterAcceptedUpdate(
                        session,
                        currentRepositoryOwnedDpoDatasetManifest,
                        completed.Value.Provenance.TrainingSources);
                if (!repositoryCheckpoint.IsSuccess)
                    return repositoryCheckpoint.MapError<TrainedAdapterArtifact>();

                return completed;
            }

            using var adapterStream = OpenAdapterRead(adapterPath);
            var adapterSha256 = await TrainingSourceProvenance
                .Sha256Async(adapterStream, trainingCancellationToken)
                .ConfigureAwait(false);
            adapterStream.Position = 0;
            LlmModel.ValidateAdapterCheckpointArtifact(adapterStream);
            var artifact = new TrainedAdapterArtifact(
                adapterPath,
                new ModelAdapterProvenance(
                    combinedManifest,
                    adapterSha256,
                    session.BaseCheckpointSha256,
                    session.TokenizerSha256,
                    session.ModelIdentity,
                    TrainingSourceProvenance.Identify(_loraConfig)));

            return OperationResult<TrainedAdapterArtifact>.Ok(
                artifact);
        }
        finally
        {
            if (gateAcquired)
                _trainingGate.Release();
        }
    }

    private static LoraConfig CreateDefaultConfig()
        => new()
        {
            Rank = 8,
            Alpha = 16f,
            Dropout = 0.05f,
            TargetModules = ["q_proj", "v_proj"],
        };

    private static OperationResult<IDisposable> AcquireMutationPermit(
        ServerOwnedLegalTrainingTeacherAdmissionLease? admissionLease)
        => admissionLease is null
            ? OperationResult<IDisposable>.Ok(NoopMutationPermit.Instance)
            : admissionLease.AcquireMutationPermit();

    private static bool RequiresRepositoryOwnedCheckpointPublication(
        IncrementalTrainingSession session)
        => session.CheckpointStart?.RepositoryStartRequest is not null;

    private OperationResult<bool>
        PublishRepositoryOwnedCheckpointFromExistingCandidate(
            IncrementalTrainingSession session,
            FileDpoPairStore.CandidateReservation transactionCandidate,
            RepositoryOwnedDpoDatasetManifestIdentity?
                currentDpoDatasetManifest,
            ServerOwnedLegalTrainingTeacherAdmissionLease? admissionLease)
    {
        // WHY: crash recovery must materialize the exact already accepted
        // adapter into the compatible session before the repository-owned
        // publisher serializes a missing full checkpoint.
        var existingArtifact = transactionCandidate.ExistingArtifact;
        if (existingArtifact is null)
            return OperationResult<bool>.Fail(
                "A repository-owned retry needs an existing durable adapter candidate before checkpoint publication.",
                RepositoryOwnedIncrementalTrainingCheckpointPublisher
                    .InvalidErrorCode);

        var mutationPermit = AcquireMutationPermit(admissionLease);
        if (!mutationPermit.IsSuccess || mutationPermit.Value is null)
            return mutationPermit.MapError<bool>();

        try
        {
            using (mutationPermit.Value)
            {
                // WHY: the full checkpoint format serializes attached LoRA
                // slots, so the retry first recreates the same topology and
                // then overwrites it from the validated durable candidate.
                _ = LoraApplicator.Apply(session.Model, _loraConfig);
                var loaded = transactionCandidate.LoadExistingAdapterCheckpoint(
                    session.Model);
                if (!loaded.IsSuccess)
                    return loaded.MapError<bool>();
            }
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return OperationResult<bool>.Fail(
                "The recovered adapter candidate could not be restored into the repository-owned training session.",
                RepositoryOwnedIncrementalTrainingCheckpointPublisher
                    .InvalidErrorCode);
        }

        return PublishRepositoryOwnedCheckpointAfterAcceptedUpdate(
            session,
            currentDpoDatasetManifest,
            existingArtifact.Provenance.TrainingSources);
    }

    private static OperationResult<bool>
        PublishRepositoryOwnedCheckpointAfterAcceptedUpdate(
            IncrementalTrainingSession session,
            RepositoryOwnedDpoDatasetManifestIdentity?
                currentDpoDatasetManifest,
            TrainingSourceManifest trainingSources)
    {
        if (!RequiresRepositoryOwnedCheckpointPublication(session))
        {
            // WHY: legacy retained-base sessions still have only the historical
            // adapter publication contract; the repository-owned child
            // checkpoint obligation begins when a typed repository-owned start
            // request is present, including the first authorized cold start.
            return OperationResult<bool>.Ok(true);
        }

        if (currentDpoDatasetManifest is null)
        {
            return CurrentRepositoryOwnedDpoDatasetFailure()
                .MapError<bool>();
        }

        var parentCheckpoint = session.ResumeParentCheckpoint;
        if (session.CheckpointStart?.Source
                == IncrementalTrainingCheckpointStartSource
                    .RepositoryOwnedModelCheckpoint
            && parentCheckpoint is null)
        {
            return OperationResult<bool>.Fail(
                "A repository-owned resumed training session is required before publishing the next checkpoint.",
                RepositoryOwnedIncrementalTrainingCheckpointPublisher.InvalidErrorCode);
        }

        var published =
            RepositoryOwnedIncrementalTrainingCheckpointPublisher.PublishNext(
                session,
                currentDpoDatasetManifest,
                DateTimeOffset.UtcNow,
                BuildRepositoryOwnedCheckpointProvenanceRefs(trainingSources));

        // WHY: once a session resumed from the repository-owned checkpoint
        // tree, adapter success without the sealed child full-model checkpoint
        // would be a false success. Publication errors therefore block the
        // training result instead of being logged and swallowed.
        if (!published.IsSuccess || published.Value is null)
        {
            return !published.IsSuccess
                ? published.MapError<bool>()
                : OperationResult<bool>.Fail(
                    "The repository-owned child checkpoint was not published.",
                    RepositoryOwnedIncrementalTrainingCheckpointPublisher
                        .InvalidErrorCode);
        }

        return OperationResult<bool>.Ok(true);
    }

    private static OperationResult<RepositoryOwnedDpoDatasetManifestIdentity>
        ResolveCurrentRepositoryOwnedDpoDatasetManifest(
            IncrementalTrainingSession session,
            IReadOnlyList<DpoPair> currentAcceptedDpoPairs)
    {
        var startRequest = session.CheckpointStart?.RepositoryStartRequest;
        var currentDpoDatasetManifest = startRequest?.CurrentDpoDatasetManifest;
        if (startRequest is null || currentDpoDatasetManifest is null)
            return CurrentRepositoryOwnedDpoDatasetFailure();

        var currentAddress = ResolveCurrentRepositoryOwnedDpoDatasetAddress(
            startRequest,
            currentDpoDatasetManifest);
        if (!currentAddress.IsSuccess || currentAddress.Value is null)
            return currentAddress.MapError<RepositoryOwnedDpoDatasetManifestIdentity>();

        if (!RepositoryOwnedDpoDatasetAddressMatchesStartRequest(
                startRequest,
                currentAddress.Value))
        {
            return CurrentRepositoryOwnedDpoDatasetMismatchFailure();
        }

        // WHY: public DPO store reads hide transaction-held rows, but the
        // accepted update that is currently being trained may still hold those
        // rows. The manifest-integrity opener reopens the canonical sealed
        // files and includes held rows, so provenance is bound to the exact
        // accepted in-memory DPO batch before any training or child publication.
        var reopened = RepositoryOwnedDpoDatasetManifestSealer
            .OpenSealedForManifestIntegrity(currentAddress.Value);
        if (!reopened.IsSuccess || reopened.Value is null)
            return reopened.MapError<RepositoryOwnedDpoDatasetManifestIdentity>();

        var reopenedManifest = reopened.Value.Manifest;
        var reopenedIdentity = new RepositoryOwnedDpoDatasetManifestIdentity(
            currentAddress.Value.ManifestRelativePath,
            reopenedManifest.ManifestSha256);
        if (reopenedIdentity != currentDpoDatasetManifest
            || !StringComparer.Ordinal.Equals(
                reopenedManifest.Domain,
                currentAddress.Value.DomainSlug)
            || !StringComparer.Ordinal.Equals(
                reopenedManifest.DesignPattern,
                currentAddress.Value.DesignPatternSlug)
            || !StringComparer.Ordinal.Equals(
                reopenedManifest.DatasetVersion,
                currentAddress.Value.DatasetVersion)
            || !DpoPairsMatchInOrder(
                reopened.Value.Pairs,
                currentAcceptedDpoPairs))
        {
            return CurrentRepositoryOwnedDpoDatasetMismatchFailure();
        }

        return OperationResult<RepositoryOwnedDpoDatasetManifestIdentity>.Ok(
            reopenedIdentity);
    }

    private static OperationResult<RepositoryOwnedDpoDatasetAddress>
        ResolveCurrentRepositoryOwnedDpoDatasetAddress(
            RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest,
            RepositoryOwnedDpoDatasetManifestIdentity currentDpoDatasetManifest)
    {
        try
        {
            var dpoRoot = RepositoryOwnedTrainingArtifactLayout
                .ResolveDpoArtifactRoot(startRequest.RepositoryRoot);
            if (!dpoRoot.IsSuccess || dpoRoot.Value is null)
                return dpoRoot.MapError<RepositoryOwnedDpoDatasetAddress>();

            var manifestPath = Path.GetFullPath(Path.Combine(
                startRequest.RepositoryRoot,
                currentDpoDatasetManifest.RepositoryRelativeManifestPath));
            var datasetRoot = Path.GetDirectoryName(manifestPath);
            if (string.IsNullOrWhiteSpace(datasetRoot))
                return CurrentRepositoryOwnedDpoDatasetAddressFailure();

            var pairStoreRoot = Path.Combine(
                datasetRoot,
                RepositoryOwnedTrainingArtifactLayout.PairStoreDirectoryName);
            var address = RepositoryOwnedTrainingArtifactLayout
                .ResolveDpoDatasetAddressFromPairStoreRoot(
                    dpoRoot.Value,
                    pairStoreRoot);
            if (!address.IsSuccess || address.Value is null)
                return address.MapError<RepositoryOwnedDpoDatasetAddress>();

            return StringComparer.Ordinal.Equals(
                    address.Value.ManifestRelativePath,
                    currentDpoDatasetManifest.RepositoryRelativeManifestPath)
                ? OperationResult<RepositoryOwnedDpoDatasetAddress>.Ok(
                    address.Value)
                : CurrentRepositoryOwnedDpoDatasetAddressFailure();
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return OperationResult<RepositoryOwnedDpoDatasetAddress>.Fail(
                "The sealed repository-owned DPO dataset identity for the current update could not be reopened.",
                RepositoryOwnedDpoDatasetManifestSealer.UnavailableErrorCode);
        }
    }

    private static bool RepositoryOwnedDpoDatasetAddressMatchesStartRequest(
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest,
        RepositoryOwnedDpoDatasetAddress currentAddress)
        => PathsEqual(startRequest.RepositoryRoot, currentAddress.RepositoryRoot)
           && StringComparer.Ordinal.Equals(
               startRequest.DomainSlug,
               currentAddress.DomainSlug)
           && StringComparer.Ordinal.Equals(
               startRequest.DesignPatternSlug,
               currentAddress.DesignPatternSlug);

    private static bool DpoPairsMatchInOrder(
        IReadOnlyList<DpoPair>? sealedRows,
        IReadOnlyList<DpoPair>? currentRows)
    {
        if (sealedRows is null
            || currentRows is null
            || sealedRows.Count == 0
            || sealedRows.Count != currentRows.Count)
        {
            return false;
        }

        for (var index = 0; index < sealedRows.Count; index++)
        {
            if (!DpoPairRowsEqual(sealedRows[index], currentRows[index]))
                return false;
        }

        return true;
    }

    private static bool DpoPairRowsEqual(DpoPair left, DpoPair right)
        => left is not null
           && right is not null
           && StringComparer.Ordinal.Equals(left.Prompt, right.Prompt)
           && StringComparer.Ordinal.Equals(left.Chosen, right.Chosen)
           && StringComparer.Ordinal.Equals(left.Rejected, right.Rejected)
           && StringComparer.Ordinal.Equals(left.Domain, right.Domain)
           && left.CapturedAt.Equals(right.CapturedAt)
           && EqualityComparer<TrainingTeacherProvenance?>.Default.Equals(
               left.TeacherProvenance,
               right.TeacherProvenance)
           && EqualityComparer<TrainingDataGovernanceDecision?>.Default.Equals(
               left.GovernanceDecision,
               right.GovernanceDecision)
           && EqualityComparer<DpoPairSideAuthorship?>.Default.Equals(
               left.ChosenAuthorship,
               right.ChosenAuthorship)
           && EqualityComparer<DpoPairSideAuthorship?>.Default.Equals(
               left.RejectedAuthorship,
               right.RejectedAuthorship);

    private static OperationResult<RepositoryOwnedDpoDatasetManifestIdentity>
        CurrentRepositoryOwnedDpoDatasetFailure()
        // WHY: a repository-owned child checkpoint is a full-model lineage
        // claim. It may name only the sealed DPO manifest supplied for the
        // current update; falling back to the parent checkpoint's dataset would
        // publish false provenance for the new model bytes.
        => OperationResult<RepositoryOwnedDpoDatasetManifestIdentity>.Fail(
            "The sealed repository-owned DPO dataset for the current update is required before publishing a child checkpoint.",
            RepositoryOwnedIncrementalTrainingCheckpointPublisher.InvalidErrorCode);

    private static OperationResult<RepositoryOwnedDpoDatasetManifestIdentity>
        CurrentRepositoryOwnedDpoDatasetMismatchFailure()
        // WHY: a child checkpoint manifest must not bind stale sealed DPO rows
        // to a different accepted update. Any domain/address/hash/pair mismatch
        // is therefore a training-blocking provenance failure, not a warning.
        => OperationResult<RepositoryOwnedDpoDatasetManifestIdentity>.Fail(
            "The sealed repository-owned DPO dataset for the current update does not match the accepted DPO pairs.",
            RepositoryOwnedIncrementalTrainingCheckpointPublisher.InvalidErrorCode);

    private static OperationResult<RepositoryOwnedDpoDatasetAddress>
        CurrentRepositoryOwnedDpoDatasetAddressFailure()
        => OperationResult<RepositoryOwnedDpoDatasetAddress>.Fail(
            "The sealed repository-owned DPO dataset identity for the current update is invalid.",
            RepositoryOwnedIncrementalTrainingCheckpointPublisher.InvalidErrorCode);

    private static IReadOnlyList<string> BuildRepositoryOwnedCheckpointProvenanceRefs(
        TrainingSourceManifest trainingSources)
        =>
        [
            "incremental-trainer-accepted-update",
            $"training-source-manifest-sha256:{trainingSources.Sha256}",
        ];

    private static bool LoraIdentityEquals(
        LoraConfigurationIdentity left,
        LoraConfigurationIdentity right)
        => left.Rank == right.Rank
           && left.Alpha.Equals(right.Alpha)
           && left.Scaling.Equals(right.Scaling)
           && left.Dropout.Equals(right.Dropout)
           && StringComparer.Ordinal.Equals(left.Sha256, right.Sha256)
           && left.OrderedTargetModules.SequenceEqual(
               right.OrderedTargetModules,
               StringComparer.Ordinal);

    private static OperationResult<TrainedAdapterArtifact>? ValidateRequest(
        string domain,
        IReadOnlyList<TrainingExample>? examples)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return OperationResult<TrainedAdapterArtifact>.Fail("Domain cannot be empty.", "EMPTY_DOMAIN");
        if (!IsSafeFileNameComponent(domain))
        {
            return OperationResult<TrainedAdapterArtifact>.Fail(
                "Domain must be a safe single filename component.",
                "INVALID_TRAINING_EXAMPLE");
        }

        if (examples is null || examples.Count == 0)
            return OperationResult<TrainedAdapterArtifact>.Fail("No training examples.", "EMPTY_EXAMPLES");

        foreach (var example in examples)
        {
            if (example is null
                || string.IsNullOrWhiteSpace(example.Prompt)
                || string.IsNullOrWhiteSpace(example.Response)
                || !StringComparer.Ordinal.Equals(example.Domain, domain)
                || !double.IsFinite(example.Weight)
                || example.Weight <= 0d
                || example.Weight > float.MaxValue)
            {
                return OperationResult<TrainedAdapterArtifact>.Fail(
                    "A training example is invalid.",
                    "INVALID_TRAINING_EXAMPLE");
            }
        }

        return null;
    }

    private static OperationResult<IReadOnlyList<TrainingExample>>
        CaptureTrainingExamples(
            IEnumerable<TrainingExample>? source)
    {
        if (source is null)
        {
            return OperationResult<IReadOnlyList<TrainingExample>>.Fail(
                "Training examples are required.",
                "EMPTY_EXAMPLES");
        }
        try
        {
            var snapshot = new List<TrainingExample>();
            using var enumerator = source.GetEnumerator();
            while (enumerator.MoveNext())
            {
                if (snapshot.Count == MaximumTransactionalTrainingExampleCount)
                {
                    return OperationResult<IReadOnlyList<TrainingExample>>.Fail(
                        "The supervised training batch exceeds the safe snapshot bound.",
                        "TRAINING_EXAMPLE_BATCH_LIMIT_EXCEEDED");
                }
                var value = enumerator.Current;
                snapshot.Add(value is null
                    ? null!
                    : new TrainingExample(
                        value.Prompt,
                        value.Response,
                        value.Domain,
                        value.Weight,
                        value.CapturedAt,
                        value.SourceId));
            }
            return OperationResult<IReadOnlyList<TrainingExample>>.Ok(
                Array.AsReadOnly(snapshot.ToArray()));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return OperationResult<IReadOnlyList<TrainingExample>>.Fail(
                "Training examples could not be snapshotted safely.",
                "TRAINING_EXAMPLE_ENUMERATION_FAILED");
        }
    }

    private static string BuildDpoCheckpointDirectory(
        string adapterDirectory,
        string domain)
    {
        var fullAdapterDirectory = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(adapterDirectory));
        Directory.CreateDirectory(fullAdapterDirectory);
        EnsureExistingDpoPathSegmentsAreNotReparsePoints(
            fullAdapterDirectory,
            fullAdapterDirectory);
        var domainDpoDirectory = Path.GetFullPath(Path.Combine(
            fullAdapterDirectory,
            $"{domain}.dpo"));
        if (!StringComparer.OrdinalIgnoreCase.Equals(
                Path.GetDirectoryName(domainDpoDirectory),
                fullAdapterDirectory))
        {
            throw new InvalidDataException("DPO_CHECKPOINT_PATH_INVALID");
        }
        EnsureExistingDpoPathSegmentsAreNotReparsePoints(
            fullAdapterDirectory,
            domainDpoDirectory);
        Directory.CreateDirectory(domainDpoDirectory);
        EnsureExistingDpoPathSegmentsAreNotReparsePoints(
            fullAdapterDirectory,
            domainDpoDirectory);

        var runDirectory = Path.GetFullPath(Path.Combine(
            domainDpoDirectory,
            $"run-{Guid.NewGuid():N}"));
        if (!StringComparer.OrdinalIgnoreCase.Equals(
                Path.GetDirectoryName(runDirectory),
                domainDpoDirectory))
        {
            throw new InvalidDataException("DPO_CHECKPOINT_PATH_INVALID");
        }
        EnsureExistingDpoPathSegmentsAreNotReparsePoints(
            fullAdapterDirectory,
            runDirectory);
        Directory.CreateDirectory(runDirectory);
        EnsureExistingDpoPathSegmentsAreNotReparsePoints(
            fullAdapterDirectory,
            runDirectory);

        return runDirectory;
    }

    private static void EnsureExistingDpoPathSegmentsAreNotReparsePoints(
        string fullAdapterDirectory,
        string fullPath)
    {
        var normalizedAdapterDirectory = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(fullAdapterDirectory));
        var current = Path.TrimEndingDirectorySeparator(Path.GetFullPath(fullPath));
        while (true)
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("DPO_CHECKPOINT_PATH_REPARSE_POINT");
            }
            catch (Exception exception)
                when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                // A missing suffix is allowed; every existing segment is rechecked after creation.
            }

            if (PathsEqual(current, normalizedAdapterDirectory))
                return;

            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrWhiteSpace(parent)
                || PathsEqual(parent, current))
            {
                throw new InvalidDataException("DPO_CHECKPOINT_PATH_INVALID");
            }

            current = Path.TrimEndingDirectorySeparator(parent);
        }
    }

    private static bool PathsEqual(string first, string second)
        => string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
            OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal);

    private static bool IsCompleteDpoArtifact(
        DpoTrainingExecutionArtifact artifact,
        int expectedPairCount,
        string expectedPolicyIdentityRef,
        int maximumDpoStepCount,
        string expectedDirectory)
    {
        if (artifact.ProcessedPairCount != expectedPairCount
            || artifact.DpoStepCount < LogicalDpoTrainingUnit.MinimumSupportedMaxStepCount
            || artifact.DpoStepCount > maximumDpoStepCount
            || !StringComparer.Ordinal.Equals(
                artifact.LegalTeacherPolicyIdentityRef,
                expectedPolicyIdentityRef))
        {
            return false;
        }

        try
        {
            var expected = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(expectedDirectory));
            var policy = TrainingSourceProvenance.RequireCanonicalRegularFilePath(
                artifact.PolicyCheckpointPath);
            var metrics = TrainingSourceProvenance.RequireCanonicalRegularFilePath(
                artifact.MetricsPath);
            return new FileInfo(policy).Length > 0
                   && new FileInfo(metrics).Length > 0
                   && StringComparer.OrdinalIgnoreCase.Equals(
                       Path.GetDirectoryName(policy),
                       expected)
                   && StringComparer.OrdinalIgnoreCase.Equals(
                       Path.GetDirectoryName(metrics),
                       expected);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return false;
        }
    }

    private static FileStream OpenAdapterRead(string path)
    {
        const long maximumAdapterBytes = 2L * 1024 * 1024 * 1024;
        var stream = new FileStream(
            TrainingSourceProvenance.RequireCanonicalRegularFilePath(path),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.SequentialScan);
        if (stream.Length <= 0 || stream.Length > maximumAdapterBytes)
        {
            stream.Dispose();
            throw new InvalidDataException("ADAPTER_CHECKPOINT_SIZE_INVALID");
        }
        return stream;
    }

    private static bool IsSafeFileNameComponent(string value)
        => StringComparer.Ordinal.Equals(value, value.Trim())
           && value is not "." and not ".."
           && value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
           && !value.Contains(Path.DirectorySeparatorChar)
           && !value.Contains(Path.AltDirectorySeparatorChar)
           && !value.EndsWith(".", StringComparison.Ordinal)
           && !value.EndsWith(' ')
           && !IsWindowsDeviceName(value);

    private static bool IsWindowsDeviceName(string value)
    {
        var stem = value.Split('.', 2)[0];
        if (stem.Equals("CON", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("PRN", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("AUX", StringComparison.OrdinalIgnoreCase)
            || stem.Equals("NUL", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (stem.Length != 4)
            return false;

        return (stem.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
                || stem.StartsWith("LPT", StringComparison.OrdinalIgnoreCase))
               && stem[3] is >= '1' and <= '9';
    }

    private sealed class NoopMutationPermit : IDisposable
    {
        internal static readonly NoopMutationPermit Instance = new();

        public void Dispose()
        {
        }
    }

    // The interruption of a series of lessons by a rejection of the grant of the right to change the model.
    //
    // Why a type of its own. The rejection is born inside the series, and the series can report trouble
    // only by a throw; at the same time the original code of the rejection itself travels not in the exception, but in
    // the memory of the outer method, because the catch of non-fatal training rejections
    // turns any throw into the common code of a failure. A type of its own is needed so that this
    // throw cannot be confused either with a rejection of the training step itself, or with a foreign
    // crash: the reading code sees by the name that the series was interrupted exactly by the absence
    // of the right to change the model.
    //
    // The type is inherited from an ordinary exception and is therefore considered NON-FATAL by
    // the classifier of rejections, that is, it falls into the same catch as the former
    // training rejections. Cancellation is fatal and passes outwards uncaught — this
    // separation does not change.
    private sealed class SupervisedStepMutationPermitRefusedException : Exception
    {
        internal SupervisedStepMutationPermitRefusedException()
            : base(
                "Право на изменение модели перед уроком серии не выдано, "
                + "поэтому серия прервана.")
        {
        }
    }

    private static Dictionary<Parameter, int[]> SnapshotBits(
        IEnumerable<Parameter> parameters)
    {
        var snapshot = new Dictionary<Parameter, int[]>(
            ReferenceEqualityComparer.Instance);
        foreach (var parameter in parameters)
        {
            snapshot.Add(
                parameter,
                parameter.Value.Data
                    .Select(BitConverter.SingleToInt32Bits)
                    .ToArray());
        }

        return snapshot;
    }

    // The mask of the answer targets of one lesson: a one at every answer position,
    // a zero at every position of the task. The boundary of the answer is found by its existing
    // owner — the parsing of the training sequence — so a second implementation
    // of the separator is not here: this file only converts the numbers named by the owner
    // into that form of mask which the ready masked step requires.
    private static OperationResult<IReadOnlyList<float>> BuildResponseTargetMask(
        IncrementalTrainingSession session,
        TrainingExample example,
        IReadOnlyList<int> tokenIds)
    {
        // The owner of the format itself encodes the row and itself names the numbers of the answer
        // targets among the shifted ones; its rejections become the rejections of this training.
        var responseSpan = SupervisedTextSequence.ResolveResponseSpan(
            session.Tokenizer,
            example.Prompt,
            example.Response);
        if (!responseSpan.IsSuccess || responseSpan.Value is null)
            return responseSpan.MapError<IReadOnlyList<float>>();

        // The parsed row must be that very row which is being trained on, otherwise
        // the mask would describe a foreign sequence of signs.
        if (responseSpan.Value.FullSequenceIds.Count != tokenIds.Count)
        {
            return OperationResult<IReadOnlyList<float>>.Fail(
                "Разобранная учебная строка не совпала по длине с той, которой учат, поэтому ответные позиции назвать нельзя.",
                SupervisedTextSequence.BoundaryUnresolvedErrorCode);
        }

        // At least one answer position must be found: a mask of zeros alone
        // would ask for a step that penalizes nothing.
        if (responseSpan.Value.ResponseTargetCount <= 0)
        {
            return OperationResult<IReadOnlyList<float>>.Fail(
                "В учебной строке не нашлось ни одной ответной цели, поэтому обучение только по ответу невозможно.",
                SupervisedTextSequence.BoundaryUnresolvedErrorCode);
        }

        // The length of the mask is the number of shifted targets: the input at place i predicts the sign
        // at place i + 1, so there are exactly one fewer targets than there are signs in the row.
        var shiftedTargetCount = tokenIds.Count - 1;
        // All the positions start with a zero: the objective of the task costs the step nothing.
        var mask = new float[shiftedTargetCount];
        foreach (var responseTargetIndex
            in responseSpan.Value.ResponseTargetIndices)
        {
            // A number outside the length of the mask would mean an inconsistent parsing, and not
            // a position that can be rounded or discarded.
            if (responseTargetIndex < 0
                || responseTargetIndex >= shiftedTargetCount)
            {
                return OperationResult<IReadOnlyList<float>>.Fail(
                    "Номер ответной цели вышел за число сдвинутых целей учебной строки.",
                    SupervisedTextSequence.BoundaryUnresolvedErrorCode);
            }

            // A one is put exactly at the answer position named by the owner.
            mask[responseTargetIndex] = 1f;
        }

        // The mask goes further for reading only: it must not be substituted after the checks.
        return OperationResult<IReadOnlyList<float>>.Ok(Array.AsReadOnly(mask));
    }

    // The training batch fingerprint, version one, now with the training
    // objective bound into it. The fingerprint is the key by which a lesson batch
    // is recognised as already accepted, so two batches that differ only in which
    // targets are penalised must not share one key: without the objective, a retry
    // in the response-only mode would be served the candidate accepted for the
    // all-targets mode and would perform no training at all. The default objective
    // appends nothing, so the fingerprint of every batch trained the old way is
    // unchanged byte for byte and every candidate already recorded under it still
    // matches.
    private static OperationResult<string> BuildTrainingExampleBatchSha256(
        IReadOnlyList<TrainingExample> examples,
        SupervisedTargetMode targetMode)
    {
        if (examples.Count is <= 0 or > MaximumTransactionalTrainingExampleCount)
        {
            return OperationResult<string>.Fail(
                "The exact supervised training batch exceeds the durable transaction bound.",
                "DPO_TRANSACTION_SUPERVISED_BATCH_LIMIT_EXCEEDED");
        }
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long utf8Bytes = 0;
            AppendInt32(hash, examples.Count);
            if (!AppendBoundedString(
                    hash,
                    "xiigen.dpo-supervised-example-batch.v1",
                    ref utf8Bytes))
            {
                return InvalidTransactionalExampleBatch();
            }
            // The objective marker stands next to the version name, because it is
            // part of the same identity: what the batch is, and what was trained on it.
            if (!AppendSupervisedTargetMode(hash, targetMode, ref utf8Bytes))
            {
                return InvalidTransactionalExampleBatch();
            }
            foreach (var example in examples)
            {
                if (example is null
                    || !AppendBoundedString(
                        hash,
                        example.Prompt,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        example.Response,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        example.Domain,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        example.SourceId,
                        ref utf8Bytes))
                {
                    return InvalidTransactionalExampleBatch();
                }
                AppendInt64(
                    hash,
                    BitConverter.DoubleToInt64Bits(example.Weight));
                AppendInt64(hash, example.CapturedAt.Ticks);
                AppendInt64(hash, example.CapturedAt.Offset.Ticks);
            }
            return OperationResult<string>.Ok(
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return InvalidTransactionalExampleBatch();
        }
    }

    // The corrected training batch fingerprint, version two. It binds the
    // same lesson fields as version one, plus the pre-replacement batch fingerprint and
    // ordered replacement records, so a corrected batch cannot be mistaken for
    // an uncorrected one, while a retry with the same data yields the same
    // value and maps to the same recorded candidate.
    // It binds the training objective for the same reason version one does: a
    // corrected batch is a lesson batch too, and the objective it was trained
    // with is part of which accepted lesson it is. The default objective appends
    // nothing here either, so every corrected batch recorded the old way keeps
    // its exact fingerprint.
    private static OperationResult<string>
        BuildCorrectedTrainingExampleBatchSha256(
            IReadOnlyList<TrainingExample> examples,
            ProjectedSupervisedBatch correction,
            SupervisedTargetMode targetMode)
    {
        // The batch bounds are the same as for fingerprint version one.
        if (examples.Count is <= 0 or > MaximumTransactionalTrainingExampleCount)
        {
            return OperationResult<string>.Fail(
                "The exact supervised training batch exceeds the durable transaction bound.",
                "DPO_TRANSACTION_SUPERVISED_BATCH_LIMIT_EXCEEDED");
        }
        try
        {
            // Compute the fingerprint incrementally under the same rules as the first version.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            // The total text byte count enforces the same size boundary.
            long utf8Bytes = 0;
            // The lesson count distinguishes a short batch from the beginning of a longer one.
            AppendInt32(hash, examples.Count);
            // The second-version name separates the corrected batch from the original.
            if (!AppendBoundedString(
                    hash,
                    "xiigen.dpo-supervised-example-batch.v2",
                    ref utf8Bytes))
            {
                return InvalidTransactionalExampleBatch();
            }
            // The objective marker stands in the same place as in version one, so
            // both fingerprints answer the question "what was trained" identically.
            if (!AppendSupervisedTargetMode(hash, targetMode, ref utf8Bytes))
            {
                return InvalidTransactionalExampleBatch();
            }
            foreach (var example in examples)
            {
                // Append lesson fields in the same order as in version one.
                if (example is null
                    || !AppendBoundedString(
                        hash,
                        example.Prompt,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        example.Response,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        example.Domain,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        example.SourceId,
                        ref utf8Bytes))
                {
                    return InvalidTransactionalExampleBatch();
                }
                // The lesson weight.
                AppendInt64(
                    hash,
                    BitConverter.DoubleToInt64Bits(example.Weight));
                // The lesson capture time and its offset from UTC.
                AppendInt64(hash, example.CapturedAt.Ticks);
                AppendInt64(hash, example.CapturedAt.Offset.Ticks);
            }

            // The pre-replacement batch fingerprint: recovery uses it to verify that
            // the correction was applied to the same original lesson batch.
            if (!AppendBoundedString(
                    hash,
                    correction.OriginalBatchSha256,
                    ref utf8Bytes))
            {
                return InvalidTransactionalExampleBatch();
            }
            // The replacement count distinguishes one record from the beginning of several.
            AppendInt32(hash, correction.Corrections.Count);
            foreach (var binding in correction.Corrections)
            {
                // The replaced lesson's position in the original order.
                AppendInt32(hash, binding.ExampleOrdinal);
                // Both source identities, the pair ID, the pair-batch fingerprint, and
                // the fingerprints of the old and new answer texts.
                if (!AppendBoundedString(
                        hash,
                        binding.OriginalSourceId,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        binding.CorrectedSourceId,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        binding.TransactionPairId,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        binding.PairBatchSha256,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        binding.OriginalResponseSha256,
                        ref utf8Bytes)
                    || !AppendBoundedString(
                        hash,
                        binding.CorrectedResponseSha256,
                        ref utf8Bytes))
                {
                    return InvalidTransactionalExampleBatch();
                }
            }

            // Convert the fingerprint to lowercase hexadecimal characters.
            return OperationResult<string>.Ok(
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return InvalidTransactionalExampleBatch();
        }
    }

    // Read admitted pair IDs from the durable transaction and compare them with
    // the admitted batch in original order. Selection "by time" or "by the order
    // of an arbitrary collection" is forbidden, so any mismatch in pair count,
    // order, or content means refusal, not a guess.
    private static OperationResult<IReadOnlyList<DpoSupervisedCorrectionCandidatePair>>
        IdentifyAdmittedTransactionPairs(
            string domain,
            IReadOnlyList<DpoPair> admittedPairs,
            FileDpoPairStore.TransactionHandle transaction)
    {
        // The transaction snapshot is the sole source of pair IDs.
        var snapshot = transaction.Read();
        if (!snapshot.IsSuccess || snapshot.Value is null)
        {
            return snapshot
                .MapError<IReadOnlyList<DpoSupervisedCorrectionCandidatePair>>();
        }

        // Take only pairs from this domain, strictly in original order.
        var domainRows = snapshot.Value.Pairs
            .Where(row => row.Pair is not null
                          && StringComparer.Ordinal.Equals(
                              row.Pair.Domain,
                              domain))
            .ToArray();
        // The domain pair count must match the admitted pair count.
        if (domainRows.Length != admittedPairs.Count)
            return AdmittedTransactionPairMismatch();

        // Assemble the result position by position.
        var identified =
            new List<DpoSupervisedCorrectionCandidatePair>(domainRows.Length);
        for (var index = 0; index < domainRows.Length; index++)
        {
            // The pair ID must be nonempty: without it, provenance is empty.
            if (string.IsNullOrWhiteSpace(domainRows[index].PairId))
                return AdmittedTransactionPairMismatch();
            // The recorded pair content must exactly match the admitted pair.
            if (!DpoPairRowsEqual(domainRows[index].Pair, admittedPairs[index]))
                return AdmittedTransactionPairMismatch();
            // The pair enters the projection together with its ID.
            identified.Add(new DpoSupervisedCorrectionCandidatePair(
                domainRows[index].PairId,
                domainRows[index].Pair));
        }

        // Expose the list as read-only: it cannot be substituted later.
        return OperationResult<IReadOnlyList<DpoSupervisedCorrectionCandidatePair>>
            .Ok(Array.AsReadOnly(identified.ToArray()));
    }

    // Refusal when reconciling admitted pairs with the transaction record.
    private static OperationResult<IReadOnlyList<DpoSupervisedCorrectionCandidatePair>>
        AdmittedTransactionPairMismatch()
        => OperationResult<IReadOnlyList<DpoSupervisedCorrectionCandidatePair>>
            .Fail(
                "Допущенные пары предпочтений не совпадают с записью долговечной транзакции в исходном порядке.",
                DpoSupervisedCorrectionProjection.PairIdentityRequiredErrorCode);

    // The objective marker of the response-only mode. It is a version name of its
    // own, so the response-only identity can be revised later without touching the
    // identity of a batch trained on every target.
    private const string ResponseTargetsBatchObjectiveName =
        "xiigen.dpo-supervised-example-batch.objective.response-targets.v1";

    // Binds the training objective into a lesson-batch fingerprint.
    //
    // The whole compatibility argument of this change lives in this one method.
    // The default objective — penalise every shifted target — appends NOTHING: not
    // a marker, not a number, not a zero byte. The data fed to the hash is then
    // literally the same sequence of bytes as before the objective existed here, so
    // a batch trained the old way keeps the exact fingerprint it had, and the
    // durable candidate recorded under that fingerprint still matches it. Appending
    // "the default too, just for symmetry" is the one thing this method must never
    // do: it would change the fingerprint of every batch ever accepted.
    // Only the response-only objective appends its own version name, which is what
    // gives that objective a separate identity: the same lessons presented with a
    // different objective now hash differently and cannot be mistaken for a lesson
    // batch that was already accepted.
    private static bool AppendSupervisedTargetMode(
        IncrementalHash hash,
        SupervisedTargetMode targetMode,
        ref long aggregateUtf8Bytes)
        => targetMode switch
        {
            // The default objective: nothing is appended, so nothing changes.
            SupervisedTargetMode.AllTargets => true,
            // The response-only objective: its own version name enters the hash.
            SupervisedTargetMode.ResponseTargets => AppendBoundedString(
                hash,
                ResponseTargetsBatchObjectiveName,
                ref aggregateUtf8Bytes),
            // An objective this method does not name must never silently borrow the
            // default identity, so an unknown value refuses the fingerprint instead.
            _ => false,
        };

    private static bool AppendBoundedString(
        IncrementalHash hash,
        string? value,
        ref long aggregateUtf8Bytes)
    {
        if (value is null)
        {
            AppendInt32(hash, -1);
            return true;
        }
        var length = Encoding.UTF8.GetByteCount(value);
        if (length > MaximumTransactionalTrainingExampleUtf8Bytes
            - aggregateUtf8Bytes)
        {
            return false;
        }
        aggregateUtf8Bytes += length;
        var bytes = Encoding.UTF8.GetBytes(value);
        AppendInt32(hash, bytes.Length);
        hash.AppendData(bytes);
        return true;
    }

    private static void AppendInt32(IncrementalHash hash, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    private static void AppendInt64(IncrementalHash hash, long value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    private static OperationResult<string> InvalidTransactionalExampleBatch()
        => OperationResult<string>.Fail(
            "The exact supervised training batch cannot be bound to the durable DPO transaction.",
            "DPO_TRANSACTION_SUPERVISED_BATCH_INVALID");

    private static OperationResult<DpoReferenceSnapshot>
        CreateDpoReferenceSnapshot(
            LlmModel policy,
            LoraConfig loraConfig)
    {
        try
        {
            var reference = new LlmModel(policy.Config);
            _ = LoraApplicator.Apply(reference, loraConfig);
            var policyEntries = policy.GetCheckpointParameterEntries();
            var referenceEntries = reference.GetCheckpointParameterEntries();
            if (policyEntries.Count != referenceEntries.Count)
                return InvalidDpoReference();

            for (var index = 0; index < policyEntries.Count; index++)
            {
                var source = policyEntries[index];
                var destination = referenceEntries[index];
                if (ReferenceEquals(source.Parameter, destination.Parameter)
                    || ReferenceEquals(
                        source.Parameter.Value,
                        destination.Parameter.Value)
                    || ReferenceEquals(
                        source.Parameter.Value.Data,
                        destination.Parameter.Value.Data)
                    || !StringComparer.Ordinal.Equals(source.Key, destination.Key)
                    || !source.Parameter.Value.Shape.Dimensions.SequenceEqual(
                        destination.Parameter.Value.Shape.Dimensions)
                    || source.Parameter.Value.Data.Length
                        != destination.Parameter.Value.Data.Length)
                {
                    return InvalidDpoReference();
                }

                source.Parameter.Value.Data.CopyTo(
                    destination.Parameter.Value.Data,
                    0);
                destination.Parameter.Value.RequiresGrad = false;
                for (var valueIndex = 0;
                     valueIndex < source.Parameter.Value.Data.Length;
                     valueIndex++)
                {
                    if (BitConverter.SingleToInt32Bits(
                            source.Parameter.Value.Data[valueIndex])
                        != BitConverter.SingleToInt32Bits(
                            destination.Parameter.Value.Data[valueIndex]))
                    {
                        return InvalidDpoReference();
                    }
                }
            }

            if (referenceEntries.Any(static entry =>
                    entry.Parameter.Value.RequiresGrad))
            {
                return InvalidDpoReference();
            }
            return OperationResult<DpoReferenceSnapshot>.Ok(
                new DpoReferenceSnapshot(
                    reference,
                    FingerprintNamedParameters(referenceEntries)));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return InvalidDpoReference();
        }
    }

    private static bool DpoReferenceIsUnchanged(
        DpoReferenceSnapshot reference)
    {
        try
        {
            var entries = reference.Model.GetCheckpointParameterEntries();
            return entries.All(static entry =>
                       !entry.Parameter.Value.RequiresGrad)
                   && StringComparer.Ordinal.Equals(
                       reference.ParameterFingerprint,
                       FingerprintNamedParameters(entries));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return false;
        }
    }

    private static string FingerprintNamedParameters(
        IReadOnlyList<LlmCheckpointParameterEntry> entries)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> integer = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(integer, entries.Count);
        hash.AppendData(integer);
        foreach (var entry in entries)
        {
            var key = Encoding.UTF8.GetBytes(entry.Key);
            BinaryPrimitives.WriteInt32LittleEndian(integer, key.Length);
            hash.AppendData(integer);
            hash.AppendData(key);
            var dimensions = entry.Parameter.Value.Shape.Dimensions;
            BinaryPrimitives.WriteInt32LittleEndian(integer, dimensions.Length);
            hash.AppendData(integer);
            foreach (var dimension in dimensions)
            {
                BinaryPrimitives.WriteInt32LittleEndian(integer, dimension);
                hash.AppendData(integer);
            }
            var data = entry.Parameter.Value.Data;
            BinaryPrimitives.WriteInt32LittleEndian(integer, data.Length);
            hash.AppendData(integer);
            foreach (var value in data)
            {
                BinaryPrimitives.WriteInt32LittleEndian(
                    integer,
                    BitConverter.SingleToInt32Bits(value));
                hash.AppendData(integer);
            }
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static OperationResult<DpoReferenceSnapshot> InvalidDpoReference()
        => OperationResult<DpoReferenceSnapshot>.Fail(
            "An exact independent frozen DPO reference model could not be created.",
            "DPO_REFERENCE_MODEL_REQUIRED");

    private sealed record DpoReferenceSnapshot(
        LlmModel Model,
        string ParameterFingerprint);

    private static bool MatchesSnapshot(
        IEnumerable<Parameter> parameters,
        IReadOnlyDictionary<Parameter, int[]> snapshot)
    {
        var current = parameters.ToArray();
        if (current.Length != snapshot.Count)
            return false;

        foreach (var parameter in current)
        {
            if (!snapshot.TryGetValue(parameter, out var expected)
                || expected.Length != parameter.Value.Data.Length)
            {
                return false;
            }

            for (var index = 0; index < expected.Length; index++)
            {
                if (BitConverter.SingleToInt32Bits(parameter.Value.Data[index])
                    != expected[index])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool AllFinite(IEnumerable<Parameter> parameters)
        => parameters.All(parameter => parameter.Value.Data.All(float.IsFinite));
}
