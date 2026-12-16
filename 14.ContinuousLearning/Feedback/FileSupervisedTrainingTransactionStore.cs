// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// One of the four parts owned by the leaf of a supervised-only training
/// transaction: the adapter snapshot, the optimizer state, the random number
/// generator state and the continuation description.
/// </summary>
/// <remarks>
/// The state naming layer knows only three parts: the continuation description,
/// the optimizer state and the generator state. The adapter snapshot is the
/// fourth part, owned by the transaction leaf itself, so its name is taken from
/// the same name layout as a separate constant and is not invented here.
/// </remarks>
public enum SupervisedTrainingTransactionPart
{
    /// <summary>The snapshot of the low-rank adapter: the candidate itself.</summary>
    AdapterSnapshot = 0,

    /// <summary>The carried-over optimizer state.</summary>
    OptimizerState = 1,

    /// <summary>The random number generator state.</summary>
    RandomState = 2,

    /// <summary>The continuation description that binds the other parts.</summary>
    ContinuationDescriptor = 3,
}

/// <summary>
/// The reservation state of the transaction leaf: the slot is reserved, or the
/// candidate is accepted as a whole. This owner has no third state: publishing a
/// checkpoint belongs to its own future owner and not to this leaf.
/// </summary>
public enum SupervisedTrainingTransactionState
{
    /// <summary>The slot of the child checkpoint is reserved by this leaf.</summary>
    Reserved = 0,

    /// <summary>The full set of four parts is accepted.</summary>
    CandidateAccepted = 1,
}

/// <summary>
/// The source of the fixed creation time of the reservation. Time is an external
/// dependency, so it enters through an interface, as it does for the neighbours of this folder.
/// </summary>
public interface ISupervisedTrainingTransactionClock
{
    /// <summary>Returns the current instant of universal time.</summary>
    OperationResult<DateTimeOffset> GetUtcNow();
}

/// <summary>
/// The ordinary system time source for the production path.
/// </summary>
public sealed class SystemSupervisedTrainingTransactionClock
    : ISupervisedTrainingTransactionClock
{
    /// <summary>Returns the system time brought to universal time.</summary>
    public OperationResult<DateTimeOffset> GetUtcNow()
        // The system clock always returns a usable instant; bringing it to
        // universal time makes the reservation record independent of the time zone.
        => OperationResult<DateTimeOffset>.Ok(DateTimeOffset.UtcNow);
}

/// <summary>
/// A request to open or create a leaf of a supervised-only training transaction:
/// the leaf address, the identity of the bound parent and that identity of the
/// material with which the accepted candidate must coincide.
/// </summary>
public sealed class SupervisedTrainingTransactionRequest
{
    /// <summary>Creates a request for a supervised training transaction leaf.</summary>
    public SupervisedTrainingTransactionRequest(
        string? repositoryRoot,
        string? domainSlug,
        string? designPatternSlug,
        string? modelIdSlug,
        string? modelVersion,
        string? transactionId,
        int parentCheckpointStep,
        string? parentManifestSha256,
        string? parentWeightsSha256,
        string? sealedDatasetManifestSha256,
        RepositoryOwnedSupervisedMaterialFraming materialFraming,
        SupervisedTargetMode targetMode,
        RepositoryOwnedSupervisedGrantRow? lessonIdentity = null,
        RepositoryOwnedSupervisedBatchIdentity? batchIdentity = null)
    {
        // The repository root inside which the model artifact root is searched for.
        RepositoryRoot = repositoryRoot;
        // The domain as a part of the leaf path.
        DomainSlug = domainSlug;
        // The design pattern as a part of the leaf path.
        DesignPatternSlug = designPatternSlug;
        // The model identity as a part of the leaf path.
        ModelIdSlug = modelIdSlug;
        // The model version as a part of the leaf path.
        ModelVersion = modelVersion;
        // The transaction identity: it is also the last part of the leaf path.
        TransactionId = transactionId;
        // The parent step in the scale of the checkpoint store.
        ParentCheckpointStep = parentCheckpointStep;
        // The hash of the parent manifest: it identifies exactly that branch.
        ParentManifestSha256 = parentManifestSha256;
        // The hash of the parent weights: the continuation description must coincide with it.
        ParentWeightsSha256 = parentWeightsSha256;
        // The hash of the sealed lesson set manifest of this continuation.
        SealedDatasetManifestSha256 = sealedDatasetManifestSha256;
        // The framing of the material by which the continuation description is read.
        MaterialFraming = materialFraming;
        // The training objective mode by which the continuation description is read.
        TargetMode = targetMode;
        LessonIdentity = lessonIdentity;
        BatchIdentity = batchIdentity;
    }

    /// <summary>The repository root.</summary>
    public string? RepositoryRoot { get; }

    /// <summary>The domain of the transaction.</summary>
    public string? DomainSlug { get; }

    /// <summary>The design pattern of the transaction.</summary>
    public string? DesignPatternSlug { get; }

    /// <summary>The model identity.</summary>
    public string? ModelIdSlug { get; }

    /// <summary>The model version.</summary>
    public string? ModelVersion { get; }

    /// <summary>The identity of the training transaction.</summary>
    public string? TransactionId { get; }

    /// <summary>The parent step in the scale of the checkpoint store.</summary>
    public int ParentCheckpointStep { get; }

    /// <summary>The hash of the parent manifest.</summary>
    public string? ParentManifestSha256 { get; }

    /// <summary>The hash of the parent weights.</summary>
    public string? ParentWeightsSha256 { get; }

    /// <summary>The hash of the sealed lesson set manifest.</summary>
    public string? SealedDatasetManifestSha256 { get; }

    /// <summary>The framing of the training material.</summary>
    public RepositoryOwnedSupervisedMaterialFraming MaterialFraming { get; }

    /// <summary>The training objective mode.</summary>
    public SupervisedTargetMode TargetMode { get; }

    /// <summary>The exact row, the source and the content of the selected lesson.</summary>
    public RepositoryOwnedSupervisedGrantRow? LessonIdentity { get; }
    public RepositoryOwnedSupervisedBatchIdentity? BatchIdentity { get; }

    /// <summary>
    /// The step of the child checkpoint: the parent step plus one. This is the scale
    /// of the checkpoint store and not the optimizer step.
    /// </summary>
    public int ChildCheckpointStep => ParentCheckpointStep + 1;
}

/// <summary>
/// The reservation manifest of the transaction leaf. It binds the transaction
/// identity, the identity and the hash of the bound parent, the step of the child
/// checkpoint, the fixed creation time and — after acceptance — the hash of the
/// accepted adapter snapshot. Reopening goes exactly by this record and not by a
/// single match of the path.
/// </summary>
public sealed class SupervisedTrainingTransactionReservation
{
    // The reservation manifest is assembled only by its own owner: when the leaf is
    // created and when an already written reservation is strictly read from disk.
    internal SupervisedTrainingTransactionReservation(
        string schemaVersion,
        string transactionId,
        string domainSlug,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion,
        int parentCheckpointStep,
        string parentManifestSha256,
        int childCheckpointStep,
        DateTimeOffset createdAt,
        SupervisedTrainingTransactionState state,
        string? acceptedAdapterSha256,
        long acceptedAdapterByteLength,
        RepositoryOwnedSupervisedGrantRow? lessonIdentity = null,
        RepositoryOwnedSupervisedBatchIdentity? batchIdentity = null)
    {
        // The version name of the reservation manifest: it separates it from the neighbouring documents of the path.
        SchemaVersion = schemaVersion;
        // The identity of the transaction that owns this leaf.
        TransactionId = transactionId;
        // The domain of the transaction as a verified part of the path.
        DomainSlug = domainSlug;
        // The design pattern as a verified part of the path.
        DesignPatternSlug = designPatternSlug;
        // The model identity as a verified part of the path.
        ModelIdSlug = modelIdSlug;
        // The model version as a verified part of the path.
        ModelVersion = modelVersion;
        // The step of the bound parent in the scale of the checkpoint store.
        ParentCheckpointStep = parentCheckpointStep;
        // The hash of the manifest of the bound parent.
        ParentManifestSha256 = parentManifestSha256;
        // The step of the child checkpoint: the parent step plus one.
        ChildCheckpointStep = childCheckpointStep;
        // The fixed creation time of the reservation: it does not change when the reservation advances.
        CreatedAt = createdAt;
        // The reservation state: the slot is reserved or the candidate is accepted.
        State = state;
        // The hash of the accepted adapter snapshot; before acceptance there is none.
        AcceptedAdapterSha256 = acceptedAdapterSha256;
        // The number of bytes of the accepted adapter snapshot; before acceptance this is zero.
        AcceptedAdapterByteLength = acceptedAdapterByteLength;
        LessonIdentity = lessonIdentity;
        BatchIdentity = batchIdentity;
    }

    /// <summary>The version name of the reservation manifest.</summary>
    public string SchemaVersion { get; }

    /// <summary>The identity of the training transaction.</summary>
    public string TransactionId { get; }

    /// <summary>The domain of the transaction.</summary>
    public string DomainSlug { get; }

    /// <summary>The design pattern of the transaction.</summary>
    public string DesignPatternSlug { get; }

    /// <summary>The model identity.</summary>
    public string ModelIdSlug { get; }

    /// <summary>The model version.</summary>
    public string ModelVersion { get; }

    /// <summary>The step of the bound parent.</summary>
    public int ParentCheckpointStep { get; }

    /// <summary>The hash of the manifest of the bound parent.</summary>
    public string ParentManifestSha256 { get; }

    /// <summary>The step of the child checkpoint.</summary>
    public int ChildCheckpointStep { get; }

    /// <summary>The fixed creation time of the reservation.</summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>The reservation state.</summary>
    public SupervisedTrainingTransactionState State { get; }

    /// <summary>
    /// The hash of the accepted adapter snapshot. There is none until the full set
    /// of four parts is accepted: before acceptance there is nothing to hash.
    /// </summary>
    public string? AcceptedAdapterSha256 { get; }

    /// <summary>The number of bytes of the accepted adapter snapshot.</summary>
    public long AcceptedAdapterByteLength { get; }

    /// <summary>The immutable binding of the reservation to the selected lesson; the old v1 has none.</summary>
    public RepositoryOwnedSupervisedGrantRow? LessonIdentity { get; }
    public RepositoryOwnedSupervisedBatchIdentity? BatchIdentity { get; }
}

/// <summary>
/// The binding of one part of the transaction leaf to its bytes: the file name
/// in its own branch, the hash of the bytes and the number of bytes.
/// </summary>
public sealed class SupervisedTrainingTransactionPartBinding
{
    // The binding is assembled only by the owner of the leaf, from the actual bytes of the part.
    internal SupervisedTrainingTransactionPartBinding(
        SupervisedTrainingTransactionPart part,
        string fileName,
        string sha256,
        long byteLength)
    {
        // Which part of the leaf exactly is bound.
        Part = part;
        // The file name of this part inside its own transaction branch.
        FileName = fileName;
        // The hash of the exact bytes of this part.
        Sha256 = sha256;
        // The number of the exact bytes of this part.
        ByteLength = byteLength;
    }

    /// <summary>The part of the transaction leaf.</summary>
    public SupervisedTrainingTransactionPart Part { get; }

    /// <summary>The file name of the part inside its own transaction branch.</summary>
    public string FileName { get; }

    /// <summary>The hash of the bytes of the part.</summary>
    public string Sha256 { get; }

    /// <summary>The number of bytes of the part.</summary>
    public long ByteLength { get; }
}

/// <summary>
/// The envelope of the accepted candidate of a supervised-only training
/// transaction. It binds the hash of the accepted adapter snapshot with the base
/// and the parent, with the manifest of the sealed lesson set and the cursor, with
/// the hashes, the lengths, the settings and the step of the optimizer and of the
/// random number generator, with the objective mode and the framing of the material.
/// </summary>
/// <remarks>
/// This is its own supervised training transaction and not the area of
/// preference training transactions: neither its schema nor its authority is
/// used or changed here.
/// </remarks>
public sealed class SupervisedTrainingCandidateEnvelope
{
    // The envelope is assembled only by the acceptance of a candidate, from bytes already re-read.
    internal SupervisedTrainingCandidateEnvelope(
        SupervisedTrainingTransactionReservation reservation,
        RepositoryOwnedSupervisedContinuationDescriptor continuation,
        SupervisedTrainingTransactionPartBinding adapterSnapshot,
        RepositoryOwnedSupervisedStateFileSet stateFiles,
        int verifiedPartCount)
    {
        // The reservation manifest by which the leaf was opened or created.
        Reservation = reservation;
        // The continuation description read from disk by the strict reader.
        Continuation = continuation;
        // The binding of the accepted adapter snapshot.
        AdapterSnapshot = adapterSnapshot;
        // The bindings of the three state parts named by the naming layer.
        StateFiles = stateFiles;
        // How many parts passed a full re-read with a match.
        VerifiedPartCount = verifiedPartCount;
    }

    /// <summary>The reservation manifest of this leaf.</summary>
    public SupervisedTrainingTransactionReservation Reservation { get; }

    /// <summary>The continuation description of the accepted candidate.</summary>
    public RepositoryOwnedSupervisedContinuationDescriptor Continuation { get; }

    /// <summary>The binding of the accepted adapter snapshot.</summary>
    public SupervisedTrainingTransactionPartBinding AdapterSnapshot { get; }

    /// <summary>The bindings of the three state parts.</summary>
    public RepositoryOwnedSupervisedStateFileSet StateFiles { get; }

    /// <summary>The number of verified parts of the full set.</summary>
    public int VerifiedPartCount { get; }
}

/// <summary>
/// An opened leaf of a supervised-only training transaction: its address, its
/// reservation manifest, the already written parts and — after acceptance — the envelope of the accepted candidate.
/// </summary>
public sealed class SupervisedTrainingTransactionLeaf
{
    // The already written parts of this leaf by their kind.
    private readonly Dictionary<
        SupervisedTrainingTransactionPart,
        SupervisedTrainingTransactionPartBinding> _parts = new();

    // A leaf is opened only by its own owner.
    internal SupervisedTrainingTransactionLeaf(
        RepositoryOwnedSupervisedTransactionLeafAddress address,
        SupervisedTrainingTransactionReservation reservation)
    {
        // The verified address of the transaction branch and of its four files.
        Address = address;
        // The reservation manifest of this leaf.
        Reservation = reservation;
    }

    /// <summary>The address of the transaction branch and of its files.</summary>
    public RepositoryOwnedSupervisedTransactionLeafAddress Address { get; }

    /// <summary>The reservation manifest of the leaf.</summary>
    public SupervisedTrainingTransactionReservation Reservation { get; internal set; }

    /// <summary>
    /// The envelope of the accepted candidate. There is none until the full set is accepted.
    /// </summary>
    public SupervisedTrainingCandidateEnvelope? AcceptedCandidate
    {
        get;
        internal set;
    }

    /// <summary>The candidate of this leaf is already accepted as a whole.</summary>
    public bool IsCandidateAccepted => AcceptedCandidate is not null;

    /// <summary>The bindings of the already written parts in the order of their kind.</summary>
    public IReadOnlyList<SupervisedTrainingTransactionPartBinding> PresentParts
        => _parts
            .OrderBy(pair => (int)pair.Key)
            .Select(pair => pair.Value)
            .ToArray();

    // Writes the binding of one part into the composition of the leaf.
    internal void SetPart(SupervisedTrainingTransactionPartBinding binding)
        => _parts[binding.Part] = binding;

    // Returns the binding of a part if it is already in the composition of the leaf.
    internal SupervisedTrainingTransactionPartBinding? FindPart(
        SupervisedTrainingTransactionPart part)
        => _parts.TryGetValue(part, out var binding) ? binding : null;
}

/// <summary>
/// The own owner of a supervised-only training transaction: the typed address of
/// the leaf, the atomic write of the four state parts, the acceptance of a
/// candidate and reopening by the reservation manifest.
/// </summary>
/// <remarks>
/// The write guarantees repeat the guarantees of the preference training
/// transaction store: creating only a new file, write-through, flushing the
/// buffers to disk, the hash over the same handle, bounded paths and writes, the
/// atomic rename of the staging file onto the permanent name and a full re-read
/// of the accepted set. It is exactly the guarantees that repeat: the schema and
/// the authority of preference training transactions are not used or changed here.
/// The canonical constraints on the parts of the path are taken from the existing
/// owners: the address of the branch and its four names are built by
/// <see cref="RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress"/>,
/// the bytes of the three state parts are bound and verified by that same naming
/// layer, the continuation description is strictly read by
/// <see cref="RepositoryOwnedSupervisedContinuationState.ReadStrict"/>, and
/// the safety of file operations belongs to the shared owner
/// <see cref="SecureLocalFileBoundary"/>. The byte limits are the same numbers as
/// those of the continuation description, and not a second pair of numbers.
/// The open boundary that exactly this owner closes: the condition "a part of the
/// path is occupied by a file instead of a directory" is checked by the existing
/// training artifact layout only for its own trees, and its check is closed. For
/// the tree of branches of supervised training transactions this condition is
/// checked here, by a separate named rejection code.
/// This owner does not perform training: it does not change trainable state, does
/// not call the model and does not measure quality. It stores and verifies bytes.
/// </remarks>
public sealed class FileSupervisedTrainingTransactionStore
{
    /// <summary>The version name of the reservation manifest of the transaction leaf.</summary>
    public const string ReservationSchemaVersionName =
        "xiigen.supervised-only-transaction-reservation.v1";

    private const string BoundReservationSchemaVersionName =
        "xiigen.supervised-only-transaction-reservation.v2";

    public const string LessonIdentityRequiredCode = "SFT_TX_LESSON_IDENTITY_REQUIRED";
    public const string LessonIdentityConflictCode = "SFT_TX_LESSON_IDENTITY_CONFLICT";

    /// <summary>A validated address has no reservation; no write was attempted.</summary>
    public const string ReservationNotFoundCode = "SFT_TX_RESERVATION_NOT_FOUND";
    private const string BatchReservationSchemaVersionName = "xiigen.supervised-training-transaction-reservation.v3";

    /// <summary>
    /// The name of the reservation manifest inside its own transaction branch. This
    /// is not a part of the state: the three state parts and the adapter snapshot are
    /// named by the naming layer, while this record belongs to the leaf itself and holds its reservation.
    /// </summary>
    public const string ReservationFileName = "reservation.json";

    /// <summary>The canonical name of the state "the slot is reserved".</summary>
    public const string ReservedStateName = "Reserved";

    /// <summary>The canonical name of the state "the candidate is accepted".</summary>
    public const string CandidateAcceptedStateName = "CandidateAccepted";

    /// <summary>The request for a transaction leaf is unfit.</summary>
    public const string RequestInvalidCode = "SFT_TX_REQUEST_INVALID";

    /// <summary>The part of the transaction leaf is not recognized.</summary>
    public const string PartInvalidCode = "SFT_TX_PART_INVALID";

    /// <summary>This platform does not support verifiable file boundaries.</summary>
    public const string PlatformUnsupportedCode = "SFT_TX_PLATFORM_UNSUPPORTED";

    /// <summary>A part of the leaf path is occupied by a file instead of a directory.</summary>
    public const string PathSegmentNotDirectoryCode =
        "SFT_TX_PATH_SEGMENT_NOT_DIRECTORY";

    /// <summary>The reservation manifest is unfit: parsing, fields or the version name.</summary>
    public const string ReservationInvalidCode = "SFT_TX_RESERVATION_INVALID";

    /// <summary>The bound parent moved relative to the reservation manifest.</summary>
    public const string ParentConflictCode = "SFT_TX_PARENT_CONFLICT";

    /// <summary>The slot of the child checkpoint is occupied by a foreign leaf.</summary>
    public const string ChildSlotTakenCode = "SFT_TX_CHILD_SLOT_TAKEN";

    /// <summary>The bytes of a leaf part are unfit: empty or beyond the limit of the part.</summary>
    public const string PartBytesInvalidCode = "SFT_TX_PART_BYTES_INVALID";

    /// <summary>The part is already written with other bytes: there is no overwrite.</summary>
    public const string PartAlreadyWrittenCode = "SFT_TX_PART_ALREADY_WRITTEN";

    /// <summary>The hash of the re-read adapter snapshot did not match.</summary>
    public const string AdapterHashMismatchCode = "SFT_TX_ADAPTER_HASH_MISMATCH";

    /// <summary>The number of bytes of the re-read adapter snapshot did not match.</summary>
    public const string AdapterByteLengthMismatchCode =
        "SFT_TX_ADAPTER_BYTE_LENGTH_MISMATCH";

    /// <summary>The set of parts is incomplete: acceptance is impossible.</summary>
    public const string CandidateIncompleteCode = "SFT_TX_CANDIDATE_INCOMPLETE";

    /// <summary>The candidate envelope does not bind to the presented identity.</summary>
    public const string CandidateBindingMismatchCode =
        "SFT_TX_CANDIDATE_BINDING_MISMATCH";

    /// <summary>The store is unavailable: a file operation failed.</summary>
    public const string StorageUnavailableCode = "SFT_TX_STORAGE_UNAVAILABLE";

    /// <summary>The write was not recognized as durable: path, handle or rename.</summary>
    public const string WriteNotDurableCode = "SFT_TX_WRITE_NOT_DURABLE";

    // The byte limit of the reservation manifest: it is of the same order as the
    // limit of the continuation description, and it is taken from it rather than introduced as a second pair of numbers.
    private const long MaximumReservationUtf8Bytes =
        RepositoryOwnedSupervisedContinuationState.MaximumDescriptorUtf8Bytes;

    // The nesting limit of the reservation manifest: there is nothing in it deeper than a flat object.
    private const int ReservationJsonMaxDepth = 12;

    // The field names of the reservation manifest in the canonical order of writing and reading.
    private const string SchemaVersionProperty = "schemaVersion";
    private const string TransactionIdProperty = "transactionId";
    private const string DomainProperty = "domain";
    private const string DesignPatternProperty = "designPattern";
    private const string ModelIdProperty = "modelId";
    private const string ModelVersionProperty = "modelVersion";
    private const string ParentCheckpointStepProperty = "parentCheckpointStep";
    private const string ParentManifestSha256Property = "parentManifestSha256";
    private const string ChildCheckpointStepProperty = "childCheckpointStep";
    private const string CreatedAtProperty = "createdAt";
    private const string StateProperty = "state";
    private const string LessonRowIdProperty = "lessonRowId";
    private const string LessonSourceIdProperty = "lessonSourceId";
    private const string LessonContentSha256Property = "lessonContentSha256";
    private const string AcceptedAdapterSha256Property = "acceptedAdapterSha256";
    private const string AcceptedAdapterByteLengthProperty =
        "acceptedAdapterByteLength";

    // Strict parsing of the reservation manifest: no comments, no trailing commas.
    private static readonly JsonDocumentOptions ReservationJsonDocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = ReservationJsonMaxDepth,
    };

    // The source of the fixed creation time of the reservation.
    private readonly ISupervisedTrainingTransactionClock _clock;

    /// <summary>
    /// Creates the owner of supervised-only training transactions with the named
    /// time source.
    /// </summary>
    public FileSupervisedTrainingTransactionStore(
        ISupervisedTrainingTransactionClock clock)
        // The time source is an external dependency, and it arrives as an interface.
        => _clock = clock ?? new SystemSupervisedTrainingTransactionClock();

    /// <summary>
    /// Opens a leaf of a supervised-only training transaction or creates a new one.
    /// A repeated call with the same transaction identity reopens that same
    /// verified leaf: it reads the reservation manifest, checks it against the
    /// presented parent and step, and reads and verifies the already accepted parts again.
    /// A conflict does not pick a new name, does not search for a free number and
    /// does not continue on a different parent.
    /// </summary>
    public OperationResult<SupervisedTrainingTransactionLeaf> OpenOrCreate(
        SupervisedTrainingTransactionRequest? request)
        => OpenCore(request, createIfMissing: true);

    /// <summary>Strictly reopens an existing transaction without reserving a new child slot.</summary>
    public OperationResult<SupervisedTrainingTransactionLeaf> ReadExisting(
        SupervisedTrainingTransactionRequest? request)
        => OpenCore(request, createIfMissing: false);

    // Both entry points share request, path, identity and accepted-part validation.
    private OperationResult<SupervisedTrainingTransactionLeaf> OpenCore(
        SupervisedTrainingTransactionRequest? request,
        bool createIfMissing)
    {
        // With no request there is nothing to open, and this is a request error.
        if (request is null)
            return InvalidRequest<SupervisedTrainingTransactionLeaf>();

        // The platform must support the check of an open handle: otherwise the write
        // guarantees are unreachable, and this is an honest rejection and not a silent path.
        if (!SecureLocalFileBoundary.IsSupportedPlatform())
        {
            return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                "Платформа не поддерживает проверяемые файловые границы сделки.",
                PlatformUnsupportedCode);
        }

        // The composition of the request is checked before any file operation.
        var requestProblem = ValidateRequest(request);
        if (requestProblem is not null)
            return requestProblem.MapError<SupervisedTrainingTransactionLeaf>();

        // The address of the transaction branch and of its four files is built by the
        // existing naming layer: it also checks the slugs, the model artifact root, the
        // crossing points and leaving the root, by reassembling the path.
        var address = RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(
            request.RepositoryRoot!,
            request.DomainSlug!,
            request.DesignPatternSlug!,
            request.ModelIdSlug!,
            request.ModelVersion!,
            request.TransactionId!);
        if (!address.IsSuccess || address.Value is null)
            return address.MapError<SupervisedTrainingTransactionLeaf>();

        // The verified address of this leaf.
        var leafAddress = address.Value;
        // The open boundary of this owner: every part of the path of the transaction
        // branch must be a directory and must never be a file. The existing layout
        // checks this only for its own trees, so a check of its own with its own
        // named rejection code stands here.
        var segmentProblem = EnsureNoPathSegmentIsFile(
            leafAddress.RepositoryRoot,
            leafAddress.TransactionLeafRoot);
        if (segmentProblem is not null)
            return segmentProblem.MapError<SupervisedTrainingTransactionLeaf>();

        try
        {
            // The path of the reservation manifest inside its own transaction branch.
            var reservationPath = CombineLeafChild(leafAddress, ReservationFileName);
            // An unfit path of the reservation manifest is an address rejection and not an exception.
            if (reservationPath is null)
            {
                return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                    "Путь описи брони не получается из ветки сделки своим именем.",
                    ReservationInvalidCode);
            }

            // An already written reservation manifest means a reopening of the leaf.
            if (File.Exists(reservationPath))
                return Reopen(request, leafAddress, reservationPath);

            // A directory at the manifest name is corrupt storage, not an absent reservation.
            if (Directory.Exists(reservationPath))
                return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                    "Место описи брони занято каталогом.", ReservationInvalidCode);

            // Orphan state remains an error even on the read-only lookup path.
            var orphanProblem = EnsureNoOrphanParts(leafAddress);
            if (orphanProblem is not null)
                return orphanProblem.MapError<SupervisedTrainingTransactionLeaf>();

            if (!createIfMissing)
                return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                    "Бронь этой сделки отсутствует.", ReservationNotFoundCode);

            if (request.BatchIdentity is { } batch && !batch.IsValid(requireDecisions: true))
                return InvalidRequest<SupervisedTrainingTransactionLeaf>();

            // A foreign reservation on the same child slot forbids the creation of a new
            // leaf: the slot of the child checkpoint belongs to one leaf.
            var foreignSlot = FindForeignChildSlotOwner(leafAddress, request);
            if (foreignSlot is not null)
                return foreignSlot.MapError<SupervisedTrainingTransactionLeaf>();

            // State parts without a reservation manifest are foreign bytes in our place: they
            // have no durable owner, and this owner will not re-train them.
            // The fixed creation time of the reservation is taken from the time source.
            var now = _clock.GetUtcNow();
            if (!now.IsSuccess)
                return now.MapError<SupervisedTrainingTransactionLeaf>();

            // The new reservation manifest of this leaf: the slot is reserved, there is no candidate.
            var reservation = new SupervisedTrainingTransactionReservation(
                request.BatchIdentity is not null ? BatchReservationSchemaVersionName
                    : request.LessonIdentity is null ? ReservationSchemaVersionName : BoundReservationSchemaVersionName,
                request.TransactionId!,
                request.DomainSlug!,
                request.DesignPatternSlug!,
                request.ModelIdSlug!,
                request.ModelVersion!,
                request.ParentCheckpointStep,
                request.ParentManifestSha256!,
                request.ChildCheckpointStep,
                now.Value.ToUniversalTime(),
                SupervisedTrainingTransactionState.Reserved,
                acceptedAdapterSha256: null,
                acceptedAdapterByteLength: 0L,
                lessonIdentity: request.LessonIdentity, batchIdentity: request.BatchIdentity);
            // The reservation becomes durable before the first part reaches the leaf.
            var written = WriteReservation(leafAddress, reservationPath, reservation);
            if (!written.IsSuccess || written.Value is null)
                return written.MapError<SupervisedTrainingTransactionLeaf>();

            // The leaf is opened on the reservation just created and re-read.
            return OperationResult<SupervisedTrainingTransactionLeaf>.Ok(
                new SupervisedTrainingTransactionLeaf(leafAddress, written.Value));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of a file operation is a request rejection and not an exception.
            return Unavailable<SupervisedTrainingTransactionLeaf>();
        }
    }

    /// <summary>
    /// Writes one part of the transaction leaf: the staging file, write-through,
    /// flushing the buffers to disk, the hash over the same handle and the atomic
    /// rename onto the permanent name. The bytes of the three state parts are
    /// verified by the naming layer before the rename: first the number of bytes, then the hash.
    /// </summary>
    public OperationResult<SupervisedTrainingTransactionPartBinding> WritePart(
        SupervisedTrainingTransactionLeaf? leaf,
        SupervisedTrainingTransactionPart part,
        ReadOnlyMemory<byte> bytes)
    {
        // With no leaf there is nowhere to write, and this is a request error.
        if (leaf is null)
            return InvalidRequest<SupervisedTrainingTransactionPartBinding>();

        // The platform must support the check of an open handle.
        if (!SecureLocalFileBoundary.IsSupportedPlatform())
        {
            return OperationResult<SupervisedTrainingTransactionPartBinding>.Fail(
                "Платформа не поддерживает проверяемые файловые границы сделки.",
                PlatformUnsupportedCode);
        }

        // The file name of this part inside its own transaction branch.
        var fileName = GetTransactionFileName(part);
        if (!fileName.IsSuccess || fileName.Value is null)
            return fileName.MapError<SupervisedTrainingTransactionPartBinding>();

        // The byte limit of this part: the same number as that of the continuation description.
        var maximum = GetMaximumPartBytes(part);
        if (!maximum.IsSuccess)
            return maximum.MapError<SupervisedTrainingTransactionPartBinding>();

        // An empty or oversized part does not become a part of the leaf.
        if (bytes.Length <= 0 || bytes.Length > maximum.Value)
        {
            return OperationResult<SupervisedTrainingTransactionPartBinding>.Fail(
                $"Байты части «{fileName.Value}» выходят за предел своей части.",
                PartBytesInvalidCode);
        }

        try
        {
            // The full path of the permanent name of this part.
            var path = CombineLeafChild(leaf.Address, fileName.Value);
            // An unfit path of the part is an address rejection and not an exception.
            if (path is null)
            {
                return OperationResult<SupervisedTrainingTransactionPartBinding>.Fail(
                    $"Путь части «{fileName.Value}» не получается из ветки сделки.",
                    PartBytesInvalidCode);
            }

            // An already written part is not overwritten: this is creating only a new
            // file. The same bytes mean a continuation of this very write, other
            // bytes mean a named rejection.
            if (File.Exists(path))
                return ContinueExistingPart(leaf, part, fileName.Value, path, bytes);

            // The hash of the presented bytes of this part.
            var sha256 = Sha256Hex(bytes.Span);
            // A durable write of the part: the staging file and the atomic rename.
            var durable = WriteDurableFile(leaf.Address, path, bytes, sha256);
            if (!durable.IsSuccess)
                return durable.MapError<SupervisedTrainingTransactionPartBinding>();

            // The binding of the written part: the file name, the hash and the number of bytes.
            var binding = new SupervisedTrainingTransactionPartBinding(
                part,
                fileName.Value,
                sha256,
                bytes.Length);
            // The written part enters the composition of the leaf.
            leaf.SetPart(binding);
            // The part is written durably and bound to its bytes.
            return OperationResult<SupervisedTrainingTransactionPartBinding>.Ok(
                binding);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of a file operation is a request rejection and not an exception.
            return Unavailable<SupervisedTrainingTransactionPartBinding>();
        }
    }

    /// <summary>
    /// Accepts the candidate of the transaction. Acceptance is allowed only when the
    /// full set of four parts is in place and every part has passed a full
    /// re-read with a match of the number of bytes and of the hash. A partial
    /// set does not become accepted.
    /// </summary>
    public OperationResult<SupervisedTrainingCandidateEnvelope> CompleteCandidate(
        SupervisedTrainingTransactionLeaf? leaf,
        SupervisedTrainingTransactionRequest? request)
    {
        // With no leaf and no request there is nothing to accept, and this is a request error.
        if (leaf is null || request is null)
            return InvalidRequest<SupervisedTrainingCandidateEnvelope>();

        try
        {
            // The full set is re-read from disk as a whole and not from memory.
            var reread = RereadAcceptedSet(leaf, request);
            if (!reread.IsSuccess || reread.Value is null)
                return reread;

            // An already accepted candidate is accepted again without a new write: a repeat
            // returns that same verified envelope.
            if (leaf.Reservation.State
                == SupervisedTrainingTransactionState.CandidateAccepted)
            {
                // The envelope of the already accepted candidate is returned as it is.
                leaf.AcceptedCandidate = reread.Value;
                return reread;
            }

            // The path of the reservation manifest of this leaf.
            var reservationPath = CombineLeafChild(leaf.Address, ReservationFileName);
            // An unfit path of the reservation manifest is a rejection and not an exception.
            if (reservationPath is null)
            {
                return OperationResult<SupervisedTrainingCandidateEnvelope>.Fail(
                    "Путь описи брони не получается из ветки сделки своим именем.",
                    ReservationInvalidCode);
            }

            // The reservation advances into the state of an accepted candidate: the fixed
            // creation time is preserved as the same one in the process.
            var accepted = new SupervisedTrainingTransactionReservation(
                leaf.Reservation.SchemaVersion,
                leaf.Reservation.TransactionId,
                leaf.Reservation.DomainSlug,
                leaf.Reservation.DesignPatternSlug,
                leaf.Reservation.ModelIdSlug,
                leaf.Reservation.ModelVersion,
                leaf.Reservation.ParentCheckpointStep,
                leaf.Reservation.ParentManifestSha256,
                leaf.Reservation.ChildCheckpointStep,
                leaf.Reservation.CreatedAt,
                SupervisedTrainingTransactionState.CandidateAccepted,
                reread.Value.AdapterSnapshot.Sha256,
                reread.Value.AdapterSnapshot.ByteLength,
                leaf.Reservation.LessonIdentity, leaf.Reservation.BatchIdentity);
            // The advanced reservation becomes durable and is re-read back.
            var written = WriteReservation(leaf.Address, reservationPath, accepted);
            if (!written.IsSuccess || written.Value is null)
                return written.MapError<SupervisedTrainingCandidateEnvelope>();

            // The envelope of the accepted candidate with the advanced reservation manifest.
            var envelope = new SupervisedTrainingCandidateEnvelope(
                written.Value,
                reread.Value.Continuation,
                reread.Value.AdapterSnapshot,
                reread.Value.StateFiles,
                reread.Value.VerifiedPartCount);
            // The leaf remembers the accepted reservation and the accepted envelope.
            leaf.Reservation = written.Value;
            leaf.AcceptedCandidate = envelope;
            // The candidate is accepted as a whole.
            return OperationResult<SupervisedTrainingCandidateEnvelope>.Ok(envelope);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of a file operation is a request rejection and not an exception.
            return Unavailable<SupervisedTrainingCandidateEnvelope>();
        }
    }

    // Restoring the publication re-reads only an existing accepted reservation:
    // a record that has disappeared never turns into a new transaction here.
    internal OperationResult<SupervisedTrainingTransactionLeaf> ReopenAcceptedForPublication(
        SupervisedTrainingTransactionLeaf? accepted)
    {
        if (accepted?.AcceptedCandidate is not { } candidate
            || accepted.Reservation.State != SupervisedTrainingTransactionState.CandidateAccepted)
            return InvalidRequest<SupervisedTrainingTransactionLeaf>();

        var reservation = accepted.Reservation;
        var continuation = candidate.Continuation;
        var request = new SupervisedTrainingTransactionRequest(
            accepted.Address.RepositoryRoot, reservation.DomainSlug,
            reservation.DesignPatternSlug, reservation.ModelIdSlug, reservation.ModelVersion,
            reservation.TransactionId, reservation.ParentCheckpointStep,
            reservation.ParentManifestSha256, continuation.WeightsSha256,
            continuation.SealedDatasetManifestSha256, continuation.MaterialFraming,
            continuation.TargetMode, reservation.LessonIdentity, reservation.BatchIdentity);
        var address = RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(
            accepted.Address.RepositoryRoot, reservation.DomainSlug, reservation.DesignPatternSlug,
            reservation.ModelIdSlug, reservation.ModelVersion, reservation.TransactionId);
        if (!address.IsSuccess || address.Value is null)
            return address.MapError<SupervisedTrainingTransactionLeaf>();
        try
        {
            var path = CombineLeafChild(address.Value, ReservationFileName);
            if (path is null || !File.Exists(path))
                return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                    "Принятая бронь публикации отсутствует.", ReservationInvalidCode);
            var foreign = FindForeignChildSlotOwner(address.Value, request);
            if (foreign is not null)
                return foreign.MapError<SupervisedTrainingTransactionLeaf>();
            var reopened = Reopen(request, address.Value, path);
            if (!reopened.IsSuccess || reopened.Value is null)
                return reopened;
            var current = reopened.Value.AcceptedCandidate;
            // Not only the adapter: replacing any accepted file or the reservation time
            // between two reads does not gain the right to exclude the child leaf from the search.
            if (current is null || reopened.Value.Reservation.CreatedAt != reservation.CreatedAt
                || !StringComparer.Ordinal.Equals(current.AdapterSnapshot.Sha256, candidate.AdapterSnapshot.Sha256)
                || current.AdapterSnapshot.ByteLength != candidate.AdapterSnapshot.ByteLength
                || !StringComparer.Ordinal.Equals(current.StateFiles.ContinuationDescriptor.Sha256,
                    candidate.StateFiles.ContinuationDescriptor.Sha256)
                || !StringComparer.Ordinal.Equals(current.StateFiles.OptimizerState.Sha256,
                    candidate.StateFiles.OptimizerState.Sha256)
                || !StringComparer.Ordinal.Equals(current.StateFiles.RandomState.Sha256,
                    candidate.StateFiles.RandomState.Sha256))
                return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                    "Принятый комплект изменился перед восстановлением публикации.", CandidateBindingMismatchCode);
            return reopened;
        }
        catch (Exception exception) when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return Unavailable<SupervisedTrainingTransactionLeaf>();
        }
    }

    // Reopens an already reserved leaf by its reservation manifest.
    private OperationResult<SupervisedTrainingTransactionLeaf> Reopen(
        SupervisedTrainingTransactionRequest request,
        RepositoryOwnedSupervisedTransactionLeafAddress leafAddress,
        string reservationPath)
    {
        // The reservation manifest is read strictly: unknown fields and a foreign version are rejected.
        var reservation = ReadReservation(reservationPath);
        if (!reservation.IsSuccess || reservation.Value is null)
            return reservation.MapError<SupervisedTrainingTransactionLeaf>();

        // The read reservation of this leaf.
        var stored = reservation.Value;
        if ((stored.BatchIdentity is null) != (request.BatchIdentity is null)
            || (stored.BatchIdentity is { } batch && (!batch.MatchesInput(request.BatchIdentity!)
                || (request.BatchIdentity!.Decisions is not null
                    && JsonSerializer.Serialize(batch, RepositoryOwnedSupervisedBatchIdentity.JsonOptions)
                        != JsonSerializer.Serialize(request.BatchIdentity, RepositoryOwnedSupervisedBatchIdentity.JsonOptions)))))
            return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                "Пакет не совпадает с долговечной бронью.", RepositoryOwnedSupervisedBatchIdentity.InvalidCode);
        var lessonBinding = VerifyLessonBinding(stored.LessonIdentity, request.LessonIdentity);
        if (lessonBinding is not null)
            return lessonBinding.MapError<SupervisedTrainingTransactionLeaf>();
        // The transaction identity and the parts of the path must belong to this same
        // request: otherwise the child slot is occupied by a foreign leaf.
        if (!StringComparer.Ordinal.Equals(stored.TransactionId, request.TransactionId)
            || !StringComparer.Ordinal.Equals(stored.DomainSlug, request.DomainSlug)
            || !StringComparer.Ordinal.Equals(
                stored.DesignPatternSlug,
                request.DesignPatternSlug)
            || !StringComparer.Ordinal.Equals(stored.ModelIdSlug, request.ModelIdSlug)
            || !StringComparer.Ordinal.Equals(
                stored.ModelVersion,
                request.ModelVersion))
        {
            return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                "Дочернее место этой сделки занято листом с другим опознанием.",
                ChildSlotTakenCode);
        }

        // The bound parent and the step of the child point must coincide with the
        // reservation: a moved parent is not bypassed by a new name or another number.
        if (stored.ParentCheckpointStep != request.ParentCheckpointStep
            || stored.ChildCheckpointStep != request.ChildCheckpointStep
            || !StringComparer.Ordinal.Equals(
                stored.ParentManifestSha256,
                request.ParentManifestSha256))
        {
            return OperationResult<SupervisedTrainingTransactionLeaf>.Fail(
                "Связанный родитель сместился относительно описи брони листа.",
                ParentConflictCode);
        }

        // The leaf is opened on the already written and checked reservation.
        var leaf = new SupervisedTrainingTransactionLeaf(leafAddress, stored);
        // The already written parts are read again and bound to their bytes: one's own
        // partially written branch is a continuation by the reservation manifest.
        var restored = RestorePresentParts(leaf);
        if (restored is not null)
            return restored.MapError<SupervisedTrainingTransactionLeaf>();

        // An accepted candidate is reopened by its own full re-read.
        if (stored.State == SupervisedTrainingTransactionState.CandidateAccepted)
        {
            // The full set is re-read from disk and checked against the reservation.
            var reread = RereadAcceptedSet(leaf, request);
            if (!reread.IsSuccess || reread.Value is null)
                return reread.MapError<SupervisedTrainingTransactionLeaf>();

            // The reopened leaf returns that same accepted envelope without a new write.
            leaf.AcceptedCandidate = reread.Value;
        }

        // The leaf is reopened by its own reservation manifest.
        return OperationResult<SupervisedTrainingTransactionLeaf>.Ok(leaf);
    }

    // Re-reads the full set of four parts from disk and checks it.
    private OperationResult<SupervisedTrainingCandidateEnvelope> RereadAcceptedSet(
        SupervisedTrainingTransactionLeaf leaf,
        SupervisedTrainingTransactionRequest request)
    {
        // The adapter snapshot is read from disk by its own name.
        var adapterBytes = ReadPartBytes(
            leaf.Address,
            SupervisedTrainingTransactionPart.AdapterSnapshot);
        if (!adapterBytes.IsSuccess || adapterBytes.Value is null)
            return adapterBytes.MapError<SupervisedTrainingCandidateEnvelope>();

        // The optimizer state is read from disk by its own name.
        var optimizerBytes = ReadPartBytes(
            leaf.Address,
            SupervisedTrainingTransactionPart.OptimizerState);
        if (!optimizerBytes.IsSuccess || optimizerBytes.Value is null)
            return optimizerBytes.MapError<SupervisedTrainingCandidateEnvelope>();

        // The random number generator state is read from disk by its own name.
        var randomBytes = ReadPartBytes(
            leaf.Address,
            SupervisedTrainingTransactionPart.RandomState);
        if (!randomBytes.IsSuccess || randomBytes.Value is null)
            return randomBytes.MapError<SupervisedTrainingCandidateEnvelope>();

        // The continuation description is read from disk by its own name.
        var continuationBytes = ReadPartBytes(
            leaf.Address,
            SupervisedTrainingTransactionPart.ContinuationDescriptor);
        if (!continuationBytes.IsSuccess || continuationBytes.Value is null)
            return continuationBytes.MapError<SupervisedTrainingCandidateEnvelope>();

        // The bindings of the three state parts are given by the naming layer over the re-read bytes.
        var stateFiles = RepositoryOwnedSupervisedStateFiles.BindStateFiles(
            RepositoryOwnedSupervisedStatePlace.TransactionLeaf,
            continuationBytes.Value,
            optimizerBytes.Value,
            randomBytes.Value);
        if (!stateFiles.IsSuccess || stateFiles.Value is null)
            return stateFiles.MapError<SupervisedTrainingCandidateEnvelope>();

        // Those same re-read bytes are checked against these bindings by that same naming
        // layer: first the number of bytes, then the hash, so a changed length and
        // changed content are rejected by different named codes.
        var verified = RepositoryOwnedSupervisedStateFiles.VerifyPresentedBytes(
            stateFiles.Value,
            continuationBytes.Value,
            optimizerBytes.Value,
            randomBytes.Value);
        if (!verified.IsSuccess)
            return verified.MapError<SupervisedTrainingCandidateEnvelope>();

        // The already written bindings of the parts are checked against the re-read bytes:
        // first the number of bytes, then the hash, by different named codes.
        var recorded = VerifyRecordedBindings(
            leaf,
            adapterBytes.Value,
            optimizerBytes.Value,
            randomBytes.Value,
            continuationBytes.Value);
        if (recorded is not null)
            return recorded.MapError<SupervisedTrainingCandidateEnvelope>();

        // The continuation description is read by its own strict reader: it also
        // binds the description to the bytes of the optimizer and of the generator.
        var continuation = RepositoryOwnedSupervisedContinuationState.ReadStrict(
            continuationBytes.Value,
            optimizerBytes.Value,
            randomBytes.Value,
            request.MaterialFraming,
            request.TargetMode);
        if (!continuation.IsSuccess || continuation.Value is null)
            return continuation.MapError<SupervisedTrainingCandidateEnvelope>();

        // The binding of the re-read adapter snapshot.
        var adapterBinding = new SupervisedTrainingTransactionPartBinding(
            SupervisedTrainingTransactionPart.AdapterSnapshot,
            RepositoryOwnedSupervisedStateFiles.TransactionAdapterSnapshotFileName,
            Sha256Hex(adapterBytes.Value.AsSpan()),
            adapterBytes.Value.LongLength);
        // The candidate envelope must bind to the reservation and to the presented identity.
        var binding = VerifyCandidateBinding(
            leaf.Reservation,
            request,
            continuation.Value,
            adapterBinding);
        if (binding is not null)
            return binding.MapError<SupervisedTrainingCandidateEnvelope>();

        // The full set is re-read and has come together: four parts are verified.
        return OperationResult<SupervisedTrainingCandidateEnvelope>.Ok(
            new SupervisedTrainingCandidateEnvelope(
                leaf.Reservation,
                continuation.Value,
                adapterBinding,
                stateFiles.Value,
                verified.Value + 1));
    }

    // Checks the candidate envelope against the reservation and the presented material identity.
    private static OperationResult<int>? VerifyCandidateBinding(
        SupervisedTrainingTransactionReservation reservation,
        SupervisedTrainingTransactionRequest request,
        RepositoryOwnedSupervisedContinuationDescriptor continuation,
        SupervisedTrainingTransactionPartBinding adapterBinding)
    {
        var lessonBinding = VerifyLessonBinding(reservation.LessonIdentity, request.LessonIdentity);
        if (lessonBinding is not null)
            return lessonBinding;
        // The accepted adapter snapshot must coincide with the already written
        // reservation: one leaf has only one set of accepted bytes.
        if (reservation.AcceptedAdapterSha256 is not null
            && (!StringComparer.Ordinal.Equals(
                    reservation.AcceptedAdapterSha256,
                    adapterBinding.Sha256)
                || reservation.AcceptedAdapterByteLength
                   != adapterBinding.ByteLength))
        {
            return OperationResult<int>.Fail(
                "Принятый слепок приспособления не совпадает с описью брони.",
                CandidateBindingMismatchCode);
        }

        // The continuation description must belong to the same domain, design pattern,
        // model and version as the reservation of the leaf.
        if (!StringComparer.Ordinal.Equals(
                continuation.DomainSlug,
                reservation.DomainSlug)
            || !StringComparer.Ordinal.Equals(
                continuation.DesignPatternSlug,
                reservation.DesignPatternSlug)
            || !StringComparer.Ordinal.Equals(
                continuation.ModelIdSlug,
                reservation.ModelIdSlug)
            || !StringComparer.Ordinal.Equals(
                continuation.ModelVersion,
                reservation.ModelVersion))
        {
            return OperationResult<int>.Fail(
                "Описание продолжения принадлежит другой модели или предмету.",
                CandidateBindingMismatchCode);
        }

        // The two step scales must coincide with the reservation: the parent step and
        // the step of the child checkpoint are the scale of the store, not the optimizer step.
        if (continuation.ParentCheckpointStep != reservation.ParentCheckpointStep
            || continuation.CheckpointStep != reservation.ChildCheckpointStep)
        {
            return OperationResult<int>.Fail(
                "Шаги описания продолжения не совпадают с описью брони листа.",
                CandidateBindingMismatchCode);
        }

        // The base and the parent are bound by the hash of the parent weights.
        if (!StringComparer.Ordinal.Equals(
                continuation.WeightsSha256,
                request.ParentWeightsSha256))
        {
            return OperationResult<int>.Fail(
                "Отпечаток весов родителя не совпадает с предъявленным.",
                CandidateBindingMismatchCode);
        }

        // The source of the material is bound by the hash of the lesson set manifest.
        if (!StringComparer.Ordinal.Equals(
                continuation.SealedDatasetManifestSha256,
                request.SealedDatasetManifestSha256))
        {
            return OperationResult<int>.Fail(
                "Отпечаток описи набора уроков не совпадает с предъявленным.",
                CandidateBindingMismatchCode);
        }

        if (request.BatchIdentity is { } batch
            && (continuation.Cursor != batch.StartCursor + batch.Rows.Count
                || continuation.TokenizerSha256 != batch.TokenizerSha256))
            return OperationResult<int>.Fail("Курсор предъявленного пакета или словарь кандидата изменён.", CandidateBindingMismatchCode);

        // The candidate envelope is bound as a whole: there is no rejection.
        return null;
    }

    // Checks the already written bindings of the parts against the re-read bytes.
    private static OperationResult<int>? VerifyRecordedBindings(
        SupervisedTrainingTransactionLeaf leaf,
        byte[] adapterBytes,
        byte[] optimizerBytes,
        byte[] randomBytes,
        byte[] continuationBytes)
    {
        // Each of the four parts is checked against its own written binding.
        foreach (var pair in new[]
                 {
                     (SupervisedTrainingTransactionPart.AdapterSnapshot, adapterBytes),
                     (SupervisedTrainingTransactionPart.OptimizerState, optimizerBytes),
                     (SupervisedTrainingTransactionPart.RandomState, randomBytes),
                     (SupervisedTrainingTransactionPart.ContinuationDescriptor,
                         continuationBytes),
                 })
        {
            // The binding of this part, if it is already written in the composition of the leaf.
            var binding = leaf.FindPart(pair.Item1);
            // There is nothing to check for an unwritten binding: the naming layer and the reservation give it.
            if (binding is null)
                continue;

            // The number of bytes is checked before the hash, so that a different length
            // is rejected by its own code and not by the code of the hash.
            if (binding.ByteLength != pair.Item2.LongLength)
            {
                return OperationResult<int>.Fail(
                    $"Число байтов части «{binding.FileName}» не совпадает со связкой.",
                    pair.Item1 == SupervisedTrainingTransactionPart.AdapterSnapshot
                        ? AdapterByteLengthMismatchCode
                        : RepositoryOwnedSupervisedStateFiles.ByteLengthMismatchCode);
            }

            // The hash is checked over the exact re-read bytes.
            if (!StringComparer.Ordinal.Equals(
                    binding.Sha256,
                    Sha256Hex(pair.Item2.AsSpan())))
            {
                return OperationResult<int>.Fail(
                    $"Отпечаток части «{binding.FileName}» не совпадает со связкой.",
                    pair.Item1 == SupervisedTrainingTransactionPart.AdapterSnapshot
                        ? AdapterHashMismatchCode
                        : RepositoryOwnedSupervisedStateFiles.HashMismatchCode);
            }
        }

        // All the written bindings have come together with the re-read bytes: there is no rejection.
        return null;
    }

    // Reads again and binds those parts of the leaf that already lie on disk.
    private OperationResult<int>? RestorePresentParts(
        SupervisedTrainingTransactionLeaf leaf)
    {
        // All four parts are checked in turn in the order of their kind.
        foreach (var part in AllParts())
        {
            // The file name of this part inside its own transaction branch.
            var fileName = GetTransactionFileName(part);
            if (!fileName.IsSuccess || fileName.Value is null)
                return fileName.MapError<int>();

            // The full path of the permanent name of this part.
            var path = CombineLeafChild(leaf.Address, fileName.Value);
            // An unfit path of the part makes the leaf unfit.
            if (path is null)
            {
                return OperationResult<int>.Fail(
                    $"Путь части «{fileName.Value}» не получается из ветки сделки.",
                    PartBytesInvalidCode);
            }

            // An absent part is not written yet: there is no binding for it so far.
            if (!File.Exists(path))
                continue;

            // An already written part is read from disk as a whole.
            var bytes = ReadPartBytes(leaf.Address, part);
            if (!bytes.IsSuccess || bytes.Value is null)
                return bytes.MapError<int>();

            // The binding of an already written part is restored from its bytes.
            leaf.SetPart(new SupervisedTrainingTransactionPartBinding(
                part,
                fileName.Value,
                Sha256Hex(bytes.Value.AsSpan()),
                bytes.Value.LongLength));
        }

        // All the present parts are restored: there is no rejection.
        return null;
    }

    // Continues an already written part: the same bytes are a continuation, other bytes are a rejection.
    private OperationResult<SupervisedTrainingTransactionPartBinding>
        ContinueExistingPart(
            SupervisedTrainingTransactionLeaf leaf,
            SupervisedTrainingTransactionPart part,
            string fileName,
            string path,
            ReadOnlyMemory<byte> bytes)
    {
        // An already written part is read from disk as a whole.
        var stored = ReadPartBytes(leaf.Address, part);
        if (!stored.IsSuccess || stored.Value is null)
            return stored.MapError<SupervisedTrainingTransactionPartBinding>();

        // A different number of bytes means a different part: there is no overwrite here.
        if (stored.Value.LongLength != bytes.Length)
        {
            return OperationResult<SupervisedTrainingTransactionPartBinding>.Fail(
                $"Часть «{fileName}» уже записана другим числом байтов.",
                PartAlreadyWrittenCode);
        }

        // The hash of the already written bytes of this part.
        var storedSha256 = Sha256Hex(stored.Value.AsSpan());
        // Different content means a different part: there is no overwrite here.
        if (!StringComparer.Ordinal.Equals(storedSha256, Sha256Hex(bytes.Span)))
        {
            return OperationResult<SupervisedTrainingTransactionPartBinding>.Fail(
                $"Часть «{fileName}» уже записана другим содержимым.",
                PartAlreadyWrittenCode);
        }

        // The same bytes: this is a continuation of this very durable write.
        var binding = new SupervisedTrainingTransactionPartBinding(
            part,
            fileName,
            storedSha256,
            stored.Value.LongLength);
        // The continued part enters the composition of the leaf.
        leaf.SetPart(binding);
        // The part is already durable, and its binding matches the presented bytes.
        return OperationResult<SupervisedTrainingTransactionPartBinding>.Ok(binding);
    }

    // Searches for a foreign owner of that same child slot under the transactions directory.
    private static OperationResult<int>? FindForeignChildSlotOwner(
        RepositoryOwnedSupervisedTransactionLeafAddress leafAddress,
        SupervisedTrainingTransactionRequest request)
    {
        // The directory of all transactions of this model version.
        var transactionsRoot = Path.GetDirectoryName(
            Path.TrimEndingDirectorySeparator(leafAddress.TransactionLeafRoot));
        // Without a transactions directory there are no neighbours yet, and no foreign slot either.
        if (string.IsNullOrEmpty(transactionsRoot)
            || !Directory.Exists(transactionsRoot))
        {
            return null;
        }

        // Every neighbouring transaction branch is checked by its own reservation.
        foreach (var sibling in Directory.EnumerateDirectories(transactionsRoot))
        {
            // The path of the reservation manifest of the neighbouring branch.
            var siblingReservationPath = Path.Combine(sibling, ReservationFileName);
            // A branch without a reservation manifest does not occupy a foreign slot.
            if (!File.Exists(siblingReservationPath))
                continue;

            // The reservation manifest of a neighbour is read strictly, just like one's own.
            var siblingReservation = ReadReservation(siblingReservationPath);
            // An unfit foreign reservation neither confirms nor cancels one's own slot.
            if (!siblingReservation.IsSuccess || siblingReservation.Value is null)
                continue;

            // One's own reservation does not count as a slot occupied by someone else.
            if (StringComparer.Ordinal.Equals(
                    siblingReservation.Value.TransactionId,
                    request.TransactionId))
            {
                continue;
            }

            // A foreign reservation on the same step of the child point occupies this slot.
            if (siblingReservation.Value.ChildCheckpointStep
                == request.ChildCheckpointStep
                && StringComparer.Ordinal.Equals(
                    siblingReservation.Value.ModelIdSlug,
                    request.ModelIdSlug)
                && StringComparer.Ordinal.Equals(
                    siblingReservation.Value.ModelVersion,
                    request.ModelVersion))
            {
                return OperationResult<int>.Fail(
                    "Место дочерней контрольной точки занято чужой сделкой "
                    + $"«{siblingReservation.Value.TransactionId}».",
                    ChildSlotTakenCode);
            }
        }

        // There is no foreign owner of this child slot: there is no rejection.
        return null;
    }

    // Forbids state parts without a reservation manifest: they have no durable owner.
    private static OperationResult<int>? EnsureNoOrphanParts(
        RepositoryOwnedSupervisedTransactionLeafAddress leafAddress)
    {
        // All four names are checked for presence without their own reservation.
        foreach (var path in new[]
                 {
                     leafAddress.AdapterSnapshotPath,
                     leafAddress.OptimizerStatePath,
                     leafAddress.RandomStatePath,
                     leafAddress.ContinuationDescriptorPath,
                 })
        {
            // A part without a reservation manifest means foreign bytes in this place.
            if (File.Exists(path))
            {
                return OperationResult<int>.Fail(
                    "В ветке сделки есть части состояния без своей описи брони.",
                    ChildSlotTakenCode);
            }
        }

        // There are no parts without a reservation: there is no rejection.
        return null;
    }

    // Forbids a part of the path occupied by a file instead of a directory.
    private static OperationResult<int>? EnsureNoPathSegmentIsFile(
        string repositoryRoot,
        string leafRoot)
    {
        try
        {
            // The canonical repository root of this address.
            var root = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(repositoryRoot));
            // The canonical directory of the transaction branch.
            var leaf = Path.TrimEndingDirectorySeparator(Path.GetFullPath(leafRoot));
            // The path of the branch relative to the repository root.
            var relative = Path.GetRelativePath(root, leaf);
            // The place up to which the path has already been walked.
            var current = root;
            // Every part of the path is checked in order, from the root to the branch.
            foreach (var segment in relative.Split(
                         new[]
                         {
                             Path.DirectorySeparatorChar,
                             Path.AltDirectorySeparatorChar,
                         },
                         StringSplitOptions.RemoveEmptyEntries))
            {
                // The next part of the path of the transaction branch.
                current = Path.Combine(current, segment);
                // An existing file in the place of a directory makes the address unfit.
                if (File.Exists(current))
                {
                    return OperationResult<int>.Fail(
                        $"Часть пути «{segment}» занята файлом вместо каталога.",
                        PathSegmentNotDirectoryCode);
                }
            }

            // Not a single part of the path is occupied by a file: there is no rejection.
            return null;
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of work with the path is a request rejection and not an exception.
            return OperationResult<int>.Fail(
                "Части пути ветки сделки не могут быть проверены.",
                PathSegmentNotDirectoryCode);
        }
    }

    // Writes the reservation manifest durably and re-reads it back from disk.
    private static OperationResult<SupervisedTrainingTransactionReservation>
        WriteReservation(
            RepositoryOwnedSupervisedTransactionLeafAddress leafAddress,
            string reservationPath,
            SupervisedTrainingTransactionReservation reservation)
    {
        // The canonical bytes of the reservation manifest are assembled before any write.
        var bytes = WriteReservationBytes(reservation);
        if (!bytes.IsSuccess || bytes.Value is null)
        {
            return bytes
                .MapError<SupervisedTrainingTransactionReservation>();
        }

        // The hash of the assembled bytes of the reservation manifest.
        var sha256 = Sha256Hex(bytes.Value.AsSpan());
        // A durable write of the reservation manifest: the staging file and the rename. The
        // reservation manifest is the only file of the leaf that advances by state,
        // so its rename displaces the previous record; the four state parts are
        // never renamed that way.
        var durable = WriteDurableFile(
            leafAddress,
            reservationPath,
            bytes.Value,
            sha256,
            replaceExisting: true);
        if (!durable.IsSuccess)
            return durable.MapError<SupervisedTrainingTransactionReservation>();

        // The written reservation manifest is re-read strictly from disk.
        return ReadReservation(reservationPath);
    }

    // Writes one file durably: the staging file, write-through, flushing the
    // buffers, the check of the open handle and the atomic rename onto the name.
    private static OperationResult<string> WriteDurableFile(
        RepositoryOwnedSupervisedTransactionLeafAddress leafAddress,
        string path,
        ReadOnlyMemory<byte> bytes,
        string expectedSha256,
        bool replaceExisting = false)
    {
        // The directory of the transaction branch is created only for the owner of this process.
        SecureLocalFileBoundary.CreateOwnerOnlyDirectory(
            leafAddress.TransactionLeafRoot);
        // The rights of the directory must be the rights of a single owner.
        if (!SecureLocalFileBoundary.HasOwnerOnlyDirectoryMode(
                leafAddress.TransactionLeafRoot))
        {
            return OperationResult<string>.Fail(
                "Каталог ветки сделки не получил прав одного владельца.",
                WriteNotDurableCode);
        }

        // The name of the staging file of this write: it is unique and does not coincide
        // with any permanent name of the transaction branch.
        var temporary = Path.Combine(
            leafAddress.TransactionLeafRoot,
            $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            // The staging file is created only as new and is written through.
            using (var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
                       temporary,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       FileOptions.WriteThrough))
            {
                // The bytes are written as a whole in one pass.
                stream.Write(bytes.Span);
                // The buffers are flushed to disk and not only into the cache of the process.
                stream.Flush(flushToDisk: true);
                // The open handle must point to the requested path: otherwise the write
                // went elsewhere, and it does not count as durable.
                if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                        stream.SafeFileHandle,
                        temporary)
                    || !SecureLocalFileBoundary.HasOwnerOnlyFileMode(temporary))
                {
                    return OperationResult<string>.Fail(
                        "Подготовительный файл ветки сделки сменил путь или права.",
                        WriteNotDurableCode);
                }
            }

            // The hash of the staging file is computed over its own bytes from
            // disk: this way exactly what landed in the file is verified.
            var staged = ReadBoundedBytes(temporary, bytes.Length);
            if (!staged.IsSuccess || staged.Value is null)
                return staged.MapError<string>();

            // The hash and the number of bytes of the staging file must coincide
            // with the presented bytes before the rename onto the permanent name.
            if (staged.Value.LongLength != bytes.Length
                || !StringComparer.Ordinal.Equals(
                    expectedSha256,
                    Sha256Hex(staged.Value.AsSpan())))
            {
                return OperationResult<string>.Fail(
                    "Подготовительный файл ветки сделки не совпал со своими байтами.",
                    WriteNotDurableCode);
            }

            // The permanent name receives the bytes by one atomic rename.
            File.Move(temporary, path, replaceExisting);
            // The renamed file must exist under its own permanent name.
            return File.Exists(path)
                ? OperationResult<string>.Ok(path)
                : OperationResult<string>.Fail(
                    "Перенос подготовительного файла ветки сделки не состоялся.",
                    WriteNotDurableCode);
        }
        catch (IOException) when (!replaceExisting && File.Exists(path))
        {
            // The permanent name was taken while this write was going on: the staging file
            // is removed, and the decision about the same bytes is made by the caller.
            DeleteTemporaryFile(temporary);
            return OperationResult<string>.Fail(
                $"Часть «{Path.GetFileName(path)}» уже записана другой записью.",
                PartAlreadyWrittenCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal write failure: the staging file does not stay behind as garbage.
            DeleteTemporaryFile(temporary);
            return Unavailable<string>();
        }
    }

    // Reads the bytes of one part of the leaf from disk by its name.
    private static OperationResult<byte[]> ReadPartBytes(
        RepositoryOwnedSupervisedTransactionLeafAddress leafAddress,
        SupervisedTrainingTransactionPart part)
    {
        // The file name of this part inside its own transaction branch.
        var fileName = GetTransactionFileName(part);
        if (!fileName.IsSuccess || fileName.Value is null)
            return fileName.MapError<byte[]>();

        // The byte limit of this part: the same number as that of the continuation description.
        var maximum = GetMaximumPartBytes(part);
        if (!maximum.IsSuccess)
            return maximum.MapError<byte[]>();

        // The full path of the permanent name of this part.
        var path = CombineLeafChild(leafAddress, fileName.Value);
        // An unfit path of the part makes the read impossible.
        if (path is null)
        {
            return OperationResult<byte[]>.Fail(
                $"Путь части «{fileName.Value}» не получается из ветки сделки.",
                PartBytesInvalidCode);
        }

        // An absent part means an incomplete set and not empty bytes.
        if (!File.Exists(path))
        {
            return OperationResult<byte[]>.Fail(
                $"Часть «{fileName.Value}» отсутствует в ветке сделки.",
                CandidateIncompleteCode);
        }

        // The bytes of the part are read in a bounded and stable way by the shared owner of the boundary.
        return ReadBoundedBytes(path, maximum.Value);
    }

    // Reads a file in a bounded and stable way: a double read of one content.
    private static OperationResult<byte[]> ReadBoundedBytes(
        string path,
        long maximumBytes)
    {
        try
        {
            // The file is opened for reading only, in a sequential pass.
            using var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                FileOptions.SequentialScan);
            // The open handle must point to the requested path.
            if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                    stream.SafeFileHandle,
                    path))
            {
                return OperationResult<byte[]>.Fail(
                    $"Открытый файл «{Path.GetFileName(path)}» сменил путь.",
                    WriteNotDurableCode);
            }

            // The bytes are read by the shared owner of the boundary: it also checks the
            // limit and the stability of the content by a double read.
            var bytes = SecureLocalFileBoundary.ReadBoundedStableBytes(
                stream,
                maximumBytes);
            // Unread or unstable bytes are a named read rejection.
            return bytes is null
                ? OperationResult<byte[]>.Fail(
                    $"Байты файла «{Path.GetFileName(path)}» непригодны для чтения.",
                    PartBytesInvalidCode)
                : OperationResult<byte[]>.Ok(bytes);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal read failure is a request rejection and not an exception thrown outwards.
            return Unavailable<byte[]>();
        }
    }

    // Writes the canonical bytes of the reservation manifest in a fixed order of fields.
    private static OperationResult<byte[]> WriteReservationBytes(
        SupervisedTrainingTransactionReservation reservation)
    {
        // The reservation state must have a canonical name.
        var stateName = ToStateName(reservation.State);
        // A nameless reservation state is not written.
        if (stateName is null)
        {
            return OperationResult<byte[]>.Fail(
                "Состояние описи брони не распознано.",
                ReservationInvalidCode);
        }

        try
        {
            // The stream assembles the bytes of the reservation manifest.
            using var buffer = new MemoryStream();
            // The reservation manifest is written without indentation, with a validity check.
            using (var writer = new Utf8JsonWriter(
                buffer,
                new JsonWriterOptions { Indented = false, SkipValidation = false }))
            {
                // The object of the reservation manifest is opened.
                writer.WriteStartObject();
                // The version name of the reservation manifest stands as the first field.
                writer.WriteString(SchemaVersionProperty, reservation.SchemaVersion);
                // The transaction identity of this leaf.
                writer.WriteString(TransactionIdProperty, reservation.TransactionId);
                // The domain of the transaction.
                writer.WriteString(DomainProperty, reservation.DomainSlug);
                // The design pattern.
                writer.WriteString(
                    DesignPatternProperty,
                    reservation.DesignPatternSlug);
                // The model identity.
                writer.WriteString(ModelIdProperty, reservation.ModelIdSlug);
                // The model version.
                writer.WriteString(ModelVersionProperty, reservation.ModelVersion);
                // The step of the bound parent in the scale of the checkpoint store.
                writer.WriteNumber(
                    ParentCheckpointStepProperty,
                    reservation.ParentCheckpointStep);
                // The hash of the manifest of the bound parent.
                writer.WriteString(
                    ParentManifestSha256Property,
                    reservation.ParentManifestSha256);
                // The step of the child checkpoint: the parent step plus one.
                writer.WriteNumber(
                    ChildCheckpointStepProperty,
                    reservation.ChildCheckpointStep);
                // The fixed creation time of the reservation in round-trip form.
                writer.WriteString(
                    CreatedAtProperty,
                    reservation.CreatedAt.ToUniversalTime().ToString(
                        "O",
                        CultureInfo.InvariantCulture));
                // The reservation state by its own canonical name.
                writer.WriteString(StateProperty, stateName);
                if (reservation.LessonIdentity is { } lesson)
                {
                    writer.WriteString(LessonRowIdProperty, lesson.RowId);
                    writer.WriteString(LessonSourceIdProperty, lesson.SourceId);
                    writer.WriteString(LessonContentSha256Property, lesson.ContentSha256);
                }
                if (reservation.BatchIdentity is { } batch)
                {
                    writer.WritePropertyName("orderedBatch");
                    JsonSerializer.Serialize(writer, batch, RepositoryOwnedSupervisedBatchIdentity.JsonOptions);
                }
                // The hash of the accepted adapter snapshot is written only after
                // acceptance: before it there is nothing to hash.
                if (reservation.AcceptedAdapterSha256 is not null)
                {
                    // The hash of the accepted adapter snapshot.
                    writer.WriteString(
                        AcceptedAdapterSha256Property,
                        reservation.AcceptedAdapterSha256);
                    // The number of bytes of the accepted adapter snapshot.
                    writer.WriteNumber(
                        AcceptedAdapterByteLengthProperty,
                        reservation.AcceptedAdapterByteLength);
                }

                // The object of the reservation manifest is closed.
                writer.WriteEndObject();
                // The write is flushed into the stream.
                writer.Flush();
            }

            // The ready bytes of the reservation manifest.
            var bytes = buffer.ToArray();
            // The assembled reservation manifest must fit into its own limit.
            return bytes.LongLength > MaximumReservationUtf8Bytes
                ? OperationResult<byte[]>.Fail(
                    "Опись брони выходит за предел своих байтов.",
                    ReservationInvalidCode)
                : OperationResult<byte[]>.Ok(bytes);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal write failure is a request rejection and not an exception thrown outwards.
            return OperationResult<byte[]>.Fail(
                "Канонические байты описи брони не могут быть собраны.",
                ReservationInvalidCode);
        }
    }

    // Strictly reads the reservation manifest from disk: unknown fields are not accepted silently.
    private static OperationResult<SupervisedTrainingTransactionReservation>
        ReadReservation(string reservationPath)
    {
        // The bytes of the reservation manifest are read in a bounded and stable way.
        var bytes = ReadBoundedBytes(reservationPath, MaximumReservationUtf8Bytes);
        if (!bytes.IsSuccess || bytes.Value is null)
            return bytes.MapError<SupervisedTrainingTransactionReservation>();

        try
        {
            // The reservation manifest is parsed by strict parsing rules.
            using var document = JsonDocument.Parse(
                bytes.Value,
                ReservationJsonDocumentOptions);
            // The reservation manifest must be an object and not a list or a number.
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return InvalidReservation("Опись брони обязана быть объектом.");

            // The root object of the reservation manifest.
            var root = document.RootElement;
            if (HasDuplicateProperties(root))
                return InvalidReservation("Опись брони содержит повторные поля.");
            // The fields are checked before the values are read: there is no foreign field in the reservation.
            foreach (var property in root.EnumerateObject())
            {
                // A field outside the canonical composition of the reservation is not accepted silently.
                if (!IsKnownReservationProperty(property.Name))
                    return InvalidReservation("Опись брони содержит неизвестное поле.");
            }

            // The version name of the reservation manifest must be exactly its own.
            if (!TryReadString(root, SchemaVersionProperty, out var schemaVersion)
                || (schemaVersion != ReservationSchemaVersionName
                    && schemaVersion != BoundReservationSchemaVersionName
                    && schemaVersion != BatchReservationSchemaVersionName))
            {
                return InvalidReservation(
                    "Имя версии описи брони не совпадает с собственным.");
            }

            // The transaction identity and the parts of the path are read as strings.
            if (!TryReadString(root, TransactionIdProperty, out var transactionId)
                || !TryReadString(root, DomainProperty, out var domainSlug)
                || !TryReadString(root, DesignPatternProperty, out var designPattern)
                || !TryReadString(root, ModelIdProperty, out var modelIdSlug)
                || !TryReadString(root, ModelVersionProperty, out var modelVersion)
                || !TryReadString(
                    root,
                    ParentManifestSha256Property,
                    out var parentManifestSha256))
            {
                return InvalidReservation(
                    "Опись брони требует опознания сделки, частей пути и родителя.");
            }

            // The steps of both parts of the store scale are read as integers.
            if (!TryReadInt32(
                    root,
                    ParentCheckpointStepProperty,
                    out var parentCheckpointStep)
                || !TryReadInt32(
                    root,
                    ChildCheckpointStepProperty,
                    out var childCheckpointStep))
            {
                return InvalidReservation(
                    "Опись брони требует шагов родителя и дочерней точки.");
            }

            // The fixed creation time is read strictly in round-trip form.
            if (!TryReadString(root, CreatedAtProperty, out var createdAtText)
                || !DateTimeOffset.TryParseExact(
                    createdAtText,
                    "O",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var createdAt))
            {
                return InvalidReservation(
                    "Фиксированное время создания брони непригодно.");
            }

            // The reservation state is read by its own canonical name.
            if (!TryReadString(root, StateProperty, out var stateName)
                || !TryParseState(stateName, out var state))
            {
                return InvalidReservation("Состояние описи брони не распознано.");
            }

            // The hash of the accepted adapter snapshot is read only for an
            // accepted candidate: a reserved slot cannot have one.
            var hasAcceptedAdapter = root.TryGetProperty(
                AcceptedAdapterSha256Property,
                out _);
            // The accepted state requires the hash and the number of bytes of the snapshot.
            if (state == SupervisedTrainingTransactionState.CandidateAccepted
                != hasAcceptedAdapter)
            {
                return InvalidReservation(
                    "Состояние брони не согласовано с принятым слепком приспособления.");
            }

            // The hash of the accepted adapter snapshot, if there is one.
            string? acceptedAdapterSha256 = null;
            // The number of bytes of the accepted adapter snapshot, if there is one.
            var acceptedAdapterByteLength = 0L;
            // An accepted candidate reads both fields of its adapter snapshot.
            if (hasAcceptedAdapter)
            {
                // Both fields of the accepted snapshot must be read by their own kinds.
                if (!TryReadString(
                        root,
                        AcceptedAdapterSha256Property,
                        out acceptedAdapterSha256)
                    || !TryReadInt64(
                        root,
                        AcceptedAdapterByteLengthProperty,
                        out acceptedAdapterByteLength))
                {
                    return InvalidReservation(
                        "Принятый слепок приспособления в брони непригоден.");
                }
            }

            RepositoryOwnedSupervisedGrantRow? lessonIdentity = null;
            if (schemaVersion == BoundReservationSchemaVersionName)
            {
                if (!TryReadString(root, LessonRowIdProperty, out var rowId)
                    || !TryReadString(root, LessonSourceIdProperty, out var sourceId)
                    || !TryReadString(root, LessonContentSha256Property, out var contentHash))
                    return InvalidReservation("Бронь v2 требует точного опознания урока.");
                lessonIdentity = new(rowId, sourceId, contentHash);
                if (!IsValidLessonIdentity(lessonIdentity))
                    return InvalidReservation("Опознание урока брони непригодно.");
            }
            else if (root.TryGetProperty(LessonRowIdProperty, out _)
                || root.TryGetProperty(LessonSourceIdProperty, out _)
                || root.TryGetProperty(LessonContentSha256Property, out _))
                return InvalidReservation("Старая бронь v1 не доказывает опознание урока.");

            RepositoryOwnedSupervisedBatchIdentity? batchIdentity = null;
            if (schemaVersion == BatchReservationSchemaVersionName)
            {
                if (!root.TryGetProperty("orderedBatch", out var batchElement))
                    return InvalidReservation("Бронь v3 требует исходного пакета и решений допуска.");
                batchIdentity = batchElement.Deserialize<RepositoryOwnedSupervisedBatchIdentity>(RepositoryOwnedSupervisedBatchIdentity.JsonOptions);
                if (batchIdentity is null || !batchIdentity.IsValid(true))
                    return InvalidReservation("Решения допуска в брони непригодны.");
            }
            else if (root.TryGetProperty("orderedBatch", out _))
                return InvalidReservation("Прежняя версия брони не разрешает пакет.");

            // The read reservation manifest is assembled in the same form as the written one.
            var reservation = new SupervisedTrainingTransactionReservation(
                schemaVersion!,
                transactionId!,
                domainSlug!,
                designPattern!,
                modelIdSlug!,
                modelVersion!,
                parentCheckpointStep,
                parentManifestSha256!,
                childCheckpointStep,
                createdAt,
                state,
                acceptedAdapterSha256,
                acceptedAdapterByteLength,
                lessonIdentity, batchIdentity);
            // The composition of the read reservation is checked by the same validator as
            // on creation: one and the same composition for writing and for reading.
            var problem = ValidateReservation(reservation);
            if (problem is not null)
                return problem.MapError<SupervisedTrainingTransactionReservation>();

            // The reservation manifest is read as a whole and in canonical form.
            return OperationResult<SupervisedTrainingTransactionReservation>.Ok(
                reservation);
        }
        catch (JsonException)
        {
            // An unparsable reservation manifest is a named rejection and not an exception.
            return InvalidReservation(
                "Опись брони не разбирается как строгий документ.");
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal parse failure is a request rejection and not an exception thrown outwards.
            return InvalidReservation("Опись брони не может быть прочитана.");
        }
    }

    // Checks the composition of the reservation manifest: one validator for writing and for reading.
    private static OperationResult<int>? ValidateReservation(
        SupervisedTrainingTransactionReservation reservation)
    {
        // The parts of the path are checked by exactly the same slug check as the artifact layout.
        if (!IsValidSlug(reservation.TransactionId)
            || !IsValidSlug(reservation.DomainSlug)
            || !IsValidSlug(reservation.DesignPatternSlug)
            || !IsValidSlug(reservation.ModelIdSlug)
            || !IsValidSlug(reservation.ModelVersion))
        {
            return OperationResult<int>.Fail(
                "Части пути описи брони непригодны.",
                ReservationInvalidCode);
        }

        // The scale of the store: the step of the child point is exactly the parent step plus one.
        if (reservation.ParentCheckpointStep < 0
            || reservation.ParentCheckpointStep == int.MaxValue
            || reservation.ChildCheckpointStep < 1
            || reservation.ChildCheckpointStep != reservation.ParentCheckpointStep + 1)
        {
            return OperationResult<int>.Fail(
                "Шаг дочерней точки брони обязан быть шагом родителя плюс один.",
                ReservationInvalidCode);
        }

        // The hash of the parent manifest must be a canonical hash.
        if (!TrainingSourceProvenance.IsCanonicalSha256(
                reservation.ParentManifestSha256))
        {
            return OperationResult<int>.Fail(
                "Отпечаток описи родителя в брони не канонический.",
                ReservationInvalidCode);
        }

        // The fixed creation time must be universal and meaningful.
        if (reservation.CreatedAt.Offset != TimeSpan.Zero
            || reservation.CreatedAt.Year < 2000)
        {
            return OperationResult<int>.Fail(
                "Фиксированное время создания брони непригодно.",
                ReservationInvalidCode);
        }

        // An accepted candidate must carry the canonical hash of its own snapshot and
        // a positive number of its bytes; a reserved slot carries neither the one nor
        // the other.
        if (reservation.State == SupervisedTrainingTransactionState.CandidateAccepted)
        {
            // For an accepted candidate both fields of the snapshot must be fit.
            if (!TrainingSourceProvenance.IsCanonicalSha256(
                    reservation.AcceptedAdapterSha256)
                || reservation.AcceptedAdapterByteLength <= 0)
            {
                return OperationResult<int>.Fail(
                    "Принятый слепок приспособления в брони непригоден.",
                    ReservationInvalidCode);
            }
        }
        else if (reservation.AcceptedAdapterSha256 is not null
                 || reservation.AcceptedAdapterByteLength != 0)
        {
            return OperationResult<int>.Fail(
                "Забронированное место не может нести принятый слепок.",
                ReservationInvalidCode);
        }

        // The composition of the reservation manifest passed the check: there is no rejection.
        return null;
    }

    // Checks the composition of the request for a transaction leaf before any file operation.
    private static OperationResult<int>? ValidateRequest(
        SupervisedTrainingTransactionRequest request)
    {
        // The repository root must be named: the layout canonicalizes it.
        if (string.IsNullOrWhiteSpace(request.RepositoryRoot))
            return InvalidRequest<int>();

        // The parts of the path are checked by exactly the same slug check as the artifact layout.
        if (!IsValidSlug(request.DomainSlug)
            || !IsValidSlug(request.DesignPatternSlug)
            || !IsValidSlug(request.ModelIdSlug)
            || !IsValidSlug(request.ModelVersion)
            || !IsValidSlug(request.TransactionId))
        {
            return InvalidRequest<int>();
        }

        // The parent step must be non-negative and must leave room for the child.
        if (request.ParentCheckpointStep < 0
            || request.ParentCheckpointStep == int.MaxValue)
        {
            return InvalidRequest<int>();
        }

        // The three hashes of the request must be canonical hashes.
        if (!TrainingSourceProvenance.IsCanonicalSha256(request.ParentManifestSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(request.ParentWeightsSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(
                request.SealedDatasetManifestSha256))
        {
            return InvalidRequest<int>();
        }

        if (request.LessonIdentity is not null && !IsValidLessonIdentity(request.LessonIdentity))
            return InvalidRequest<int>();

        if (request.BatchIdentity is { } batch && (request.LessonIdentity is not null || !batch.IsValid(false)
            || batch.Domain != request.DomainSlug || batch.ParentManifestSha256 != request.ParentManifestSha256
            || batch.ParentWeightsSha256 != request.ParentWeightsSha256
            || batch.SealedDatasetManifestSha256 != request.SealedDatasetManifestSha256
            || batch.MaterialFraming != request.MaterialFraming || batch.TargetMode != request.TargetMode))
            return InvalidRequest<int>();

        // The composition of the request is fit: there is no rejection.
        return null;
    }

    // Names the file of one part of the leaf inside its own transaction branch.
    private static OperationResult<string> GetTransactionFileName(
        SupervisedTrainingTransactionPart part)
        => part switch
        {
            // The adapter snapshot is named by a constant of that same naming layer.
            SupervisedTrainingTransactionPart.AdapterSnapshot =>
                OperationResult<string>.Ok(
                    RepositoryOwnedSupervisedStateFiles
                        .TransactionAdapterSnapshotFileName),
            // The three state parts are named by the naming layer itself for its own transaction branch.
            SupervisedTrainingTransactionPart.OptimizerState =>
                RepositoryOwnedSupervisedStateFiles.GetFileName(
                    RepositoryOwnedSupervisedStatePart.OptimizerState,
                    RepositoryOwnedSupervisedStatePlace.TransactionLeaf),
            // The random number generator state.
            SupervisedTrainingTransactionPart.RandomState =>
                RepositoryOwnedSupervisedStateFiles.GetFileName(
                    RepositoryOwnedSupervisedStatePart.RandomState,
                    RepositoryOwnedSupervisedStatePlace.TransactionLeaf),
            // The continuation description.
            SupervisedTrainingTransactionPart.ContinuationDescriptor =>
                RepositoryOwnedSupervisedStateFiles.GetFileName(
                    RepositoryOwnedSupervisedStatePart.ContinuationDescriptor,
                    RepositoryOwnedSupervisedStatePlace.TransactionLeaf),
            // An unrecognized part does not get a name.
            _ => OperationResult<string>.Fail(
                "Часть листа сделки обучения с учителем не распознана.",
                PartInvalidCode),
        };

    // The byte limit of one part: the same numbers as those of the continuation description.
    private static OperationResult<long> GetMaximumPartBytes(
        SupervisedTrainingTransactionPart part)
        => part switch
        {
            // The adapter snapshot is measured by the same limit as the largest
            // state part: a second pair of numbers is not introduced here.
            SupervisedTrainingTransactionPart.AdapterSnapshot =>
                OperationResult<long>.Ok(
                    RepositoryOwnedSupervisedContinuationState
                        .MaximumOptimizerStateBytes),
            // The optimizer state is measured by its own limit of the continuation description.
            SupervisedTrainingTransactionPart.OptimizerState =>
                OperationResult<long>.Ok(
                    RepositoryOwnedSupervisedContinuationState
                        .MaximumOptimizerStateBytes),
            // The generator state is measured by its own limit of the continuation description.
            SupervisedTrainingTransactionPart.RandomState =>
                OperationResult<long>.Ok(
                    RepositoryOwnedSupervisedContinuationState
                        .MaximumRandomStateBytes),
            // The continuation description is measured by its very own limit.
            SupervisedTrainingTransactionPart.ContinuationDescriptor =>
                OperationResult<long>.Ok(
                    RepositoryOwnedSupervisedContinuationState
                        .MaximumDescriptorUtf8Bytes),
            // An unrecognized part does not get a limit.
            _ => OperationResult<long>.Fail(
                "Часть листа сделки обучения с учителем не распознана.",
                PartInvalidCode),
        };

    // All four parts of the leaf in the order of their kind.
    private static IEnumerable<SupervisedTrainingTransactionPart> AllParts()
        => new[]
        {
            SupervisedTrainingTransactionPart.AdapterSnapshot,
            SupervisedTrainingTransactionPart.OptimizerState,
            SupervisedTrainingTransactionPart.RandomState,
            SupervisedTrainingTransactionPart.ContinuationDescriptor,
        };

    // Assembles the path of a file inside the transaction branch and proves by
    // reassembly that it has not left its own directory.
    private static string? CombineLeafChild(
        RepositoryOwnedSupervisedTransactionLeafAddress leafAddress,
        string fileName)
    {
        // The canonical directory of the transaction branch.
        var leafRoot = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(leafAddress.TransactionLeafRoot));
        // The full path of the file in the directory of the transaction branch.
        var path = Path.GetFullPath(Path.Combine(leafRoot, fileName));
        // The path is valid only if it has remained a direct child of its own branch: its
        // directory is exactly this branch, and its name is exactly the requested name. This
        // is how reassembly proves that the name did not lead the path out of the branch.
        return PathComparer.Equals(Path.GetDirectoryName(path), leafRoot)
               && StringComparer.Ordinal.Equals(Path.GetFileName(path), fileName)
               && !SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(path)
            ? path
            : null;
    }

    // Removes the staging file without turning the cleanup into a new error.
    private static void DeleteTemporaryFile(string path)
    {
        try
        {
            // The staging file is deleted if it is still in place.
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A failed cleanup of the staging file does not change the outcome of the write.
        }
    }

    // Converts the reservation state into its canonical name.
    private static string? ToStateName(SupervisedTrainingTransactionState state)
        => state switch
        {
            // The slot is reserved by this leaf.
            SupervisedTrainingTransactionState.Reserved => ReservedStateName,
            // The full set is accepted.
            SupervisedTrainingTransactionState.CandidateAccepted =>
                CandidateAcceptedStateName,
            // Any other state does not get a name.
            _ => null,
        };

    // Parses the canonical name of the reservation state.
    private static bool TryParseState(
        string? name,
        out SupervisedTrainingTransactionState state)
    {
        // A reserved slot is recognized by its own name.
        if (StringComparer.Ordinal.Equals(name, ReservedStateName))
        {
            // The slot is reserved.
            state = SupervisedTrainingTransactionState.Reserved;
            return true;
        }

        // An accepted candidate is recognized by its own name.
        if (StringComparer.Ordinal.Equals(name, CandidateAcceptedStateName))
        {
            // The candidate is accepted as a whole.
            state = SupervisedTrainingTransactionState.CandidateAccepted;
            return true;
        }

        // An unknown state name does not silently become a default.
        state = SupervisedTrainingTransactionState.Reserved;
        return false;
    }

    // Checks that the field name belongs to the canonical composition of the reservation manifest.
    private static bool IsKnownReservationProperty(string name)
        => StringComparer.Ordinal.Equals(name, SchemaVersionProperty)
           || StringComparer.Ordinal.Equals(name, "orderedBatch")
           || StringComparer.Ordinal.Equals(name, LessonRowIdProperty)
           || StringComparer.Ordinal.Equals(name, LessonSourceIdProperty)
           || StringComparer.Ordinal.Equals(name, LessonContentSha256Property)
           || StringComparer.Ordinal.Equals(name, TransactionIdProperty)
           || StringComparer.Ordinal.Equals(name, DomainProperty)
           || StringComparer.Ordinal.Equals(name, DesignPatternProperty)
           || StringComparer.Ordinal.Equals(name, ModelIdProperty)
           || StringComparer.Ordinal.Equals(name, ModelVersionProperty)
           || StringComparer.Ordinal.Equals(name, ParentCheckpointStepProperty)
           || StringComparer.Ordinal.Equals(name, ParentManifestSha256Property)
           || StringComparer.Ordinal.Equals(name, ChildCheckpointStepProperty)
           || StringComparer.Ordinal.Equals(name, CreatedAtProperty)
           || StringComparer.Ordinal.Equals(name, StateProperty)
           || StringComparer.Ordinal.Equals(name, AcceptedAdapterSha256Property)
           || StringComparer.Ordinal.Equals(name, AcceptedAdapterByteLengthProperty);

    private static bool IsValidLessonIdentity(RepositoryOwnedSupervisedGrantRow lesson)
        => !string.IsNullOrWhiteSpace(lesson.RowId)
           && !string.IsNullOrWhiteSpace(lesson.SourceId)
           && TrainingSourceProvenance.IsCanonicalSha256(lesson.ContentSha256);

    private static bool HasDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
                if (!names.Add(property.Name) || HasDuplicateProperties(property.Value)) return true;
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var child in element.EnumerateArray())
                if (HasDuplicateProperties(child)) return true;
        return false;
    }

    // Legacy bytes are not completed with a guess about which lesson was executed.
    private static OperationResult<int>? VerifyLessonBinding(
        RepositoryOwnedSupervisedGrantRow? stored, RepositoryOwnedSupervisedGrantRow? requested)
    {
        if (stored is null && requested is null) return null;
        if (stored is null || requested is null)
            return OperationResult<int>.Fail("Привязка принятой сделки к уроку не доказана.", LessonIdentityRequiredCode);
        return stored.RowId == requested.RowId && stored.SourceId == requested.SourceId
            && stored.ContentSha256 == requested.ContentSha256
            ? null : OperationResult<int>.Fail("Сделка принадлежит другому уроку.", LessonIdentityConflictCode);
    }

    // Reads a string field of an object without accepting other kinds of values.
    private static bool TryReadString(
        JsonElement element,
        string propertyName,
        out string? value)
    {
        // The default value: there is no field.
        value = null;
        // The field must exist and be a string.
        if (!element.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        // The value of the field as a string.
        value = property.GetString();
        // A missing value does not count as a string.
        return value is not null;
    }

    // Reads an integer field of an object without accepting fractional and string values.
    private static bool TryReadInt32(
        JsonElement element,
        string propertyName,
        out int value)
    {
        // The default value: there is no field.
        value = 0;
        // The field must exist, be a number and fit into an integer.
        return element.TryGetProperty(propertyName, out var property)
               && property.ValueKind == JsonValueKind.Number
               && property.TryGetInt32(out value);
    }

    // Reads a long integer field of an object by those same rules.
    private static bool TryReadInt64(
        JsonElement element,
        string propertyName,
        out long value)
    {
        // The default value: there is no field.
        value = 0;
        // The field must exist, be a number and fit into a long integer.
        return element.TryGetProperty(propertyName, out var property)
               && property.ValueKind == JsonValueKind.Number
               && property.TryGetInt64(out value);
    }

    // A part of the path is checked by exactly the same slug check as the artifact layout.
    private static bool IsValidSlug(string? value)
        => value is not null
           && RepositoryOwnedTrainingArtifactLayout.ValidateSlug(value);

    // Computes the hash of a set of bytes as lowercase hexadecimal digits.
    private static string Sha256Hex(ReadOnlySpan<byte> bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The rejection of an unfit request by its own named code.
    private static OperationResult<T> InvalidRequest<T>()
        => OperationResult<T>.Fail(
            "Запрос на лист сделки обучения с учителем непригоден.",
            RequestInvalidCode);

    // The rejection of an unfit reservation manifest by its own named code.
    private static OperationResult<SupervisedTrainingTransactionReservation>
        InvalidReservation(string message)
        => OperationResult<SupervisedTrainingTransactionReservation>.Fail(
            message,
            ReservationInvalidCode);

    // The rejection of an unavailable store by its own named code.
    private static OperationResult<T> Unavailable<T>()
        => OperationResult<T>.Fail(
            "Хранилище сделок обучения с учителем недоступно.",
            StorageUnavailableCode);

    // Comparison of paths by the same case sensitivity as the layout.
    private static StringComparer PathComparer { get; }
        = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
}
