using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using SemanticCompiler;

var sourceRowsPath = @"C:\Users\usr01\Documents\xiigen\llm mvp\external-sources-training-sets\claude-export\batch-0000\xiigen-session-all-eligible-current-filter\rows.jsonl";
var runId = $"run-{DateTime.Now:yyyy-MM-dd-HHmmss}";
var resultRoot = Path.Combine(@"C:\Projects\llm_mvp_core\experiments-v2\TEACHING-XIIGEN-SESSIONS-BATCHED\results", runId);
var checkpointRoot = Path.Combine(resultRoot, "checkpoints");
Directory.CreateDirectory(resultRoot);
Directory.CreateDirectory(checkpointRoot);

var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var allRows = File.ReadLines(sourceRowsPath)
    .Where(line => !string.IsNullOrWhiteSpace(line))
    .Select(line => JsonSerializer.Deserialize<SessionLearningRow>(line, options))
    .Where(row => row is not null)
    .Cast<SessionLearningRow>()
    .OrderBy(row => row.RowNumber)
    .ToArray();

var topology = new InMemoryLogicalTopologyRegistry();
var flows = new InMemoryLogicalFlowRegistry();
var units = new InMemoryLogicalUnitRegistry();
var seed = DevelopmentLifecycleTopologySeeder.Seed(topology, flows);
if (!seed.IsSuccess)
    throw new InvalidOperationException(seed.ErrorMessage);

var trainer = new DefaultLogicalCapabilityTrainer(checkpointRoot);
var batches = BuildBatches(allRows).ToArray();
var batchSummaries = new List<BatchSummary>();
var batchJsonl = Path.Combine(resultRoot, "batch-summary.jsonl");
var progressPath = Path.Combine(resultRoot, "progress.txt");

File.WriteAllText(progressPath, $"Started {DateTimeOffset.Now:O}{Environment.NewLine}Rows={allRows.Length}; Batches={batches.Length}{Environment.NewLine}", Encoding.UTF8);

var totalStopwatch = Stopwatch.StartNew();
for (var index = 0; index < batches.Length; index++)
{
    var batch = batches[index];
    var batchId = $"xiigen-sessions-{runId}-batch-{index + 1:0000}-{batch.Domain}";
    var branches = BuildBranches(batch.Rows);
    var originalRequest = new LogicalOrchestratorRequest(
        batchId,
        "adaptive-logical-orchestration",
        $"XIIGen session export teaching batch {index + 1}/{batches.Length}; domain={batch.Domain}; row_count={batch.Rows.Length}; branch_count={branches.Length}.",
        new LogicalExecutionFlags { UseIdleLearningScheduling = false },
        new Dictionary<string, object>
        {
            ["source.package"] = "xiigen-session-all-eligible-current-filter",
            ["domain.label"] = batch.Domain.ToString(),
            ["batch.index"] = index + 1,
            ["batch.row_count"] = batch.Rows.Length,
            ["batch.branch_count"] = branches.Length
        });

    var process = Process.GetCurrentProcess();
    process.Refresh();
    var cpuBefore = process.TotalProcessorTime;
    var memoryBefore = process.WorkingSet64;
    var allocationBefore = GC.GetTotalAllocatedBytes(precise: true);
    var diskBefore = DirectorySize(checkpointRoot);
    var stopwatch = Stopwatch.StartNew();

    var training = await trainer.TrainAndRegisterAsync(
        new LogicalCapabilityTrainingRequest(batchId, originalRequest, branches, topology, flows, units)
        {
            Domain = batch.Domain
        });

    stopwatch.Stop();
    process.Refresh();
    var cpuAfter = process.TotalProcessorTime;
    var memoryAfter = process.WorkingSet64;
    var allocationAfter = GC.GetTotalAllocatedBytes(precise: true);
    var diskAfter = DirectorySize(checkpointRoot);
    var cpuPercent = ComputeCpuPercent(cpuBefore, cpuAfter, stopwatch.Elapsed);
    var verification = VerifyBatchFlows(flows, units, batch.Rows, batchId);

    var result = training.Value;
    var summary = new BatchSummary(
        BatchIndex: index + 1,
        BatchId: batchId,
        Domain: batch.Domain.ToString(),
        RowCount: batch.Rows.Length,
        BranchCount: branches.Length,
        DistinctSubPhases: batch.Rows.SelectMany(row => row.TargetSubPhases ?? []).Select(subPhase => subPhase.Id).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToArray(),
        IsSuccess: training.IsSuccess,
        Verdict: BuildVerdict(training, stopwatch.Elapsed.TotalMilliseconds),
        ErrorCode: training.ErrorCode ?? "",
        ErrorMessage: training.ErrorMessage ?? "",
        ElapsedMs: stopwatch.Elapsed.TotalMilliseconds,
        TrainerReportedMs: result?.TrainingTimeMs ?? 0,
        CpuPercent: cpuPercent,
        WorkingSetDeltaMb: BytesToMb(memoryAfter - memoryBefore),
        ManagedAllocationDeltaMb: BytesToMb(allocationAfter - allocationBefore),
        CheckpointBytesDelta: diskAfter - diskBefore,
        CheckpointBytesTotal: diskAfter,
        RegisteredFlowCount: result?.RegisteredFlowIds.Length ?? 0,
        RegisteredSubPhaseCount: result?.RegisteredSubPhaseIds.Length ?? 0,
        RegisteredUnitCount: result?.RegisteredUnitIds.Length ?? 0,
        BatchedBranchCount: result?.BatchedBranchCount ?? 0,
        BatchedDpoStepCount: result?.BatchedDpoStepCount ?? 0,
        MaxTrainingStepCount: result?.BranchTimings.Length > 0 ? result.BranchTimings.Max(timing => timing.TrainingStepCount) : 0,
        WarmCacheHitCount: result?.BranchTimings.Count(timing => timing.UsedWarmCache) ?? 0,
        DpoMsTotal: result?.BranchTimings.Sum(timing => timing.DpoMs) ?? 0,
        VerificationPassed: verification.Passed,
        VerificationCount: verification.Count,
        VerificationFailures: verification.Failures,
        FirstRowId: batch.Rows.First().RowId,
        LastRowId: batch.Rows.Last().RowId,
        Notes: result?.Notes ?? "");

    batchSummaries.Add(summary);
    await File.AppendAllTextAsync(batchJsonl, JsonSerializer.Serialize(summary) + Environment.NewLine, Encoding.UTF8);
    await File.AppendAllTextAsync(progressPath, $"{DateTimeOffset.Now:O} batch {index + 1}/{batches.Length} domain={summary.Domain} rows={summary.RowCount} branches={summary.BranchCount} verdict={summary.Verdict} elapsed_ms={summary.ElapsedMs:0.0} verify={summary.VerificationPassed}{Environment.NewLine}", Encoding.UTF8);
}

totalStopwatch.Stop();
var finalSummary = new RunSummary(
    RunId: runId,
    SourceRowsPath: sourceRowsPath,
    ResultRoot: resultRoot,
    StartedAt: DateTimeOffset.Now - totalStopwatch.Elapsed,
    CompletedAt: DateTimeOffset.Now,
    TotalRows: allRows.Length,
    TotalBranches: batches.Sum(batch => BuildBranches(batch.Rows).Length),
    BatchCount: batches.Length,
    AcceptedBatchCount: batchSummaries.Count(batch => batch.Verdict == "ACCEPT_BATCH"),
    ResourceReviewBatchCount: batchSummaries.Count(batch => batch.Verdict == "RESOURCE_REVIEW"),
    LogicReviewBatchCount: batchSummaries.Count(batch => batch.Verdict == "LOGIC_REVIEW"),
    FailedBatchCount: batchSummaries.Count(batch => !batch.IsSuccess),
    TotalElapsedMs: totalStopwatch.Elapsed.TotalMilliseconds,
    AverageBatchElapsedMs: batchSummaries.Count == 0 ? 0 : batchSummaries.Average(batch => batch.ElapsedMs),
    MaxBatchElapsedMs: batchSummaries.Count == 0 ? 0 : batchSummaries.Max(batch => batch.ElapsedMs),
    AverageWorkingSetDeltaMb: batchSummaries.Count == 0 ? 0 : batchSummaries.Average(batch => batch.WorkingSetDeltaMb),
    MaxWorkingSetDeltaMb: batchSummaries.Count == 0 ? 0 : batchSummaries.Max(batch => batch.WorkingSetDeltaMb),
    FinalFlowCount: flows.ListDescriptors().Count,
    FinalUnitCount: units.ListDescriptors().Count,
    CoveredSubPhases: units.ListDescriptors().Select(descriptor => ExtractSubPhaseFromUnitId(descriptor.UnitId)).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToArray(),
    DomainSummaries: batchSummaries.GroupBy(batch => batch.Domain).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new DomainRunSummary(
        group.Key,
        group.Count(),
        group.Sum(batch => batch.RowCount),
        group.Sum(batch => batch.BranchCount),
        group.Count(batch => batch.Verdict == "ACCEPT_BATCH"),
        group.Count(batch => batch.Verdict == "RESOURCE_REVIEW"),
        group.Sum(batch => batch.ElapsedMs))).ToArray(),
    Batches: batchSummaries.ToArray());

var summaryJson = Path.Combine(resultRoot, "xiigen-session-batched-teaching-summary.json");
await File.WriteAllTextAsync(summaryJson, JsonSerializer.Serialize(finalSummary, new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
WriteMarkdownSummary(Path.Combine(resultRoot, "xiigen-session-batched-teaching-summary.md"), finalSummary);

Console.WriteLine($"RunId: {runId}");
Console.WriteLine($"Rows: {finalSummary.TotalRows}");
Console.WriteLine($"Branches: {finalSummary.TotalBranches}");
Console.WriteLine($"Batches: {finalSummary.BatchCount}");
Console.WriteLine($"Accepted: {finalSummary.AcceptedBatchCount}");
Console.WriteLine($"Resource review: {finalSummary.ResourceReviewBatchCount}");
Console.WriteLine($"Logic review: {finalSummary.LogicReviewBatchCount}");
Console.WriteLine($"Failed: {finalSummary.FailedBatchCount}");
Console.WriteLine($"Elapsed ms: {finalSummary.TotalElapsedMs:0.0}");
Console.WriteLine($"Result root: {resultRoot}");

static IEnumerable<TeachingBatch> BuildBatches(IReadOnlyList<SessionLearningRow> rows)
{
    var pending = new Dictionary<DomainLabel, List<SessionLearningRow>>();
    foreach (var row in rows.OrderBy(row => row.RowNumber))
    {
        var domain = PromptDomainClassifier.Classify(row.UserRequest ?? "").Domain;
        var size = domain == DomainLabel.BUG ? 20 : 100;
        if (!pending.TryGetValue(domain, out var list))
        {
            list = [];
            pending[domain] = list;
        }

        list.Add(row);
        if (list.Count >= size)
        {
            yield return new TeachingBatch(domain, list.ToArray());
            list.Clear();
        }
    }

    foreach (var item in pending.OrderBy(item => item.Key.ToString(), StringComparer.Ordinal))
    {
        if (item.Value.Count > 0)
            yield return new TeachingBatch(item.Key, item.Value.ToArray());
    }
}

static LogicalFlowResult[] BuildBranches(IReadOnlyList<SessionLearningRow> rows)
{
    var branches = new List<LogicalFlowResult>();
    foreach (var row in rows)
    {
        foreach (var subPhase in row.TargetSubPhases ?? [])
        {
            if (string.IsNullOrWhiteSpace(subPhase.Id))
                continue;

            var summary = new LogicalFlowSummary(
                $"{row.RowId}-{subPhase.Id}-summary",
                1,
                0,
                1,
                "knowledge-edge",
                false,
                false,
                true,
                "teach_generated_capability",
                1,
                "Routed branch has no learned capability before teaching.",
                $"Teaching branch for real session row {row.RowId}.",
                0,
                0);

            var metrics = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["missing_sub_phase"] = subPhase.Id,
                ["routed_sub_phase_id"] = subPhase.Id,
                ["sub_phase_id"] = subPhase.Id,
                ["phase_id"] = subPhase.PhaseId ?? "",
                ["source_row_id"] = row.RowId ?? "",
                ["source_conversation_uuid"] = row.ConversationUuid ?? "",
                ["source_message_uuid"] = row.MessageUuid ?? "",
                ["knowledge_edge"] = "true"
            };

            branches.Add(new LogicalFlowResult(
                $"knowledge-edge-{subPhase.Id}-{row.RowId}",
                $"generated-capability-{subPhase.Id}",
                "KNOWLEDGE_EDGE",
                $"Real session teaching row {row.RowId}: {row.UserRequest}",
                summary,
                metrics,
                [row.SourcePath ?? row.RowId ?? ""],
                [$"knowledge_edge_for_{subPhase.Id}"]));
        }
    }

    return branches.ToArray();
}

static VerificationSummary VerifyBatchFlows(
    InMemoryLogicalFlowRegistry flows,
    InMemoryLogicalUnitRegistry units,
    IReadOnlyList<SessionLearningRow> rows,
    string batchId)
{
    var failures = new List<string>();
    var count = 0;
    foreach (var subPhaseId in rows.SelectMany(row => row.TargetSubPhases ?? []).Select(subPhase => subPhase.Id).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal))
    {
        count++;
        var flags = new LogicalExecutionFlags { UseIdleLearningScheduling = false };
        var factoryRequest = new LogicalFlowFactoryRequest(
            $"{batchId}-verify-{subPhaseId}",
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

        var flowResult = binding.Value!.Flow.ExecuteAsync(new LogicalFlowRequest<string>(
            $"{batchId}-verify-{subPhaseId}",
            binding.Value.FlowId,
            binding.Value.ScenarioId,
            $"verify generated capability for sub-phase {subPhaseId}",
            flags,
            new Dictionary<string, object> { ["verification.sub_phase"] = subPhaseId })).GetAwaiter().GetResult();
        if (!flowResult.IsSuccess)
            failures.Add($"{subPhaseId}: {flowResult.ErrorCode} {flowResult.ErrorMessage}");
    }

    return new VerificationSummary(count, failures.Count == 0, failures.ToArray());
}

static string BuildVerdict(AgentInfrastructure.OperationResult<LogicalCapabilityTrainingResult> training, double elapsedMs)
{
    if (!training.IsSuccess)
        return "LOGIC_REVIEW";
    if (training.Value is null || !training.Value.CapabilityRegistered)
        return "LOGIC_REVIEW";
    if (elapsedMs > 120_000)
        return "RESOURCE_REVIEW";
    return "ACCEPT_BATCH";
}

static double ComputeCpuPercent(TimeSpan before, TimeSpan after, TimeSpan elapsed)
{
    if (elapsed.TotalMilliseconds <= 0)
        return 0;
    return Math.Max(0, (after - before).TotalMilliseconds / elapsed.TotalMilliseconds / Math.Max(1, Environment.ProcessorCount) * 100.0);
}

static double BytesToMb(long bytes)
{
    return bytes / 1024.0 / 1024.0;
}

static long DirectorySize(string path)
{
    if (!Directory.Exists(path))
        return 0;
    return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length);
}

static string ExtractSubPhaseFromUnitId(string unitId)
{
    var marker = "-generated-capability-";
    _ = marker;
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
    writer.WriteLine("# XIIGen Session Batched Teaching Summary");
    writer.WriteLine();
    writer.WriteLine($"Run id: `{summary.RunId}`");
    writer.WriteLine($"Source rows: `{summary.SourceRowsPath}`");
    writer.WriteLine();
    writer.WriteLine("## Totals");
    writer.WriteLine($"- Rows: {summary.TotalRows}");
    writer.WriteLine($"- Branches: {summary.TotalBranches}");
    writer.WriteLine($"- Batches: {summary.BatchCount}");
    writer.WriteLine($"- Accepted: {summary.AcceptedBatchCount}");
    writer.WriteLine($"- Resource review: {summary.ResourceReviewBatchCount}");
    writer.WriteLine($"- Logic review: {summary.LogicReviewBatchCount}");
    writer.WriteLine($"- Failed: {summary.FailedBatchCount}");
    writer.WriteLine($"- Total elapsed: {summary.TotalElapsedMs:0.0} ms");
    writer.WriteLine($"- Average batch elapsed: {summary.AverageBatchElapsedMs:0.0} ms");
    writer.WriteLine($"- Max batch elapsed: {summary.MaxBatchElapsedMs:0.0} ms");
    writer.WriteLine($"- Average working-set delta: {summary.AverageWorkingSetDeltaMb:0.0} MB");
    writer.WriteLine($"- Max working-set delta: {summary.MaxWorkingSetDeltaMb:0.0} MB");
    writer.WriteLine($"- Final flows: {summary.FinalFlowCount}");
    writer.WriteLine($"- Final units: {summary.FinalUnitCount}");
    writer.WriteLine($"- Covered sub-phases: {string.Join(", ", summary.CoveredSubPhases)}");
    writer.WriteLine();
    writer.WriteLine("## Domain Summary");
    writer.WriteLine("| Domain | Batches | Rows | Branches | Accepted | Resource Review | Elapsed ms |");
    writer.WriteLine("|---|---:|---:|---:|---:|---:|---:|");
    foreach (var domain in summary.DomainSummaries)
        writer.WriteLine($"| {domain.Domain} | {domain.BatchCount} | {domain.RowCount} | {domain.BranchCount} | {domain.AcceptedBatchCount} | {domain.ResourceReviewBatchCount} | {domain.ElapsedMs:0.0} |");
    writer.WriteLine();
    writer.WriteLine("## Batch Rows");
    writer.WriteLine("| # | Domain | Rows | Branches | Verdict | Elapsed ms | CPU % | RAM MB | Verify | First | Last |");
    writer.WriteLine("|---:|---|---:|---:|---|---:|---:|---:|---|---|---|");
    foreach (var batch in summary.Batches)
        writer.WriteLine($"| {batch.BatchIndex} | {batch.Domain} | {batch.RowCount} | {batch.BranchCount} | {batch.Verdict} | {batch.ElapsedMs:0.0} | {batch.CpuPercent:0.0} | {batch.WorkingSetDeltaMb:0.0} | {batch.VerificationPassed} | {batch.FirstRowId} | {batch.LastRowId} |");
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

public sealed record TeachingBatch(DomainLabel Domain, SessionLearningRow[] Rows);

public sealed record VerificationSummary(int Count, bool Passed, string[] Failures);

public sealed record BatchSummary(
    int BatchIndex,
    string BatchId,
    string Domain,
    int RowCount,
    int BranchCount,
    string[] DistinctSubPhases,
    bool IsSuccess,
    string Verdict,
    string ErrorCode,
    string ErrorMessage,
    double ElapsedMs,
    double TrainerReportedMs,
    double CpuPercent,
    double WorkingSetDeltaMb,
    double ManagedAllocationDeltaMb,
    long CheckpointBytesDelta,
    long CheckpointBytesTotal,
    int RegisteredFlowCount,
    int RegisteredSubPhaseCount,
    int RegisteredUnitCount,
    int BatchedBranchCount,
    int BatchedDpoStepCount,
    int MaxTrainingStepCount,
    int WarmCacheHitCount,
    double DpoMsTotal,
    bool VerificationPassed,
    int VerificationCount,
    string[] VerificationFailures,
    string FirstRowId,
    string LastRowId,
    string Notes);

public sealed record DomainRunSummary(
    string Domain,
    int BatchCount,
    int RowCount,
    int BranchCount,
    int AcceptedBatchCount,
    int ResourceReviewBatchCount,
    double ElapsedMs);

public sealed record RunSummary(
    string RunId,
    string SourceRowsPath,
    string ResultRoot,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    int TotalRows,
    int TotalBranches,
    int BatchCount,
    int AcceptedBatchCount,
    int ResourceReviewBatchCount,
    int LogicReviewBatchCount,
    int FailedBatchCount,
    double TotalElapsedMs,
    double AverageBatchElapsedMs,
    double MaxBatchElapsedMs,
    double AverageWorkingSetDeltaMb,
    double MaxWorkingSetDeltaMb,
    int FinalFlowCount,
    int FinalUnitCount,
    string[] CoveredSubPhases,
    DomainRunSummary[] DomainSummaries,
    BatchSummary[] Batches);
