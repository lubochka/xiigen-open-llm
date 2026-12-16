// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

public sealed record TranslationBatch029RunReport(
    string BatchId,
    string SourcePath,
    int SourceRows,
    int CorpusTrainingRows,
    int FilteredBatchTrainRows,
    int TrainRows,
    int HeldOutRows,
    int UnitExamplesTrained,
    int UnitExamplesHeldOut,
    double UnitAccuracyBefore,
    double UnitAccuracyAfter,
    double RuntimeExactAccuracy,
    double RuntimeProductAccuracy,
    double RuntimeBootstrapRate,
    bool MeetsAccuracyTargets,
    double? RewardMargin,
    bool RewardMarginAvailable,
    int RewardMarginEvidenceCount,
    string? RewardMarginSource,
    long CpuMs,
    long PeakRamMb,
    long ElapsedMs,
    string CheckpointRef,
    string ManifestRef,
    bool PassesGate,
    bool PassesPromotionGate,
    string GateNote,
    IReadOnlyList<TranslationHeldOutRowResult> HeldOutResults)
{
    // PostTrainingReads — reads performed AFTER training against the same machine at the
    // caller's request. The field deliberately sits outside the positional list: no existing call and
    // no existing report entry changes because of it, and without a request the list stays empty.
    public IReadOnlyList<TranslationPostTrainingReadResult> PostTrainingReads { get; init; } = [];

    // PostTrainingCheckpointRef — path to the file into which, on request, EXACTLY this
    // trained machine was saved through the normal file API. Empty when no save was requested. This is not
    // the same as CheckpointRef above: that one is a version marker, this one is a real file on disk.
    public string? PostTrainingCheckpointRef { get; init; }
}

public sealed record TranslationHeldOutRowResult(
    string PairId,
    string SourceText,
    string ExpectedTranslation,
    string ActualTranslation,
    bool ExactMatch,
    string ProductMarker,
    bool ProductMatch,
    bool BootstrapFallback);

// TranslationPostTrainingReadRequest — a request to read one named source AFTER
// training against the same trained machine. It is needed because the trained instance is created
// inside the handler and is never handed outside: there was no way to ask it about a lesson it knows, and
// the report's CheckpointRef string is a version marker, not a path to saved weights.
public sealed record TranslationPostTrainingReadRequest(
    // ReadId — the human name of this read; the same name goes into the request run name.
    string ReadId,
    // SourceText — the source string whose translation must be obtained after training.
    string SourceText,
    // ExpectedTranslation — the expected translation when the caller names it; not required.
    string? ExpectedTranslation = null);

// TranslationPostTrainingReadResult — the actual answer to one such request. There are deliberately
// no marker-based checks here: "This important file is already available" and its
// negation carry the same marker, so the verdict comes from the text itself and from exact match.
public sealed record TranslationPostTrainingReadResult(
    // ReadId — the name of the read by which the caller finds its row in the report.
    string ReadId,
    // SourceText — the source string exactly as it was read.
    string SourceText,
    // ExpectedTranslation — the caller's expectation, or empty when it named none.
    string? ExpectedTranslation,
    // ActualTranslation — the text the product actually returned, with no edits or substitutions.
    string ActualTranslation,
    // ExactMatch — a literal match with the expectation; without an expectation it is always false.
    bool ExactMatch,
    // BootstrapFallback — the sign that the product refused to translate and returned the bootstrap stub.
    bool BootstrapFallback,
    // AdapterId — the product's own report of which memory level produced this answer.
    string AdapterId,
    // SourceLanguage — the source language the product actually worked with.
    string SourceLanguage,
    // TargetLanguage — the target language the product actually worked with.
    string TargetLanguage,
    // TopicDomain — the request topic the product actually worked with.
    string TopicDomain);

public sealed record TranslationContaminationReport(
    string HeldOutId,
    string TrainId,
    double Similarity);

public static class TranslationBatch029Runner
{
    public static async Task<OperationResult<TranslationBatch029RunReport>> RunAsync(
        string sourcePath,
        int trainRows = 40,
        int heldOutRows = 10,
        string? additionalTrainingRoot = null,
        IReadOnlyList<TranslationTrainReadyPair>? supplementalTrainingPairs = null,
        string? supplementalTrainingPath = null,
        CancellationToken ct = default,
        // verifiedContrasts carries the human-verified contrast manifest, keyed by the candidate
        // identifier it is written for. It is the last parameter and optional, so every existing
        // positional call keeps working exactly as before and only a caller that actually has a
        // manually verified contrast opts into the exception.
        IReadOnlyDictionary<string, VerifiedTranslationContrast>? verifiedContrasts = null,
        // postTrainingReads names the sources that must be read AFTER training against the
        // same machine and through the same orchestrator path by which held-out rows are read. The parameter
        // comes last and is optional, so every existing call works as before, and
        // without a request no additional read is performed.
        IReadOnlyList<TranslationPostTrainingReadRequest>? postTrainingReads = null,
        // postTrainingCheckpointPath asks to save EXACTLY this trained machine into a file
        // through the normal SaveCheckpointAsync when acceptance needs a cold read. Also last and
        // optional: without a path no file is created.
        string? postTrainingCheckpointPath = null)
    {
        if (ct.IsCancellationRequested)
            return OperationResult<TranslationBatch029RunReport>.Fail("Batch-029 runner cancelled.", "CANCELLED");

        if (string.IsNullOrWhiteSpace(sourcePath))
            return OperationResult<TranslationBatch029RunReport>.Fail("Source path is required.", "SOURCE_PATH_REQUIRED");

        if (!File.Exists(sourcePath))
            return OperationResult<TranslationBatch029RunReport>.Fail($"Source file not found: {sourcePath}", "SOURCE_NOT_FOUND");

        var startMs = Environment.TickCount64;
        var jsonl = await File.ReadAllTextAsync(sourcePath, Encoding.UTF8, ct);
        var rows = TranslationStructuredBatchBuilder.ParseJsonl(jsonl);
        if (rows.Count < trainRows + heldOutRows)
            return OperationResult<TranslationBatch029RunReport>.Fail(
                $"Source file has {rows.Count} rows, but {trainRows + heldOutRows} are required.",
                "INSUFFICIENT_ROWS");

        var trainPairs = rows.Take(trainRows).ToArray();
        var heldOutPairs = rows.Skip(trainRows).Take(heldOutRows).ToArray();
        var splitContaminationError = BuildTrainHeldOutOverlapError(trainPairs, heldOutPairs);
        if (splitContaminationError is not null)
            return OperationResult<TranslationBatch029RunReport>.Fail(splitContaminationError, "TRAIN_HELDOUT_OVERLAP");

        var corpusPairs = await LoadAdditionalTrainingPairsAsync(additionalTrainingRoot, sourcePath, ct);
        var supplementalFilePairs = await LoadSupplementalTrainingPairsAsync(supplementalTrainingPath, ct);
        var supplementalPairs = (supplementalTrainingPairs ?? [])
            .Concat(supplementalFilePairs)
            .Where(IsUsableRuEnPair)
            .ToArray();

        // Filter new batch train pairs against corpus training history to remove near-duplicates.
        // Pairs with >= 70% token overlap to any already-trained a_side are skipped because
        // they provide no new learning signal and inflate memorisation accuracy.
        var historyASides = corpusPairs.Select(p => p.ASide).ToList();
        // The verified-contrast manifest is consulted only when the caller actually supplied one.
        // With a manifest the filter receives the whole history pairs instead of their source
        // sentences alone, because a manifest entry must be checked against the exact old lesson it
        // names. Without a manifest the old call and the old behaviour stand unchanged.
        var filteredBatchTrainPairs = historyASides.Count > 0
            ? (verifiedContrasts is { Count: > 0 }
                ? TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
                    trainPairs,
                    corpusPairs,
                    verifiedContrasts)
                : TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(trainPairs, historyASides))
            : (IReadOnlyList<TranslationTrainReadyPair>)trainPairs;

        var effectiveBatchTrainPairs = filteredBatchTrainPairs;
        if (corpusPairs.Count == 0 && supplementalPairs.Length == 0 && effectiveBatchTrainPairs.Count == 0)
            return OperationResult<TranslationBatch029RunReport>.Fail(
                "All candidate training rows overlap more than 70% with the training history. Provide a fresher batch before training.",
                "NO_UNIQUE_TRAIN_ROWS");

        var allTrainPairs = MergeTrainingPairs(
            corpusPairs.Concat(supplementalPairs).ToArray(),
            effectiveBatchTrainPairs);
        var allTrainContaminationError = BuildTrainHeldOutOverlapError(allTrainPairs, heldOutPairs);
        if (allTrainContaminationError is not null)
            return OperationResult<TranslationBatch029RunReport>.Fail(allTrainContaminationError, "TRAIN_HELDOUT_OVERLAP");

        var similarityContamination = FindSimilarityContamination(allTrainPairs, heldOutPairs, 0.70);
        if (similarityContamination.Count > 0)
            return OperationResult<TranslationBatch029RunReport>.Fail(
                BuildSimilarityContaminationError(similarityContamination),
                "TRAIN_HELDOUT_SIMILARITY_OVERLAP");

        // Build the split train batch from the uniqueness-filtered pairs.
        // Null guard: if all pairs were filtered and corpus is the only source, skip the split batch.
        var splitTrainBatch = effectiveBatchTrainPairs.Count > 0
            ? TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
                "ru-en-general-l1-b029-heldout-train-structural",
                effectiveBatchTrainPairs,
                heldOut: false,
                signatureMode: TranslationSignatureMode.Structural)
            : null;

        var corpusTrainBatch = corpusPairs.Count == 0
            ? null
            : TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
                "ru-en-general-l1-corpus-train-exact",
                corpusPairs,
                heldOut: false,
                signatureMode: TranslationSignatureMode.ExactPair);

        var supplementalTrainBatch = supplementalPairs.Length == 0
            ? null
            : TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
                "ru-en-general-l1-supplemental-repair-structural",
                supplementalPairs,
                heldOut: false,
                signatureMode: TranslationSignatureMode.Structural);

        var trainBatchExamples = new[]
            {
                corpusTrainBatch?.Examples ?? [],
                splitTrainBatch?.Examples ?? [],
                supplementalTrainBatch?.Examples ?? []
            }
            .SelectMany(examples => examples)
            .ToArray();

        var trainBatch = new TranslationLearningBatch(
            BatchId: "ru-en-general-l1-b029-heldout-train",
            DomainTag: TranslationMachine.DomainTag,
            Examples: trainBatchExamples,
            SourceIds: allTrainPairs
                .Select(row => string.IsNullOrWhiteSpace(row.Source) ? row.Id : row.Source)
                .Distinct(StringComparer.Ordinal)
                .ToArray());

        // Count of batch train pairs that passed the uniqueness filter (for transparency in the report).
        var filteredBatchTrainRowsCount = filteredBatchTrainPairs.Count;

        var heldOutBatch = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "ru-en-general-l1-b029-heldout-eval",
            heldOutPairs,
            heldOut: true,
            signatureMode: TranslationSignatureMode.Structural);

        var machine = new TranslationMachine();
        var trainResult = await machine.TrainStructuredBatchAsync(trainBatch, ct);
        if (!trainResult.IsSuccess)
            return OperationResult<TranslationBatch029RunReport>.Fail(trainResult.ErrorMessage, trainResult.ErrorCode);

        var orchestrator = await machine.GetOrchestratorAsync(ct);
        if (!orchestrator.IsSuccess)
            return OperationResult<TranslationBatch029RunReport>.Fail(orchestrator.ErrorMessage, orchestrator.ErrorCode);

        var markerAlternatives = BuildMarkerAlternatives(allTrainPairs);
        var heldOutResults = new List<TranslationHeldOutRowResult>(heldOutPairs.Length);
        foreach (var row in heldOutPairs)
        {
            var request = new LogicalOrchestratorRequest(
                RunId: $"batch029-heldout-{row.Id}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: row.ASide,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = "ru",
                    ["target_language"] = "en",
                    ["topic_domain"] = "general"
                });

            var runtime = await orchestrator.Value!.RunAsync(request, ct);
            var actual = runtime.IsSuccess ? runtime.Value!.FinalHumanResult : runtime.ErrorMessage;
            var expectedMarker = TranslationStructuredBatchBuilder.ExtractProductMarker(row.Chosen);
            var acceptableMarkers = GetAcceptableMarkers(row, expectedMarker, markerAlternatives);
            var bootstrapFallback = actual?.Contains(":BOOTSTRAP]", StringComparison.OrdinalIgnoreCase) == true;
            var productMatch = !bootstrapFallback && acceptableMarkers.Any(marker =>
                !string.IsNullOrWhiteSpace(marker) &&
                (actual ?? string.Empty).Contains(marker, StringComparison.OrdinalIgnoreCase));

            heldOutResults.Add(new TranslationHeldOutRowResult(
                PairId: row.Id,
                SourceText: row.ASide,
                ExpectedTranslation: row.Chosen,
                ActualTranslation: actual ?? string.Empty,
                ExactMatch: string.Equals(actual, row.Chosen, StringComparison.Ordinal),
                ProductMarker: expectedMarker,
                ProductMatch: productMatch,
                BootstrapFallback: bootstrapFallback));
        }

        var runtimeExactAccuracy = heldOutResults.Count == 0
            ? 0.0
            : heldOutResults.Count(row => row.ExactMatch) / (double)heldOutResults.Count;
        var runtimeProductAccuracy = heldOutResults.Count == 0
            ? 0.0
            : heldOutResults.Count(row => row.ProductMatch) / (double)heldOutResults.Count;
        var runtimeBootstrapRate = heldOutResults.Count == 0
            ? 0.0
            : heldOutResults.Count(row => row.BootstrapFallback) / (double)heldOutResults.Count;

        // Post-training reads go against THE SAME machine instance and through the same orchestrator
        // by which held-out rows were read: there is no other path to the trained memory here.
        // These reads add no lesson at all — they only ask.
        var postTrainingReadResults =
            new List<TranslationPostTrainingReadResult>(postTrainingReads?.Count ?? 0);
        foreach (var requestedRead in postTrainingReads ?? [])
        {
            // An empty request is a caller error, and it is named directly instead of being skipped silently.
            if (requestedRead is null || string.IsNullOrWhiteSpace(requestedRead.ReadId))
                return OperationResult<TranslationBatch029RunReport>.Fail(
                    "Post-training read requires a read id.", "POST_TRAINING_READ_ID_REQUIRED");
            if (string.IsNullOrWhiteSpace(requestedRead.SourceText))
                return OperationResult<TranslationBatch029RunReport>.Fail(
                    "Post-training read requires a source text.", "POST_TRAINING_READ_SOURCE_REQUIRED");

            // The request is assembled from the same three markers as a held-out row request:
            // source language, target language and topic. They must not be lost here — without a direction
            // the product will refuse, and without a topic the exact memory will answer from the wrong cell.
            var readRequest = new LogicalOrchestratorRequest(
                RunId: $"batch029-post-training-{requestedRead.ReadId}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: requestedRead.SourceText,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = "ru",
                    ["target_language"] = "en",
                    ["topic_domain"] = "general"
                });

            // The answer is taken as is: on refusal the report carries the refusal text, not an invention.
            var readRuntime = await orchestrator.Value!.RunAsync(readRequest, ct);
            var readActual = readRuntime.IsSuccess
                ? readRuntime.Value!.FinalHumanResult
                : readRuntime.ErrorMessage;
            // Flow metrics are available only for a successful read; otherwise there simply are none.
            var readMetrics = readRuntime.IsSuccess ? readRuntime.Value!.FlowResult.Metrics : null;

            postTrainingReadResults.Add(new TranslationPostTrainingReadResult(
                ReadId: requestedRead.ReadId,
                SourceText: requestedRead.SourceText,
                ExpectedTranslation: requestedRead.ExpectedTranslation,
                ActualTranslation: readActual ?? string.Empty,
                // An exact match is counted only when an expectation was named.
                ExactMatch: requestedRead.ExpectedTranslation is not null &&
                    string.Equals(readActual, requestedRead.ExpectedTranslation, StringComparison.Ordinal),
                BootstrapFallback: readActual?.Contains(":BOOTSTRAP]", StringComparison.OrdinalIgnoreCase) == true,
                AdapterId: ReadFlowMetric(readMetrics, "adapter_id"),
                SourceLanguage: ReadFlowMetric(readMetrics, "source_language"),
                TargetLanguage: ReadFlowMetric(readMetrics, "target_language"),
                TopicDomain: ReadFlowMetric(readMetrics, "topic_domain")));
        }

        // Saving exactly this trained machine through the normal file API happens only on request.
        // The existing report path stays in place: ExportAsync below still returns a version
        // marker, and it still must not be passed off as a file.
        string? postTrainingCheckpointRef = null;
        if (!string.IsNullOrWhiteSpace(postTrainingCheckpointPath))
        {
            var savedCheckpoint = await machine.SaveCheckpointAsync(postTrainingCheckpointPath, null, ct);
            // A failed write is named as a refusal instead of being skipped quietly: a file was what was asked for.
            if (!savedCheckpoint.IsSuccess)
                return OperationResult<TranslationBatch029RunReport>.Fail(
                    savedCheckpoint.ErrorMessage, savedCheckpoint.ErrorCode);
            postTrainingCheckpointRef = savedCheckpoint.Value!.CheckpointRef;
        }

        var export = await machine.ExportAsync(ct);
        if (!export.IsSuccess)
            return OperationResult<TranslationBatch029RunReport>.Fail(export.ErrorMessage, export.ErrorCode);

        var meetsAccuracyTargets =
            trainResult.Value!.AccuracyAfter >= trainResult.Value.AccuracyBefore + 0.02
            && runtimeProductAccuracy >= 0.95
            && runtimeBootstrapRate <= 0.15;

        var report = new TranslationBatch029RunReport(
            BatchId: "ru-en-general-l1-b029-heldout-run",
            SourcePath: sourcePath,
            SourceRows: rows.Count,
            CorpusTrainingRows: corpusPairs.Count,
            FilteredBatchTrainRows: filteredBatchTrainRowsCount,
            TrainRows: trainRows,
            HeldOutRows: heldOutRows,
            UnitExamplesTrained: trainBatch.Examples.Count,
            UnitExamplesHeldOut: heldOutBatch.Examples.Count,
            UnitAccuracyBefore: trainResult.Value.AccuracyBefore,
            UnitAccuracyAfter: trainResult.Value.AccuracyAfter,
            RuntimeExactAccuracy: runtimeExactAccuracy,
            RuntimeProductAccuracy: runtimeProductAccuracy,
            RuntimeBootstrapRate: runtimeBootstrapRate,
            MeetsAccuracyTargets: meetsAccuracyTargets,
            RewardMargin: null,
            RewardMarginAvailable: false,
            RewardMarginEvidenceCount: 0,
            RewardMarginSource: null,
            CpuMs: trainResult.Value.CpuMs,
            PeakRamMb: trainResult.Value.PeakRamMb,
            ElapsedMs: Environment.TickCount64 - startMs,
            CheckpointRef: export.Value!.CheckpointRef,
            ManifestRef: export.Value.ManifestRef,
            PassesGate: meetsAccuracyTargets,
            PassesPromotionGate: false,
            GateNote:
                "REWARD_MARGIN_UNAVAILABLE: preference comparison was not evaluated; " +
                $"accuracy_targets_met={meetsAccuracyTargets}; " +
                $"unit_accuracy_before={trainResult.Value.AccuracyBefore:F4}; " +
                $"unit_accuracy_after={trainResult.Value.AccuracyAfter:F4}; " +
                $"runtime_product_accuracy={runtimeProductAccuracy:F4}; " +
                $"runtime_bootstrap_rate={runtimeBootstrapRate:F4}",
            HeldOutResults: heldOutResults)
        {
            // Post-training reads and the path to the saved machine are added to the finished report,
            // so no existing field and no existing call changes.
            PostTrainingReads = postTrainingReadResults,
            PostTrainingCheckpointRef = postTrainingCheckpointRef
        };

        return OperationResult<TranslationBatch029RunReport>.Ok(report);
    }

    // ReadFlowMetric fetches one flow metric by name. A missing metric yields
    // an empty string: the report has no right to substitute a value the product never produced.
    private static string ReadFlowMetric(IReadOnlyDictionary<string, string>? metrics, string key)
        => metrics is not null && metrics.TryGetValue(key, out var value)
            ? value ?? string.Empty
            : string.Empty;

    private static async Task<IReadOnlyList<TranslationTrainReadyPair>> LoadAdditionalTrainingPairsAsync(
        string? additionalTrainingRoot,
        string heldOutSourcePath,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(additionalTrainingRoot) || !Directory.Exists(additionalTrainingRoot))
            return [];

        var heldOutFullPath = Path.GetFullPath(heldOutSourcePath);
        var rows = new List<TranslationTrainReadyPair>();
        foreach (var file in Directory.EnumerateFiles(additionalTrainingRoot, "training-pairs-train-ready.jsonl", SearchOption.AllDirectories))
        {
            var fullPath = Path.GetFullPath(file);
            if (string.Equals(fullPath, heldOutFullPath, StringComparison.OrdinalIgnoreCase))
                continue;

            if ((Path.GetDirectoryName(fullPath) ?? string.Empty).Contains("batch-029", StringComparison.OrdinalIgnoreCase))
                continue;

            var jsonl = await File.ReadAllTextAsync(fullPath, Encoding.UTF8, ct);
            foreach (var row in TranslationStructuredBatchBuilder.ParseJsonl(jsonl))
                if (IsUsableRuEnPair(row))
                    rows.Add(row);
        }

        return rows;
    }

    private static async Task<IReadOnlyList<TranslationTrainReadyPair>> LoadSupplementalTrainingPairsAsync(
        string? supplementalTrainingPath,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(supplementalTrainingPath))
            return [];

        if (!File.Exists(supplementalTrainingPath))
            return [];

        var jsonl = await File.ReadAllTextAsync(supplementalTrainingPath, Encoding.UTF8, ct);
        return TranslationStructuredBatchBuilder.ParseJsonl(jsonl)
            .Where(IsUsableRuEnPair)
            .ToArray();
    }

    private static IReadOnlyList<TranslationTrainReadyPair> MergeTrainingPairs(
        IReadOnlyList<TranslationTrainReadyPair> corpusPairs,
        IReadOnlyList<TranslationTrainReadyPair> batchTrainPairs)
    {
        var byId = new Dictionary<string, TranslationTrainReadyPair>(StringComparer.Ordinal);
        foreach (var row in corpusPairs.Concat(batchTrainPairs))
        {
            if (!IsUsableRuEnPair(row))
                continue;

            byId[row.Id] = row;
        }

        return byId.Values.ToArray();
    }

    private static bool IsUsableRuEnPair(TranslationTrainReadyPair row)
        => row is not null
           && string.Equals(row.Direction, "RU_EN", StringComparison.Ordinal)
           && string.Equals(row.ValidationOutcome, "train_ready", StringComparison.Ordinal)
           && row.ValidationErrors is not { Count: > 0 }
           && !string.IsNullOrWhiteSpace(row.Id)
           && !string.IsNullOrWhiteSpace(row.ASide)
           && !string.IsNullOrWhiteSpace(row.Chosen);

    private static string? BuildTrainHeldOutOverlapError(
        IReadOnlyList<TranslationTrainReadyPair> trainPairs,
        IReadOnlyList<TranslationTrainReadyPair> heldOutPairs)
    {
        var trainByInput = trainPairs
            .Where(IsUsableRuEnPair)
            .Select(row => (Key: NormalizeForOverlap(row.ASide), row.Id))
            .Where(row => !string.IsNullOrWhiteSpace(row.Key))
            .GroupBy(row => row.Key, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => string.Join(",", group.Select(row => row.Id).Distinct(StringComparer.Ordinal).Take(3)),
                StringComparer.Ordinal);

        var overlaps = heldOutPairs
            .Where(IsUsableRuEnPair)
            .Select(row => (
                row.Id,
                TrainIds: trainByInput.GetValueOrDefault(NormalizeForOverlap(row.ASide))))
            .Where(row => !string.IsNullOrWhiteSpace(row.TrainIds))
            .ToArray();

        if (overlaps.Length == 0)
            return null;

        var examples = string.Join("; ",
            overlaps.Take(5).Select(row => $"{row.Id} duplicates train row(s) {row.TrainIds}"));
        return $"Train/held-out contamination detected: {overlaps.Length} held-out input(s) are also present in training. {examples}. Use a non-overlapping 100+100 split before claiming TranslationDomain accuracy.";
    }

    private static string NormalizeForOverlap(string value)
        => string.Join(" ", (value ?? string.Empty)
                .Trim()
                .ToLowerInvariant()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static IReadOnlyList<TranslationContaminationReport> FindSimilarityContamination(
        IReadOnlyList<TranslationTrainReadyPair> trainPairs,
        IReadOnlyList<TranslationTrainReadyPair> heldOutPairs,
        double threshold)
    {
        var trainFingerprints = trainPairs
            .Where(IsUsableRuEnPair)
            .Select(row => (row.Id, Tokens: TokenizeForSimilarity(row.ASide)))
            .Where(row => row.Tokens.Count > 0)
            .ToArray();

        var overlaps = new List<TranslationContaminationReport>();
        foreach (var heldOut in heldOutPairs.Where(IsUsableRuEnPair))
        {
            var heldTokens = TokenizeForSimilarity(heldOut.ASide);
            if (heldTokens.Count == 0)
                continue;

            var closest = trainFingerprints
                .Select(train => new TranslationContaminationReport(
                    heldOut.Id,
                    train.Id,
                    Jaccard(heldTokens, train.Tokens)))
                .OrderByDescending(row => row.Similarity)
                .FirstOrDefault();

            if (closest is not null && closest.Similarity > threshold)
                overlaps.Add(closest);
        }

        return overlaps;
    }

    private static string BuildSimilarityContaminationError(
        IReadOnlyList<TranslationContaminationReport> contamination)
    {
        var examples = string.Join("; ",
            contamination.Take(5).Select(row =>
                $"{row.HeldOutId} is {row.Similarity:0.00} similar to train row {row.TrainId}"));
        return $"Train/held-out similarity contamination detected: {contamination.Count} held-out input(s) have more than 70% token overlap with training history. {examples}. Replace those held-out rows before claiming TranslationDomain accuracy.";
    }

    private static HashSet<string> TokenizeForSimilarity(string value)
        => (value ?? string.Empty)
            .ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(token => new string(token.Where(char.IsLetterOrDigit).ToArray()))
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToHashSet(StringComparer.Ordinal);

    private static double Jaccard(IReadOnlySet<string> left, IReadOnlySet<string> right)
    {
        if (left.Count == 0 && right.Count == 0)
            return 1.0;

        var intersection = left.Count(right.Contains);
        var union = left.Count + right.Count - intersection;
        return union == 0 ? 0.0 : intersection / (double)union;
    }

    private static Dictionary<string, HashSet<string>> BuildMarkerAlternatives(
        IReadOnlyList<TranslationTrainReadyPair> trainPairs)
    {
        var result = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in trainPairs)
        {
            var sourceMarker = ExtractSourceMarker(row.ASide);
            var targetMarker = TranslationStructuredBatchBuilder.ExtractProductMarker(row.Chosen);
            if (string.IsNullOrWhiteSpace(sourceMarker) || string.IsNullOrWhiteSpace(targetMarker))
                continue;

            if (!result.TryGetValue(sourceMarker, out var markers))
            {
                markers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                result[sourceMarker] = markers;
            }

            markers.Add(targetMarker);
        }

        return result;
    }

    private static IReadOnlyList<string> GetAcceptableMarkers(
        TranslationTrainReadyPair row,
        string expectedMarker,
        IReadOnlyDictionary<string, HashSet<string>> markerAlternatives)
    {
        var markers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(expectedMarker))
            markers.Add(expectedMarker);

        var sourceMarker = ExtractSourceMarker(row.ASide);
        if (!string.IsNullOrWhiteSpace(sourceMarker) &&
            markerAlternatives.TryGetValue(sourceMarker, out var alternatives))
            foreach (var marker in alternatives)
                markers.Add(marker);

        return markers.ToArray();
    }

    private static string ExtractSourceMarker(string sourceText)
    {
        var tokenizer = new TranslationSemanticTokenizer();
        var sequence = tokenizer.Tokenize(sourceText, "ru");
        var marker = sequence.Tokens.FirstOrDefault(token => token.Pos == TranslationPos.ADV)
            ?? sequence.Tokens.FirstOrDefault(token =>
                token.Pos is not TranslationPos.PREP
                    and not TranslationPos.PRON
                    and not TranslationPos.CODE_IDENTIFIER
                    and not TranslationPos.VERB &&
                token.Concept == SemanticConcept.UNKNOWN &&
                (sequence.RuleTags.Count == 0 || LooksLikeMannerMarker(token.Word) || LooksLikeMannerMarker(token.Lemma)));

        return NormalizeMarker(marker?.Lemma ?? marker?.Word ?? string.Empty);
    }

    private static string NormalizeMarker(string value)
        => string.Concat((value ?? string.Empty)
            .Trim()
            .Trim('\'', '"', '`', '.', ',', '!', '?', ';', ':', '«', '»', '“', '”', '(', ')', '[', ']')
            .ToLowerInvariant()
            .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$'));

    private static bool LooksLikeMannerMarker(string value)
    {
        var marker = NormalizeMarker(value);
        return marker.Length > 2 &&
            (marker.EndsWith("Ð¾", StringComparison.Ordinal) ||
             marker.EndsWith("Ð½Ð¾", StringComparison.Ordinal) ||
             marker.EndsWith("ÐºÐ¾", StringComparison.Ordinal) ||
             marker.EndsWith("Ð»Ð¾", StringComparison.Ordinal) ||
             marker.EndsWith("ÃÂ¾", StringComparison.Ordinal) ||
             marker.EndsWith("ÃÂ½ÃÂ¾", StringComparison.Ordinal) ||
             marker.EndsWith("ly", StringComparison.OrdinalIgnoreCase));
    }

    public static async Task WriteReportAsync(
        TranslationBatch029RunReport report,
        string reportPath,
        CancellationToken ct = default)
    {
        if (report is null)
            throw new ArgumentNullException(nameof(report));

        var directory = Path.GetDirectoryName(reportPath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(reportPath, json, Encoding.UTF8, ct);
    }
}
