// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// The framing of the training material: how the prompt and the response are joined
/// into one sequence before training. The framing is named here and not derived from
/// the data, because it goes into the identity of the training continuation.
/// </summary>
public enum RepositoryOwnedSupervisedMaterialFraming
{
    /// <summary>
    /// The prompt, then one line feed, then the response. This is exactly the join
    /// that the product already encodes today, which is why it stays the zero
    /// value: a forgotten field means the former framing, not a new one.
    /// </summary>
    PromptLineFeedResponse = 0,
}

/// <summary>
/// The only root in the repository where the sealed supervised lesson datasets
/// live. This is not the root of the preference transaction lesson dataset.
/// </summary>
public sealed class RepositoryOwnedSupervisedDatasetRoot
{
    // The dataset root is assembled only by this file's own layout.
    internal RepositoryOwnedSupervisedDatasetRoot(
        string repositoryRoot,
        string supervisedDatasetRoot,
        string supervisedDatasetRootRelativePath)
    {
        // The canonical repository root, verified by the existing layout.
        RepositoryRoot = repositoryRoot;
        // The absolute root of the supervised lesson datasets.
        SupervisedDatasetRoot = supervisedDatasetRoot;
        // The same root relative to the repository, for reports and manifests.
        SupervisedDatasetRootRelativePath = supervisedDatasetRootRelativePath;
    }

    /// <summary>The canonical repository root.</summary>
    public string RepositoryRoot { get; }

    /// <summary>The absolute root of the supervised lesson datasets.</summary>
    public string SupervisedDatasetRoot { get; }

    /// <summary>The dataset root relative to the repository.</summary>
    public string SupervisedDatasetRootRelativePath { get; }
}

/// <summary>
/// The address of one immutable supervised lesson dataset: the manifest and the
/// lesson row file beside it, under the canonical path parts domain, design
/// pattern, dataset version.
/// </summary>
public sealed class RepositoryOwnedSupervisedDatasetAddress
{
    // The address is assembled only after all the checks of the path parts.
    internal RepositoryOwnedSupervisedDatasetAddress(
        string repositoryRoot,
        string supervisedDatasetRoot,
        string domainSlug,
        string designPatternSlug,
        string datasetVersion,
        string datasetRoot,
        string manifestPath,
        string lessonsPath,
        string datasetRootRelativePath,
        string manifestRelativePath,
        string lessonsRelativePath)
    {
        // The canonical repository root of this address.
        RepositoryRoot = repositoryRoot;
        // The root of the supervised lesson datasets.
        SupervisedDatasetRoot = supervisedDatasetRoot;
        // The domain of the dataset as a verified path part.
        DomainSlug = domainSlug;
        // The design pattern as a verified path part.
        DesignPatternSlug = designPatternSlug;
        // The dataset version as a verified path part.
        DatasetVersion = datasetVersion;
        // The absolute root of the dataset itself.
        DatasetRoot = datasetRoot;
        // The absolute path of the dataset manifest.
        ManifestPath = manifestPath;
        // The absolute path of the lesson row file beside the manifest.
        LessonsPath = lessonsPath;
        // The dataset root relative to the repository.
        DatasetRootRelativePath = datasetRootRelativePath;
        // The manifest relative to the repository.
        ManifestRelativePath = manifestRelativePath;
        // The lesson row file relative to the repository.
        LessonsRelativePath = lessonsRelativePath;
    }

    /// <summary>The canonical repository root.</summary>
    public string RepositoryRoot { get; }

    /// <summary>The root of the supervised lesson datasets.</summary>
    public string SupervisedDatasetRoot { get; }

    /// <summary>The domain of the dataset.</summary>
    public string DomainSlug { get; }

    /// <summary>The design pattern of the dataset.</summary>
    public string DesignPatternSlug { get; }

    /// <summary>The dataset version.</summary>
    public string DatasetVersion { get; }

    /// <summary>The absolute root of the dataset.</summary>
    public string DatasetRoot { get; }

    /// <summary>The absolute path of the dataset manifest.</summary>
    public string ManifestPath { get; }

    /// <summary>The absolute path of the lesson row file.</summary>
    public string LessonsPath { get; }

    /// <summary>The dataset root relative to the repository.</summary>
    public string DatasetRootRelativePath { get; }

    /// <summary>The dataset manifest relative to the repository.</summary>
    public string ManifestRelativePath { get; }

    /// <summary>The lesson row file relative to the repository.</summary>
    public string LessonsRelativePath { get; }
}

/// <summary>
/// One sealed lesson row: the pinned number, the lesson itself and the hash of its
/// content. The hash is computed by the existing supervised training admission,
/// which is why the sealed dataset yields exactly the values that the admission
/// expects in the configuration owner's grant.
/// </summary>
public sealed class RepositoryOwnedSupervisedSealedLesson
{
    // A sealed row is immutable: its fields are set once.
    internal RepositoryOwnedSupervisedSealedLesson(
        string rowId,
        TrainingExample lesson,
        string contentSha256,
        int lessonOrder)
    {
        // The pinned row number in the training order of the dataset.
        RowId = rowId;
        // The lesson itself: prompt, response, domain, weight, capture time and source.
        Lesson = lesson;
        // The hash of the lesson fields, computed by the existing admission.
        ContentSha256 = contentSha256;
        // The place of the row in the training order, from zero.
        LessonOrder = lessonOrder;
    }

    /// <summary>The pinned row number.</summary>
    public string RowId { get; }

    /// <summary>The lesson itself, unchanged.</summary>
    public TrainingExample Lesson { get; }

    /// <summary>The hash of the lesson fields.</summary>
    public string ContentSha256 { get; }

    /// <summary>The place of the row in the training order of the dataset.</summary>
    public int LessonOrder { get; }
}

/// <summary>
/// The manifest of a sealed lesson dataset. It pins down the bytes and the hash of
/// the row file, the row count, the source provenance manifest, the material
/// framing, the target mode and the immutable sequence of row numbers.
/// </summary>
/// <remarks>
/// There is no cursor in the manifest and there cannot be one. The expected and the
/// next cursor belong to the configuration owner's grant and to the training
/// transaction candidate: the sealed dataset is not rewritten as the rows advance,
/// otherwise its hash would stop identifying unchanged material.
/// </remarks>
public sealed class RepositoryOwnedSupervisedDatasetManifestDocument
{
    // The manifest is assembled only after all of its fields are checked.
    internal RepositoryOwnedSupervisedDatasetManifestDocument(
        string schemaVersion,
        string domainSlug,
        string designPatternSlug,
        string datasetVersion,
        string lessonsFileName,
        long lessonsFileByteLength,
        string lessonsFileSha256,
        int lessonRowCount,
        RepositoryOwnedSupervisedMaterialFraming materialFraming,
        SupervisedTargetMode targetMode,
        IReadOnlyList<string> orderedRowIds,
        TrainingSourceManifest sourceManifest)
    {
        // The manifest version name: it separates this manifest from the neighbouring datasets.
        SchemaVersion = schemaVersion;
        // The domain of the dataset.
        DomainSlug = domainSlug;
        // The design pattern of the dataset.
        DesignPatternSlug = designPatternSlug;
        // The dataset version.
        DatasetVersion = datasetVersion;
        // The name of the lesson row file beside the manifest.
        LessonsFileName = lessonsFileName;
        // The byte count of the lesson row file.
        LessonsFileByteLength = lessonsFileByteLength;
        // The hash of the lesson row file in full.
        LessonsFileSha256 = lessonsFileSha256;
        // The count of lesson rows in the file.
        LessonRowCount = lessonRowCount;
        // The material framing that went into the identity of the dataset.
        MaterialFraming = materialFraming;
        // The target mode that went into the identity of the dataset.
        TargetMode = targetMode;
        // The immutable sequence of row numbers in the training order.
        OrderedRowIds = orderedRowIds;
        // The source provenance manifest of all the rows of the dataset.
        SourceManifest = sourceManifest;
    }

    /// <summary>The version name of the dataset manifest.</summary>
    public string SchemaVersion { get; }

    /// <summary>The domain of the dataset.</summary>
    public string DomainSlug { get; }

    /// <summary>The design pattern of the dataset.</summary>
    public string DesignPatternSlug { get; }

    /// <summary>The dataset version.</summary>
    public string DatasetVersion { get; }

    /// <summary>The name of the lesson row file.</summary>
    public string LessonsFileName { get; }

    /// <summary>The byte count of the lesson row file.</summary>
    public long LessonsFileByteLength { get; }

    /// <summary>The hash of the lesson row file.</summary>
    public string LessonsFileSha256 { get; }

    /// <summary>The count of lesson rows.</summary>
    public int LessonRowCount { get; }

    /// <summary>The material framing.</summary>
    public RepositoryOwnedSupervisedMaterialFraming MaterialFraming { get; }

    /// <summary>The target mode of the training.</summary>
    public SupervisedTargetMode TargetMode { get; }

    /// <summary>The immutable sequence of row numbers.</summary>
    public IReadOnlyList<string> OrderedRowIds { get; }

    /// <summary>The source provenance manifest of the dataset rows.</summary>
    public TrainingSourceManifest SourceManifest { get; }
}

/// <summary>
/// The sealed lesson dataset in full: the address, the manifest, the hash of the
/// manifest, the exact bytes of both files and the lesson rows in the training
/// order. Sealing and the strict read return one and the same shape, which is why
/// the written and the read dataset are compared field by field.
/// </summary>
public sealed class RepositoryOwnedSupervisedSealedDataset
{
    // The sealed dataset is assembled once, after all the checks.
    internal RepositoryOwnedSupervisedSealedDataset(
        RepositoryOwnedSupervisedDatasetAddress address,
        RepositoryOwnedSupervisedDatasetManifestDocument manifest,
        string manifestSha256,
        ReadOnlyMemory<byte> manifestUtf8Bytes,
        ReadOnlyMemory<byte> lessonsUtf8Bytes,
        IReadOnlyList<RepositoryOwnedSupervisedSealedLesson> lessons)
    {
        // The address of the dataset in the repository.
        Address = address;
        // The manifest of the dataset.
        Manifest = manifest;
        // The hash of the manifest: it is exactly what the configuration owner's grant names.
        ManifestSha256 = manifestSha256;
        // The canonical bytes of the manifest, fit for writing to disk as they are.
        ManifestUtf8Bytes = manifestUtf8Bytes;
        // The canonical bytes of the lesson row file.
        LessonsUtf8Bytes = lessonsUtf8Bytes;
        // The lesson rows in the training order of the dataset.
        Lessons = lessons;
    }

    /// <summary>The address of the dataset.</summary>
    public RepositoryOwnedSupervisedDatasetAddress Address { get; }

    /// <summary>The manifest of the dataset.</summary>
    public RepositoryOwnedSupervisedDatasetManifestDocument Manifest { get; }

    /// <summary>The hash of the dataset manifest.</summary>
    public string ManifestSha256 { get; }

    /// <summary>The canonical bytes of the manifest.</summary>
    public ReadOnlyMemory<byte> ManifestUtf8Bytes { get; }

    /// <summary>The canonical bytes of the lesson row file.</summary>
    public ReadOnlyMemory<byte> LessonsUtf8Bytes { get; }

    /// <summary>The lesson rows in the training order.</summary>
    public IReadOnlyList<RepositoryOwnedSupervisedSealedLesson> Lessons { get; }

    /// <summary>How many lesson rows the dataset contains.</summary>
    public int LessonCount => Lessons.Count;
}

/// <summary>
/// The own typed address, sealing and strict read of the supervised lesson
/// dataset at the path
/// <c>training-data/sft/{domain}/{designPattern}/{datasetVersion}</c>: the manifest
/// <c>manifest.json</c> and the row file <c>lessons.jsonl</c> beside it.
/// </summary>
/// <remarks>
/// This is not the lesson dataset of the preference transaction: its root, its
/// manifest version name and its strict reader are its own. The canonical
/// restrictions on the path parts are taken from the existing training artifact layout: its own slug check
/// <see cref="RepositoryOwnedTrainingArtifactLayout.ValidateSlug"/>, its own
/// canonicalization of the repository root through
/// <see cref="RepositoryOwnedTrainingArtifactLayout.ResolveDpoArtifactRoot"/>
/// (the mandatory project identification files, an absolute path, the absence of
/// reparse points) and that same general prohibition of reparse points
/// <see cref="SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint"/>,
/// to which the layout itself delegates this check. There are no parallel rules of
/// its own for the slug, the root and reparse points here; leaving the root is proven
/// by reassembling the path from the already verified parts, exactly as the layout
/// itself does when it parses its own roots.
/// The content hash of every row is computed by the existing
/// <see cref="RepositoryOwnedSupervisedTrainingAdmission.ComputeLessonContentSha256"/>,
/// and not by a new count: this is exactly the seam between the dataset on disk and
/// the configuration owner's grant. This slice creates neither a server entry point,
/// nor a coordinator, nor a new training transaction method, nor a transaction store,
/// nor an optimizer state, nor a checkpoint publication. Writing the files to
/// disk belongs to the future store: here sealing hands over the ready
/// bytes, while the strict read accepts the presented bytes.
/// </remarks>
public static class RepositoryOwnedSupervisedDatasetManifest
{
    /// <summary>
    /// The version name of the hash of this manifest. It is deliberately its own: the
    /// version names of the preference transaction lesson dataset and of the executable
    /// admission dataset are not renamed and keep their values.
    /// </summary>
    public const string ManifestVersionName =
        "xiigen.supervised-only-dataset-manifest.v1";

    /// <summary>The root of the supervised lesson datasets relative to the repository.</summary>
    public const string SupervisedDatasetRootRelativePath = "training-data/sft";

    /// <summary>The name of the dataset manifest.</summary>
    public const string ManifestFileName = "manifest.json";

    /// <summary>The name of the lesson row file beside the manifest.</summary>
    public const string LessonsFileName = "lessons.jsonl";

    /// <summary>The dataset address is unfit: the path parts or the root are not canonical.</summary>
    public const string AddressInvalidCode = "SFT_DATASET_ADDRESS_INVALID";

    /// <summary>The presented lesson rows are unfit for sealing.</summary>
    public const string LessonsInvalidCode = "SFT_DATASET_LESSONS_INVALID";

    /// <summary>A row number repeats: the training order became ambiguous.</summary>
    public const string RowIdDuplicateCode = "SFT_DATASET_ROW_ID_DUPLICATE";

    /// <summary>The row source is unfit as a canonical source.</summary>
    public const string RowSourceInvalidCode = "SFT_DATASET_ROW_SOURCE_INVALID";

    /// <summary>The material framing is not recognized or did not match the expected one.</summary>
    public const string FramingMismatchCode = "SFT_DATASET_FRAMING_MISMATCH";

    /// <summary>The target mode is not recognized or did not match the expected one.</summary>
    public const string TargetModeMismatchCode = "SFT_DATASET_TARGET_MODE_MISMATCH";

    /// <summary>The dataset manifest is unfit: the parse, the fields or the version name.</summary>
    public const string ManifestInvalidCode = "SFT_DATASET_MANIFEST_INVALID";

    /// <summary>There is a cursor in the manifest: it belongs to the grant and the candidate.</summary>
    public const string ManifestCursorForbiddenCode =
        "SFT_DATASET_MANIFEST_CURSOR_FORBIDDEN";

    /// <summary>There is an unknown field in the manifest: the strict read does not accept it.</summary>
    public const string ManifestUnknownPropertyCode =
        "SFT_DATASET_MANIFEST_UNKNOWN_PROPERTY";

    /// <summary>The byte count of the lesson row file did not match the manifest.</summary>
    public const string LessonsByteLengthMismatchCode =
        "SFT_DATASET_LESSONS_BYTE_LENGTH_MISMATCH";

    /// <summary>The hash of the lesson row file did not match the manifest.</summary>
    public const string LessonsHashMismatchCode =
        "SFT_DATASET_LESSONS_HASH_MISMATCH";

    /// <summary>The count of lesson rows did not match the manifest.</summary>
    public const string RowCountMismatchCode = "SFT_DATASET_ROW_COUNT_MISMATCH";

    /// <summary>The order of the row numbers did not match the manifest.</summary>
    public const string RowOrderMismatchCode = "SFT_DATASET_ROW_ORDER_MISMATCH";

    /// <summary>The hash of the manifest cannot be computed.</summary>
    public const string ManifestDigestInvalidCode =
        "SFT_DATASET_MANIFEST_DIGEST_INVALID";

    // The framing name prompt, line feed, response in canonical text.
    private const string PromptLineFeedResponseFramingName =
        "prompt-linefeed-response";

    // The target mode name for all shifted targets in canonical text.
    private const string AllTargetsModeName = "AllTargets";

    // The target mode name for the response only in canonical text.
    private const string ResponseTargetsModeName = "ResponseTargets";

    // The upper limit of the row count: the same as in the trainer's training set snapshot.
    private const int MaximumLessonRowCount = 100_000;

    // The upper limit of text in the hash: the same as in the hash of the trainer's dataset.
    private const long MaximumManifestUtf8Bytes = 64L * 1024L * 1024L;

    // The upper limit of the lesson row file bytes during the strict read.
    private const long MaximumLessonsFileBytes = 64L * 1024L * 1024L;

    // The nesting limit of the manifest: the manifest is flat, there is nothing deeper than its fields.
    private const int ManifestJsonMaxDepth = 8;

    // The manifest field names in canonical order: both the write and the read follow them.
    private const string SchemaVersionProperty = "schemaVersion";
    private const string DomainProperty = "domain";
    private const string DesignPatternProperty = "designPattern";
    private const string DatasetVersionProperty = "datasetVersion";
    private const string LessonsFileNameProperty = "lessonsFileName";
    private const string LessonsFileByteLengthProperty = "lessonsFileByteLength";
    private const string LessonsFileSha256Property = "lessonsFileSha256";
    private const string LessonRowCountProperty = "lessonRowCount";
    private const string MaterialFramingProperty = "materialFraming";
    private const string TargetModeProperty = "targetMode";
    private const string OrderedRowIdsProperty = "orderedRowIds";
    private const string SourceManifestProperty = "sourceManifest";
    private const string SourceIdsProperty = "sourceIds";
    private const string Sha256Property = "sha256";

    // The field names of one lesson row in the canonical order of the row file.
    private const string RowIdProperty = "rowId";
    private const string PromptProperty = "prompt";
    private const string ResponseProperty = "response";
    private const string WeightProperty = "weight";
    private const string CapturedAtProperty = "capturedAt";
    private const string SourceIdProperty = "sourceId";

    // Strict parsing of the manifest: no comments, no trailing commas, flat.
    private static readonly JsonDocumentOptions ManifestJsonDocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = ManifestJsonMaxDepth,
    };

    /// <summary>
    /// Finds the root of the supervised lesson datasets in the repository. The
    /// canonicalization of the repository root is taken from the existing training
    /// artifact layout, which is why the mandatory project identification files, the
    /// absolute path and the prohibition of reparse points are checked by its own rules.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedDatasetRoot>
        ResolveSupervisedDatasetRoot(string repositoryRoot)
    {
        // The repository root is canonicalized by the neighbouring layout of the same
        // owner: its root of the preference transaction datasets lies in the same training-data.
        var canonicalRoot = RepositoryOwnedTrainingArtifactLayout
            .ResolveDpoArtifactRoot(repositoryRoot);
        if (!canonicalRoot.IsSuccess || canonicalRoot.Value is null)
        {
            // An unfit repository root rejects with its own layout code.
            return canonicalRoot
                .MapError<RepositoryOwnedSupervisedDatasetRoot>();
        }

        try
        {
            // The canonical repository root, already verified by the layout.
            var resolvedRepositoryRoot = canonicalRoot.Value.RepositoryRoot;
            // The root of the supervised lesson datasets: its own, beside the transaction dataset.
            var supervisedRoot = Path.GetFullPath(Path.Combine(
                resolvedRepositoryRoot,
                "training-data",
                "sft"));
            // Reassembling the path proves that the root did not leave the repository.
            if (!IsExpectedRepositoryChild(
                    resolvedRepositoryRoot,
                    supervisedRoot,
                    new[] { "training-data", "sft" }))
            {
                return InvalidAddress<RepositoryOwnedSupervisedDatasetRoot>();
            }

            // A reparse point in the existing path parts is forbidden by that same general
            // prohibition to which the layout itself delegates the check.
            if (SecureLocalFileBoundary
                .AnyExistingPathSegmentIsReparsePoint(supervisedRoot))
            {
                return InvalidAddress<RepositoryOwnedSupervisedDatasetRoot>();
            }

            // The root of the supervised lesson datasets is found.
            return OperationResult<RepositoryOwnedSupervisedDatasetRoot>.Ok(
                new RepositoryOwnedSupervisedDatasetRoot(
                    resolvedRepositoryRoot,
                    supervisedRoot,
                    SupervisedDatasetRootRelativePath));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of work with the path is a rejection of the request, not an exception.
            return InvalidAddress<RepositoryOwnedSupervisedDatasetRoot>();
        }
    }

    /// <summary>
    /// Builds the address of one supervised lesson dataset. The path parts are checked
    /// by the same slug check as in the existing training artifact layout.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedDatasetAddress>
        CreateDatasetAddress(
            string repositoryRoot,
            string domainSlug,
            string designPatternSlug,
            string datasetVersion)
    {
        // The root of the supervised lesson datasets is needed before the address is assembled.
        var supervisedRoot = ResolveSupervisedDatasetRoot(repositoryRoot);
        if (!supervisedRoot.IsSuccess || supervisedRoot.Value is null)
        {
            return supervisedRoot
                .MapError<RepositoryOwnedSupervisedDatasetAddress>();
        }

        // From there the address is assembled from the already verified root.
        return CreateDatasetAddress(
            supervisedRoot.Value,
            domainSlug,
            designPatternSlug,
            datasetVersion);
    }

    /// <summary>
    /// Builds the lesson dataset address from the already found dataset root.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedDatasetAddress>
        CreateDatasetAddress(
            RepositoryOwnedSupervisedDatasetRoot supervisedDatasetRoot,
            string domainSlug,
            string designPatternSlug,
            string datasetVersion)
    {
        // Without the dataset root there is nothing to assemble the address from, and that is a request error.
        if (supervisedDatasetRoot is null)
            return InvalidAddress<RepositoryOwnedSupervisedDatasetAddress>();

        // The path parts are checked by exactly the same slug check as the layout's.
        if (!RepositoryOwnedTrainingArtifactLayout.ValidateSlug(domainSlug)
            || !RepositoryOwnedTrainingArtifactLayout
                .ValidateSlug(designPatternSlug)
            || !RepositoryOwnedTrainingArtifactLayout
                .ValidateSlug(datasetVersion))
        {
            return InvalidAddress<RepositoryOwnedSupervisedDatasetAddress>();
        }

        // The dataset root is rechecked from scratch: the passed shape is not an authority.
        var resolvedRoot = ResolveSupervisedDatasetRoot(
            supervisedDatasetRoot.RepositoryRoot);
        if (!resolvedRoot.IsSuccess || resolvedRoot.Value is null)
        {
            return resolvedRoot
                .MapError<RepositoryOwnedSupervisedDatasetAddress>();
        }

        // The passed root must match the freshly found one.
        if (!PathComparer.Equals(
                resolvedRoot.Value.SupervisedDatasetRoot,
                supervisedDatasetRoot.SupervisedDatasetRoot))
        {
            return InvalidAddress<RepositoryOwnedSupervisedDatasetAddress>();
        }

        try
        {
            // The verified dataset root of this address.
            var root = resolvedRoot.Value;
            // The root of the dataset itself under the three verified path parts.
            var datasetRoot = Path.GetFullPath(Path.Combine(
                root.SupervisedDatasetRoot,
                domainSlug,
                designPatternSlug,
                datasetVersion));
            // The dataset manifest inside its root.
            var manifestPath = Path.GetFullPath(Path.Combine(
                datasetRoot,
                ManifestFileName));
            // The lesson row file beside the manifest, in the same dataset root.
            var lessonsPath = Path.GetFullPath(Path.Combine(
                datasetRoot,
                LessonsFileName));

            // Reassembly from the already verified parts proves that none of the three paths
            // left either the dataset root or the repository.
            if (!IsExpectedChild(
                    root.SupervisedDatasetRoot,
                    datasetRoot,
                    new[] { domainSlug, designPatternSlug, datasetVersion })
                || !IsExpectedChild(
                    datasetRoot,
                    manifestPath,
                    new[] { ManifestFileName })
                || !IsExpectedChild(
                    datasetRoot,
                    lessonsPath,
                    new[] { LessonsFileName })
                || !IsExpectedRepositoryChild(
                    root.RepositoryRoot,
                    datasetRoot,
                    new[]
                    {
                        "training-data",
                        "sft",
                        domainSlug,
                        designPatternSlug,
                        datasetVersion,
                    }))
            {
                return InvalidAddress<RepositoryOwnedSupervisedDatasetAddress>();
            }

            // Reparse points are forbidden in all three paths by that same general prohibition.
            if (SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(datasetRoot)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(manifestPath)
                || SecureLocalFileBoundary
                    .AnyExistingPathSegmentIsReparsePoint(lessonsPath))
            {
                return InvalidAddress<RepositoryOwnedSupervisedDatasetAddress>();
            }

            // The dataset address is ready: the manifest and the row file are named exactly.
            return OperationResult<RepositoryOwnedSupervisedDatasetAddress>.Ok(
                new RepositoryOwnedSupervisedDatasetAddress(
                    root.RepositoryRoot,
                    root.SupervisedDatasetRoot,
                    domainSlug,
                    designPatternSlug,
                    datasetVersion,
                    datasetRoot,
                    manifestPath,
                    lessonsPath,
                    ToRepositoryRelativePath(root.RepositoryRoot, datasetRoot),
                    ToRepositoryRelativePath(root.RepositoryRoot, manifestPath),
                    ToRepositoryRelativePath(root.RepositoryRoot, lessonsPath)));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of work with the path is a rejection of the request, not an exception.
            return InvalidAddress<RepositoryOwnedSupervisedDatasetAddress>();
        }
    }

    /// <summary>
    /// Seals the lesson dataset: computes the hash of every row with the existing
    /// admission, assembles the canonical bytes of the row file and of the manifest and
    /// computes the manifest hash, which the configuration owner's grant then names.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedSealedDataset> Seal(
        RepositoryOwnedSupervisedDatasetAddress? address,
        IReadOnlyList<RepositoryOwnedSupervisedLessonRow>? orderedLessons,
        RepositoryOwnedSupervisedMaterialFraming materialFraming,
        SupervisedTargetMode targetMode)
    {
        // Without an address there is nowhere to seal the dataset, and that is a request error.
        if (address is null)
            return InvalidAddress<RepositoryOwnedSupervisedSealedDataset>();

        // The address is rechecked from scratch: the passed shape is not an authority by itself.
        var revalidatedAddress = CreateDatasetAddress(
            address.RepositoryRoot,
            address.DomainSlug,
            address.DesignPatternSlug,
            address.DatasetVersion);
        if (!revalidatedAddress.IsSuccess || revalidatedAddress.Value is null)
        {
            return revalidatedAddress
                .MapError<RepositoryOwnedSupervisedSealedDataset>();
        }

        // The paths of the rechecked address must match the presented ones.
        if (!PathComparer.Equals(
                revalidatedAddress.Value.ManifestPath,
                address.ManifestPath)
            || !PathComparer.Equals(
                revalidatedAddress.Value.LessonsPath,
                address.LessonsPath))
        {
            return InvalidAddress<RepositoryOwnedSupervisedSealedDataset>();
        }

        // The framing must be recognized: there is no silent default.
        var framingName = ToMaterialFramingName(materialFraming);
        if (framingName is null)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Рамка подачи учебного материала не распознана.",
                FramingMismatchCode);
        }

        // The target mode must be recognized as well.
        var targetModeName = ToTargetModeName(targetMode);
        if (targetModeName is null)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Режим целей обучения не распознан.",
                TargetModeMismatchCode);
        }

        // Without lesson rows the dataset is empty, and there is nothing to seal.
        if (orderedLessons is null
            || orderedLessons.Count == 0
            || orderedLessons.Count > MaximumLessonRowCount)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Запечатанный набор требует предъявленных учебных строк.",
                LessonsInvalidCode);
        }

        // The rows of the dataset are collected in the training order, as they were presented.
        var sealedLessons =
            new RepositoryOwnedSupervisedSealedLesson[orderedLessons.Count];
        // The row numbers in the training order: this is exactly the immutable sequence.
        var orderedRowIds = new string[orderedLessons.Count];
        // The row sources in the same order, for the source provenance manifest of the dataset.
        var orderedSourceIds = new string[orderedLessons.Count];
        // A repeated row number would make the training order ambiguous.
        var seenRowIds = new HashSet<string>(StringComparer.Ordinal);
        // The rows are read strictly in order, from the first to the last.
        for (var index = 0; index < orderedLessons.Count; index++)
        {
            // The row at this place of the training order.
            var row = orderedLessons[index];
            // A gap, an empty number or a missing lesson is a request error.
            if (row is null
                || row.Lesson is null
                || string.IsNullOrWhiteSpace(row.RowId)
                || !StringComparer.Ordinal.Equals(row.RowId, row.RowId.Trim()))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedDataset>
                    .Fail(
                        "Строка запечатанного набора требует номера и самого урока.",
                        LessonsInvalidCode);
            }

            // The lesson itself of this row.
            var lesson = row.Lesson;
            // The lesson fields are checked by the same rules as the admission's: an empty
            // prompt or response, a foreign domain and an invalid weight are unfit.
            if (string.IsNullOrWhiteSpace(lesson.Prompt)
                || string.IsNullOrWhiteSpace(lesson.Response)
                || !StringComparer.Ordinal.Equals(
                    lesson.Domain,
                    address.DomainSlug)
                || !double.IsFinite(lesson.Weight)
                || lesson.Weight <= 0d
                || lesson.Weight > float.MaxValue)
            {
                return OperationResult<RepositoryOwnedSupervisedSealedDataset>
                    .Fail(
                        "Урок запечатанного набора не проходит проверку учебной строки.",
                        LessonsInvalidCode);
            }

            // The row source must be a canonical provenance source.
            if (!TrainingSourceProvenance.IsCanonicalSourceId(lesson.SourceId))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedDataset>
                    .Fail(
                        "Строка запечатанного набора требует канонического источника.",
                        RowSourceInvalidCode);
            }

            // A repeated row number within one dataset is forbidden.
            if (!seenRowIds.Add(row.RowId))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedDataset>
                    .Fail(
                        "Номер строки в запечатанном наборе повторяется.",
                        RowIdDuplicateCode);
            }

            // The content hash is computed by the existing admission, not by a new count.
            var contentSha256 = RepositoryOwnedSupervisedTrainingAdmission
                .ComputeLessonContentSha256(lesson);
            if (!contentSha256.IsSuccess || contentSha256.Value is null)
            {
                return contentSha256
                    .MapError<RepositoryOwnedSupervisedSealedDataset>();
            }

            // The sealed row is ready and takes its own place in the order.
            sealedLessons[index] = new RepositoryOwnedSupervisedSealedLesson(
                row.RowId,
                lesson,
                contentSha256.Value,
                index);
            // The row number goes into the immutable sequence of the manifest.
            orderedRowIds[index] = row.RowId;
            // The row source goes into the source provenance manifest of the dataset.
            orderedSourceIds[index] = lesson.SourceId!;
        }

        // The provenance of the dataset is built and rechecked by the existing provenance builder.
        var sourceManifest = TrainingSourceProvenance.BuildManifest(
            orderedSourceIds);
        if (!sourceManifest.IsSuccess || sourceManifest.Value is null)
        {
            return sourceManifest
                .MapError<RepositoryOwnedSupervisedSealedDataset>();
        }

        // The canonical bytes of the lesson row file: one row per lesson.
        var lessonsBytes = WriteLessonsUtf8(sealedLessons);
        if (!lessonsBytes.IsSuccess || lessonsBytes.Value is null)
            return lessonsBytes.MapError<RepositoryOwnedSupervisedSealedDataset>();

        // The bytes of the row file are identified by their own length and their own hash.
        var lessonsFileBytes = lessonsBytes.Value;
        // The hash of the row file is computed over its exact bytes.
        var lessonsSha256 = Convert
            .ToHexString(SHA256.HashData(lessonsFileBytes))
            .ToLowerInvariant();

        // The manifest pins down the bytes and the hash of the row file, the row count,
        // the provenance, the framing, the target mode and the order of the row numbers.
        var manifest = new RepositoryOwnedSupervisedDatasetManifestDocument(
            ManifestVersionName,
            address.DomainSlug,
            address.DesignPatternSlug,
            address.DatasetVersion,
            LessonsFileName,
            lessonsFileBytes.LongLength,
            lessonsSha256,
            sealedLessons.Length,
            materialFraming,
            targetMode,
            Array.AsReadOnly(orderedRowIds),
            sourceManifest.Value);

        // The hash of the manifest: it is exactly what the configuration owner's grant names.
        var manifestSha256 = ComputeManifestSha256(manifest);
        if (!manifestSha256.IsSuccess || manifestSha256.Value is null)
        {
            return manifestSha256
                .MapError<RepositoryOwnedSupervisedSealedDataset>();
        }

        // The canonical bytes of the manifest, fit for writing to disk as they are.
        var manifestBytes = WriteManifestUtf8(manifest);
        if (!manifestBytes.IsSuccess || manifestBytes.Value is null)
            return manifestBytes.MapError<RepositoryOwnedSupervisedSealedDataset>();

        // The sealed dataset is ready in full.
        return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Ok(
            new RepositoryOwnedSupervisedSealedDataset(
                revalidatedAddress.Value,
                manifest,
                manifestSha256.Value,
                manifestBytes.Value,
                lessonsFileBytes,
                Array.AsReadOnly(sealedLessons)));
    }

    /// <summary>
    /// Strictly reads a sealed dataset from the presented bytes of the manifest and of
    /// the row file. Rejects with named codes on a mismatch of the hash or of the bytes
    /// of the row file, of the row count, of the order of the numbers, on an unfit slug
    /// or domain, on a mismatch of the framing or of the target mode, on an unfit row
    /// source and on a repeated row number.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedSealedDataset>
        ReadSealed(
            RepositoryOwnedSupervisedDatasetAddress? address,
            ReadOnlyMemory<byte> manifestUtf8Bytes,
            ReadOnlyMemory<byte> lessonsUtf8Bytes,
            RepositoryOwnedSupervisedMaterialFraming expectedMaterialFraming,
            SupervisedTargetMode expectedTargetMode)
    {
        // Without an address there is nothing to read, and that is a request error.
        if (address is null)
            return InvalidAddress<RepositoryOwnedSupervisedSealedDataset>();

        // The address is rechecked from scratch by the same rules of the path parts.
        var revalidatedAddress = CreateDatasetAddress(
            address.RepositoryRoot,
            address.DomainSlug,
            address.DesignPatternSlug,
            address.DatasetVersion);
        if (!revalidatedAddress.IsSuccess || revalidatedAddress.Value is null)
        {
            return revalidatedAddress
                .MapError<RepositoryOwnedSupervisedSealedDataset>();
        }

        // The expected framing must be recognized.
        if (ToMaterialFramingName(expectedMaterialFraming) is null)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Ожидаемая рамка подачи учебного материала не распознана.",
                FramingMismatchCode);
        }

        // The expected target mode must be recognized as well.
        if (ToTargetModeName(expectedTargetMode) is null)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Ожидаемый режим целей обучения не распознан.",
                TargetModeMismatchCode);
        }

        // The presented row file must fit within the read limit.
        if (lessonsUtf8Bytes.Length <= 0
            || lessonsUtf8Bytes.Length > MaximumLessonsFileBytes)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Предъявленный файл строк уроков выходит за предел чтения.",
                LessonsInvalidCode);
        }

        // The manifest is parsed strictly: unknown fields and a cursor are not accepted.
        var manifest = ParseManifest(
            manifestUtf8Bytes,
            revalidatedAddress.Value);
        if (!manifest.IsSuccess || manifest.Value is null)
            return manifest.MapError<RepositoryOwnedSupervisedSealedDataset>();

        // The read manifest of this dataset.
        var document = manifest.Value;
        // The framing of the manifest must match the consumer's expected framing.
        if (document.MaterialFraming != expectedMaterialFraming)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Рамка подачи материала в описи не совпадает с ожидаемой.",
                FramingMismatchCode);
        }

        // The target mode of the manifest must match the consumer's expected mode.
        if (document.TargetMode != expectedTargetMode)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Режим целей в описи не совпадает с ожидаемым.",
                TargetModeMismatchCode);
        }

        // The byte count of the row file must match the manifest.
        if (document.LessonsFileByteLength != lessonsUtf8Bytes.Length)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Число байтов файла строк уроков не совпадает с описью.",
                LessonsByteLengthMismatchCode);
        }

        // The hash of the row file must match the manifest byte for byte.
        var actualLessonsSha256 = Convert
            .ToHexString(SHA256.HashData(lessonsUtf8Bytes.Span))
            .ToLowerInvariant();
        if (!StringComparer.Ordinal.Equals(
                document.LessonsFileSha256,
                actualLessonsSha256))
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Отпечаток файла строк уроков не совпадает с описью.",
                LessonsHashMismatchCode);
        }

        // The lesson rows are read from the presented bytes of the row file.
        var lessons = ParseLessons(lessonsUtf8Bytes, document);
        if (!lessons.IsSuccess || lessons.Value is null)
            return lessons.MapError<RepositoryOwnedSupervisedSealedDataset>();

        // The read rows of this dataset in their file order.
        var readLessons = lessons.Value;
        // The count of the read rows must match the manifest.
        if (readLessons.Count != document.LessonRowCount)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Число строк уроков не совпадает с описью.",
                RowCountMismatchCode);
        }

        // The sequence of row numbers of the manifest must match the file.
        if (document.OrderedRowIds.Count != readLessons.Count)
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Длина последовательности номеров строк не совпадает с файлом.",
                RowOrderMismatchCode);
        }

        // The order of the numbers is checked position by position, not as a set.
        for (var index = 0; index < readLessons.Count; index++)
        {
            // The row number at this place must match the manifest.
            if (!StringComparer.Ordinal.Equals(
                    document.OrderedRowIds[index],
                    readLessons[index].RowId))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedDataset>
                    .Fail(
                        "Порядок номеров строк не совпадает с описью.",
                        RowOrderMismatchCode);
            }
        }

        // The provenance of the read rows is reassembled and rechecked.
        var sourceIds = new string[readLessons.Count];
        // The sources are taken in the same order in which the rows stand.
        for (var index = 0; index < readLessons.Count; index++)
            sourceIds[index] = readLessons[index].Lesson.SourceId!;
        // The provenance builder rejects on a repeat and on an unfit source.
        var sourceManifest = TrainingSourceProvenance.BuildManifest(sourceIds);
        if (!sourceManifest.IsSuccess || sourceManifest.Value is null)
        {
            return sourceManifest
                .MapError<RepositoryOwnedSupervisedSealedDataset>();
        }

        // The hash of the source provenance manifest must match the manifest.
        if (!StringComparer.Ordinal.Equals(
                document.SourceManifest.Sha256,
                sourceManifest.Value.Sha256))
        {
            return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Fail(
                "Описание происхождения строк не совпадает с описью.",
                ManifestInvalidCode);
        }

        // The manifest hash is computed over its fields by the same count as during the write.
        var manifestSha256 = ComputeManifestSha256(document);
        if (!manifestSha256.IsSuccess || manifestSha256.Value is null)
        {
            return manifestSha256
                .MapError<RepositoryOwnedSupervisedSealedDataset>();
        }

        // The read dataset is returned in the same shape as the sealed one.
        return OperationResult<RepositoryOwnedSupervisedSealedDataset>.Ok(
            new RepositoryOwnedSupervisedSealedDataset(
                revalidatedAddress.Value,
                document,
                manifestSha256.Value,
                manifestUtf8Bytes,
                lessonsUtf8Bytes,
                readLessons));
    }

    /// <summary>
    /// Computes the manifest hash over its fields. The manifest version name stands
    /// first, which is why this manifest cannot coincide by hash with the preference
    /// transaction lesson dataset or with the executable admission dataset.
    /// </summary>
    public static OperationResult<string> ComputeManifestSha256(
        RepositoryOwnedSupervisedDatasetManifestDocument? manifest)
    {
        // Without a manifest there is nothing to compute the hash from.
        if (manifest is null)
        {
            return OperationResult<string>.Fail(
                "Отпечаток описи требует самой описи.",
                ManifestDigestInvalidCode);
        }

        // The framing must be recognized: nameless it is not hashed.
        var framingName = ToMaterialFramingName(manifest.MaterialFraming);
        if (framingName is null)
        {
            return OperationResult<string>.Fail(
                "Рамка подачи материала в описи не распознана.",
                FramingMismatchCode);
        }

        // The target mode must be recognized as well.
        var targetModeName = ToTargetModeName(manifest.TargetMode);
        if (targetModeName is null)
        {
            return OperationResult<string>.Fail(
                "Режим целей в описи не распознан.",
                TargetModeMismatchCode);
        }

        try
        {
            // The hash is computed in parts, as in the hashes of the neighbouring datasets.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            // The text counter limits the size of the hash input.
            long utf8Bytes = 0;
            // The manifest version name stands first and separates it from the neighbouring datasets.
            if (!AppendBoundedString(hash, ManifestVersionName, ref utf8Bytes)
                // The version name from the manifest itself goes in as a separate value.
                || !AppendBoundedString(hash, manifest.SchemaVersion, ref utf8Bytes)
                // The domain of the dataset goes into the hash.
                || !AppendBoundedString(hash, manifest.DomainSlug, ref utf8Bytes)
                // The design pattern goes into the hash.
                || !AppendBoundedString(
                    hash,
                    manifest.DesignPatternSlug,
                    ref utf8Bytes)
                // The dataset version goes into the hash.
                || !AppendBoundedString(
                    hash,
                    manifest.DatasetVersion,
                    ref utf8Bytes)
                // The name of the lesson row file goes into the hash.
                || !AppendBoundedString(
                    hash,
                    manifest.LessonsFileName,
                    ref utf8Bytes)
                // The hash of the row file goes into the manifest hash.
                || !AppendBoundedString(
                    hash,
                    manifest.LessonsFileSha256,
                    ref utf8Bytes)
                // The material framing goes in by its own name.
                || !AppendBoundedString(hash, framingName, ref utf8Bytes)
                // The target mode goes in by its own name.
                || !AppendBoundedString(hash, targetModeName, ref utf8Bytes)
                // The hash of the source provenance manifest goes into the manifest hash.
                || !AppendBoundedString(
                    hash,
                    manifest.SourceManifest.Sha256,
                    ref utf8Bytes))
            {
                return OperationResult<string>.Fail(
                    "Опись выходит за предел текста отпечатка.",
                    ManifestDigestInvalidCode);
            }

            // The byte count of the row file goes in as an exact long integer.
            AppendInt64(hash, manifest.LessonsFileByteLength);
            // The count of lesson rows goes in as a separate number.
            AppendInt32(hash, manifest.LessonRowCount);
            // The length of the number sequence distinguishes a short dataset from the beginning of a long one.
            AppendInt32(hash, manifest.OrderedRowIds.Count);
            // The row numbers go into the hash in their own training order.
            foreach (var rowId in manifest.OrderedRowIds)
            {
                // Every number goes in in full and in its own place in the order.
                if (!AppendBoundedString(hash, rowId, ref utf8Bytes))
                {
                    return OperationResult<string>.Fail(
                        "Последовательность номеров строк выходит за предел отпечатка.",
                        ManifestDigestInvalidCode);
                }
            }

            // The count of provenance sources goes in as a separate number.
            AppendInt32(hash, manifest.SourceManifest.SourceIds.Count);
            // The sources go into the hash in their own order.
            foreach (var sourceId in manifest.SourceManifest.SourceIds)
            {
                // Every source goes in in full and in its own place in the order.
                if (!AppendBoundedString(hash, sourceId, ref utf8Bytes))
                {
                    return OperationResult<string>.Fail(
                        "Описание происхождения выходит за предел отпечатка.",
                        ManifestDigestInvalidCode);
                }
            }

            // The finished hash is returned in lowercase hexadecimal digits.
            return OperationResult<string>.Ok(
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of the hash count is a rejection of the request, not an exception.
            return OperationResult<string>.Fail(
                "Отпечаток описи не может быть посчитан.",
                ManifestDigestInvalidCode);
        }
    }

    // Writes the canonical bytes of the lesson row file: one row per lesson.
    private static OperationResult<byte[]> WriteLessonsUtf8(
        IReadOnlyList<RepositoryOwnedSupervisedSealedLesson> lessons)
    {
        try
        {
            // The stream collects the bytes of all the rows in order.
            using var buffer = new MemoryStream();
            // The lesson rows are written in the training order of the dataset.
            foreach (var lesson in lessons)
            {
                // Every row is one flat object without indentation.
                using (var writer = new Utf8JsonWriter(
                    buffer,
                    new JsonWriterOptions { Indented = false, SkipValidation = false }))
                {
                    // The object of one training row opens.
                    writer.WriteStartObject();
                    // The pinned row number stands first.
                    writer.WriteString(RowIdProperty, lesson.RowId);
                    // The lesson prompt is written in full.
                    writer.WriteString(PromptProperty, lesson.Lesson.Prompt);
                    // The lesson response is written in full.
                    writer.WriteString(ResponseProperty, lesson.Lesson.Response);
                    // The lesson domain is written in full.
                    writer.WriteString(DomainProperty, lesson.Lesson.Domain);
                    // The lesson weight is written as a number with a full round-trip parse.
                    writer.WriteNumber(WeightProperty, lesson.Lesson.Weight);
                    // The capture time is written with its own offset preserved.
                    writer.WriteString(
                        CapturedAtProperty,
                        lesson.Lesson.CapturedAt.ToString(
                            "o",
                            System.Globalization.CultureInfo.InvariantCulture));
                    // The lesson source is written in full.
                    writer.WriteString(SourceIdProperty, lesson.Lesson.SourceId);
                    // The object of one training row closes.
                    writer.WriteEndObject();
                    // The write is flushed into the stream before the line feed.
                    writer.Flush();
                }

                // One line feed ends every training row of the file.
                buffer.WriteByte((byte)'\n');
            }

            // The finished bytes of the lesson row file.
            return OperationResult<byte[]>.Ok(buffer.ToArray());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal write failure is a rejection of the request, not an exception to the outside.
            return OperationResult<byte[]>.Fail(
                "Канонические байты файла строк уроков не могут быть собраны.",
                LessonsInvalidCode);
        }
    }

    // Writes the canonical bytes of the manifest in a fixed field order.
    private static OperationResult<byte[]> WriteManifestUtf8(
        RepositoryOwnedSupervisedDatasetManifestDocument manifest)
    {
        // The framing must be recognized before the write.
        var framingName = ToMaterialFramingName(manifest.MaterialFraming);
        // The target mode must be recognized before the write.
        var targetModeName = ToTargetModeName(manifest.TargetMode);
        // An unrecognized framing or mode name is not written by the manifest.
        if (framingName is null || targetModeName is null)
        {
            return OperationResult<byte[]>.Fail(
                "Опись требует распознанных рамки подачи и режима целей.",
                ManifestInvalidCode);
        }

        try
        {
            // The stream collects the manifest bytes.
            using var buffer = new MemoryStream();
            // The manifest is written as a flat object without indentation.
            using (var writer = new Utf8JsonWriter(
                buffer,
                new JsonWriterOptions { Indented = false, SkipValidation = false }))
            {
                // The manifest object opens.
                writer.WriteStartObject();
                // The manifest version name stands as the first field.
                writer.WriteString(SchemaVersionProperty, manifest.SchemaVersion);
                // The domain of the dataset.
                writer.WriteString(DomainProperty, manifest.DomainSlug);
                // The design pattern of the dataset.
                writer.WriteString(
                    DesignPatternProperty,
                    manifest.DesignPatternSlug);
                // The dataset version.
                writer.WriteString(DatasetVersionProperty, manifest.DatasetVersion);
                // The name of the lesson row file beside the manifest.
                writer.WriteString(
                    LessonsFileNameProperty,
                    manifest.LessonsFileName);
                // The byte count of the lesson row file.
                writer.WriteNumber(
                    LessonsFileByteLengthProperty,
                    manifest.LessonsFileByteLength);
                // The hash of the lesson row file.
                writer.WriteString(
                    LessonsFileSha256Property,
                    manifest.LessonsFileSha256);
                // The count of lesson rows.
                writer.WriteNumber(LessonRowCountProperty, manifest.LessonRowCount);
                // The material framing by its own name.
                writer.WriteString(MaterialFramingProperty, framingName);
                // The target mode by its own name.
                writer.WriteString(TargetModeProperty, targetModeName);
                // The immutable sequence of row numbers.
                writer.WriteStartArray(OrderedRowIdsProperty);
                // The row numbers are written in the training order.
                foreach (var rowId in manifest.OrderedRowIds)
                    writer.WriteStringValue(rowId);
                // The sequence of row numbers closes.
                writer.WriteEndArray();
                // The source provenance manifest of the dataset rows.
                writer.WriteStartObject(SourceManifestProperty);
                // The provenance sources in their own order.
                writer.WriteStartArray(SourceIdsProperty);
                // Every source is written in full.
                foreach (var sourceId in manifest.SourceManifest.SourceIds)
                    writer.WriteStringValue(sourceId);
                // The source list closes.
                writer.WriteEndArray();
                // The hash of the source provenance manifest.
                writer.WriteString(Sha256Property, manifest.SourceManifest.Sha256);
                // The source provenance manifest closes.
                writer.WriteEndObject();
                // The manifest object closes; there is no cursor in the manifest.
                writer.WriteEndObject();
                // The write is flushed into the stream.
                writer.Flush();
            }

            // The finished bytes of the manifest.
            return OperationResult<byte[]>.Ok(buffer.ToArray());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal write failure is a rejection of the request, not an exception to the outside.
            return OperationResult<byte[]>.Fail(
                "Канонические байты описи не могут быть собраны.",
                ManifestInvalidCode);
        }
    }

    // Strictly parses the manifest: unknown fields and a cursor are not accepted.
    private static OperationResult<RepositoryOwnedSupervisedDatasetManifestDocument>
        ParseManifest(
            ReadOnlyMemory<byte> manifestUtf8Bytes,
            RepositoryOwnedSupervisedDatasetAddress address)
    {
        // An empty or overly large manifest is not parsed.
        if (manifestUtf8Bytes.Length <= 0
            || manifestUtf8Bytes.Length > MaximumManifestUtf8Bytes)
        {
            return OperationResult<RepositoryOwnedSupervisedDatasetManifestDocument>
                .Fail(
                    "Предъявленная опись выходит за предел чтения.",
                    ManifestInvalidCode);
        }

        try
        {
            // The manifest is parsed by the strict parsing rules.
            using var document = JsonDocument.Parse(
                manifestUtf8Bytes,
                ManifestJsonDocumentOptions);
            // The manifest must be an object, not a list or a number.
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail("Опись обязана быть объектом.", ManifestInvalidCode);
            }

            // The root object of the manifest.
            var root = document.RootElement;
            // The unknown fields are checked before the values are read: the cursor is named separately.
            foreach (var property in root.EnumerateObject())
            {
                // Any mention of a cursor in the manifest is a named rejection: the cursor
                // belongs to the configuration owner's grant and to the candidate.
                if (property.Name.Contains("cursor", StringComparison.OrdinalIgnoreCase))
                {
                    return OperationResult<
                            RepositoryOwnedSupervisedDatasetManifestDocument>
                        .Fail(
                            "Курсор не принадлежит описи запечатанного набора.",
                            ManifestCursorForbiddenCode);
                }

                // A field outside the canonical composition of the manifest is not accepted silently.
                if (!IsKnownManifestProperty(property.Name))
                {
                    return OperationResult<
                            RepositoryOwnedSupervisedDatasetManifestDocument>
                        .Fail(
                            "Опись содержит неизвестное поле.",
                            ManifestUnknownPropertyCode);
                }
            }

            // The manifest version name must be exactly its own.
            if (!TryReadString(root, SchemaVersionProperty, out var schemaVersion)
                || !StringComparer.Ordinal.Equals(schemaVersion, ManifestVersionName))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Имя версии описи не совпадает с собственным именем версии.",
                        ManifestInvalidCode);
            }

            // The domain, the design pattern and the version are read as path parts.
            if (!TryReadString(root, DomainProperty, out var domainSlug)
                || !TryReadString(
                    root,
                    DesignPatternProperty,
                    out var designPatternSlug)
                || !TryReadString(
                    root,
                    DatasetVersionProperty,
                    out var datasetVersion))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Опись требует предмета, образца проектирования и версии набора.",
                        ManifestInvalidCode);
            }

            // The path parts of the manifest are checked by the same slug check as the layout's.
            if (!RepositoryOwnedTrainingArtifactLayout.ValidateSlug(domainSlug!)
                || !RepositoryOwnedTrainingArtifactLayout
                    .ValidateSlug(designPatternSlug!)
                || !RepositoryOwnedTrainingArtifactLayout
                    .ValidateSlug(datasetVersion!))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Часть пути в описи непригодна как каноническая часть пути.",
                        AddressInvalidCode);
            }

            // The path parts of the manifest must match the address at which it is read.
            if (!StringComparer.Ordinal.Equals(domainSlug, address.DomainSlug)
                || !StringComparer.Ordinal.Equals(
                    designPatternSlug,
                    address.DesignPatternSlug)
                || !StringComparer.Ordinal.Equals(
                    datasetVersion,
                    address.DatasetVersion))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Части пути в описи не совпадают с адресом набора.",
                        AddressInvalidCode);
            }

            // The name of the lesson row file must be exactly its own.
            if (!TryReadString(root, LessonsFileNameProperty, out var lessonsFileName)
                || !StringComparer.Ordinal.Equals(lessonsFileName, LessonsFileName))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Имя файла строк уроков в описи не совпадает с каноническим.",
                        ManifestInvalidCode);
            }

            // The hash of the row file must be a canonical hash.
            if (!TryReadString(
                    root,
                    LessonsFileSha256Property,
                    out var lessonsFileSha256)
                || !TrainingSourceProvenance.IsCanonicalSha256(lessonsFileSha256))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Опись требует канонического отпечатка файла строк уроков.",
                        ManifestInvalidCode);
            }

            // The byte count of the row file is read as a long integer within its own limits.
            if (!TryReadInt64(
                    root,
                    LessonsFileByteLengthProperty,
                    out var lessonsFileByteLength)
                || lessonsFileByteLength <= 0
                || lessonsFileByteLength > MaximumLessonsFileBytes)
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Опись требует числа байтов файла строк уроков.",
                        ManifestInvalidCode);
            }

            // The count of lesson rows is read as an integer within its own limits.
            if (!TryReadInt32(root, LessonRowCountProperty, out var lessonRowCount)
                || lessonRowCount <= 0
                || lessonRowCount > MaximumLessonRowCount)
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail("Опись требует числа строк уроков.", ManifestInvalidCode);
            }

            // The material framing is read by its own name, without a silent default.
            if (!TryReadString(root, MaterialFramingProperty, out var framingName)
                || !TryParseMaterialFraming(framingName, out var materialFraming))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail(
                        "Рамка подачи материала в описи не распознана.",
                        FramingMismatchCode);
            }

            // The target mode is read by its own name, without a silent default.
            if (!TryReadString(root, TargetModeProperty, out var targetModeName)
                || !TryParseTargetMode(targetModeName, out var targetMode))
            {
                return OperationResult<
                        RepositoryOwnedSupervisedDatasetManifestDocument>
                    .Fail("Режим целей в описи не распознан.", TargetModeMismatchCode);
            }

            // The sequence of row numbers is read as a list of strings.
            var orderedRowIds = ReadRowIdSequence(root, lessonRowCount);
            if (!orderedRowIds.IsSuccess || orderedRowIds.Value is null)
            {
                return orderedRowIds
                    .MapError<RepositoryOwnedSupervisedDatasetManifestDocument>();
            }

            // The source provenance manifest is read as its own nested object.
            var sourceManifest = ReadSourceManifest(root);
            if (!sourceManifest.IsSuccess || sourceManifest.Value is null)
            {
                return sourceManifest
                    .MapError<RepositoryOwnedSupervisedDatasetManifestDocument>();
            }

            // The manifest is read in full and in canonical form.
            return OperationResult<RepositoryOwnedSupervisedDatasetManifestDocument>
                .Ok(new RepositoryOwnedSupervisedDatasetManifestDocument(
                    schemaVersion!,
                    domainSlug!,
                    designPatternSlug!,
                    datasetVersion!,
                    lessonsFileName!,
                    lessonsFileByteLength,
                    lessonsFileSha256!,
                    lessonRowCount,
                    materialFraming,
                    targetMode,
                    orderedRowIds.Value,
                    sourceManifest.Value));
        }
        catch (JsonException)
        {
            // An unparsable manifest is a named rejection, not an exception to the outside.
            return OperationResult<RepositoryOwnedSupervisedDatasetManifestDocument>
                .Fail("Опись не разбирается как строгий документ.", ManifestInvalidCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal parse failure is a rejection of the request, not an exception to the outside.
            return OperationResult<RepositoryOwnedSupervisedDatasetManifestDocument>
                .Fail("Опись не может быть прочитана.", ManifestInvalidCode);
        }
    }

    // Reads the immutable sequence of row numbers from the manifest.
    private static OperationResult<IReadOnlyList<string>> ReadRowIdSequence(
        JsonElement root,
        int lessonRowCount)
    {
        // The sequence of numbers must be a list.
        if (!root.TryGetProperty(OrderedRowIdsProperty, out var sequence)
            || sequence.ValueKind != JsonValueKind.Array)
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                "Опись требует последовательности номеров строк.",
                ManifestInvalidCode);
        }

        // The length of the sequence must match the row count of the manifest.
        if (sequence.GetArrayLength() != lessonRowCount)
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                "Длина последовательности номеров строк не совпадает с числом строк.",
                RowCountMismatchCode);
        }

        // The row numbers are collected in their own order.
        var rowIds = new string[lessonRowCount];
        // A repeated number would make the training order ambiguous.
        var seenRowIds = new HashSet<string>(StringComparer.Ordinal);
        // The place in the sequence that is being read now.
        var index = 0;
        // The numbers are read in the order of the list.
        foreach (var item in sequence.EnumerateArray())
        {
            // A row number must be a non-empty string without edge spaces.
            if (item.ValueKind != JsonValueKind.String)
            {
                return OperationResult<IReadOnlyList<string>>.Fail(
                    "Номер строки в описи обязан быть строкой.",
                    ManifestInvalidCode);
            }

            // The value of the row number at this place.
            var rowId = item.GetString();
            // An empty number or one framed by spaces is unfit.
            if (string.IsNullOrWhiteSpace(rowId)
                || !StringComparer.Ordinal.Equals(rowId, rowId.Trim()))
            {
                return OperationResult<IReadOnlyList<string>>.Fail(
                    "Номер строки в описи непригоден.",
                    ManifestInvalidCode);
            }

            // A repeated row number in the manifest is forbidden.
            if (!seenRowIds.Add(rowId))
            {
                return OperationResult<IReadOnlyList<string>>.Fail(
                    "Номер строки в описи повторяется.",
                    RowIdDuplicateCode);
            }

            // The number takes its own place in the sequence.
            rowIds[index] = rowId;
            // The next place of the sequence.
            index++;
        }

        // The sequence of row numbers is read in full.
        return OperationResult<IReadOnlyList<string>>.Ok(Array.AsReadOnly(rowIds));
    }

    // Reads the source provenance manifest of the dataset rows from the manifest.
    private static OperationResult<TrainingSourceManifest> ReadSourceManifest(
        JsonElement root)
    {
        // The source provenance manifest must be a nested object.
        if (!root.TryGetProperty(SourceManifestProperty, out var element)
            || element.ValueKind != JsonValueKind.Object)
        {
            return OperationResult<TrainingSourceManifest>.Fail(
                "Опись требует описания происхождения строк.",
                ManifestInvalidCode);
        }

        // Inside the description only the source list and the hash are allowed.
        foreach (var property in element.EnumerateObject())
        {
            // An unknown field of the source provenance manifest is not accepted silently.
            if (!StringComparer.Ordinal.Equals(property.Name, SourceIdsProperty)
                && !StringComparer.Ordinal.Equals(property.Name, Sha256Property))
            {
                return OperationResult<TrainingSourceManifest>.Fail(
                    "Описание происхождения содержит неизвестное поле.",
                    ManifestUnknownPropertyCode);
            }
        }

        // The hash of the source provenance manifest must be canonical.
        if (!TryReadString(element, Sha256Property, out var sha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(sha256))
        {
            return OperationResult<TrainingSourceManifest>.Fail(
                "Описание происхождения требует канонического отпечатка.",
                ManifestInvalidCode);
        }

        // The source list must be a list.
        if (!element.TryGetProperty(SourceIdsProperty, out var sourceIds)
            || sourceIds.ValueKind != JsonValueKind.Array
            || sourceIds.GetArrayLength() <= 0
            || sourceIds.GetArrayLength() > MaximumLessonRowCount)
        {
            return OperationResult<TrainingSourceManifest>.Fail(
                "Описание происхождения требует списка источников.",
                ManifestInvalidCode);
        }

        // The sources are collected in their own order.
        var values = new string[sourceIds.GetArrayLength()];
        // The place in the source list that is being read now.
        var index = 0;
        // The sources are read in the order of the list.
        foreach (var item in sourceIds.EnumerateArray())
        {
            // A source must be a canonical provenance source.
            if (item.ValueKind != JsonValueKind.String
                || !TrainingSourceProvenance.IsCanonicalSourceId(item.GetString()))
            {
                return OperationResult<TrainingSourceManifest>.Fail(
                    "Источник в описании происхождения непригоден.",
                    RowSourceInvalidCode);
            }

            // The source takes its own place in the list.
            values[index] = item.GetString()!;
            // The next place of the source list.
            index++;
        }

        // The source provenance manifest is reassembled by the existing provenance
        // builder, which is why its hash and its composition are checked by the former contract.
        var rebuilt = TrainingSourceProvenance.BuildManifest(values);
        if (!rebuilt.IsSuccess || rebuilt.Value is null)
            return rebuilt;

        // The reassembled hash must match the one written in the manifest.
        if (!StringComparer.Ordinal.Equals(rebuilt.Value.Sha256, sha256))
        {
            return OperationResult<TrainingSourceManifest>.Fail(
                "Отпечаток описания происхождения не совпадает с его источниками.",
                ManifestInvalidCode);
        }

        // The source provenance manifest is read and rechecked.
        return rebuilt;
    }

    // Strictly parses the lesson row file in the order of its rows.
    private static OperationResult<IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
        ParseLessons(
            ReadOnlyMemory<byte> lessonsUtf8Bytes,
            RepositoryOwnedSupervisedDatasetManifestDocument manifest)
    {
        try
        {
            // The text of the row file is read as strict UTF-8 without a byte order mark.
            var text = new UTF8Encoding(
                    encoderShouldEmitUTF8Identifier: false,
                    throwOnInvalidBytes: true)
                .GetString(lessonsUtf8Bytes.Span);
            // A byte order mark in the row file is forbidden.
            if (text.Length > 0 && text[0] == '﻿')
            {
                return OperationResult<
                        IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                    .Fail(
                        "Файл строк уроков не должен содержать метку порядка байтов.",
                        LessonsInvalidCode);
            }

            // A carriage return in the row file is forbidden: the break is by a line feed only.
            if (text.Contains('\r'))
            {
                return OperationResult<
                        IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                    .Fail(
                        "Файл строк уроков переносит строки только переводом строки.",
                        LessonsInvalidCode);
            }

            // The file must end with a line feed after the last lesson.
            if (!text.EndsWith('\n'))
            {
                return OperationResult<
                        IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                    .Fail(
                        "Файл строк уроков обязан заканчиваться переводом строки.",
                        LessonsInvalidCode);
            }

            // The lines of the file without the trailing empty remainder.
            var lines = text.Split('\n');
            // The read lessons are collected in the order of the file's lines.
            var lessons = new List<RepositoryOwnedSupervisedSealedLesson>();
            // A repeated row number in the file is forbidden.
            var seenRowIds = new HashSet<string>(StringComparer.Ordinal);
            // The lines are read in order, the last empty remainder is skipped.
            for (var index = 0; index < lines.Length; index++)
            {
                // The text of one line of the file.
                var line = lines[index];
                // The last empty remainder after the trailing line feed.
                if (index == lines.Length - 1 && line.Length == 0)
                    continue;
                // An empty line inside the file is forbidden.
                if (line.Length == 0)
                {
                    return OperationResult<
                            IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                        .Fail(
                            "Файл строк уроков не должен содержать пустых строк.",
                            LessonsInvalidCode);
                }

                // The row count must not exceed the limit of the dataset.
                if (lessons.Count >= MaximumLessonRowCount)
                {
                    return OperationResult<
                            IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                        .Fail(
                            "Файл строк уроков выходит за предел числа строк.",
                            RowCountMismatchCode);
                }

                // One training row is parsed by the strict parsing rules.
                var parsed = ParseLessonLine(line, manifest, lessons.Count);
                if (!parsed.IsSuccess || parsed.Value is null)
                {
                    return parsed
                        .MapError<
                            IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>();
                }

                // A repeated row number in the row file is forbidden.
                if (!seenRowIds.Add(parsed.Value.RowId))
                {
                    return OperationResult<
                            IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                        .Fail(
                            "Номер строки в файле строк уроков повторяется.",
                            RowIdDuplicateCode);
                }

                // The read row takes its place in the order of the dataset.
                lessons.Add(parsed.Value);
            }

            // An empty set of rows is not read as a dataset.
            if (lessons.Count == 0)
            {
                return OperationResult<
                        IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                    .Fail(
                        "Файл строк уроков не содержит ни одной строки.",
                        LessonsInvalidCode);
            }

            // The lesson rows are read in full and in their own order.
            return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                .Ok(lessons.ToArray());
        }
        catch (DecoderFallbackException)
        {
            // Unfit text bytes are a named rejection, not an exception to the outside.
            return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                .Fail(
                    "Файл строк уроков не читается как строгий текст UTF-8.",
                    LessonsInvalidCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal parse failure is a rejection of the request, not an exception to the outside.
            return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedSealedLesson>>
                .Fail(
                    "Файл строк уроков не может быть прочитан.",
                    LessonsInvalidCode);
        }
    }

    // Strictly parses one training row of the lesson row file.
    private static OperationResult<RepositoryOwnedSupervisedSealedLesson>
        ParseLessonLine(
            string line,
            RepositoryOwnedSupervisedDatasetManifestDocument manifest,
            int lessonOrder)
    {
        try
        {
            // The row is parsed by the same strict rules as the manifest.
            using var document = JsonDocument.Parse(
                line,
                ManifestJsonDocumentOptions);
            // A training row must be an object.
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Учебная строка обязана быть объектом.",
                    LessonsInvalidCode);
            }

            // The root object of the training row.
            var root = document.RootElement;
            // Unknown fields of the training row are not accepted silently.
            foreach (var property in root.EnumerateObject())
            {
                // The cursor does not belong to the dataset row either.
                if (property.Name.Contains("cursor", StringComparison.OrdinalIgnoreCase))
                {
                    return OperationResult<RepositoryOwnedSupervisedSealedLesson>
                        .Fail(
                            "Курсор не принадлежит строке запечатанного набора.",
                            ManifestCursorForbiddenCode);
                }

                // A field outside the canonical composition of the row is not accepted.
                if (!IsKnownLessonProperty(property.Name))
                {
                    return OperationResult<RepositoryOwnedSupervisedSealedLesson>
                        .Fail(
                            "Учебная строка содержит неизвестное поле.",
                            ManifestUnknownPropertyCode);
                }
            }

            // The row number, the prompt, the response, the domain and the source are read as strings.
            if (!TryReadString(root, RowIdProperty, out var rowId)
                || !TryReadString(root, PromptProperty, out var prompt)
                || !TryReadString(root, ResponseProperty, out var response)
                || !TryReadString(root, DomainProperty, out var domain)
                || !TryReadString(root, SourceIdProperty, out var sourceId))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Учебная строка требует номера, запроса, ответа, предмета и источника.",
                    LessonsInvalidCode);
            }

            // An empty row number or one framed by spaces is unfit.
            if (string.IsNullOrWhiteSpace(rowId)
                || !StringComparer.Ordinal.Equals(rowId, rowId!.Trim()))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Номер учебной строки непригоден.",
                    LessonsInvalidCode);
            }

            // An empty prompt or response is unfit as a training row.
            if (string.IsNullOrWhiteSpace(prompt)
                || string.IsNullOrWhiteSpace(response))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Учебная строка требует непустого запроса и ответа.",
                    LessonsInvalidCode);
            }

            // The domain of the row must match the domain of the dataset.
            if (!StringComparer.Ordinal.Equals(domain, manifest.DomainSlug))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Предмет учебной строки не совпадает с предметом набора.",
                    LessonsInvalidCode);
            }

            // The row source must be a canonical source.
            if (!TrainingSourceProvenance.IsCanonicalSourceId(sourceId))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Источник учебной строки непригоден.",
                    RowSourceInvalidCode);
            }

            // The weight is read as a number and must be a finite positive weight.
            if (!root.TryGetProperty(WeightProperty, out var weightElement)
                || weightElement.ValueKind != JsonValueKind.Number
                || !weightElement.TryGetDouble(out var weight)
                || !double.IsFinite(weight)
                || weight <= 0d
                || weight > float.MaxValue)
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Вес учебной строки непригоден.",
                    LessonsInvalidCode);
            }

            // The capture time is read as a string and parsed with the offset preserved.
            if (!TryReadString(root, CapturedAtProperty, out var capturedAtText)
                || !DateTimeOffset.TryParseExact(
                    capturedAtText,
                    "o",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind,
                    out var capturedAt))
            {
                return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                    "Время снятия учебной строки непригодно.",
                    LessonsInvalidCode);
            }

            // The read lesson is assembled in the same shape that the product stores.
            var lesson = new TrainingExample(
                prompt!,
                response!,
                domain!,
                weight,
                capturedAt,
                sourceId);
            // The content hash is computed by the existing admission, not by a new count.
            var contentSha256 = RepositoryOwnedSupervisedTrainingAdmission
                .ComputeLessonContentSha256(lesson);
            if (!contentSha256.IsSuccess || contentSha256.Value is null)
            {
                return contentSha256
                    .MapError<RepositoryOwnedSupervisedSealedLesson>();
            }

            // The read sealed row is ready.
            return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Ok(
                new RepositoryOwnedSupervisedSealedLesson(
                    rowId!,
                    lesson,
                    contentSha256.Value,
                    lessonOrder));
        }
        catch (JsonException)
        {
            // An unparsable row is a named rejection, not an exception to the outside.
            return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                "Учебная строка не разбирается как строгий документ.",
                LessonsInvalidCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal parse failure is a rejection of the request, not an exception to the outside.
            return OperationResult<RepositoryOwnedSupervisedSealedLesson>.Fail(
                "Учебная строка не может быть прочитана.",
                LessonsInvalidCode);
        }
    }

    // Checks that a field name belongs to the canonical composition of the manifest.
    private static bool IsKnownManifestProperty(string name)
        => StringComparer.Ordinal.Equals(name, SchemaVersionProperty)
           || StringComparer.Ordinal.Equals(name, DomainProperty)
           || StringComparer.Ordinal.Equals(name, DesignPatternProperty)
           || StringComparer.Ordinal.Equals(name, DatasetVersionProperty)
           || StringComparer.Ordinal.Equals(name, LessonsFileNameProperty)
           || StringComparer.Ordinal.Equals(name, LessonsFileByteLengthProperty)
           || StringComparer.Ordinal.Equals(name, LessonsFileSha256Property)
           || StringComparer.Ordinal.Equals(name, LessonRowCountProperty)
           || StringComparer.Ordinal.Equals(name, MaterialFramingProperty)
           || StringComparer.Ordinal.Equals(name, TargetModeProperty)
           || StringComparer.Ordinal.Equals(name, OrderedRowIdsProperty)
           || StringComparer.Ordinal.Equals(name, SourceManifestProperty);

    // Checks that a field name belongs to the canonical composition of the training row.
    private static bool IsKnownLessonProperty(string name)
        => StringComparer.Ordinal.Equals(name, RowIdProperty)
           || StringComparer.Ordinal.Equals(name, PromptProperty)
           || StringComparer.Ordinal.Equals(name, ResponseProperty)
           || StringComparer.Ordinal.Equals(name, DomainProperty)
           || StringComparer.Ordinal.Equals(name, WeightProperty)
           || StringComparer.Ordinal.Equals(name, CapturedAtProperty)
           || StringComparer.Ordinal.Equals(name, SourceIdProperty);

    // Reads a string field of an object, without accepting other kinds of values.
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

    // Reads an integer field of an object, without accepting fractional and string values.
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

    // Reads a long integer field of an object by the same rules.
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

    // Converts the material framing into its canonical name.
    private static string? ToMaterialFramingName(
        RepositoryOwnedSupervisedMaterialFraming framing)
        => framing switch
        {
            // The join prompt, line feed, response: the only framing of the product.
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse =>
                PromptLineFeedResponseFramingName,
            // An unrecognized framing does not get a name and will not silently become a default.
            _ => null,
        };

    // Parses the canonical name of the material framing.
    private static bool TryParseMaterialFraming(
        string? name,
        out RepositoryOwnedSupervisedMaterialFraming framing)
    {
        // The default value: the name is not recognized.
        framing = RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse;
        // Only the product's own framing name is acknowledged.
        return StringComparer.Ordinal.Equals(
            name,
            PromptLineFeedResponseFramingName);
    }

    // Converts the target mode into its canonical name.
    private static string? ToTargetModeName(SupervisedTargetMode targetMode)
        => targetMode switch
        {
            // All shifted targets: the former mode of the product.
            SupervisedTargetMode.AllTargets => AllTargetsModeName,
            // The response only: the mode chosen by the server configuration.
            SupervisedTargetMode.ResponseTargets => ResponseTargetsModeName,
            // An unrecognized mode does not get a name.
            _ => null,
        };

    // Parses the canonical name of the target mode.
    private static bool TryParseTargetMode(
        string? name,
        out SupervisedTargetMode targetMode)
    {
        // All shifted targets are recognized by their own name.
        if (StringComparer.Ordinal.Equals(name, AllTargetsModeName))
        {
            // The mode over all shifted targets.
            targetMode = SupervisedTargetMode.AllTargets;
            return true;
        }

        // The response only is recognized by its own name.
        if (StringComparer.Ordinal.Equals(name, ResponseTargetsModeName))
        {
            // The mode over the response only.
            targetMode = SupervisedTargetMode.ResponseTargets;
            return true;
        }

        // An unknown mode name does not silently become a default.
        targetMode = SupervisedTargetMode.AllTargets;
        return false;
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

    // Proves that the path comes out of the repository root by the named parts.
    private static bool IsExpectedRepositoryChild(
        string repositoryRoot,
        string candidate,
        IReadOnlyList<string> expectedSegments)
        => IsExpectedChild(repositoryRoot, candidate, expectedSegments);

    // Converts an absolute path into a path relative to the repository.
    private static string ToRepositoryRelativePath(
        string repositoryRoot,
        string path)
    {
        // The relative path is computed from the repository root.
        var relative = Path.GetRelativePath(repositoryRoot, path)
            .Replace(Path.DirectorySeparatorChar, '/')
            .Replace(Path.AltDirectorySeparatorChar, '/');
        // Leaving the root is already impossible here: it is proven by the reassembly.
        return relative;
    }

    // Rejection of an unfit address with its own named code.
    private static OperationResult<T> InvalidAddress<T>()
        => OperationResult<T>.Fail(
            "Адрес набора уроков с учителем непригоден.",
            AddressInvalidCode);

    // Appends a string to the hash with its length in front and a shared text limit.
    private static bool AppendBoundedString(
        IncrementalHash hash,
        string? value,
        ref long aggregateUtf8Bytes)
    {
        // A missing string differs from an empty one by a negative length.
        if (value is null)
        {
            AppendInt32(hash, -1);
            return true;
        }

        // The byte length of the string is needed both for the limit and for the hash.
        var length = Encoding.UTF8.GetByteCount(value);
        // Going beyond the shared text limit is a rejection, not a truncation.
        if (length > MaximumManifestUtf8Bytes - aggregateUtf8Bytes)
            return false;
        // The shared text counter grows by the length of this string.
        aggregateUtf8Bytes += length;
        // The bytes of the string are computed once and go into the hash after their length.
        var bytes = Encoding.UTF8.GetBytes(value);
        AppendInt32(hash, bytes.Length);
        hash.AppendData(bytes);
        return true;
    }

    // Appends an integer to the hash with the least significant byte first.
    private static void AppendInt32(IncrementalHash hash, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    // Appends a long integer to the hash with the least significant byte first.
    private static void AppendInt64(IncrementalHash hash, long value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    // Path comparison with the same case sensitivity as the layout's.
    private static StringComparer PathComparer { get; }
        = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
}
