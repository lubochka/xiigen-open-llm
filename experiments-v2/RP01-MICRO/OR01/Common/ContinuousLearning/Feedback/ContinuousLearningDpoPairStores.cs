// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

/// <summary>Creates durable DPO pair stores behind the public <see cref="IDpoPairStore"/> contract.</summary>
public static class ContinuousLearningDpoPairStores
{
    /// <summary>
    /// Creates a file-backed store at a checked repository-owned DPO address.
    /// </summary>
    public static IDpoPairStore CreateFileStore(
        RepositoryOwnedDpoDatasetAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!RepositoryOwnedTrainingArtifactLayout.IsValidDpoDatasetAddress(
                address))
        {
            throw new ArgumentException(
                "Repository-owned DPO dataset address is invalid.",
                nameof(address));
        }

        PrepareRepositoryOwnedDpoCustody(address);

        // WHY: callers that already selected a domain/pattern/version should
        // write the pair files under that immutable dataset's pairs directory,
        // while FileDpoPairStore keeps the existing transaction and replay code.
        return new FileDpoPairStore(address.PairStoreRoot);
    }

    /// <summary>
    /// Creates a bounded file-backed store at a checked repository-owned DPO address.
    /// </summary>
    public static IDpoPairStore CreateFileStore(
        RepositoryOwnedDpoDatasetAddress address,
        int maximumRecordCount)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!RepositoryOwnedTrainingArtifactLayout.IsValidDpoDatasetAddress(
                address))
        {
            throw new ArgumentException(
                "Repository-owned DPO dataset address is invalid.",
                nameof(address));
        }

        PrepareRepositoryOwnedDpoCustody(address);

        // WHY: this overload keeps old capacity tests and new repo-owned
        // callers on the same implementation instead of forking serialization.
        return new FileDpoPairStore(address.PairStoreRoot, maximumRecordCount);
    }

    private static void PrepareRepositoryOwnedDpoCustody(
        RepositoryOwnedDpoDatasetAddress address)
    {
        var custodyContext = RepositoryOwnedTrainingArtifactCloneCustodyPreparer
            .PrepareDpoContextForStrictReaders(address.RepositoryRoot);
        if (custodyContext.IsSuccess
            && custodyContext.Value is not null
            && custodyContext.Value.CoversDpoRoot(address.RepositoryRoot))
        {
            return;
        }

        // WHY: the repository factory accepts only an already validated address, but
        // after Git clone, Linux may return a safe path form with broad
        // mode bits. Tighten only the canonical DPO root through the existing
        // no-follow preparer; an arbitrary string-root remains subject to
        // strict fail-closed FileDpoPairStore checks without automatic chmod.
        var reason = custodyContext.IsSuccess
            ? "prepared context did not cover the DPO root"
            : custodyContext.ErrorCode ?? "unknown custody preparation error";
        throw new InvalidOperationException(
            "Repository-owned DPO pair-store custody could not be established: " +
            reason + ".");
    }

    internal static IDpoPairStore CreateFileStoreWithPreparedRepositoryOwnedDpoCustody(
        RepositoryOwnedDpoDatasetAddress address,
        RepositoryOwnedTrainingArtifactCloneCustodyPreparer.PreparedContext
            custodyContext)
    {
        ArgumentNullException.ThrowIfNull(address);
        ArgumentNullException.ThrowIfNull(custodyContext);
        if (!RepositoryOwnedTrainingArtifactLayout.IsValidDpoDatasetAddress(
                address))
        {
            throw new ArgumentException(
                "Repository-owned DPO dataset address is invalid.",
                nameof(address));
        }

        if (!custodyContext.CoversDpoRoot(address.RepositoryRoot))
        {
            throw new InvalidOperationException(
                "Prepared repository-owned DPO custody context does not cover " +
                "the requested repository root.");
        }

        // WHY: within a manifest-operation, DPO custody has already been completed
        // once at the public boundary. Traversing the clone-tree again here is incorrect:
        // it is observed again as root preparation, may touch
        // chmod again, and blurs the invariant "one public operation - one custody
        // prepare". The opaque PreparedContext proves the same canonical DPO root.
        return new FileDpoPairStore(address.PairStoreRoot);
    }

    /// <summary>
    /// Creates a file-backed store rooted at <paramref name="storageRoot"/>.
    /// Persistence and readback failures are returned through <see cref="AgentInfrastructure.OperationResult{T}"/>.
    /// </summary>
    public static IDpoPairStore CreateFileStore(string? storageRoot)
        => new FileDpoPairStore(storageRoot);

    /// <summary>
    /// Creates a bounded file-backed store rooted at <paramref name="storageRoot"/>.
    /// Persistence and readback failures are returned through <see cref="AgentInfrastructure.OperationResult{T}"/>.
    /// </summary>
    public static IDpoPairStore CreateFileStore(
        string? storageRoot,
        int maximumRecordCount)
        => new FileDpoPairStore(storageRoot, maximumRecordCount);
}
