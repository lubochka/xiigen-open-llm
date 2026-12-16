using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using SemanticCompilerAdapter;
using Domain = SemanticCompiler29.Domain;

var sourceRowsPath = ReadStringArg(
    args,
    "--source",
    @"C:\Users\usr01\Documents\xiigen\llm mvp\external-sources-training-sets\claude-export\batch-0000\xiigen-session-all-eligible-current-filter\rows.jsonl");
var experimentRoot = @"C:\Projects\llm_mvp_core\experiments-v2\XIIGEN-DOCS-BATCH-COMPARISON";
var comparisonRunId = $"run-{DateTime.Now:yyyy-MM-dd-HHmmss}";
var comparisonRoot = Path.Combine(experimentRoot, comparisonRunId);
var requestedRows = ReadIntArg(args, "--rows", 200);
var batchSizes = ReadSizesArg(args, "--sizes", [20, 200, 50, 100]);
var trustRowDomain = ReadBoolArg(args, "--trust-row-domain");
Directory.CreateDirectory(comparisonRoot);

var jsonOptions = new JsonSerializerOptions { WriteIndented = true, PropertyNameCaseInsensitive = true };
var jsonLineOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

var corpusStopwatch = Stopwatch.StartNew();
var corpus = LoadFixedCorpus(sourceRowsPath, requestedRows);
corpusStopwatch.Stop();
if (corpus.AcceptedRows.Count < requestedRows)
    throw new InvalidOperationException($"Fixed corpus requires {requestedRows} accepted rows, but only {corpus.AcceptedRows.Count} were available.");

var fixedRowsPath = Path.Combine(comparisonRoot, "rows-200-fixed.jsonl");
var rejectedRowsPath = Path.Combine(comparisonRoot, "rejected-rows.jsonl");
await File.WriteAllLinesAsync(fixedRowsPath, corpus.AcceptedRows.Select(row => row.RawJson), Encoding.UTF8);
await File.WriteAllLinesAsync(rejectedRowsPath, corpus.RejectedRows.Select(row => JsonSerializer.Serialize(row, jsonLineOptions)), Encoding.UTF8);
WriteSetPreparationReport(Path.Combine(comparisonRoot, "set-preparation-report.md"), sourceRowsPath, fixedRowsPath, corpus, corpusStopwatch.Elapsed);

var runReports = new List<DetailedRunReport>();
foreach (var batchSize in batchSizes)
{
    var report = await RunBatchSizeAsync(batchSize, corpus.AcceptedRows.Select(row => row.Row).ToArray(), comparisonRoot);
    runReports.Add(report);
}

WriteCrossRunComparison(comparisonRoot, runReports);

Console.WriteLine($"Comparison run: {comparisonRunId}");
Console.WriteLine($"Rows: {requestedRows}");
Console.WriteLine($"Batch sizes: {string.Join(", ", batchSizes)}");
Console.WriteLine($"Result root: {comparisonRoot}");

async Task<DetailedRunReport> RunBatchSizeAsync(
    int batchSize,
    IReadOnlyList<SessionLearningRow> rows,
    string parentRoot)
{
    var runRoot = Path.Combine(parentRoot, $"batch-{batchSize}");
    var checkpointRoot = Path.Combine(runRoot, "checkpoints");
    Directory.CreateDirectory(runRoot);
    Directory.CreateDirectory(checkpointRoot);

    var progressPath = Path.Combine(runRoot, "progress.jsonl");
    var batchSummaryPath = Path.Combine(runRoot, "batch-summary.jsonl");
    var rowSummaryPath = Path.Combine(runRoot, "row-summary.jsonl");
    var stageSummaryPath = Path.Combine(runRoot, "stage-summary.jsonl");

    var gitCommit = RunGit("rev-parse HEAD");
    var preRun = MachineSnapshot.Capture(runRoot, checkpointRoot);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "pre-run-stats.json"), JsonSerializer.Serialize(preRun, jsonOptions), Encoding.UTF8);

    var flags = new LogicalExecutionFlags { UseIdleLearningScheduling = false };

    var physicalBatches = rows
        .Select((row, index) => new { row, index })
        .GroupBy(item => item.index / batchSize)
        .Select(group => group.Select(item => item.row).ToArray())
        .ToArray();

    var rowSummaries = new List<RowTeachingSummary>();
    var batchSummaries = new List<BatchTeachingSummary>();
    var stageSummaries = new List<StageTimingSummary>();
    var domainChains = new List<DomainStepSummary>();
    var regressionSummaries = new List<RegressionSummary>();
    var totalStopwatch = Stopwatch.StartNew();
    var peakCpu = 0.0;
    var peakWorkingSetMb = BytesToMb(Process.GetCurrentProcess().WorkingSet64);

    await AppendJsonLineAsync(progressPath, new { Event = "start", BatchSize = batchSize, Rows = rows.Count, StartedAt = DateTimeOffset.Now });
    AddStage("S0", "corpus_preparation", 0, "", TimeSpan.Zero, Process.GetCurrentProcess(), checkpointRoot, "PASS", "Fixed corpus prepared once at comparison-run root.");

    for (var batchIndex = 0; batchIndex < physicalBatches.Length; batchIndex++)
    {
        // Rebuild the live registries per physical batch so learned unit and flow
        // instances from prior batches can be collected instead of accumulating.
        var topology = new InMemoryLogicalTopologyRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var units = new InMemoryLogicalUnitRegistry();
        var seed = DevelopmentLifecycleTopologySeeder.Seed(topology, flows);
        if (!seed.IsSuccess)
            throw new InvalidOperationException(seed.ErrorMessage);
        var compiler = new PromptRoutingInputCompilerUnit();
        var singleRouter = new SubPhaseRouterUnit(topology);
        var multiRouter = new MultiSubPhaseRouterUnit(topology, singleRouter);
        ReleaseBatchMemory();

        var batchRows = physicalBatches[batchIndex];
        var batchNumber = batchIndex + 1;
        var batchStopwatch = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var cpuBefore = process.TotalProcessorTime;
        var memoryBefore = process.WorkingSet64;
        var allocationBefore = GC.GetTotalAllocatedBytes(precise: true);
        var diskBefore = DirectorySize(checkpointRoot);

        var s1 = Stopwatch.StartNew();
        var orderedBatchRows = batchRows.OrderBy(row => row.RowNumber).ToArray();
        s1.Stop();
        AddStage("S1", "batch_preparation", batchNumber, "", s1.Elapsed, process, checkpointRoot, "PASS", $"rows={orderedBatchRows.Length}");

        var recognition = await RecognizeRowsAsync(
            orderedBatchRows,
            batchSize,
            batchNumber,
            compiler,
            multiRouter,
            flags,
            trustRowDomain);
        foreach (var stage in recognition.StageTimings)
            stageSummaries.Add(stage);
        foreach (var rowSummary in recognition.RowSummaries)
        {
            rowSummaries.Add(rowSummary);
            await AppendJsonLineAsync(rowSummaryPath, rowSummary);
        }

        var s5 = Stopwatch.StartNew();
        var domainGroups = recognition.RowSummaries
            .GroupBy(row => row.Domain)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .ToArray();
        s5.Stop();
        AddStage("S5", "flow_tree_placement", batchNumber, "", s5.Elapsed, process, checkpointRoot, "PASS", $"domain_groups={domainGroups.Length}");

        foreach (var domainGroup in domainGroups)
        {
            var domain = Enum.Parse<Domain>(domainGroup.Key);
            var groupRows = orderedBatchRows
                .Where(row => domainGroup.Any(summary => summary.RowId == row.RowId))
                .ToArray();
            var groupId = $"xiigen-docs-batch-{batchSize}-{batchNumber:0000}-{domain}";

            var s6 = Stopwatch.StartNew();
            var branches = BuildBranches(groupRows);
            var representativePrompt = BuildRepresentativePrompt(groupRows, domain, batchNumber);
            var originalRequest = new LogicalOrchestratorRequest(
                groupId,
                AdaptiveLogicalOrchestrator.ScenarioId,
                representativePrompt,
                flags,
                PromptDomainClassifier.AddToMetadata(new Dictionary<string, object>
                {
                    ["source.package"] = "xiigen-docs-batch-comparison",
                    ["batch.size"] = batchSize,
                    ["batch.index"] = batchNumber,
                    ["domain.label"] = domain.ToString()
                }, new PromptDomainClassification(domain, 1.0, ["batch-domain"])));
            s6.Stop();
            AddStage("S6", "training_set_build", batchNumber, domain.ToString(), s6.Elapsed, process, checkpointRoot, "PASS", $"branches={branches.Length}");

            process.Refresh();
            await AppendJsonLineAsync(progressPath, new
            {
                Event = "domain_start",
                BatchSize = batchSize,
                BatchIndex = batchNumber,
                Domain = domain.ToString(),
                Rows = groupRows.Length,
                Branches = branches.Length,
                WorkingSetMb = BytesToMb(process.WorkingSet64),
                CheckpointBytes = DirectorySize(checkpointRoot),
                StartedAt = DateTimeOffset.Now
            });

            var trainerDiskBefore = DirectorySize(checkpointRoot);
            var trainStopwatch = Stopwatch.StartNew();
            DefaultLogicalCapabilityTrainer? trainer = new(checkpointRoot);
            var compiledPrompt = new SemanticTeachingPromptCompiler().Compile(originalRequest.UserRequest);
            var training = await trainer.TrainAndRegisterAsync(
                new LogicalCapabilityTrainingRequest(groupId, originalRequest, branches, topology, flows, units)
                {
                    Domain = domain,
                    CompiledPrompt = compiledPrompt.IsSuccess ? compiledPrompt.Value : null
                });
            trainStopwatch.Stop();
            var trainerDiskAfter = DirectorySize(checkpointRoot);

            var trainingResult = training.Value;
            var dpoMs = trainingResult?.BranchTimings.Sum(timing => timing.DpoMs) ?? 0;
            var checkpointMs = trainingResult?.BranchTimings.Sum(timing =>
                timing.SaveArtifactsMs +
                timing.WrapUnitMs +
                timing.SaveManifestMs +
                timing.RegisterUnitMs +
                timing.RegisterFlowMs) ?? 0;
            var dpoMetrics = ReadDpoMetrics(checkpointRoot, groupId, domain.ToString());
            AddStage("S7", "lora_dpo_training", batchNumber, domain.ToString(), TimeSpan.FromMilliseconds(dpoMs), process, checkpointRoot, training.IsSuccess ? "PASS" : "FAIL", $"loss={dpoMetrics?.Loss:0.###}; accuracy={dpoMetrics?.Accuracy:0.###}");
            AddStage("S8", "checkpoint_registry", batchNumber, domain.ToString(), TimeSpan.FromMilliseconds(checkpointMs), process, checkpointRoot, "PASS", $"disk_delta={trainerDiskAfter - trainerDiskBefore}");

            var s9 = Stopwatch.StartNew();
            var verification = VerifyBatchFlows(flows, units, groupRows, groupId);
            s9.Stop();
            AddStage("S9", "flow_execution", batchNumber, domain.ToString(), s9.Elapsed, process, checkpointRoot, verification.Passed ? "PASS" : "REVIEW", $"checked={verification.Count}");

            AddStage("S10", "beautifier_translation", batchNumber, domain.ToString(), TimeSpan.Zero, process, checkpointRoot, "PASS", "Beautifier/result translation did not run in this teaching path.");

            var batchDomainSummary = new BatchTeachingSummary(
                BatchSize: batchSize,
                BatchIndex: batchNumber,
                Domain: domain.ToString(),
                RowCount: groupRows.Length,
                BranchCount: branches.Length,
                DistinctSubPhases: groupRows.SelectMany(row => row.TargetSubPhases ?? []).Select(subPhase => subPhase.Id).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                Verdict: BuildVerdict(training, trainStopwatch.Elapsed.TotalMilliseconds, verification.Passed),
                IsSuccess: training.IsSuccess,
                ErrorCode: training.ErrorCode ?? "",
                ErrorMessage: training.ErrorMessage ?? "",
                ElapsedMs: trainStopwatch.Elapsed.TotalMilliseconds,
                TrainerReportedMs: trainingResult?.TrainingTimeMs ?? 0,
                DpoMsTotal: dpoMs,
                DpoLoss: dpoMetrics?.Loss ?? 0,
                DpoAccuracy: dpoMetrics?.Accuracy ?? 0,
                RewardMargin: dpoMetrics?.RewardMargin ?? 0,
                CpuPercent: 0,
                WorkingSetDeltaMb: 0,
                ManagedAllocationDeltaMb: 0,
                CheckpointBytesDelta: trainerDiskAfter - trainerDiskBefore,
                CheckpointBytesTotal: trainerDiskAfter,
                RegisteredFlowCount: trainingResult?.RegisteredFlowIds.Length ?? 0,
                RegisteredUnitCount: trainingResult?.RegisteredUnitIds.Length ?? 0,
                BatchedBranchCount: trainingResult?.BatchedBranchCount ?? 0,
                BatchedDpoStepCount: trainingResult?.BatchedDpoStepCount ?? 0,
                MaxTrainingStepCount: trainingResult?.BranchTimings.Length > 0 ? trainingResult.BranchTimings.Max(timing => timing.TrainingStepCount) : 0,
                WarmCacheHitCount: trainingResult?.BranchTimings.Count(timing => timing.UsedWarmCache) ?? 0,
                VerificationPassed: verification.Passed,
                VerificationFailures: verification.Failures,
                FirstRowId: groupRows.First().RowId,
                LastRowId: groupRows.Last().RowId,
                Notes: trainingResult?.Notes ?? "");

            batchSummaries.Add(batchDomainSummary);
            await AppendJsonLineAsync(batchSummaryPath, batchDomainSummary);
            process.Refresh();
            peakWorkingSetMb = Math.Max(peakWorkingSetMb, BytesToMb(process.WorkingSet64));
            await AppendJsonLineAsync(progressPath, new
            {
                Event = "domain_complete",
                BatchSize = batchSize,
                BatchIndex = batchNumber,
                Domain = domain.ToString(),
                Rows = groupRows.Length,
                Branches = branches.Length,
                Verdict = batchDomainSummary.Verdict,
                ElapsedMs = batchDomainSummary.ElapsedMs,
                DpoMsTotal = batchDomainSummary.DpoMsTotal,
                WorkingSetMb = BytesToMb(process.WorkingSet64),
                CheckpointBytes = trainerDiskAfter,
                CompletedAt = DateTimeOffset.Now
            });

            foreach (var timing in trainingResult?.BranchTimings ?? [])
            {
                domainChains.Add(new DomainStepSummary(
                    Domain: domain.ToString(),
                    BatchSize: batchSize,
                    BatchIndex: batchNumber,
                    Step: timing.TrainingStepCount,
                    SubPhaseId: timing.SubPhaseId,
                    UnitId: timing.UnitId,
                    ParentUnitId: timing.ParentUnitId,
                    UsedWarmCache: timing.UsedWarmCache,
                    DpoElapsedMs: timing.DpoMs,
                    Loss: dpoMetrics?.Loss ?? 0,
                    ChosenReward: dpoMetrics?.ChosenReward ?? 0,
                    RejectedReward: dpoMetrics?.RejectedReward ?? 0,
                    RewardMargin: dpoMetrics?.RewardMargin ?? 0,
                    Accuracy: dpoMetrics?.Accuracy ?? 0,
                    Branches: branches.Length));
            }

            trainer.ClearCache();
            trainer = null;
            ReleaseBatchMemory();
            process.Refresh();
            await AppendJsonLineAsync(progressPath, new
            {
                Event = "domain_memory_released",
                BatchSize = batchSize,
                BatchIndex = batchNumber,
                Domain = domain.ToString(),
                WorkingSetMb = BytesToMb(process.WorkingSet64),
                ReleasedAt = DateTimeOffset.Now
            });
        }

        var s11 = Stopwatch.StartNew();
        var regression = RunRegressionWindow(flows, units, rows, batchRows, batchSize, batchNumber);
        s11.Stop();
        regressionSummaries.Add(regression);
        AddStage("S11", "regression_window", batchNumber, "", s11.Elapsed, process, checkpointRoot, regression.Passed ? "PASS" : "REVIEW", $"checked={regression.CheckedCount}");

        batchStopwatch.Stop();
        process.Refresh();
        var cpuAfter = process.TotalProcessorTime;
        var memoryAfter = process.WorkingSet64;
        var allocationAfter = GC.GetTotalAllocatedBytes(precise: true);
        var diskAfter = DirectorySize(checkpointRoot);
        var cpuPercent = ComputeCpuPercent(cpuBefore, cpuAfter, batchStopwatch.Elapsed);
        peakCpu = Math.Max(peakCpu, cpuPercent);
        peakWorkingSetMb = Math.Max(peakWorkingSetMb, BytesToMb(memoryAfter));

        for (var i = batchSummaries.Count - domainGroups.Length; i < batchSummaries.Count; i++)
        {
            var current = batchSummaries[i];
            batchSummaries[i] = current with
            {
                CpuPercent = cpuPercent,
                WorkingSetDeltaMb = BytesToMb(memoryAfter - memoryBefore),
                ManagedAllocationDeltaMb = BytesToMb(allocationAfter - allocationBefore),
                CheckpointBytesTotal = diskAfter
            };
        }

        await AppendJsonLineAsync(progressPath, new
        {
            Event = "batch_complete",
            BatchSize = batchSize,
            BatchIndex = batchNumber,
            Rows = batchRows.Length,
            ElapsedMs = batchStopwatch.Elapsed.TotalMilliseconds,
            CpuPercent = cpuPercent,
            WorkingSetMb = BytesToMb(memoryAfter),
            DiskBytes = diskAfter
        });

        ReleaseBatchMemory();
        process.Refresh();
        await AppendJsonLineAsync(progressPath, new
        {
            Event = "batch_memory_released",
            BatchSize = batchSize,
            BatchIndex = batchNumber,
            WorkingSetMb = BytesToMb(process.WorkingSet64),
            ReleasedAt = DateTimeOffset.Now
        });
    }

    totalStopwatch.Stop();

    var finalSnapshot = MachineSnapshot.Capture(runRoot, checkpointRoot);
    var subPhaseSummaries = BuildSubPhaseSummaries(rows, batchSummaries, domainChains);
    var flowTree = BuildFlowTreeSummary(rows, subPhaseSummaries);
    var loraAudit = BuildLoraAudit(checkpointRoot);
    var diskProfile = new DiskProfile(preRun.AvailableDiskBytes, finalSnapshot.AvailableDiskBytes, DirectorySize(runRoot), DirectorySize(checkpointRoot));
    var comparisonMetrics = BuildComparisonMetrics(batchSize, batchSummaries, totalStopwatch.Elapsed, peakCpu, peakWorkingSetMb, diskProfile, finalSnapshot);
    AddStage("S12", "report_write", physicalBatches.Length, "", TimeSpan.Zero, Process.GetCurrentProcess(), checkpointRoot, "PASS", "Report write stage recorded before final artifact serialization.");

    var report = new DetailedRunReport(
        RunId: comparisonRunId,
        BatchSize: batchSize,
        TotalRows: rows.Count,
        GitCommit: gitCommit,
        StartedAtUtc: DateTimeOffset.Now - totalStopwatch.Elapsed,
        CompletedAtUtc: DateTimeOffset.Now,
        ResourceProfile: comparisonMetrics,
        SubPhaseTable: subPhaseSummaries,
        DomainChains: domainChains.ToArray(),
        FlowTreeCoverage: flowTree,
        LoraAudit: loraAudit,
        DiskProfile: diskProfile,
        Regression: regressionSummaries.ToArray(),
        StageSummaries: stageSummaries.ToArray(),
        RowSummaries: rowSummaries.ToArray(),
        BatchSummaries: batchSummaries.ToArray());

    await File.WriteAllTextAsync(Path.Combine(runRoot, "stage-summary.jsonl"), string.Join(Environment.NewLine, stageSummaries.Select(stage => JsonSerializer.Serialize(stage, jsonLineOptions))) + Environment.NewLine, Encoding.UTF8);
    await File.WriteAllTextAsync(batchSummaryPath, string.Join(Environment.NewLine, batchSummaries.Select(batch => JsonSerializer.Serialize(batch, jsonLineOptions))) + Environment.NewLine, Encoding.UTF8);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "subphase-summary.json"), JsonSerializer.Serialize(subPhaseSummaries, jsonOptions), Encoding.UTF8);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "flow-tree-summary.json"), JsonSerializer.Serialize(flowTree, jsonOptions), Encoding.UTF8);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "lora-audit.json"), JsonSerializer.Serialize(loraAudit, jsonOptions), Encoding.UTF8);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "disk-profile.json"), JsonSerializer.Serialize(diskProfile, jsonOptions), Encoding.UTF8);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "comparison-metrics.json"), JsonSerializer.Serialize(comparisonMetrics, jsonOptions), Encoding.UTF8);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "detailed-report.json"), JsonSerializer.Serialize(report, jsonOptions), Encoding.UTF8);
    await File.WriteAllTextAsync(Path.Combine(runRoot, "detailed-report.md"), RenderDetailedReport(report), Encoding.UTF8);

    return report;

    void AddStage(string stageId, string stageName, int batchIndex, string domain, TimeSpan elapsed, Process process, string checkpointPath, string status, string notes)
    {
        process.Refresh();
        stageSummaries.Add(new StageTimingSummary(
            StageId: stageId,
            StageName: stageName,
            BatchSize: batchSize,
            BatchIndex: batchIndex,
            Domain: domain,
            ElapsedMs: elapsed.TotalMilliseconds,
            WorkingSetMb: BytesToMb(process.WorkingSet64),
            CheckpointBytes: DirectorySize(checkpointPath),
            Status: status,
            Notes: notes));
    }
}

static void ReleaseBatchMemory()
{
    GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
    GC.WaitForPendingFinalizers();
    GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
}

async Task<RecognitionBatchResult> RecognizeRowsAsync(
    IReadOnlyList<SessionLearningRow> rows,
    int batchSize,
    int batchIndex,
    PromptRoutingInputCompilerUnit compiler,
    MultiSubPhaseRouterUnit router,
    LogicalExecutionFlags flags,
    bool trustRowDomain)
{
    var rowSummaries = new List<RowTeachingSummary>();
    var stages = new List<StageTimingSummary>();
    var process = Process.GetCurrentProcess();

    var s2 = Stopwatch.StartNew();
    var compiledRows = new List<(SessionLearningRow Row, PromptDomainClassification Domain, AgentInfrastructure.OperationResult<LogicalUnitResult<SubPhaseRouterSourceDocument>> Compiled)>();
    foreach (var row in rows)
    {
        var domain = trustRowDomain && Enum.TryParse<Domain>(row.Domain, ignoreCase: true, out var rowDomain)
            ? new PromptDomainClassification(rowDomain, 1.0, ["source-row-domain"], UsedContext: false)
            : PromptDomainClassifier.Classify(row.UserRequest ?? "");
        var metadata = PromptDomainClassifier.AddToMetadata(new Dictionary<string, object>
        {
            ["batch.size"] = batchSize,
            ["batch.index"] = batchIndex,
            ["source.row_id"] = row.RowId,
            ["source.domain_trusted"] = trustRowDomain
        }, domain);
        var request = new LogicalOrchestratorRequest(row.RowId, AdaptiveLogicalOrchestrator.ScenarioId, row.UserRequest ?? "", flags, metadata);
        var compiled = await compiler.ExecuteAsync(new LogicalUnitRequest<LogicalOrchestratorRequest>(
            row.RowId,
            PromptRoutingInputCompilerUnit.Id,
            PromptRoutingInputCompilerUnit.Role,
            PromptRoutingInputCompilerUnit.DomainTag,
            request,
            flags,
            metadata));
        compiledRows.Add((row, domain, compiled));
    }

    s2.Stop();
    stages.Add(new StageTimingSummary("S2", "semantic_compilation", batchSize, batchIndex, "", s2.Elapsed.TotalMilliseconds, BytesToMb(process.WorkingSet64), 0, "PASS", $"rows={rows.Count}"));

    var s3 = Stopwatch.StartNew();
    s3.Stop();
    stages.Add(new StageTimingSummary("S3", "domain_recognition", batchSize, batchIndex, "", s3.Elapsed.TotalMilliseconds, BytesToMb(process.WorkingSet64), 0, "PASS", $"rows={rows.Count}"));

    var s4 = Stopwatch.StartNew();
    foreach (var item in compiledRows)
    {
        var selected = Array.Empty<string>();
        var rejected = Array.Empty<string>();
        var branchCapHit = false;
        var routeError = "";
        if (item.Compiled.IsSuccess)
        {
            var routed = await router.ExecuteAsync(new LogicalUnitRequest<SubPhaseRouterSourceDocument>(
                item.Row.RowId,
                MultiSubPhaseRouterUnit.Id,
                MultiSubPhaseRouterUnit.Role,
                MultiSubPhaseRouterUnit.DomainTag,
                item.Compiled.Value!.Output,
                flags,
                new Dictionary<string, object>()));
            if (routed.IsSuccess)
            {
                var all = routed.Value!.Output
                    .OrderByDescending(decision => decision.Confidence)
                    .ThenBy(decision => decision.PredictedSubPhaseId, StringComparer.Ordinal)
                    .ToArray();
                selected = all.Take(AdaptiveLogicalOrchestrator.MaxAdaptiveBranchCount).Select(decision => decision.PredictedSubPhaseId).Distinct(StringComparer.Ordinal).ToArray();
                rejected = all.Skip(AdaptiveLogicalOrchestrator.MaxAdaptiveBranchCount).Select(decision => decision.PredictedSubPhaseId).Distinct(StringComparer.Ordinal).ToArray();
                branchCapHit = rejected.Length > 0;
            }
            else
            {
                routeError = routed.ErrorCode ?? routed.ErrorMessage ?? "route_failed";
            }
        }
        else
        {
            routeError = item.Compiled.ErrorCode ?? item.Compiled.ErrorMessage ?? "compile_failed";
        }

        rowSummaries.Add(new RowTeachingSummary(
            BatchSize: batchSize,
            BatchIndex: batchIndex,
            RowId: item.Row.RowId,
            RowNumber: item.Row.RowNumber,
            SourcePath: item.Row.SourcePath ?? "",
            Prompt: item.Row.UserRequest ?? "",
            Domain: item.Domain.Domain.ToString(),
            DomainConfidence: item.Domain.Confidence,
            ExpectedSubPhases: item.Row.TargetSubPhases?.Select(subPhase => subPhase.Id).Where(id => !string.IsNullOrWhiteSpace(id)).ToArray() ?? [],
            SelectedSubPhases: selected,
            RejectedSubPhases: rejected,
            BranchCapHit: branchCapHit,
            RouteError: routeError));
    }

    s4.Stop();
    stages.Add(new StageTimingSummary("S4", "topology_routing", batchSize, batchIndex, "", s4.Elapsed.TotalMilliseconds, BytesToMb(process.WorkingSet64), 0, "PASS", $"rows={rows.Count}"));
    return new RecognitionBatchResult(rowSummaries.ToArray(), stages.ToArray());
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
                $"Teaching branch for XIIGen documentation row {row.RowId}.",
                0,
                0);

            var metrics = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["missing_sub_phase"] = subPhase.Id,
                ["routed_sub_phase_id"] = subPhase.Id,
                ["sub_phase_id"] = subPhase.Id,
                ["phase_id"] = subPhase.PhaseId ?? "",
                ["source_row_id"] = row.RowId ?? "",
                ["source_path"] = row.SourcePath ?? "",
                ["knowledge_edge"] = "true"
            };

            branches.Add(new LogicalFlowResult(
                $"knowledge-edge-{subPhase.Id}-{row.RowId}",
                $"generated-capability-{subPhase.Id}",
                "KNOWLEDGE_EDGE",
                $"XIIGen documentation teaching row {row.RowId}: {row.UserRequest}",
                summary,
                metrics,
                [row.SourcePath ?? row.RowId ?? ""],
                [$"knowledge_edge:{subPhase.Id}"]));
        }
    }

    return branches.ToArray();
}

static string BuildRepresentativePrompt(IReadOnlyList<SessionLearningRow> groupRows, Domain domain, int batchNumber)
{
    var prompt = string.Join(" | ",
        groupRows
            .Select(row => row.UserRequest?.Trim() ?? string.Empty)
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Distinct(StringComparer.Ordinal)
            .Take(5));

    return string.IsNullOrWhiteSpace(prompt)
        ? $"domain:{domain} batch:{batchNumber}"
        : prompt;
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

static RegressionSummary RunRegressionWindow(
    InMemoryLogicalFlowRegistry flows,
    InMemoryLogicalUnitRegistry units,
    IReadOnlyList<SessionLearningRow> allRows,
    IReadOnlyList<SessionLearningRow> currentBatchRows,
    int batchSize,
    int batchIndex)
{
    var sampled = allRows.Take(2)
        .Concat(allRows.Skip(Math.Max(0, allRows.Count / 2 - 1)).Take(2))
        .Concat(currentBatchRows.TakeLast(2))
        .GroupBy(row => row.RowId)
        .Select(group => group.First())
        .ToArray();
    var verification = VerifyBatchFlows(flows, units, sampled, $"regression-{batchSize}-{batchIndex}");
    return new RegressionSummary(batchSize, batchIndex, sampled.Length, verification.Passed, verification.Failures);
}

static DpoMetric? ReadDpoMetrics(string checkpointRoot, string runId, string domain)
{
    var directory = Path.Combine(checkpointRoot, Sanitize(runId), Sanitize(domain), "domain-batch");
    if (!Directory.Exists(directory))
        return null;
    var file = Directory.GetFiles(directory, "dpo_step_*.json").OrderBy(path => path, StringComparer.Ordinal).LastOrDefault();
    if (file is null)
        return null;
    return JsonSerializer.Deserialize<DpoMetric>(File.ReadAllText(file), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
}

static SubPhaseRunSummary[] BuildSubPhaseSummaries(
    IReadOnlyList<SessionLearningRow> rows,
    IReadOnlyList<BatchTeachingSummary> batches,
    IReadOnlyList<DomainStepSummary> chains)
{
    var rowBySubPhase = rows
        .SelectMany(row => (row.TargetSubPhases ?? []).Select(subPhase => (row, subPhase)))
        .GroupBy(item => item.subPhase.Id)
        .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);

    return rowBySubPhase
        .OrderByDescending(item => item.Value.Length)
        .ThenBy(item => item.Key, StringComparer.Ordinal)
        .Select(item =>
        {
            var subPhaseChains = chains.Where(chain => chain.SubPhaseId == item.Key).ToArray();
            var first = item.Value.First().subPhase;
            return new SubPhaseRunSummary(
                SubPhaseId: item.Key,
                PhaseId: first.PhaseId ?? "",
                Name: first.Name ?? "",
                TaskType: first.TaskType ?? "",
                Domains: batches.Where(batch => batch.DistinctSubPhases.Contains(item.Key)).Select(batch => batch.Domain).Distinct(StringComparer.Ordinal).OrderBy(domain => domain, StringComparer.Ordinal).ToArray(),
                Appearances: item.Value.Length,
                AvgRowIndex: item.Value.Average(value => value.row.RowNumber),
                AvgTrainingStep: subPhaseChains.Length == 0 ? 0 : subPhaseChains.Average(chain => chain.Step),
                AvgDpoMs: subPhaseChains.Length == 0 ? 0 : subPhaseChains.Average(chain => chain.DpoElapsedMs),
                AvgDpoLoss: subPhaseChains.Length == 0 ? 0 : subPhaseChains.Average(chain => chain.Loss),
                AvgRewardMargin: subPhaseChains.Length == 0 ? 0 : subPhaseChains.Average(chain => chain.RewardMargin),
                AvgAccuracy: subPhaseChains.Length == 0 ? 0 : subPhaseChains.Average(chain => chain.Accuracy),
                AvgCheckpointKb: batches.Where(batch => batch.DistinctSubPhases.Contains(item.Key)).DefaultIfEmpty().Average(batch => batch is null ? 0 : batch.CheckpointBytesDelta / 1024.0),
                VerdictPassRate: batches.Where(batch => batch.DistinctSubPhases.Contains(item.Key)).DefaultIfEmpty().Average(batch => batch is null ? 0 : batch.VerificationPassed ? 1 : 0));
        })
        .ToArray();
}

static FlowTreePhaseSummary[] BuildFlowTreeSummary(
    IReadOnlyList<SessionLearningRow> rows,
    IReadOnlyList<SubPhaseRunSummary> subPhases)
{
    var observed = subPhases.ToDictionary(summary => summary.SubPhaseId, summary => summary, StringComparer.Ordinal);
    return DevelopmentLifecycleTopologySeeder.SubPhaseDefinitions()
        .GroupBy(definition => definition.PhaseId)
        .OrderBy(group => group.Key, StringComparer.Ordinal)
        .Select(group => new FlowTreePhaseSummary(
            group.Key,
            group.Select(definition =>
            {
                observed.TryGetValue(definition.SubPhaseId, out var found);
                return new FlowTreeSubPhaseSummary(
                    definition.SubPhaseId,
                    definition.Name,
                    found?.TaskType ?? "",
                    found?.Domains ?? [],
                    found?.Appearances ?? 0,
                    found is null);
            }).ToArray()))
        .ToArray();
}

static LoraAudit BuildLoraAudit(string checkpointRoot)
{
    var manifests = Directory.Exists(checkpointRoot)
        ? Directory.GetFiles(checkpointRoot, "generated_capability_manifest.json", SearchOption.AllDirectories)
        : [];
    var manifestValues = manifests.Select(path => JsonDocument.Parse(File.ReadAllText(path)).RootElement.Clone()).ToArray();
    var loraRanks = manifestValues.Select(value => value.GetProperty("LoraRank").GetInt32()).Distinct().OrderBy(value => value).ToArray();
    var loraAlphas = manifestValues.Select(value => value.GetProperty("LoraAlpha").GetInt32()).Distinct().OrderBy(value => value).ToArray();
    var hiddenDims = manifestValues.Select(value => value.GetProperty("HiddenDim").GetInt32()).Distinct().OrderBy(value => value).ToArray();
    var chainDepths = manifestValues
        .GroupBy(value => value.GetProperty("DomainTag").GetString() ?? "")
        .ToDictionary(
            group => group.Key,
            group => group.Max(value => value.TryGetProperty("TrainingStepCount", out var step) ? step.GetInt32() : 0),
            StringComparer.Ordinal);
    return new LoraAudit(
        ManifestCount: manifestValues.Length,
        Uniform: loraRanks.Length <= 1 && loraAlphas.Length <= 1 && hiddenDims.Length <= 1,
        LoraRanks: loraRanks,
        LoraAlphas: loraAlphas,
        HiddenDims: hiddenDims,
        ParentChainDepths: chainDepths);
}

static ComparisonMetrics BuildComparisonMetrics(
    int batchSize,
    IReadOnlyList<BatchTeachingSummary> batches,
    TimeSpan elapsed,
    double peakCpu,
    double peakWorkingSetMb,
    DiskProfile disk,
    MachineSnapshot finalSnapshot)
{
    return new ComparisonMetrics(
        BatchSize: batchSize,
        TotalElapsedMs: elapsed.TotalMilliseconds,
        PeakCpuPercent: peakCpu,
        PeakWorkingSetMb: peakWorkingSetMb,
        TotalRamThresholdMb: finalSnapshot.TotalAvailableMemoryMb * 0.8,
        DiskBytesWritten: disk.RunDirectoryBytes,
        DiskThresholdBytes: (long)(disk.AvailableDiskAtStartBytes * 0.8),
        AcceptedCount: batches.Count(batch => batch.Verdict == "ACCEPT_BATCH"),
        ResourceReviewCount: batches.Count(batch => batch.Verdict == "RESOURCE_REVIEW"),
        LogicReviewCount: batches.Count(batch => batch.Verdict == "LOGIC_REVIEW"),
        FailedCount: batches.Count(batch => !batch.IsSuccess),
        ResourceStatus: peakCpu < 80 &&
            peakWorkingSetMb < finalSnapshot.TotalAvailableMemoryMb * 0.8 &&
            disk.RunDirectoryBytes < disk.AvailableDiskAtStartBytes * 0.8
            ? "PASS"
            : "RESOURCE_REVIEW");
}

static void WriteSetPreparationReport(
    string path,
    string sourcePath,
    string fixedRowsPath,
    FixedCorpus corpus,
    TimeSpan elapsed)
{
    using var writer = new StreamWriter(path, append: false, Encoding.UTF8);
    writer.WriteLine("# XIIGen Docs Teaching Set Preparation");
    writer.WriteLine();
    writer.WriteLine($"- Source: `{sourcePath}`");
    writer.WriteLine($"- Fixed rows: `{fixedRowsPath}`");
    writer.WriteLine($"- Rows scanned: {corpus.ScannedCount}");
    writer.WriteLine($"- Rows accepted: {corpus.AcceptedRows.Count}");
    writer.WriteLine($"- Rows rejected: {corpus.RejectedRows.Count}");
    writer.WriteLine($"- Elapsed ms: {elapsed.TotalMilliseconds:0.0}");
    writer.WriteLine("- Selection: oldest deterministic order by RowNumber.");
    writer.WriteLine();
    writer.WriteLine("## Domain Distribution");
    writer.WriteLine("| Domain | Rows |");
    writer.WriteLine("|---|---:|");
    foreach (var group in corpus.AcceptedRows.GroupBy(row => row.Row.Domain).OrderBy(group => group.Key, StringComparer.Ordinal))
        writer.WriteLine($"| {group.Key} | {group.Count()} |");
}

static string RenderDetailedReport(DetailedRunReport report)
{
    var builder = new StringBuilder();
    builder.AppendLine($"# XIIGen Docs Teaching Detailed Report - Batch {report.BatchSize}");
    builder.AppendLine();
    builder.AppendLine("## Run Header");
    builder.AppendLine($"- Run id: `{report.RunId}`");
    builder.AppendLine($"- Batch size: {report.BatchSize}");
    builder.AppendLine($"- Total rows: {report.TotalRows}");
    builder.AppendLine($"- Git commit: `{report.GitCommit}`");
    builder.AppendLine($"- Started UTC: {report.StartedAtUtc:O}");
    builder.AppendLine($"- Completed UTC: {report.CompletedAtUtc:O}");
    builder.AppendLine();
    builder.AppendLine("## Aggregate Resource Profile");
    builder.AppendLine("| Dimension | Value | 80% threshold | Status |");
    builder.AppendLine("|---|---:|---:|---|");
    builder.AppendLine($"| Peak CPU % | {report.ResourceProfile.PeakCpuPercent:0.0} | 80.0 | {(report.ResourceProfile.PeakCpuPercent < 80 ? "PASS" : "REVIEW")} |");
    builder.AppendLine($"| Peak absolute RAM MB | {report.ResourceProfile.PeakWorkingSetMb:0.0} | {report.ResourceProfile.TotalRamThresholdMb:0.0} | {(report.ResourceProfile.PeakWorkingSetMb < report.ResourceProfile.TotalRamThresholdMb ? "PASS" : "REVIEW")} |");
    builder.AppendLine($"| Disk written MB | {report.ResourceProfile.DiskBytesWritten / 1024.0 / 1024.0:0.0} | {report.ResourceProfile.DiskThresholdBytes / 1024.0 / 1024.0:0.0} | {(report.ResourceProfile.DiskBytesWritten < report.ResourceProfile.DiskThresholdBytes ? "PASS" : "REVIEW")} |");
    builder.AppendLine($"| Resource status |  |  | {report.ResourceProfile.ResourceStatus} |");
    builder.AppendLine();
    builder.AppendLine("## Stage Cost");
    builder.AppendLine("| Stage | Elapsed ms |");
    builder.AppendLine("|---|---:|");
    foreach (var group in report.StageSummaries.GroupBy(stage => stage.StageName).OrderBy(group => group.Key, StringComparer.Ordinal))
        builder.AppendLine($"| {group.Key} | {group.Sum(stage => stage.ElapsedMs):0.0} |");
    builder.AppendLine();
    builder.AppendLine("## Sub-Phase Performance");
    builder.AppendLine("| Sub-phase | Phase | Domains | Appearances | Avg step | Avg DPO ms | Loss | Margin | Accuracy |");
    builder.AppendLine("|---|---:|---|---:|---:|---:|---:|---:|---:|");
    foreach (var subPhase in report.SubPhaseTable.OrderByDescending(item => item.Appearances).ThenBy(item => item.SubPhaseId, StringComparer.Ordinal))
        builder.AppendLine($"| {subPhase.SubPhaseId} {subPhase.Name} | {subPhase.PhaseId} | {string.Join(",", subPhase.Domains)} | {subPhase.Appearances} | {subPhase.AvgTrainingStep:0.0} | {subPhase.AvgDpoMs:0.0} | {subPhase.AvgDpoLoss:0.000} | {subPhase.AvgRewardMargin:0.000} | {subPhase.AvgAccuracy:0.00} |");
    builder.AppendLine();
    builder.AppendLine("## Domain Learning Chain");
    builder.AppendLine("| Domain | Steps | Avg DPO ms | Max step | Avg accuracy | Avg margin |");
    builder.AppendLine("|---|---:|---:|---:|---:|---:|");
    foreach (var group in report.DomainChains.GroupBy(chain => chain.Domain).OrderBy(group => group.Key, StringComparer.Ordinal))
        builder.AppendLine($"| {group.Key} | {group.Count()} | {group.Average(chain => chain.DpoElapsedMs):0.0} | {group.Max(chain => chain.Step)} | {group.Average(chain => chain.Accuracy):0.00} | {group.Average(chain => chain.RewardMargin):0.000} |");
    builder.AppendLine();
    builder.AppendLine("## Flow Tree Coverage");
    foreach (var phase in report.FlowTreeCoverage)
    {
        builder.AppendLine($"### Phase {phase.PhaseId}");
        foreach (var subPhase in phase.SubPhases)
        {
            var status = subPhase.NotCovered ? "not covered" : $"domains={string.Join(",", subPhase.Domains)} appearances={subPhase.Appearances}";
            builder.AppendLine($"- {subPhase.SubPhaseId} {subPhase.Name}: {status}");
        }
    }
    builder.AppendLine();
    builder.AppendLine("## LoRA Audit");
    builder.AppendLine($"- Manifest count: {report.LoraAudit.ManifestCount}");
    builder.AppendLine($"- Uniform: {report.LoraAudit.Uniform}");
    builder.AppendLine($"- LoRA ranks: {string.Join(",", report.LoraAudit.LoraRanks)}");
    builder.AppendLine($"- LoRA alphas: {string.Join(",", report.LoraAudit.LoraAlphas)}");
    builder.AppendLine($"- Hidden dims: {string.Join(",", report.LoraAudit.HiddenDims)}");
    builder.AppendLine();
    builder.AppendLine("## Beautifier / Result Translation");
    builder.AppendLine("Beautifier/result translation did not run in this teaching path.");
    builder.AppendLine();
    builder.AppendLine("## Regression Window");
    builder.AppendLine("| Batch | Checked | Passed | Failures |");
    builder.AppendLine("|---:|---:|---|---|");
    foreach (var regression in report.Regression)
        builder.AppendLine($"| {regression.BatchIndex} | {regression.CheckedCount} | {regression.Passed} | {regression.Failures.Length} |");
    return builder.ToString();
}

static void WriteCrossRunComparison(string root, IReadOnlyList<DetailedRunReport> reports)
{
    var jsonPath = Path.Combine(root, "cross-run-comparison.json");
    var mdPath = Path.Combine(root, "cross-run-comparison.md");
    File.WriteAllText(jsonPath, JsonSerializer.Serialize(reports.Select(report => report.ResourceProfile).ToArray(), new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
    using var writer = new StreamWriter(mdPath, append: false, Encoding.UTF8);
    writer.WriteLine("# XIIGen Docs Batch Size Comparison");
    writer.WriteLine();
    writer.WriteLine("## Resource Comparison");
    writer.WriteLine("| Batch size | Total elapsed ms | Peak CPU % | Peak RAM MB | Disk MB | Accepted | Resource review | Logic review |");
    writer.WriteLine("|---:|---:|---:|---:|---:|---:|---:|---:|");
    foreach (var report in reports.OrderBy(report => report.BatchSize))
    {
        var metrics = report.ResourceProfile;
        writer.WriteLine($"| {metrics.BatchSize} | {metrics.TotalElapsedMs:0.0} | {metrics.PeakCpuPercent:0.0} | {metrics.PeakWorkingSetMb:0.0} | {metrics.DiskBytesWritten / 1024.0 / 1024.0:0.0} | {metrics.AcceptedCount} | {metrics.ResourceReviewCount} | {metrics.LogicReviewCount} |");
    }
    writer.WriteLine();
    writer.WriteLine("## Stage Cost Comparison");
    writer.WriteLine("| Stage | Batch 20 | Batch 50 | Batch 100 | Batch 200 |");
    writer.WriteLine("|---|---:|---:|---:|---:|");
    var stageNames = reports.SelectMany(report => report.StageSummaries.Select(stage => stage.StageName)).Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToArray();
    foreach (var stageName in stageNames)
    {
        var values = new[] { 20, 50, 100, 200 }
            .Select(size => reports.FirstOrDefault(report => report.BatchSize == size)?.StageSummaries.Where(stage => stage.StageName == stageName).Sum(stage => stage.ElapsedMs) ?? 0)
            .ToArray();
        writer.WriteLine($"| {stageName} | {values[0]:0.0} | {values[1]:0.0} | {values[2]:0.0} | {values[3]:0.0} |");
    }
    writer.WriteLine();
    var recommended = reports
        .Where(report => report.ResourceProfile.ResourceStatus == "PASS")
        .OrderBy(report => report.ResourceProfile.TotalElapsedMs)
        .FirstOrDefault()
        ?? reports.OrderBy(report => report.ResourceProfile.TotalElapsedMs).First();
    writer.WriteLine("## Recommendation");
    writer.WriteLine();
    writer.WriteLine($"Recommended batch size: {recommended.BatchSize}");
    writer.WriteLine();
    writer.WriteLine("Reason:");
    writer.WriteLine($"- Total elapsed: {recommended.ResourceProfile.TotalElapsedMs:0.0} ms");
    writer.WriteLine($"- Peak CPU: {recommended.ResourceProfile.PeakCpuPercent:0.0}%");
    writer.WriteLine($"- Peak RAM: {recommended.ResourceProfile.PeakWorkingSetMb:0.0} MB");
    writer.WriteLine($"- Disk written: {recommended.ResourceProfile.DiskBytesWritten / 1024.0 / 1024.0:0.0} MB");
    writer.WriteLine($"- Resource status: {recommended.ResourceProfile.ResourceStatus}");
}

static FixedCorpus LoadFixedCorpus(string sourcePath, int take)
{
    var accepted = new List<RawSessionLearningRow>();
    var rejected = new List<RejectedRow>();
    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    var scanned = 0;
    foreach (var line in File.ReadLines(sourcePath))
    {
        if (string.IsNullOrWhiteSpace(line))
            continue;
        scanned++;
        try
        {
            var row = JsonSerializer.Deserialize<SessionLearningRow>(line, options);
            if (row is null || string.IsNullOrWhiteSpace(row.RowId) || string.IsNullOrWhiteSpace(row.UserRequest))
            {
                rejected.Add(new RejectedRow(scanned, "", "missing row id or user request"));
                continue;
            }

            accepted.Add(new RawSessionLearningRow(row, line));
        }
        catch (Exception ex)
        {
            rejected.Add(new RejectedRow(scanned, "", ex.Message));
        }
    }

    return new FixedCorpus(
        scanned,
        accepted.OrderBy(row => row.Row.RowNumber).Take(take).ToArray(),
        rejected.ToArray());
}

static string BuildVerdict(AgentInfrastructure.OperationResult<LogicalCapabilityTrainingResult> training, double elapsedMs, bool verificationPassed)
{
    if (!training.IsSuccess || training.Value is null || !training.Value.CapabilityRegistered)
        return "LOGIC_REVIEW";
    if (!verificationPassed)
        return "LOGIC_REVIEW";
    if (elapsedMs > 120_000)
        return "RESOURCE_REVIEW";
    return "ACCEPT_BATCH";
}

static int ReadIntArg(string[] args, string name, int defaultValue)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out var value)
        ? value
        : defaultValue;
}

static string ReadStringArg(string[] args, string name, string defaultValue)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length && !string.IsNullOrWhiteSpace(args[index + 1])
        ? args[index + 1]
        : defaultValue;
}

static bool ReadBoolArg(string[] args, string name)
{
    var index = Array.IndexOf(args, name);
    if (index < 0)
        return false;

    if (index + 1 >= args.Length)
        return true;

    if (bool.TryParse(args[index + 1], out var value))
        return value;

    return true;
}

static int[] ReadSizesArg(string[] args, string name, int[] defaultValue)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length
        ? args[index + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(int.Parse).ToArray()
        : defaultValue;
}

static string RunGit(string command)
{
    try
    {
        using var process = Process.Start(new ProcessStartInfo("git", command)
        {
            WorkingDirectory = @"C:\Projects\llm_mvp_core",
            RedirectStandardOutput = true,
            RedirectStandardError = true
        });
        return process?.StandardOutput.ReadToEnd().Trim() ?? "";
    }
    catch
    {
        return "";
    }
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

static string Sanitize(string value)
{
    var safeValue = string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();
    var chars = safeValue.Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-').ToArray();
    return string.Join("-", new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
}

static Task AppendJsonLineAsync(string path, object value)
{
    return File.AppendAllTextAsync(path, JsonSerializer.Serialize(value) + Environment.NewLine, Encoding.UTF8);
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

public sealed record RawSessionLearningRow(SessionLearningRow Row, string RawJson);

public sealed record RejectedRow(int SourceLine, string RowId, string Reason);

public sealed record FixedCorpus(int ScannedCount, IReadOnlyList<RawSessionLearningRow> AcceptedRows, IReadOnlyList<RejectedRow> RejectedRows);

public sealed record RecognitionBatchResult(RowTeachingSummary[] RowSummaries, StageTimingSummary[] StageTimings);

public sealed record RowTeachingSummary(
    int BatchSize,
    int BatchIndex,
    string RowId,
    int RowNumber,
    string SourcePath,
    string Prompt,
    string Domain,
    double DomainConfidence,
    string[] ExpectedSubPhases,
    string[] SelectedSubPhases,
    string[] RejectedSubPhases,
    bool BranchCapHit,
    string RouteError);

public sealed record BatchTeachingSummary(
    int BatchSize,
    int BatchIndex,
    string Domain,
    int RowCount,
    int BranchCount,
    string[] DistinctSubPhases,
    string Verdict,
    bool IsSuccess,
    string ErrorCode,
    string ErrorMessage,
    double ElapsedMs,
    double TrainerReportedMs,
    double DpoMsTotal,
    double DpoLoss,
    double DpoAccuracy,
    double RewardMargin,
    double CpuPercent,
    double WorkingSetDeltaMb,
    double ManagedAllocationDeltaMb,
    long CheckpointBytesDelta,
    long CheckpointBytesTotal,
    int RegisteredFlowCount,
    int RegisteredUnitCount,
    int BatchedBranchCount,
    int BatchedDpoStepCount,
    int MaxTrainingStepCount,
    int WarmCacheHitCount,
    bool VerificationPassed,
    string[] VerificationFailures,
    string FirstRowId,
    string LastRowId,
    string Notes);

public sealed record StageTimingSummary(
    string StageId,
    string StageName,
    int BatchSize,
    int BatchIndex,
    string Domain,
    double ElapsedMs,
    double WorkingSetMb,
    long CheckpointBytes,
    string Status,
    string Notes);

public sealed record DpoMetric(int Step, double Loss, double ChosenReward, double RejectedReward, double RewardMargin, double Accuracy);

public sealed record DomainStepSummary(
    string Domain,
    int BatchSize,
    int BatchIndex,
    int Step,
    string SubPhaseId,
    string UnitId,
    string? ParentUnitId,
    bool UsedWarmCache,
    double DpoElapsedMs,
    double Loss,
    double ChosenReward,
    double RejectedReward,
    double RewardMargin,
    double Accuracy,
    int Branches);

public sealed record VerificationSummary(int Count, bool Passed, string[] Failures);

public sealed record RegressionSummary(int BatchSize, int BatchIndex, int CheckedCount, bool Passed, string[] Failures);

public sealed record SubPhaseRunSummary(
    string SubPhaseId,
    string PhaseId,
    string Name,
    string TaskType,
    string[] Domains,
    int Appearances,
    double AvgRowIndex,
    double AvgTrainingStep,
    double AvgDpoMs,
    double AvgDpoLoss,
    double AvgRewardMargin,
    double AvgAccuracy,
    double AvgCheckpointKb,
    double VerdictPassRate);

public sealed record FlowTreePhaseSummary(string PhaseId, FlowTreeSubPhaseSummary[] SubPhases);

public sealed record FlowTreeSubPhaseSummary(string SubPhaseId, string Name, string TaskType, string[] Domains, int Appearances, bool NotCovered);

public sealed record LoraAudit(
    int ManifestCount,
    bool Uniform,
    int[] LoraRanks,
    int[] LoraAlphas,
    int[] HiddenDims,
    IReadOnlyDictionary<string, int> ParentChainDepths);

public sealed record DiskProfile(long AvailableDiskAtStartBytes, long AvailableDiskAtEndBytes, long RunDirectoryBytes, long CheckpointDirectoryBytes);

public sealed record MachineSnapshot(
    int ProcessorCount,
    double TotalAvailableMemoryMb,
    long AvailableDiskBytes,
    double ProcessWorkingSetMb,
    long RunDirectoryBytes,
    long CheckpointDirectoryBytes)
{
    public static MachineSnapshot Capture(string runRoot, string checkpointRoot)
    {
        var driveRoot = Path.GetPathRoot(runRoot) ?? "C:\\";
        var drive = new DriveInfo(driveRoot);
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var totalAvailableMemory = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        return new MachineSnapshot(
            Environment.ProcessorCount,
            totalAvailableMemory / 1024.0 / 1024.0,
            drive.AvailableFreeSpace,
            process.WorkingSet64 / 1024.0 / 1024.0,
            SizeDirectory(runRoot),
            SizeDirectory(checkpointRoot));
    }

    private static long SizeDirectory(string path)
    {
        if (!Directory.Exists(path))
            return 0;
        return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length);
    }
}

public sealed record ComparisonMetrics(
    int BatchSize,
    double TotalElapsedMs,
    double PeakCpuPercent,
    double PeakWorkingSetMb,
    double TotalRamThresholdMb,
    long DiskBytesWritten,
    long DiskThresholdBytes,
    int AcceptedCount,
    int ResourceReviewCount,
    int LogicReviewCount,
    int FailedCount,
    string ResourceStatus);

public sealed record DetailedRunReport(
    string RunId,
    int BatchSize,
    int TotalRows,
    string GitCommit,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    ComparisonMetrics ResourceProfile,
    SubPhaseRunSummary[] SubPhaseTable,
    DomainStepSummary[] DomainChains,
    FlowTreePhaseSummary[] FlowTreeCoverage,
    LoraAudit LoraAudit,
    DiskProfile DiskProfile,
    RegressionSummary[] Regression,
    StageTimingSummary[] StageSummaries,
    RowTeachingSummary[] RowSummaries,
    BatchTeachingSummary[] BatchSummaries);
