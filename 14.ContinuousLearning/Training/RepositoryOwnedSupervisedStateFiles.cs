// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Security.Cryptography;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// One of the three parts of the supervised-only training continuation state,
/// which live as separate files next to their model.
/// </summary>
public enum RepositoryOwnedSupervisedStatePart
{
    /// <summary>Continuation descriptor: what ties all the other parts together.</summary>
    ContinuationDescriptor = 0,

    /// <summary>Transferred optimizer state: its moments and step.</summary>
    OptimizerState = 1,

    /// <summary>The random number generator state.</summary>
    RandomState = 2,
}

/// <summary>
/// The place where the three state parts lie. There are exactly two places, and each has its own set
/// of file names.
/// </summary>
/// <remarks>
/// This is not a stylistic difference. The training transaction's own branch owns
/// its directory entirely, so short names are unambiguous inside it.
/// The canonical branch of a published checkpoint is shared: the model's weights and
/// manifest already lie there, and later the parts of another kind of
/// training may end up next to them. Therefore the same three parts are named there with a supervised
/// training prefix. A short name in the shared branch and a prefixed name inside the own branch
/// are equally wrong.
/// </remarks>
public enum RepositoryOwnedSupervisedStatePlace
{
    /// <summary>The training transaction's own branch: short names.</summary>
    TransactionLeaf = 0,

    /// <summary>The canonical checkpoint branch: names with a prefix.</summary>
    PublishedCheckpointLeaf = 1,
}

/// <summary>
/// Address of the supervised training transaction's own branch: the transaction directory and the four
/// files it owns, which are the adapter snapshot, the optimizer
/// state, the random number generator state and the continuation descriptor.
/// </summary>
public sealed class RepositoryOwnedSupervisedTransactionLeafAddress
{
    // The address is assembled only after all the checks of the path parts.
    internal RepositoryOwnedSupervisedTransactionLeafAddress(
        string repositoryRoot,
        string modelArtifactRoot,
        string domainSlug,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion,
        string transactionId,
        string transactionLeafRoot,
        string adapterSnapshotPath,
        string optimizerStatePath,
        string randomStatePath,
        string continuationDescriptorPath,
        string transactionLeafRootRelativePath,
        string adapterSnapshotRelativePath,
        string optimizerStateRelativePath,
        string randomStateRelativePath,
        string continuationDescriptorRelativePath)
    {
        // The canonical repository root of this address.
        RepositoryRoot = repositoryRoot;
        // The model artifact root inside which the transaction branch lies.
        ModelArtifactRoot = modelArtifactRoot;
        // The domain as a verified path segment.
        DomainSlug = domainSlug;
        // The design pattern as a verified part of the path.
        DesignPatternSlug = designPatternSlug;
        // The model identity as a verified part of the path.
        ModelIdSlug = modelIdSlug;
        // The model version as a verified part of the path.
        ModelVersion = modelVersion;
        // The training transaction identity as a verified path segment.
        TransactionId = transactionId;
        // The absolute directory of the transaction branch itself.
        TransactionLeafRoot = transactionLeafRoot;
        // The absolute path of the adapter snapshot inside the branch.
        AdapterSnapshotPath = adapterSnapshotPath;
        // The absolute path of the optimizer state inside the branch.
        OptimizerStatePath = optimizerStatePath;
        // The absolute path of the generator state inside the branch.
        RandomStatePath = randomStatePath;
        // The absolute path of the continuation descriptor inside the branch.
        ContinuationDescriptorPath = continuationDescriptorPath;
        // The branch directory relative to the repository.
        TransactionLeafRootRelativePath = transactionLeafRootRelativePath;
        // The adapter snapshot relative to the repository.
        AdapterSnapshotRelativePath = adapterSnapshotRelativePath;
        // The optimizer state relative to the repository.
        OptimizerStateRelativePath = optimizerStateRelativePath;
        // The generator state relative to the repository.
        RandomStateRelativePath = randomStateRelativePath;
        // The continuation descriptor relative to the repository.
        ContinuationDescriptorRelativePath = continuationDescriptorRelativePath;
    }

    /// <summary>The canonical repository root.</summary>
    public string RepositoryRoot { get; }

    /// <summary>Model artifact root.</summary>
    public string ModelArtifactRoot { get; }

    /// <summary>Domain of the training transaction.</summary>
    public string DomainSlug { get; }

    /// <summary>Design pattern of the training transaction.</summary>
    public string DesignPatternSlug { get; }

    /// <summary>The model identity.</summary>
    public string ModelIdSlug { get; }

    /// <summary>The model version.</summary>
    public string ModelVersion { get; }

    /// <summary>The identity of the training transaction.</summary>
    public string TransactionId { get; }

    /// <summary>Absolute directory of the transaction branch.</summary>
    public string TransactionLeafRoot { get; }

    /// <summary>Absolute path of the adapter snapshot.</summary>
    public string AdapterSnapshotPath { get; }

    /// <summary>Absolute path of the optimizer state.</summary>
    public string OptimizerStatePath { get; }

    /// <summary>Absolute path of the random number generator state.</summary>
    public string RandomStatePath { get; }

    /// <summary>Absolute path of the continuation descriptor.</summary>
    public string ContinuationDescriptorPath { get; }

    /// <summary>Transaction branch directory relative to the repository.</summary>
    public string TransactionLeafRootRelativePath { get; }

    /// <summary>Adapter snapshot relative to the repository.</summary>
    public string AdapterSnapshotRelativePath { get; }

    /// <summary>Optimizer state relative to the repository.</summary>
    public string OptimizerStateRelativePath { get; }

    /// <summary>Generator state relative to the repository.</summary>
    public string RandomStateRelativePath { get; }

    /// <summary>Continuation descriptor relative to the repository.</summary>
    public string ContinuationDescriptorRelativePath { get; }
}

/// <summary>
/// Address of the three state parts in the canonical branch of a published
/// checkpoint. The model's weights and manifest in this branch belong to the existing training
/// artifact layout and are not renamed here.
/// </summary>
public sealed class RepositoryOwnedSupervisedPublishedStateAddress
{
    // The address is assembled only after the address of the checkpoint itself has been verified.
    internal RepositoryOwnedSupervisedPublishedStateAddress(
        RepositoryOwnedModelCheckpointAddress checkpoint,
        string optimizerStatePath,
        string randomStatePath,
        string continuationDescriptorPath,
        string optimizerStateRelativePath,
        string randomStateRelativePath,
        string continuationDescriptorRelativePath)
    {
        // The address of the checkpoint itself, verified by the existing layout.
        Checkpoint = checkpoint;
        // The absolute path of the optimizer state in the canonical branch.
        OptimizerStatePath = optimizerStatePath;
        // The absolute path of the generator state in the canonical branch.
        RandomStatePath = randomStatePath;
        // The absolute path of the continuation descriptor in the canonical branch.
        ContinuationDescriptorPath = continuationDescriptorPath;
        // The optimizer state relative to the repository.
        OptimizerStateRelativePath = optimizerStateRelativePath;
        // The generator state relative to the repository.
        RandomStateRelativePath = randomStateRelativePath;
        // The continuation descriptor relative to the repository.
        ContinuationDescriptorRelativePath = continuationDescriptorRelativePath;
    }

    /// <summary>Address of the checkpoint itself.</summary>
    public RepositoryOwnedModelCheckpointAddress Checkpoint { get; }

    /// <summary>Absolute path of the optimizer state.</summary>
    public string OptimizerStatePath { get; }

    /// <summary>Absolute path of the random number generator state.</summary>
    public string RandomStatePath { get; }

    /// <summary>Absolute path of the continuation descriptor.</summary>
    public string ContinuationDescriptorPath { get; }

    /// <summary>Optimizer state relative to the repository.</summary>
    public string OptimizerStateRelativePath { get; }

    /// <summary>Generator state relative to the repository.</summary>
    public string RandomStateRelativePath { get; }

    /// <summary>Continuation descriptor relative to the repository.</summary>
    public string ContinuationDescriptorRelativePath { get; }
}

/// <summary>
/// Binding of one state part to its bytes: the file name in its place,
/// the fingerprint of the bytes and the byte count. It is to these two numbers that the top manifest
/// of the checkpoint later refers, so that the part cannot be substituted.
/// </summary>
public sealed class RepositoryOwnedSupervisedStateFileBinding
{
    // The binding is assembled only by its own layer of names and bytes.
    internal RepositoryOwnedSupervisedStateFileBinding(
        RepositoryOwnedSupervisedStatePart part,
        string fileName,
        string sha256,
        long byteLength)
    {
        // Exactly which state part is bound.
        Part = part;
        // The file name of this part in its place.
        FileName = fileName;
        // The hash of the exact bytes of this part.
        Sha256 = sha256;
        // The number of the exact bytes of this part.
        ByteLength = byteLength;
    }

    /// <summary>State part.</summary>
    public RepositoryOwnedSupervisedStatePart Part { get; }

    /// <summary>File name of the part in its place.</summary>
    public string FileName { get; }

    /// <summary>The hash of the bytes of the part.</summary>
    public string Sha256 { get; }

    /// <summary>The number of bytes of the part.</summary>
    public long ByteLength { get; }
}

/// <summary>
/// The three bound state parts in one place: the continuation descriptor, the optimizer
/// state and the random number generator state, each with its own file
/// name, fingerprint and byte count.
/// </summary>
public sealed class RepositoryOwnedSupervisedStateFileSet
{
    // The set is assembled only by its own layer of names and bytes.
    internal RepositoryOwnedSupervisedStateFileSet(
        RepositoryOwnedSupervisedStatePlace place,
        RepositoryOwnedSupervisedStateFileBinding continuationDescriptor,
        RepositoryOwnedSupervisedStateFileBinding optimizerState,
        RepositoryOwnedSupervisedStateFileBinding randomState)
    {
        // The place whose names this set is named by.
        Place = place;
        // Binding of the continuation descriptor.
        ContinuationDescriptor = continuationDescriptor;
        // Binding of the optimizer state.
        OptimizerState = optimizerState;
        // Binding of the random number generator state.
        RandomState = randomState;
    }

    /// <summary>The place whose names the set is named by.</summary>
    public RepositoryOwnedSupervisedStatePlace Place { get; }

    /// <summary>Binding of the continuation descriptor.</summary>
    public RepositoryOwnedSupervisedStateFileBinding ContinuationDescriptor { get; }

    /// <summary>Binding of the optimizer state.</summary>
    public RepositoryOwnedSupervisedStateFileBinding OptimizerState { get; }

    /// <summary>Binding of the random number generator state.</summary>
    public RepositoryOwnedSupervisedStateFileBinding RandomState { get; }

    /// <summary>The three bindings of the set in the order of the state parts.</summary>
    public IReadOnlyList<RepositoryOwnedSupervisedStateFileBinding> Bindings
        => new[] { ContinuationDescriptor, OptimizerState, RandomState };
}

/// <summary>
/// Layer of names and bytes for the three parts of the supervised-only training continuation
/// state. It names the files in both places, returns ready bindings of fingerprint
/// and byte count for each part and checks the presented bytes against the already
/// recorded bindings.
/// </summary>
/// <remarks>
/// This layer writes nothing to disk and reads nothing from disk. Ownership of
/// the files, temporary files and atomic writing belong to the future store of
/// supervised training transactions; here there are only names, fingerprints and byte
/// counts, as is already done in the manifest of the sealed lesson set.
/// The canonical restrictions on path segments are taken from the existing training
/// artifact layout: its own slug check
/// <see cref="RepositoryOwnedTrainingArtifactLayout.ValidateSlug"/>, its own
/// model artifact root
/// <see cref="RepositoryOwnedTrainingArtifactLayout.ResolveModelArtifactRoot"/>
/// and its own checkpoint address
/// <see cref="RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress"/>;
/// reparse points are forbidden by the same common prohibition
/// <see cref="SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint"/>,
/// to which the layout itself delegates this check. That the path does not leave the root is proved
/// by reassembling it from the already verified segments.
/// The byte limits of each part are the same numbers as in the continuation descriptor: they
/// are taken from it, not introduced as a second pair.
/// </remarks>
public static class RepositoryOwnedSupervisedStateFiles
{
    /// <summary>Directory of supervised-only training transactions inside the model version.</summary>
    public const string TransactionsDirectoryName = "sft-transactions";

    /// <summary>Adapter snapshot inside its own transaction branch.</summary>
    public const string TransactionAdapterSnapshotFileName = "candidate.lora";

    /// <summary>Optimizer state inside its own transaction branch.</summary>
    public const string TransactionOptimizerStateFileName = "optimizer.bin";

    /// <summary>Random number generator state inside its own transaction branch.</summary>
    public const string TransactionRandomStateFileName = "rng.json";

    /// <summary>Continuation descriptor inside its own transaction branch.</summary>
    public const string TransactionContinuationDescriptorFileName =
        "continuation.json";

    /// <summary>Optimizer state in the canonical checkpoint branch.</summary>
    public const string PublishedOptimizerStateFileName = "sft-optimizer.bin";

    /// <summary>Generator state in the canonical checkpoint branch.</summary>
    public const string PublishedRandomStateFileName = "sft-rng.json";

    /// <summary>Continuation descriptor in the canonical checkpoint branch.</summary>
    public const string PublishedContinuationDescriptorFileName =
        "sft-continuation.json";

    /// <summary>The address of the state parts is unusable: path segments or the root.</summary>
    public const string AddressInvalidCode = "SFT_STATE_FILES_ADDRESS_INVALID";

    /// <summary>The state part is not recognised.</summary>
    public const string PartInvalidCode = "SFT_STATE_FILES_PART_INVALID";

    /// <summary>The place of the state parts is not recognised.</summary>
    public const string PlaceInvalidCode = "SFT_STATE_FILES_PLACE_INVALID";

    /// <summary>The bytes of the state part are unusable for a binding.</summary>
    public const string BytesInvalidCode = "SFT_STATE_FILES_BYTES_INVALID";

    /// <summary>The fingerprint of the presented part did not match the binding.</summary>
    public const string HashMismatchCode = "SFT_STATE_FILES_HASH_MISMATCH";

    /// <summary>The byte count of the presented part did not match the binding.</summary>
    public const string ByteLengthMismatchCode =
        "SFT_STATE_FILES_BYTE_LENGTH_MISMATCH";

    /// <summary>The set of bindings is named by the names of another place.</summary>
    public const string PlaceMismatchCode = "SFT_STATE_FILES_PLACE_MISMATCH";

    /// <summary>
    /// Names the file of one state part in one place. Short names live
    /// only in the transaction's own branch, prefixed names only in the canonical
    /// checkpoint branch; they must not be confused.
    /// </summary>
    public static OperationResult<string> GetFileName(
        RepositoryOwnedSupervisedStatePart part,
        RepositoryOwnedSupervisedStatePlace place)
        => place switch
        {
            // The transaction's own branch: three short names.
            RepositoryOwnedSupervisedStatePlace.TransactionLeaf => part switch
            {
                // Continuation descriptor inside its own branch.
                RepositoryOwnedSupervisedStatePart.ContinuationDescriptor =>
                    OperationResult<string>.Ok(
                        TransactionContinuationDescriptorFileName),
                // Optimizer state inside its own branch.
                RepositoryOwnedSupervisedStatePart.OptimizerState =>
                    OperationResult<string>.Ok(TransactionOptimizerStateFileName),
                // Generator state inside its own branch.
                RepositoryOwnedSupervisedStatePart.RandomState =>
                    OperationResult<string>.Ok(TransactionRandomStateFileName),
                // An unrecognized part does not get a name.
                _ => InvalidPart<string>(),
            },
            // The canonical checkpoint branch: three prefixed names.
            RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf => part switch
            {
                // Continuation descriptor in the canonical branch.
                RepositoryOwnedSupervisedStatePart.ContinuationDescriptor =>
                    OperationResult<string>.Ok(
                        PublishedContinuationDescriptorFileName),
                // Optimizer state in the canonical branch.
                RepositoryOwnedSupervisedStatePart.OptimizerState =>
                    OperationResult<string>.Ok(PublishedOptimizerStateFileName),
                // Generator state in the canonical branch.
                RepositoryOwnedSupervisedStatePart.RandomState =>
                    OperationResult<string>.Ok(PublishedRandomStateFileName),
                // An unrecognized part does not get a name.
                _ => InvalidPart<string>(),
            },
            // An unrecognised place gets no names.
            _ => InvalidPlace<string>(),
        };

    /// <summary>
    /// Builds the address of the supervised training transaction's own branch under
    /// <c>training-artifacts/models/{domain}/{designPattern}/{modelId}/{modelVersion}/sft-transactions/{transactionId}</c>
    /// and names the four files that this branch owns.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedTransactionLeafAddress>
        CreateTransactionLeafAddress(
            string repositoryRoot,
            string domainSlug,
            string designPatternSlug,
            string modelIdSlug,
            string modelVersion,
            string transactionId)
    {
        // The model artifact root is found by the existing training layout.
        var modelRoot = RepositoryOwnedTrainingArtifactLayout
            .ResolveModelArtifactRoot(repositoryRoot);
        if (!modelRoot.IsSuccess || modelRoot.Value is null)
        {
            // An unusable root refuses with the layout's own code.
            return modelRoot
                .MapError<RepositoryOwnedSupervisedTransactionLeafAddress>();
        }

        // The path parts are checked by exactly the same slug check as the layout's.
        if (!IsValidSlug(domainSlug)
            || !IsValidSlug(designPatternSlug)
            || !IsValidSlug(modelIdSlug)
            || !IsValidSlug(modelVersion)
            || !IsValidSlug(transactionId))
        {
            return InvalidAddress<RepositoryOwnedSupervisedTransactionLeafAddress>();
        }

        try
        {
            // The verified model artifact root of this address.
            var root = modelRoot.Value;
            // The transaction branch directory under six verified path segments.
            var leafRoot = Path.GetFullPath(Path.Combine(
                root.ModelArtifactRoot,
                domainSlug,
                designPatternSlug,
                modelIdSlug,
                modelVersion,
                TransactionsDirectoryName,
                transactionId));
            // Reassembling the path proves that the branch has gone beyond neither the model
            // artifact root nor the repository root.
            if (!IsExpectedChild(
                    root.ModelArtifactRoot,
                    leafRoot,
                    new[]
                    {
                        domainSlug,
                        designPatternSlug,
                        modelIdSlug,
                        modelVersion,
                        TransactionsDirectoryName,
                        transactionId,
                    })
                || !IsExpectedChild(
                    root.RepositoryRoot,
                    leafRoot,
                    new[]
                    {
                        "training-artifacts",
                        "models",
                        domainSlug,
                        designPatternSlug,
                        modelIdSlug,
                        modelVersion,
                        TransactionsDirectoryName,
                        transactionId,
                    }))
            {
                return InvalidAddress<
                    RepositoryOwnedSupervisedTransactionLeafAddress>();
            }

            // The four files of the branch are named by their short names.
            var adapterSnapshotPath = CombineChild(
                leafRoot,
                TransactionAdapterSnapshotFileName);
            // Optimizer state inside the branch.
            var optimizerStatePath = CombineChild(
                leafRoot,
                TransactionOptimizerStateFileName);
            // Generator state inside the branch.
            var randomStatePath = CombineChild(
                leafRoot,
                TransactionRandomStateFileName);
            // Continuation descriptor inside the branch.
            var continuationPath = CombineChild(
                leafRoot,
                TransactionContinuationDescriptorFileName);
            // Each of the four paths must result from the branch plus its own name.
            if (adapterSnapshotPath is null
                || optimizerStatePath is null
                || randomStatePath is null
                || continuationPath is null)
            {
                return InvalidAddress<
                    RepositoryOwnedSupervisedTransactionLeafAddress>();
            }

            // Reparse points are forbidden in the branch and in all four paths by the same
            // common prohibition to which the layout itself delegates the check.
            if (SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(leafRoot)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(adapterSnapshotPath)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(optimizerStatePath)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(randomStatePath)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(continuationPath))
            {
                return InvalidAddress<
                    RepositoryOwnedSupervisedTransactionLeafAddress>();
            }

            // The transaction branch address is ready: the four files are named exactly.
            return OperationResult<RepositoryOwnedSupervisedTransactionLeafAddress>
                .Ok(new RepositoryOwnedSupervisedTransactionLeafAddress(
                    root.RepositoryRoot,
                    root.ModelArtifactRoot,
                    domainSlug,
                    designPatternSlug,
                    modelIdSlug,
                    modelVersion,
                    transactionId,
                    leafRoot,
                    adapterSnapshotPath,
                    optimizerStatePath,
                    randomStatePath,
                    continuationPath,
                    ToRepositoryRelativePath(root.RepositoryRoot, leafRoot),
                    ToRepositoryRelativePath(
                        root.RepositoryRoot,
                        adapterSnapshotPath),
                    ToRepositoryRelativePath(
                        root.RepositoryRoot,
                        optimizerStatePath),
                    ToRepositoryRelativePath(root.RepositoryRoot, randomStatePath),
                    ToRepositoryRelativePath(root.RepositoryRoot, continuationPath)));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of work with the path is a rejection of the request, not an exception.
            return InvalidAddress<RepositoryOwnedSupervisedTransactionLeafAddress>();
        }
    }

    /// <summary>
    /// Names the three state parts in the canonical branch of a published
    /// checkpoint. The checkpoint address itself is built and verified by
    /// the existing training artifact layout; here only
    /// three names with the supervised training prefix are added to it.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedPublishedStateAddress>
        CreatePublishedStateAddress(
            string repositoryRoot,
            string domainSlug,
            string designPatternSlug,
            string modelIdSlug,
            string modelVersion,
            int checkpointStep)
    {
        // The checkpoint address is built by the existing training layout: it also
        // checks the path segments, the step number and any escape beyond the roots.
        var checkpoint = RepositoryOwnedTrainingArtifactLayout
            .CreateModelCheckpointAddress(
                repositoryRoot,
                domainSlug,
                designPatternSlug,
                modelIdSlug,
                modelVersion,
                checkpointStep);
        if (!checkpoint.IsSuccess || checkpoint.Value is null)
        {
            // An unusable checkpoint address refuses with its own code.
            return checkpoint
                .MapError<RepositoryOwnedSupervisedPublishedStateAddress>();
        }

        try
        {
            // The verified checkpoint address.
            var address = checkpoint.Value;
            // Optimizer state next to the weights, under a prefixed name.
            var optimizerStatePath = CombineChild(
                address.CheckpointRoot,
                PublishedOptimizerStateFileName);
            // Generator state next to the weights, under a prefixed name.
            var randomStatePath = CombineChild(
                address.CheckpointRoot,
                PublishedRandomStateFileName);
            // Continuation descriptor next to the weights, under a prefixed name.
            var continuationPath = CombineChild(
                address.CheckpointRoot,
                PublishedContinuationDescriptorFileName);
            // Each of the three paths must result from the branch plus its own name.
            if (optimizerStatePath is null
                || randomStatePath is null
                || continuationPath is null)
            {
                return InvalidAddress<
                    RepositoryOwnedSupervisedPublishedStateAddress>();
            }

            // Reparse points are forbidden in all three paths by that same general prohibition.
            if (SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(optimizerStatePath)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(randomStatePath)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(continuationPath))
            {
                return InvalidAddress<
                    RepositoryOwnedSupervisedPublishedStateAddress>();
            }

            // The address of the three parts in the canonical branch is ready.
            return OperationResult<RepositoryOwnedSupervisedPublishedStateAddress>
                .Ok(new RepositoryOwnedSupervisedPublishedStateAddress(
                    address,
                    optimizerStatePath,
                    randomStatePath,
                    continuationPath,
                    ToRepositoryRelativePath(
                        address.RepositoryRoot,
                        optimizerStatePath),
                    ToRepositoryRelativePath(
                        address.RepositoryRoot,
                        randomStatePath),
                    ToRepositoryRelativePath(
                        address.RepositoryRoot,
                        continuationPath)));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of work with the path is a rejection of the request, not an exception.
            return InvalidAddress<RepositoryOwnedSupervisedPublishedStateAddress>();
        }
    }

    /// <summary>
    /// Binds the three state parts to their bytes in the named place: computes
    /// the fingerprint and byte count of each part and puts its file name next to them.
    /// It is to these bindings that the top manifest of the checkpoint later refers.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedStateFileSet>
        BindStateFiles(
            RepositoryOwnedSupervisedStatePlace place,
            ReadOnlyMemory<byte> continuationDescriptorBytes,
            ReadOnlyMemory<byte> optimizerStateBytes,
            ReadOnlyMemory<byte> randomStateBytes)
    {
        // The place must be recognised: there is no nameless place.
        if (place is not RepositoryOwnedSupervisedStatePlace.TransactionLeaf
            and not RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf)
        {
            return InvalidPlace<RepositoryOwnedSupervisedStateFileSet>();
        }

        // The continuation descriptor is bound to its own name and its own bytes.
        var continuation = BindPart(
            RepositoryOwnedSupervisedStatePart.ContinuationDescriptor,
            place,
            continuationDescriptorBytes,
            RepositoryOwnedSupervisedContinuationState.MaximumDescriptorUtf8Bytes);
        if (!continuation.IsSuccess || continuation.Value is null)
            return continuation.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // The optimizer state is bound to its own name and its own bytes.
        var optimizer = BindPart(
            RepositoryOwnedSupervisedStatePart.OptimizerState,
            place,
            optimizerStateBytes,
            RepositoryOwnedSupervisedContinuationState.MaximumOptimizerStateBytes);
        if (!optimizer.IsSuccess || optimizer.Value is null)
            return optimizer.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // The generator state is bound to its own name and its own bytes.
        var random = BindPart(
            RepositoryOwnedSupervisedStatePart.RandomState,
            place,
            randomStateBytes,
            RepositoryOwnedSupervisedContinuationState.MaximumRandomStateBytes);
        if (!random.IsSuccess || random.Value is null)
            return random.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // The set of three bindings in the named place is ready.
        return OperationResult<RepositoryOwnedSupervisedStateFileSet>.Ok(
            new RepositoryOwnedSupervisedStateFileSet(
                place,
                continuation.Value,
                optimizer.Value,
                random.Value));
    }

    /// <summary>
    /// Checks the presented bytes of the three parts against the already recorded set
    /// of bindings. For each part the byte count is compared first, then the fingerprint,
    /// so a changed length and changed content refuse with different
    /// named codes. On success returns the number of checked parts.
    /// </summary>
    public static OperationResult<int> VerifyPresentedBytes(
        RepositoryOwnedSupervisedStateFileSet? stateFileSet,
        ReadOnlyMemory<byte> continuationDescriptorBytes,
        ReadOnlyMemory<byte> optimizerStateBytes,
        ReadOnlyMemory<byte> randomStateBytes)
    {
        // Without a set of bindings there is nothing to check, and this is a request error.
        if (stateFileSet is null)
        {
            return OperationResult<int>.Fail(
                "Проверка предъявленных байтов требует набора связок частей состояния.",
                BytesInvalidCode);
        }

        // The names of the set must be the names of its own place: otherwise the set is named
        // by the names of another place, and the top manifest would refer to the wrong files.
        var placeCheck = VerifyPlaceNames(stateFileSet);
        if (placeCheck is not null)
            return placeCheck;

        // The continuation descriptor is compared with its binding.
        var continuation = VerifyPart(
            stateFileSet.ContinuationDescriptor,
            continuationDescriptorBytes);
        if (continuation is not null)
            return continuation;

        // The optimizer state is compared with its binding.
        var optimizer = VerifyPart(stateFileSet.OptimizerState, optimizerStateBytes);
        if (optimizer is not null)
            return optimizer;

        // The generator state is compared with its binding.
        var random = VerifyPart(stateFileSet.RandomState, randomStateBytes);
        if (random is not null)
            return random;

        // All three parts agreed both in byte count and in fingerprint.
        return OperationResult<int>.Ok(stateFileSet.Bindings.Count);
    }

    // Binds one state part to its bytes in the named place.
    private static OperationResult<RepositoryOwnedSupervisedStateFileBinding>
        BindPart(
            RepositoryOwnedSupervisedStatePart part,
            RepositoryOwnedSupervisedStatePlace place,
            ReadOnlyMemory<byte> bytes,
            long maximumByteLength)
    {
        // The file name of this part in this place.
        var fileName = GetFileName(part, place);
        if (!fileName.IsSuccess || fileName.Value is null)
        {
            return fileName
                .MapError<RepositoryOwnedSupervisedStateFileBinding>();
        }

        // Empty or too large bytes of a part do not become a binding.
        if (bytes.Length <= 0 || bytes.Length > maximumByteLength)
        {
            return OperationResult<RepositoryOwnedSupervisedStateFileBinding>.Fail(
                "Байты части состояния выходят за предел своей части.",
                BytesInvalidCode);
        }

        // The binding is ready: file name, fingerprint of the bytes and byte count.
        return OperationResult<RepositoryOwnedSupervisedStateFileBinding>.Ok(
            new RepositoryOwnedSupervisedStateFileBinding(
                part,
                fileName.Value,
                Sha256Hex(bytes.Span),
                bytes.Length));
    }

    // Compares the presented bytes of one part with its binding.
    private static OperationResult<int>? VerifyPart(
        RepositoryOwnedSupervisedStateFileBinding binding,
        ReadOnlyMemory<byte> bytes)
    {
        // The number of bytes is checked before the hash, so that a different length
        // is rejected by its own code and not by the code of the hash.
        if (binding.ByteLength != bytes.Length)
        {
            return OperationResult<int>.Fail(
                $"Число байтов части «{binding.FileName}» не совпадает со связкой.",
                ByteLengthMismatchCode);
        }

        // The fingerprint is compared over the exact presented bytes.
        if (!StringComparer.Ordinal.Equals(binding.Sha256, Sha256Hex(bytes.Span)))
        {
            return OperationResult<int>.Fail(
                $"Отпечаток части «{binding.FileName}» не совпадает со связкой.",
                HashMismatchCode);
        }

        // The part agreed: no refusal.
        return null;
    }

    // Checks that all three names of the set are names of its own place.
    private static OperationResult<int>? VerifyPlaceNames(
        RepositoryOwnedSupervisedStateFileSet stateFileSet)
    {
        // Each binding of the set is checked by its own part and its own place.
        foreach (var binding in stateFileSet.Bindings)
        {
            // The name that this place gives to this part.
            var expected = GetFileName(binding.Part, stateFileSet.Place);
            // An unrecognised part or place makes the set unusable.
            if (!expected.IsSuccess || expected.Value is null)
                return expected.MapError<int>();

            // The name of the binding must match the name of its own place.
            if (!StringComparer.Ordinal.Equals(expected.Value, binding.FileName))
            {
                return OperationResult<int>.Fail(
                    $"Имя части «{binding.FileName}» принадлежит другому месту.",
                    PlaceMismatchCode);
            }
        }

        // All names of the set belong to its place: no refusal.
        return null;
    }

    // A part of the path is checked by exactly the same slug check as the artifact layout.
    private static bool IsValidSlug(string? value)
        => value is not null
           && RepositoryOwnedTrainingArtifactLayout.ValidateSlug(value);

    // Assembles the child path and proves by reassembly that it has not left
    // its directory. An unusable path returns no value.
    private static string? CombineChild(string root, string fileName)
    {
        // The full path of the child in its directory.
        var path = Path.GetFullPath(Path.Combine(root, fileName));
        // Reassembly from the directory and the name must give the same path.
        return IsExpectedChild(root, path, new[] { fileName }) ? path : null;
    }

    // Proves that the path comes out of the root by exactly the named parts.
    private static bool IsExpectedChild(
        string root,
        string candidate,
        IReadOnlyList<string> expectedSegments)
    {
        // The reassembly of the path from the root and the named parts.
        var rebuilt = root;
        // The path parts are added strictly in their own order.
        foreach (var segment in expectedSegments)
            rebuilt = Path.Combine(rebuilt, segment);
        // The assembled path must match the path under check character by character.
        return PathComparer.Equals(
            Path.GetFullPath(rebuilt),
            Path.GetFullPath(candidate));
    }

    // Converts an absolute path into a path relative to the repository.
    private static string ToRepositoryRelativePath(
        string repositoryRoot,
        string path)
        // Leaving the root is already impossible here: it is proven by the reassembly.
        => Path.GetRelativePath(repositoryRoot, path)
            .Replace(Path.DirectorySeparatorChar, '/')
            .Replace(Path.AltDirectorySeparatorChar, '/');

    // Computes the hash of a set of bytes as lowercase hexadecimal digits.
    private static string Sha256Hex(ReadOnlySpan<byte> bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // Rejection of an unfit address with its own named code.
    private static OperationResult<T> InvalidAddress<T>()
        => OperationResult<T>.Fail(
            "Адрес частей состояния обучения с учителем непригоден.",
            AddressInvalidCode);

    // Refusal of an unrecognised state part with its own named code.
    private static OperationResult<T> InvalidPart<T>()
        => OperationResult<T>.Fail(
            "Часть состояния обучения с учителем не распознана.",
            PartInvalidCode);

    // Refusal of an unrecognised place of the parts with its own named code.
    private static OperationResult<T> InvalidPlace<T>()
        => OperationResult<T>.Fail(
            "Место частей состояния обучения с учителем не распознано.",
            PlaceInvalidCode);

    // Path comparison with the same case sensitivity as the layout's.
    private static StringComparer PathComparer { get; }
        = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
}
