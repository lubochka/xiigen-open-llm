# Human-readable audit of the trainable-architecture v2

This audit is written for a human architect. First come the meaning, the scheme,
the algorithms and the concrete decisions; machine anchors are left only as a secondary
navigation next to findings and conclusions.

Short conclusion: the corrections after the first audit really removed the old
machine dictionary/source-pair replacements from `SkillSelectionMachine.cs`.
But a broader pass over the neighbouring zones of runtime/trainable authority found
one blocking problem and three serious risks: high route confidence without
a margin/eval gate, export of synthetic progress as accuracy, target-label leakage
in grounding and routing-to-first-candidate without a confidence floor. This does not mean
that KNN, dictionaries or scorers are forbidden. The risk appears where they become
the last runtime authority or look like a semantic-quality claim without
an honest gate, manifest, checkpoint and lifecycle.

This document does not permit a correction of the implementation, a start of training, a commit or
a push. It only explains what was found, what must be corrected, with which
classes/records/methods this must be shaped, which sets/checkpoints/
manifests are affected and which checks are needed after a separate authorization.

The checked boundary:

- branch: `codex/chat-gpt-5.5`;
- the initial boundary of audit v2: a files-only audit artifact;
- permitted write for the current readability pass: only this file and
  `docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v2-STATE.json`;
- code corrections, training, tests and builds: not permitted;
- `27.TranslationDomain/*` were used only as reference examples: the presence
  of KNN and dictionaries there is not a violation by itself.

## Section 0. Architecture map and data simulations

The diagram below is deliberately simple and can be imported into draw.io as PlantUML. It
shows not all the classes of the project but the data links that are important for
this audit: where the risk arises now, and where the logic of the correction must move.

```plantuml
@startuml
left to right direction

class UserRequest <<data>> {
  prompt
  metadata
  allowed_scope
}

class ProjectWikiRequestRoutingTrainableModel {
  Decide()
  CalibratedConfidence()
}

class ProjectWikiRequestRoutingUnit <<target ILogicalUnit>> {
  DecideOrDefer()
  CheckMarginAndEvalGate()
}

class OrchestrationPlanMachine {
  TrainBatchAsync()
  EvaluateAsync()
  ExportAsync()
}

class LearningMachineExport <<manifest/checkpoint>> {
  AccuracyAtExport
  EvaluationId
  GatePassed
}

class PromptFlowGroundingModel {
  AddTrainingPair()
  TryGround()
  BuildLearnedPairQueryText()
}

class OrchestrationKnnStore {
  Tokenize()
  FindNearest()
}

class TrainableRoutingFlow {
  RunAsync()
}

class IUnitScorer {
  ScoreAsync()
}

class RoutingDecisionRecord <<data>> {
  SelectedUnitId
  Confidence
  KnowledgeEdge
}

class RoutingProfileTrainer {
  Train()
  BuildProfile()
}

class UnitMetadataRegistry <<target manifest>> {
  role
  domain
  confidence_floor
}

class SubPhaseRouterUnit {
  Route()
}

class MultiSubPhaseRouterUnit {
  RouteMany()
  FindSubPhase()
}

class SourcePathLeakageGuard <<target evidence>> {
  source_path_used_for_scoring
  warning_only
}

class SkillSelectionMachine {
  Select()
  ImportCheckpoint()
}

class SkillSelectionLogicalUnits <<typed baseline units>> {
  PromptUnderstandingSkillUnit
  TaskCompletionSkillUnit
}

class TranslationReferenceUnit <<OK reference>> {
  ExecutorUnit
  TranslationKnnStore
}

note right of ProjectWikiRequestRoutingTrainableModel
NOW: a route is selected even at a zero score gap,
and the confidence clamp starts from 0.85.
end note

note right of ProjectWikiRequestRoutingUnit
MUST: low-margin, empty-model and failed-eval give
NoRoute/NeedsSecondPass, not a confident route.
end note

note bottom of PromptFlowGroundingModel
NOW: training tokens mix the prompt and target labels.
MUST: input-only score separate from label descriptors.
end note

note bottom of SkillSelectionLogicalUnits
OK: typed unit boundaries, SemanticQualityClaimed=false,
BaselineCounterOnly=true, KNN support evidence only.
end note

UserRequest --> ProjectWikiRequestRoutingTrainableModel : prompt/features
ProjectWikiRequestRoutingTrainableModel --> ProjectWikiRequestRoutingUnit : target repair decision
OrchestrationPlanMachine --> LearningMachineExport : checkpoint/export metadata
PromptFlowGroundingModel --> OrchestrationKnnStore : learned pair memory
TrainableRoutingFlow --> IUnitScorer : scored candidates
IUnitScorer --> RoutingDecisionRecord : ranked result
RoutingProfileTrainer --> UnitMetadataRegistry : role/domain source
SubPhaseRouterUnit --> SourcePathLeakageGuard : path provenance gate
MultiSubPhaseRouterUnit --> SourcePathLeakageGuard : path-free hybrid scoring
MultiSubPhaseRouterUnit --> RoutingDecisionRecord : fallback/knowledge-edge result
SkillSelectionMachine --> SkillSelectionLogicalUnits : typed baseline evidence
TranslationReferenceUnit ..> OrchestrationKnnStore : OK KNN pattern reference

@enduml
```

Simulations for every connection:

| Connection | Example input | Expected result for the branch |
|---|---|---|
| `UserRequest -> ProjectWikiRequestRoutingTrainableModel` | prompt="обнови request-router training rows" (update the request-router training rows), scores=[0,0,0] | Now the model can still select a label with high confidence; the correction must return `NeedsSecondPass` because of an empty/equal score. |
| `ProjectWikiRequestRoutingTrainableModel -> ProjectWikiRequestRoutingUnit` | top score=0.51, second=0.50, eval gate missing | The target unit returns `NoRoute`, the confidence is below the route floor, the target runner is not called. |
| `OrchestrationPlanMachine -> LearningMachineExport` | trained rows=50, the eval was not run | Now synthetic progress can get into `AccuracyAtExport`; the correction exports `baseline_unverified` and `GatePassed=false`. |
| `PromptFlowGroundingModel -> OrchestrationKnnStore` | prompt="сделай flow 05" (make the flow), the chosen title contains the target label | Now the chosen title can strengthen the nearest result; the correction builds the query only from input evidence and allowed scope. |
| `TrainableRoutingFlow -> IUnitScorer` | the scorer returned candidate score=0.12, confidence=0.05 | Now the first candidate can win; the correction requires a confidence floor and a score gap. |
| `IUnitScorer -> RoutingDecisionRecord` | ranked=[doc:0.21, plan:0.20] | The correction writes `KnowledgeEdge=true`, the selected unit is empty, the ranked candidates are saved as learning evidence. |
| `RoutingProfileTrainer -> UnitMetadataRegistry` | unit id=`doc-foo`, the registry entry is missing | Now the substring `doc` sets the domain; the correction rejects the profile or requires explicit `general` metadata. |
| `SubPhaseRouterUnit -> SourcePathLeakageGuard` | SourcePath=`plans/phase-7-routing.md`, the content is weak | The correction saves the path as provenance/warning; the score does not grow from the name of the file. |
| `MultiSubPhaseRouterUnit -> SourcePathLeakageGuard` | inputText contains title/type/content/path | The correction passes only title/type/content/predicate ids, path-free, to the hybrid score. |
| `MultiSubPhaseRouterUnit -> RoutingDecisionRecord` | single fallback id=`missing-id`, topology=[A,B] | Now `entries[0]`; the correction returns knowledge-edge/failure without a routed subphase. |
| `SkillSelectionMachine -> SkillSelectionLogicalUnits` | the prompt candidates have changed places | Typed units can give baseline evidence, but the candidate-order leakage guard does not let the position become the final authority. |
| `TranslationReferenceUnit ..> OrchestrationKnnStore` | the nearest translation pair was found with a source-aware guard | This is an OK reference: KNN takes part as a named model component, not as a hidden shortcut. |

## Section 1. Map of the current problem algorithms without code

Imagine a dispatcher who must honestly say: "I am sure, because
I have seen similar verified cases", or "I am not sure, a second pass is needed".
The problem places appear where the dispatcher sounds confident although the
evidence is weak, synthetic or partly taken from the target label.

1. **The routing of a ProjectWiki request now sounds too confident.**
   In `ProjectWikiRequestRoutingTrainableModel` the request turns into a score over
   route labels, the maximal label is selected, then `CalibratedConfidence`
   raises the confidence to at least `0.85`. If the scores are equal or the model is almost
   empty, the user still gets a decision that looks like a route. This is a problem
   not because of the dictionary as a structure but because of runtime authority without a low-margin
   branch, an eval gate and honest `SemanticQualityClaimed=false` metadata.

2. **OrchestrationPlanMachine mixes progress and accuracy.**
   In the training path `_accuracyAfterLastBatch` grows with the number of trained rows.
   In the evaluation path there is a real `LearningEvaluationResult`, but the export takes
   `_accuracyAfterLastBatch`. Therefore the next reader of the circuit can take "we
   have trained" for "the model passed the quality gate".

3. **PromptFlowGroundingModel learns grounding on a mixture of the input and the label of the answer.**
   When a training pair is added, tokens are built from the prompt, `FlowRef`,
   `Chosen.FlowRef` and `Chosen.Title`. The runtime confidence then depends on
   score/KNN, into which the target label could have got. This is target-label leakage:
   the model can recognize the right answer by the words of the answer, not by the meaning
   of the user prompt.

4. **TrainableRoutingFlow trusts the first candidate from the ranking.**
   The flow asks the scorer, takes `FirstOrDefault`, writes `ROUTE_TO_UNIT`, and
   the summary counts as successful at confidence > 0. Even a very weak scorer
   becomes the last runtime authority.

5. **RoutingProfileTrainer derives role/domain from the name of the unit.**
   Keywords come from examples, but `orchestration`, `translation`, `doc` in the unit id
   are used as metadata. Renaming a unit can change the domain without
   training data and without manifest evidence.

6. **Sub-phase routers use SourcePath as scoring text.**
   `SourcePath` gets into the same token stream as title/type/content. The path
   can contain a phase name, a private folder or an old artifact id, that is,
   a shortcut instead of semantic evidence.

7. **MultiSubPhaseRouterUnit turns an unknown fallback id into the first entry.**
   If the single-router returned an id that is not in the topology, `FindSubPhase`
   returns the first entry. In the report this looks like a route, although in fact
   it is a protective fallback.

8. **The three baseline mechanisms found are permissible only while they are honestly named.**
   `PromptToTaskMachine`, `OrchestrationReasoningMachine` and the new typed
   `SkillSelection` units stay a permissible baseline because they directly
   renounce semantic-quality/host-runtime/full-checkpoint claims. They
   must not be renamed into full semantic models without a separate gate.

What the current mechanisms **must not** do:

- they must not raise the confidence from target labels, source paths or candidate
  position;
- they must not export synthetic training progress as accuracy;
- they must not route-to-unit at low confidence or with a missing eval gate;
- they must not consider KNN/a dictionary a violation by itself;
- they must not write "add KNN", "wrap in ILogicalUnit", "create schema" without
  named classes, records, methods, tests, rows and lifecycle. Such a text
  is not a solution.

## Section 2. Map of the solutions without code

Target principle: deterministic helpers stay permissible as diagnostics,
a baseline or a model component, but the last runtime decision must go
through an explicitly named permitted level, typed state, an honest confidence boundary,
manifest provenance and tests.

1. **Route decision for a ProjectWiki request through an explicit boundary.**
   The logic must sit in
   `ProjectWikiRequestRoutingUnit : ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>`.
   The old `ProjectWikiRequestRoutingTrainableModel.Decide` becomes a provider of
   score/evidence but does not issue a route with high confidence without:
   `TrainingRowCount > 0`, top score > 0, top-2 gap >= `MinimumRouteMargin`,
   latest eval gate passed and snapshot metadata. The data moves like this: prompt
   features -> score vector -> margin/eval gate -> route decision or
   `NeedsSecondPass`. Checkpoint: `ProjectWikiRequestRoutingModelSnapshot`
   gets `TrainingRowCount`, `HeldOutRowCount`, `EvaluationId`,
   `RouteAccuracy`, `WrongAnnotationRate`, `SemanticQualityClaimed`,
   `GatePassed`, `MinimumRouteMargin`.

2. **Export of accuracy for OrchestrationPlanMachine.**
   `TrainingProgressScore` and `LastEvaluationAccuracy` must become different
   fields. `TrainBatchAsync` changes only progress/state; `EvaluateAsync`
   creates `LearningEvaluationResult`; `ExportAsync` takes accuracy only from
   the last passed evaluation. If there is no evaluation, the export says
   `baseline_unverified`, accuracy is not passed off as model quality.

3. **Input-only grounding for PromptFlow.**
   `OrchestrationFlowGroundingWeights` must split into
   `InputFeatureWeights`, `AllowedScopeFeatures`, `LabelDescriptorFeatures` and
   `EvidenceOnlyTargetFeatures`. The runtime score uses only input and
   allowed scope. `BuildLearnedPairQueryText` does not include the predicted
   `grounding.FlowRef`; it may use `FlowRef` only after the class
   decision as filter/explanation, not as a query feature.

4. **Confidence/gap gate for TrainableRoutingFlow.**
   `TrainableRoutingFlow.RunAsync` must require
   `RoutingFlowThresholds.MinimumRoutingConfidence` and
   `MinimumScoreGap`. If confidence/gap are weak, the result is:
   `RoutingDecisionRecord.KnowledgeEdge=true`, `SelectedUnitId=null`,
   the ranked candidates are saved for training, the unit is not called.

5. **Metadata registry instead of substring inference.**
   `RoutingProfileTrainer` must receive `UnitMetadataRegistry` or a manifest
   map: `unit_id -> role, domain, allowed_inputs, confidence_floor,
   metadata_source_ref`. `BuildProfile` does not derive role/domain from the unit id.
   An unknown unit is either rejected or explicitly marked `general` with source.

6. **SourcePath as provenance, not a feature.**
   `SubPhaseRouterUnit` and `MultiSubPhaseRouterUnit` build the score from title,
   document type, compiled text and predicate ids. `SourcePathLeakageGuard`
   records `source_path_used_for_scoring=false` and a warning if the path
   conflicts with the semantic evidence. The path must not be used for raising the
   confidence.

7. **An unknown fallback as a knowledge edge.**
   `MultiSubPhaseRouterUnit.FindSubPhase` must return
   `OperationResult<SubPhaseEntry>` or a nullable result with an explicit reason.
   A missing id does not turn into the first entry; the report gets
   `fallback_subphase_id_not_registered`.

8. **Baseline units stay a baseline.**
   `PromptToTaskPatternSelectionUnit`,
   `OrchestrationReasoningGuideSelectionUnit` and the current
   `SkillSelectionLogicalUnits` can be future promotion targets. Until
   the promotion is done, docs/manifests/tests must continue to say:
   `SemanticQualityClaimed=false`, `BaselineCounterOnly=true`, support-only
   KNN, no host runtime claim, no continue-training claim without checkpoint.

Common lifecycle for trainable repairs:

1. load the user/cache checkpoint first;
2. if there is none, load the repo/common fallback;
3. if neither is there, return an honest untrained/scaffold status, not a high
   confidence;
4. backup/export/import/share preserve provenance, eval ids and license/source
   refs;
5. continue-training loads the current checkpoint and updates it, and does not train
   from scratch;
6. the common leg is trained only on permitted sources with a verified license;
   private/project-specific rows stay user-adaptive or quarantine.

## Section 3. Findings and conclusions with the quotes and decisions next to them

### 3.1 ProjectWiki request routing sounds confident even at a zero margin

The problem in human language: the routing model can say "I have confidently selected the
training runner", although the evidence does not separate the best route from the second route and does not
prove that the snapshot passed the evaluation gate.

Service anchor: `F-01`; severity: `BLOCKING`; decision: `NEEDS_REPAIR`;
permitted level: `ILogicalUnit` for the runtime route decision plus
`ILearningMachine`/trainer for the snapshot, the manifest and the eval gate.

Short quotes:

> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:70`
> `var confidence = CalibratedConfidence(scores, predicted);`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:74`
> `"The trained routing model selected request-router training."`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:160`
> `return Math.Clamp(0.84 + marginConfidence * 0.15, 0.85, 0.99);`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/ProjectWikiDomainModels.cs:526`
> `public sealed record ProjectWikiRequestRoutingModelSnapshot(`

Now: the route takes the max score, builds the text "trained routing model selected...",
and calibrates the confidence to at least `0.85`. If the weights are empty or the scores are equal,
the gap is zero, but the confidence still comes out high.

Why this is a risk: this is runtime route authority and a quality-sounding claim without
an explicit low-margin fallback, a `Unknown/NotProjectWiki` gate,
`SemanticQualityClaimed=false`, a held-out gate id or snapshot quality metadata.
The user can see "trained model selected" where the model must
honestly say "a second pass is needed".

Was -> must become:

- Was: `MaxIndex(scores)` always selects a label, and the confidence clamp starts
  from `0.85`.
- Must become: `ProjectWikiRequestRoutingUnit` returns `NoRoute` or
  `NeedsSecondPass` with an empty model, a zero max score, a small top-2 gap or
  the absence of a passed eval gate. The confidence stays low-bound, for example
  `0.0..0.49`, until the route passes the margin/eval gate.
- Was: the snapshot stores only weights/biases.
- Must become: snapshot/manifest stores row counts, evaluation id, accuracy,
  wrong annotation rate, semantic-quality flag, gate status and thresholds.

The exact replacement:

- file: `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`;
- new class: `ProjectWikiRequestRoutingUnit : ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>`;
- new records: `ProjectWikiRequestRoutingInput`, `ProjectWikiRequestRoutingDecision`,
  `ProjectWikiRequestRoutingGateEvidence`;
- record to be changed: `ProjectWikiRequestRoutingModelSnapshot`;
- methods: `DecideOrDefer`, `ComputeTopTwoMargin`, `HasPassedEvaluationGate`,
  `BuildLowConfidenceDecision`;
- the old `CalibratedConfidence` stays only inside the gate-aware path and cannot
  return high confidence with a failed gate.

How it is trained/works: the trainer collects `ProjectWikiRequestRoutingDpoPair`
rows, builds the snapshot, runs the held-out eval, records the gate evidence. At
runtime prompt -> features -> score vector -> top-two margin -> eval gate ->
route or `NeedsSecondPass`. Continue-training first loads the existing
user/cache checkpoint, then the repo/common fallback, after which it updates the state and
reruns the held-out gate.

Sets/checkpoints/manifests:

- `ProjectWikiRequestRoutingDpoPair` rows;
- `ProjectWikiRequestRoutingModelSnapshot`;
- request-router training run result;
- publication manifest and capability manifest for project-wiki request routing;
- quarantine rows where chosen route can be predicted from route label text
  rather than prompt evidence.

Tests/e2e/qa:

- `ProjectWikiRequestRoutingTrainableModel_UntrainedModelDoesNotEmitHighConfidenceRoute`;
- `ProjectWikiRequestRoutingTrainableModel_ZeroMarginReturnsNeedsSecondPass`;
- `ProjectWikiRequestRoutingTrainableModel_SnapshotCarriesEvalGateAndSemanticQualityFalse`;
- `ProjectWikiRequestRoutingTrainingRunner_DoesNotPublishWhenHeldOutGateFails`;
- e2e: request with equal scores must not start target runner.

A note on the completeness of the check: this finding explains why the former "SS-only"
wording of sufficiency was too broad. A broader audit of the runtime
confidence floors would have found this risk on the same repository evidence.

### 3.2 OrchestrationPlanMachine exports synthetic progress as accuracy

The problem in human language: the machine can export an "accuracy" that was obtained
by the arithmetic of training progress and not by an evaluation. This looks like the quality
of the model, although the quality gate may not have been run.

Service anchor: `F-02`; severity: `HIGH`; decision: `NEEDS_REPAIR`;
permitted level: `ILearningMachine<OrchestrationPlanDomain>`.

Short quotes:

> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanMachine.cs:147`
> `_accuracyAfterLastBatch`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanMachine.cs:203`
> `: Math.Min(1.0, _accuracyAfterLastBatch + 0.05 + trained.Count * 0.001);`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanMachine.cs:254`
> `var accuracy = correct / (double)evalSet.EvaluationItems.Count;`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/OrchestrationPlanMachine.cs:278`
> `_accuracyAfterLastBatch`

Now: a training batch artificially increases `_accuracyAfterLastBatch`.
`EvaluateAsync` computes the real accuracy, but `ExportAsync` writes
`_accuracyAfterLastBatch` into `LearningMachineExport.AccuracyAtExport`.

Why this is a risk: downstream gates can decide that model quality passed, although
in reality there were only counted training rows. This is not simply a naming issue but
a boundary of the quality claim.

Was -> must become:

- Was: training progress changes `_accuracyAfterLastBatch`.
- Must become: separate `TrainingProgressScore` and `LastEvaluationAccuracy`.
- Was: `ExportAsync` publishes a synthetic `_accuracyAfterLastBatch`.
- Must become: the export uses the latest persisted `LearningEvaluationResult`
  only with `PassesGate=true`; otherwise the accuracy is `0.0` or explicitly labelled
  `baseline_unverified`.
- Was: manifest/checkpoint do not carry eval provenance.
- Must become: checkpoint/manifest records `EvaluationId`, `EvalSetRef`,
  `RowsEvaluated`, `PassesGate`, `SemanticQualityClaimed=false`.

The exact replacement:

- file: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs`;
- new fields/records: `TrainingProgressScore`, `LastEvaluationGate`,
  `OrchestrationPlanEvaluationGate`;
- methods: `TrainBatchAsync` updates only the progress; `EvaluateAsync` records
  the gate result; `ExportAsync` calls `GetExportAccuracyFromGate`;
- export record: `LearningMachineExport` carries evaluation provenance.

How it is trained/works: batch training changes the learned state and the progress
counter. A separate evaluation takes held-out `OrchestrationPlanEvaluationSet`,
computes the true accuracy, saves the gate id and pass/fail. The export does not publish
quality until a passed evaluation is bound to the current version of the checkpoint.

Sets/checkpoints/manifests:

- `OrchestrationPlanMachineCheckpoint`;
- `LearningMachineExport` for `orchestration-plan-machine`;
- training history rows;
- orchestration eval sets used by `EvaluateAsync`;
- quarantine rule: rows used in training cannot be reused as held-out eval.

Tests/e2e/qa:

- `OrchestrationPlanMachine_TrainBatchDoesNotInventAccuracyAtExport`;
- `OrchestrationPlanMachine_ExportLabelsUnverifiedWhenNoEvalGatePassed`;
- `OrchestrationPlanMachine_ExportCarriesLastPassedEvaluationProvenance`;
- `OrchestrationPlanMachine_EvaluateAccuracyIsTheOnlyQualityGate`;
- QA: exported manifest must answer "which eval set produced this accuracy?"

A note on the completeness of the check: export accuracy claims were not part of the narrow check
SS-01..SS-12, but OP-61 now requires checking them in the breadth challenge before
any wording of whole-architecture sufficiency.

### 3.3 PromptFlowGroundingModel mixes target labels with runtime grounding

The problem in human language: grounding can learn to see the right flow
by the words of the right answer, not by the user prompt. This creates
an illusion of semantic grounding.

Service anchor: `F-03`; severity: `HIGH`; decision: `NEEDS_REPAIR`;
permitted level: `ILogicalUnit` or a helper inside `ILearningMachine`, but target
label features must be isolated from runtime scoring.

Short quotes:

> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/PromptFlowGroundingModel.cs:98`
> `var tokens = OrchestrationKnnStore.Tokenize(`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/PromptFlowGroundingModel.cs:99`
> `$"{pair.Prompt} {pair.FlowRef} {pair.Chosen.FlowRef} {pair.Chosen.Title}");`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/PromptFlowGroundingModel.cs:46`
> `var confidence = Math.Min(1.0, 0.70 + best.Score * 0.10 + (nearest?.Score ?? 0.0) * 0.20);`
>
> `C:/Projects/llm_mvp_core/42.ProjectWikiDomain/PromptFlowGroundingModel.cs:64`
> `var queryText = BuildLearnedPairQueryText(prompt, contract, grounding);`

Now: Mode1 grounding weights are built from the prompt, target flow refs and
the chosen title. Runtime scoring then uses these weights, and the learned pair lookup
includes the predicted `grounding.FlowRef` in the query.

Why this is a risk: target labels can become runtime evidence. The risk is not that
there is dictionary/KNN; the risk is that the dictionary is used as route authority
and confidence source although it contains chosen-target tokens.

Was -> must become:

- Was: one map `FlowRefWeights` mixes input prompt tokens and target labels.
- Must become: split into `InputFeatureWeights`, `AllowedScopeFeatures`,
  `LabelDescriptorFeatures`, `EvidenceOnlyTargetFeatures`.
- Was: the confidence uses the best score plus the KNN score.
- Must become: the confidence uses the input-only score and held-out calibration.
  Target-label descriptors may explain/tie-break only after the allowed-scope check,
  but not raise the confidence.
- Was: learned pair query includes `grounding.FlowRef`.
- Must become: `grounding.FlowRef` may filter inside the selected class after the class
  decision, but must not be a part of the nearest-neighbour query text.

The exact replacement:

- file: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs`;
- record to be changed: `OrchestrationFlowGroundingWeights`;
- new records: `PromptFlowInputFeatureWeights`, `PromptFlowLabelDescriptorFeatures`,
  `PromptFlowGroundingEvidence`;
- methods: `BuildInputOnlyTrainingTokens`, `BuildEvidenceOnlyTargetTokens`,
  `ComputeInputOnlyConfidence`, `BuildLearnedPairQueryTextWithoutPredictedFlow`;
- target leakage guard: `PromptFlowTargetLabelLeakageGuard`.

How it is trained/works: the training pair is separated. Prompt/user scope tokens update
the input weights. Flow refs/title descriptors are stored only as explanation/tie-break
metadata. The KNN memory stores the input text and the chosen result separately; the query
uses prompt/contract/allowed scope, not the predicted `FlowRef`. Continue-training
loads existing checkpoint, rewrites or quarantines rows where chosen title is
the only predictive feature, then saves updated checkpoint.

Sets/checkpoints/manifests:

- Mode1 `OrchestrationTrainingPair` rows;
- `OrchestrationFlowGroundingWeights`;
- `FlowGroundingKnn` section of `OrchestrationPlanMachineCheckpoint`;
- train-ready copies that include `pair.Chosen.Title` in feature material;
- quarantine rows: prompt has no input feature evidence and target descriptor
  alone predicts class.

Tests/e2e/qa:

- `PromptFlowGroundingModel_DoesNotGroundFromChosenTitleOnly`;
- `PromptFlowGroundingModel_DoesNotUsePredictedFlowRefAsKnnQueryFeature`;
- `PromptFlowGroundingModel_ConfidenceUsesInputOnlyFeatures`;
- `OrchestrationPlanMachine_Mode1GroundingRejectsTargetLabelLeakageRows`;
- QA: adversarial prompt with only flow title in target material must fail.

A note on the completeness of the check: target-label leakage is directly listed in OP-61.
Any future audit that does not check this zone cannot claim broad
sufficiency.

### 3.4 TrainableRoutingFlow leads to the first ranked candidate without a confidence floor

The problem in human language: the router can call a unit only because this
unit turned out to be first in the ranked list, even if the confidence is barely above zero.

Service anchor: `F-04`; severity: `HIGH`; decision: `NEEDS_REPAIR`;
permitted level: `ILogicalFlow<RoutingRequest>`.

Short quotes:

> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/TrainableRoutingFlow.cs:34`
> `var chosen = ranked.FirstOrDefault();`
>
> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/TrainableRoutingFlow.cs:38`
> `var reason = $"Selected {chosen.UnitId} for domain {chosen.DomainTag} with score {chosen.Score:0.###}.";`
>
> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/TrainableRoutingFlow.cs:43`
> `chosen.Confidence`
>
> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/TrainableRoutingFlow.cs:73`
> `decision.Confidence > 0`

Now: the flow trusts the first scored candidate and marks the logical summary
as successful when the confidence is above zero.

Why this is a risk: `IUnitScorer` can return a defensive/unknown candidate with
tiny confidence. The flow still issues `ROUTE_TO_UNIT`, and a weak scorer
becomes runtime authority without a knowledge-edge branch.

Was -> must become:

- Was: the first candidate wins.
- Must become: `TrainableRoutingFlow` requires configured
  `MinimumRoutingConfidence` and `MinimumScoreGap`.
- Was: low confidence still gives `ROUTE_TO_UNIT`.
- Must become: low confidence returns `ROUTING_KNOWLEDGE_EDGE` or
  `NeedsSecondPass`, logs ranked candidates and does not call the target unit.
- Was: the confidence floor is implicit.
- Must become: the confidence floor is recorded in manifest/config evidence and is checked by a test.

The exact replacement:

- file: `26.TrainableRouter/Training/TrainableRoutingFlow.cs`;
- new records/classes: `RoutingFlowThresholds`, `RoutingKnowledgeEdge`,
  `RoutingScoreGapEvidence`;
- methods: `TryChooseRoutableCandidate`, `ComputeScoreGap`,
  `BuildKnowledgeEdgeDecision`;
- record to be changed: `RoutingDecisionRecord` gets explicit `KnowledgeEdge`,
  `ScoreGap`, `ThresholdsRef`.

How it is trained/works: the scorer returns ranked candidates. The flow computes the top-2
gap and the confidence floor. Passing candidates may route; failing candidates
create knowledge-edge evidence for future DPO rows. Continue-training
saves rejected low-confidence routes as rejected examples, not as accepted routes.

Sets/checkpoints/manifests:

- trainable-router profiles from `RoutingProfileTrainer`;
- `RoutingDecisionRecord`;
- routing training reports with chosen/rejected candidates;
- threshold manifest for route confidence/gap;
- quarantine rows where low confidence route was counted as accepted.

Tests/e2e/qa:

- `TrainableRoutingFlow_LowConfidenceDoesNotRouteToUnit`;
- `TrainableRoutingFlow_RequiresScoreGapBeforeChoosing`;
- `TrainableRoutingFlow_LogsKnowledgeEdgeForLearning`;
- `RoutingTrainingRunner_DoesNotCountLowConfidenceRouteAsAccepted`;
- e2e: weak scorer must not call downstream unit.

A note on the completeness of the check: runtime routing confidence floors are now
a mandatory row of the breadth challenge.

### 3.5 RoutingProfileTrainer derives role/domain from parts of the unit id

The problem in human language: the trainer looks at the name of the unit and guesses the domain.
This is a convenient bootstrap, but a dangerous one if it is exported as learned metadata.

Service anchor: `F-05`; severity: `MEDIUM`; decision: `NEEDS_REPAIR`;
permitted level: OK helper under trainable router or `ILearningMachine`
trainer, if the profiles are checkpointed with registry metadata.

Short quotes:

> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/RoutingProfileTrainer.cs:24`
> `var keywordMap = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);`
>
> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/RoutingProfileTrainer.cs:42`
> `pair => BuildProfile(pair.Key, pair.Value.OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToArray()),`
>
> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/RoutingProfileTrainer.cs:69`
> `if (unitId.Contains("orchestration", StringComparison.OrdinalIgnoreCase) || unitId.Contains("plan", StringComparison.OrdinalIgnoreCase))`
>
> `C:/Projects/llm_mvp_core/26.TrainableRouter/Training/RoutingProfileTrainer.cs:75`
> `if (unitId.Contains("doc", StringComparison.OrdinalIgnoreCase))`

Now: keywords are learned from examples, but role/domain/base score are derived
from the text form of `unitId`.

Why this is a risk: the dictionary itself is permissible. The shortcut is that the unit metadata
come from a part of the name and not from a permitted registry/manifest. Renaming a unit
can change domain/role without training data or gate evidence.

Was -> must become:

- Was: a substring classifier for `orchestration`, `translation`, `doc`.
- Must become: `RoutingProfileTrainer` receives `UnitMetadataRegistry` or
  manifest map: `unit_id -> role, domain, allowed_inputs, confidence_floor`.
- Was: the base score is implicitly taken from the unit id.
- Must become: the base score is learned/evaluated or is recorded in the manifest as
  `baseline_prior`, with `SemanticQualityClaimed=false`.
- Was: the profile checkpoint can hide why a domain was assigned.
- Must become: the profile export includes `MetadataSourceRef` and rejects unknown
  units if they are not explicitly labelled `general`.

The exact replacement:

- file: `26.TrainableRouter/Training/RoutingProfileTrainer.cs`;
- new class: `UnitMetadataRegistry`;
- new record: `UnitRoutingMetadata(UnitId, Role, Domain, AllowedInputs, ConfidenceFloor, MetadataSourceRef)`;
- changes of methods: `Train(examples, metadataRegistry)`, `BuildProfile(unitId, keywords, metadata)`;
- remove/diagnostics-only method path: substring inference becomes migration
  warning, not runtime metadata source.

How it is trained/works: examples train the keyword profile; registry supplies
role/domain/floors. An unknown unit id stops the profile publication or gets
explicit `general` metadata with source ref. Continue-training reloads profile
checkpoint and validates registry refs before adding new examples.

Sets/checkpoints/manifests:

- routing profile snapshots;
- unit registry/capability manifest;
- routing training examples where `ChosenUnitId` is the only domain evidence;
- quarantine rows where domain can be predicted only from id substring.

Tests/e2e/qa:

- `RoutingProfileTrainer_DoesNotInferDomainFromUnitIdSubstring`;
- `RoutingProfileTrainer_UsesRegistryMetadataForRoleAndDomain`;
- `RoutingProfileTrainer_UnknownUnitRequiresExplicitGeneralMetadata`;
- `RoutingProfileTrainer_ProfileSnapshotRecordsMetadataSource`;
- QA: rename unit without registry update must not change domain silently.

A note on the completeness of the check: source/path/provenance leakage includes metadata
source leakage. Severity is medium because this is trainer/profile metadata and not
direct route-to-unit authority by itself.

### 3.6 Sub-phase routers use SourcePath as scoring text

The problem in human language: a file path can give a hint of the answer. A path like
`phase-7-routing.md` can push the router to "routing" even when the content is weak.

Service anchor: `F-06`; severity: `MEDIUM`; decision: `NEEDS_REPAIR`;
permitted level: `ILogicalUnit`, but the source path must be provenance/
warning evidence and not a classification feature.

Short quotes:

> `C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs:123`
> `// Tokenize the compiled source text, title, type, and path for text-level evidence.`
>
> `C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs:124`
> `var inputTokens = Tokenize($"{request.Input.DocumentTitle} {request.Input.DocumentType} {request.Input.CompiledText} {request.Input.SourcePath}");`
>
> `C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:145`
> `var inputText = $"{request.Input.DocumentTitle} {request.Input.DocumentType} {request.Input.CompiledText} {request.Input.SourcePath}";`
>
> `C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:148`
> `var hybridScores = BuildHybridScores(inputText, inputPredicates, subPhases.Value);`

Now: file path tokens get into the same scoring text as title, document type and
compiled content.

Why this is a risk: the source path can encode phase/subphase names, private project
folders or historical artifact names. It can become a deterministic shortcut for
route selection even if the compiled semantic evidence is weak.

Was -> must become:

- Was: `SourcePath` is part of the scoring text.
- Must become: the score uses `DocumentTitle`, `DocumentType`, `CompiledText`,
  `CompiledPredicateIds`; `SourcePath` moves to provenance only.
- Was: an explicit path-leakage gate is absent.
- Must become: add `SourcePathLeakageGuard` evidence:
  `source_path_used_for_scoring=false`.
- Was: path tokens can influence the hybrid rank.
- Must become: `BuildHybridScores` receives path-free text; the path may create
  only a warning when it conflicts with the semantic evidence.

The exact replacement:

- files: `21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs`,
  `21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs`;
- new class/record: `SourcePathLeakageGuard`, `SourcePathProvenanceEvidence`;
- methods: `BuildPathFreeScoringText`, `BuildSourcePathWarning`,
  `BuildHybridScores(pathFreeText, predicates, subPhases)`;
- old path tokenization becomes provenance metadata, not scoring input.

How it is trained/works: the route evidence is computed from title/type/content/
predicate ids. The path is saved as provenance and warning context. A path-only
match cannot raise the confidence; it can create an audit warning and a DPO rejected
row for path leakage.

Sets/checkpoints/manifests:

- WDA compiled source document fixtures;
- topology routing reports;
- sub-phase routing evidence artifacts;
- quarantine rows where route changes when only SourcePath changes.

Tests/e2e/qa:

- `SubPhaseRouterUnit_DoesNotClassifyFromSourcePathOnly`;
- `MultiSubPhaseRouterUnit_DoesNotUseSourcePathInHybridRank`;
- `SubPhaseRouterUnit_SourcePathStaysInProvenanceOnly`;
- `MultiSubPhaseRouterUnit_PathLeakageWarningDoesNotRaiseConfidence`;
- QA: same content under two paths must produce same route.

A note on the completeness of the check: source/path/provenance leakage is now an explicit row of the
breadth challenge.

### 3.7 MultiSubPhaseRouterUnit turns an unknown fallback subphase id into the first entry

The problem in human language: if the fallback said an unknown id, the router must not
pretend that the first subphase is the answer.

Service anchor: `F-07`; severity: `LOW`; decision: `NEEDS_REPAIR`;
permitted level: `ILogicalUnit`.

Short quotes:

> `C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:190`
> `scored = [new CandidateScore(FindSubPhase(subPhases.Value, single.Value!.Output.PredictedSubPhaseId), single.Value.Output.Confidence, single.Value.Output.EvidencePredicates)];`
>
> `C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:341`
> `// Return the matching entry or the first entry as a defensive fallback.`
>
> `C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:342`
> `return entries.FirstOrDefault(entry => entry.SubPhase.SubPhaseId == subPhaseId) ?? entries[0];`

Now: if the single-router fallback returns an id that is not in the current
topology list, multi-router silently converts it to first entry.

Why this is a risk: this is a deterministic first-entry shortcut. This is defensive
code, but in the routing output it can look like a real classification.

Was -> must become:

- Was: a missing id becomes `entries[0]`.
- Must become: a missing id returns failure or `knowledge_edge` without routed
  subphase.
- Was: there is no evidence that the fallback id was missing.
- Must become: emit `fallback_subphase_id_not_registered` and keep the single
  router evidence only as a diagnostic.

The exact replacement:

- file: `21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs`;
- method: `FindSubPhase` returns `OperationResult<SubPhaseEntry>` or
  `SubPhaseLookupResult`;
- new record: `FallbackSubPhaseLookupEvidence`;
- routing result field: `KnowledgeEdgeReason="fallback_subphase_id_not_registered"`.

How it is trained/works: an unknown fallback id becomes a rejected/knowledge-edge
training signal and not an accepted route. Continue-training uses these rows to teach
topology consistency and missing-id behavior.

Sets/checkpoints/manifests:

- multi-subphase routing reports;
- WDA topology registry consistency tests;
- rejected DPO rows for missing fallback id.

Tests/e2e/qa:

- `MultiSubPhaseRouterUnit_UnknownSingleFallbackIdDoesNotRouteToFirstEntry`;
- `MultiSubPhaseRouterUnit_EmitsKnowledgeEdgeWhenFallbackIdMissing`;
- `MultiSubPhaseRouterUnit_RequiresTopologyRegistryConsistency`.

A note on the completeness of the check: the fallback/default candidate shortcut challenge catches
this class of bugs even at lower severity.

### 3.8 PromptToTaskMachine learned-pattern selector is permissible as a baseline with an honest label

Meaning: deterministic learned-pattern selection is permissible as a baseline because
the machine refuses to claim semantic translation or checkpoint asset quality.

Service anchor: `F-08`; severity: `OK_REFERENCE`; decision:
`OK_INTERNAL_DETAIL`; permitted level: OK helper inside current
`PromptToTaskMachine` lifecycle, future promotion should become `ILogicalUnit`
or `ILearningMachine`.

Short quotes:

> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/PromptToTaskMachine.cs:120`
> `var selectedPattern = SelectBestPattern(request, learnedState);`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/PromptToTaskMachine.cs:180`
> `"NO_TRAINING_CHECKPOINT_OR_ASSET_CLAIM"`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/PromptToTaskMachine.cs:210`
> `SemanticQualityClaimed: false`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/PromptToTaskMachine.cs:432`
> `if (selected is null || score > selectedScore || (score == selectedScore && pattern.Confidence > selected.Confidence))`

Now: loads learned patterns, counts matched normalized request signals and
chooses the strongest pattern. It explicitly refuses a semantic quality claim in
checkpoint/manifest validation.

Why this is ok: the selector is deterministic but state-driven and not raw source-id
driven, and the artifact says no full semantic quality. It has to be kept labelled as
learned-pattern baseline, not full semantic translation.

Was -> must become:

- Was: acceptable baseline.
- Must stay: no raw prompt/source id shortcut, no semantic quality claim,
  no training checkpoint claim unless real checkpoint/manifest is loaded.
- Future raising of the level: `PromptToTaskPatternSelectionUnit :
  ILogicalUnit<PromptToTaskInput, PromptToTaskPatternEvidence>`.

The exact boundary/future replacement:

- current file stays `43.SmartSkillsDomain/PromptToTaskMachine.cs`;
- future class: `PromptToTaskPatternSelectionUnit`;
- future records: `PromptToTaskInput`, `PromptToTaskPatternEvidence`,
  `PromptToTaskPatternState`;
- old method `SelectBestPattern` becomes an internal detail or delegates to the unit.

Training/update/checkpoint lifecycle: the current baseline must keep
`NO_TRAINING_CHECKPOINT_OR_ASSET_CLAIM` until a real checkpoint, manifest,
fresh-load probe and continue-training probe exist. Future unit loads
user/cache first, repo/common fallback second, and rejects exact prompt replay.

Sets/checkpoints/manifests:

- PromptToTask learned state descriptor;
- PromptToTask checkpoint/manifest;
- future DPO rows with paraphrases, not exact source prompt ids.

Tests/e2e/qa:

- `PromptToTaskMachine_NoLoadedStateDoesNotClaimSemanticTranslation`;
- `PromptToTaskMachine_CheckpointRejectsSemanticQualityClaim`;
- `PromptToTaskMachine_PatternTieBreakDoesNotUseSourceProvenance`;
- QA: two equivalent prompts with different wording should not require exact
  source prompt match after future promotion.

A note on the completeness of the check: this is an OK reference because confidence/export/
runtime claims are limited.

### 3.9 OrchestrationReasoningMachine learned-guide selector is permissible as a baseline with an honest label

Meaning: the guide selector stays deterministic pattern matching, but it is guarded and
does not claim host runtime, semantic quality or a continue-training run.

Service anchor: `F-09`; severity: `OK_REFERENCE`; decision:
`OK_INTERNAL_DETAIL`; future promotion to `ILogicalUnit` recommended.

Short quotes:

> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:139`
> `var chosenPattern = ChooseBestPattern(request, learnedGuideState);`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:203`
> `SemanticQualityClaimed: false`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:294`
> `ContinueTrainingRunClaimed: false`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:613`
> `if (checkpoint.SemanticQualityClaimed)`

Now: chooses a learned guide pattern only after the required task,
constraint, requirement, deliverable and evidence signals are satisfied. It rejects
checkpoint/manifest semantic-quality, continue-training and host-runtime claims.

Why this is ok: deterministic pattern matching is visible and guarded. It is
not claiming host runtime or semantic quality. Keep it as a baseline until there is a
proper learned-guide unit/gate.

Was -> must become:

- Was: acceptable baseline.
- Must stay: no ranker template/flow-index shortcut claim, no host
  runtime claim, no continue-training run claim unless checkpoint rewrite and
  runner report exist.
- Future raising of the level: `OrchestrationReasoningGuideSelectionUnit :
  ILogicalUnit<OrchestrationReasoningInput, GuidePatternEvidence>`.

The exact boundary/future replacement:

- current file stays `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs`;
- future class: `OrchestrationReasoningGuideSelectionUnit`;
- future records: `OrchestrationReasoningInput`, `GuidePatternEvidence`,
  `GuideSelectionState`;
- old method `ChooseBestPattern` becomes an internal detail or delegates to the unit.

Training/update/checkpoint lifecycle: the current state cannot claim
continue-training. A future raising of the level requires a checkpoint rewrite, a runner
report, a fresh-load probe, a continue-training probe and manifest fields that
prove the host runtime boundary.

Sets/checkpoints/manifests:

- orchestration reasoning learned guide state;
- checkpoint/manifest for current OR-04A boundary;
- future guide DPO sets with rejected/quarantine rows for missing required
  signals.

Tests/e2e/qa:

- `OrchestrationReasoningMachine_RejectsSemanticQualityClaim`;
- `OrchestrationReasoningMachine_RejectsHostRuntimeClaim`;
- `OrchestrationReasoningMachine_DoesNotPlanWhenRequiredSignalsMissing`;
- QA: missing deliverable/evidence signal must block guide selection.

A note on the completeness of the check: OK because the code already guards against over-claims. If
future docs call this a semantic reasoning model, it must pass the audit again.

### 3.10 SkillSelection typed baseline units are permissible after SS-01..SS-12

Meaning: the old raw dictionaries/source pairs from v1 no longer look like direct
machine-level authority. The current units stay typed boundaries with explicit
baseline labels.

Service anchor: `F-10`; severity: `OK_REFERENCE`; decision:
`OK_INTERNAL_DETAIL`; permitted level: `ILearningMachine` plus `ILogicalUnit`.

Short quotes:

> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/SkillSelectionLogicalHierarchy.cs:475`
> `SemanticQualityClaimed: false`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/SkillSelectionLogicalHierarchy.cs:476`
> `BaselineCounterOnly: true`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/SkillSelectionLogicalHierarchy.cs:1975`
> `"task_completion:knn_role=support_evidence_only",`
>
> `C:/Projects/llm_mvp_core/43.SmartSkillsDomain/SkillSelectionMachine.cs:2600`
> `if (checkpoint.PromptUnderstanding.SemanticQualityClaimed)`

Now: the units can make baseline decisions from typed state, but they carry
`SemanticQualityClaimed=false`, `BaselineCounterOnly=true`, provenance and
support-only KNN evidence.

Why this is ok: dictionaries/KNN are no longer raw machine-level authority.
They are inside named state/unit boundaries, and import rejects full semantic
quality claims.

Was -> must become:

- Was in v1: raw machine-level dictionaries/source-pair state.
- Must stay: typed unit boundaries, support-only KNN, checkpoint
  validation rejecting quality claim.
- Future upgrade: replace baseline counters with stronger learned units only
  when eval gates and manifests exist.

The exact boundary/future replacement:

- current files: `43.SmartSkillsDomain/SkillSelectionMachine.cs`,
  `43.SmartSkillsDomain/SkillSelectionContracts.cs`,
  `43.SmartSkillsDomain/SkillSelectionLogicalHierarchy.cs`;
- current units include `PromptUnderstandingSkillUnit`,
  `TaskUnderstandingSkillUnit`, `PromptContextSkillSelectionUnit`,
  `IntermediateChecksSkillUnit`;
- future upgrades must name per-unit state, KNN role, DPO rows, checkpoint
  fields and tests before claiming semantic quality.

Training/update/checkpoint lifecycle: continue loading user/cache checkpoint first,
repo/common fallback second, and reject checkpoints that claim full semantic
quality without eval gate. Continue-training must update existing typed state,
not reintroduce raw source-pair dictionaries.

Sets/checkpoints/manifests:

- skill-selection checkpoint sections for SS-02..SS-12;
- skill-selection manifest;
- `Tests/SkillSelectionMachineTests.cs` and logical hierarchy tests;
- quarantine rows where selected skill can be predicted from candidate order or
  source pair id.

Tests/e2e/qa:

- existing SS-01..SS-12 tests that assert no old raw fields;
- import validation tests for every `SemanticQualityClaimed=true` section;
- KNN support evidence tests that assert KNN is not final selector when labelled
  support-only;
- QA: candidate permutation must not change final skill selection via position.

A note on the completeness of the check: this closes the original SS-focused scope, but by
itself it does not close the broader architecture sufficiency.

## Section 4. The breadth check and the retroactive error of sufficiency

The question that the parent review must now ask:

**What would a broader audit have found if it were not limited to the old SS-01..SS-12
scope?**

The answer: it would have found exactly the zones that v2 has now checked: claims about confidence,
export of accuracy, target-label leakage, runtime routing confidence floors,
source/path/provenance leakage and fallback/default candidate shortcuts. Precisely
there v2 found one blocking and three serious problems.

| Zone of the broad check | What was checked in v2 | What was found | The final boundary |
|---|---|---|---|
| Claims about confidence and lower thresholds | ProjectWiki request routing confidence clamp | High confidence even at a zero/weak margin | `F-01` blocks; sufficiency must not be claimed before the correction. |
| Claims about accuracy in the export | OrchestrationPlanMachine export | Synthetic progress can become accuracy on export | `F-02` is serious; an export quality gate is needed. |
| Target-label leakage | PromptFlowGroundingModel training/query path | Prompt weights include flow refs/chosen title | `F-03` is serious; input-only features are needed. |
| Runtime routing confidence floors | TrainableRoutingFlow candidate selection | The first ranked candidate routes at confidence > 0 | `F-04` is serious; a confidence/gap gate is needed. |
| Source/path/provenance leakage | SubPhase/MultiSubPhase path tokenization and trainer metadata | `SourcePath` scoring and unit-id metadata inference | `F-05`, `F-06`; provenance must not raise the score. |
| Fallback/default candidate shortcuts | MultiSubPhase unknown id fallback | Unknown id maps to first entry | `F-07`; a knowledge-edge is needed instead of the first entry. |

The retroactive failure of the statement of sufficiency:

- The former statement that the first audit was "sufficient" was too broad
  if it meant the readiness of the whole trainable architecture. It was sufficient
  only for the narrow boundary of the SS-01..SS-12 raw-field replacement.
- Later v2 found `F-01` blocking and `F-02`/`F-03`/`F-04` high issues that were
  visible on the same repository evidence.
- The miss happened because the prior review checked whether the old
  raw dictionaries/source pairs had disappeared from `SkillSelectionMachine` but did not run
  the neighbouring broad pass over runtime/trainable authority.
- Governance is already patched by commit `7fcee413`: OP-61 and the Delta-Severity Feedback Gate
  now require a broader-audit question, an explicit checked scope and a record of
  why the prior review missed the later blocking/high issues.
- The corrected wording: "v1 SS-01..SS-12 scope completed" is permissible.
  "Whole trainable architecture audit sufficient/complete" is not permissible until
  the breadth check is green and the blocking/high repairs are done.

This audit claims only a narrow boundary: focused v2 architecture audit completed
for the files listed here; the findings and the queue of corrections may be passed
to the parent review. It does not claim implementation readiness or
whole-system trainable sufficiency.

## Section 5. The queue of corrections as bounded slices for a sub-agent

Not one slice below is permitted for implementation by this artifact. Every slice
needs a fresh authorization from parent/Luba before implementation.

1. `PWR-01`: Correct the boundary of confidence for ProjectWiki request routing.
   Boundary: `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`,
   `ProjectWikiDomainModels.cs`, related tests/manifests. Result:
   `ProjectWikiRequestRoutingUnit`, low-margin `NeedsSecondPass`, snapshot eval
   metadata and the absence of high confidence without a passed gate.

2. `OPM-01`: Separate training progress and evaluation accuracy.
   Boundary: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs`, export/checkpoint
   records and tests. Result: `TrainingProgressScore` cannot become
   `AccuracyAtExport`; only a passed `LearningEvaluationResult` can publish
   accuracy.

3. `PFG-01`: Remove target-label leakage from PromptFlow grounding.
   Boundary: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs`,
   checkpoint weights and tests. Result: input-only confidence, target labels
   only as explanation/tie-break, no predicted FlowRef in KNN query text.

4. `TRF-01`: Add a confidence/gap gate to TrainableRoutingFlow.
   Boundary: `26.TrainableRouter/Training/TrainableRoutingFlow.cs`, decision
   records, training reports and tests. Result: low confidence creates
   a knowledge-edge and not `ROUTE_TO_UNIT`.

5. `RPT-01`: Replace the unit-id substring metadata with registry/manifest.
   Boundary: `26.TrainableRouter/Training/RoutingProfileTrainer.cs`, metadata
   registry and tests. Result: role/domain come from an explicit source ref
   and not from the unit id text.

6. `SPR-01`: Remove SourcePath from the scoring text.
   Boundary: `21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs`,
   `MultiSubPhaseRouterUnit.cs` and router tests. Result:
   `SourcePathLeakageGuard`, path-free scoring, path warning only.

7. `MSP-01`: An unknown fallback subphase id becomes a knowledge-edge.
   Boundary: `21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs` and
   topology consistency tests. Result: no fallback to `entries[0]`.

8. `BASELINE-LABEL-01`: Keep honest labels for OK baseline mechanisms.
   Boundary: docs/manifests/tests around PromptToTask, OrchestrationReasoning and
   SkillSelection units. Result: no accidental semantic-quality, host-runtime
   or continue-training claims without evidence.

9. `AUDIT-STATE-01`: Update the audit state after the parent review.
   Boundary: only documentation/state. Result: the parent review records
   the accepted findings, the exact bounded scope and the remaining boundary of the authorization of
   implementation.

## Section 6. Log of 10 cycles of review and correction

### Cycle 1

Applied skill/gate: Human-Readable Architecture Artifact Gate.
What failed: the old title and summary were machine-first and too much
in English.
Correction: a Russian title and a human summary were added before all machine labels.
Why it became more readable: the architect sees the boundary of the audit and the main risks before
reading the finding ids.

### Cycle 2

Applied skill/gate: Implementation Documentation UML gate.
What failed: there was no importable diagram and there were no per-connection simulations.
Correction: a PlantUML class map and a simulation table were added for every
connection.
Why it became more readable: the reader sees where the data moves and which branch
outcome is expected before reading the code quotes.

### Cycle 3

Applied skill/gate: Implementation Documentation Algorithm gate.
What failed: the findings described symptoms but did not explain the current
algorithms as human flows.
Correction: Section 1 was added with a no-code map of current mechanisms and the reason
why every mechanism creates a risk.
Why it became more readable: the no-code explanation now comes before the code
references.

### Cycle 4

Applied skill/gate: Concrete Repair Blueprint Gate.
What failed: several repairs read as prompts/specs and not as named
solutions. The governance gap is already patched by commit `7fcee413`, therefore this cycle
applied the patched rule without editing governance.
Correction: Section 2 was added and per-finding concrete classes, records,
methods, state fields, sets, manifests, lifecycle and tests.
Why it became more readable: every solution names what an executor would change,
without making the executor invent the architecture.

### Cycle 5

Applied skill/gate: Code References with Explanations gate.
What failed: the code evidence was grouped above the explanation and was not
accompanied by an immediate concrete repair. Governance is already patched by `7fcee413`;
the artifact now applies this gate.
Correction: every finding now has an exact file:line quote, immediately
followed by `now`, `why this is a risk/ok`, `was -> must become`,
replacement shape, lifecycle, sets and tests.
Why it became more readable: the reader does not have to jump between the appendix, the table and
the finding in order to understand the fix.

### Cycle 6

Applied skill/gate: Trainable Architecture Decision Skill.
What failed: KNN/dictionaries/scorers could be read as forbidden by default.
Correction: clarified that KNN/dictionaries are permissible as named model
components, diagnostics or typed baseline state; a violation is hidden runtime
authority or an over-claim.
Why it became more readable: the findings separate architecture risk from implementation
detail.

### Cycle 7

Applied skill/gate: Output Readability Gate.
What failed: machine labels were primary and too visible.
Correction: the severity/verdict ids were moved to small secondary anchor lines,
the primary text is written in Russian human prose.
Why it became more readable: the labels stay searchable but do not become the main
language of the document.

### Cycle 8

Applied skill/gate: Audit Sufficiency Boundary Gate.
What failed: the prior wording could imply broader audit sufficiency after the
focused SS scope.
Correction: Section 4 was added with the breadth check and bounded completion
wording.
Why it became more readable: the reader sees what was checked, what was found and
what this audit does not claim.

### Cycle 9

Applied skill/gate: Delta-Severity Feedback Gate.
What failed: the document did not explain why v2 could find one blocking and
three high issues after the prior audit had been considered enough.
Correction: a record of the retroactive error of sufficiency was added, and it is explained how
OP-61 / Delta-Severity now prevents the miss.
Why it became more readable: the governance lesson became explicit and reviewable and not
hidden in the state.

### Cycle 10

Applied skill/gate: Audit Protocol plus bounded sub-agent backlog review.
What failed: the backlog was a set of slice ids with technical shorthand and not
human execution boundaries.
Correction: backlog rewritten as bounded Russian slices with scope, outcome and
authorization boundary; the code repair is left without a permission.
Why it became more readable: the parent can delegate the next work without guessing
the scope and will not confuse this audit with an implementation approval.

## Final counters and status

- `BLOCKING`: 1
- `HIGH`: 3
- `MEDIUM`: 2
- `LOW`: 1
- `OK_REFERENCE`: 3

Verdict on the audit artifact: the document may be passed to the parent review
as a readable and bounded audit artifact. Correction of the code, tests/builds/training,
commit and push are not permitted by this sub-agent slice.
