// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

public sealed class OrchestrationPlanMachine : ILearningMachine<OrchestrationPlanDomain>
{
    public const string MachineId = "orchestration-plan-machine";
    public const string DomainTag = "ProjectWikiDomain.OrchestrationPlan";
    private const int CurrentCheckpointSchemaVersion = 3;
    private const double EvaluationAccuracyGateThreshold = 0.75;
    private const string BaselineUnverifiedRefSegment = "baseline_unverified";

    // Load refusal code: the saved gate declares a passed threshold that its own
    // numbers do not confirm. The code is public because by it the caller tells exactly this
    // reason from the other load refusals.
    public const string ImportedGateContradictsEvidenceErrorCode =
        "IMPORTED_EVALUATION_GATE_CONTRADICTS_EVIDENCE";

    private readonly PromptFlowGroundingModel _promptFlowGroundingModel = new();
    private readonly OrchestrationKnnStore _mode2Knn = new();
    private readonly OrchestrationKnnStore _humanExplanationKnn = new();
    private readonly TrainedRouteComposerUnit _routeComposer = new();
    private readonly HashSet<string> _trainedPairIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _mode1PromotedPairIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _mode2PromotedPairIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _mode3PromotedPairIds = new(StringComparer.Ordinal);
    private readonly List<LearningBatchResult> _trainingHistory = [];

    private string _currentVersion = "0.1.0";
    private double _trainingProgressScore;
    private OrchestrationPlanEvaluationGate? _lastEvaluationGate;

    public int TrainOrchestrationBatchCallCount { get; private set; }

    // Identity of this machine's source trained state for the decision handoff. It changes
    // together with the version, that is, after every accepted training set. The consumer compares
    // it with the one accepted in the composition, so a decision handoff from an untrained state or from
    // a state that has moved ahead does not reach the recipient.
    public string LearnedDomainSourceCheckpointId => $"{MachineId}/{_currentVersion}";

    public double TrainingProgressScore => _trainingProgressScore;

    public OrchestrationPlanEvaluationGate? LastEvaluationGate => _lastEvaluationGate;

    // The learned identifiers are handed out as a detached snapshot, not as the live internal set:
    // the recipient holds its own copy, so casting the handed-out object to a mutable
    // set changes only the copy and cannot mark a pair as learned or remove a former
    // mark in the machine itself. The contents and the regular removal of duplicates in training do not change.
    public IReadOnlyCollection<string> TrainedPairIds => SnapshotOf(_trainedPairIds);

    // The promotion marks of the first mode are handed out as the same detached snapshot and for the same
    // reason: the promotion rules stay inside the machine, a copy goes out.
    public IReadOnlyCollection<string> Mode1PromotedPairIds => SnapshotOf(_mode1PromotedPairIds);

    // The promotion marks of the second mode are handed out as a detached snapshot for the same reason.
    public IReadOnlyCollection<string> Mode2PromotedPairIds => SnapshotOf(_mode2PromotedPairIds);

    // The promotion marks of the third mode are handed out as a detached snapshot for the same reason.
    public IReadOnlyCollection<string> Mode3PromotedPairIds => SnapshotOf(_mode3PromotedPairIds);

    public int Mode1FlowGroundingKnnSize => _promptFlowGroundingModel.KnnSize;

    public int Mode1FlowGroundingWeightsSize => _promptFlowGroundingModel.WeightsSize;

    public int Mode2KnnStoreSize => _mode2Knn.Count;

    public int Mode2PatternMapSize => _mode2Knn.ExportPairs().Select(pair => pair.SourceBundleId).Distinct(StringComparer.Ordinal).Count();

    public int Mode3KnnStoreSize => _humanExplanationKnn.Count;

    public int Mode3HumanExplanationPatternMapSize => ExportPatternMap(_humanExplanationKnn).Count;

    public Task<OperationResult<OrchestrationGenerationResult>> GeneratePlanAsync(
        string prompt,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<OrchestrationGenerationResult>.Fail("Generation cancelled.", "CANCELLED"));

        var contract = HumanIntentBoundaryClassifier.Classify(prompt);
        var warnings = new List<string>();

        if (contract.Kind == IntentKind.SkillLoadSessionInit)
        {
            return Task.FromResult(OperationResult<OrchestrationGenerationResult>.Ok(new OrchestrationGenerationResult(
                "",
                GenerationRouteMode.Passthrough,
                BoundarySource.Classifier,
                false,
                contract.Kind,
                null,
                [])));
        }

        if (contract.RequiresApprovalGate)
            warnings.Add("PLAN_ONLY_PENDING_APPROVAL");

        if (contract.Kind == IntentKind.HumanOrchestrationExplanation)
        {
            var nearest = _humanExplanationKnn.FindNearest(prompt, PairMode.Mode3HumanExplanation);
            var text = _routeComposer.RenderHumanExplanation(nearest, contract, prompt);
            return Task.FromResult(OperationResult<OrchestrationGenerationResult>.Ok(new OrchestrationGenerationResult(
                text,
                GenerationRouteMode.Mode3HumanExplanation,
                BoundarySource.Classifier,
                true,
                contract.Kind,
                null,
                warnings)));
        }

        var grounding = _promptFlowGroundingModel.TryGround(prompt, contract);
        if (grounding is not null &&
            grounding.Confidence >= 0.75 &&
            AllowsLearnedGrounding(grounding, contract))
        {
            var learned = _promptFlowGroundingModel.FindLearnedPair(prompt, contract, grounding);
            if (learned is not null)
            {
                var text = _routeComposer.RenderLearnedFlowPlan(learned, grounding, contract, prompt);
                // Here, and only here, the grounding and the found pair are both already in hand. Therefore
                // the decision handoff is assembled in exactly this branch: from typed fields and
                // not by parsing the printed plan text. The scoring, the threshold and the route choice above do not
                // change: the result field is additive.
                var handoff = BuildLearnedDomainHandoff(grounding, learned);
                return Task.FromResult(OperationResult<OrchestrationGenerationResult>.Ok(new OrchestrationGenerationResult(
                    text,
                    GenerationRouteMode.LearnedFlowGrounding,
                    BoundarySource.Classifier,
                    true,
                    contract.Kind,
                    grounding,
                    warnings,
                    handoff)));
            }

            // An old snapshot without an acceptance order must not silently return the body of one of the groups.
            var ambiguousLegacy = _promptFlowGroundingModel.MissingActiveBodyReason(grounding.FlowRef);
            // The name is written into the result only when there are several target groups and no active revision.
            if (ambiguousLegacy is not null) // An empty reason means that this refusal is not about ambiguity.
                warnings.Add(ambiguousLegacy); // The caller sees ambiguity, not a proven body.
        }

        if (contract.AllowedFlowScope.Any())
            warnings.Add("learned_grounding_low_confidence_fallback_to_mode2");

        var nearestPlan = _mode2Knn.FindNearest(prompt, PairMode.Mode2Generalization);
        var planText = _routeComposer.RenderMode2Plan(nearestPlan, contract, prompt);
        return Task.FromResult(OperationResult<OrchestrationGenerationResult>.Ok(new OrchestrationGenerationResult(
            planText,
            GenerationRouteMode.Mode2Generalization,
            BoundarySource.Classifier,
            true,
            contract.Kind,
            null,
            warnings)));
    }

    public async Task<OperationResult<LearningBatchResult>> TrainBatchAsync(
        LearningBatch<OrchestrationPlanDomain> batch,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return OperationResult<LearningBatchResult>.Fail("Training cancelled.", "CANCELLED");
        if (batch is null)
            return OperationResult<LearningBatchResult>.Fail("Training batch is required.", "BATCH_REQUIRED");

        var pairs = new List<OrchestrationTrainingPair>();
        foreach (var item in batch.TrainingItems)
        {
            var pair = JsonSerializer.Deserialize<OrchestrationTrainingPair>(
                item.ChosenResponse,
                OrchestrationPlanJsonOptions.Standard);
            if (pair is not null)
                pairs.Add(pair);
        }

        var accuracyBefore = GetExportAccuracyFromGate();
        var result = await TrainOrchestrationBatchAsync(new OrchestrationTrainingBatch(batch.BatchId, pairs), ct);
        if (!result.IsSuccess)
            return OperationResult<LearningBatchResult>.Fail(result.ErrorMessage, result.ErrorCode);
        var accuracyAfter = GetExportAccuracyFromGate();

        var batchResult = new LearningBatchResult(
            batch.BatchId,
            result.Value!.RowsTrained,
            accuracyBefore,
            accuracyAfter,
            0.03,
            result.Value.CpuMs,
            result.Value.PeakRamMb,
            result.Value.ElapsedMs,
            ["prompt-flow-grounding-model", "trained-route-composer"]);
        return OperationResult<LearningBatchResult>.Ok(batchResult);
    }

    public Task<OperationResult<OrchestrationTrainingBatchResult>> TrainOrchestrationBatchAsync(
        OrchestrationTrainingBatch batch,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<OrchestrationTrainingBatchResult>.Fail("Training cancelled.", "CANCELLED"));
        if (batch is null)
            return Task.FromResult(OperationResult<OrchestrationTrainingBatchResult>.Fail("Training batch is required.", "BATCH_REQUIRED"));

        var start = Environment.TickCount64;
        TrainOrchestrationBatchCallCount++;
        var trained = new List<string>();
        var mode1 = 0;
        var mode2 = 0;
        var mode3 = 0;
        var accuracyBefore = GetExportAccuracyFromGate();

        foreach (var pair in batch.Pairs)
        {
            if (_trainedPairIds.Contains(pair.PairId))
                continue;

            if (pair.Mode == PairMode.Mode1LearnedFlowGrounding)
            {
                _promptFlowGroundingModel.Train(pair);
                _mode1PromotedPairIds.Add(pair.PairId);
                mode1++;
            }
            else if (pair.Mode == PairMode.Mode2Generalization)
            {
                _mode2Knn.Add(pair);
                _mode2PromotedPairIds.Add(pair.PairId);
                mode2++;
            }
            else if (pair.Mode == PairMode.Mode3HumanExplanation)
            {
                _humanExplanationKnn.Add(pair);
                _mode3PromotedPairIds.Add(pair.PairId);
                mode3++;
            }

            _trainedPairIds.Add(pair.PairId);
            trained.Add(pair.PairId);
        }

        if (trained.Count > 0)
        {
            _trainingProgressScore = Math.Min(1.0, _trainingProgressScore + 0.05 + trained.Count * 0.001);
            _lastEvaluationGate = null;
        }

        IncrementPatchVersion();

        var elapsed = Environment.TickCount64 - start;
        var accuracyAfter = GetExportAccuracyFromGate();
        var result = new OrchestrationTrainingBatchResult(
            batch.BatchId,
            trained.Count,
            mode1,
            mode2,
            mode3,
            trained,
            elapsed,
            GC.GetTotalMemory(forceFullCollection: false) / (1024 * 1024),
            elapsed);

        _trainingHistory.Add(new LearningBatchResult(
            batch.BatchId,
            trained.Count,
            accuracyBefore,
            accuracyAfter,
            0.03,
            result.CpuMs,
            result.PeakRamMb,
            result.ElapsedMs,
            ["prompt-flow-grounding-model", "trained-route-composer"]));

        return Task.FromResult(OperationResult<OrchestrationTrainingBatchResult>.Ok(result));
    }

    public async Task<OperationResult<LearningEvaluationResult>> EvaluateAsync(
        LearningEvaluationSet<OrchestrationPlanDomain> evalSet,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return OperationResult<LearningEvaluationResult>.Fail("Evaluation cancelled.", "CANCELLED");
        if (evalSet is null)
            return OperationResult<LearningEvaluationResult>.Fail("Evaluation set is required.", "EVAL_SET_REQUIRED");
        if (evalSet.EvaluationItems.Count == 0)
            return OperationResult<LearningEvaluationResult>.Fail("Evaluation set must contain rows.", "EVAL_SET_EMPTY");

        var correct = 0;
        foreach (var item in evalSet.EvaluationItems)
        {
            var generated = await GeneratePlanAsync(item.Prompt, ct);
            if (generated.IsSuccess &&
                generated.Value!.PlanText.Contains(item.ExpectedResponse, StringComparison.OrdinalIgnoreCase))
            {
                correct++;
            }
        }

        var accuracy = correct / (double)evalSet.EvaluationItems.Count;
        var passesGate = accuracy >= EvaluationAccuracyGateThreshold;
        var gateNote = passesGate
            ? $"orchestration gate passed: accuracy={accuracy:F4} >= {EvaluationAccuracyGateThreshold:F4}"
            : $"orchestration gate failed: accuracy={accuracy:F4} < {EvaluationAccuracyGateThreshold:F4}";
        _lastEvaluationGate = new OrchestrationPlanEvaluationGate(
            evalSet.EvaluationId,
            evalSet.EvaluationItems.Count,
            accuracy,
            passesGate,
            gateNote,
            DateTimeOffset.UtcNow,
            false);
        var result = new LearningEvaluationResult(
            evalSet.EvaluationId,
            evalSet.EvaluationItems.Count,
            accuracy,
            0.03,
            passesGate,
            gateNote);
        return OperationResult<LearningEvaluationResult>.Ok(result);
    }

    public Task<OperationResult<LearningMachineExport>> ExportAsync(CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<LearningMachineExport>.Fail("Export cancelled.", "CANCELLED"));

        var exportedAtUtc = DateTimeOffset.UtcNow;
        return Task.FromResult(OperationResult<LearningMachineExport>.Ok(new LearningMachineExport(
            MachineId,
            DomainTag,
            _currentVersion,
            BuildPortableCheckpointRef(),
            BuildPortableManifestRef(),
            GetExportAccuracyFromGate(),
            exportedAtUtc)));
    }

    public Task<OperationResult<bool>> ImportAsync(
        LearningMachineExport export,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<bool>.Fail("Import cancelled.", "CANCELLED"));
        if (export is null)
            return Task.FromResult(OperationResult<bool>.Fail("Export is required.", "EXPORT_REQUIRED"));
        if (!string.Equals(export.MachineId, MachineId, StringComparison.Ordinal))
            return Task.FromResult(OperationResult<bool>.Fail("Machine id mismatch.", "MACHINE_ID_MISMATCH"));

        // Road one: the transfer record. The gate is built and checked BEFORE the live state
        // is changed, so a refusal rolls nothing back: there is nothing to roll back.
        var acceptedGate = AcceptEvaluationGateEvidence(
            CreateImportedEvaluationGate(export),
            // On this road the provenance of the number has already been checked by the creator, so the passed status
            // is assigned by the numbers.
            mayGrantFromNumbers: true);
        // A refusal of the evidence is an ordinary result with a named reason; the state has not changed.
        //
        // An honest note: TODAY a refusal is unreachable on this road, because the creator above
        // builds a candidate without a declared passed status, and the validator refuses only a declared
        // and unconfirmed one. The branch is not left for show: there is one validator for both roads, and its
        // contract must be observed on each of them, otherwise the very first future edit of the creator will
        // silently bring back the former defect.
        if (!acceptedGate.IsSuccess)
            return Task.FromResult(acceptedGate.MapError<bool>());

        _currentVersion = export.Version;
        _trainingProgressScore = 0.0;
        // Exactly the gate accepted by the validator goes into the live state.
        _lastEvaluationGate = acceptedGate.Value;
        return Task.FromResult(OperationResult<bool>.Ok(true));
    }

    public Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<ILogicalOrchestrator>.Fail("GetOrchestrator cancelled.", "CANCELLED"));

        return Task.FromResult(OperationResult<ILogicalOrchestrator>.Ok(new OrchestrationPlanOrchestrator(this)));
    }

    public OrchestrationPlanMachineCheckpoint ExportCheckpoint(OrchestrationLoopCheckpoint? loop = null)
        => new(
            CurrentCheckpointSchemaVersion,
            MachineId,
            DomainTag,
            _currentVersion,
            DateTimeOffset.UtcNow,
            _promptFlowGroundingModel.ExportPairs(),
            _promptFlowGroundingModel.ExportWeights(),
            _mode2Knn.ExportPairs(),
            ExportPatternMap(_mode2Knn),
            _humanExplanationKnn.ExportPairs(),
            ExportPatternMap(_humanExplanationKnn),
            _trainedPairIds.Order(StringComparer.Ordinal).ToArray(),
            _mode1PromotedPairIds.Order(StringComparer.Ordinal).ToArray(),
            _mode2PromotedPairIds.Order(StringComparer.Ordinal).ToArray(),
            _mode3PromotedPairIds.Order(StringComparer.Ordinal).ToArray(),
            loop,
            _trainingProgressScore,
            _lastEvaluationGate);

    public OperationResult<bool> ImportCheckpoint(OrchestrationPlanMachineCheckpoint checkpoint)
    {
        if (checkpoint is null)
            return OperationResult<bool>.Fail("Checkpoint is required.", "CHECKPOINT_REQUIRED");
        if (checkpoint.SchemaVersion is not 2 and not CurrentCheckpointSchemaVersion)
            return OperationResult<bool>.Fail("Checkpoint schema is unsupported.", "CHECKPOINT_SCHEMA_UNSUPPORTED");
        if (!string.Equals(checkpoint.MachineId, MachineId, StringComparison.Ordinal))
            return OperationResult<bool>.Fail("Machine id mismatch.", "MACHINE_ID_MISMATCH");

        // Road two: the checkpoint. The gate evidence is checked BEFORE any
        // change of the live state, so a refusal leaves the former state and answers, and
        // no new references to the evaluation appear.
        //
        // Previously the saved gate was copied here whole, with only the flag of declared semantic
        // quality reset, and so the declared passed status became authority.
        var acceptedGate = AcceptEvaluationGateEvidence(
            checkpoint.LastEvaluationGate,
            // On this road the flag can only forbid: it does not assign the passed status by the numbers.
            mayGrantFromNumbers: false);
        // A contradictory checkpoint is rejected with an exact reason before the state is changed.
        if (!acceptedGate.IsSuccess)
            return acceptedGate.MapError<bool>();

        _currentVersion = checkpoint.Version;
        _trainingProgressScore = checkpoint.TrainingProgressScore;
        // Exactly the gate accepted by the validator goes into the live state.
        _lastEvaluationGate = acceptedGate.Value;
        _promptFlowGroundingModel.ImportState(checkpoint.FlowGroundingKnn, checkpoint.FlowGroundingWeights);
        _mode2Knn.ImportPairs(checkpoint.KnnStore);
        _humanExplanationKnn.ImportPairs(checkpoint.HumanExplanationKnn);
        Replace(_trainedPairIds, checkpoint.TrainedPairIds);
        Replace(_mode1PromotedPairIds, checkpoint.Mode1PromotedPairIds);
        Replace(_mode2PromotedPairIds, checkpoint.Mode2PromotedPairIds);
        Replace(_mode3PromotedPairIds, checkpoint.Mode3PromotedPairIds);
        return OperationResult<bool>.Ok(true);
    }

    public async Task<OperationResult<LearningMachineExport>> SaveCheckpointAsync(
        string checkpointPath,
        OrchestrationLoopCheckpoint? loop = null,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return OperationResult<LearningMachineExport>.Fail("Save cancelled.", "CANCELLED");
        if (string.IsNullOrWhiteSpace(checkpointPath))
            return OperationResult<LearningMachineExport>.Fail("Checkpoint path is required.", "CHECKPOINT_PATH_REQUIRED");

        try
        {
            var directory = Path.GetDirectoryName(checkpointPath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(ExportCheckpoint(loop), OrchestrationPlanJsonOptions.Standard);
            var tmp = checkpointPath + ".tmp";
            await File.WriteAllTextAsync(tmp, json, System.Text.Encoding.UTF8, ct);
            File.Move(tmp, checkpointPath, overwrite: true);
        }
        catch (Exception ex)
        {
            return OperationResult<LearningMachineExport>.Fail(ex.Message, "CHECKPOINT_WRITE_FAILED");
        }

        var checkpointFullPath = Path.GetFullPath(checkpointPath);
        return OperationResult<LearningMachineExport>.Ok(new LearningMachineExport(
            MachineId,
            DomainTag,
            _currentVersion,
            checkpointFullPath,
            BuildSavedManifestRef(checkpointFullPath),
            GetExportAccuracyFromGate(),
            DateTimeOffset.UtcNow));
    }

    public static async Task<OperationResult<OrchestrationPlanMachineLoadResult>> LoadCheckpointAsync(
        string checkpointPath,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return OperationResult<OrchestrationPlanMachineLoadResult>.Fail("Load cancelled.", "CANCELLED");
        if (!File.Exists(checkpointPath))
            return OperationResult<OrchestrationPlanMachineLoadResult>.Fail("Checkpoint not found.", "CHECKPOINT_NOT_FOUND");

        try
        {
            var json = await File.ReadAllTextAsync(checkpointPath, System.Text.Encoding.UTF8, ct);
            var checkpoint = JsonSerializer.Deserialize<OrchestrationPlanMachineCheckpoint>(
                json,
                OrchestrationPlanJsonOptions.Standard);
            if (checkpoint is null)
                return OperationResult<OrchestrationPlanMachineLoadResult>.Fail("Checkpoint deserialized null.", "CHECKPOINT_DESERIALIZE_FAILED");

            var machine = new OrchestrationPlanMachine();
            var import = machine.ImportCheckpoint(checkpoint);
            if (!import.IsSuccess)
                return OperationResult<OrchestrationPlanMachineLoadResult>.Fail(import.ErrorMessage, import.ErrorCode);

            return OperationResult<OrchestrationPlanMachineLoadResult>.Ok(new OrchestrationPlanMachineLoadResult(
                machine,
                checkpoint.OrchestrationLoop));
        }
        catch (Exception ex)
        {
            return OperationResult<OrchestrationPlanMachineLoadResult>.Fail(ex.Message, "CHECKPOINT_READ_FAILED");
        }
    }

    // Assembly of the typed decision handoff. All values are taken from the typed fields
    // of the grounding and the found pair; the printed plan text is not read here even once.
    //
    // The two target fields DELIBERATELY stay unresolved. Choosing the handler is the right of the server-side
    // catalog; if the plan domain filled them in itself, it would become the authority over the topic, and
    // the consumer's comparison would turn into a comparison of a value with itself.
    private LearnedDomainHandoff BuildLearnedDomainHandoff(
        FlowGroundingResult grounding,
        OrchestrationTrainingPair learned)
    {
        // The three route references are carried over verbatim: the grounding, the pair itself and its positive
        // target. A null pair reference is replaced by an empty string so that the comparison compares strings.
        var pairFlowRef = learned.FlowRef ?? string.Empty;

        // All three references must name one and the same route. Any mismatch means that
        // the decision was assembled from different places, and then the decision kind is "the memory did not decide".
        var referencesAgree =
            string.Equals(grounding.FlowRef, pairFlowRef, StringComparison.Ordinal) &&
            string.Equals(pairFlowRef, learned.Chosen.FlowRef, StringComparison.Ordinal);

        // The decision kind is derived from the actual agreement of the references, not assigned in advance.
        var decision = new LearnedDomainDecisionStatus(
            referencesAgree ? LearnedDomainDecisionKind.LearnedRouteSelected : LearnedDomainDecisionKind.NotLearned,
            grounding.FlowRef,
            pairFlowRef,
            learned.Chosen.FlowRef);

        // The assembled decision handoff: the run trace, the identity of the source state, the pair,
        // the learned route reference, the unresolved target and the decision status.
        return new LearnedDomainHandoff(
            $"learned-domain-{Guid.NewGuid():N}",
            LearnedDomainSourceCheckpointId,
            learned.PairId,
            grounding.FlowRef,
            LearnedDomainHandoff.UnresolvedServerOwnedTarget,
            LearnedDomainHandoff.UnresolvedServerOwnedTarget,
            decision);
    }

    private static bool AllowsLearnedGrounding(FlowGroundingResult grounding, HumanIntentContract contract)
    {
        if (contract.Kind is IntentKind.DocumentationMigration or IntentKind.PhaseContinuation or IntentKind.ArchitectureReview or IntentKind.TestingPlan)
            return false;
        if (contract.ForbiddenFlowScope.Contains(grounding.FlowRef, StringComparer.Ordinal))
            return false;
        if (contract.AllowedFlowScope.Count > 0 && !contract.AllowedFlowScope.Contains(grounding.FlowRef, StringComparer.Ordinal))
            return false;
        return true;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ExportPatternMap(OrchestrationKnnStore store)
        => store.ExportPairs()
            .GroupBy(pair => pair.SourceBundleId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group.Select(pair => pair.PairId).Order(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

    private static void Replace(HashSet<string> target, IReadOnlyList<string> source)
    {
        target.Clear();
        foreach (var item in source)
            target.Add(item);
    }

    // A detached snapshot of the identifier set to hand out. The comparer is taken from the internal
    // set itself, so the ordinal comparison StringComparer.Ordinal and the lookup speed
    // over the set are preserved, while a change of the handed-out copy no longer reaches the machine.
    private static IReadOnlyCollection<string> SnapshotOf(HashSet<string> ownedIds)
        => new HashSet<string>(ownedIds, ownedIds.Comparer);

    private void IncrementPatchVersion()
    {
        var parts = _currentVersion.Split('.');
        if (parts.Length == 3 && int.TryParse(parts[2], out var patch))
            _currentVersion = $"{parts[0]}.{parts[1]}.{patch + 1}";
    }

    private double GetExportAccuracyFromGate()
        => _lastEvaluationGate is { PassesGate: true } gate
            ? gate.Accuracy
            : 0.0;

    private string BuildPortableCheckpointRef()
    {
        var gate = GetLastPassedEvaluationGate();
        if (gate is null)
            return $"{MachineId}/{_currentVersion}/{BaselineUnverifiedRefSegment}/checkpoint";

        return $"{MachineId}/{_currentVersion}/eval/{SanitizeRefSegment(gate.EvaluationId)}/checkpoint";
    }

    private string BuildPortableManifestRef()
    {
        var gate = GetLastPassedEvaluationGate();
        if (gate is null)
            return $"{MachineId}/{_currentVersion}/{BaselineUnverifiedRefSegment}/manifest.json";

        return $"{MachineId}/{_currentVersion}/eval/{SanitizeRefSegment(gate.EvaluationId)}/manifest.json";
    }

    private string BuildSavedManifestRef(string checkpointFullPath)
    {
        var gate = GetLastPassedEvaluationGate();
        if (gate is null)
            return $"{checkpointFullPath}#{BaselineUnverifiedRefSegment}";

        return $"{checkpointFullPath}#eval/{SanitizeRefSegment(gate.EvaluationId)}";
    }

    private OrchestrationPlanEvaluationGate? GetLastPassedEvaluationGate()
        => _lastEvaluationGate is { PassesGate: true } gate
            ? gate
            : null;

    // AcceptEvaluationGateEvidence: ONE validator of the gate evidence for both load roads:
    // the transfer record (`ImportAsync`) and the checkpoint (`ImportCheckpoint`).
    //
    // What was wrong, in human terms. The checkpoint road copied the saved
    // gate whole, resetting only the flag of declared semantic quality. Therefore
    // a checkpoint with the flag "threshold passed" and an accuracy of one tenth became live
    // state, and the readers below look at exactly this flag: by it the references to
    // the checkpoint and to the model manifest are signed as verified by evaluation, and by it the export
    // accuracy is given out. That is, the saved flag WAS authority.
    //
    // What it became. The gate's numbers are checked in one and the same way on both roads: the accuracy
    // must be a measured number, lie in its range from zero to one and be not lower
    // than the effective threshold. A declared passed status that its own numbers do not confirm is
    // a named refusal, not live state.
    //
    // Why the roads have a different right to ASSIGN the passed status. On the transfer record road
    // the provenance of the number has already been checked by the creator below (measured, positive, references
    // not from an unverified base, an evaluation identity present), so the passed status is assigned by
    // the numbers. On the checkpoint road the numbers come from a file together with the flag, and the flag can
    // only FORBID: by itself it does not give the passed status, and a declared one must be confirmed.
    private static OperationResult<OrchestrationPlanEvaluationGate?> AcceptEvaluationGateEvidence(
        OrchestrationPlanEvaluationGate? gate,
        bool mayGrantFromNumbers)
    {
        // There is no gate at all: this is an ordinary unverified state, not an error.
        if (gate is null)
            return OperationResult<OrchestrationPlanEvaluationGate?>.Ok(null);

        // The accuracy must be a real measured number: "not a number" is false in any comparison,
        // and infinity is greater than any threshold.
        var accuracyIsMeasured = ProjectWikiMeasuredNumberRule.IsMeasured(gate.Accuracy);
        // The range of accuracy is checked separately from general finiteness: a share of correct answers outside
        // the interval from zero to one is not a low result but an unusable number.
        var accuracyIsInRange = accuracyIsMeasured && gate.Accuracy is >= 0.0 and <= 1.0;
        // And only then the same effective threshold as in the local evaluation.
        var accuracyMeetsThreshold = accuracyIsInRange && gate.Accuracy >= EvaluationAccuracyGateThreshold;

        // A declared passed status without confirmation by the numbers is rejected with an exact reason.
        if (gate.PassesGate && !accuracyMeetsThreshold)
        {
            // The reason names exactly WHAT did not agree, not only a general code.
            var cause = !accuracyIsMeasured
                ? "accuracy is not a measured number"
                : !accuracyIsInRange
                    ? "accuracy is outside the zero-to-one range"
                    : $"accuracy {gate.Accuracy:F4} is below the active threshold {EvaluationAccuracyGateThreshold:F4}";
            return OperationResult<OrchestrationPlanEvaluationGate?>.Fail(
                $"Сохранённый заслон оценки '{gate.EvaluationId}' заявляет пройденный порог, но его " +
                $"собственные числа это не подтверждают: {cause}. Живое состояние не менялось.",
                ImportedGateContradictsEvidenceErrorCode);
        }

        // The passed status is assigned only where the road permits it, and only by the numbers.
        // A declaration of semantic quality is not carried over at load on either road.
        return OperationResult<OrchestrationPlanEvaluationGate?>.Ok(gate with
        {
            PassesGate = mayGrantFromNumbers ? accuracyMeetsThreshold : gate.PassesGate && accuracyMeetsThreshold,
            SemanticQualityClaimed = false
        });
    }

    private static OrchestrationPlanEvaluationGate? CreateImportedEvaluationGate(LearningMachineExport export)
    {
        // The refusal for the reason "the number was not measured" stands BEFORE the comparison with the threshold.
        // The accuracy comes from someone else's transfer record together with the loaded
        // checkpoint and undergoes no check on the way, although its
        // own contract directly requires a real measured value.
        // The single comparison "not greater than zero" is powerless here: "not a number" is false in
        // any comparison, and plus infinity is greater than any threshold, so
        // an unmeasured accuracy became a PASSED training threshold and
        // then signed both the checkpoint reference and the model
        // manifest reference as verified by evaluation. The honest boundary: nobody has observed
        // a not-a-number accuracy on import; this is a protection against a reachable
        // input, not a description of a breakage that happened. The null reference without a reason
        // is kept as it was: the caller is left without an accepted threshold,
        // that is, in the same state as with a threshold that was not passed.
        if (!ProjectWikiMeasuredNumberRule.IsMeasured(export.AccuracyAtExport))
            return null;
        // The former comparison with the former threshold; neither the value nor the strictness
        // changed. A person can tell the two refusals apart by place: above, "there is no
        // accuracy"; here, "the accuracy is not positive".
        if (export.AccuracyAtExport <= 0.0)
            return null;
        if (ContainsBaselineUnverifiedRef(export.CheckpointRef) || ContainsBaselineUnverifiedRef(export.ManifestRef))
            return null;
        if (!TryExtractEvaluationId(export.ManifestRef, out var evaluationId) &&
            !TryExtractEvaluationId(export.CheckpointRef, out evaluationId))
        {
            return null;
        }

        // The passed status is NOT assigned here: the creator builds only a candidate, and the decision about
        // the passed status is made by the common evidence validator above, by the effective threshold.
        // Previously "true" stood here for any positive accuracy, so an honest
        // accuracy of one tenth became a PASSED training threshold.
        return new OrchestrationPlanEvaluationGate(
            evaluationId,
            0,
            export.AccuracyAtExport,
            false,
            $"imported export gate: accuracy={export.AccuracyAtExport:F4}",
            export.ExportedAtUtc,
            false);
    }

    private static bool ContainsBaselineUnverifiedRef(string reference)
        => reference.Contains(BaselineUnverifiedRefSegment, StringComparison.OrdinalIgnoreCase);

    private static bool TryExtractEvaluationId(string reference, out string evaluationId)
    {
        evaluationId = string.Empty;
        var marker = reference.Contains("#eval/", StringComparison.Ordinal)
            ? "#eval/"
            : "/eval/";
        var markerIndex = reference.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex < 0)
            return false;

        var start = markerIndex + marker.Length;
        var end = reference.IndexOfAny(new[] { '/', '#', '?' }, start);
        if (end < 0)
            end = reference.Length;

        evaluationId = reference[start..end];
        return !string.IsNullOrWhiteSpace(evaluationId);
    }

    private static string SanitizeRefSegment(string value)
    {
        var chars = value.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.'
            ? ch
            : '-').ToArray();
        var sanitized = new string(chars).Trim('-');
        return string.IsNullOrWhiteSpace(sanitized)
            ? "evaluation"
            : sanitized;
    }
}
