# Trainable Architecture Audit v3 (human-readable audit of the trainable architecture)

This audit is written for Luba as for a human architect. Machine labels are left only as search anchors.

## 1. Short conclusion

After the repair backlog from v2 things became noticeably better: the former blocking places no longer look like open runtime-shortcut errors. Request routing now requires a held-out gate and a margin, the export accuracy in `OrchestrationPlanMachine` is no longer taken from training progress, `PromptFlowGroundingModel` computes the runtime confidence only from input-side evidence, `TrainableRoutingFlow` returns a knowledge-edge at weak confidence, `RoutingProfileTrainer` requires an explicit metadata registry, `SourcePath` in the sub-phase routers became provenance/warning-only, and an unknown fallback id no longer turns into `entries[0]`.

What stays weak: in `PromptToTaskMachine` and `OrchestrationReasoningMachine` there are honestly marked pattern-match baselines (`SelectBestPattern`, `ChooseBestPattern`, `CountMatchingSignals`). They do not claim semantic quality, but these are not yet full trainable semantic models. In `SkillSelectionMachine` there is a lot of typed dictionary/KNN state inside the semantic-unit slices; now this is permissible only because `SemanticQualityClaimed=false`, there is a guard against candidate-order authority, and the flow explicitly says that full semantic quality has not been launched.

What is not claimed: this v3 audit does not claim product readiness, full model readiness, host runtime readiness, semantic quality, completed training, marketplace readiness or the sufficiency of the whole trainable architecture. It speaks only about the current state of the code in the checked area after the v2 repair backlog.

Final bounded verdict: v3 found no new blocking or high problems (BLOCKING/HIGH) in the checked area. Residual future risks were found: two MEDIUM, one LOW and several permissible zones of risk (OK-risk) that stay permissible only with honest non-claim labels.

## 2. A simple UML map for draw.io

```plantuml
@startuml
left to right direction

class UserPrompt
class XiigenExtensionApiService
class PromptToTaskMachine
class OrchestrationReasoningMachine
class SkillSelectionMachine
class ProjectWikiRequestRoutingUnit
class OrchestrationPlanMachine
class PromptFlowGroundingModel
class TrainableRoutingFlow
class RoutingProfileTrainer
class SubPhaseRouterUnit
class MultiSubPhaseRouterUnit
class AuditVerdict

note right of PromptToTaskMachine
NOW: loaded-state pattern match.
SemanticQualityClaimed=false.
A risk only if this is called a trained semantic model.
end note

note right of OrchestrationReasoningMachine
NOW: learned guide pattern match plus continue-training merge scaffold.
ContinueTrainingRunClaimed=false.
end note

note right of SkillSelectionMachine
NOW: 11 typed baseline slices plus candidate-order guard.
Full semantic quality is not claimed.
end note

note bottom of ProjectWikiRequestRoutingUnit
v2 repair kept: eval gate, top-two margin, low-confidence second pass.
end note

note bottom of SubPhaseRouterUnit
v2 repair kept: SourcePath only provenance/warning.
end note

UserPrompt --> XiigenExtensionApiService : extension request
XiigenExtensionApiService --> PromptToTaskMachine : prompt-to-task request
XiigenExtensionApiService --> OrchestrationReasoningMachine : structured task
XiigenExtensionApiService --> SkillSelectionMachine : skill request
UserPrompt --> ProjectWikiRequestRoutingUnit : wiki route request
OrchestrationPlanMachine --> PromptFlowGroundingModel : flow grounding memory
TrainableRoutingFlow --> RoutingProfileTrainer : scoring profile
SubPhaseRouterUnit --> MultiSubPhaseRouterUnit : fallback or multi-route evidence
PromptToTaskMachine --> AuditVerdict : scaffold and residual risk
OrchestrationReasoningMachine --> AuditVerdict : scaffold and residual risk
SkillSelectionMachine --> AuditVerdict : permissible risk with a lifecycle boundary
ProjectWikiRequestRoutingUnit --> AuditVerdict : slice v2 stays done
PromptFlowGroundingModel --> AuditVerdict : slice v2 stays done
TrainableRoutingFlow --> AuditVerdict : slice v2 stays done
RoutingProfileTrainer --> AuditVerdict : slice v2 stays done
SubPhaseRouterUnit --> AuditVerdict : slice v2 stays done
MultiSubPhaseRouterUnit --> AuditVerdict : slice v2 stays done
@enduml
```

Simulations by connection:

| Connection | Example input | Expected outcome |
|---|---|---|
| `UserPrompt -> XiigenExtensionApiService` | prompt="разбей задачу и выбери skills" (break the task down and choose skills), no live host proof | The API response carries `RuntimeExtensionClaimed=false`; host runtime is not claimed. |
| `XiigenExtensionApiService -> PromptToTaskMachine` | prompt without a loaded checkpoint | `PromptToTaskMachine` returns `not_trained_no_loaded_state`, not semantic task inference. |
| `XiigenExtensionApiService -> OrchestrationReasoningMachine` | structured task, guide state not loaded | `OrchestrationReasoningMachine` returns `not_trained_no_learned_guide_state`. |
| `XiigenExtensionApiService -> SkillSelectionMachine` | there is a typed baseline checkpoint | the skill decision can be baseline-backed, the warning says that semantic quality is not claimed. |
| `UserPrompt -> ProjectWikiRequestRoutingUnit` | the scores are close, eval gate missing | request routing returns `NeedsSecondPass`, not a confident route. |
| `OrchestrationPlanMachine -> PromptFlowGroundingModel` | prompt with allowed scope, the target title contains the label | the runtime score takes weights only from input and allowed-scope; the target label stays only as evidence-only. |
| `TrainableRoutingFlow -> RoutingProfileTrainer` | top candidate confidence 0.21, gap 0.01 | `RoutingDecision.KnowledgeEdge=true`, `ChosenUnitId=null`. |
| `SubPhaseRouterUnit -> MultiSubPhaseRouterUnit` | the single fallback id is absent from the topology | the multi-router returns `FALLBACK_SUBPHASE_ID_NOT_REGISTERED`, not the first entry. |
| `PromptToTaskMachine -> AuditVerdict` | the loaded pattern matched on two string signals | conclusion: residual medium risk; permissible only with `SemanticQualityClaimed=false`. |
| `OrchestrationReasoningMachine -> AuditVerdict` | the guide matched on the tokens constraint/deliverable | conclusion: residual medium risk; this is not trained semantic readiness. |
| `SkillSelectionMachine -> AuditVerdict` | 11 typed slices are loaded, the check of candidate order is active | conclusion: permissible risk; lifecycle/eval stay future work, there is no new blocker. |

## 3. Map of the algorithms without code

1. `ProjectWikiRequestRoutingTrainableModel.Decide`: the request text turns into token weights, the scores are compared by label, then the code checks the held-out evaluation evidence, the top-two margin and the minimum confidence. If the gate or the margin is weak, the method returns a second-pass status instead of a route. This is how PWR-01 is preserved.

2. `OrchestrationPlanMachine.ExportAsync` and import helpers: the export accuracy is taken from `GetExportAccuracyFromGate`, and the import refuses to count `baseline_unverified` refs as a passed gate. Training progress may exist, but it is no longer the export accuracy. This is how OPM-01 is preserved.

3. `PromptFlowGroundingModel.TryGround`: the prompt and the allowed scope together form the tokens of the request. The runtime score uses `InputFeatureWeights` and `AllowedScopeFeatures`; label/title features are saved only for explanation/checkpoint inspection. This is how PFG-01 is preserved, with a restriction: KNN stays a model component and not an independent proof of semantic quality.

4. `TrainableRoutingFlow.RunAsync`: the scorer gives ranked candidates; the flow computes the score gap and the confidence. If any indicator is below the threshold, the method returns a knowledge-edge and saves the ranked list of candidates. This is how TRF-01 is preserved.

5. `RoutingProfileTrainer.Train`: examples create keyword profiles, but role/domain/confidence floor/source ref must come from `RoutingUnitMetadataRegistry.Require`. Unknown unit ids end with an error. This is how RPT-01 is preserved.

6. `SubPhaseRouterUnit.ExecuteAsync` and `MultiSubPhaseRouterUnit.ExecuteAsync`: both build the scoring text without `SourcePath`, then add `source_path_used_for_scoring=false` and keep the source path only as provenance. The multi-router also rejects unknown fallback ids. This is how SPR-01 and MSP-01 are preserved.

7. `SkillSelectionMachine.Decide`: the decision goes through eleven typed slices in a fixed order and performs export/import checkpoints with `SemanticQualityClaimed=false`. Dictionary/KNN structures exist inside the slice state, but the current code treats them as baseline/training-state internals and rejects semantic-quality claims.

8. `PromptToTaskMachine.Translate`: if the learned state is not loaded, the method returns not-ready. If there is a state, it selects the best pattern by matching normalized request signals with learned pattern signals. This is scaffold behavior and not a proven semantic inference.

9. `OrchestrationReasoningMachine.Plan`: if the learned guide state is not loaded, the method returns not-trained. If there is a state, it selects a learned guide pattern through required-signal satisfaction and count matching. Continue-training now merges pattern descriptors and explicitly leaves `ContinueTrainingRunClaimed=false`, `CheckpointRewritten=false`, `SemanticQualityClaimed=false`, `HostRuntimeClaimed=false`.

10. `XiigenExtensionApiService`: aggregates the outputs of PromptToTask, OrchestrationReasoning and SkillSelection and warns that this is only the core boundary without a host runtime claim.

## 4. Check of the references to lines

All quotes and line ranges in this report were compared with the current files in the working tree on branch `codex/chat-gpt-5.5`, HEAD `786bdaab`, before the repair of this parent-review. The check was made not on the old v2 text but on the current files: `ProjectWikiRequestRoutingTrainableModel.cs`, `OrchestrationPlanMachine.cs`, `PromptFlowGroundingModel.cs`, `TrainableRoutingFlow.cs`, `RoutingProfileTrainer.cs`, `SubPhaseRouterUnit.cs`, `MultiSubPhaseRouterUnit.cs`, `SkillSelectionMachine.cs`, `SkillSelectionLogicalHierarchy.cs`, `PromptToTaskMachine.cs`, `OrchestrationReasoningMachine.cs` and `XiigenExtensionApiService.cs`.

## 5. Findings of the audit

### F-01 - Permissible risk: the v2 blocker in ProjectWiki request routing stays repaired

Severity: permissible risk (OK-risk).

`42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:181-190`

```csharp
if (requireEvaluationGate && !HasPassedEvaluationGate(_gateEvidence))
    return BuildLowConfidenceDecision(... NeedsSecondPass ...);
var confidence = CalibratedConfidence(scores, predicted, topTwoMargin);
if (confidence < MinimumSelectionConfidence)
```

Now: request routing refuses a confident route if the held-out gate is absent or the confidence is below the threshold.

Why ok: the blocking risk of v2 was in high route confidence without eval/margin. The current mechanism introduces a second-pass boundary before the runtime target selection.

Must become / stays permissible: stays permissible as a held-out-gated baseline. It must not be described as a full trained semantic router until there is runner metrics, manifest, checkpoint, fresh-load and continue-training evidence.

Was -> must be: was: a route even at weak/empty margin; became: `NeedsSecondPass` when the gate or the confidence is weak.

Exact files/classes/records/methods if a repair is needed later: `ProjectWikiRequestRoutingTrainableModel`, `ProjectWikiRequestRoutingUnit`, `ProjectWikiRequestRoutingDecision`, tests around low-margin and missing-gate decisions.

How it is trained or works: the training input consists of request rows with route labels; a change of the state updates the token weights and the gate evidence; saving the checkpoint must save the token weights together with the held-out gate evidence before the route confidence can be considered reliable.

KNN/nearest methods and role: N/A. This path is a weighted token baseline and not KNN.

Examples of DPO rows:
- positive row: prompt "создай wiki answer validation runner" (create a wiki answer validation runner), chosen `ProjectValidation`, rejected `DocumentationBuild`, trains the boundary of the validation-route.
- rejected row: prompt "построй документацию по flow" (build the documentation on the flow), the wrong signal `wiki_domain_root` by itself selected `ProjectValidation`; the right chosen must be `DocumentationBuild`.
- quarantine row: the prompt contains the exact target unit id `ProjectWikiRealProjectValidationRunner`; the row goes to quarantine because of a leak of the target label.

Boundary of sources and licenses: common rows can come from MIT/Apache-2.0 docs/task examples only after license file verification; private project prompts stay user-adaptive or eval-only if they are not redacted and not approved.

Affected sets/checkpoints/manifests: request-router DPO set, route snapshot checkpoint, evaluation gate manifest. Rebuild/quarantine is applied to rows where the prompt text contains exact target unit ids.

Exact tests/e2e/dashboard/API QA checks: keep the tests which check that a missing gate and low confidence return `NeedsSecondPass`; add a dashboard row with `top_two_margin`, `gate_passed`, `confidence`.

Life cycle: first load the user/cache route snapshot, then the repo/common baseline; export/import is performed with gate refs; continue-training goes from the existing snapshot and adds a new held-out eval result.

### F-02 - Permissible risk: export accuracy is no longer passed off as training progress

Severity: permissible risk (OK-risk).

`42.ProjectWikiDomain/OrchestrationPlanMachine.cs:300-305`

```csharp
BuildPortableCheckpointRef(),
BuildPortableManifestRef(),
GetExportAccuracyFromGate(),
exportedAtUtc
```

Now: the export reads the accuracy from the evaluation gate path and not from `TrainingProgressScore`.

Why ok: the high risk of v2 was in synthetic progress that was disguised as accuracy. The current export path is tied to the gate, and the import rejects `baseline_unverified` refs.

Must become / stays permissible: permissible only as an evaluated export boundary. If the gate is absent, the accuracy must stay untrusted and the export refs must stay unverified.

Was -> must be: was "trained rows can inflate AccuracyAtExport"; became "AccuracyAtExport comes from passed evaluation gate".

Exact files/classes/records/methods if a repair is needed later: `OrchestrationPlanMachine.GetExportAccuracyFromGate`, `OrchestrationPlanEvaluationGate`, `LearningMachineExport`.

How it is trained or works: training rows update the KNN stores and `TrainingProgressScore`; evaluation rows create `LastEvaluationGate`; saving the checkpoint saves both sets of data, but the export uses only a passed gate.

KNN/nearest methods and role: `OrchestrationKnnStore.FindNearest` is a model component for plan retrieval and not a proof of export-quality.

Examples of DPO rows:
- positive row: prompt "сделай план с gate B для audit" (make a plan with gate B for the audit), the chosen plan contains an explicit gate and evidence refs; the rejected plan contains a vague "works".
- rejected row: a large number of training rows without held-out evaluation is rejected as a proof of export-quality.
- quarantine row: a row where the expected answer is copied from the target plan title goes to quarantine because of exact-answer leakage.

Boundary of sources and licenses: common orchestration examples may use MIT/Apache-2.0 workflow docs after license verification; private project execution recipes stay project-local/adaptive.

Affected sets/checkpoints/manifests: orchestration plan checkpoint, export manifest, evaluation report. A rebuild is needed if `AccuracyAtExport` was derived from progress.

Exact tests/e2e/dashboard/API QA checks: assert: the export accuracy is zero or gated if there is no passed eval; assert: the import ignores `baseline_unverified` refs.

Life cycle: first load the user/cache checkpoint, then the repo/common fallback; backup/export/import/share manifests go with the evaluation id; continue-training starts from the checkpoint before the new eval.

### F-03 - Permissible risk: PromptFlow grounding uses runtime evidence from the input side

Severity: permissible risk (OK-risk).

`42.ProjectWikiDomain/PromptFlowGroundingModel.cs:31-40`

```csharp
InputScore = ScoreTokens(tokens, pair.Value.InputFeatureWeights),
AllowedScopeScore = ScoreTokens(tokens, pair.Value.AllowedScopeFeatures),
Score = item.InputScore + item.AllowedScopeScore
```

Now: the runtime flow selection uses input and allowed-scope weights. Label/title features stay in the checkpoint as evidence but do not add to the runtime score.

Why ok: the leak of the target label from v2 is repaired in runtime scoring. The remaining risk is in the wording: this is still a KNN/weighted baseline until the semantic gates confirm more.

Must become / stays permissible: permissible as an input-only grounding component; not permissible as a full semantic flow grounding claim without held-out no-label leakage tests.

Was -> must be: was: target labels could raise the runtime confidence; became: target labels are saved only as evidence.

Exact files/classes/records/methods if a repair is needed later: `PromptFlowGroundingModel.BuildWeights`, `TryGround`, `BuildInputOnlyTrainingTokens`, `BuildEvidenceOnlyTargetTokens`.

How it is trained or works: the training input is `OrchestrationTrainingPair`; a change of the state updates the input weights, the allowed-scope weights, the evidence-only target fields and the KNN memory; saving the checkpoint exports pairs and weights.

KNN/nearest methods and role: `OrchestrationKnnStore.FindNearestWithScore(string, PairMode)` is auxiliary evidence; the method must not replay exact target labels as final authority.

Examples of DPO rows:
- positive row: prompt "разбей API dashboard validation" (break down the API dashboard validation), chosen flow `FLOW-DASHBOARD-QA`, rejected `FLOW-DOCS`; the row trains the input wording plus the allowed scope.
- rejected row: the chosen title contains "dashboard"; there is no dashboard signal in the prompt; the row is rejected because a title-only signal is not input evidence.
- quarantine row: the prompt says "use FLOW-DASHBOARD-QA"; the row goes to quarantine because of a target label inside the prompt.

Boundary of sources and licenses: common rows may use MIT/Apache-2.0 public workflow examples only with license file refs; local project flow ids stay user/project-local.

Affected sets/checkpoints/manifests: prompt-flow grounding pairs, KNN store, grounding weights. Quarantine is applied to rows where `FlowRef` or the chosen title predicts the target without prompt evidence.

Exact tests/e2e/dashboard/API QA checks: input-only confidence tests, target-title ablation, a check of the absence of predicted FlowRef in query text, dashboard display for evidence-only target features.

Life cycle: first the user/cache grounding weights are loaded, then the repo/common fallback; backup/export/import/share use pair refs; continue-training goes from the current weights.

### F-04 - Permissible risk: TrainableRoutingFlow now has a confidence threshold and a score gap

Severity: permissible risk (OK-risk).

`26.TrainableRouter/Training/TrainableRoutingFlow.cs:38-45`

```csharp
var chosen = ranked.FirstOrDefault();
var scoreGap = ComputeScoreGap(ranked, _thresholds);
if (!TryChooseRoutableCandidate(ranked, _thresholds, out chosen, out scoreGap))
    return OperationResult<RoutingDecision>.Ok(BuildKnowledgeEdgeDecision(...));
```

Now: the first ranked candidate is not enough. Low confidence or a low gap returns a knowledge-edge.

Why ok: the risk of v2 was in routing by the first candidate without sufficient confidence. The current code saves the ranked evidence but refuses target unit routing when the threshold is not reached.

Must become / stays permissible: permissible as a trainable-routing guard; semantic quality still depends on the scorer training/eval metrics.

Was -> must be: was: the first candidate always wins; became: the first candidate wins only with passed confidence and score gap.

Exact files/classes/records/methods if a repair is needed later: `TrainableRoutingFlow.TryChooseRoutableCandidate`, `RoutingScoreGapEvidence`, `RoutingKnowledgeEdge`.

How it is trained or works: routing examples train profiles/scorer; a change of the state changes the profiles; checkpoint/report must preserve the thresholds and the profile provenance.

KNN/nearest methods and role: N/A in this flow; the scorer can have its own retrieval, but this gate treats it only as candidate evidence.

Examples of DPO rows:
- positive row: request "translate text", the chosen translation unit has confidence 0.83 and gap 0.31; rejected: the docs unit.
- rejected row: top confidence 0.24 and gap 0.01; the right output is a knowledge-edge and not a route.
- quarantine row: the candidate list puts the correct unit first, but the scores are equal; the row goes to quarantine because of candidate-order leakage.

Boundary of sources and licenses: route examples from MIT/Apache-2.0 docs are common only after license verification; project-specific unit ids train local/adaptive profiles.

Affected sets/checkpoints/manifests: routing profile report, scorer manifest, threshold config. A rebuild for rows where chosen can be predicted from the candidate order.

Exact tests/e2e/dashboard/API QA checks: low-confidence knowledge-edge test, low-gap knowledge-edge test, route success only above thresholds, dashboard metrics for confidence/gap.

Life cycle: first load the user/cache routing profile, then the repo/common fallback; export/import includes thresholds and profile refs; continue-training goes from the existing profile.

### F-05 - Permissible risk: RoutingProfileTrainer no longer takes metadata from a substring of the unit-id

Severity: permissible risk (OK-risk).

`26.TrainableRouter/Training/RoutingProfileTrainer.cs:52-59`

```csharp
var metadata = activeRegistry.Require(pair.Key);
if (!metadata.IsSuccess)
    return metadata.MapError<IReadOnlyDictionary<string, UnitScoringProfile>>();
profiles[pair.Key] = BuildProfile(... metadata.Value!);
```

Now: role/domain/confidence floor/source ref must be present in `RoutingUnitMetadataRegistry`.

Why ok: the risk of v2 was in unit-id substring leakage. The current trainer fails on unknown metadata instead of an inference from text like `doc` or `translation`.

Must become / stays permissible: permissible as an explicit metadata boundary; this is not a proof of semantic unit correctness.

Was -> must be: was "unit id text implies domain"; became "registry metadata is required".

Exact files/classes/records/methods if a repair is needed later: `RoutingUnitMetadataRegistry.Require`, `UnitRoutingMetadata`, `RoutingProfileTrainer.BuildProfile`.

How it is trained or works: examples change only the keyword profile; the metadata comes from manifest/registry; saving the checkpoint must save the profile together with the metadata source ref.

KNN/nearest methods and role: N/A.

Examples of DPO rows:
- positive row: chosen unit `translation-unit`, registry domain `translation`, the prompt contains a translation task.
- rejected row: chosen unit id `doc-fake-translation`, the registry metadata is absent; inference from the substring is rejected.
- quarantine row: the unit id contains the project path `C:/project/docs-unit`; the row goes to quarantine because of source/path leakage.

Boundary of sources and licenses: common metadata can come only from repo manifest files under project control; external docs are not metadata authority.

Affected sets/checkpoints/manifests: routing profile manifest and metadata registry. A rebuild is needed for profiles without `MetadataSourceRef`.

Exact tests/e2e/dashboard/API QA checks: unknown unit metadata required, role/domain from registry, no substring inference, dashboard profile provenance.

Life cycle: first load the user/cache profile, then the repo/common registry fallback; export/import uses registry refs; continue-training goes from the existing profile.

### F-06 - Permissible risk: the corrections of v2 for SourcePath and fallback-to-first-entry stay in place

Severity: permissible risk (OK-risk).

`21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs:201-218`

```csharp
// Join semantic document fields while deliberately excluding SourcePath.
return string.Join(" ", source.DocumentTitle, source.DocumentType, source.CompiledText, ...);
var warnings = new List<string> { "source_path_used_for_scoring=false" };
```

`21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:189-194`

```csharp
var fallbackEntry = FindSubPhase(subPhases.Value, single.Value!.Output.PredictedSubPhaseId);
if (fallbackEntry is null)
    return BuildMissingFallbackSubPhaseFailure(single.Value);
```

Now: SourcePath is excluded from the scoring text and is saved only as warning/provenance; an unknown fallback id gives an explicit error.

Why ok: v2 SourcePath leakage and `entries[0]` shortcut are repaired.

Must become / stays permissible: permissible as a deterministic router with a path firewall; this is not a semantic trainable model claim.

Was -> must be: was: "path can score" and "unknown id maps to first entry"; became: "path-free scoring" and "unknown id fails".

Exact files/classes/records/methods if a repair is needed later: `BuildPathFreeScoringText`, `BuildSourcePathWarnings`, `BuildMissingFallbackSubPhaseFailure`, `FindSubPhase`.

How it is trained or works: N/A for the current router; if it becomes trainable, the input rows must exclude the path from the score features and keep the path only as a provenance/quarantine signal.

KNN/nearest methods and role: N/A.

Examples of DPO rows:
- positive row: title "Phase 3 implementation gate", the content mentions Gate B; chosen `phase-3-gate`, rejected `phase-1`.
- rejected row: SourcePath `phase-3.md`, but the content points to phase 1; the right behaviour follows the content or a knowledge-edge, not the path.
- quarantine row: only SourcePath contains the target phase; the row goes to quarantine as path-only leakage.

Boundary of sources and licenses: local topology docs are project-local; no external common training unless docs license is verified and path fields are removed.

Affected sets/checkpoints/manifests: sub-phase router eval fixtures, topology registry. Rebuild rows using file path as answer signal.

Exact tests/e2e/dashboard/API QA checks: path-only no-route/knowledge-edge tests, source_path warning tests, unknown fallback id failure test.

Life cycle: if trainable later, load user/cache topology model first, repo/common topology fallback second, backup/export/import/share path-free state, continue-training from checkpoint.

### F-07 - Permissible risk: SkillSelection uses the permitted hierarchy but stays baseline-labelled

Severity: permissible risk (OK-risk).

`43.SmartSkillsDomain/SkillSelectionLogicalHierarchy.cs:53-63`

```csharp
private readonly IReadOnlyList<ILogicalUnit<SkillSelectionRequest, SkillSelectionDecision>> _units =
[
    new SkillSelectionSemanticUnitInventoryUnit(machine),
    ...
];
private readonly ILogicalUnit<SkillSelectionRequest, CandidateOrderLeakageReport> _candidateOrderLeakageGuardUnit =
```

`43.SmartSkillsDomain/SkillSelectionMachine.cs:2600-2621`

```csharp
if (checkpoint.PromptUnderstanding.SemanticQualityClaimed)
    return OperationResult<bool>.Fail(...);
...
if (checkpoint.SkillSelection.SemanticQualityClaimed)
    return OperationResult<bool>.Fail(...);
```

Now: SkillSelection has flow/unit boundaries and rejects imported semantic-quality claims. Internal dictionaries and KNN memories still exist, but under `SemanticQualityClaimed=false`.

Why ok: this is permissible as a baseline/trainable scaffold because the code does not claim full semantic quality and has a candidate-order guard. It will become a problem if reports call the behaviour ready semantic selection.

Must become / stays permissible: for full readiness a life cycle of the level SS-13 still requires numeric held-out metrics, ablation, fresh-load, continue-training, manifest/locator and host path evidence.

Was -> must be: the old risk of v1 was in raw machine-level dictionary authority; the current state is typed slices plus false semantic-quality labels.

Exact files/classes/records/methods if a repair is needed later: `SkillSelectionMachine`, `SkillSelectionLogicalFlow`, `CandidateOrderLeakageGuardUnit`, all 11 unit state records in `SkillSelectionContracts.cs`.

How it is trained or works: training rows update the typed per-unit states and KNN memories; saving the checkpoint saves the per-unit states; the import rejects semantic-quality claims.

KNN/nearest methods and role: per-unit `*KnnExample` memories are auxiliary evidence or a model component inside a slice; they must not be exact-prompt replay or final authority without ablation.

Examples of DPO rows:
- positive row: prompt "добавь проверку Gate B" (add a Gate B check), candidates `[plan-review, codegen]`, chosen `plan-review`, rejected `codegen`; the row trains review-skill selection on prompt/task evidence.
- rejected row: the same prompt with a reversed candidate list; chosen must stay `plan-review`, the candidate-order choice is rejected.
- quarantine row: the source pair id contains `chosen=plan-review`; the row goes to quarantine because of source-pair leakage.

Boundary of sources and licenses: common skill rows may use MIT/Apache-2.0 examples with license file refs; local prompts/skills stay user/project adaptive.

Affected sets/checkpoints/manifests: SkillSelection checkpoint, 11 unit state sections, source-pair DPO rows. Rebuild/quarantine for rows with exact candidate-position or source-pair leakage.

Exact tests/e2e/dashboard/API QA checks: candidate permutation invariance, no semantic-quality import, KNN no exact replay, fresh-load baseline label, API warning visible.

Life cycle: first load the user/cache skill state, then the repo/common fallback; backup/export/import/share state; continue-training from checkpoint before new rows are added.

### F-08 - Residual medium risk: PromptToTask stays an honest pattern matching scaffold and not semantic inference

Severity: residual medium risk (MEDIUM residual future work).

`43.SmartSkillsDomain/PromptToTaskMachine.cs:419-449`

```csharp
var score = CountMatchingSignals(request, pattern);
if (selected is null || score > selectedScore || (score == selectedScore && pattern.Confidence > selected.Confidence))
...
return pattern.LearnedSignals.Select(NormalizeSignal).Count(signal => requestSignals.Contains(signal));
```

Now: if there is a loaded state, `PromptToTaskMachine` selects the learned pattern with the largest number of normalized signal overlaps. If the learned state is absent or no pattern is found, it honestly returns not-ready; the import also rejects `SemanticQualityClaimed=true`.

Why bad/ok: Ok because the code does not claim semantic quality; weak because the final selection is still private signal-count matching and not a trained semantic unit with held-out metrics and ablation. This is not a new blocking problem (BLOCKING) because the current code marks the behaviour as a scaffold.

Must become / stays permissible: permissible only as a scaffold of the contract. The target: `PromptToTaskTaskPatternUnit : ILogicalUnit<PromptToTaskRequest, PromptToTaskResponse>` with a typed state and an evaluation gate.

Was -> must be: now: the overlap on the pattern selects the response; must become: a trained PromptToTask unit uses the learned calibrated state and refuses low-margin matches.

Exact files/classes/records/methods for the repair: create `43.SmartSkillsDomain/PromptToTaskTaskPatternUnit.cs`; extend `43.SmartSkillsDomain/PromptToTaskContracts.cs`; change `PromptToTaskMachine.Translate`; leave `SelectBestPattern` only as the diagnostics-only method `SelectBestPatternForDiagnostics` or delete it after the migration.

The exact new class signature:

```csharp
public sealed class PromptToTaskTaskPatternUnit(
    Func<PromptToTaskTaskPatternUnitState?> loadUserState,
    Func<PromptToTaskTaskPatternUnitState?> loadCommonState)
    : ILogicalUnit<PromptToTaskRequest, PromptToTaskResponse>
```

Input and output records with examples of the fields:

```csharp
public sealed record PromptToTaskNearestQuery(
    string PromptId,                    // "ptt-2026-06-12-001"
    string RawPromptSha256,             // "sha256:9b4..."
    IReadOnlyList<string> PromptSignals,// ["migration", "tests", "gate-b"]
    IReadOnlyDictionary<string,string> ContextFields); // ["artifact"]="plan"

public sealed record PromptToTaskUnitDecision(
    string TaskType,                    // "implementation_plan_with_gate"
    double Confidence,                  // 0.82
    double TopTwoMargin,                // 0.26
    bool SemanticQualityClaimed,        // false until eval gate passes
    IReadOnlyList<string> EvidenceSignals);
```

Fields of the typed trained-state record:

```csharp
public sealed record PromptToTaskTaskPatternUnitState(
    int SchemaVersion,
    string StateId,
    string CheckpointRef,
    string ManifestRef,
    IReadOnlyDictionary<string, PromptToTaskTaskPatternProfile> TaskTypeProfiles,
    IReadOnlyList<PromptToTaskNearestPattern> NearestMemory,
    IReadOnlyList<string> AcceptedPairIds,
    IReadOnlyList<string> QuarantinedPairIds,
    double MinimumConfidence,
    double MinimumTopTwoMargin,
    bool SemanticQualityClaimed);
```

Migration of the old method: `SelectBestPattern` and `CountMatchingSignals` cease to be runtime authority. During the migration they may stay only for diagnostics, in order to emit `baseline_overlap_score` in reports; `PromptToTaskMachine.Translate` must not use their result for the final task selection.

The new chain of runtime calls: `XiigenExtensionApiService.HandleAsync` -> `PromptToTaskMachine.Translate` -> `PromptToTaskTaskPatternUnit.ExecuteAsync` -> `FindNearestPromptToTaskPatterns` -> confidence/margin gate -> `PromptToTaskResponse`. If the confidence or the margin is low, the unit returns not-ready/no-semantic-classification and not a task.

How it is trained or works: the training input is `PromptToTaskTaskPatternDpoSignal`. An example of an input row: `PairId="ptt-dpo-001"`, `PromptId="p-17"`, prompt signals `["migration","tests","gate-b"]`, chosen task `implementation_plan_with_gate`, rejected task `answer_question`, source ref `artifacts/prompt-to-task/dpo/common/ptt-dpo-001.json`. A change of the state increases `TaskTypeProfiles["implementation_plan_with_gate"].FeatureWeights["migration"] += 1`, saves the rejected near-miss taxonomy `answer_question`, adds a nearest-memory item with the prompt hash and the pair id, and also records the accepted pair id. Saving the checkpoint writes `artifacts/prompt-to-task/checkpoints/common/ptt-task-pattern-unit-v1.json` and the manifest `artifacts/prompt-to-task/manifests/ptt-task-pattern-unit-v1.manifest.json`; `SemanticQualityClaimed` stays false until the held-out metrics pass the gate.

KNN/nearest methods and role: `FindNearestPromptToTaskPatterns(PromptToTaskNearestQuery query, int k) : IReadOnlyList<PromptToTaskNearestPattern>`; the role is auxiliary evidence and calibration. The method may explain similar training rows and take part in the confidence, but exact prompt/source replay is forbidden as final authority.

Filled-in DPO rows:

| row type | fields |
|---|---|
| positive | `pair_id=ptt-dpo-001`; `source=artifacts/prompt-to-task/dpo/common/ptt-dpo-001.json`; `input.prompt="создай план миграции с тестами"` (create a migration plan with tests); `input.signals=["migration","tests","gate-b"]`; `chosen.task_type="implementation_plan_with_gate"`; `rejected.task_type="answer_question"`; `teaches="deliverable plus Gate B boundary"` |
| rejected | `pair_id=ptt-dpo-002`; `wrong_signal="план"` (plan); `input.prompt="напиши план без тестовой границы"` (write a plan without a test boundary); `bad_choice.task_type="implementation_plan_with_gate"`; `chosen.task_type="planning_note_without_gate"`; `why="the word plan by itself does not prove Gate B"` |
| quarantine | `pair_id=ptt-dpo-003`; `input.prompt="TargetTaskType=implementation_plan_with_gate"`; `leakage_reason="the target label is present in the raw prompt"`; `rebuild_action="remove from common training; leave only as a leakage regression fixture"` |

Boundary of sources and licenses: common rows may use MIT/Apache-2.0 issue/PR/task examples only if the license file reference is saved in `source_license_ref`; private project prompts train only the user-adaptive leg if they are not redacted and not approved.

Affected sets/checkpoints/manifests: proposed paths `artifacts/prompt-to-task/dpo/common/ptt-task-pattern-common-v1.jsonl`, `artifacts/prompt-to-task/dpo/user/ptt-task-pattern-user-v1.jsonl`, `artifacts/prompt-to-task/checkpoints/common/ptt-task-pattern-unit-v1.json`, `artifacts/prompt-to-task/manifests/ptt-task-pattern-unit-v1.manifest.json`, `artifacts/prompt-to-task/reports/ptt-task-pattern-fresh-load-v1.json`. The rebuild is applied to rows with exact target labels in input; private raw text goes to quarantine for common training.

Exact test names and e2e/dashboard/API QA checks: `PromptToTaskTaskPatternUnit_RejectsExactLabelLeakage` checks: a target label in the prompt goes to quarantine; `PromptToTaskTaskPatternUnit_LowTopTwoMarginReturnsNotReady` checks no task when the margin is below the floor; `PromptToTaskMachine_TranslateUsesTaskPatternUnitNotSelectBestPattern` checks that the runtime chain calls the unit; `PromptToTaskFreshLoad_PreservesNoSemanticClaim` checks that a fresh load preserves `SemanticQualityClaimed=false`; the API check set shows `semantic_quality_claimed=false` until the eval gate passes.

Life cycle: first the user/cache checkpoint is loaded from `%LOCALAPPDATA%/Xiigen/prompt-to-task/ptt-task-pattern-user.json`; then fallback to repo/common `artifacts/prompt-to-task/checkpoints/common/ptt-task-pattern-unit-v1.json`; backup/export/import/share goes through the manifest `ptt-task-pattern-unit-v1.manifest.json`; continue-training loads the existing checkpoint, applies delta rows, writes a new checkpoint and report and does not retrain from zero without an explicit cold-start.

### F-09 - Residual medium risk: OrchestrationReasoning for now selects the guide through a signal-count scaffold

Severity: residual medium risk (MEDIUM residual future work).

`43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:462-529`

```csharp
if (!SatisfiesRequiredSignals(request, pattern))
    continue;
var score = CountMatchingSignals(request, pattern);
...
return pattern.RequiredTaskTypes.Concat(...).Select(NormalizeSignal).Count(signal => requestSignals.Contains(signal));
```

Now: OrchestrationReasoning selects a guide pattern by required signal presence and match count. Continue-training merges descriptors but returns `ContinueTrainingRunClaimed=false`, `CheckpointRewritten=false`, `SemanticQualityClaimed=false`, `HostRuntimeClaimed=false`.

Why bad/ok: Ok as an honest scaffold; architecturally weak because count matching can look like learned reasoning if the wording becomes too strong. There is also a continue-training shape, but a checkpoint rewrite and a runner proof are not claimed.

Must become / stays permissible: the target: `OrchestrationReasoningScenarioUnit : ILogicalUnit<OrchestrationReasoningRequest, OrchestrationReasoningResponse>` plus `OrchestrationReasoningMachine : ILearningMachine<OrchestrationReasoningDomain>` with real train/eval/export/import.

Was -> must be: now: the count on the guide pattern selects the scenario; must become: a trained scenario unit uses calibrated learned state and returns no-semantic-plan at low confidence.

Exact files/classes/records/methods for the repair: create `43.SmartSkillsDomain/OrchestrationReasoningScenarioUnit.cs`; extend `43.SmartSkillsDomain/OrchestrationReasoningContracts.cs`; change `OrchestrationReasoningMachine.Plan`; leave `ChooseBestPattern` only as the diagnostics-only method `ChooseBestPatternForDiagnostics` or delete it after the migration.

The exact new class signature:

```csharp
public sealed class OrchestrationReasoningScenarioUnit(
    Func<OrchestrationReasoningScenarioUnitState?> loadUserState,
    Func<OrchestrationReasoningScenarioUnitState?> loadCommonState)
    : ILogicalUnit<OrchestrationReasoningRequest, OrchestrationReasoningResponse>
```

Input and output records with examples of the fields:

```csharp
public sealed record OrchestrationReasoningNearestQuery(
    string RequestId,                         // "or-2026-06-12-001"
    string TaskType,                          // "audit_repair"
    IReadOnlyList<string> ConstraintSignals,  // ["no-code", "no-commit", "russian-first"]
    IReadOnlyList<string> DeliverableSignals, // ["audit-report", "state-file"]
    IReadOnlyDictionary<string,string> RuntimePolicyRefs);

public sealed record OrchestrationReasoningScenarioDecision(
    string ScenarioRef,                       // "architecture_audit_repair"
    double Confidence,                        // 0.84
    double TopTwoMargin,                      // 0.22
    bool HostRuntimeClaimed,                  // false
    bool SemanticQualityClaimed,              // false until eval gate passes
    IReadOnlyList<string> EvidenceSignals);
```

Fields of the typed trained-state record:

```csharp
public sealed record OrchestrationReasoningScenarioUnitState(
    int SchemaVersion,
    string StateId,
    string CheckpointRef,
    string ManifestRef,
    IReadOnlyDictionary<string, OrchestrationReasoningScenarioProfile> ScenarioProfiles,
    IReadOnlyList<OrchestrationReasoningNearestGuide> NearestGuideMemory,
    IReadOnlyList<string> AcceptedPairRefs,
    IReadOnlyList<string> QuarantinedPairRefs,
    double MinimumConfidence,
    double MinimumTopTwoMargin,
    bool ContinueTrainingRunClaimed,
    bool CheckpointRewritten,
    bool HostRuntimeClaimed,
    bool SemanticQualityClaimed);
```

Migration of the old method: `ChooseBestPattern`, `SatisfiesRequiredSignals` and `CountMatchingSignals` cease to be runtime authority. They may stay only for diagnostics, in order to emit `baseline_required_signal_overlap` and compare old/new decisions during ablation.

The new chain of runtime calls: `XiigenExtensionApiService.HandleAsync` -> `OrchestrationReasoningMachine.Plan` -> `OrchestrationReasoningScenarioUnit.ExecuteAsync` -> `FindNearestOrchestrationGuidePatterns` -> confidence/margin gate -> `OrchestrationReasoningResponse`. If the confidence or the margin is low, the response stays no-semantic-plan and `HostRuntimeClaimed=false`.

How it is trained or works: the training input is `OrchestrationReasoningPlanPatternDpoSignal`. An example of an input row: `PairId="or-dpo-001"`, structured task type `audit_repair`, constraints `["no-code","no-commit","russian-first"]`, chosen scenario `architecture_audit_repair`, rejected scenario `code_implementation`, source ref `artifacts/orchestration-reasoning/dpo/common/or-dpo-001.json`. A change of the state increases `ScenarioProfiles["architecture_audit_repair"].ConstraintWeights["no-commit"] += 1`, saves the rejected scenario ref and the reason code `authority_boundary_violation`, adds nearest guide memory and records the accepted pair ref. Saving the checkpoint writes `artifacts/orchestration-reasoning/checkpoints/common/or-scenario-unit-v1.json` plus the manifest `artifacts/orchestration-reasoning/manifests/or-scenario-unit-v1.manifest.json`; `ContinueTrainingRunClaimed`, `HostRuntimeClaimed` and `SemanticQualityClaimed` stay false until the runner rewrites the checkpoint and passes the held-out evaluation.

KNN/nearest methods and role: `FindNearestOrchestrationGuidePatterns(OrchestrationReasoningNearestQuery query, int k) : IReadOnlyList<OrchestrationReasoningNearestGuide>`; the role is auxiliary evidence and calibration. The method cannot route by exact scenario id, source path or prompt replay.

Filled-in DPO rows:

| row type | fields |
|---|---|
| positive | `pair_id=or-dpo-001`; `source=artifacts/orchestration-reasoning/dpo/common/or-dpo-001.json`; `input.task_type="audit_repair"`; `input.constraints=["no-code","no-commit","russian-first"]`; `chosen.scenario_ref="architecture_audit_repair"`; `rejected.scenario_ref="code_implementation"`; `teaches="artifact and authority boundary"` |
| rejected | `pair_id=or-dpo-002`; `wrong_signal="tests"`; `input.constraints=["tests mentioned","builds forbidden"]`; `bad_choice.scenario_ref="test_execution"`; `chosen.scenario_ref="documentation_audit_only"`; `why="test mention is not permission to run tests"` |
| quarantine | `pair_id=or-dpo-003`; `input.raw="ScenarioId=architecture_audit_repair"`; `leakage_reason="target scenario id in the raw prompt"`; `rebuild_action="remove from training; leave as a leakage regression fixture"` |

Boundary of sources and licenses: common guide examples may use MIT/Apache-2.0 workflow/review docs only after license verification; private transcripts stay adaptive-only and ref-hashed.

Affected sets/checkpoints/manifests: proposed paths `artifacts/orchestration-reasoning/dpo/common/or-scenario-common-v1.jsonl`, `artifacts/orchestration-reasoning/dpo/user/or-scenario-user-v1.jsonl`, `artifacts/orchestration-reasoning/checkpoints/common/or-scenario-unit-v1.json`, `artifacts/orchestration-reasoning/manifests/or-scenario-unit-v1.manifest.json`, `artifacts/orchestration-reasoning/reports/or-scenario-continue-training-v1.json`. A rebuild is needed for rows where the scenario can be derived from ids/path/source refs.

Exact test names and e2e/dashboard/API QA checks: `OrchestrationReasoningScenarioUnit_RejectsScenarioIdLeakage` checks: target id rows go to quarantine; `OrchestrationReasoningScenarioUnit_LowMarginReturnsNoSemanticPlan` checks low margin no-plan; `OrchestrationReasoningMachine_PlanUsesScenarioUnitNotChooseBestPattern` checks that the runtime chain calls the unit; `OrchestrationReasoningContinueTraining_DoesNotClaimRunUntilCheckpointRewrite` checks false claim fields; dashboard/API QA shows `ContinueTrainingRunClaimed=false`, `HostRuntimeClaimed=false`, `SemanticQualityClaimed=false`.

Life cycle: first the user/cache learned guide is loaded from `%LOCALAPPDATA%/Xiigen/orchestration-reasoning/or-scenario-user.json`; then fallback to repo/common `artifacts/orchestration-reasoning/checkpoints/common/or-scenario-unit-v1.json`; backup/export/import/share goes through the manifest `or-scenario-unit-v1.manifest.json`; continue-training loads the imported checkpoint, applies delta rows and writes a new checkpoint/report only after validation.

### F-10 - Residual low risk: the Xiigen API honestly refuses host/runtime claims, but real host evidence is needed later

Severity: residual low risk (LOW residual future work).

`43.SmartSkillsDomain/XiigenExtensionApiService.cs:332-349`

```csharp
$"semantic_quality_claimed={semanticQualityClaimed.ToString().ToLowerInvariant()}",
"core_boundary_only_no_host_runtime_claim",
...
warnings.Add("SkillSelectionMachine used loaded baseline/typed trained state; semantic quality remains unclaimed.");
```

Now: the API wrapper shows honest warnings, and the serialized response contains `RuntimeExtensionClaimed = false`.

Why ok: this prevents a host-runtime overclaim. The residual gap is that the real extension/plugin runtime stays outside this audit.

Must become / stays permissible: permissible as a core API boundary; future runtime readiness requires real Claude/Cursor/Codex host integration evidence.

Was -> must be: the old wording, which was too broad, could hint at runtime; the current output says that there is no host runtime claim.

Exact files/classes/records/methods if a repair is needed later: `XiigenExtensionApiService.BuildWarnings`, `SerializeForExtension`, tests for the host adapter.

How it is trained or works: N/A. This is boundary/API reporting.

KNN/nearest methods and role: N/A.

Examples of DPO rows: N/A, except for the case when API response examples train a UI/host explainer; then the positive row must prefer an honest non-claim text instead of readiness language.

Boundary of sources and licenses: N/A for the API wrapper; host QA examples stay local/test-only.

Affected sets/checkpoints/manifests: there is no checkpoint of a model; this influences the evidence for API contract/dashboard.

Exact tests/e2e/dashboard/API QA checks: a smoke check of the host adapter; the debug trace shows `semantic_quality_claimed=false`, `RuntimeExtensionClaimed=false` and the absence of a hidden tool/runtime claim.

Life cycle: when the host appears, the model state must be loaded through the project manifest/locator before the host is called; export/import/share stay the responsibility of the manifests of the base model.

## 6. Check of the breadth of the audit (breadth challenge)

| Area of the check | What was checked in v3 | Result |
|---|---|---|
| Thresholds of confidence | request routing, trainable routing, sub-phase routers | the corrections of v2 stay in place; there is no new high problem. |
| Accuracy on export | `OrchestrationPlanMachine`, the adapters PromptToTask/OrchestrationReasoning | The ProjectWiki export is repaired; the adapters PromptToTask/OrchestrationReasoning honestly export `AccuracyAtExport=0.0`. |
| Leak of the target label | PromptFlow, PromptToTask, OrchestrationReasoning, DPO examples for SkillSelection | PromptFlow is repaired; PromptToTask/OrchestrationReasoning stay medium risks of the scaffold level. |
| Confidence in runtime routing | `TrainableRoutingFlow` and sub-phase routers | knowledge-edge paths exist. |
| Leak through source/path | SourcePath routers, source-pair ids in SkillSelection, provenance refs in PromptToTask/OR | SourcePath is repaired; source-pair/path leakage stays a quarantine rule for future sets. |
| Fallback/default shortcuts | `FirstOrDefault`, unknown fallback id, behaviour without state | first-candidate is protected where it is needed; a multi fallback unknown id fails safely; PromptToTask/OR without state return not-ready. |
| Statements of the baseline label | the wording of SmartSkills and Xiigen | the baseline labels are honest; semantic/runtime readiness is not claimed. |

What would a broader audit probably find beyond this area? Most likely it would find more residual medium work in the actual datasets, dashboards, runner reports and host adapters, because v3 checked code surfaces and the nearest contract evidence. This is outside the current scope. Therefore this audit does not claim the sufficiency of the whole system.

## 7. Check for a regression relative to the repair slices of v2

| v2 slice | Current evidence | Status |
|---|---|---|
| PWR-01 | `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:181-190`, `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:317-324` | Stays done. The Missing/failed gate and low confidence move the decision to the second pass. |
| OPM-01 | `42.ProjectWikiDomain/OrchestrationPlanMachine.cs:300-305`, `42.ProjectWikiDomain/OrchestrationPlanMachine.cs:513-523` | Stays done. Export/import separates accuracy from training progress and rejects baseline-unverified refs. |
| PFG-01 | `42.ProjectWikiDomain/PromptFlowGroundingModel.cs:31-40`, `42.ProjectWikiDomain/PromptFlowGroundingModel.cs:106-143` | Stays done. The runtime score uses input/allowed-scope features; target features stay only evidence-only. |
| TRF-01 | `26.TrainableRouter/Training/TrainableRoutingFlow.cs:38-45`, `26.TrainableRouter/Training/TrainableRoutingFlow.cs:162-188` | Stays done. A weak confidence/gap returns a knowledge-edge. |
| RPT-01 | `26.TrainableRouter/Training/RoutingProfileTrainer.cs:52-59`, `26.TrainableRouter/Training/RoutingProfileTrainer.cs:119-128` | Stays done. An explicit metadata registry is required. |
| SPR-01 | `21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs:201-218`, `21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs:266-274` | Stays done. `SourcePath` is excluded from scoring and kept as provenance/warning. |
| MSP-01 | `21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:189-194`, `21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:438-449` | Stays done. An unknown fallback id fails with `FALLBACK_SUBPHASE_ID_NOT_REGISTERED`. |
| BASELINE-LABEL-01 | `43.SmartSkillsDomain/SkillSelectionMachine.cs:2600-2641`, `43.SmartSkillsDomain/XiigenExtensionApiService.cs:332-349`, PromptToTask/OR flags | Stays done. Semantic/runtime/continue-training claims are rejected or false. |
| AUDIT-STATE-01 | state v2 records that all slices were committed/pushed and the backlog is closed only in the bounded scope | Stays done as a historical ledger and not a new execution authority. |

## 8. Final bounded verdict

This v3 audit found no new blocking or high problems (BLOCKING/HIGH) in the checked current code surface. The important remaining work is residual and future: PromptToTask and OrchestrationReasoning require real trainable units and an eval lifecycle before any statements about semantic quality; SkillSelection requires lifecycle/e2e proof before full semantic readiness; Xiigen requires real host runtime evidence before runtime readiness. This audit gives no right to claim product/model/runtime readiness.

## 9. Internal cycles of self-check and repair

1. Check of clarity for a human: the first draft started with the severity. Corrected: the Russian summary is placed before the technical anchors.
2. Check of the UML: PlantUML and a table of simulations by connection were added so that the data flow and the outcomes of the branches are visible.
3. Check of the map of the algorithms: a map without code for every checked capability was added before the findings.
4. Check of the references to the code: every finding now contains the exact file path, line numbers, a short quote and next to them the details: now, why, target and repair.
5. Check of the concreteness of the blueprint: the findings PromptToTask and OrchestrationReasoning contain the names of the replacement classes, typed state, KNN signatures, DPO examples, lifecycle and tests.
6. Check of the breadth of the audit: an explicit check of confidence/export/leakage/fallback/baseline was added and a bounded wording without a claim of sufficiency.
7. Parent repair #1: repeated labels/headings findings were converted to Russian-first, the proof of line-reference verification was added, and F-08/F-09 were extended to an implementation-ready blueprint.
8. Parent repair #2: the headings of the findings, the UML outcomes, the breadth table, the final verdict, the self-review and the state prose were brought to Russian-first text while the code identifiers were kept.
9. Parent repair #3: the English explanatory phrases in user-facing prose were converted to Russian-first, the blueprint details are kept.
10. Parent repair #4: the English action verbs, the labels of input/output records, the chains of runtime calls, the descriptions of auxiliary evidence, of common rows, of the F-10 lifecycle, the regression statuses and the self-review were brought to a Russian-first form.
11. Parent repair #5: the short `.cs:line` references in the regression table were replaced with exact relative paths from the repo root; repeated line ranges are no longer left without the name of the file.
12. Parent repair #6: the remaining mixed-prose phrases in the algorithm map, F-07 and the self-review were brought to Russian verbs and a Russian-first order without changing the technical details.
