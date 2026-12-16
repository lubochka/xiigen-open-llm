// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Security.Cryptography;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// Owns only the open stream of the exact parent; the model is not yet created.
internal sealed class RepositoryOwnedAcceptedSupervisedParentLoadResult(
    SupervisedTrainingTransactionLeaf acceptedTransaction,
    Stream weights,
    RepositoryOwnedModelCheckpointParentIdentity parentIdentity) : IDisposable
{
    internal SupervisedTrainingTransactionLeaf AcceptedTransaction { get; } = acceptedTransaction;
    internal Stream Weights { get; } = weights;
    internal RepositoryOwnedModelCheckpointParentIdentity ParentIdentity { get; } = parentIdentity;
    public void Dispose() => Weights.Dispose();
}

/// <summary>
/// Holds a freshly opened checkpoint stream plus the manifest that was verified
/// before that stream was returned.
/// </summary>
public sealed class RepositoryOwnedModelCheckpointLoadResult : IDisposable
{
    internal RepositoryOwnedModelCheckpointLoadResult(
        RepositoryOwnedModelCheckpointManifest manifest,
        Stream weights,
        string weightsSha256,
        long weightsByteLength,
        IReadOnlyList<string> diagnostics)
    {
        Manifest = manifest;
        Weights = weights;
        WeightsSha256 = weightsSha256;
        WeightsByteLength = weightsByteLength;
        Diagnostics = diagnostics;
    }

    public RepositoryOwnedModelCheckpointManifest Manifest { get; }
    public Stream Weights { get; }
    public string WeightsSha256 { get; }
    public long WeightsByteLength { get; }
    public IReadOnlyList<string> Diagnostics { get; }

    public void Dispose()
        => Weights.Dispose();
}

/// <summary>
/// An open checkpoint of supervised-only training of contract version 3:
/// a freshly opened stream of the full model and the manifest of this checkpoint, already verified
/// before the stream was opened, together with its typed continuation.
/// </summary>
public sealed class RepositoryOwnedSupervisedModelCheckpointLoadResult : IDisposable
{
    /// <summary>Assembles the read outcome from already verified parts.</summary>
    internal RepositoryOwnedSupervisedModelCheckpointLoadResult(
        RepositoryOwnedSupervisedModelCheckpointDocument manifest,
        RepositoryOwnedSupervisedStateFileSet verifiedStateFiles,
        Stream weights,
        string weightsSha256,
        long weightsByteLength,
        IReadOnlyList<string> diagnostics)
    {
        // The verified manifest of this checkpoint.
        Manifest = manifest;
        // Bindings of the three state files by their real bytes.
        VerifiedStateFiles = verifiedStateFiles;
        // Freshly opened stream of the full model of this checkpoint.
        Weights = weights;
        // Fingerprint of the full model taken when it was freshly read.
        WeightsSha256 = weightsSha256;
        // Byte count of the full model taken when it was freshly read.
        WeightsByteLength = weightsByteLength;
        // Human-readable explanations of this discovery.
        Diagnostics = diagnostics;
    }

    /// <summary>Verified manifest of the version 3 checkpoint.</summary>
    public RepositoryOwnedSupervisedModelCheckpointDocument Manifest { get; }

    /// <summary>The bindings of the three state files over their real bytes.</summary>
    public RepositoryOwnedSupervisedStateFileSet VerifiedStateFiles { get; }

    /// <summary>Freshly opened stream of the full model.</summary>
    public Stream Weights { get; }

    /// <summary>The hash of the full model.</summary>
    public string WeightsSha256 { get; }

    /// <summary>The byte count of the full model.</summary>
    public long WeightsByteLength { get; }

    /// <summary>Explanations of the discovery of this checkpoint.</summary>
    public IReadOnlyList<string> Diagnostics { get; }

    /// <summary>Closes the stream of the full model of this checkpoint.</summary>
    public void Dispose()
        // Ownership of the stream ends together with this outcome.
        => Weights.Dispose();
}

/// <summary>
/// Finds the latest sealed, runtime-compatible common-model checkpoint inside
/// the canonical repository-owned model tree and returns a fresh weight stream.
/// </summary>
public sealed class RepositoryOwnedModelCheckpointLoader
{
    // Recovery of an accepted lesson must not roll back past someone else's publication.
    internal const string AcceptedRecoveryParentConflictCode = "SFT_CONTINUATION_PARENT_CONFLICT";
    public const string InvalidRequestErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_LOAD_REQUEST_INVALID";
    public const string NoCheckpointTreeErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_TREE_MISSING";
    public const string NoSealedCandidateErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_SEALED_CANDIDATE_MISSING";
    public const string IncompatibleCandidateErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_COMPATIBLE_CANDIDATE_MISSING";
    public const string CorruptCandidateErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_CANDIDATE_INVALID";
    public const string AmbiguousCandidateErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_CANDIDATE_AMBIGUOUS";
    public const string UnavailableErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_LOAD_UNAVAILABLE";
    public const string InitialControlCheckpointPresentErrorCode = "REPOSITORY_OWNED_MODEL_INITIAL_CONTROL_CHECKPOINT_PRESENT"; // Initial control refuses candidate presence without opening accepted payloads.
    // Refusal of the ordinary read when the latest compatible checkpoint is
    // a supervised-only training checkpoint of contract version 3. It is read by its own
    // strict reader, so the ordinary path names it by its own name and does NOT
    // replace it with an older "suitable" checkpoint of version 1 or 2.
    public const string SupervisedLoadRequiredErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_SUPERVISED_LOAD_REQUIRED";
    // Refusal of the supervised continuation read when the latest compatible checkpoint is not
    // a version 3 checkpoint: an old weights-only checkpoint does not become
    // a continuation and is not padded with empty moments.
    public const string SupervisedCandidateMissingErrorCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_SUPERVISED_CANDIDATE_MISSING";

    private const int FileBufferSize = 81920;
    private const int HashHexLength = 64;
    private const int MaximumTextLength = 256;
    private const long MaximumWeightBytes = 16L * 1024L * 1024L * 1024L;

    internal enum ImmediateStepEntryDecision
    {
        Ignore,
        CanonicalStep,
        Unsafe,
    }

    internal readonly record struct ImmediateStepEntryClassification(
        ImmediateStepEntryDecision Decision,
        int? Step)
    {
        internal static ImmediateStepEntryClassification Ignore()
            => new(ImmediateStepEntryDecision.Ignore, null);

        internal static ImmediateStepEntryClassification CanonicalStep(int step)
            => new(ImmediateStepEntryDecision.CanonicalStep, step);

        internal static ImmediateStepEntryClassification Unsafe(int? step = null)
            => new(ImmediateStepEntryDecision.Unsafe, step);
    }

    /// <summary>
    /// Loads the greatest numeric compatible sealed checkpoint for one exact
    /// domain, design pattern, model id and version. Corrupt or unsafe numeric
    /// candidates fail the whole discovery; incompatible sealed candidates are
    /// reported and skipped so an older compatible checkpoint can still resume.
    /// </summary>
    public OperationResult<RepositoryOwnedModelCheckpointLoadResult>
        LoadLatestCompatible(
            string repositoryRoot,
            string domainSlug,
            string designPatternSlug,
            string modelIdSlug,
            string modelVersion,
            RepositoryOwnedModelRuntimeCompatibility expectedCompatibility,
            bool initialOnly = false) // Ordinary callers retain sealed checkpoint loading; initial control requests discovery-only absence.
    {
        if (!RuntimeCompatibilityIsWellFormed(expectedCompatibility))
            return Invalid<RepositoryOwnedModelCheckpointLoadResult>();

        var checkpointTree = ResolveCheckpointTree(
            repositoryRoot,
            domainSlug,
            designPatternSlug,
            modelIdSlug,
            modelVersion);
        if (!checkpointTree.IsSuccess || checkpointTree.Value is null)
            return checkpointTree.MapError<RepositoryOwnedModelCheckpointLoadResult>();

        if (initialOnly) // The initial-only route never enters custody preparation, manifest reads or weight import, including after discovery races.
        { // Reuse canonical addresses and unsafe-entry classification before allowing clean initialization.
            if (!Directory.Exists(checkpointTree.Value.CheckpointsRoot)) // Only genuine missing tree can become clean cold state.
                return Failure<RepositoryOwnedModelCheckpointLoadResult>("No repository-owned checkpoint tree exists for this exact model identity.", NoCheckpointTreeErrorCode); // No checkpoint payload has been opened.
            var initialDiscovery = DiscoverImmediateStepDirectories(checkpointTree.Value); // Inspect names and filesystem metadata, never accepted manifest/DPO/weights content.
            if (!initialDiscovery.IsSuccess || initialDiscovery.Value is null) return initialDiscovery.MapError<RepositoryOwnedModelCheckpointLoadResult>(); // Unsafe or ambiguous namespaces stay fail-closed.
            return initialDiscovery.Value.Count == 0 // Candidate absence retains the existing clean-missing classification.
                ? Failure<RepositoryOwnedModelCheckpointLoadResult>("The checkpoint tree exists, but it contains no sealed checkpoint step candidates.", NoSealedCandidateErrorCode) // Empty discovery permits the existing authorized cold branch only.
                : Failure<RepositoryOwnedModelCheckpointLoadResult>("Initial control refuses an existing checkpoint candidate before opening any accepted payload.", InitialControlCheckpointPresentErrorCode); // Presence is not a claim that unread bytes are valid or corrupt.
        } // Initial-only discovery cannot fall through to accepted checkpoint loading.

        // Common candidate discovery: it recognises the contracts of versions 1
        // and 2 and the contract of version 3 in the same way, so the choice of the latest checkpoint is
        // one and the same for both read paths.
        var discovery = DiscoverCompatibleCandidates(
            checkpointTree.Value,
            domainSlug,
            designPatternSlug,
            modelIdSlug,
            modelVersion,
            expectedCompatibility);
        if (!discovery.IsSuccess || discovery.Value is null)
            return discovery.MapError<RepositoryOwnedModelCheckpointLoadResult>();

        // The latest supervised-only training checkpoint, if there is one at all.
        var latestSupervised = discovery.Value.SupervisedCompatible
            .MaxBy(static item => item.Step);
        // The latest checkpoint of contract versions 1 and 2, if there is one at all.
        var latestOrdinary = discovery.Value.SealedCompatible
            .MaxBy(static item => item.Step);
        // If the latest compatible checkpoint is a version 3 checkpoint, the ordinary read
        // names it by its own name. Silently returning an older "suitable"
        // checkpoint of version 1 or 2 is forbidden here: that would be exactly the substitution in question.
        if (latestSupervised is not null
            && (latestOrdinary is null || latestSupervised.Step > latestOrdinary.Step))
        {
            return Failure<RepositoryOwnedModelCheckpointLoadResult>(
                "The latest compatible repository-owned checkpoint is a supervised-only continuation checkpoint, which its own strict reader opens; discovery refused to fall back to an older checkpoint.",
                SupervisedLoadRequiredErrorCode);
        }

        // There are no compatible checkpoints of versions 1 and 2 at all: the former outcomes are preserved.
        if (latestOrdinary is null)
        {
            return discovery.Value.IncompatibleDiagnostics.Count != 0
                ? Failure<RepositoryOwnedModelCheckpointLoadResult>(
                    "Sealed checkpoints exist for this model identity, but none match the expected runtime compatibility. "
                    + string.Join(" ", discovery.Value.IncompatibleDiagnostics),
                    IncompatibleCandidateErrorCode)
                : Failure<RepositoryOwnedModelCheckpointLoadResult>(
                    "No sealed checkpoint candidate could be verified for this model identity.",
                    NoSealedCandidateErrorCode);
        }

        // The chosen checkpoint of contract versions 1 and 2 and its freshly verified weights.
        var selectedOrdinary = latestOrdinary;
        var reopenedWeights = OpenFreshVerifiedWeights(
            selectedOrdinary.Address,
            selectedOrdinary.OpenResult.WeightsSha256,
            selectedOrdinary.OpenResult.WeightsByteLength,
            selectedOrdinary.OpenResult.Manifest.WeightsSha256,
            selectedOrdinary.OpenResult.Manifest.WeightsByteLength);
        if (!reopenedWeights.IsSuccess || reopenedWeights.Value is null)
            return reopenedWeights.MapError<RepositoryOwnedModelCheckpointLoadResult>();

        // Discovery explanations: the incompatible candidates and the chosen checkpoint.
        var reopenedDiagnostics = discovery.Value.IncompatibleDiagnostics
            .Append(
                $"Loaded compatible sealed checkpoint step {selectedOrdinary.StepSlug}: weights were freshly reopened and hashed after manifest verification.")
            .ToArray();

        return OperationResult<RepositoryOwnedModelCheckpointLoadResult>.Ok(
            new RepositoryOwnedModelCheckpointLoadResult(
                selectedOrdinary.OpenResult.Manifest,
                reopenedWeights.Value,
                selectedOrdinary.OpenResult.WeightsSha256,
                selectedOrdinary.OpenResult.WeightsByteLength,
                reopenedDiagnostics));
    }

    /// <summary>
    /// Opens the latest compatible checkpoint of supervised-only
    /// training of contract version 3 with its own strict reader. The discovery
    /// and the choice of the latest checkpoint are the same here as in the ordinary read: a corrupted
    /// candidate fails the whole discovery, and an old weights-only checkpoint
    /// does not become a continuation.
    /// </summary>
    public OperationResult<RepositoryOwnedSupervisedModelCheckpointLoadResult>
        LoadLatestSupervisedCompatible(
            string repositoryRoot,
            string domainSlug,
            string designPatternSlug,
            string modelIdSlug,
            string modelVersion,
            RepositoryOwnedModelRuntimeCompatibility expectedCompatibility)
    {
        // An incomplete identity of the runtime environment does not become a read request.
        if (!RuntimeCompatibilityIsWellFormed(expectedCompatibility))
            return Invalid<RepositoryOwnedSupervisedModelCheckpointLoadResult>();

        // The canonical address of this model's checkpoint tree.
        var checkpointTree = ResolveCheckpointTree(
            repositoryRoot,
            domainSlug,
            designPatternSlug,
            modelIdSlug,
            modelVersion);
        if (!checkpointTree.IsSuccess || checkpointTree.Value is null)
        {
            return checkpointTree
                .MapError<RepositoryOwnedSupervisedModelCheckpointLoadResult>();
        }

        // The same common candidate discovery for both contracts.
        var discovery = DiscoverCompatibleCandidates(
            checkpointTree.Value,
            domainSlug,
            designPatternSlug,
            modelIdSlug,
            modelVersion,
            expectedCompatibility);
        if (!discovery.IsSuccess || discovery.Value is null)
        {
            return discovery
                .MapError<RepositoryOwnedSupervisedModelCheckpointLoadResult>();
        }

        // The latest checkpoints of each contract on one and the same step scale.
        var latestSupervised = discovery.Value.SupervisedCompatible
            .MaxBy(static item => item.Step);
        var latestOrdinary = discovery.Value.SealedCompatible
            .MaxBy(static item => item.Step);
        // There are no version 3 checkpoints at all, or the latest checkpoint is of version 1 or 2.
        if (latestSupervised is null
            || (latestOrdinary is not null
                && latestOrdinary.Step > latestSupervised.Step))
        {
            return Failure<RepositoryOwnedSupervisedModelCheckpointLoadResult>(
                "The latest compatible repository-owned checkpoint is not a supervised-only continuation checkpoint, so supervised resume has no verified parent here.",
                SupervisedCandidateMissingErrorCode);
        }

        // Freshly verified weights of the chosen version 3 checkpoint.
        var weights = OpenFreshVerifiedWeights(
            latestSupervised.Address,
            latestSupervised.OpenResult.WeightsSha256,
            latestSupervised.OpenResult.WeightsByteLength,
            latestSupervised.OpenResult.Manifest.PublishedWeightsSha256,
            latestSupervised.OpenResult.Manifest.PublishedWeightsByteLength);
        if (!weights.IsSuccess || weights.Value is null)
        {
            return weights
                .MapError<RepositoryOwnedSupervisedModelCheckpointLoadResult>();
        }

        // Discovery explanations: the incompatible candidates and the chosen checkpoint.
        var diagnostics = discovery.Value.IncompatibleDiagnostics
            .Append(
                $"Loaded compatible supervised-only continuation checkpoint step {latestSupervised.StepSlug}: weights were freshly reopened and hashed after strict version-three manifest verification.")
            .ToArray();

        return OperationResult<RepositoryOwnedSupervisedModelCheckpointLoadResult>.Ok(
            new RepositoryOwnedSupervisedModelCheckpointLoadResult(
                latestSupervised.OpenResult.Manifest,
                latestSupervised.OpenResult.VerifiedStateFiles,
                weights.Value,
                latestSupervised.OpenResult.WeightsSha256,
                latestSupervised.OpenResult.WeightsByteLength,
                diagnostics));
    }

    // A separate entry accepts a durable accepted bundle, not an arbitrary step
    // or path. The ordinary latest methods never get an exception for partial.
    internal OperationResult<RepositoryOwnedAcceptedSupervisedParentLoadResult>
        LoadAcceptedPublicationParent(
            SupervisedTrainingTransactionLeaf accepted,
            RepositoryOwnedModelRuntimeCompatibility expectedCompatibility)
    {
        if (!RuntimeCompatibilityIsWellFormed(expectedCompatibility))
            return Invalid<RepositoryOwnedAcceptedSupervisedParentLoadResult>();
        var reopened = new FileSupervisedTrainingTransactionStore(
            new SystemSupervisedTrainingTransactionClock()).ReopenAcceptedForPublication(accepted);
        if (!reopened.IsSuccess || reopened.Value is null)
            return reopened.MapError<RepositoryOwnedAcceptedSupervisedParentLoadResult>();
        var leaf = reopened.Value;
        var reservation = leaf.Reservation;
        var tree = ResolveCheckpointTree(leaf.Address.RepositoryRoot, reservation.DomainSlug,
            reservation.DesignPatternSlug, reservation.ModelIdSlug, reservation.ModelVersion);
        if (!tree.IsSuccess || tree.Value is null)
            return tree.MapError<RepositoryOwnedAcceptedSupervisedParentLoadResult>();
        var discovery = DiscoverCompatibleCandidates(tree.Value, reservation.DomainSlug,
            reservation.DesignPatternSlug, reservation.ModelIdSlug, reservation.ModelVersion,
            expectedCompatibility, reservation);
        if (!discovery.IsSuccess || discovery.Value is null)
            return discovery.MapError<RepositoryOwnedAcceptedSupervisedParentLoadResult>();

        // One and the same exact parent may be v1/v2 or v3. Its manifest and
        // actual weights are bound to the accepted reservation before the stream is returned.
        var ordinary = discovery.Value.SealedCompatible.MaxBy(item => item.Step);
        var supervised = discovery.Value.SupervisedCompatible.MaxBy(item => item.Step);
        var useSupervised = supervised is not null && (ordinary is null || supervised.Step > ordinary.Step);
        var address = useSupervised ? supervised!.Address : ordinary?.Address;
        var manifestHash = useSupervised ? supervised!.OpenResult.Manifest.ManifestSha256 : ordinary?.OpenResult.Manifest.ManifestSha256;
        var weightHash = useSupervised ? supervised!.OpenResult.WeightsSha256 : ordinary?.OpenResult.WeightsSha256;
        var weightLength = useSupervised ? supervised!.OpenResult.WeightsByteLength : ordinary?.OpenResult.WeightsByteLength ?? 0;
        var step = useSupervised ? supervised!.Step : ordinary?.Step;
        if (address is null || step != reservation.ParentCheckpointStep
            || !StringComparer.Ordinal.Equals(manifestHash, reservation.ParentManifestSha256)
            || !StringComparer.Ordinal.Equals(weightHash, leaf.AcceptedCandidate!.Continuation.WeightsSha256))
            return Failure<RepositoryOwnedAcceptedSupervisedParentLoadResult>(
                "Точный родитель принятого урока сместился.", AcceptedRecoveryParentConflictCode);
        var weights = OpenFreshVerifiedWeights(address, weightHash!, weightLength,
            leaf.AcceptedCandidate.Continuation.WeightsSha256, weightLength);
        if (!weights.IsSuccess || weights.Value is null)
            return weights.MapError<RepositoryOwnedAcceptedSupervisedParentLoadResult>();
        return OperationResult<RepositoryOwnedAcceptedSupervisedParentLoadResult>.Ok(
            new RepositoryOwnedAcceptedSupervisedParentLoadResult(leaf, weights.Value,
                new RepositoryOwnedModelCheckpointParentIdentity(address.ManifestRelativePath,
                    reservation.ParentCheckpointStep, weightHash!, weightLength)));
    }

    // Common candidate discovery for both contracts: each candidate first
    // names its contract, and only then is it opened by the strict reader
    // to which this contract belongs. A corrupted candidate of either contract
    // fails the whole discovery, which prevents it from being replaced by older
    // bytes.
    private static OperationResult<DiscoveredCheckpointCandidates>
        DiscoverCompatibleCandidates(
            CheckpointTreeAddress checkpointTree,
            string domainSlug,
            string designPatternSlug,
            string modelIdSlug,
            string modelVersion,
            RepositoryOwnedModelRuntimeCompatibility expectedCompatibility,
            SupervisedTrainingTransactionReservation? acceptedRecoveryReservation = null)
    {
        // WHY: latest-compatible discovery is a disk-first route. After a
        // fresh Git/LFS clone, the tree may be byte-correct but too broad for
        // strict local custody; prepare that canonical subtree once before
        // choosing any checkpoint candidate.
        var custodyContext = RepositoryOwnedTrainingArtifactCloneCustodyPreparer
            .PrepareModelAndDpoContextForStrictReaders(
                checkpointTree.ModelRoot.RepositoryRoot);
        if (!custodyContext.IsSuccess || custodyContext.Value is null)
        {
            return Failure<DiscoveredCheckpointCandidates>(
                "Repository-owned checkpoint clone custody preparation failed before latest-compatible discovery.",
                UnavailableErrorCode);
        }

        if (!Directory.Exists(checkpointTree.CheckpointsRoot))
        {
            return Failure<DiscoveredCheckpointCandidates>(
                "No repository-owned checkpoint tree exists for this exact model identity.",
                NoCheckpointTreeErrorCode);
        }

        var discovered = DiscoverImmediateStepDirectories(
            checkpointTree);
        if (!discovered.IsSuccess || discovered.Value is null)
            return discovered.MapError<DiscoveredCheckpointCandidates>();
        if (discovered.Value.Count == 0)
        {
            return Failure<DiscoveredCheckpointCandidates>(
                "The checkpoint tree exists, but it contains no sealed checkpoint step candidates.",
                NoSealedCandidateErrorCode);
        }

        var sealedCompatible = new List<OpenedCheckpointCandidate>();
        // Compatible candidates of contract version 3, on the same step scale.
        var supervisedCompatible = new List<OpenedSupervisedCheckpointCandidate>();
        var incompatibleDiagnostics = new List<string>();
        var corruptDiagnostics = new List<string>();
        foreach (var candidate in discovered.Value.OrderBy(static item => item.Step))
        {
            var address = RepositoryOwnedTrainingArtifactLayout
                .CreateModelCheckpointAddress(
                    checkpointTree.ModelRoot.RepositoryRoot,
                    domainSlug,
                    designPatternSlug,
                    modelIdSlug,
                    modelVersion,
                    candidate.Step);
            if (!address.IsSuccess || address.Value is null)
            {
                corruptDiagnostics.Add(
                    $"Rejected corrupt or invalid checkpoint step {candidate.StepSlug}: canonical address rebuild failed.");
                continue;
            }

            // Only a verified durable reservation permits its own unsealed
            // child. The sealer will compare its bytes later; a foreign step is not skipped
            // even if its runtime environment is incompatible with this model.
            if (acceptedRecoveryReservation is { } recovery
                && candidate.Step > recovery.ParentCheckpointStep)
            {
                if (candidate.Step == recovery.ChildCheckpointStep
                    && !File.Exists(address.Value.ManifestPath))
                    continue;
                return Failure<DiscoveredCheckpointCandidates>(
                    "После родителя принятого урока появилось чужое дочернее место или новая точка.",
                    candidate.Step == recovery.ChildCheckpointStep
                        ? RepositoryOwnedSupervisedModelCheckpointManifestSealer.ChildSlotConflictCode
                        : AcceptedRecoveryParentConflictCode);
            }

            // The candidate first names its contract through a cheap name probe. Only
            // contract version 3 goes to its own strict reader; everything
            // else, including an unread probe, follows the former path of versions
            // 1 and 2 with exactly the former checks and the former explanations.
            var schemaName = RepositoryOwnedSupervisedModelCheckpointManifestSealer
                .ReadManifestSchemaName(address.Value);
            if (schemaName.IsSuccess
                && StringComparer.Ordinal.Equals(
                    schemaName.Value,
                    RepositoryOwnedSupervisedModelCheckpointManifestSealer
                        .CurrentSchema))
            {
                // The version 3 manifest is opened by its own strict reader. It
                // does not call the check of the preference set manifest and does not expect it.
                var openedSupervised =
                    RepositoryOwnedSupervisedModelCheckpointManifestSealer
                        .OpenSealedSupervised(address.Value);
                if (!openedSupervised.IsSuccess || openedSupervised.Value is null)
                {
                    // A corrupted version 3 candidate fails the whole discovery
                    // just like a corrupted candidate of versions 1 and 2.
                    corruptDiagnostics.Add(
                        $"Rejected corrupt or invalid supervised-only continuation checkpoint step {candidate.StepSlug}: version-three manifest, its field order, its self hash, its state file bindings, or its weight hash did not verify ({openedSupervised.ErrorCode}).");
                    continue;
                }

                // A version 3 checkpoint incompatible by runtime environment is skipped
                // with the same explanation as an incompatible checkpoint of the former versions.
                if (!CompatibilityMatches(
                        openedSupervised.Value.Manifest.RuntimeCompatibility,
                        expectedCompatibility))
                {
                    incompatibleDiagnostics.Add(
                        $"Rejected sealed but incompatible supervised-only continuation checkpoint step {candidate.StepSlug}: runtime compatibility fingerprints or compatibility key differ.");
                    continue;
                }

                // A compatible version 3 candidate goes into its own list.
                supervisedCompatible.Add(new OpenedSupervisedCheckpointCandidate(
                    candidate.Step,
                    candidate.StepSlug,
                    address.Value,
                    openedSupervised.Value));
                continue;
            }

            var opened = RepositoryOwnedModelCheckpointManifestSealer
                .OpenSealedWithPreparedCloneCustody(
                    address.Value,
                    custodyContext.Value);
            if (!opened.IsSuccess || opened.Value is null)
            {
                corruptDiagnostics.Add(
                    $"Rejected corrupt or invalid checkpoint step {candidate.StepSlug}: sealed manifest, parent lineage, DPO manifest bytes, or weight hash did not verify.");
                continue;
            }

            if (!CompatibilityMatches(
                    opened.Value.Manifest.RuntimeCompatibility,
                    expectedCompatibility))
            {
                incompatibleDiagnostics.Add(
                    $"Rejected sealed but incompatible checkpoint step {candidate.StepSlug}: runtime compatibility fingerprints or compatibility key differ.");
                continue;
            }

            sealedCompatible.Add(new OpenedCheckpointCandidate(
                candidate.Step,
                candidate.StepSlug,
                address.Value,
                opened.Value));
        }

        if (corruptDiagnostics.Count != 0)
        {
            return Failure<DiscoveredCheckpointCandidates>(
                "At least one corrupt, incomplete, tampered, or unsafe checkpoint candidate was found; discovery failed closed without loading older bytes. "
                + string.Join(" ", corruptDiagnostics),
                CorruptCandidateErrorCode);
        }

        if (sealedCompatible.Count == 0
            && supervisedCompatible.Count == 0
            && incompatibleDiagnostics.Count != 0)
        {
            return Failure<DiscoveredCheckpointCandidates>(
                "Sealed checkpoints exist for this model identity, but none match the expected runtime compatibility. "
                + string.Join(" ", incompatibleDiagnostics),
                IncompatibleCandidateErrorCode);
        }

        if (sealedCompatible.Count == 0 && supervisedCompatible.Count == 0)
        {
            return Failure<DiscoveredCheckpointCandidates>(
                "No sealed checkpoint candidate could be verified for this model identity.",
                NoSealedCandidateErrorCode);
        }

        // The discovered and verified candidates of both contracts.
        return OperationResult<DiscoveredCheckpointCandidates>.Ok(
            new DiscoveredCheckpointCandidates(
                sealedCompatible,
                supervisedCompatible,
                incompatibleDiagnostics));
    }

    private static OperationResult<CheckpointTreeAddress> ResolveCheckpointTree(
        string repositoryRoot,
        string domainSlug,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion)
    {
        var modelRoot = RepositoryOwnedTrainingArtifactLayout
            .ResolveModelArtifactRoot(repositoryRoot);
        if (!modelRoot.IsSuccess || modelRoot.Value is null)
            return modelRoot.MapError<CheckpointTreeAddress>();

        var probe = RepositoryOwnedTrainingArtifactLayout
            .CreateModelCheckpointAddress(
                modelRoot.Value,
                domainSlug,
                designPatternSlug,
                modelIdSlug,
                modelVersion,
                1);
        if (!probe.IsSuccess || probe.Value is null)
            return Invalid<CheckpointTreeAddress>();

        var checkpointsRoot = Path.GetDirectoryName(probe.Value.CheckpointRoot);
        if (string.IsNullOrWhiteSpace(checkpointsRoot)
            || !PathsEqual(
                checkpointsRoot,
                Path.GetFullPath(Path.Combine(
                    modelRoot.Value.ModelArtifactRoot,
                    domainSlug,
                    designPatternSlug,
                    modelIdSlug,
                    modelVersion,
                    RepositoryOwnedTrainingArtifactLayout
                        .CheckpointsDirectoryName))))
        {
            return Invalid<CheckpointTreeAddress>();
        }

        return OperationResult<CheckpointTreeAddress>.Ok(
            new CheckpointTreeAddress(modelRoot.Value, checkpointsRoot));
    }

    private static OperationResult<IReadOnlyList<CheckpointStepCandidate>>
        DiscoverImmediateStepDirectories(CheckpointTreeAddress checkpointTree)
    {
        try
        {
            if (!SecureLocalFileBoundary.IsSupportedPlatform()
                || SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(
                    checkpointTree.CheckpointsRoot))
            {
                return Unavailable<IReadOnlyList<CheckpointStepCandidate>>();
            }

            var byStep = new Dictionary<int, CheckpointStepCandidate>();
            var unsafeStepEntries = new List<string>();
            foreach (var entry in new DirectoryInfo(
                         checkpointTree.CheckpointsRoot)
                         .EnumerateFileSystemInfos(
                             "*",
                             SearchOption.TopDirectoryOnly))
            {
                var classification = ClassifyImmediateStepEntry(
                    entry.Name,
                    entry.Attributes);
                if (classification.Decision
                    == ImmediateStepEntryDecision.Unsafe)
                {
                    unsafeStepEntries.Add(entry.Name);
                    continue;
                }

                if (classification.Decision
                    != ImmediateStepEntryDecision.CanonicalStep)
                {
                    continue;
                }

                var step = classification.Step.GetValueOrDefault();
                if (byStep.ContainsKey(step))
                {
                    unsafeStepEntries.Add(entry.Name);
                    continue;
                }

                byStep.Add(
                    step,
                    new CheckpointStepCandidate(step, entry.Name));
            }

            if (unsafeStepEntries.Count != 0)
            {
                return Failure<IReadOnlyList<CheckpointStepCandidate>>(
                    "The checkpoint tree contains an unsafe or duplicate numeric step representation, or an immediate reparse entry, so discovery failed closed: "
                    + string.Join(", ", unsafeStepEntries.OrderBy(static name => name, StringComparer.Ordinal)),
                    AmbiguousCandidateErrorCode);
            }

            return OperationResult<IReadOnlyList<CheckpointStepCandidate>>.Ok(
                byStep.Values
                    .OrderBy(static item => item.Step)
                    .ToArray());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return Unavailable<IReadOnlyList<CheckpointStepCandidate>>();
        }
    }

    internal static ImmediateStepEntryClassification ClassifyImmediateStepEntry(
        string name,
        FileAttributes attributes)
    {
        var hasCanonicalStepSlug = RepositoryOwnedTrainingArtifactLayout
            .TryParseModelCheckpointStepSlug(name, out var step);
        if ((attributes & FileAttributes.ReparsePoint) != 0)
            return ImmediateStepEntryClassification.Unsafe(
                hasCanonicalStepSlug ? step : null);

        if (hasCanonicalStepSlug)
        {
            if ((attributes & FileAttributes.Directory) == 0
                || HasUnsafeStepAttributes(attributes))
            {
                return ImmediateStepEntryClassification.Unsafe(step);
            }

            return ImmediateStepEntryClassification.CanonicalStep(step);
        }

        if (LooksLikeNumericStepName(name))
            return ImmediateStepEntryClassification.Unsafe();

        if (ShouldIgnoreEntry(name, attributes))
            return ImmediateStepEntryClassification.Ignore();

        return ImmediateStepEntryClassification.Ignore();
    }

    // Reopens and rehashes the weights of the chosen checkpoint. Two
    // expected fingerprints and two expected lengths arrive as separate values:
    // one set was taken when the checkpoint was opened, the other is declared by its manifest. Both must
    // agree with what is read now; this is the former double comparison,
    // equally suitable for the contracts of versions 1 and 2 and for the contract of version 3.
    private static OperationResult<Stream> OpenFreshVerifiedWeights(
        RepositoryOwnedModelCheckpointAddress address,
        string openedWeightsSha256,
        long openedWeightsByteLength,
        string manifestWeightsSha256,
        long manifestWeightsByteLength)
    {
        FileStream? stream = null;
        try
        {
            if (!SecureLocalFileBoundary.IsSupportedPlatform()
                || SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(
                    address.WeightsPath)
                || !File.Exists(address.WeightsPath))
            {
                return InvalidStream(stream);
            }

            stream = new FileStream(
                address.WeightsPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                FileBufferSize,
                FileOptions.SequentialScan);
            if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                    stream.SafeFileHandle,
                    address.WeightsPath))
            {
                return InvalidStream(stream);
            }

            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[FileBufferSize];
            long total = 0;
            while (true)
            {
                var read = stream.Read(buffer, 0, buffer.Length);
                if (read == 0)
                    break;

                if (read > MaximumWeightBytes - total)
                    return InvalidStream(stream);

                total += read;
                hash.AppendData(buffer.AsSpan(0, read));
            }

            var sha256 = Convert.ToHexString(hash.GetHashAndReset())
                .ToLowerInvariant();
            if (total <= 0
                || total != openedWeightsByteLength
                || total != manifestWeightsByteLength
                || !StringComparer.Ordinal.Equals(sha256, openedWeightsSha256)
                || !StringComparer.Ordinal.Equals(
                    sha256,
                    manifestWeightsSha256)
                || !SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                    stream.SafeFileHandle,
                    address.WeightsPath)
                || SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(
                    address.WeightsPath)
                || !stream.CanSeek)
            {
                return InvalidStream(stream);
            }

            stream.Position = 0;
            var owned = stream;
            stream = null;
            return OperationResult<Stream>.Ok(owned);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return UnavailableStream(stream);
        }
    }

    private static bool CompatibilityMatches(
        RepositoryOwnedModelRuntimeCompatibility actual,
        RepositoryOwnedModelRuntimeCompatibility expected)
        => StringComparer.Ordinal.Equals(actual.ConfigSha256, expected.ConfigSha256)
           && StringComparer.Ordinal.Equals(
               actual.TopologySha256,
               expected.TopologySha256)
           && StringComparer.Ordinal.Equals(
               actual.TokenizerSha256,
               expected.TokenizerSha256)
           && StringComparer.Ordinal.Equals(
               actual.TrainerSha256,
               expected.TrainerSha256)
           && StringComparer.Ordinal.Equals(actual.SchemaSha256, expected.SchemaSha256)
           && StringComparer.Ordinal.Equals(
               actual.CompatibilityKey,
               expected.CompatibilityKey);

    private static bool RuntimeCompatibilityIsWellFormed(
        RepositoryOwnedModelRuntimeCompatibility? compatibility)
        => compatibility is not null
           && IsCanonicalSha256Hex(compatibility.ConfigSha256)
           && IsCanonicalSha256Hex(compatibility.TopologySha256)
           && IsCanonicalSha256Hex(compatibility.TokenizerSha256)
           && IsCanonicalSha256Hex(compatibility.TrainerSha256)
           && IsCanonicalSha256Hex(compatibility.SchemaSha256)
           && IsSafeToken(compatibility.CompatibilityKey);

    private static bool ShouldIgnoreEntry(
        string name,
        FileAttributes attributes)
        => name.StartsWith(".", StringComparison.Ordinal)
           || name.EndsWith(".tmp", StringComparison.Ordinal)
           || (attributes & FileAttributes.Hidden) != 0
           || (attributes & FileAttributes.System) != 0
           || (attributes & FileAttributes.Temporary) != 0;

    private static bool HasUnsafeStepAttributes(FileAttributes attributes)
        => (attributes & FileAttributes.Hidden) != 0
           || (attributes & FileAttributes.System) != 0
           || (attributes & FileAttributes.Temporary) != 0;

    private static bool LooksLikeNumericStepName(string value)
        => value.Length != 0
           && value.All(static character => character is >= '0' and <= '9');

    private static bool IsCanonicalSha256Hex(string? value)
        => value is { Length: HashHexLength }
           && value.All(static character => character is >= '0' and <= '9'
               or >= 'a' and <= 'f');

    private static bool IsSafeToken(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && value.Length <= MaximumTextLength
           && StringComparer.Ordinal.Equals(value, value.Trim())
           && value.All(static character =>
               character is >= 'a' and <= 'z'
               || character is >= '0' and <= '9'
               || character is '-' or '_' or '.');

    private static bool PathsEqual(string first, string second)
        => string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
            OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal);

    private static OperationResult<T> Invalid<T>()
        => Failure<T>(
            "Repository-owned model checkpoint load request is invalid.",
            InvalidRequestErrorCode);

    private static OperationResult<T> Failure<T>(string message, string code)
        => OperationResult<T>.Fail(message, code);

    private static OperationResult<T> Unavailable<T>()
        => Failure<T>(
            "Repository-owned model checkpoint load storage is unavailable.",
            UnavailableErrorCode);

    private static OperationResult<Stream> InvalidStream(Stream? stream)
    {
        stream?.Dispose();
        return Failure<Stream>(
            "Selected repository-owned checkpoint weights failed fresh read verification.",
            CorruptCandidateErrorCode);
    }

    private static OperationResult<Stream> UnavailableStream(Stream? stream)
    {
        stream?.Dispose();
        return Unavailable<Stream>();
    }

    private sealed record CheckpointTreeAddress(
        RepositoryOwnedModelArtifactRoot ModelRoot,
        string CheckpointsRoot);

    private sealed record CheckpointStepCandidate(int Step, string StepSlug);

    private sealed record OpenedCheckpointCandidate(
        int Step,
        string StepSlug,
        RepositoryOwnedModelCheckpointAddress Address,
        RepositoryOwnedModelCheckpointOpenResult OpenResult);

    // One verified candidate of contract version 3 on the same step scale.
    private sealed record OpenedSupervisedCheckpointCandidate(
        int Step,
        string StepSlug,
        RepositoryOwnedModelCheckpointAddress Address,
        RepositoryOwnedSupervisedModelCheckpointOpenResult OpenResult);

    // The result of the common discovery: the verified candidates of both contracts and
    // explanations about the candidates skipped because of the runtime environment.
    private sealed record DiscoveredCheckpointCandidates(
        IReadOnlyList<OpenedCheckpointCandidate> SealedCompatible,
        IReadOnlyList<OpenedSupervisedCheckpointCandidate> SupervisedCompatible,
        IReadOnlyList<string> IncompatibleDiagnostics);
}
