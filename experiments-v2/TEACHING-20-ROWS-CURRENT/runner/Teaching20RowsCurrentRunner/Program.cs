using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using Teaching20RowsCurrentRunner;

var sourceRowsPath = @"C:\Users\usr01\Documents\xiigen\llm mvp\external-sources-training-sets\claude-export\batch-0000\xiigen-session-all-eligible-current-filter\rows.jsonl";
var rowLimit = args.Length > 0 && int.TryParse(args[0], out var parsedLimit)
    ? Math.Max(1, parsedLimit)
    : 20;
var runId = $"run-{DateTime.Now:yyyy-MM-dd-HHmmss}";
var resultRoot = Path.Combine(@"C:\Projects\llm_mvp_core\experiments-v2\TEACHING-20-ROWS-CURRENT\results", $"rows-{rowLimit}", runId);
var checkpointRoot = Path.Combine(resultRoot, "checkpoints");
Directory.CreateDirectory(resultRoot);
Directory.CreateDirectory(checkpointRoot);

var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var rows = File.ReadLines(sourceRowsPath)
    .Where(line => !string.IsNullOrWhiteSpace(line))
    .Select(line => JsonSerializer.Deserialize<SessionLearningRow>(line, options))
    .Where(row => row is not null)
    .Cast<SessionLearningRow>()
    .OrderBy(row => row.RowNumber)
    .Take(rowLimit)
    .ToArray();

var topology = new InMemoryLogicalTopologyRegistry();
var flows = new InMemoryLogicalFlowRegistry();
var units = new InMemoryLogicalUnitRegistry();
var seed = DevelopmentLifecycleTopologySeeder.Seed(topology, flows);
if (!seed.IsSuccess)
    throw new InvalidOperationException(seed.ErrorMessage);

var flags = new LogicalExecutionFlags { UseIdleLearningScheduling = false };
var compiler = new PromptRoutingInputCompilerUnit();
var singleRouter = new SubPhaseRouterUnit(topology);
var multiRouter = new MultiSubPhaseRouterUnit(topology, singleRouter);
var trainer = new DefaultLogicalCapabilityTrainer(checkpointRoot);
var rowSummaries = new List<RowSummary>();
var progressPath = Path.Combine(resultRoot, "progress.txt");
File.WriteAllText(progressPath, $"Started {DateTimeOffset.Now:O}{Environment.NewLine}Rows={rows.Length}{Environment.NewLine}", Encoding.UTF8);

var totalStopwatch = Stopwatch.StartNew();
foreach (var row in rows)
{
    var domain = PromptDomainClassifier.Classify(row.UserRequest ?? "");
    var metadata = PromptDomainClassifier.AddToMetadata(new Dictionary<string, object>(StringComparer.Ordinal)
    {
        ["source.package"] = "xiigen-session-all-eligible-current-filter",
        ["source.row_id"] = row.RowId,
        ["source.row_number"] = row.RowNumber
    }, domain);
    var request = new LogicalOrchestratorRequest(
        row.RowId,
        AdaptiveLogicalOrchestrator.ScenarioId,
        row.UserRequest ?? string.Empty,
        flags,
        metadata);

    var process = Process.GetCurrentProcess();
    process.Refresh();
    var cpuBefore = process.TotalProcessorTime;
    var memoryBefore = process.WorkingSet64;
    var allocationBefore = GC.GetTotalAllocatedBytes(precise: true);
    var diskBefore = DirectorySize(checkpointRoot);
    var stopwatch = Stopwatch.StartNew();

    var route = await RouteRowAsync(request, compiler, multiRouter, flags);
    if (!route.IsSuccess)
    {
        stopwatch.Stop();
        rowSummaries.Add(RowSummary.LogicFailure(row, domain.Domain.ToString(), route.ErrorCode ?? "", route.ErrorMessage ?? "", stopwatch.Elapsed.TotalMilliseconds));
        await File.AppendAllTextAsync(progressPath, $"{DateTimeOffset.Now:O} row={row.RowId} domain={domain.Domain} decision=LOGIC_REVIEW route_failed={route.ErrorCode}{Environment.NewLine}", Encoding.UTF8);
        continue;
    }

    var preparedTrainingInput = TeachingKnowledgeEdgeBranchMapper.PrepareProgramTrainingInput(
        row.RowId,
        row.UserRequest ?? string.Empty,
        row.SourcePath ?? row.RowId,
        row.ConversationUuid ?? string.Empty,
        row.MessageUuid ?? string.Empty,
        route,
        request,
        topology,
        flows,
        units,
        domain.Domain);
    if (!preparedTrainingInput.IsSuccess)
    {
        stopwatch.Stop();
        rowSummaries.Add(RowSummary.LogicFailure(
            row,
            domain.Domain.ToString(),
            preparedTrainingInput.ErrorCode ?? string.Empty,
            preparedTrainingInput.ErrorMessage ?? string.Empty,
            stopwatch.Elapsed.TotalMilliseconds));
        await File.AppendAllTextAsync(
            progressPath,
            $"{DateTimeOffset.Now:O} row={row.RowId} domain={domain.Domain} decision=LOGIC_REVIEW branch_mapping_failed={preparedTrainingInput.ErrorCode}{Environment.NewLine}",
            Encoding.UTF8);
        continue;
    }

    var trainingInput = preparedTrainingInput.Value!;
    var beforeSubPhases = trainingInput.BeforeSubPhaseIds;
    var branches = trainingInput.TrainingRequest.KnowledgeEdgeBranches;
    var training = await trainer.TrainAndRegisterAsync(trainingInput.TrainingRequest);

    var verification = VerifyFlows(flows, units, beforeSubPhases, row.RowId, flags);
    stopwatch.Stop();
    process.Refresh();
    var cpuAfter = process.TotalProcessorTime;
    var memoryAfter = process.WorkingSet64;
    var allocationAfter = GC.GetTotalAllocatedBytes(precise: true);
    var diskAfter = DirectorySize(checkpointRoot);

    var result = training.Value;
    var isLogicOk = training.IsSuccess && result is not null && result.CapabilityRegistered && verification.Passed;
    var decision = !isLogicOk
        ? "LOGIC_REVIEW"
        : stopwatch.Elapsed.TotalMilliseconds > 10_000
            ? "RESOURCE_REVIEW"
            : "ACCEPT_ROW";

    var summary = new RowSummary(
        RowId: row.RowId,
        MessageIndex: row.RowNumber,
        Prompt: row.UserRequest ?? "",
        Domain: domain.Domain.ToString(),
        ExpectedPredicates: row.Predicates ?? [],
        ExpectedSubPhaseIds: row.TargetSubPhases?.Select(subPhase => subPhase.Id).Where(id => !string.IsNullOrWhiteSpace(id)).ToArray() ?? [],
        Decision: decision,
        BeforeVerdict: "PASS_WITH_GAPS",
        BeforeSubPhases: beforeSubPhases,
        AfterVerdict: isLogicOk ? "PASS" : "LOGIC_REVIEW",
        AfterSubPhases: beforeSubPhases,
        TotalElapsedMs: stopwatch.Elapsed.TotalMilliseconds,
        TeachingElapsedMs: result?.TrainingTimeMs ?? 0,
        TrainerReportedMs: result?.TrainingTimeMs ?? 0,
        CpuPercent: ComputeCpuPercent(cpuBefore, cpuAfter, stopwatch.Elapsed),
        WorkingSetDeltaMb: BytesToMb(memoryAfter - memoryBefore),
        ManagedAllocationDeltaMb: BytesToMb(allocationAfter - allocationBefore),
        CheckpointBytesDelta: diskAfter - diskBefore,
        CheckpointBytesTotal: diskAfter,
        BranchCount: branches.Length,
        RegisteredFlowCount: result?.RegisteredFlowIds.Length ?? 0,
        RegisteredUnitCount: result?.RegisteredUnitIds.Length ?? 0,
        BatchedBranchCount: result?.BatchedBranchCount ?? 0,
        BatchedDpoStepCount: result?.BatchedDpoStepCount ?? 0,
        MaxTrainingStepCount: result?.BranchTimings.Length > 0 ? result.BranchTimings.Max(timing => timing.TrainingStepCount) : 0,
        WarmCacheHitCount: result?.BranchTimings.Count(timing => timing.UsedWarmCache) ?? 0,
        DpoMsTotal: result?.BranchTimings.Sum(timing => timing.DpoMs) ?? 0,
        MaxDpoMs: result?.BranchTimings.Length > 0 ? result.BranchTimings.Max(timing => timing.DpoMs) : 0,
        VerificationPassed: verification.Passed,
        VerificationFailures: verification.Failures,
        ErrorCode: training.ErrorCode ?? "",
        ErrorMessage: training.ErrorMessage ?? "",
        Notes: result?.Notes ?? "");
    rowSummaries.Add(summary);

    await File.AppendAllTextAsync(progressPath, $"{DateTimeOffset.Now:O} row={row.RowId} domain={summary.Domain} decision={summary.Decision} branches={summary.BranchCount} total_ms={summary.TotalElapsedMs:0.0} teach_ms={summary.TeachingElapsedMs:0.0} verify={summary.VerificationPassed}{Environment.NewLine}", Encoding.UTF8);
}

totalStopwatch.Stop();
var finalSummary = new RunSummary(
    BundleId: "legacy-docs-skills-from-old-code",
    RunId: runId,
    SourceRowsPath: sourceRowsPath,
    ResultRoot: resultRoot,
    StartedAtUtc: DateTimeOffset.Now - totalStopwatch.Elapsed,
    CompletedAtUtc: DateTimeOffset.Now,
    RowCount: rowSummaries.Count,
    AcceptedRows: rowSummaries.Count(row => row.Decision == "ACCEPT_ROW"),
    ResourceReviewRows: rowSummaries.Count(row => row.Decision == "RESOURCE_REVIEW"),
    LogicReviewRows: rowSummaries.Count(row => row.Decision == "LOGIC_REVIEW"),
    TotalElapsedMs: totalStopwatch.Elapsed.TotalMilliseconds,
    AverageTotalElapsedMs: rowSummaries.Count == 0 ? 0 : rowSummaries.Average(row => row.TotalElapsedMs),
    MaxTotalElapsedMs: rowSummaries.Count == 0 ? 0 : rowSummaries.Max(row => row.TotalElapsedMs),
    AverageTeachingElapsedMs: rowSummaries.Count == 0 ? 0 : rowSummaries.Average(row => row.TeachingElapsedMs),
    MaxTeachingElapsedMs: rowSummaries.Count == 0 ? 0 : rowSummaries.Max(row => row.TeachingElapsedMs),
    AverageWorkingSetDeltaMb: rowSummaries.Count == 0 ? 0 : rowSummaries.Average(row => row.WorkingSetDeltaMb),
    MaxWorkingSetDeltaMb: rowSummaries.Count == 0 ? 0 : rowSummaries.Max(row => row.WorkingSetDeltaMb),
    FinalFlowCount: flows.ListDescriptors().Count,
    FinalUnitCount: units.ListDescriptors().Count,
    CoveredSubPhases: units.ListDescriptors()
        .Select(descriptor => ExtractSubPhaseFromUnitId(descriptor.UnitId))
        .Where(id => !string.IsNullOrWhiteSpace(id))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(id => id, StringComparer.Ordinal)
        .ToArray(),
    Rows: rowSummaries.ToArray());

var summaryJson = Path.Combine(resultRoot, $"teaching-{rowLimit}-row-current-summary.json");
await File.WriteAllTextAsync(summaryJson, JsonSerializer.Serialize(finalSummary, new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
WriteMarkdownSummary(Path.Combine(resultRoot, $"teaching-{rowLimit}-row-current-summary.md"), finalSummary);

Console.WriteLine($"RunId: {runId}");
Console.WriteLine($"Rows: {finalSummary.RowCount}");
Console.WriteLine($"Accepted: {finalSummary.AcceptedRows}");
Console.WriteLine($"Resource review: {finalSummary.ResourceReviewRows}");
Console.WriteLine($"Logic review: {finalSummary.LogicReviewRows}");
Console.WriteLine($"Average total elapsed ms: {finalSummary.AverageTotalElapsedMs:0.0}");
Console.WriteLine($"Max total elapsed ms: {finalSummary.MaxTotalElapsedMs:0.0}");
Console.WriteLine($"Average teaching elapsed ms: {finalSummary.AverageTeachingElapsedMs:0.0}");
Console.WriteLine($"Max teaching elapsed ms: {finalSummary.MaxTeachingElapsedMs:0.0}");
Console.WriteLine($"Result root: {resultRoot}");

static async Task<AgentInfrastructure.OperationResult<SubPhaseRoutingDecision[]>> RouteRowAsync(
    LogicalOrchestratorRequest request,
    PromptRoutingInputCompilerUnit compiler,
    MultiSubPhaseRouterUnit router,
    LogicalExecutionFlags flags)
{
    var compiled = await compiler.ExecuteAsync(new LogicalUnitRequest<LogicalOrchestratorRequest>(
        request.RunId,
        PromptRoutingInputCompilerUnit.Id,
        PromptRoutingInputCompilerUnit.Role,
        PromptRoutingInputCompilerUnit.DomainTag,
        request,
        flags,
        request.Metadata));
    if (!compiled.IsSuccess)
        return AgentInfrastructure.OperationResult<SubPhaseRoutingDecision[]>.Fail(compiled.ErrorMessage, compiled.ErrorCode);

    var routed = await router.ExecuteAsync(new LogicalUnitRequest<SubPhaseRouterSourceDocument>(
        request.RunId,
        MultiSubPhaseRouterUnit.Id,
        MultiSubPhaseRouterUnit.Role,
        MultiSubPhaseRouterUnit.DomainTag,
        compiled.Value!.Output,
        flags,
        request.Metadata));
    if (!routed.IsSuccess)
        return AgentInfrastructure.OperationResult<SubPhaseRoutingDecision[]>.Fail(routed.ErrorMessage, routed.ErrorCode);

    return AgentInfrastructure.OperationResult<SubPhaseRoutingDecision[]>.Ok(routed.Value!.Output);
}

static VerificationSummary VerifyFlows(
    InMemoryLogicalFlowRegistry flows,
    InMemoryLogicalUnitRegistry units,
    IReadOnlyList<string> subPhaseIds,
    string rowId,
    LogicalExecutionFlags flags)
{
    var failures = new List<string>();
    foreach (var subPhaseId in subPhaseIds.Distinct(StringComparer.Ordinal))
    {
        var factoryRequest = new LogicalFlowFactoryRequest(
            $"{rowId}-verify-{subPhaseId}",
            flags,
            units,
            new Dictionary<string, object> { ["verification.sub_phase"] = subPhaseId })
        {
            MinimumTrustState = LogicalUnitTrustState.Probationary
        };
        var binding = flows.ResolveBindingBySubPhase(subPhaseId, factoryRequest);
        if (!binding.IsSuccess)
        {
            failures.Add($"{subPhaseId}: {binding.ErrorCode} {binding.ErrorMessage}");
            continue;
        }

        var flow = binding.Value!.Flow.ExecuteAsync(new LogicalFlowRequest<string>(
            $"{rowId}-verify-{subPhaseId}",
            binding.Value.FlowId,
            binding.Value.ScenarioId,
            $"verify generated capability for sub-phase {subPhaseId}",
            flags,
            new Dictionary<string, object> { ["verification.sub_phase"] = subPhaseId })).GetAwaiter().GetResult();
        if (!flow.IsSuccess)
            failures.Add($"{subPhaseId}: {flow.ErrorCode} {flow.ErrorMessage}");
    }

    return new VerificationSummary(failures.Count == 0, failures.ToArray());
}

static double ComputeCpuPercent(TimeSpan before, TimeSpan after, TimeSpan elapsed)
{
    if (elapsed.TotalMilliseconds <= 0)
        return 0;
    return Math.Max(0, (after - before).TotalMilliseconds / elapsed.TotalMilliseconds / Math.Max(1, Environment.ProcessorCount) * 100.0);
}

static double BytesToMb(long bytes) => bytes / 1024.0 / 1024.0;

static long DirectorySize(string path)
{
    if (!Directory.Exists(path))
        return 0;
    return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length);
}

static string ExtractSubPhaseFromUnitId(string unitId)
{
    foreach (var candidate in DevelopmentLifecycleTopologySeeder.SubPhaseDefinitions().Select(definition => definition.SubPhaseId).OrderByDescending(id => id.Length))
    {
        if (unitId.Contains($"-{candidate.Replace(".", "-", StringComparison.Ordinal)}-", StringComparison.Ordinal)
            || unitId.EndsWith($"-{candidate.Replace(".", "-", StringComparison.Ordinal)}", StringComparison.Ordinal))
            return candidate;
    }

    return string.Empty;
}

static void WriteMarkdownSummary(string path, RunSummary summary)
{
    using var writer = new StreamWriter(path, append: false, Encoding.UTF8);
    writer.WriteLine($"# Teaching 20 Row Current Rerun - {summary.RunId}");
    writer.WriteLine();
    writer.WriteLine($"- Rows: {summary.RowCount}");
    writer.WriteLine($"- Accepted: {summary.AcceptedRows}");
    writer.WriteLine($"- Resource review: {summary.ResourceReviewRows}");
    writer.WriteLine($"- Logic review: {summary.LogicReviewRows}");
    writer.WriteLine($"- Total elapsed: {summary.TotalElapsedMs:0.0} ms");
    writer.WriteLine($"- Average total elapsed: {summary.AverageTotalElapsedMs:0.0} ms");
    writer.WriteLine($"- Max total elapsed: {summary.MaxTotalElapsedMs:0.0} ms");
    writer.WriteLine($"- Average teaching elapsed: {summary.AverageTeachingElapsedMs:0.0} ms");
    writer.WriteLine($"- Max teaching elapsed: {summary.MaxTeachingElapsedMs:0.0} ms");
    writer.WriteLine($"- Average working-set delta: {summary.AverageWorkingSetDeltaMb:0.0} MB");
    writer.WriteLine($"- Max working-set delta: {summary.MaxWorkingSetDeltaMb:0.0} MB");
    writer.WriteLine($"- Final flows: {summary.FinalFlowCount}");
    writer.WriteLine($"- Final units: {summary.FinalUnitCount}");
    writer.WriteLine($"- Covered sub-phases: {string.Join(", ", summary.CoveredSubPhases)}");
    writer.WriteLine();
    writer.WriteLine("| Row | Domain | Decision | Branches | DPO Steps | Total ms | Teach ms | Max DPO ms |");
    writer.WriteLine("| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |");
    foreach (var row in summary.Rows)
        writer.WriteLine($"| {row.RowId} | {row.Domain} | {row.Decision} | {row.BranchCount} | {row.BatchedDpoStepCount} | {row.TotalElapsedMs:0.0} | {row.TeachingElapsedMs:0.0} | {row.MaxDpoMs:0.0} |");
}

public sealed record SessionLearningRow(
    string RowId,
    int RowNumber,
    string ConversationUuid,
    string ConversationName,
    string MessageUuid,
    string MessageCreatedAt,
    string UserRequest,
    string Domain,
    string TransitionType,
    string[] Predicates,
    SessionSubPhase[] TargetSubPhases,
    string SourcePath);

public sealed record SessionSubPhase(
    [property: JsonPropertyName("Id")] string Id,
    [property: JsonPropertyName("PhaseId")] string PhaseId,
    [property: JsonPropertyName("Name")] string Name,
    [property: JsonPropertyName("TaskType")] string TaskType,
    [property: JsonPropertyName("Predicates")] string[] Predicates);

public sealed record VerificationSummary(bool Passed, string[] Failures);

public sealed record RowSummary(
    string RowId,
    int MessageIndex,
    string Prompt,
    string Domain,
    string[] ExpectedPredicates,
    string[] ExpectedSubPhaseIds,
    string Decision,
    string BeforeVerdict,
    string[] BeforeSubPhases,
    string AfterVerdict,
    string[] AfterSubPhases,
    double TotalElapsedMs,
    double TeachingElapsedMs,
    double TrainerReportedMs,
    double CpuPercent,
    double WorkingSetDeltaMb,
    double ManagedAllocationDeltaMb,
    long CheckpointBytesDelta,
    long CheckpointBytesTotal,
    int BranchCount,
    int RegisteredFlowCount,
    int RegisteredUnitCount,
    int BatchedBranchCount,
    int BatchedDpoStepCount,
    int MaxTrainingStepCount,
    int WarmCacheHitCount,
    double DpoMsTotal,
    double MaxDpoMs,
    bool VerificationPassed,
    string[] VerificationFailures,
    string ErrorCode,
    string ErrorMessage,
    string Notes)
{
    public static RowSummary LogicFailure(SessionLearningRow row, string domain, string errorCode, string errorMessage, double elapsedMs)
    {
        return new RowSummary(
            row.RowId,
            row.RowNumber,
            row.UserRequest ?? "",
            domain,
            row.Predicates ?? [],
            row.TargetSubPhases?.Select(subPhase => subPhase.Id).Where(id => !string.IsNullOrWhiteSpace(id)).ToArray() ?? [],
            "LOGIC_REVIEW",
            "ROUTE_FAILED",
            [],
            "LOGIC_REVIEW",
            [],
            elapsedMs,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            0,
            false,
            [errorMessage],
            errorCode,
            errorMessage,
            "");
    }
}

public sealed record RunSummary(
    string BundleId,
    string RunId,
    string SourceRowsPath,
    string ResultRoot,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    int RowCount,
    int AcceptedRows,
    int ResourceReviewRows,
    int LogicReviewRows,
    double TotalElapsedMs,
    double AverageTotalElapsedMs,
    double MaxTotalElapsedMs,
    double AverageTeachingElapsedMs,
    double MaxTeachingElapsedMs,
    double AverageWorkingSetDeltaMb,
    double MaxWorkingSetDeltaMb,
    int FinalFlowCount,
    int FinalUnitCount,
    string[] CoveredSubPhases,
    RowSummary[] Rows);
