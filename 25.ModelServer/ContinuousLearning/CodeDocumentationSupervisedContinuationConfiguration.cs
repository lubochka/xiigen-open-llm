// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ModelServer;

using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;

/// <summary>
/// The source of the supervised training grants directory. This is an external dependency
/// of the configuration, so it arrives as an interface and is not created inside.
/// </summary>
internal interface ICodeDocumentationSupervisedGrantCatalogSource
{
    /// <summary>Lists the names of the grant documents in the directory.</summary>
    OperationResult<IReadOnlyList<string>> ListGrantDocuments(string catalogRoot);

    /// <summary>Reads the bytes of one grant document.</summary>
    OperationResult<byte[]> ReadGrantDocument(
        string catalogRoot,
        string documentName);
}

/// <summary>
/// The file-based source of the grants directory: it only reads bytes and parses
/// nothing. Parsing and checking belong to the configuration itself.
/// </summary>
internal sealed class FileCodeDocumentationSupervisedGrantCatalogSource
    : ICodeDocumentationSupervisedGrantCatalogSource
{
    // The limit on the number of documents in the directory: the directory is read once at start.
    private const int MaximumGrantDocumentCount = 64;

    // The limit on the number of bytes of one grant document.
    private const long MaximumGrantDocumentBytes = 1L * 1024L * 1024L;

    /// <summary>Lists the names of the grant files in the directory.</summary>
    public OperationResult<IReadOnlyList<string>> ListGrantDocuments(
        string catalogRoot)
    {
        // An empty path is not a directory.
        if (string.IsNullOrEmpty(catalogRoot))
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                "Каталог разрешений обучения с учителем назван пустым путём.",
                CodeDocumentationSupervisedContinuationConfiguration
                    .CatalogInvalidCode);
        }

        // A missing directory is a refusal, not an empty list: the difference between
        // "there is no directory" and "the directory is empty" is essential for grants.
        if (!Directory.Exists(catalogRoot))
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                "Каталога разрешений обучения с учителем нет по названному пути.",
                CodeDocumentationSupervisedContinuationConfiguration
                    .CatalogInvalidCode);
        }

        // Only the grant files at the top level of the directory are read.
        var names = Directory
            .EnumerateFiles(catalogRoot, "*.json", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrEmpty(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        // A directory that is too large is not read: it is not a grants directory.
        if (names.Length > MaximumGrantDocumentCount)
        {
            return OperationResult<IReadOnlyList<string>>.Fail(
                "В каталоге разрешений обучения с учителем слишком много документов.",
                CodeDocumentationSupervisedContinuationConfiguration
                    .CatalogInvalidCode);
        }

        // The names are returned in their stable order.
        return OperationResult<IReadOnlyList<string>>.Ok(names);
    }

    /// <summary>Reads the bytes of one grant document from the directory.</summary>
    public OperationResult<byte[]> ReadGrantDocument(
        string catalogRoot,
        string documentName)
    {
        // The document name must be exactly a file name, without path segments.
        if (string.IsNullOrEmpty(catalogRoot)
            || string.IsNullOrEmpty(documentName)
            || !StringComparer.Ordinal.Equals(
                documentName,
                Path.GetFileName(documentName)))
        {
            return OperationResult<byte[]>.Fail(
                "Имя документа разрешения непригодно.",
                CodeDocumentationSupervisedContinuationConfiguration
                    .CatalogInvalidCode);
        }

        // The full path is assembled from already verified parts.
        var path = Path.Combine(catalogRoot, documentName);
        // A missing document does not become a grant.
        if (!File.Exists(path))
        {
            return OperationResult<byte[]>.Fail(
                "Документа разрешения нет по названному пути.",
                CodeDocumentationSupervisedContinuationConfiguration
                    .CatalogInvalidCode);
        }

        // A document that is too long is not read into memory as a whole.
        if (new FileInfo(path).Length > MaximumGrantDocumentBytes)
        {
            return OperationResult<byte[]>.Fail(
                "Документ разрешения длиннее допустимого предела.",
                CodeDocumentationSupervisedContinuationConfiguration
                    .CatalogInvalidCode);
        }

        // The bytes are returned as is: parsing belongs to the configuration.
        return OperationResult<byte[]>.Ok(File.ReadAllBytes(path));
    }
}

/// <summary>
/// The already verified grant of the configuration owner together with the path segments and
/// numbers that the coordinator needs. An opaque selection resolves to exactly
/// this bundle, and it can be assembled only by reading the directory at start.
/// </summary>
internal sealed class CodeDocumentationSupervisedContinuationGrantBinding
{
    // The bundle is immutable: all values are set once when the directory is read.
    internal CodeDocumentationSupervisedContinuationGrantBinding(
        string selector,
        RepositoryOwnedSupervisedTrainingGrant grant,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion,
        string datasetVersion,
        string transactionId,
        int parentCheckpointStep,
        string runtimeConfigSha256,
        RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        RepositoryOwnedSupervisedMaterialFraming materialFraming,
        RepositoryOwnedSupervisedOptimizerSettings optimizerSettings,
        string nextLessonRowId,
        double nextLessonWeight,
        float nextLessonLearningRateBudget,
        string sourceAdmissionBasis,
        IReadOnlyList<CodeDocumentationSupervisedNextLesson>? orderedBatch = null)
    {
        // The opaque selection by which this grant is named from outside.
        Selector = selector;
        // The supervised training grant itself in its accepted type.
        Grant = grant;
        // The design pattern as a part of the path.
        DesignPatternSlug = designPatternSlug;
        // The model identity as a part of the path.
        ModelIdSlug = modelIdSlug;
        // The model version as a part of the path.
        ModelVersion = modelVersion;
        // The version of the sealed lesson set as a path segment.
        DatasetVersion = datasetVersion;
        // Identity of the training transaction to which this selection belongs.
        TransactionId = transactionId;
        // The parent step to which the grant is bound.
        ParentCheckpointStep = parentCheckpointStep;
        // The hash of the runtime settings of the selected model.
        RuntimeConfigSha256 = runtimeConfigSha256;
        // The runtime environment compatibility for finding the parent.
        RuntimeCompatibility = runtimeCompatibility;
        // The framing of the training material.
        MaterialFraming = materialFraming;
        // The optimizer settings under which the state was written.
        OptimizerSettings = optimizerSettings;
        // The fixed number of the single next lesson.
        NextLessonRowId = nextLessonRowId;
        // The weight of this lesson.
        NextLessonWeight = nextLessonWeight;
        // The learning rate budget of this lesson.
        NextLessonLearningRateBudget = nextLessonLearningRateBudget;
        // The basis for admitting the source, recorded by the configuration owner.
        SourceAdmissionBasis = sourceAdmissionBasis;
        OrderedLessons = Array.AsReadOnly((orderedBatch ??
            [new CodeDocumentationSupervisedNextLesson(nextLessonRowId, nextLessonWeight, nextLessonLearningRateBudget)]).ToArray()); // Freeze the server-owned order and every row's budgets.
        IsOrderedBatch = orderedBatch is not null;
    }

    /// <summary>The opaque selection of this grant.</summary>
    internal string Selector { get; }

    /// <summary>The supervised-only training grant.</summary>
    internal RepositoryOwnedSupervisedTrainingGrant Grant { get; }

    /// <summary>The design pattern as a path segment.</summary>
    internal string DesignPatternSlug { get; }

    /// <summary>The model identity as a path segment.</summary>
    internal string ModelIdSlug { get; }

    /// <summary>The model version as a path segment.</summary>
    internal string ModelVersion { get; }

    /// <summary>The version of the sealed lesson set.</summary>
    internal string DatasetVersion { get; }

    /// <summary>The training transaction identity of this selection.</summary>
    internal string TransactionId { get; }

    /// <summary>The parent step in the scale of the checkpoint store.</summary>
    internal int ParentCheckpointStep { get; }

    /// <summary>The hash of the runtime configuration.</summary>
    internal string RuntimeConfigSha256 { get; }

    /// <summary>The runtime environment compatibility of the chosen model.</summary>
    internal RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility { get; }

    /// <summary>The framing of the training material.</summary>
    internal RepositoryOwnedSupervisedMaterialFraming MaterialFraming { get; }

    /// <summary>The optimizer settings of this continuation.</summary>
    internal RepositoryOwnedSupervisedOptimizerSettings OptimizerSettings { get; }

    /// <summary>The fixed number of the next lesson.</summary>
    internal string NextLessonRowId { get; }

    /// <summary>The weight of the next lesson.</summary>
    internal double NextLessonWeight { get; }

    /// <summary>The learning rate budget of the next lesson.</summary>
    internal float NextLessonLearningRateBudget { get; }

    /// <summary>The basis for admitting the source.</summary>
    internal string SourceAdmissionBasis { get; }

    internal IReadOnlyList<CodeDocumentationSupervisedNextLesson> OrderedLessons { get; } // Immutable presentation constraints, including deferred rows.
    internal bool IsOrderedBatch { get; } // Explicit catalog profile; never an HTTP option.
}

/// <summary>
/// The server configuration of supervised-only training continuation. Once at
/// start it reads a separate directory of supervised training grants and can
/// resolve an opaque selection to an already verified grant.
/// </summary>
/// <remarks>
/// This is a process-level choice of the configuration owner, not a request field. The request carries
/// only the opaque selection; the domain, the path segments, the parent, the vocabulary, the lesson
/// set, the cursor and the single next lesson come from the grant.
///
/// The directory does not issue grants for arbitrary files or for the parent "latest":
/// wildcard values and the word "latest" are rejected with a named code already
/// when the directory is read, that is, before any request.
///
/// Foreign grants are not reused by this path: a research right, a preference training
/// reservation and the first update of a preference root do not issue a supervised
/// training grant. The kind of work is checked by its own name.
/// </remarks>
internal sealed class CodeDocumentationSupervisedContinuationConfiguration
{
    /// <summary>The common prefix of the public values of this configuration.</summary>
    internal const string EnvironmentPrefix =
        "XIIGEN_CODE_DOCUMENTATION_SUPERVISED_CONTINUATION_";

    /// <summary>The name of the value by which the configuration owner enables the path.</summary>
    internal const string ModeEnvironmentName = EnvironmentPrefix + "MODE";

    /// <summary>The name of the value with the path of the grants directory.</summary>
    internal const string CatalogEnvironmentName =
        EnvironmentPrefix + "GRANT_CATALOG";

    /// <summary>The only admissible kind of this path.</summary>
    internal const string SupervisedContinuationModeName =
        "SUPERVISED_ONLY_CONTINUATION";

    /// <summary>The version name of a grant document in the directory.</summary>
    internal const string GrantSchemaVersionName =
        "xiigen.supervised-only-startup-grant.v1";

    internal const string BatchGrantSchemaVersionName = "xiigen.supervised-only-startup-grant.v2";
    internal const string DeferOverContextProfileName = "OrderedBatchDeferOverContext";

    /// <summary>
    /// There is no supervised continuation configuration: the path is entirely unavailable. The code is taken
    /// from the accepted initialisation descriptor, not invented anew.
    /// </summary>
    internal const string NotConfiguredCode =
        SupervisedContinuationSessionDescriptor.NotConfiguredCode;

    /// <summary>The grants directory is unusable or unavailable.</summary>
    internal const string CatalogInvalidCode =
        "SFT_CONTINUATION_GRANT_CATALOG_INVALID";

    /// <summary>The contents of the grant document are unusable.</summary>
    internal const string GrantInvalidCode = "SFT_CONTINUATION_GRANT_INVALID";

    /// <summary>An unknown field was found in the grant document.</summary>
    internal const string GrantUnknownPropertyCode =
        "SFT_CONTINUATION_GRANT_UNKNOWN_PROPERTY";

    /// <summary>
    /// A wildcard value or the word "latest" was found in the grant:
    /// the directory does not issue rights to arbitrary files or to the parent "latest".
    /// </summary>
    internal const string GrantWildcardForbiddenCode =
        "SFT_CONTINUATION_GRANT_WILDCARD_FORBIDDEN";

    /// <summary>Two documents of the directory named one and the same selection.</summary>
    internal const string SelectorDuplicateCode =
        "SFT_CONTINUATION_SELECTOR_DUPLICATE";

    /// <summary>The opaque selection is missing from the request.</summary>
    internal const string SelectorRequiredCode =
        "SFT_CONTINUATION_SELECTOR_REQUIRED";

    /// <summary>There is no such selection in the grants directory.</summary>
    internal const string SelectorUnknownCode =
        "SFT_CONTINUATION_SELECTOR_UNKNOWN";

    // The length limit of the opaque selection.
    private const int MaximumSelectorLength = 128;

    // The nesting limit for parsing a grant document.
    private const int GrantJsonMaxDepth = 16;

    // The limit on the number of permitted rows in one grant.
    private const int MaximumAllowedRowCount = 4096;

    // Strict parsing of the grant document: no comments and no trailing commas.
    private static readonly JsonDocumentOptions GrantJsonDocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = GrantJsonMaxDepth,
    };

    // The names of the top-level fields of a grant document, and there are no others there.
    private static readonly string[] GrantTopLevelPropertyNames =
    [
        "schemaVersion",
        "selector",
        "operationKind",
        "continuationMode",
        "domain",
        "designPattern",
        "modelId",
        "modelVersion",
        "datasetVersion",
        "materialFraming",
        "targetMode",
        "contextLength",
        "expectedCursor",
        "maximumLessonsPerCall",
        "parentCheckpointStep",
        "parentManifestSha256",
        "parentWeightsSha256",
        "tokenizerSha256",
        "runtimeConfigSha256",
        "sealedDatasetManifestSha256",
        "transactionId",
        "sourceAdmissionBasis",
        "runtimeCompatibility",
        "optimizerSettings",
        "nextLesson",
        "orderedRows",
        "admissionProfile",
        "orderedLessons",
    ];

    // The names of the runtime environment compatibility fields.
    private static readonly string[] RuntimeCompatibilityPropertyNames =
    [
        "configSha256",
        "topologySha256",
        "tokenizerSha256",
        "trainerSha256",
        "schemaSha256",
        "compatibilityKey",
    ];

    // The names of the optimizer settings fields.
    private static readonly string[] OptimizerSettingsPropertyNames =
    [
        "learningRate",
        "beta1",
        "beta2",
        "weightDecay",
        "epsilon",
        "gradientClipNorm",
    ];

    // The names of the fields of the single next lesson.
    private static readonly string[] NextLessonPropertyNames =
    [
        "rowId",
        "weight",
        "learningRateBudget",
    ];

    // The names of the fields of one permitted row.
    private static readonly string[] AllowedRowPropertyNames =
    [
        "rowId",
        "sourceId",
        "contentSha256",
    ];

    // Values that would mean a right to arbitrary files or to the parent
    // "latest"; the directory does not issue such rights.
    private static readonly string[] ForbiddenWildcardValues =
    [
        "*",
        "**",
        "?",
        "any",
        "all",
        "latest",
        "newest",
        "last",
        "любой",
        "последний",
    ];

    // The kind named by the configuration owner at start.
    private readonly string? _mode;

    // The path of the grants directory named by the configuration owner at start.
    private readonly string? _catalogRoot;

    // The source of the directory: an external dependency arrives as an interface.
    private readonly ICodeDocumentationSupervisedGrantCatalogSource _source;

    // The already verified grants by their opaque selections; empty before reading.
    private readonly Dictionary<
        string,
        CodeDocumentationSupervisedContinuationGrantBinding> _bindings
        = new(StringComparer.Ordinal);

    // The flag that the directory has already been read: reading happens once.
    private bool _catalogOpened;

    // The configuration is assembled only by its own reading of the environment values.
    private CodeDocumentationSupervisedContinuationConfiguration(
        string? mode,
        string? catalogRoot,
        ICodeDocumentationSupervisedGrantCatalogSource source)
    {
        // The kind of path named by the configuration owner.
        _mode = mode;
        // The path of the grants directory named by the configuration owner.
        _catalogRoot = catalogRoot;
        // The source of the grants directory.
        _source = source;
    }

    /// <summary>
    /// Captures the configuration owner's choice by the same trusted environment read by which
    /// the neighbouring server configurations capture it. No files are read here.
    /// </summary>
    internal static CodeDocumentationSupervisedContinuationConfiguration Resolve(
        Func<string, string?> readEnvironment,
        ICodeDocumentationSupervisedGrantCatalogSource? source = null)
        => new(
            readEnvironment(ModeEnvironmentName),
            readEnvironment(CatalogEnvironmentName),
            source ?? new FileCodeDocumentationSupervisedGrantCatalogSource());

    /// <summary>
    /// The path is enabled by the configuration owner: both the kind of work and the grants
    /// directory are named. An absent configuration is the normal default state.
    /// </summary>
    internal bool IsConfigured
        => StringComparer.Ordinal.Equals(_mode, SupervisedContinuationModeName)
            && !string.IsNullOrEmpty(_catalogRoot);

    // A catalog may grant only the exact server-owned lane and runtime profile.
    internal bool MatchesStartup(RepositoryOwnedIncrementalTrainingSessionStartRequest start, int contextLength)
    {
        var opened = OpenCatalogOnce();
        return opened.IsSuccess && _bindings.Count > 0 && _bindings.Values.All(binding =>
            binding.Grant.Domain == start.DomainSlug
            && binding.DesignPatternSlug == start.DesignPatternSlug
            && binding.ModelIdSlug == start.ModelIdSlug
            && binding.ModelVersion == start.ModelVersion
            && binding.RuntimeCompatibility == start.RuntimeCompatibility
            && binding.RuntimeConfigSha256 == start.RuntimeCompatibility.ConfigSha256
            && binding.Grant.TokenizerSha256 == start.RuntimeCompatibility.TokenizerSha256
            && binding.Grant.ContextLength == contextLength);
    }

    /// <summary>
    /// Reads the grants directory once per process lifetime and returns the number
    /// of accepted grants. A repeated call does not read the directory again.
    /// </summary>
    internal OperationResult<int> OpenCatalogOnce()
    {
        // There is no configuration: the path is unavailable with a named code, without reading files.
        if (!IsConfigured)
        {
            return OperationResult<int>.Fail(
                "Серверная настройка продолжения обучения с учителем не задана.",
                NotConfiguredCode);
        }

        // The directory has already been read: the same number of accepted grants is returned.
        if (_catalogOpened)
            return OperationResult<int>.Ok(_bindings.Count);

        // The document names are read by the directory source.
        var names = _source.ListGrantDocuments(_catalogRoot!);
        if (!names.IsSuccess || names.Value is null)
            return names.MapError<int>();

        // Each document is parsed and checked separately.
        foreach (var name in names.Value)
        {
            // The document bytes are read by the same directory source.
            var bytes = _source.ReadGrantDocument(_catalogRoot!, name);
            if (!bytes.IsSuccess || bytes.Value is null)
                return bytes.MapError<int>();

            // Parsing and checking the contents of the grant.
            var binding = ReadGrantDocument(bytes.Value);
            if (!binding.IsSuccess || binding.Value is null)
                return binding.MapError<int>();

            // Two documents cannot name one and the same selection.
            if (_bindings.ContainsKey(binding.Value.Selector))
            {
                return OperationResult<int>.Fail(
                    "Два документа каталога назвали один и тот же непрозрачный выбор.",
                    SelectorDuplicateCode);
            }

            // A verified grant is remembered by its selection.
            _bindings[binding.Value.Selector] = binding.Value;
        }

        // The directory has been read; it is not reread after this.
        _catalogOpened = true;
        // The number of accepted grants is the externally observable outcome of the reading.
        return OperationResult<int>.Ok(_bindings.Count);
    }

    /// <summary>
    /// Resolves an opaque selection to the already verified grant of the configuration
    /// owner. Nothing new is checked or read here: all parsing
    /// and all checks took place once when the directory was read.
    /// </summary>
    internal OperationResult<CodeDocumentationSupervisedContinuationGrantBinding>
        ResolveGrant(string? selector)
    {
        // There is no configuration: the path is entirely unavailable, without a model and without training.
        if (!IsConfigured)
        {
            return OperationResult<
                CodeDocumentationSupervisedContinuationGrantBinding>.Fail(
                    "Серверная настройка продолжения обучения с учителем не задана.",
                    NotConfiguredCode);
        }

        // The directory is read on first access and is not reread after that.
        var opened = OpenCatalogOnce();
        if (!opened.IsSuccess)
        {
            return opened.MapError<
                CodeDocumentationSupervisedContinuationGrantBinding>();
        }

        // An empty selection does not become a grant.
        if (string.IsNullOrEmpty(selector)
            || selector.Length > MaximumSelectorLength)
        {
            return OperationResult<
                CodeDocumentationSupervisedContinuationGrantBinding>.Fail(
                    "Запрос продолжения с учителем требует непрозрачного выбора.",
                    SelectorRequiredCode);
        }

        // An unknown selection is not guessed and not pieced together from parts.
        if (!_bindings.TryGetValue(selector, out var binding))
        {
            return OperationResult<
                CodeDocumentationSupervisedContinuationGrantBinding>.Fail(
                    "Такого непрозрачного выбора в каталоге разрешений нет.",
                    SelectorUnknownCode);
        }

        // An already verified grant is returned as is.
        return OperationResult<
            CodeDocumentationSupervisedContinuationGrantBinding>.Ok(binding);
    }

    /// <summary>
    /// Returns all already verified grants issued for the named domain.
    /// The domain by itself does not replace a selection: there may be zero grants for a domain
    /// or more than one, and this is decided by the caller, not by the configuration.
    /// </summary>
    internal OperationResult<
        IReadOnlyList<CodeDocumentationSupervisedContinuationGrantBinding>>
        ResolveGrantsForDomain(string? domain)
    {
        // There is no configuration: the path is entirely unavailable, without a model and without training.
        if (!IsConfigured)
        {
            return OperationResult<
                IReadOnlyList<
                    CodeDocumentationSupervisedContinuationGrantBinding>>.Fail(
                    "Серверная настройка продолжения обучения с учителем не задана.",
                    NotConfiguredCode);
        }

        // The directory is read on first access and is not reread after that.
        var opened = OpenCatalogOnce();
        if (!opened.IsSuccess)
        {
            return opened.MapError<
                IReadOnlyList<
                    CodeDocumentationSupervisedContinuationGrantBinding>>();
        }

        // An empty domain finds no grants and is not filled in by guesses.
        if (string.IsNullOrEmpty(domain))
        {
            return OperationResult<
                IReadOnlyList<
                    CodeDocumentationSupervisedContinuationGrantBinding>>.Ok([]);
        }

        // The grants of a domain are returned in the stable order of their selections.
        return OperationResult<
            IReadOnlyList<
                CodeDocumentationSupervisedContinuationGrantBinding>>.Ok(
                _bindings.Values
                    .Where(binding => StringComparer.Ordinal.Equals(
                        binding.Grant.Domain,
                        domain))
                    .OrderBy(binding => binding.Selector, StringComparer.Ordinal)
                    .ToArray());
    }

    // Parses and checks one grant document from the directory.
    private static OperationResult<
        CodeDocumentationSupervisedContinuationGrantBinding> ReadGrantDocument(
            byte[] documentBytes)
    {
        // An empty document is not a grant.
        if (documentBytes.Length <= 0)
            return GrantInvalid("Документ разрешения пуст.");

        // Parsing is strict: unknown fields and garbage are not forgiven.
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(documentBytes, GrantJsonDocumentOptions);
        }
        catch (JsonException)
        {
            // Unusable document text does not become a grant.
            return GrantInvalid("Документ разрешения не читается как строгий JSON.");
        }

        // The document is released after all values have been read.
        using (document)
        {
            // The document root must be an object.
            var rootElement = document.RootElement;
            if (rootElement.ValueKind != JsonValueKind.Object)
                return GrantInvalid("Корень документа разрешения не объект.");

            // An unknown top-level field is a separate named refusal.
            var unknown = FindUnknownProperty(
                rootElement,
                GrantTopLevelPropertyNames);
            if (unknown is not null)
                return GrantUnknownProperty(unknown);

            // The document version name must match exactly.
            var schemaVersion = ReadText(rootElement, "schemaVersion");
            var isBatch = schemaVersion == BatchGrantSchemaVersionName;
            if (!isBatch && schemaVersion != GrantSchemaVersionName)
            {
                return GrantInvalid("Имя версии документа разрешения не то.");
            }
            if (isBatch
                ? ReadText(rootElement, "admissionProfile") != DeferOverContextProfileName
                    || rootElement.TryGetProperty("nextLesson", out _)
                : rootElement.TryGetProperty("admissionProfile", out _)
                    || rootElement.TryGetProperty("orderedLessons", out _))
                return GrantInvalid("Профиль пакета и версия разрешения не согласованы.");

            // The opaque selection: this is what the grant is found by.
            var selector = ReadText(rootElement, "selector");
            if (string.IsNullOrEmpty(selector)
                || selector!.Length > MaximumSelectorLength)
            {
                return GrantInvalid("Непрозрачный выбор разрешения непригоден.");
            }

            // The kind of work: only supervised-only training is admitted.
            var operationKind = ReadText(rootElement, "operationKind");
            if (!StringComparer.Ordinal.Equals(
                    operationKind,
                    RepositoryOwnedSupervisedTrainingAdmission
                        .SupervisedOnlyOperationKind))
            {
                return OperationResult<
                    CodeDocumentationSupervisedContinuationGrantBinding>.Fail(
                        "Разрешение названо не тем видом работы, что требует обучение с учителем.",
                        RepositoryOwnedSupervisedTrainingAdmission
                            .AdmissionRequiredCode);
            }

            // The continuation mode: a new epoch or a continuation of the former one.
            var continuationModeName = ReadText(rootElement, "continuationMode");
            var continuationMode = ReadContinuationMode(continuationModeName);
            if (continuationMode is null)
                return GrantInvalid("Режим продолжения разрешения непригоден.");

            // The path segments and the identities are read by one and the same rule.
            var domain = ReadText(rootElement, "domain");
            var designPattern = ReadText(rootElement, "designPattern");
            var modelId = ReadText(rootElement, "modelId");
            var modelVersion = ReadText(rootElement, "modelVersion");
            var datasetVersion = ReadText(rootElement, "datasetVersion");
            var transactionId = ReadText(rootElement, "transactionId");
            var sourceAdmissionBasis = ReadText(
                rootElement,
                "sourceAdmissionBasis");
            // There can be no empty path segments and no empty admission basis.
            if (string.IsNullOrEmpty(domain)
                || string.IsNullOrEmpty(designPattern)
                || string.IsNullOrEmpty(modelId)
                || string.IsNullOrEmpty(modelVersion)
                || string.IsNullOrEmpty(datasetVersion)
                || string.IsNullOrEmpty(transactionId)
                || string.IsNullOrEmpty(sourceAdmissionBasis))
            {
                return GrantInvalid("В разрешении пропущена обязательная часть.");
            }

            // Wildcard values and "latest" are rejected at once: the directory
            // does not issue rights to arbitrary files or to the parent "latest".
            var wildcard = FindForbiddenWildcard(
            [
                selector!,
                domain!,
                designPattern!,
                modelId!,
                modelVersion!,
                datasetVersion!,
                transactionId!,
            ]);
            if (wildcard is not null)
                return GrantWildcard(wildcard);

            // The material framing and the target mode are read by their names.
            var materialFraming = ReadMaterialFraming(
                ReadText(rootElement, "materialFraming"));
            if (materialFraming is null)
                return GrantInvalid("Рамка подачи материала разрешения непригодна.");
            var targetMode = ReadTargetMode(ReadText(rootElement, "targetMode"));
            if (targetMode is null)
                return GrantInvalid("Режим целей обучения разрешения непригоден.");

            // The grant's numbers are read by one rule and checked together.
            var contextLength = ReadInteger(rootElement, "contextLength");
            var expectedCursor = ReadInteger(rootElement, "expectedCursor");
            var maximumLessonsPerCall = ReadInteger(
                rootElement,
                "maximumLessonsPerCall");
            var parentCheckpointStep = ReadInteger(
                rootElement,
                "parentCheckpointStep");
            // The model window, the lesson limit and the parent step must be greater than zero,
            // and the cursor must not be negative.
            if (contextLength is null or <= 0
                || expectedCursor is null or < 0
                || maximumLessonsPerCall is null or <= 0
                || parentCheckpointStep is null or <= 0)
            {
                return GrantInvalid("Числа разрешения выходят за допустимые пределы.");
            }

            // The fingerprints of the parent, the vocabulary, the environment and the lesson set must be
            // canonical lower-case hexadecimal fingerprints.
            var parentManifestSha256 = ReadText(rootElement, "parentManifestSha256");
            var parentWeightsSha256 = ReadText(rootElement, "parentWeightsSha256");
            var tokenizerSha256 = ReadText(rootElement, "tokenizerSha256");
            var runtimeConfigSha256 = ReadText(rootElement, "runtimeConfigSha256");
            var sealedDatasetManifestSha256 = ReadText(
                rootElement,
                "sealedDatasetManifestSha256");
            if (!IsSha256Hex(parentManifestSha256)
                || !IsSha256Hex(parentWeightsSha256)
                || !IsSha256Hex(tokenizerSha256)
                || !IsSha256Hex(runtimeConfigSha256)
                || !IsSha256Hex(sealedDatasetManifestSha256))
            {
                return GrantInvalid("Отпечатки разрешения непригодны.");
            }

            // The runtime environment compatibility is read as its own nested object.
            var runtimeCompatibility = ReadRuntimeCompatibility(rootElement);
            if (!runtimeCompatibility.IsSuccess
                || runtimeCompatibility.Value is null)
            {
                return runtimeCompatibility.MapError<
                    CodeDocumentationSupervisedContinuationGrantBinding>();
            }

            // The optimizer settings are read as their own nested object.
            var optimizerSettings = ReadOptimizerSettings(rootElement);
            if (!optimizerSettings.IsSuccess || optimizerSettings.Value is null)
            {
                return optimizerSettings.MapError<
                    CodeDocumentationSupervisedContinuationGrantBinding>();
            }

            // The single next lesson with its weight and rate budget.
            var selectedLessons = ReadSelectedLessons(rootElement, isBatch);
            if (!selectedLessons.IsSuccess || selectedLessons.Value is null)
            {
                return selectedLessons.MapError<
                    CodeDocumentationSupervisedContinuationGrantBinding>();
            }
            var nextLesson = selectedLessons.Value[0]; // Legacy fields remain an exact view of the first row.

            // The ordered row numbers and their fingerprints in training order.
            var allowedRows = ReadAllowedRows(rootElement);
            if (!allowedRows.IsSuccess || allowedRows.Value is null)
            {
                return allowedRows.MapError<
                    CodeDocumentationSupervisedContinuationGrantBinding>();
            }

            // The expected cursor must point inside the permitted rows, otherwise
            // there is simply no next lesson in the grant.
            if (expectedCursor.Value >= allowedRows.Value.Count)
                return GrantInvalid("Ожидаемый курсор разрешения вне его строк.");

            // The next lesson must be exactly the row that the expected cursor
            // looks at: the next lesson is not chosen by guesses.
            if (selectedLessons.Value.Count > maximumLessonsPerCall.Value
                || selectedLessons.Value.Count > allowedRows.Value.Count - expectedCursor.Value
                || selectedLessons.Value.Where((lesson, index) =>
                    lesson.RowId != allowedRows.Value[expectedCursor.Value + index].RowId).Any())
            {
                return GrantInvalid(
                    "Следующий урок разрешения не совпал со строкой ожидаемого курсора.");
            }

            // The grant is assembled in its accepted type from already verified parts.
            var grant = new RepositoryOwnedSupervisedTrainingGrant(
                operationKind,
                continuationMode.Value,
                domain,
                targetMode.Value,
                contextLength.Value,
                expectedCursor.Value,
                maximumLessonsPerCall.Value,
                parentManifestSha256,
                parentWeightsSha256,
                tokenizerSha256,
                sealedDatasetManifestSha256,
                allowedRows.Value);

            // The bundle is given to the coordinator as an already verified grant.
            return OperationResult<
                CodeDocumentationSupervisedContinuationGrantBinding>.Ok(
                    new CodeDocumentationSupervisedContinuationGrantBinding(
                        selector!,
                        grant,
                        designPattern!,
                        modelId!,
                        modelVersion!,
                        datasetVersion!,
                        transactionId!,
                        parentCheckpointStep.Value,
                        runtimeConfigSha256!,
                        runtimeCompatibility.Value,
                        materialFraming.Value,
                        optimizerSettings.Value,
                        nextLesson.RowId,
                        nextLesson.Weight,
                        nextLesson.LearningRateBudget,
                        sourceAdmissionBasis!,
                        isBatch ? selectedLessons.Value : null));
        }
    }

    // Reads the runtime environment compatibility from the nested object of the grant.
    private static OperationResult<RepositoryOwnedModelRuntimeCompatibility>
        ReadRuntimeCompatibility(JsonElement rootElement)
    {
        // The nested object is mandatory.
        if (!rootElement.TryGetProperty("runtimeCompatibility", out var element)
            || element.ValueKind != JsonValueKind.Object)
        {
            return OperationResult<RepositoryOwnedModelRuntimeCompatibility>.Fail(
                "В разрешении нет пригодной совместимости среды выполнения.",
                GrantInvalidCode);
        }

        // An unknown field inside the object is the same named refusal.
        var unknown = FindUnknownProperty(
            element,
            RuntimeCompatibilityPropertyNames);
        if (unknown is not null)
        {
            return OperationResult<RepositoryOwnedModelRuntimeCompatibility>.Fail(
                "В совместимости среды выполнения встретилось неизвестное поле: "
                    + unknown,
                GrantUnknownPropertyCode);
        }

        // Five fingerprints and one compatibility key.
        var configSha256 = ReadText(element, "configSha256");
        var topologySha256 = ReadText(element, "topologySha256");
        var tokenizerSha256 = ReadText(element, "tokenizerSha256");
        var trainerSha256 = ReadText(element, "trainerSha256");
        var schemaSha256 = ReadText(element, "schemaSha256");
        var compatibilityKey = ReadText(element, "compatibilityKey");
        // The fingerprints must be canonical, the key non-empty and without wildcards.
        if (!IsSha256Hex(configSha256)
            || !IsSha256Hex(topologySha256)
            || !IsSha256Hex(tokenizerSha256)
            || !IsSha256Hex(trainerSha256)
            || !IsSha256Hex(schemaSha256)
            || string.IsNullOrEmpty(compatibilityKey))
        {
            return OperationResult<RepositoryOwnedModelRuntimeCompatibility>.Fail(
                "Совместимость среды выполнения разрешения непригодна.",
                GrantInvalidCode);
        }

        // A wildcard compatibility key does not become a right either.
        if (FindForbiddenWildcard([compatibilityKey!]) is not null)
        {
            return OperationResult<RepositoryOwnedModelRuntimeCompatibility>.Fail(
                "Ключ совместимости среды выполнения назван подстановочным значением.",
                GrantWildcardForbiddenCode);
        }

        // The compatibility is assembled in its accepted type.
        return OperationResult<RepositoryOwnedModelRuntimeCompatibility>.Ok(
            new RepositoryOwnedModelRuntimeCompatibility(
                configSha256!,
                topologySha256!,
                tokenizerSha256!,
                trainerSha256!,
                schemaSha256!,
                compatibilityKey!));
    }

    // Reads the optimizer settings from the nested object of the grant.
    private static OperationResult<RepositoryOwnedSupervisedOptimizerSettings>
        ReadOptimizerSettings(JsonElement rootElement)
    {
        // The nested object is mandatory.
        if (!rootElement.TryGetProperty("optimizerSettings", out var element)
            || element.ValueKind != JsonValueKind.Object)
        {
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "В разрешении нет пригодных настроек оптимизатора.",
                GrantInvalidCode);
        }

        // An unknown field inside the object is the same named refusal.
        var unknown = FindUnknownProperty(element, OptimizerSettingsPropertyNames);
        if (unknown is not null)
        {
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "В настройках оптимизатора встретилось неизвестное поле: " + unknown,
                GrantUnknownPropertyCode);
        }

        // Six numbers of the optimizer settings.
        var learningRate = ReadSingle(element, "learningRate");
        var beta1 = ReadSingle(element, "beta1");
        var beta2 = ReadSingle(element, "beta2");
        var weightDecay = ReadSingle(element, "weightDecay");
        var epsilon = ReadSingle(element, "epsilon");
        var gradientClipNorm = ReadSingle(element, "gradientClipNorm");
        // A missing number does not become a setting.
        if (learningRate is null
            || beta1 is null
            || beta2 is null
            || weightDecay is null
            || epsilon is null
            || gradientClipNorm is null)
        {
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "В настройках оптимизатора разрешения пропущено число.",
                GrantInvalidCode);
        }

        // The usability of the contents is checked by the accepted settings type itself.
        var settings = new RepositoryOwnedSupervisedOptimizerSettings(
            learningRate.Value,
            beta1.Value,
            beta2.Value,
            weightDecay.Value,
            epsilon.Value,
            gradientClipNorm.Value);
        if (!settings.IsWellFormed)
        {
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "Настройки оптимизатора разрешения непригодны по своему составу.",
                GrantInvalidCode);
        }

        // The verified settings are returned as is.
        return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Ok(
            settings);
    }

    // The single next lesson of the grant: number, weight and rate budget.
    private static OperationResult<CodeDocumentationSupervisedNextLesson>
        ReadNextLesson(JsonElement rootElement)
    {
        // The nested object is mandatory.
        if (!rootElement.TryGetProperty("nextLesson", out var element)
            || element.ValueKind != JsonValueKind.Object)
        {
            return OperationResult<CodeDocumentationSupervisedNextLesson>.Fail(
                "В разрешении нет пригодного следующего урока.",
                GrantInvalidCode);
        }

        return ReadLessonConstraints(element); // Both catalog versions use the same numeric and field validation.
    }

    private static OperationResult<IReadOnlyList<CodeDocumentationSupervisedNextLesson>> ReadSelectedLessons(
        JsonElement root, bool isBatch)
    {
        if (!isBatch)
        {
            var single = ReadNextLesson(root);
            return !single.IsSuccess || single.Value is null
                ? single.MapError<IReadOnlyList<CodeDocumentationSupervisedNextLesson>>()
                : OperationResult<IReadOnlyList<CodeDocumentationSupervisedNextLesson>>.Ok([single.Value]);
        }
        if (!root.TryGetProperty("orderedLessons", out var rows) || rows.ValueKind != JsonValueKind.Array
            || rows.GetArrayLength() is < 1 or > MaximumAllowedRowCount)
            return OperationResult<IReadOnlyList<CodeDocumentationSupervisedNextLesson>>.Fail(
                "Пакет требует упорядоченных ограничений каждого урока.", GrantInvalidCode);
        var result = new List<CodeDocumentationSupervisedNextLesson>();
        foreach (var row in rows.EnumerateArray())
        {
            var parsed = ReadLessonConstraints(row);
            if (!parsed.IsSuccess || parsed.Value is null)
                return parsed.MapError<IReadOnlyList<CodeDocumentationSupervisedNextLesson>>();
            result.Add(parsed.Value);
        }
        return OperationResult<IReadOnlyList<CodeDocumentationSupervisedNextLesson>>.Ok(Array.AsReadOnly(result.ToArray()));
    }

    private static OperationResult<CodeDocumentationSupervisedNextLesson> ReadLessonConstraints(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return OperationResult<CodeDocumentationSupervisedNextLesson>.Fail("Ограничения урока не объект.", GrantInvalidCode);

        // An unknown field inside the object is the same named refusal.
        var unknown = FindUnknownProperty(element, NextLessonPropertyNames);
        if (unknown is not null)
        {
            return OperationResult<CodeDocumentationSupervisedNextLesson>.Fail(
                "В следующем уроке встретилось неизвестное поле: " + unknown,
                GrantUnknownPropertyCode);
        }

        // The lesson number, its weight and learning rate budget.
        var rowId = ReadText(element, "rowId");
        var weight = ReadDouble(element, "weight");
        var learningRateBudget = ReadSingle(element, "learningRateBudget");
        // An empty number, an unusable weight or an unusable budget will not become a lesson.
        if (string.IsNullOrEmpty(rowId)
            || weight is null
            || !double.IsFinite(weight.Value)
            || weight.Value <= 0d
            || learningRateBudget is null
            || !float.IsFinite(learningRateBudget.Value)
            || learningRateBudget.Value <= 0f)
        {
            return OperationResult<CodeDocumentationSupervisedNextLesson>.Fail(
                "Следующий урок разрешения непригоден.",
                GrantInvalidCode);
        }

        // A wildcard lesson number does not become a right either.
        if (FindForbiddenWildcard([rowId!]) is not null)
        {
            return OperationResult<CodeDocumentationSupervisedNextLesson>.Fail(
                "Номер следующего урока назван подстановочным значением.",
                GrantWildcardForbiddenCode);
        }

        // The verified next lesson is returned as a bundle of three values.
        return OperationResult<CodeDocumentationSupervisedNextLesson>.Ok(
            new CodeDocumentationSupervisedNextLesson(
                rowId!,
                weight.Value,
                learningRateBudget.Value));
    }

    // Ordered permitted rows: number, source and content fingerprint.
    private static OperationResult<IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>
        ReadAllowedRows(JsonElement rootElement)
    {
        // The row array is mandatory: without it there is nothing to permit.
        if (!rootElement.TryGetProperty("orderedRows", out var element)
            || element.ValueKind != JsonValueKind.Array)
        {
            return OperationResult<
                IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Fail(
                    "В разрешении нет пригодного списка разрешённых строк.",
                    GrantInvalidCode);
        }

        // The rows are collected in the order in which the configuration owner wrote them.
        var rows = new List<RepositoryOwnedSupervisedGrantRow>();
        // A repeated row number is not a grant.
        var seenRowIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rowElement in element.EnumerateArray())
        {
            // Each row must be an object.
            if (rowElement.ValueKind != JsonValueKind.Object)
            {
                return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Fail(
                        "Разрешённая строка не объект.",
                        GrantInvalidCode);
            }

            // An unknown field inside a row is the same named refusal.
            var unknown = FindUnknownProperty(rowElement, AllowedRowPropertyNames);
            if (unknown is not null)
            {
                return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Fail(
                        "В разрешённой строке встретилось неизвестное поле: "
                            + unknown,
                        GrantUnknownPropertyCode);
            }

            // The row number, its source and its content fingerprint.
            var rowId = ReadText(rowElement, "rowId");
            var sourceId = ReadText(rowElement, "sourceId");
            var contentSha256 = ReadText(rowElement, "contentSha256");
            // An empty number, an empty source or an unusable fingerprint is not acceptable.
            if (string.IsNullOrEmpty(rowId)
                || string.IsNullOrEmpty(sourceId)
                || !IsSha256Hex(contentSha256))
            {
                return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Fail(
                        "Разрешённая строка непригодна по своему составу.",
                        GrantInvalidCode);
            }

            // A wildcard number or source does not become a right.
            if (FindForbiddenWildcard([rowId!, sourceId!]) is not null)
            {
                return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Fail(
                        "Разрешённая строка названа подстановочным значением.",
                        GrantWildcardForbiddenCode);
            }

            // A repeated row number is rejected before the grant is assembled.
            if (!seenRowIds.Add(rowId!))
            {
                return OperationResult<
                    IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Fail(
                        "Номер разрешённой строки повторился.",
                        GrantInvalidCode);
            }

            // The row is accepted in its accepted type.
            rows.Add(new RepositoryOwnedSupervisedGrantRow(
                rowId,
                sourceId,
                contentSha256));
        }

        // An empty or too long list of rows is not a grant.
        if (rows.Count <= 0 || rows.Count > MaximumAllowedRowCount)
        {
            return OperationResult<
                IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Fail(
                    "Список разрешённых строк пуст или длиннее предела.",
                    GrantInvalidCode);
        }

        // The rows are returned in their immutable training order.
        return OperationResult<IReadOnlyList<RepositoryOwnedSupervisedGrantRow>>.Ok(
            rows);
    }

    // The name of the object's first unknown field, or null if there are none.
    private static string? FindUnknownProperty(
        JsonElement element,
        IReadOnlyList<string> knownPropertyNames)
    {
        // The fields are iterated in their actual order.
        foreach (var property in element.EnumerateObject())
        {
            // A known name is skipped.
            if (knownPropertyNames.Contains(property.Name, StringComparer.Ordinal))
                continue;
            // The first unknown name is the answer.
            return property.Name;
        }

        // There are no unknown fields.
        return null;
    }

    // The first wildcard value of the set, or null if there are none.
    private static string? FindForbiddenWildcard(IReadOnlyList<string> values)
    {
        // The values are iterated in their order.
        foreach (var value in values)
        {
            // An empty value is checked separately, by the check of its own contents.
            if (string.IsNullOrEmpty(value))
                continue;
            // A direct match with a forbidden value, ignoring case.
            if (ForbiddenWildcardValues.Contains(value, StringComparer.OrdinalIgnoreCase))
                return value;
            // Wildcard characters inside a value are forbidden too.
            if (value.Contains('*', StringComparison.Ordinal)
                || value.Contains('?', StringComparison.Ordinal))
            {
                return value;
            }
        }

        // There are no wildcard values.
        return null;
    }

    // The continuation mode name into its accepted value.
    private static RepositoryOwnedSupervisedContinuationMode? ReadContinuationMode(
        string? name)
        => name switch
        {
            // A new epoch of supervised lessons from a compatible parent.
            "NewSftEpoch" => RepositoryOwnedSupervisedContinuationMode.NewSftEpoch,
            // Continuation of an already published sequence of lessons.
            "ResumeSft" => RepositoryOwnedSupervisedContinuationMode.ResumeSft,
            // Other names are not a mode.
            _ => null,
        };

    // The material framing name into its accepted value.
    private static RepositoryOwnedSupervisedMaterialFraming? ReadMaterialFraming(
        string? name)
        => StringComparer.Ordinal.Equals(
            name,
            RepositoryOwnedSupervisedContinuationState
                .PromptLineFeedResponseFramingName)
            // Prompt, line feed, response: the same framing as in the accepted layer.
            ? RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse
            // Other names are not a framing.
            : null;

    // The training target mode name into its accepted value.
    private static SupervisedTargetMode? ReadTargetMode(string? name)
    {
        // All shifted targets: the same name as in the accepted state layer.
        if (StringComparer.Ordinal.Equals(
                name,
                RepositoryOwnedSupervisedContinuationState.AllTargetsModeName))
        {
            return SupervisedTargetMode.AllTargets;
        }

        // Only the answer targets: the same name as in the accepted state layer.
        if (StringComparer.Ordinal.Equals(
                name,
                RepositoryOwnedSupervisedContinuationState.ResponseTargetsModeName))
        {
            return SupervisedTargetMode.ResponseTargets;
        }

        // Other names are not a target mode.
        return null;
    }

    // The text value of the named field, or null.
    private static string? ReadText(JsonElement element, string propertyName)
        => element.TryGetProperty(propertyName, out var value)
            && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // The integer value of the named field, or null.
    private static int? ReadInteger(JsonElement element, string propertyName)
        => element.TryGetProperty(propertyName, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt32(out var number)
            ? number
            : null;

    // A single-precision floating-point value, or null.
    private static float? ReadSingle(JsonElement element, string propertyName)
        => element.TryGetProperty(propertyName, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetSingle(out var number)
            ? number
            : null;

    // A double-precision floating-point value, or null.
    private static double? ReadDouble(JsonElement element, string propertyName)
        => element.TryGetProperty(propertyName, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetDouble(out var number)
            ? number
            : null;

    // A canonical lower-case hexadecimal fingerprint of sixty-four
    // characters: the neighbouring server configurations check it by the same rule.
    private static bool IsSha256Hex(string? text)
        => text is { Length: 64 }
            && text.All(symbol => symbol is >= '0' and <= '9' or >= 'a' and <= 'f');

    // One typed refusal about unusable grant contents.
    private static OperationResult<
        CodeDocumentationSupervisedContinuationGrantBinding> GrantInvalid(
            string humanMessage)
        => OperationResult<
            CodeDocumentationSupervisedContinuationGrantBinding>.Fail(
                humanMessage,
                GrantInvalidCode);

    // One typed refusal about an unknown grant field.
    private static OperationResult<
        CodeDocumentationSupervisedContinuationGrantBinding>
        GrantUnknownProperty(string propertyName)
        => OperationResult<
            CodeDocumentationSupervisedContinuationGrantBinding>.Fail(
                "В документе разрешения встретилось неизвестное поле: "
                    + propertyName,
                GrantUnknownPropertyCode);

    // One typed refusal about a wildcard value in the grant.
    private static OperationResult<
        CodeDocumentationSupervisedContinuationGrantBinding> GrantWildcard(
            string value)
        => OperationResult<
            CodeDocumentationSupervisedContinuationGrantBinding>.Fail(
                "Каталог не выдаёт права на любые файлы и на родителя «последний»: "
                    + value,
                GrantWildcardForbiddenCode);
}

/// <summary>
/// The single next lesson of the grant: its fixed number, weight and learning rate
/// budget. The three values lie together because the grant names
/// exactly one next lesson, not a list.
/// </summary>
internal sealed record CodeDocumentationSupervisedNextLesson(
    string RowId,
    double Weight,
    float LearningRateBudget);
