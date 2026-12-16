// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace CodeDocBatchRunner;

using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;
using ModelServer.Http;
using TrainableRouter.Training;

public static class CodeDocumentationBatchRunnerCli
{
    private const string InvalidCliErrorCode =
        "CODE_DOCUMENTATION_BATCH_RUNNER_CLI_INVALID";
    private const string SummaryFileName = "code-doc-batch-run-summary.json";
    private const string ReportFileName = "LOOK-LIKE-RUN-REPORT.md";
    private const string LegacyEvaluationPairsFileName =
        "code-doc-routing-dpo-pairs.jsonl";
    private const string HeldOutCasesFileName = "code-doc-heldout-cases.jsonl";
    private const string DefaultResultRoot =
        @"C:\Projects\llm_mvp_core\experiments-v2\CODE-DOC-BATCH-RUNNER\results";
    private const int DefaultModelServerTimeoutSeconds = 21_600;
    private const int MaximumModelServerTimeoutSeconds = 86_400;

    private static readonly JsonSerializerOptions SummaryJsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly JsonSerializerOptions JsonLineOptions = new();

    public static Task<int> RunAsync(
        string[] args,
        CancellationToken cancellationToken = default)
        => RunAsync(
            args,
            CodeDocumentationBatchRunnerDependencies.Production,
            cancellationToken);

    public static async Task<int> RunAsync(
        string[] args,
        CodeDocumentationBatchRunnerDependencies dependencies,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(dependencies);

        var invocation = BuildInvocation(args, dependencies);
        if (!invocation.IsSuccess)
        {
            dependencies.WriteStdErr(
                $"{invocation.ErrorCode}: {invocation.ErrorMessage}");
            dependencies.WriteStdErr(Usage());
            return 1;
        }

        if (invocation.Value!.ShowHelp)
        {
            dependencies.WriteStdOut(Usage());
            return 0;
        }

        var request = invocation.Value;
        if (request.OneLessonSelector is not null)
        {
            if (request.ModelServerBaseUri is null ||
                dependencies.PreflightOneLessonAsync is null)
            {
                dependencies.WriteStdErr(
                    "CODE_DOCUMENTATION_ONE_LESSON_PREFLIGHT_UNAVAILABLE: the local ModelServer preflight is not configured.");
                return 1;
            }

            var preflight = await dependencies.PreflightOneLessonAsync(
                    request.ModelServerBaseUri,
                    request.OneLessonSelector,
                    request.ModelServerTimeout,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!preflight.IsSuccess || preflight.Value is null)
            {
                dependencies.WriteStdErr(
                    $"{preflight.ErrorCode}: {preflight.ErrorMessage}");
                return 1;
            }

            var identity = preflight.Value;
            if (StringComparer.Ordinal.Equals(identity.Disposition, "TerminalReplay") ||
                StringComparer.Ordinal.Equals(identity.Disposition, "Completed"))
            {
                var outcomeSha256 = identity.TerminalOutcomeSha256;
                if (!identity.TerminalOutcome.HasValue ||
                    identity.TerminalOutcome.Value.ValueKind != JsonValueKind.Object ||
                    outcomeSha256 is not { Length: 64 } ||
                    !outcomeSha256.All(character =>
                        character is >= '0' and <= '9' or >= 'a' and <= 'f'))
                {
                    dependencies.WriteStdErr(
                        "CODE_DOCUMENTATION_ONE_LESSON_PREFLIGHT_RESPONSE_INVALID: terminal replay did not contain its canonical outcome and frame hash.");
                    return 1;
                }

                dependencies.WriteStdOut(
                    $"One-lesson {(identity.Disposition == "Completed" ? "completed" : "terminal replay")}: objective={identity.ObjectiveId}; run={identity.TrainingRunId}; " +
                    $"binding_sha256={identity.BindingSha256}; session={identity.SessionId}; revision={identity.SessionRevision}; " +
                    $"outcome_sha256={outcomeSha256}; terminal_outcome={identity.TerminalOutcome.Value.GetRawText()}.");
                return 0;
            }

            dependencies.WriteStdOut(
                $"One-lesson preflight {identity.Disposition}: objective={identity.ObjectiveId}; run={identity.TrainingRunId}; binding_sha256={identity.BindingSha256}; revision={identity.SessionRevision}.");
            return 0;
        }

        dependencies.CreateDirectory(request.RunRoot);

        var startedAt = dependencies.Now();
        var result = await dependencies
            .RunBatchAsync(
                request.TrainPath,
                request.HeldOutPath,
                cancellationToken,
                request.RepositoryOwnedDpoOptions)
            .ConfigureAwait(false);
        var completedAt = dependencies.Now();

        if (!result.IsSuccess)
        {
            var failure = BuildFailureSummary(
                request,
                result.ErrorCode,
                result.ErrorMessage,
                startedAt,
                completedAt);
            await dependencies.WriteTextAsync(
                    Path.Combine(request.RunRoot, SummaryFileName),
                    JsonSerializer.Serialize(failure, SummaryJsonOptions),
                    Encoding.UTF8,
                    cancellationToken)
                .ConfigureAwait(false);
            await dependencies.WriteTextAsync(
                    Path.Combine(request.RunRoot, ReportFileName),
                    BuildFailureReport(failure),
                    Encoding.UTF8,
                    cancellationToken)
                .ConfigureAwait(false);
            dependencies.WriteStdErr($"{result.ErrorCode}: {result.ErrorMessage}");
            return 1;
        }

        var value = result.Value!;
        CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse?
            modelServerPublication = null;
        if (request.ModelServerBaseUri is not null)
        {
            var publication = await PublishRepositoryOwnedDpoAsync(
                    request,
                    value,
                    dependencies,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!publication.IsSuccess || publication.Value is null)
            {
                var failure = BuildFailureSummary(
                    request,
                    publication.ErrorCode,
                    publication.ErrorMessage,
                    startedAt,
                    dependencies.Now());
                await dependencies.WriteTextAsync(
                        Path.Combine(request.RunRoot, SummaryFileName),
                        JsonSerializer.Serialize(failure, SummaryJsonOptions),
                        Encoding.UTF8,
                        cancellationToken)
                    .ConfigureAwait(false);
                await dependencies.WriteTextAsync(
                        Path.Combine(request.RunRoot, ReportFileName),
                        BuildFailureReport(failure),
                        Encoding.UTF8,
                        cancellationToken)
                    .ConfigureAwait(false);
                dependencies.WriteStdErr(
                    $"{publication.ErrorCode}: {publication.ErrorMessage}");
                dependencies.WriteStdErr(
                    "Checkpoint модели не заявлен: публикация через ModelServer не подтверждена.");
                return 1;
            }

            modelServerPublication = publication.Value;
            completedAt = dependencies.Now();
        }

        var summary = BuildPassSummary(
            request,
            value,
            modelServerPublication,
            startedAt,
            completedAt);
        await dependencies.WriteTextAsync(
                Path.Combine(request.RunRoot, SummaryFileName),
                JsonSerializer.Serialize(summary, SummaryJsonOptions),
                Encoding.UTF8,
                cancellationToken)
            .ConfigureAwait(false);
        await dependencies.WriteLinesAsync(
                Path.Combine(request.RunRoot, LegacyEvaluationPairsFileName),
                value.DpoPairs.Select(pair => JsonSerializer.Serialize(new
                {
                    id = pair.PairId,
                    prompt = pair.ASide,
                    chosen = pair.Chosen,
                    rejected = pair.Rejected,
                    role = "legacy evaluation-only routing pair"
                }, JsonLineOptions)),
                Encoding.UTF8,
                cancellationToken)
            .ConfigureAwait(false);
        await dependencies.WriteLinesAsync(
                Path.Combine(request.RunRoot, HeldOutCasesFileName),
                value.Cases.Select(item =>
                    JsonSerializer.Serialize(item, JsonLineOptions)),
                Encoding.UTF8,
                cancellationToken)
            .ConfigureAwait(false);
        await dependencies.WriteTextAsync(
                Path.Combine(request.RunRoot, ReportFileName),
                BuildPassReport(summary),
                Encoding.UTF8,
                cancellationToken)
            .ConfigureAwait(false);

        dependencies.WriteStdOut($"Запуск: {request.RunId}");
        dependencies.WriteStdOut(
            $"Точность маршрутизации: {value.RoutingAccuracy:0.000}");
        dependencies.WriteStdOut(
            $"Точность source-gate: {value.SourceGateAccuracy:0.000}");
        dependencies.WriteStdOut(
            $"Точность version-gate: {value.VersionGateAccuracy:0.000}");
        dependencies.WriteStdOut(
            $"Точность transit-gate: {value.TransitGateAccuracy:0.000}");
        dependencies.WriteStdOut(
            $"Repository-owned DPO пар: {value.RepositoryOwnedDpoPairs.Length}");
        dependencies.WriteStdOut(
            $"Legacy evaluation-only пар: {value.DpoPairs.Length}");
        WriteRepositoryOwnedDpoStdOut(value, modelServerPublication, dependencies);
        dependencies.WriteStdOut($"CPU ms: {value.CpuMilliseconds:0.###}");
        dependencies.WriteStdOut(
            $"Peak RAM MB: {value.PeakWorkingSetMb:0.###}");
        dependencies.WriteStdOut($"Каталог результата: {request.RunRoot}");
        return 0;
    }

    private static async Task<OperationResult<
        CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse>>
        PublishRepositoryOwnedDpoAsync(
            CodeDocumentationBatchRunnerInvocation request,
            CodeDocumentationTrainingRunResult value,
            CodeDocumentationBatchRunnerDependencies dependencies,
            CancellationToken cancellationToken)
    {
        if (value.RepositoryOwnedDpoReceipt is null)
        {
            return OperationResult<
                CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse>.Fail(
                "ModelServer publication was requested, but the batch run did not return a repository-owned DPO receipt.",
                CodeDocumentationRepositoryOwnedDpoTrainingModelServerClient
                    .ReceiptRequiredErrorCode);
        }

        if (request.ModelServerBaseUri is null ||
            string.IsNullOrWhiteSpace(request.RepositoryOwnedDomainSlug) ||
            string.IsNullOrWhiteSpace(request.RepositoryOwnedDesignPatternSlug) ||
            string.IsNullOrWhiteSpace(request.RepositoryOwnedDatasetVersion))
        {
            return OperationResult<
                CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse>.Fail(
                "ModelServer publication requires repository-owned DPO coordinates and an explicit base URI.",
                CodeDocumentationRepositoryOwnedDpoTrainingModelServerClient
                    .InvalidRequestErrorCode);
        }

        // Human reason: after the DPO receipt exists, the CLI asks the server
        // exactly once to load the latest compatible parent and publish the
        // child checkpoint. No client-side model authority is included here.
        return await dependencies.PublishRepositoryOwnedDpoAsync(
                new CodeDocumentationRepositoryOwnedDpoTrainingModelServerRequest(
                    request.ModelServerBaseUri,
                    request.RepositoryOwnedDomainSlug,
                    request.RepositoryOwnedDesignPatternSlug,
                    request.RepositoryOwnedDatasetVersion,
                    request.RunId,
                    value,
                    [
                        "code-doc-batch-runner:" + request.RunId,
                        "code-doc-batch-runner:model-server-bridge"
                    ],
                    request.ModelServerTimeout),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static void WriteRepositoryOwnedDpoStdOut(
        CodeDocumentationTrainingRunResult value,
        CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse?
            modelServerPublication,
        CodeDocumentationBatchRunnerDependencies dependencies)
    {
        var receipt = value.RepositoryOwnedDpoReceipt;
        if (receipt is null)
        {
            dependencies.WriteStdOut(
                "Repository-owned DPO: не запрошен; checkpoint модели не заявлен.");
            return;
        }

        dependencies.WriteStdOut(
            $"DPO manifest: {receipt.RepositoryRelativeManifestPath}");
        dependencies.WriteStdOut($"DPO hash: {receipt.ManifestSha256}");
        dependencies.WriteStdOut($"DPO пар в manifest: {receipt.PairCount}");

        if (modelServerPublication is null)
        {
            dependencies.WriteStdOut(
                "ModelServer URI не указан: режим DPO-only, checkpoint модели не заявлен.");
            return;
        }

        dependencies.WriteStdOut(
            $"Parent checkpoint step: {modelServerPublication.ParentCheckpointStep}");
        dependencies.WriteStdOut(
            $"Новый checkpoint step: {modelServerPublication.PublishedCheckpointStep}");
        dependencies.WriteStdOut(
            $"Weights: {modelServerPublication.PublishedWeightsRelativePath}");
        dependencies.WriteStdOut(
            $"Manifest: {modelServerPublication.PublishedManifestRelativePath}");
    }

    private static OperationResult<CodeDocumentationBatchRunnerInvocation>
        BuildInvocation(
            string[] args,
            CodeDocumentationBatchRunnerDependencies dependencies)
    {
        var parsed = ParseArgs(args, dependencies.Now);
        if (!parsed.IsSuccess || parsed.Value is null)
            return parsed.MapError<CodeDocumentationBatchRunnerInvocation>();

        if (parsed.Value.ShowHelp)
        {
            return OperationResult<CodeDocumentationBatchRunnerInvocation>.Ok(
                parsed.Value.ToInvocation(
                    "",
                    null,
                    null,
                    null,
                    null,
                    null,
                    CodeDocumentationRepositoryOwnedDpoTrainingWireContract
                        .DefaultTimeout));
        }

        var options = parsed.Value;
        var oneLessonPreflightRequested =
            options.PresentOptions.Contains("--one-lesson-objective") ||
            options.PresentOptions.Contains("--one-lesson-grant");
        if (oneLessonPreflightRequested)
        {
            if (options.PositionalArgumentCount != 0 ||
                options.PresentOptions.Any(option =>
                    !IsOneLessonPreflightOption(option)) ||
                string.IsNullOrWhiteSpace(options.OneLessonObjectiveId) ||
                string.IsNullOrWhiteSpace(options.OneLessonGrantSelector) ||
                string.IsNullOrWhiteSpace(options.ModelServerBaseUri))
            {
                return Invalid(
                    "One-lesson preflight requires only --one-lesson-objective, --one-lesson-grant and --model-server-base-uri; caller input paths/configuration are not accepted.");
            }

            var selector = new CodeDocumentationOneLessonSelectorV1(
                options.OneLessonObjectiveId,
                options.OneLessonGrantSelector);
            if (!CodeDocumentationOneLessonSelectorV1.IsValidSelectorShape(selector))
            {
                return Invalid(
                    "One-lesson selector values must be trimmed, non-empty strings within the supported length limits and contain no control characters.");
            }

            var baseUri = ResolveModelServerBaseUri(
                options.ModelServerBaseUri);
            if (baseUri is null)
                return Invalid("One-lesson preflight requires a safe loopback ModelServer root URI.");

            return OperationResult<CodeDocumentationBatchRunnerInvocation>.Ok(
                options.ToInvocation(
                    "",
                    null,
                    null,
                    null,
                    null,
                    baseUri,
                    TimeSpan.FromSeconds(options.ModelServerTimeoutSeconds),
                    selector));
        }

        if (string.IsNullOrWhiteSpace(options.TrainPath))
            return Invalid("The training JSONL path is required. Use --train <path> or the first positional argument.");

        if (string.IsNullOrWhiteSpace(options.HeldOutPath))
            return Invalid("The held-out JSONL path is required. Use --heldout <path> or the second positional argument.");

        if (!dependencies.FileExists(options.TrainPath))
            return OperationResult<CodeDocumentationBatchRunnerInvocation>.Fail(
                $"TRAIN JSONL not found: {options.TrainPath}",
                "TRAIN_PAIRS_NOT_FOUND");

        if (!dependencies.FileExists(options.HeldOutPath))
            return OperationResult<CodeDocumentationBatchRunnerInvocation>.Fail(
                $"HELDOUT JSONL not found: {options.HeldOutPath}",
                "HELDOUT_ROWS_NOT_FOUND");

        var runRoot = ResolveRunRoot(options.ResultRoot, options.RunId);
        if (!runRoot.IsSuccess)
            return runRoot.MapError<CodeDocumentationBatchRunnerInvocation>();

        var repositoryOptions = BuildRepositoryOwnedDpoOptions(
            options,
            dependencies);
        if (!repositoryOptions.IsSuccess)
            return repositoryOptions
                .MapError<CodeDocumentationBatchRunnerInvocation>();

        return OperationResult<CodeDocumentationBatchRunnerInvocation>.Ok(
            options.ToInvocation(
                runRoot.Value!,
                repositoryOptions.Value?.Options,
                repositoryOptions.Value?.DomainSlug,
                repositoryOptions.Value?.DesignPatternSlug,
                repositoryOptions.Value?.DatasetVersion,
                ResolveModelServerBaseUri(options.ModelServerBaseUri),
                TimeSpan.FromSeconds(options.ModelServerTimeoutSeconds)));
    }

    private static OperationResult<RepositoryOwnedDpoCliOptions?>
        BuildRepositoryOwnedDpoOptions(
            ParsedCodeDocumentationBatchRunnerArgs options,
            CodeDocumentationBatchRunnerDependencies dependencies)
    {
        var hasRepositoryRoot = !string.IsNullOrWhiteSpace(
            options.RepositoryRoot);
        var hasDomain = !string.IsNullOrWhiteSpace(options.DocumentationDomain);
        var hasDatasetVersion = !string.IsNullOrWhiteSpace(
            options.DatasetVersion);
        if (!hasRepositoryRoot && !hasDomain && !hasDatasetVersion)
            return OperationResult<RepositoryOwnedDpoCliOptions?>.Ok(null);

        if (!hasRepositoryRoot || !hasDomain || !hasDatasetVersion)
        {
            return OperationResult<RepositoryOwnedDpoCliOptions?>.Fail(
                "Repository-owned DPO mode requires --repository-root, --documentation-domain and --dataset-version together.",
                InvalidCliErrorCode);
        }

        var domainSlug = NormalizeDocumentationDomain(
            options.DocumentationDomain!);
        if (!domainSlug.IsSuccess)
            return domainSlug.MapError<RepositoryOwnedDpoCliOptions?>();

        var profile = CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
            .ResolveSupportedDomainProfile(domainSlug.Value!);
        if (!profile.IsSuccess || profile.Value is null)
            return profile.MapError<RepositoryOwnedDpoCliOptions?>();

        // Human reason: the address check proves root/domain/version before
        // we create result files or open the expensive teacher lane.
        var address = CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
            .CreateAddress(
                options.RepositoryRoot!,
                profile.Value,
                options.DatasetVersion!);
        if (!address.IsSuccess || address.Value is null)
            return address.MapError<RepositoryOwnedDpoCliOptions?>();

        var configuration = dependencies.ResolveAuthoringConfiguration(
            dependencies.ReadEnvironment);
        if (!configuration.IsSuccess || configuration.Value is null)
            return configuration.MapError<RepositoryOwnedDpoCliOptions?>();

        // Human reason: CreateClient stays inside this delegate. A sealed
        // dataset hit reuses disk and never constructs the teacher client.
        var context = CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
            .CreateProductionContext(
                configuration.Value,
                () => dependencies.CreateTeacherClient(configuration.Value),
                domainProfile: profile.Value);
        var contextValidation = context.Validate();
        if (!contextValidation.IsSuccess)
            return contextValidation.MapError<RepositoryOwnedDpoCliOptions?>();

        return OperationResult<RepositoryOwnedDpoCliOptions?>.Ok(
            new RepositoryOwnedDpoCliOptions(
                new CodeDocumentationRepositoryOwnedDpoRunOptions(
                    address.Value.RepositoryRoot,
                    context,
                    options.DatasetVersion!),
                profile.Value.DomainSlug,
                profile.Value.DesignPatternSlug,
                options.DatasetVersion!));
    }

    private static Uri? ResolveModelServerBaseUri(string? value)
        => ModelServerHttpEndpointSafety.NormalizeLocalRootBaseUriOrNull(value);

    private static OperationResult<string> NormalizeDocumentationDomain(
        string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        var slug = normalized switch
        {
            "c#" or
            ".net" or
            "dotnet" or
            "csharp" or
            "c#/.net" or
            "csharp/.net" or
            "csharp-code-documentation"
                => CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
                    .CSharpDomainSlug,
            "angular" or
            "angular-code-documentation"
                => CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
                    .AngularDomainSlug,
            "sql" or
            "sql-code-documentation"
                => CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
                    .SqlDomainSlug,
            _ => ""
        };

        if (string.IsNullOrWhiteSpace(slug))
        {
            return OperationResult<string>.Fail(
                "Documentation domain must be one of: C#/.NET, Angular, SQL.",
                CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
                    .InvalidErrorCode);
        }

        // The canonical allow-list remains the repository-owned authoring API;
        // aliases above are only user-friendly spellings for the same slugs.
        return CodeDocumentationRepositoryOwnedDpoDatasetAuthoring
            .ResolveSupportedDomainProfile(slug)
            .Map(profile => profile.DomainSlug);
    }

    private static OperationResult<ParsedCodeDocumentationBatchRunnerArgs>
        ParseArgs(string[] args, Func<DateTimeOffset> now)
    {
        var values = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);
        var presentOptions = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);
        var duplicateOptions = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);
        var positional = new List<string>();

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            if (string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult<ParsedCodeDocumentationBatchRunnerArgs>
                    .Ok(ParsedCodeDocumentationBatchRunnerArgs.Help());
            }

            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                positional.Add(arg);
                continue;
            }

            if (!IsKnownValueFlag(arg))
                return InvalidArgs($"Unknown argument: {arg}");

            if (!presentOptions.Add(arg))
                duplicateOptions.Add(arg);

            if (index + 1 >= args.Length ||
                args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                return InvalidArgs($"Argument {arg} requires a value.");
            }

            values[arg] = args[++index];
        }

        if (positional.Count > 2)
            return InvalidArgs("At most two positional paths are supported: train JSONL and held-out JSONL.");

        if (presentOptions.Any(IsOneLessonSelectorOption) &&
            duplicateOptions.Any(IsOneLessonPreflightOption))
        {
            return InvalidArgs(
                "One-lesson preflight options may appear only once; duplicate or case-aliased selectors are ambiguous.");
        }

        values.TryGetValue("--train", out var trainPath);
        values.TryGetValue("--heldout", out var heldOutPath);
        values.TryGetValue("--result-root", out var resultRoot);
        values.TryGetValue("--run-id", out var runId);
        values.TryGetValue("--repository-root", out var repositoryRoot);
        values.TryGetValue("--documentation-domain", out var documentationDomain);
        values.TryGetValue("--dataset-version", out var datasetVersion);
        values.TryGetValue("--model-server-base-uri", out var modelServerBaseUri);
        values.TryGetValue("--one-lesson-objective", out var oneLessonObjectiveId);
        values.TryGetValue("--one-lesson-grant", out var oneLessonGrantSelector);
        values.TryGetValue(
            "--model-server-timeout-seconds",
            out var modelServerTimeoutSecondsText);

        if (!string.IsNullOrWhiteSpace(modelServerBaseUri) &&
            ResolveModelServerBaseUri(modelServerBaseUri) is null)
        {
            return InvalidArgs(
                "--model-server-base-uri must be an http(s) loopback root URI without userinfo, path, query, or fragment.");
        }

        var timeoutSeconds = DefaultModelServerTimeoutSeconds;
        if (!string.IsNullOrWhiteSpace(modelServerTimeoutSecondsText) &&
            (!int.TryParse(
                 modelServerTimeoutSecondsText,
                 out timeoutSeconds) ||
             timeoutSeconds <= 0 ||
             timeoutSeconds > MaximumModelServerTimeoutSeconds))
        {
            return InvalidArgs(
                "--model-server-timeout-seconds must be a positive integer no greater than 86400.");
        }

        trainPath ??= positional.Count > 0 ? positional[0] : null;
        heldOutPath ??= positional.Count > 1 ? positional[1] : null;

        if (!string.IsNullOrWhiteSpace(modelServerBaseUri) &&
            string.IsNullOrWhiteSpace(oneLessonObjectiveId) &&
            string.IsNullOrWhiteSpace(oneLessonGrantSelector) &&
            (string.IsNullOrWhiteSpace(repositoryRoot) ||
             string.IsNullOrWhiteSpace(documentationDomain) ||
             string.IsNullOrWhiteSpace(datasetVersion)))
        {
            return InvalidArgs(
                "--model-server-base-uri requires repository-owned DPO mode: --repository-root, --documentation-domain and --dataset-version.");
        }

        return OperationResult<ParsedCodeDocumentationBatchRunnerArgs>.Ok(
            new ParsedCodeDocumentationBatchRunnerArgs(
                false,
                trainPath ?? "",
                heldOutPath ?? "",
                string.IsNullOrWhiteSpace(resultRoot)
                    ? DefaultResultRoot
                    : resultRoot,
                string.IsNullOrWhiteSpace(runId)
                    ? (!string.IsNullOrWhiteSpace(oneLessonObjectiveId) ||
                       !string.IsNullOrWhiteSpace(oneLessonGrantSelector)
                        ? ""
                        : $"run-{now():yyyy-MM-dd-HHmmss}")
                    : runId,
                repositoryRoot,
                documentationDomain,
                datasetVersion,
                modelServerBaseUri,
                timeoutSeconds,
                oneLessonObjectiveId,
                oneLessonGrantSelector,
                presentOptions,
                positional.Count));
    }

    private static bool IsOneLessonPreflightOption(string arg)
        => string.Equals(
               arg,
               "--one-lesson-objective",
               StringComparison.OrdinalIgnoreCase) ||
           string.Equals(
               arg,
               "--one-lesson-grant",
               StringComparison.OrdinalIgnoreCase) ||
           string.Equals(
               arg,
               "--model-server-base-uri",
               StringComparison.OrdinalIgnoreCase);

    private static bool IsOneLessonSelectorOption(string arg)
        => string.Equals(
               arg,
               "--one-lesson-objective",
               StringComparison.OrdinalIgnoreCase) ||
           string.Equals(
               arg,
               "--one-lesson-grant",
               StringComparison.OrdinalIgnoreCase);

    private static bool IsKnownValueFlag(string arg)
        => string.Equals(arg, "--train", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--heldout", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--result-root", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--run-id", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--repository-root", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--documentation-domain", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--dataset-version", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--model-server-base-uri", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--one-lesson-objective", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--one-lesson-grant", StringComparison.OrdinalIgnoreCase)
           || string.Equals(arg, "--model-server-timeout-seconds", StringComparison.OrdinalIgnoreCase);

    private static OperationResult<string> ResolveRunRoot(
        string resultRoot,
        string runId)
    {
        if (string.IsNullOrWhiteSpace(resultRoot)
            || resultRoot.Any(char.IsControl)
            || string.IsNullOrWhiteSpace(runId)
            || runId.Any(char.IsControl)
            || runId is "." or ".."
            || Path.IsPathFullyQualified(runId)
            || runId.Contains(Path.DirectorySeparatorChar)
            || runId.Contains(Path.AltDirectorySeparatorChar)
            || runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return OperationResult<string>.Fail(
                "Result root and run id must form a safe run output directory.",
                InvalidCliErrorCode);
        }

        try
        {
            var fullResultRoot = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(resultRoot));
            var runRoot = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(Path.Combine(fullResultRoot, runId)));
            return IsStrictDescendant(runRoot, fullResultRoot)
                ? OperationResult<string>.Ok(runRoot)
                : OperationResult<string>.Fail(
                    "Run id must stay inside the result root.",
                    InvalidCliErrorCode);
        }
        catch (Exception ex)
            when (ex is ArgumentException or NotSupportedException or
                  PathTooLongException or System.Security.SecurityException)
        {
            return OperationResult<string>.Fail(
                "Result root and run id must form a valid run output directory.",
                InvalidCliErrorCode);
        }
    }

    private static bool IsStrictDescendant(string child, string parent)
    {
        var relative = Path.GetRelativePath(parent, child)
            .Replace(Path.DirectorySeparatorChar, '/')
            .Replace(Path.AltDirectorySeparatorChar, '/');
        return relative.Length > 0
               && relative != "."
               && !relative.StartsWith("../", StringComparison.Ordinal)
               && !Path.IsPathFullyQualified(relative);
    }

    private static object BuildFailureSummary(
        CodeDocumentationBatchRunnerInvocation request,
        string errorCode,
        string errorMessage,
        DateTimeOffset startedAt,
        DateTimeOffset completedAt)
        => new
        {
            run_id = request.RunId,
            status = "FAIL",
            train_path = request.TrainPath,
            heldout_path = request.HeldOutPath,
            repository_owned_dpo_requested =
                request.RepositoryOwnedDpoOptions is not null,
            repository_owned_domain = request.RepositoryOwnedDomainSlug,
            repository_owned_dataset_version =
                request.RepositoryOwnedDatasetVersion,
            model_server_publish_requested =
                request.ModelServerBaseUri is not null,
            model_server_base_uri = request.ModelServerBaseUri?.ToString(),
            model_checkpoint_claimed = false,
            human_summary_ru =
                "Запуск завершился с ошибкой. Checkpoint модели не заявлен.",
            error_code = errorCode,
            error_message = errorMessage,
            started_at = startedAt,
            completed_at = completedAt
        };

    private static object BuildPassSummary(
        CodeDocumentationBatchRunnerInvocation request,
        CodeDocumentationTrainingRunResult value,
        CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse?
            modelServerPublication,
        DateTimeOffset startedAt,
        DateTimeOffset completedAt)
        => new
        {
            run_id = request.RunId,
            status = "PASS",
            train_path = request.TrainPath,
            heldout_path = request.HeldOutPath,
            training_rows = value.TrainingExampleCount,
            heldout_rows = value.EvaluationExampleCount,
            routed_correct = value.RoutedCorrect,
            source_correct = value.SourceCorrect,
            version_correct = value.VersionCorrect,
            transit_correct = value.TransitCorrect,
            routing_accuracy = value.RoutingAccuracy,
            source_gate_accuracy = value.SourceGateAccuracy,
            version_gate_accuracy = value.VersionGateAccuracy,
            transit_gate_accuracy = value.TransitGateAccuracy,
            bottom_up_order_accuracy = value.BottomUpOrderAccuracy,
            callee_summary_transit_accuracy = value.CalleeSummaryTransitAccuracy,
            local_vs_delegated_accuracy = value.LocalVsDelegatedAccuracy,
            cpu_ms = value.CpuMilliseconds,
            peak_working_set_mb = value.PeakWorkingSetMb,
            elapsed_ms = value.ElapsedMilliseconds,
            legacy_evaluation_pair_count = value.DpoPairs.Length,
            legacy_evaluation_pair_role =
                "evaluation-only routing pairs derived from held-out decisions; not repository-owned training data",
            legacy_evaluation_pair_output =
                LegacyEvaluationPairsFileName,
            repository_owned_training_pair_count =
                value.RepositoryOwnedDpoPairs.Length,
            repository_owned_training_pair_role =
                "rich repository training pairs sealed under training-data/dpo; these are the DPO training source",
            repository_owned_domain = request.RepositoryOwnedDomainSlug,
            repository_owned_dataset_version =
                request.RepositoryOwnedDatasetVersion,
            repository_owned_dpo_receipt =
                BuildRepositoryOwnedReceiptSummary(
                    value.RepositoryOwnedDpoReceipt),
            model_server_publish_requested =
                request.ModelServerBaseUri is not null,
            model_server_base_uri = request.ModelServerBaseUri?.ToString(),
            model_checkpoint_claimed = modelServerPublication is not null,
            repository_owned_model_publish =
                BuildRepositoryOwnedModelPublishSummary(
                    modelServerPublication),
            human_summary_ru = modelServerPublication is null
                ? "Repository-owned DPO создан или переоткрыт. ModelServer URI не указан, поэтому это DPO-only запуск без заявления checkpoint модели."
                : "Repository-owned DPO создан или переоткрыт, ModelServer дообучил серверную модель и опубликовал следующий checkpoint.",
            started_at = startedAt,
            completed_at = completedAt
        };

    private static object? BuildRepositoryOwnedReceiptSummary(
        CodeDocumentationRepositoryOwnedDpoDatasetReceipt? receipt)
        => receipt is null
            ? null
            : new
            {
                source = receipt.Source.ToString(),
                manifest_sha256 = receipt.ManifestSha256,
                repository_relative_manifest_path =
                    receipt.RepositoryRelativeManifestPath,
                pair_count = receipt.PairCount,
                request_identity_sha256 = receipt.RequestIdentitySha256,
                ordered_pair_hashes = receipt.OrderedPairs
                    .Select(pair => pair.PairFileSha256)
                    .ToArray(),
                ordered_pairs = receipt.OrderedPairs.Select(pair => new
                {
                    pair_id = pair.PairId,
                    repository_relative_pair_file_path =
                        pair.RepositoryRelativePairFilePath,
                    pair_file_sha256 = pair.PairFileSha256
                }).ToArray()
            };

    private static object? BuildRepositoryOwnedModelPublishSummary(
        CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse? response)
        => response is null
            ? null
            : new
            {
                is_success = response.IsSuccess,
                human_message = response.HumanMessage,
                dpo_manifest_relative_path =
                    response.DpoManifestRelativePath,
                dpo_manifest_sha256 = response.DpoManifestSha256,
                reopened_dpo_pair_count = response.ReopenedDpoPairCount,
                parent_checkpoint_step = response.ParentCheckpointStep,
                published_checkpoint_step = response.PublishedCheckpointStep,
                published_weights_relative_path =
                    response.PublishedWeightsRelativePath,
                published_manifest_relative_path =
                    response.PublishedManifestRelativePath,
                evidence_refs = response.EvidenceRefs
            };

    private static string BuildPassReport(object summary)
    {
        var root = JsonSerializer.SerializeToElement(summary);
        return $"""
            # Code Documentation Batch Run

            Status: PASS
            Metric mode: runner_verified

            | Metric | Value |
            |---|---:|
            | train rows | {root.GetProperty("training_rows").GetInt32()} |
            | held-out rows | {root.GetProperty("heldout_rows").GetInt32()} |
            | routing accuracy | {root.GetProperty("routing_accuracy").GetDouble():0.000} |
            | source gate accuracy | {root.GetProperty("source_gate_accuracy").GetDouble():0.000} |
            | version gate accuracy | {root.GetProperty("version_gate_accuracy").GetDouble():0.000} |
            | transit gate accuracy | {root.GetProperty("transit_gate_accuracy").GetDouble():0.000} |
            | bottom-up order accuracy | {root.GetProperty("bottom_up_order_accuracy").GetDouble():0.000} |
            | callee-summary transit accuracy | {root.GetProperty("callee_summary_transit_accuracy").GetDouble():0.000} |
            | local-vs-delegated accuracy | {root.GetProperty("local_vs_delegated_accuracy").GetDouble():0.000} |
            | repository-owned rich training pairs | {root.GetProperty("repository_owned_training_pair_count").GetInt32()} |
            | legacy evaluation-only routing pairs | {root.GetProperty("legacy_evaluation_pair_count").GetInt32()} |
            | CPU ms | {root.GetProperty("cpu_ms").GetDouble():0.###} |
            | peak RAM MB | {root.GetProperty("peak_working_set_mb").GetDouble():0.###} |
            | elapsed ms | {root.GetProperty("elapsed_ms").GetDouble():0.###} |

            {BuildRepositoryOwnedReportSection(root.GetProperty("repository_owned_dpo_receipt"))}
            {BuildRepositoryOwnedModelPublishReportSection(root.GetProperty("repository_owned_model_publish"))}

            Русская сводка: {root.GetProperty("human_summary_ru").GetString()}

            The repository-owned DPO section points to rich training pairs sealed under `training-data/dpo`. The legacy JSONL pair file is evaluation-only evidence for routing decisions and is not a training dataset. A model checkpoint is claimed only when `--model-server-base-uri` is supplied and ModelServer returns validated repository-relative publication evidence.
            """;
    }

    private static string BuildRepositoryOwnedReportSection(
        JsonElement receipt)
    {
        if (receipt.ValueKind is JsonValueKind.Null)
        {
            return "Repository-owned DPO receipt: не запрошен для этого запуска.";
        }

        var hashes = receipt.GetProperty("ordered_pair_hashes")
            .EnumerateArray()
            .Select(item => $"- `{item.GetString()}`");
        return $"""
            Repository-owned DPO receipt:
            - источник: `{receipt.GetProperty("source").GetString()}`
            - DPO manifest: `{receipt.GetProperty("repository_relative_manifest_path").GetString()}`
            - DPO hash: `{receipt.GetProperty("manifest_sha256").GetString()}`
            - DPO пар: {receipt.GetProperty("pair_count").GetInt32()}
            - request identity: `{receipt.GetProperty("request_identity_sha256").GetString()}`
            - ordered pair hashes:
            {string.Join(Environment.NewLine, hashes)}
            """;
    }

    private static string BuildRepositoryOwnedModelPublishReportSection(
        JsonElement publication)
    {
        if (publication.ValueKind is JsonValueKind.Null)
        {
            return "ModelServer publication: URI не указан; режим DPO-only, checkpoint модели не заявлен.";
        }

        return $"""
            ModelServer publication:
            - статус: опубликовано
            - DPO manifest: `{publication.GetProperty("dpo_manifest_relative_path").GetString()}`
            - DPO hash: `{publication.GetProperty("dpo_manifest_sha256").GetString()}`
            - DPO пар переоткрыто: {publication.GetProperty("reopened_dpo_pair_count").GetInt32()}
            - parent checkpoint step: {publication.GetProperty("parent_checkpoint_step").GetInt32()}
            - новый checkpoint step: {publication.GetProperty("published_checkpoint_step").GetInt32()}
            - weights: `{publication.GetProperty("published_weights_relative_path").GetString()}`
            - manifest: `{publication.GetProperty("published_manifest_relative_path").GetString()}`
            """;
    }

    private static string BuildFailureReport(object failure)
    {
        var root = JsonSerializer.SerializeToElement(failure);
        return $"""
            # Code Documentation Batch Run

            Status: FAIL

            Error code: {root.GetProperty("error_code").GetString()}
            Error message: {root.GetProperty("error_message").GetString()}
            Русская сводка: {root.GetProperty("human_summary_ru").GetString()}
            """;
    }

    private static string Usage()
        => """
           Usage:
             CodeDocBatchRunner --train <TRAIN-PAIRS.jsonl> --heldout <HELDOUT-ROWS.jsonl> [--result-root <directory>] [--run-id <safe-name>]
             CodeDocBatchRunner <TRAIN-PAIRS.jsonl> <HELDOUT-ROWS.jsonl> [--result-root <directory>] [--run-id <safe-name>]

           Repository-owned DPO mode adds all three required flags:
             --repository-root <absolute llm_mvp_core root>
             --documentation-domain <C#/.NET|Angular|SQL>
             --dataset-version <safe dataset slug>

           Optional ModelServer publication after the DPO receipt is present:
           --model-server-base-uri <http(s)://localhost:port|127.0.0.1:port|[::1]:port>
           --model-server-timeout-seconds <1..86400>  (default: 21600 / 6 hours; max: 24 hours)

           One-lesson identity preflight only (does not start training):
             --one-lesson-objective <server-issued objective ID>
             --one-lesson-grant <opaque server-issued grant selector>
             --model-server-base-uri <loopback ModelServer root URI>

           The ModelServer URI is intentionally loopback-only and root-only: no remote hosts, userinfo, path, query or fragment are accepted. The repository root is never guessed and is never sent to ModelServer. The local Qwen/Ollama authoring client is created lazily only after the repository-owned resolver proves a sealed dataset miss. Without --model-server-base-uri the runner stays in DPO-only mode and does not claim a model checkpoint.

           Timeout/cancellation note: this synchronous bridge waits for the final ModelServer contract. If the caller times out or is cancelled, the server may already have crossed a durable mutation boundary; the runner still exits without a checkpoint claim unless it receives and validates the publication response.
           """;

    private static OperationResult<CodeDocumentationBatchRunnerInvocation>
        Invalid(string message)
        => OperationResult<CodeDocumentationBatchRunnerInvocation>.Fail(
            message,
            InvalidCliErrorCode);

    private static OperationResult<ParsedCodeDocumentationBatchRunnerArgs>
        InvalidArgs(string message)
        => OperationResult<ParsedCodeDocumentationBatchRunnerArgs>.Fail(
            message,
            InvalidCliErrorCode);

    private sealed record ParsedCodeDocumentationBatchRunnerArgs(
        bool ShowHelp,
        string TrainPath,
        string HeldOutPath,
        string ResultRoot,
        string RunId,
        string? RepositoryRoot,
        string? DocumentationDomain,
        string? DatasetVersion,
        string? ModelServerBaseUri,
        int ModelServerTimeoutSeconds,
        string? OneLessonObjectiveId,
        string? OneLessonGrantSelector,
        HashSet<string> PresentOptions,
        int PositionalArgumentCount)
    {
        public static ParsedCodeDocumentationBatchRunnerArgs Help()
            => new(
                true,
                "",
                "",
                "",
                "",
                null,
                null,
                null,
                null,
                DefaultModelServerTimeoutSeconds,
                null,
                null,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                0);

        public CodeDocumentationBatchRunnerInvocation ToInvocation(
            string runRoot,
            CodeDocumentationRepositoryOwnedDpoRunOptions? repositoryOptions,
            string? repositoryDomainSlug,
            string? repositoryDesignPatternSlug,
            string? repositoryDatasetVersion,
            Uri? modelServerBaseUri,
            TimeSpan modelServerTimeout,
            CodeDocumentationOneLessonSelectorV1? oneLessonSelector = null)
            => new(
                ShowHelp,
                TrainPath,
                HeldOutPath,
                ResultRoot,
                RunId,
                runRoot,
                repositoryOptions,
                repositoryDomainSlug,
                repositoryDesignPatternSlug,
                repositoryDatasetVersion,
                modelServerBaseUri,
                modelServerTimeout,
                oneLessonSelector);
    }

    private sealed record RepositoryOwnedDpoCliOptions(
        CodeDocumentationRepositoryOwnedDpoRunOptions Options,
        string DomainSlug,
        string DesignPatternSlug,
        string DatasetVersion);
}

public sealed record CodeDocumentationBatchRunnerInvocation(
    bool ShowHelp,
    string TrainPath,
    string HeldOutPath,
    string ResultRoot,
    string RunId,
    string RunRoot,
    CodeDocumentationRepositoryOwnedDpoRunOptions? RepositoryOwnedDpoOptions,
    string? RepositoryOwnedDomainSlug,
    string? RepositoryOwnedDesignPatternSlug,
    string? RepositoryOwnedDatasetVersion,
    Uri? ModelServerBaseUri,
    TimeSpan ModelServerTimeout,
    CodeDocumentationOneLessonSelectorV1? OneLessonSelector = null);

public sealed class CodeDocumentationBatchRunnerDependencies
{
    public static CodeDocumentationBatchRunnerDependencies Production { get; } =
        new()
        {
            Now = () => DateTimeOffset.Now,
            ReadEnvironment = Environment.GetEnvironmentVariable,
            FileExists = File.Exists,
            CreateDirectory = path => Directory.CreateDirectory(path),
            WriteTextAsync = File.WriteAllTextAsync,
            WriteLinesAsync = File.WriteAllLinesAsync,
            WriteStdOut = Console.WriteLine,
            WriteStdErr = Console.Error.WriteLine,
            ResolveAuthoringConfiguration =
                ContinuousLearningTp1AuthoringComposition.ResolveConfiguration,
            CreateTeacherClient =
                ContinuousLearningTp1AuthoringComposition.CreateClient,
            RunBatchAsync = (trainPath, heldOutPath, cancellationToken,
                    repositoryOwnedDpo) =>
                new CodeDocumentationBatchFileRunner().RunAsync(
                    trainPath,
                    heldOutPath,
                    cancellationToken,
                    repositoryOwnedDpo),
            PublishRepositoryOwnedDpoAsync = (request, cancellationToken) =>
                new CodeDocumentationRepositoryOwnedDpoTrainingModelServerClient()
                    .TrainAndPublishAsync(request, cancellationToken),
            PreflightOneLessonAsync = (baseUri, selector, timeout, cancellationToken) =>
                new CodeDocumentationOneLessonPreflightClient()
                    .PreflightAsync(baseUri, selector, timeout, cancellationToken)
        };

    public required Func<DateTimeOffset> Now { get; init; }
    public required Func<string, string?> ReadEnvironment { get; init; }
    public required Func<string, bool> FileExists { get; init; }
    public required Action<string> CreateDirectory { get; init; }
    public required Func<string, string, Encoding, CancellationToken, Task>
        WriteTextAsync { get; init; }
    public required Func<string, IEnumerable<string>, Encoding,
        CancellationToken, Task> WriteLinesAsync { get; init; }
    public required Action<string> WriteStdOut { get; init; }
    public required Action<string> WriteStdErr { get; init; }
    public required Func<
        Func<string, string?>,
        OperationResult<ContinuousLearningTp1DpoConfiguration>>
        ResolveAuthoringConfiguration { get; init; }
    public required Func<
        ContinuousLearningTp1DpoConfiguration,
        OperationResult<ITrainingTeacherInferenceClient>>
        CreateTeacherClient { get; init; }
    public required Func<
        string,
        string,
        CancellationToken,
        CodeDocumentationRepositoryOwnedDpoRunOptions?,
        Task<OperationResult<CodeDocumentationTrainingRunResult>>>
        RunBatchAsync { get; init; }
    public required Func<
        CodeDocumentationRepositoryOwnedDpoTrainingModelServerRequest,
        CancellationToken,
        Task<OperationResult<
            CodeDocumentationRepositoryOwnedDpoTrainingHttpResponse>>>
        PublishRepositoryOwnedDpoAsync { get; init; }
    public Func<Uri, CodeDocumentationOneLessonSelectorV1, TimeSpan,
        CancellationToken,
        Task<OperationResult<CodeDocumentationOneLessonPreflightResponseV1>>>?
        PreflightOneLessonAsync { get; init; }
}

internal static class OperationResultExtensions
{
    public static OperationResult<TTarget> Map<TSource, TTarget>(
        this OperationResult<TSource> result,
        Func<TSource, TTarget> mapper)
        => result.IsSuccess && result.Value is not null
            ? OperationResult<TTarget>.Ok(mapper(result.Value))
            : OperationResult<TTarget>.Fail(
                result.ErrorMessage,
                result.ErrorCode);
}
