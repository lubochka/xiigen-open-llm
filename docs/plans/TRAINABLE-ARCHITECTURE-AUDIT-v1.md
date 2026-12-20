# Trainable Architecture Audit v1

Status: architecture audit and map of corrections. This is not a permission for
implementation and not a claim that the models are already trained to semantic quality.

## Current-turn target gate

This document is the current user-visible target artifact for this task:

```text
required_user_visible_artifact = docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v1.md
current_request = bring the audit plan to a state where one sees: was -> what it computes -> what to replace it with -> which sets -> which tests -> how to train
stale_artifact_pointers_quarantined = ORCHESTRATION-AND-PROMPT-TO-TASK-FULL-EXTENSIONS-PLAN-v3.md is historical context only for this turn
broad_search_used_as_completion_evidence = false
governance_repair_substitutes_for_artifact = false
```

This document cannot be accepted on the fact that "the rules are updated somewhere else".
Acceptance is possible only if precisely this file contains a concrete repair for
every suspicious field/method.

Scope of the check:

- `43.SmartSkillsDomain`:
  `SkillSelectionMachine`, `PromptToTaskMachine`,
  `OrchestrationReasoningMachine`.
- `42.ProjectWikiDomain`:
  `OrchestrationPlanMachine`, `PromptFlowGroundingModel`,
  `OrchestrationKnnStore`.
- Related models and training materials:
  `models/skill-selection`, `models/prompt-to-task`,
  `models/orchestration-reasoning`, `training-data/smart-skills`,
  `training-data/orchestration-reasoning`.

## The main conclusion in human language

Only these levels of a trainable architecture are permitted in the project:

- `ILearningMachine<TDomain>`;
- `ILogicalOrchestrator`;
- `ILogicalFlow<TInput>`;
- `ILogicalUnit<TInput,TOutput>`;
- `ILearningMachinePair<TPersonal,TGlobal>`.

A counter, a dictionary, a scorer, a selector, KNN, regex, a private `TryDecide*` method or
`ChooseBestPattern` do not become a new design pattern by themselves.

But this does not mean that they are forbidden.

The right rule:

- they may be an internal part of the model;
- they may be a baseline at an early stage;
- they may be a memory/retrieval/feature layer;
- they must not be passed off as a full trained semantic unit without honest
  gates.

KNN separately: KNN is not bad and not forbidden. KNN may be a part of the architecture
of the model. What has to be checked is not the fact that KNN is there but its role: is it a component of the model
or does it quietly replace the whole trainable unit.

## How to read this report

For every place below there is:

1. What the code does now.
2. A short exact quote.
3. Why this can be a problem.
4. Was -> must be.
5. Which models/sets are affected.
6. Which tests must close the risk.
7. A concrete repair: which permitted level will appear, which algorithm it
   will perform, which data rows to rewrite, which tests to add.

## 1. SkillSelectionMachine

File: `43.SmartSkillsDomain/SkillSelectionMachine.cs`

### What is seen in the code

The class is really inside a permitted level:

```csharp
public sealed class SkillSelectionMachine : ILearningMachine<SkillSelectionDomain>, IMachineTraining<SkillSelectionDomain>
```

This is good: the upper container is architecturally permissible.

But inside it there are now many trained counters and dictionaries:

```csharp
private readonly Dictionary<int, int> _candidatePositionWeights = new();
private readonly Dictionary<string, Dictionary<string, int>> _promptUnderstandingSignals = new(StringComparer.Ordinal);
private readonly Dictionary<string, Dictionary<string, int>> _taskUnderstandingSignals = new(StringComparer.Ordinal);
private readonly Dictionary<string, Dictionary<string, int>> _promptContextSignals = new(StringComparer.Ordinal);
private readonly Dictionary<string, Dictionary<string, int>> _intermediateChecksSignals = new(StringComparer.Ordinal);
```

### Blocking repair directly under the quote block: was -> must become

This section is a part of the quality of the plan, not a future note for the executor.
If even one row below stays at the level of "create schema / chosen /
rejected / quarantine" without a filled-in class, algorithm, DPO example, test and
lifecycle, this audit considers itself not brought to a normal level.

The general rule for all five replacements:

- `ILogicalUnit` stays pure inference: it has no `Train*` methods;
- training goes through `SkillSelectionMachine.TrainMachineBatchAsync(...)`;
- `TrainMachineBatchAsync(...)` calls
  `SkillSelectionTrainingPipeline.Update*State(...)`;
- typed state is stored in checkpoint/manifest and is loaded before inference;
- K-NN (K-Nearest Neighbours) inside a unit is a support/memory layer, not
  an independent selector/scorer pattern;
- common training takes only repo/common rows and external MIT/Apache-2.0 rows
  that passed the license gate;
- user-adaptive training takes Luba/user/project rows from the local cache and is not
  silently merged into common.

#### 1. Was `_candidatePositionWeights` -> must become `CandidateOrderLeakageGuardUnit`

**Was:** `Dictionary<int,int>` stores `candidate_index -> chosen_count`.
Such a state learns the position of the candidate, not the meaning of the request.

**Must become, the exact form of the code:**

```text
43.SmartSkillsDomain/SkillSelection/Units/CandidateOrderLeakageGuardUnit.cs
  sealed class CandidateOrderLeakageGuardUnit
    : ILogicalUnit<CandidateOrderLeakageInput, CandidateOrderLeakageReport>

43.SmartSkillsDomain/SkillSelection/States/CandidateOrderLeakageGuardState.cs
  sealed record CandidateOrderLeakageGuardState(
      string UnitId,
      string CheckpointHash,
      IReadOnlyList<CandidateOrderLeakageCase> OrderSensitiveCases,
      IReadOnlyList<CandidateOrderLeakageCase> OrderStableCases,
      IReadOnlyList<string> TrainingPairIds,
      bool SemanticQualityClaimed)

43.SmartSkillsDomain/SkillSelection/Training/SkillSelectionTrainingPipeline.cs
  CandidateOrderLeakageGuardState UpdateCandidateOrderLeakageState(
      CandidateOrderLeakageGuardState current,
      IReadOnlyList<SkillSelectionDpoPair> pairs,
      SkillSelectionLicenseGateResult licenseGate)
```

**Call chain:** `SkillSelectionMachine.RunSelectionAsync(request)` calls
the main semantic units, then
`CandidateOrderLeakageGuardUnit.ExecuteAsync(LogicalUnitRequest<CandidateOrderLeakageInput>)`.
If the report returns `OrderSensitive=true`, `SkillSelectionEvidenceArbiter`
blocks any `candidate_position` features and recomputes the decision without them.

**Training algorithm:** `UpdateCandidateOrderLeakageState` builds at least three
permutations of `AvailableSkillIds` for every DPO row, compares the selected
skill, adds the row to `OrderStableCases` if the chosen skill does not change, and to
`OrderSensitiveCases` if it changes only because of the order. The position of the candidate does not
add weight to a skill; it may get only into guard/provenance.

**K-NN methods and role:**

```csharp
IReadOnlyList<CandidateOrderLeakageCase> FindNearestOrderSensitiveCases(
    CandidatePermutationVector vector,
    int k);
double ComputeOrderLeakageRisk(
    CandidatePermutationVector vector,
    IReadOnlyList<CandidateOrderLeakageCase> neighbours);
```

K-NN explains similar leakage cases and raises the risk. It does not select the skill.

**DPO and license/source gate:**

- source roots:
  `training-data/skill-selection/skill-selection-v1/corpus-snapshot.jsonl`,
  `training-data/smart-skills/semantic-quality/skill-selection-training-v1/`;
- external common rows are forbidden if `license_allowed` is not `MIT` or
  `Apache-2.0`;
- local user rows stay in the user-adaptive leg.

**Concrete DPO rows:**

```json
{"row_id":"ss-order-positive-001","source_ref":"training-data/skill-selection/skill-selection-v1/corpus-snapshot.jsonl#demo-order-001","license_or_private_leg":"repo_common","prompt":"проверь план на архитектурные дыры","available_a":["plan-review","code-review","documentation-sync"],"available_b":["documentation-sync","plan-review","code-review"],"chosen":"plan-review","rejected":"documentation-sync","state_fields_updated":["OrderStableCases += row_id","TrainingPairIds += row_id"],"knn_memory_entry_added":"CandidatePermutationVector(prompt_features=['plan','architecture_review'], stable_chosen='plan-review')","checkpoint_written":"models/skill-selection/common/CandidateOrderLeakageGuardState.json","label":"KEEP_FOR_TRAINING","why":"chosen is stable under the permutation (the prompt means: check the plan for architectural holes)"}
{"row_id":"ss-order-rejected-001","source_ref":"training-data/skill-selection/skill-selection-v1/corpus-snapshot.jsonl#demo-order-002","license_or_private_leg":"repo_common_quarantine","prompt":"проверь план на архитектурные дыры","available_a":["plan-review","code-review"],"available_b":["code-review","plan-review"],"chosen_a":"plan-review","chosen_b":"code-review","wrong_signal":"candidate_position","state_fields_updated":["OrderSensitiveCases += row_id","BlockedFeatures += candidate_position"],"knn_memory_entry_added":"CandidatePermutationVector(order_sensitive=true, changed_only_by_order=true)","checkpoint_written":"models/skill-selection/common/CandidateOrderLeakageGuardState.json as diagnostics only","label":"QUARANTINE_DO_NOT_TRAIN","why":"the decision changes only because of the candidate order (the prompt means: check the plan for architectural holes)"}
{"row_id":"ss-order-quarantine-001","source_ref":"training-data/smart-skills/semantic-quality/skill-selection-training-v1/*#order-leak-demo","license_or_private_leg":"repo_common_quarantine","prompt":"обнови документацию","available_a":["documentation-sync","plan-review"],"chosen":"documentation-sync","source_position_hint":"chosen is always index 0","state_fields_updated":["quarantine_index += row_id only"],"knn_memory_entry_added":"none; leakage row is not nearest-memory training","checkpoint_written":"false for trainable state; row copied to training-data/smart-skills/quarantine/skill-selection-order-leakage.jsonl","label":"QUARANTINE_DO_NOT_TRAIN","why":"the row teaches the position, not the meaning (the prompt means: update the documentation)"}
```

**Affected sets and rebuild/quarantine:** all rows with
`candidate_order_invariant=false` are moved to the quarantine file
`training-data/smart-skills/quarantine/skill-selection-order-leakage.jsonl`.
A rebuild of the train-ready copy is permitted only after a shuffle audit.

**Tests:**

- `CandidateOrderLeakageGuardUnit_DetectsOrderSensitiveDecision`: assertion
  `report.OrderSensitive == true` and `report.BlockedFeatures` contains
  `candidate_position`;
- `SkillSelectionMachine_IgnoresCandidatePositionForSemanticDecision`: assertion
  the same prompt and different permutations give one `SelectedSkillId`;
- `SkillSelectionMachine_DoesNotExportCandidatePositionAsFinalAuthority`:
  the checkpoint contains `candidate_position_role=diagnostics_only`.

**Lifecycle:** load order:
`.xiigen/smart-skills/user/CandidateOrderLeakageGuardState.json` first,
`models/skill-selection/common/CandidateOrderLeakageGuardState.json` second.
If both are absent, the unit returns `HonestUntrainedScaffold`. Backup/export
writes the user state to `.xiigen/backups/smart-skills/`; import/share requires an explicit
user action; continue-training starts from the loaded checkpoint hash.

#### 2. Was `_promptUnderstandingSignals` -> must become `PromptUnderstandingSkillUnit`

**Was:** `Dictionary<string, Dictionary<string,int>>` stores
`skill_id -> prompt_signal -> count`. This is a keyword counter baseline.

**Must become, the exact form of the code:**

```text
43.SmartSkillsDomain/SkillSelection/Units/PromptUnderstandingSkillUnit.cs
  sealed class PromptUnderstandingSkillUnit
    : ILogicalUnit<PromptUnderstandingSkillInput, PromptUnderstandingSkillEvidence>

43.SmartSkillsDomain/SkillSelection/States/PromptUnderstandingSkillUnitState.cs
  sealed record PromptUnderstandingSkillUnitState(
      string UnitId,
      string CheckpointHash,
      IReadOnlyList<string> PromptFeatureVocabulary,
      IReadOnlyList<string> SkillVocabulary,
      float[][] PromptToSkillWeights,
      float[] SkillBias,
      PromptUnderstandingCalibration Calibration,
      IReadOnlyList<PromptUnderstandingKnnExample> KnnMemory,
      IReadOnlyList<string> TrainingPairIds,
      bool SemanticQualityClaimed)

43.SmartSkillsDomain/SkillSelection/Training/SkillSelectionTrainingPipeline.cs
  PromptUnderstandingSkillUnitState UpdatePromptUnderstandingState(
      PromptUnderstandingSkillUnitState current,
      IReadOnlyList<SkillSelectionDpoPair> pairs,
      SkillSelectionLicenseGateResult licenseGate)
```

**Call chain:** `SkillSelectionMachine.RunSelectionAsync(request)` builds
`PromptUnderstandingSkillInput` from normalized prompt, available skills and
skill descriptions, then calls
`PromptUnderstandingSkillUnit.ExecuteAsync(...)`; result contributes evidence,
not final authority by itself.

**Training algorithm:** for every DPO pair prompt features are taken from the chosen and
rejected explanations. For features that supported the chosen skill,
`PromptToSkillWeights[feature][chosenSkill] += learningRate`; for features
that supported the rejected keyword-only match,
`PromptToSkillWeights[feature][rejectedSkill] -= learningRate`. Then
calibration updates the confidence on held-out paraphrases. Exact prompt id,
source file, pair id and candidate order do not get into the feature vocabulary.

**K-NN methods and role:**

```csharp
IReadOnlyList<PromptUnderstandingKnnExample> FindNearestPromptExamples(
    PromptFeatureVector promptVector,
    int k);
PromptUnderstandingSupport ComputePromptKnnSupport(
    PromptFeatureVector promptVector,
    string skillId,
    int k);
```

K-NN shows similar paraphrase examples and confidence support. Exact prompt
replay is forbidden: if the nearest distance equals an exact/source match, the example
is marked `ExactMemoryOnly` and does not take part in the semantic claim.

**DPO and license/source gate:**

- common roots: repo skill descriptions, approved prompt-to-task examples,
  universalized MIT/Apache-2.0 instruction/task examples;
- user roots: `C:/Users/usr01/Documents/xiigen/claude-sessions/user prompts`,
  `sonnet-user-prompts`, user corrections;
- `SkillSelectionLicenseGate.VerifyForCommonLearning(source)` must return
  `Allowed=true` and `License in {MIT, Apache-2.0}` before entry into common.

**Concrete DPO rows:**

```json
{"row_id":"ss-prompt-positive-001","source_ref":"C:/Users/usr01/Documents/xiigen/claude-sessions/user prompts#redacted-plan-review-001","license_or_private_leg":"user_adaptive_private","prompt":"проверь план на архитектурные дыры и дырки в gate","available":["plan-review","generated-code-review","documentation-sync"],"chosen":"plan-review","rejected":"generated-code-review","state_fields_updated":["PromptToSkillWeights['plan_quality_gap']['plan-review'] += lr","PromptToSkillWeights['generated_code']['generated-code-review'] -= lr","KnnMemory += paraphrase example"],"knn_memory_entry_added":"PromptUnderstandingKnnExample(prompt_features=['plan','gate','architecture_hole'], chosen='plan-review')","checkpoint_written":".xiigen/smart-skills/user/PromptUnderstandingSkillUnitState.json","label":"KEEP_FOR_TRAINING","why":"the prompt asks to check the plan, not the code that is already generated (it means: check the plan for architectural holes and gaps in the gate)"}
{"row_id":"ss-prompt-rejected-001","source_ref":"training-data/smart-skills/semantic-quality/skill-selection-training-v1/prompt-review-nearmiss-demo","license_or_private_leg":"repo_common","prompt":"review generated class for silent failure","available":["generated-code-review","plan-review"],"chosen":"generated-code-review","rejected":"plan-review","wrong_signal":"keyword review -> plan-review","state_fields_updated":["PromptToSkillWeights['generated_class']['generated-code-review'] += lr","PromptToSkillWeights['review_keyword']['plan-review'] -= lr"],"knn_memory_entry_added":"PromptUnderstandingKnnExample(prompt_features=['generated_class','silent_failure'], chosen='generated-code-review')","checkpoint_written":"models/skill-selection/common/PromptUnderstandingSkillUnitState.json","label":"KEEP_FOR_TRAINING","why":"the word review must not automatically select plan-review"}
{"row_id":"ss-prompt-quarantine-001","source_ref":"C:/Projects/llm_mvp_core/docs/plans/X.md#local-path-demo","license_or_private_leg":"user_adaptive_or_evidence_only","prompt":"как в файле C:/Projects/llm_mvp_core/docs/plans/X.md","chosen":"plan-review","rejected":"documentation-sync","state_fields_updated":["quarantine_index += row_id only"],"knn_memory_entry_added":"none; exact local path is forbidden prompt feature","checkpoint_written":"false for common; optional user-adaptive quarantine log only","label":"QUARANTINE_DO_NOT_TRAIN","why":"the answer can be guessed by the local path/source id (the prompt means: as in the file with this path)"}
```

**Affected sets and rebuild/quarantine:** rows from user prompts with private paths
go only into the user-adaptive checkpoint. The common rebuild removes local paths,
source ids, pair ids, exact prompt hashes and keeps only the universal prompt
meaning.

**Tests:**

- `PromptUnderstandingSkillUnit_SelectsPlanReviewForArchitecturePlanPrompt`:
  assertion chosen evidence top skill is `plan-review`;
- `PromptUnderstandingSkillUnit_DoesNotUseExactPromptIdAsFeature`: assertion
  exported vocabulary does not contain `source_id`, `prompt_hash`, local path;
- `PromptUnderstandingSkillUnit_ParaphraseKeepsSkillStable`: paraphrases of
  same plan-review request keep same top skill.

**Lifecycle:** user checkpoint
`.xiigen/smart-skills/user/PromptUnderstandingSkillUnitState.json` loads first;
common checkpoint `models/skill-selection/common/PromptUnderstandingSkillUnitState.json`
loads second; backup/export/import/share preserve `TrainingPairIds` and
license provenance; continue-training starts from `CheckpointHash`, not empty
weights.

#### 3. Was `_taskUnderstandingSignals` -> must become `TaskUnderstandingSkillUnit`

**Was:** `Dictionary<string, Dictionary<string,int>>` stores
`skill_id -> task_signal -> count`. This is a counter of task labels, not an understanding
of the boundary of the task.

**Must become, the exact form of the code:**

```text
43.SmartSkillsDomain/SkillSelection/Units/TaskUnderstandingSkillUnit.cs
  sealed class TaskUnderstandingSkillUnit
    : ILogicalUnit<TaskUnderstandingSkillInput, TaskUnderstandingSkillEvidence>

43.SmartSkillsDomain/SkillSelection/States/TaskUnderstandingSkillUnitState.cs
  sealed record TaskUnderstandingSkillUnitState(
      string UnitId,
      string CheckpointHash,
      IReadOnlyList<string> TaskKindVocabulary,
      IReadOnlyList<string> DeliverableVocabulary,
      IReadOnlyList<string> RiskFlagVocabulary,
      IReadOnlyList<string> SkillVocabulary,
      float[][] TaskToSkillWeights,
      TaskUnderstandingCalibration Calibration,
      IReadOnlyList<TaskUnderstandingKnnExample> KnnMemory,
      IReadOnlyList<string> TrainingPairIds,
      bool SemanticQualityClaimed)

43.SmartSkillsDomain/SkillSelection/Training/SkillSelectionTrainingPipeline.cs
  TaskUnderstandingSkillUnitState UpdateTaskUnderstandingState(
      TaskUnderstandingSkillUnitState current,
      IReadOnlyList<SkillSelectionDpoPair> pairs,
      SkillSelectionLicenseGateResult licenseGate)
```

**Call chain:** `PromptToTaskMachine` produces `StructuredTaskContract`;
`SkillSelectionMachine` passes it to
`TaskUnderstandingSkillUnit.ExecuteAsync(...)`; evidence says which skill fits
task kind, deliverable and risk flags.

**Training algorithm:** for each DPO pair parse `task_kind`,
`requested_artifact_type`, `risk_flags`, `deliverable_scope`. Chosen skill
gets a positive update for `(task_kind, deliverable, risk)` features; the rejected
skill gets a negative update when it matches a neighbouring but wrong task
boundary. Project file paths and execution recipes are stripped before common.

**K-NN methods and role:**

```csharp
IReadOnlyList<TaskUnderstandingKnnExample> FindNearestTaskExamples(
    TaskFeatureVector taskVector,
    int k);
double ComputeTaskBoundarySimilarity(
    TaskFeatureVector left,
    TaskFeatureVector right);
```

K-NN gives near-miss examples: a similar task boundary, but another right skill.
It does not replace the classifier.

**DPO and license/source gate:**

- source roots: approved orchestration plans, prompt-to-task DPO pairs,
  `C:/Users/usr01/Documents/xiigen/sonnet local - analyzes/`,
  skill library descriptions;
- external common rows only MIT/Apache-2.0 and universalized;
- rows with local repo path stay adaptive-only unless transformed to universal
  task shape.

**Concrete DPO rows:**

```json
{"row_id":"ss-task-positive-001","source_ref":"training-data/smart-skills/semantic-quality/skill-selection-training-v1/task-review-demo","license_or_private_leg":"repo_common","task_kind":"plan_review","requested_artifact":"findings_only","prompt":"review governance changes, no edits","chosen":"plan-review","rejected":"implementation-integrity","state_fields_updated":["TaskToSkillWeights['plan_review']['plan-review'] += lr","TaskToSkillWeights['code_integrity']['implementation-integrity'] -= lr"],"knn_memory_entry_added":"TaskUnderstandingKnnExample(task_kind='plan_review', artifact='findings_only', chosen='plan-review')","checkpoint_written":"models/skill-selection/common/TaskUnderstandingSkillUnitState.json","label":"KEEP_FOR_TRAINING","why":"artifact is review findings, not code integrity execution"}
{"row_id":"ss-task-rejected-001","source_ref":"training-data/smart-skills/semantic-quality/skill-selection-training-v1/task-code-repair-demo","license_or_private_leg":"repo_common","task_kind":"code_repair","requested_artifact":"production_code_change","prompt":"fix failing parser and add test","chosen":"implementation-integrity","rejected":"documentation-sync","wrong_signal":"task mentions fix but docs-only selected","state_fields_updated":["TaskToSkillWeights['code_repair']['implementation-integrity'] += lr","TaskToSkillWeights['documentation_only']['documentation-sync'] -= lr"],"knn_memory_entry_added":"TaskUnderstandingKnnExample(task_kind='code_repair', chosen='implementation-integrity')","checkpoint_written":"models/skill-selection/common/TaskUnderstandingSkillUnitState.json","label":"KEEP_FOR_TRAINING","why":"task requires code repair, docs alone are wrong"}
{"row_id":"ss-task-quarantine-001","source_ref":"C:/Projects/llm_mvp_core/private-plan.md#path-leak-demo","license_or_private_leg":"evidence_only","task_kind":"unknown","source_file":"C:/Projects/llm_mvp_core/private-plan.md","chosen":"plan-review","state_fields_updated":["quarantine_index += row_id only"],"knn_memory_entry_added":"none; source_file is forbidden task feature","checkpoint_written":"false","label":"QUARANTINE_DO_NOT_TRAIN","why":"chosen can be inferred from file/path source instead of task semantics"}
```

**Affected sets and rebuild/quarantine:** `prompt-to-task` rows feed this unit
only after `StructuredTaskContract` is present. Any row missing task kind,
deliverable and risk flags goes to
`training-data/smart-skills/quarantine/task-understanding-missing-contract.jsonl`.

**Tests:**

- `TaskUnderstandingSkillUnit_DistinguishesReviewFromRepair`: same domain,
  different artifact type selects different skill;
- `TaskUnderstandingSkillUnit_RejectsPathBasedCommonFeature`: common vocabulary
  lacks local paths;
- `TaskUnderstandingSkillUnit_NearMissDoesNotCollapseToKeyword`: near-miss
  plan-review vs generated-code-review keeps correct boundary.

**Lifecycle:** user task state loads from
`.xiigen/smart-skills/user/TaskUnderstandingSkillUnitState.json`; common state
loads from `models/skill-selection/common/TaskUnderstandingSkillUnitState.json`;
backup/export/import/share keep `TaskKindVocabulary` and source license refs;
continue-training uses previous calibration and appends new pair ids.

#### 4. Was `_promptContextSignals` -> must become `PromptContextSkillSelectionUnit`

**Was:** `Dictionary<string, Dictionary<string,int>>` stores
`skill_id -> prompt/context_signal -> count`, and a private scorer sums the prompt
score and the context score.

**Must become, the exact form of the code:**

```text
43.SmartSkillsDomain/SkillSelection/Units/PromptContextSkillSelectionUnit.cs
  sealed class PromptContextSkillSelectionUnit
    : ILogicalUnit<PromptContextSkillInput, PromptContextSkillEvidence>

43.SmartSkillsDomain/SkillSelection/States/PromptContextSkillSelectionUnitState.cs
  sealed record PromptContextSkillSelectionUnitState(
      string UnitId,
      string CheckpointHash,
      IReadOnlyList<string> PromptFeatureVocabulary,
      IReadOnlyList<string> ContextFeatureVocabulary,
      IReadOnlyList<string> SkillVocabulary,
      float[][] PromptWeights,
      float[][] ContextWeights,
      float[] BiasVector,
      PromptContextCalibration Calibration,
      IReadOnlyList<PromptContextKnnExample> KnnMemory,
      IReadOnlyList<string> TrainingPairIds,
      bool SemanticQualityClaimed)

43.SmartSkillsDomain/SkillSelection/Training/SkillSelectionTrainingPipeline.cs
  PromptContextSkillSelectionUnitState UpdatePromptContextState(
      PromptContextSkillSelectionUnitState current,
      IReadOnlyList<SkillSelectionDpoPair> pairs,
      SkillSelectionLicenseGateResult licenseGate)
```

**Call chain:** `SkillSelectionMachine.RunSelectionAsync(request)` builds
`PromptContextSkillInput` from prompt, current repo/task context, active mode,
artifact type and available skills. `PromptContextSkillSelectionUnit` returns
evidence with prompt contribution, context contribution and explanation.

**Training algorithm:** chosen/rejected pair must contain same or similar prompt
with context delta. Update prompt weights only for prompt meaning; update
context weights only for context features that actually changed correct skill.
If context is missing, unit lowers confidence instead of inventing certainty.

**K-NN methods and role:**

```csharp
IReadOnlyList<PromptContextKnnExample> FindNearestPromptContextExamples(
    PromptFeatureVector promptVector,
    ContextFeatureVector contextVector,
    int k);
PromptContextSupport ComputePromptContextSupport(
    PromptFeatureVector promptVector,
    ContextFeatureVector contextVector,
    string skillId,
    int k);
```

K-NN supports context-sensitive cases. It cannot use candidate index, source id
or exact prompt hash as a similarity shortcut.

**DPO and license/source gate:**

- source roots: plan-review/code-review/documentation context examples,
  current session context ledgers, user adaptive corrections;
- external common rows only MIT/Apache-2.0 workflow/planning examples after
  `SkillSelectionLicenseGate.VerifyForCommonLearning`;
- private session context stays user-adaptive.

**Concrete DPO rows:**

```json
{"row_id":"ss-context-positive-001","source_ref":"C:/Users/usr01/Documents/xiigen/claude-sessions/user prompts#redacted-context-review-001","license_or_private_leg":"user_adaptive_private","prompt":"проверь это","context":"artifact=plan; mode=review-only; no edits","chosen":"plan-review","rejected":"implementation-integrity","state_fields_updated":["ContextWeights['artifact_plan']['plan-review'] += lr","ContextWeights['changed_code']['implementation-integrity'] -= lr","Calibration.context_required += 1"],"knn_memory_entry_added":"PromptContextKnnExample(prompt='проверь это', context_features=['artifact_plan','review_only'], chosen='plan-review')","checkpoint_written":".xiigen/smart-skills/user/PromptContextSkillSelectionUnitState.json","label":"KEEP_FOR_TRAINING","why":"the context says review-only plan (the prompt means: check this)"}
{"row_id":"ss-context-rejected-001","source_ref":"training-data/smart-skills/semantic-quality/skill-selection-training-v1/context-code-review-demo","license_or_private_leg":"repo_common","prompt":"проверь это","context":"artifact=changed C# files; generated code review required","chosen":"generated-code-review","rejected":"plan-review","wrong_signal":"prompt-only short text ignored context","state_fields_updated":["ContextWeights['changed_code']['generated-code-review'] += lr","PromptWeights['check_this']['plan-review'] -= lr when context disagrees"],"knn_memory_entry_added":"PromptContextKnnExample(context_features=['changed_code','generated_code_review_required'], chosen='generated-code-review')","checkpoint_written":"models/skill-selection/common/PromptContextSkillSelectionUnitState.json","label":"KEEP_FOR_TRAINING","why":"the same short prompt changes the skill because of the context (the prompt means: check this)"}
{"row_id":"ss-context-quarantine-001","source_ref":"training-data/smart-skills/semantic-quality/skill-selection-training-v1/context-shortcut-demo","license_or_private_leg":"repo_common_quarantine","prompt":"проверь это","context":"source_row_id=SS-42; chosen_skill_index=0","chosen":"plan-review","state_fields_updated":["quarantine_index += row_id only"],"knn_memory_entry_added":"none; source_row_id/chosen_skill_index forbidden","checkpoint_written":"false for trainable state","label":"QUARANTINE_DO_NOT_TRAIN","why":"the context contains a shortcut, not the meaning (the prompt means: check this)"}
```

**Affected sets and rebuild/quarantine:** rows without an explicit `context_features`
must not be used to train this unit. They go to
`training-data/smart-skills/quarantine/prompt-context-missing-context.jsonl`
or are used only as prompt-understanding material.

**Tests:**

- `PromptContextSkillSelectionUnit_ContextSwitchChangesSkill`: same prompt,
  different context changes top evidence as expected;
- `PromptContextSkillSelectionUnit_PromptOnlyReturnsLowConfidenceWhenAmbiguous`;
- `PromptContextSkillSelectionUnit_DoesNotUseCandidatePositionOrSourceId`.

**Lifecycle:** load
`.xiigen/smart-skills/user/PromptContextSkillSelectionUnitState.json` first,
`models/skill-selection/common/PromptContextSkillSelectionUnitState.json`
second; export/import includes context vocabulary, calibration and license
refs; share requires user action; continue-training appends new context rows
without erasing old calibration.

#### 5. Was `_intermediateChecksSignals` -> must become `IntermediateChecksSkillUnit`

**Was:** `Dictionary<string, Dictionary<string,int>>` stores
`skill_id -> intermediate_check_signal -> count`. This does not explain which
review/check finding requires which skill.

**Must become, the exact form of the code:**

```text
43.SmartSkillsDomain/SkillSelection/Units/IntermediateChecksSkillUnit.cs
  sealed class IntermediateChecksSkillUnit
    : ILogicalUnit<IntermediateChecksSkillInput, IntermediateChecksEvidence>

43.SmartSkillsDomain/SkillSelection/States/IntermediateChecksUnitState.cs
  sealed record IntermediateChecksUnitState(
      string UnitId,
      string CheckpointHash,
      IReadOnlyList<string> CheckFeatureVocabulary,
      IReadOnlyList<string> SkillVocabulary,
      float[][] CheckToSkillWeights,
      IntermediateChecksCalibration Calibration,
      IReadOnlyList<IntermediateChecksKnnExample> KnnMemory,
      IReadOnlyList<string> TrainingPairIds,
      bool SemanticQualityClaimed)

43.SmartSkillsDomain/SkillSelection/Training/SkillSelectionTrainingPipeline.cs
  IntermediateChecksUnitState UpdateIntermediateChecksState(
      IntermediateChecksUnitState current,
      IReadOnlyList<SkillSelectionDpoPair> pairs,
      SkillSelectionLicenseGateResult licenseGate)
```

**Call chain:** after first-pass prompt/task/context evidence,
`SkillSelectionMachine` passes current findings to
`IntermediateChecksSkillUnit.ExecuteAsync(...)`; unit can add required skills
or raise confidence for a skill, but `SkillSelectionEvidenceArbiter` still
checks no source/path shortcut is used.

**Training algorithm:** each DPO row includes `intermediate_findings`.
For finding features that require a skill, update `CheckToSkillWeights` toward
chosen. For rejected rows that ignore required finding or add unrelated skill,
apply negative update. Findings are normalized to universal labels:
`documentation_drift`, `test_scope_gap`, `plan_part_a_missing`,
`hidden_determinism`, not exact file paths.

**K-NN methods and role:**

```csharp
IReadOnlyList<IntermediateChecksKnnExample> FindNearestCheckExamples(
    CheckFeatureVector checkVector,
    int k);
IntermediateChecksSupport ComputeCheckSupport(
    CheckFeatureVector checkVector,
    string skillId,
    int k);
```

K-NN explains which previous findings were similar. It cannot decide from
reviewer name, comment id, file path or source row id.

**DPO and license/source gate:**

- source roots: plan-review findings, code-review findings, documentation drift
  findings, dashboard QA findings, DPO-quality review findings;
- common rows require universalized finding labels and MIT/Apache-2.0 license
  for external examples;
- project/user review packets stay adaptive-only unless sanitized.

**Concrete DPO rows:**

```json
{"row_id":"ss-check-positive-001","source_ref":"docs/plans/API-DASHBOARD-STATE.json#documentation-drift-demo","license_or_private_leg":"repo_common","intermediate_findings":["documentation_drift"],"current_task":"code slice accepted but public docs stale","chosen":"documentation-sync","rejected":"generated-code-review","state_fields_updated":["CheckToSkillWeights['documentation_drift']['documentation-sync'] += lr","CheckToSkillWeights['generated_code_review']['generated-code-review'] -= lr"],"knn_memory_entry_added":"IntermediateChecksKnnExample(check_features=['documentation_drift'], chosen='documentation-sync')","checkpoint_written":"models/skill-selection/common/IntermediateChecksUnitState.json","label":"KEEP_FOR_TRAINING","why":"finding requires docs sync skill"}
{"row_id":"ss-check-rejected-001","source_ref":"docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v1.md#hidden-determinism-demo","license_or_private_leg":"repo_common","intermediate_findings":["hidden_determinism"],"current_task":"semantic claim uses dictionary counter","chosen":"trainable-architecture-decision","rejected":"test-integrity","wrong_signal":"test focus before architecture classification","state_fields_updated":["CheckToSkillWeights['hidden_determinism']['trainable-architecture-decision'] += lr","CheckToSkillWeights['test_gap']['test-integrity'] -= lr"],"knn_memory_entry_added":"IntermediateChecksKnnExample(check_features=['hidden_determinism'], chosen='trainable-architecture-decision')","checkpoint_written":"models/skill-selection/common/IntermediateChecksUnitState.json","label":"KEEP_FOR_TRAINING","why":"finding requires architecture classification before tests"}
{"row_id":"ss-check-quarantine-001","source_ref":"private-review-comment#123456","license_or_private_leg":"evidence_only","intermediate_findings":["comment_id=123456","file=C:/Projects/private/foo.cs"],"chosen":"code-examination","state_fields_updated":["quarantine_index += row_id only"],"knn_memory_entry_added":"none; comment id/file path are forbidden check features","checkpoint_written":"false","label":"QUARANTINE_DO_NOT_TRAIN","why":"finding signal is source/comment identity, not universal check semantics"}
```

**Affected sets and rebuild/quarantine:** review-derived rows must be rebuilt
with normalized finding labels. Any row where chosen skill can be inferred from
review file path, reviewer id, comment id or source row id goes to
`training-data/smart-skills/quarantine/intermediate-checks-source-leakage.jsonl`.

**Tests:**

- `IntermediateChecksSkillUnit_DocumentationDriftSelectsDocumentationSync`;
- `IntermediateChecksSkillUnit_HiddenDeterminismSelectsTrainableArchitectureDecision`;
- `IntermediateChecksSkillUnit_DoesNotLearnCommentIdOrFilePath`;
- `IntermediateChecksSkillUnit_ContinueTrainingPreservesExistingFindings`.

**Lifecycle:** load
`.xiigen/smart-skills/user/IntermediateChecksUnitState.json` first,
`models/skill-selection/common/IntermediateChecksUnitState.json` second.
Backup/export/import/share preserve normalized labels, source-license refs and
pair ids. Continue-training starts from loaded `CheckToSkillWeights` and
calibration; it must not rebuild from zero or overwrite user corrections with
repo/common updates.

#### Common lifecycle acceptance for the five rows

`SkillSelectionMachine` is acceptable only when manifest/report can show:

```text
load_order=user_cache_then_repo_common
user_cache_path=.xiigen/smart-skills/user/<unit-state>.json
repo_common_path=models/skill-selection/common/<unit-state>.json
backup_path=.xiigen/backups/smart-skills/<timestamp>/<unit-state>.json
export_method=SkillSelectionModelExporter.ExportUnitStateAsync
import_method=SkillSelectionModelImporter.ImportUnitStateAsync
share_method=SkillSelectionUserStateSharePackage.CreateAsync
continue_training_method=SkillSelectionTrainingPipeline.Update<StateName>
checkpoint_continuity_assertion=new_checkpoint.ParentCheckpointHash == loaded.CheckpointHash
common_license_gate=MIT_or_Apache_2_0_only
```

#### Why this is not just prompt/spec

This section is a fail if the review finds any of the following:

- the row says only "create schema" without class/file/record/method names;
- the row says only "chosen/rejected/quarantine" without a filled-in JSON example;
- the row does not name the `Update*State` algorithm and what weights/cases change;
- the row does not name the K-NN method signature and says only "use K-NN";
- the row does not separate common MIT/Apache-2.0 material and user-adaptive material;
- the row does not name exact test names and assertions;
- the row does not describe load user/cache first, repo/common second, backup, export,
  import, share and continue-training from checkpoint.

The full section: `43.SmartSkillsDomain/SkillSelectionMachine.cs:64-85`.

Then the runtime goes along a chain of private decision methods:

```csharp
var promptContextDecision = TryDecideWithPromptContext(request);
...
var promptUnderstandingDecision = TryDecideWithPromptUnderstanding(request);
...
if (_candidatePositionWeights.Count == 0 || request.AvailableSkillIds.Count == 0)
```

Section: `43.SmartSkillsDomain/SkillSelectionMachine.cs:116-162`.

The candidate-position training looks like this:

```csharp
_candidatePositionWeights[index.Value] = _candidatePositionWeights.GetValueOrDefault(index.Value) + 1;
```

Section: `43.SmartSkillsDomain/SkillSelectionMachine.cs:574-581`.

### Concrete repair for `_candidatePositionWeights`

#### As it is now

The line:

```csharp
private readonly Dictionary<int, int> _candidatePositionWeights = new();
```

creates a memory of the form:

```text
candidate position -> how many times the skill at this position was chosen
```

For example, if the right skill often stood first in the training rows, the model
can learn not the meaning of the task but the rule:

```text
if not sure, select the skill at position 0
```

This is not semantic skill selection. This is order leakage: a signal about the order of the list
of candidates, not about the task of the user.

#### As it must be

`_candidatePositionWeights` must not take part in the final skill selection.

There are two permissible target states:

1. **Minimal repair:** remove candidate-position from the final decision path and
   leave the old values only as diagnostics/provenance in the checkpoint.
   Then the report honestly writes:

   ```text
   candidate_position_final_authority=false
   candidate_position_role=diagnostics_only
   semantic_quality_claimed=false
   ```

2. **The best repair of the first permissible level:** make a separate
   `ILogicalUnit`:

   ```text
   CandidateOrderLeakageGuardUnit
     input: SkillSelectionRequest + candidate permutations
     output: CandidateOrderLeakageReport
   ```

   This unit does not select skills. It learns and checks whether the selection depends on
   the order of the candidates.

#### The algorithm of the new `CandidateOrderLeakageGuardUnit`

1. Take `SkillSelectionRequest` (the prompt means: the plan has to be checked for architectural holes):

   ```text
   prompt="нужно проверить план на архитектурные дыры"
   AvailableSkillIds=[
     "plan-review",
     "code-review",
     "documentation-sync"
   ]
   ```

2. Build at least two permutations of the same list:

   ```text
   A=[plan-review, code-review, documentation-sync]
   B=[documentation-sync, plan-review, code-review]
   ```

3. Run the main semantic/context selector on A and B.

4. Compare the result:

   ```text
   A -> plan-review
   B -> plan-review
   ```

   This is good: the selection is stable, therefore the order does not control the decision.

5. If the result changes only because of the order:

   ```text
   A -> plan-review
   B -> documentation-sync
   ```

   the unit returns:

   ```text
   order_sensitive=true
   must_suppress_position_features=true
   unsafe_features=["candidate_position"]
   ```

6. `SkillSelectionMachine` in such a case must recompute the decision without
   candidate-position features or return an honest degraded result, but not
   pass off a positional selection as a semantic answer.

#### How this must look in code at the level of the architecture

Not as a new “scorer pattern” but as a permitted unit:

```csharp
public sealed class CandidateOrderLeakageGuardUnit
    : ILogicalUnit<SkillSelectionRequest, CandidateOrderLeakageReport>
```

And the main path must be like this:

```text
SkillSelectionMachine
  -> PromptContextSkillSelectionUnit selects by meaning/context signals
  -> CandidateOrderLeakageGuardUnit checks the permutations of the candidates
  -> if order_sensitive=false, the decision may be returned
  -> if order_sensitive=true, the positional features are blocked and the decision is recomputed
```

That is, candidate-position is no longer a “teacher of skill selection”. It becomes
a guard/debug signal that protects the model from wrong training.

#### Which sets are affected and how to repair them

| Set / asset | How it can break the training now | How to repair it |
|---|---|---|
| `models/skill-selection/skill-selection-v1/skill-selection-v1-checkpoint.json` | It can store `candidate_position_weights` next to the learned state, and this looks like a trained model. | Move candidate-position into a diagnostics/provenance section or remove it from the importable final-authority state. The manifest must write `candidate_position_role=diagnostics_only`. |
| `training-data/skill-selection/skill-selection-v1/corpus-snapshot.jsonl` | If the chosen skill always stands at one position, the row teaches the order, not the meaning. | Add a permutation audit. A row is train-ready only if the chosen skill stays the same under 2-3 permutations of the candidates. |
| `training-data/smart-skills/semantic-quality/skill-selection-training-v1/skill-selection-q5-04r-semantic-training.jsonl` | It must not be promoted to train-ready if rejected/chosen differ by candidate order or source position. | For every row create a check: `candidate_order_invariant=true`. If false -> `QUARANTINE_DO_NOT_TRAIN` or rewrite the row with stable candidate permutations. |
| `training-data/smart-skills/semantic-quality/skill-selection-inventory-v1/skill-inventory.jsonl` | The inventory can set the order of the skills as a side signal. | Use only as a reference source; when creating DPO shuffle the order and check that the label does not depend on the position. |
| `artifacts/metric-honesty/SS-*.json` | They already honestly record `candidate_position_final_authority=false`; this has to be kept and extended. | Add the fields `candidate_order_permutation_checked`, `order_sensitive_case_count`, `position_features_blocked`. |

#### Which tests are affected and how to repair them

| Test | What it must check |
|---|---|
| `SkillSelectionMachine_IgnoresCandidatePositionForSemanticDecision` | One prompt, one set of skills, different orders. SelectedSkillIds are the same. |
| `CandidateOrderLeakageGuardUnit_DetectsOrderSensitiveDecision` | A special synthetic baseline changes the selection under a permutation; the guard returns `order_sensitive=true`. |
| `SkillSelectionMachine_DoesNotExportCandidatePositionAsFinalAuthority` | Export/checkpoint/manifest do not let the candidate-position section claim final authority. |
| `SkillSelectionMachine_FreshLoadDoesNotUseCandidatePositionAuthority` | After the import of a checkpoint the positional weights do not begin to select the skill. |
| `SkillSelectionDpoRows_RequireCandidateOrderInvariant` | The DPO/material-quality gate rejects rows where chosen changes because of the order of the candidates. |

#### Was -> must be, precisely for this line

| It was | It must be |
|---|---|
| `Dictionary<int,int>` learns the position of the candidate and can potentially influence the selection. | The position does not take part in the semantic decision. It is either diagnostics-only or an input to `CandidateOrderLeakageGuardUnit`. |
| “The right skill is often at position 0” can become a decision signal. | “The right skill is stable under a permutation of the candidates” becomes a mandatory gate for a train-ready row. |
| The repair sounds like “provenance-only”. | The repair describes a concrete algorithm: permutation check -> leakage report -> suppress position features -> semantic selector without candidate index. |

### Concrete replacement of all dictionaries of SkillSelectionMachine

The question “what must there be instead of `Dictionary<string, Dictionary<string,int>>`” is not solved by one new word, “unit”.
One real trainable `ILogicalUnit` is needed for every semantic dictionary. Every unit gets
a typed trained state, its own source of training, its own DPO pairs, its own K-NN (K-Nearest Neighbours)
role and its own tests.

#### 1. `_candidatePositionWeights`

**Now:**

```csharp
private readonly Dictionary<int, int> _candidatePositionWeights = new();
```

**What it computes:** the position of the candidate in the list -> how many times the skill at this position was chosen.

**Problem:** the position in the list is not the meaning of the task. If it influences the selection, the model learns the order
of the array, not which skill is needed.

**Must be:**

```text
CandidateOrderLeakageGuardUnit
input: SkillSelectionRequest + candidate permutations
output: CandidateOrderLeakageReport
typed state: CandidateOrderLeakageGuardState
```

**Algorithm:** the unit builds 2-3 permutations of one and the same list of skills, runs the semantic selector
on every permutation and checks whether the selected skill changed only because of the order. If it changed,
the unit returns `order_sensitive=true`, blocks the feature `candidate_position` and does not let such a decision
be a semantic answer.

**K-NN role:** only diagnostics/support. It may store the nearest order-sensitive cases for an explanation,
but it must not select a skill through the nearest candidate position.

**DPO pairs:** one and the same prompt + one and the same set of skills in different orders. Chosen must be
stable. If chosen changes with the permutation, the row goes to quarantine.

**Tests:** permutation invariance; no-position-authority after fresh-load; export/import does not save
candidate-position as final authority.

#### 2. `_promptUnderstandingSignals`

**Now:**

```csharp
private readonly Dictionary<string, Dictionary<string, int>> _promptUnderstandingSignals = new(StringComparer.Ordinal);
```

**What it computes:** skill -> prompt-signal -> integer weight.

**Problem:** this is a baseline counter. It can be a useful memory, but by itself it is not
a typed trainable unit and easily turns into a keyword-to-skill lookup.

**Must be:**

```text
PromptUnderstandingSkillUnit
input: normalized user prompt + available skills
output: PromptUnderstandingSkillEvidence
typed state: PromptUnderstandingSkillUnitState
```

**Typed state instead of a dictionary:** `FeatureVocabulary`, `SkillVocabulary`, `WeightMatrix`, `BiasVector`,
`Calibration`, `KnnMemory`, `TrainingProvenance`. Inside `WeightMatrix` a matrix/array can be
physically stored, but architecturally this is a named trained state, not a free nested dictionary.

**Training algorithm:** from DPO pairs prompt paraphrase -> chosen skill / rejected skill. The unit updates
the weights of the features that distinguish a right understanding of the prompt from a similar wrong understanding.

**K-NN methods:** `FindNearestPromptExamples(vector, k)` and `ComputeKnnSupport(...)`. K-NN explains
which similar prompt examples support the decision, but it must not be an exact prompt replay.

**Sources of training:** real user prompts from `C:/Users/usr01/Documents/xiigen/claude-sessions/user prompts`,
`sonnet-user-prompts`, skill descriptions from the repo, approved prompt-to-task examples. To the common part one may
add external MIT/Apache-2.0 sources with tasks/instructions/issue examples; private user prompts
go into the user-adaptive leg.

**DPO pairs:** chosen selects the skill by the meaning of the prompt; rejected selects a plausible but wrong skill
because of a superficial keyword match.

**Tests:** paraphrase stability; no exact prompt/source id leakage; ablation on the prompt-understanding unit;
fresh-load keeps the decision without retrain-from-zero.

#### 3. `_taskUnderstandingSignals`

**Now:**

```csharp
private readonly Dictionary<string, Dictionary<string, int>> _taskUnderstandingSignals = new(StringComparer.Ordinal);
```

**What it computes:** skill -> task-signal -> integer weight.

**Problem:** the task boundary is replaced by a count of tokens. This does not show that the model understood the type of the task.

**Must be:**

```text
TaskUnderstandingSkillUnit
input: StructuredTaskContract + available skills
output: TaskUnderstandingSkillEvidence
typed state: TaskUnderstandingSkillUnitState
```

**Typed state:** `TaskFeatureVocabulary`, `TaskKindVocabulary`, `SkillVocabulary`, `TaskToSkillWeights`,
`Calibration`, `KnnMemory`, `TrainingProvenance`.

**Training algorithm:** takes the structured task from PromptToTask and learns which skill is needed for task kind,
constraints, deliverables, risk flags. The update comes from DPO pairs where rejected errs precisely
in the boundary of the task.

**K-NN methods:** `FindNearestTaskExamples(taskVector, k)`, `ComputeTaskSimilarity(...)`.

**Sources of training:** approved orchestration plans, prompt-to-task DPO strategy, new analyses from
`sonnet local - analyzes`, skill library. External common sources are admitted only with a MIT/Apache-2.0
license and after universalization, so as not to teach project file paths/code execution recipes.

**DPO pairs:** same/similar prompt, but chosen determines the task correctly; rejected selects a skill for
a neighbouring task, for example code-review instead of plan-review.

**Tests:** near-miss task boundary; task paraphrase; no project path/source leakage; ablation.

#### 4. `_promptContextSignals`

**Now:**

```csharp
private readonly Dictionary<string, Dictionary<string, int>> _promptContextSignals = new(StringComparer.Ordinal);
```

**What it computes:** skill -> prompt/context-signal -> integer weight; then `TryDecideWithPromptContext`
sums the weights.

**Problem:** this is a learned count/linear baseline, not a proof of semantic context selection.

**Must be:**

```text
PromptContextSkillSelectionUnit
input: prompt features + task/context features + available skills
output: PromptContextSkillEvidence
typed state: PromptContextSkillSelectionUnitState
```

**Typed state:** `PromptFeatureVocabulary`, `ContextFeatureVocabulary`, `SkillVocabulary`,
`PromptWeights`, `ContextWeights`, `BiasVector`, `Calibration`, `KnnMemory`, `TrainingProvenance`.

**Training algorithm:** learns the cases where one prompt without context is ambiguous and the context changes the right
skill. For example “проверь план” (check the plan) with the context “architectural completeness” -> plan-review; with the context “the code is already
changed” -> code-review + implementation-integrity.

**K-NN methods:** `FindNearestPromptContextExamples(promptVector, contextVector, k)` and
`ComputePromptContextSupport(...)`.

**DPO pairs:** same prompt with different context. Chosen changes with the context, rejected ignores the context
and selects a general skill.

**Tests:** context-switch changes the decision; prompt-only is insufficient; no candidate position; no source id;
fresh-load + continue-training.

#### 5. `_intermediateChecksSignals`

**Now:**

```csharp
private readonly Dictionary<string, Dictionary<string, int>> _intermediateChecksSignals = new(StringComparer.Ordinal);
```

**What it computes:** skill -> signal from intermediate checks -> integer weight.

**Problem:** a review/check finding can require a new skill, but the dictionary does not explain precisely which
check led to which decision and how to check this.

**Must be:**

```text
IntermediateChecksSkillUnit
input: intermediate review/check findings + current task + available skills
output: IntermediateChecksEvidence
typed state: IntermediateChecksUnitState
```

**Typed state:** `CheckFeatureVocabulary`, `SkillVocabulary`, `CheckToSkillWeights`, `KnnMemory`,
`Calibration`, `TrainingProvenance`.

**Training algorithm:** learns the pairs “intermediate gap found -> which additional skill is needed”.
For example, if the review found documentation drift, chosen adds documentation-sync; rejected does not add it.

**K-NN methods:** `FindNearestCheckExamples(checkVector, k)` and `ComputeCheckSupport(...)`.

**Sources of training:** plan-review findings, code-review findings, dashboard QA findings, DPO quality reviews,
problem-with-authority examples. Private project/user cases go into the adaptive leg; the common leg gets only
universalized rows.

**DPO pairs:** same task with intermediate finding present vs absent. Chosen includes the skill required by the finding;
rejected omits it.

**Tests:** intermediate finding selects required skill; no source id leakage; ablation; the dashboard/API scenario
shows which check added which skill.

#### Common lifecycle for all five units

Every replacement unit must have one and the same life cycle:

```text
1. Load user/cache checkpoint first.
2. If user state is absent, load repo/common checkpoint.
3. If both are absent, return honest untrained/scaffold status.
4. Export/import/backup/share user state without mixing it into common state.
5. Continue training from the loaded checkpoint, not from zero.
6. Save manifest/checkpoint/locator/report with semantic_quality_claimed=false until held-out + ablation pass.
```

This means: “create `ILogicalUnit`” is not enough. The unit must be able to live as a model: to be loaded, saved,
transferred, to continue the training and to say honestly if it is still a baseline.

#### Implementation-ready plan for replacing the five fields of `SkillSelectionMachine.cs:64-85`

This section fixes not a "direction" but a concrete decision. The executor must not
invent by itself what to replace the dictionaries with. It must implement or
plan exactly such unit/state/test rows, or explicitly return an architecture
review if a better name with the same structure is found in the code.

##### Was: one class holds five different meanings in raw dictionaries

```csharp
private readonly Dictionary<int, int> _candidatePositionWeights = new();
private readonly Dictionary<string, Dictionary<string, int>> _promptUnderstandingSignals = new(StringComparer.Ordinal);
private readonly Dictionary<string, Dictionary<string, int>> _taskUnderstandingSignals = new(StringComparer.Ordinal);
private readonly Dictionary<string, Dictionary<string, int>> _promptContextSignals = new(StringComparer.Ordinal);
private readonly Dictionary<string, Dictionary<string, int>> _intermediateChecksSignals = new(StringComparer.Ordinal);
```

`Dictionary` as a storage structure is not forbidden inside the implementation. The problem is
that these dictionaries now look like independent "learned units", although
they have no separate typed state, input/output contract, lifecycle, DPO gate and
tests of quality. Therefore the audit repair must distribute them over permitted
`ILogicalUnit`.

##### Must be: five unit/state rows

| Old field | What it computes now | New permitted level | New class/state | What changes in the code | Which sets it touches | Which tests are mandatory |
|---|---|---|---|---|---|---|
| `_candidatePositionWeights` | `candidate index -> count`, that is "which position was often chosen". | `ILogicalUnit<SkillSelectionRequest, CandidateOrderLeakageReport>` | `CandidateOrderLeakageGuardUnit` + `CandidateOrderLeakageGuardState` | Remove it from the final selection authority. The new unit does a permutation check and returns a guard report, not selected skills. | `training-data/skill-selection/skill-selection-v1/corpus-snapshot.jsonl`, `training-data/smart-skills/semantic-quality/skill-selection-training-v1/*`, `models/skill-selection/*checkpoint*` | permutation invariance; no-position-authority after import; export/import marks position as diagnostics-only; DPO row has `candidate_order_invariant=true`. |
| `_promptUnderstandingSignals` | `skill -> prompt token/signal -> int`, that is prompt-keyword support for skill. | `ILogicalUnit<PromptUnderstandingSkillInput, PromptUnderstandingSkillEvidence>` | `PromptUnderstandingSkillUnit` + `PromptUnderstandingSkillUnitState` | Replace the raw nested dictionary with a typed state: vocabulary + weight matrix + bias + calibration + K-NN memory + provenance. Old `TryDecideWithPromptUnderstanding` becomes unit call/result merge. | user prompts, `sonnet-user-prompts`, skill descriptions, prompt-to-task examples, MIT/Apache-2.0 universal instruction/task examples after license gate | paraphrase stability; exact-prompt/source-id leakage; ablation; fresh-load; continue-training from checkpoint. |
| `_taskUnderstandingSignals` | `skill -> task signal -> int`, that is task-boundary support for skill. | `ILogicalUnit<TaskUnderstandingSkillInput, TaskUnderstandingSkillEvidence>` | `TaskUnderstandingSkillUnit` + `TaskUnderstandingSkillUnitState` | Structured task contract becomes input. State stores task kind vocabulary + task-to-skill weights. Old `TryDecideWithTaskUnderstanding` becomes unit call/result merge. | approved orchestration plans, prompt-to-task DPO, `sonnet local - analyzes`, skill library, universalized external task decomposition material | near-miss task boundary; paraphrase; no path/source leakage; ablation; dashboard/API example showing task-kind evidence. |
| `_promptContextSignals` | `skill -> prompt/context signal -> int`, then sums prompt score + context score. | `ILogicalUnit<PromptContextSkillInput, PromptContextSkillEvidence>` | `PromptContextSkillSelectionUnit` + `PromptContextSkillSelectionUnitState` | Split prompt weights and context weights in typed state. Old `TryDecideWithPromptContext` becomes unit call. Candidate index/source ids are forbidden inputs. | same prompt/different context DPO rows; plan-review/code-review/documentation context examples; user adaptive corrections | context-switch changes skill; prompt-only is insufficient; no candidate-position; no source-id; fresh-load; continue-training. |
| `_intermediateChecksSignals` | `skill -> intermediate finding/check signal -> int`, that is check-finding support for skill. | `ILogicalUnit<IntermediateChecksSkillInput, IntermediateChecksEvidence>` | `IntermediateChecksSkillUnit` + `IntermediateChecksUnitState` | Intermediate review/check findings become typed input. Old private scorer becomes unit call that explains which check added which skill. | plan-review findings, code-review findings, dashboard QA findings, DPO-quality findings, problem-with-authority examples (adaptive unless universalized) | finding selects required skill; no source-id leakage; ablation; dashboard/API scenario shows finding -> added skill. |

##### The concrete form of the typed state instead of a raw dictionary

An example for `_promptContextSignals`; the other four fields get the same
typed-state style but with their own vocabulary and evidence names:

```csharp
public sealed record PromptContextSkillSelectionUnitState(
    string UnitId,
    string CheckpointHash,
    IReadOnlyList<string> PromptFeatureVocabulary,
    IReadOnlyList<string> ContextFeatureVocabulary,
    IReadOnlyList<string> SkillVocabulary,
    float[][] PromptWeights,
    float[][] ContextWeights,
    float[] BiasVector,
    PromptContextCalibration Calibration,
    IReadOnlyList<PromptContextKnnExample> KnnMemory,
    IReadOnlyList<string> TrainingPairIds,
    bool SemanticQualityClaimed);
```

Why this is better: the executor sees not "some Dictionary" but a model state with
an explicit meaning of every array. Inside `PromptWeights` there can physically be
a matrix of numbers, but architecturally this is the state of a concrete `ILogicalUnit`, not a new
unpermitted "dictionary scorer pattern".

##### The concrete form of the unit call instead of private `TryDecideWith*`

Now the runtime chain looks like a set of private methods:

```csharp
var promptContextDecision = TryDecideWithPromptContext(request);
var promptUnderstandingDecision = TryDecideWithPromptUnderstanding(request);
...
```

It must become a chain of units inside `SkillSelectionMachine`:

```text
SkillSelectionMachine.RunSelectionAsync(request)
  -> PromptUnderstandingSkillUnit.ExecuteAsync(prompt input)
  -> TaskUnderstandingSkillUnit.ExecuteAsync(task input)
  -> PromptContextSkillSelectionUnit.ExecuteAsync(prompt + context input)
  -> IntermediateChecksSkillUnit.ExecuteAsync(check findings input)
  -> CandidateOrderLeakageGuardUnit.ExecuteAsync(permutation input)
  -> SkillSelectionEvidenceArbiter merges evidence and rejects leaky results
```

`SkillSelectionEvidenceArbiter` is not a new trainable pattern. It is
a deterministic safety/merge layer inside `SkillSelectionMachine`: it only
checks that the unit outputs do not use forbidden signals, and assembles
the final answer. It does not learn and does not claim semantic quality.

##### How every unit is trained

| Unit | Training update rule | DPO chosen | DPO rejected | Forbidden signals |
|---|---|---|---|---|
| `CandidateOrderLeakageGuardUnit` | saves the cases where permutations change/do not change the output; teaches the leakage detector. | same selected skill across permutations. | selected skill changes only because candidate order changed. | candidate index as positive skill evidence. |
| `PromptUnderstandingSkillUnit` | increases the weights of the prompt features that distinguish the chosen skill from the rejected skill; calibrates the confidence. | the skill is selected by the meaning of the prompt. | a plausible skill is selected by a keyword-only match. | exact prompt id, source file, candidate order. |
| `TaskUnderstandingSkillUnit` | updates the task-kind -> skill weights from the structured task. | the skill corresponds to the type of the task and the deliverable. | the skill corresponds to a neighbouring but wrong task. | file path/project-specific execution recipe in common model. |
| `PromptContextSkillSelectionUnit` | updates prompt and context weights separately; the context may change the skill only when justified. | same prompt + context selects the right skill. | ignores context or overfits prompt-only. | source id, pair id, candidate index. |
| `IntermediateChecksSkillUnit` | learns the mapping from a review/check finding to the required extra skill. | the finding adds the needed skill. | the finding is ignored or adds an unrelated skill. | exact review file path, reviewer name, source row id. |

##### K-NN (K-Nearest Neighbours) role per unit

K-NN is permitted here as a memory/support component inside a unit, not as the whole model:

| Unit | K-NN method | Role |
|---|---|---|
| `CandidateOrderLeakageGuardUnit` | `FindNearestOrderSensitiveCase(vector, k)` | explain similar leakage cases; do not select the skill. |
| `PromptUnderstandingSkillUnit` | `FindNearestPromptExamples(promptVector, k)` | give support examples for the prompt meaning; exact prompt replay is forbidden. |
| `TaskUnderstandingSkillUnit` | `FindNearestTaskExamples(taskVector, k)` | show similar task-boundary examples; it does not replace the task classifier. |
| `PromptContextSkillSelectionUnit` | `FindNearestPromptContextExamples(promptVector, contextVector, k)` | support the context-sensitive decision. |
| `IntermediateChecksSkillUnit` | `FindNearestCheckExamples(checkVector, k)` | show similar review/check findings. |

##### Common vs user-adaptive training

Common leg in `llm_mvp_core`:

- universal skill descriptions;
- universalized prompt/task examples;
- universalized orchestration analyses;
- MIT/Apache-2.0 external planning/task/issue examples after license gate;
- no private user chat, no project-specific execution recipes, no exact local
  paths as learning signals.

User-adaptive leg on user machine:

- Luba/user prompts and AI corrections;
- local project-specific examples;
- private chats;
- result-gap rows;
- "AI answered, user corrected" DPO rows;
- backups/share/import/export are allowed as user-owned assets, not silently
  merged into common.

##### External source intake for common DPO

External material must not be put into common training "because it is similar".
Every source family gets a separate intake row:

```text
source_name:
source_url_or_local_archive:
license_file_ref:
license_allowed: MIT | Apache-2.0 only unless Luba approves otherwise
allowed_fields:
universal_skill_taught:
project_specific_fields_removed:
prompt_to_task_rows:
orchestration_reasoning_rows:
skill_selection_rows:
held_out_split_rule:
reviewer:
```

Good external sources must be not an abstract category but a candidate
source row with a check of the license file. Not one example below counts as
pre-approved: before common training one has to record the exact URL/local archive,
license file/ref, allowed fields, and what precisely this source teaches.

| Candidate source example | Exact URL / archive candidate | License evidence before use | Why it suits | How to learn from it |
|---|---|---|---|---|
| Kubernetes enhancement proposal examples | `https://github.com/kubernetes/enhancements` or local archive mirror of that repo | Verify upstream `LICENSE` is Apache-2.0-compatible and save `license_file_ref=https://github.com/kubernetes/enhancements/blob/master/LICENSE`; if unavailable -> evidence-only. | Teaches how to formulate problem statement, goals, non-goals, risks, graduation criteria. | For `PromptUnderstandingSkillUnit` and `TaskUnderstandingSkillUnit`: chosen = universal task boundary; rejected = path/command-specific or wrong-scope decomposition. Remove the names of the files/commands of the project. |
| Apache Airflow docs/tutorials / operator how-tos | `https://github.com/apache/airflow/tree/main/docs` or local archive mirror | Verify upstream `LICENSE` is Apache-2.0 and save `license_file_ref=https://github.com/apache/airflow/blob/main/LICENSE`; if docs license differs or unclear -> evidence-only. | Teaches orchestration order: gather evidence -> choose operation -> verify -> document. | For `TaskUnderstandingSkillUnit` and OrchestrationReasoning: chosen = the right order of steps; rejected = skipped evidence/gate. Exclude concrete shell/code recipes from universal common. |
| Apache Beam programming guide / patterns | `https://github.com/apache/beam/tree/master/website/www/site/content/en/documentation` or local archive mirror | Verify upstream `LICENSE` is Apache-2.0 and save `license_file_ref=https://github.com/apache/beam/blob/master/LICENSE`; if selected docs have separate terms -> evidence-only. | Teaches pipeline thinking, input/output boundaries, transforms, validation. | For OrchestrationReasoning: chosen = correct data-flow decomposition; rejected = mixed responsibilities or missing verification. |
| VS Code extension samples | `https://github.com/microsoft/vscode-extension-samples` or local archive mirror | Verify upstream `LICENSE` is MIT and save `license_file_ref=https://github.com/microsoft/vscode-extension-samples/blob/main/LICENSE`; if absent -> evidence-only. | Teaches the host-extension boundary: thin client command/panel -> API request -> response/debug. | For SkillSelection/PromptToTask: chosen = host-boundary skill or API-test skill; rejected = core logic moved into extension. |

Bad sources:

- unknown license;
- GPL/AGPL unless Luba separately approves legal/product path;
- private chats or project files for common model;
- exact code execution recipes tied to one repository;
- examples where answer can be guessed from filename/path/source id/order.

This rule also concerns skills: skill library rows can train common only after
universalization. Project-specific code execution details stay adaptive-only or
evidence-only until the local wiki/model layer is ready to learn technical
execution deliberately.

##### Acceptance gate for this audit row

This audit section is complete only if `rg` finds all five replacement units in
this exact file:

```powershell
rg -n "_candidatePositionWeights|PromptUnderstandingSkillUnit|TaskUnderstandingSkillUnit|PromptContextSkillSelectionUnit|IntermediateChecksSkillUnit|CandidateOrderLeakageGuardUnit|CandidateOrderLeakageGuardState|PromptUnderstandingSkillUnitState|TaskUnderstandingSkillUnitState|PromptContextSkillSelectionUnitState|IntermediateChecksUnitState|FindNearestPromptExamples|FindNearestTaskExamples|FindNearestPromptContextExamples|FindNearestCheckExamples|candidate_order_invariant" docs/plans/TRAINABLE-ARCHITECTURE-AUDIT-v1.md
```

And review must answer in human language:

```text
Was: raw dictionary/counter state controls or supports selection.
Must be: each semantic capability has one named ILogicalUnit with typed state,
training update rule, K-NN support role, DPO pair rule, lifecycle, affected sets,
and tests. Candidate position is guard/diagnostics only, never final semantic
authority.
```

#### External sources for common training

For the common model only sources with a clear license may be used. Preferred licenses:
MIT and Apache-2.0. Suitable families of sources:

- permissive task decomposition / workflow examples;
- permissive issue and pull-request discussions where license allows reuse;
- permissive documentation examples and troubleshooting guides;
- permissive instruction-following / planning traces after filtering to universal behavior.

What must not be put into common without a separate decision:

- unknown-license data;
- GPL-family data;
- private user chats;
- local project-specific execution recipes;
- rows where the right answer can be guessed by filename/path/source id/candidate order.

The prompt-context scorer computes the sum of the weights of the signals:

```csharp
PromptScore = _promptContextSignals.TryGetValue(skillId, out var profile)
    ? requestSignals.Where(IsPromptContextPromptSignal).Sum(signal => profile.GetValueOrDefault(signal))
    : 0,
ContextScore = _promptContextSignals.TryGetValue(skillId, out var contextProfile)
    ? requestSignals.Where(IsPromptContextContextSignal).Sum(signal => contextProfile.GetValueOrDefault(signal))
    : 0
```

Section: `43.SmartSkillsDomain/SkillSelectionMachine.cs:1073-1089`.

### What this means

Now this is not a “full semantic skill-selection model”.

This is a permitted shell `ILearningMachine` inside which there are several
learned counter/scorer baselines. They can be useful, but they must not be called
independent trainable design patterns.

### What is done right in the code

The code itself does not allow the import of a checkpoint/manifest that claims semantic
quality:

```csharp
if (checkpoint.PromptUnderstanding.SemanticQualityClaimed)
    return OperationResult<bool>.Fail("Prompt understanding unit must not claim full semantic quality.", ...);
...
if (manifest.SemanticQualityClaimed)
    return OperationResult<bool>.Fail("SkillSelection persistence import must not claim full semantic quality.", ...);
```

Section: `43.SmartSkillsDomain/SkillSelectionMachine.cs:1751-1823`.

This is a good protection against a false “done”.

### It was -> it must be

| Was (as of now) | Must be before a strong claim |
|---|---|
| There is `ILearningMachine`, but the internal unit-like sections are implemented as dictionaries, counters and `TryDecideWith*`. | Either honestly write “baseline / learned counter model”, or shape every really claimed semantic capability as a real `ILogicalUnit` / `ILogicalFlow` / `ILearningMachine` state. |
| `_candidatePositionWeights` is stored in the checkpoint. | This must be scaffold/provenance or fallback only. It must not determine the semantic selection. |
| `source_pair_ids` are stored next to the profiles. | This is provenance. They must not be a signal of selection. |
| PromptContext selects the skill through sums of integer weights. | This is a permissible learned linear/count baseline, but not a proof of semantic skill selection. |
| Reports can look like “skill selection trained”. | Reports must explicitly say: `semantic_quality_claimed=false`, route/baseline type, gates not yet passed. |

### Which sets and models are affected

| Asset / set | How it has an influence |
|---|---|
| `models/skill-selection/skill-selection-v1/skill-selection-v1-checkpoint.json` | Contains `candidate_position_weights` and `source_pair_ids`. It must not be considered a semantic-quality model. |
| `training-data/skill-selection/skill-selection-v1/corpus-snapshot.jsonl` | It has to be checked that there are no rows where the right skill is in fact set by the order of the candidates. |
| `training-data/smart-skills/semantic-quality/skill-selection-training-v1/skill-selection-q5-04r-semantic-training.jsonl` | Now the rows are marked `training_eligible=false` / `excluded_from_training_payload=true`; they must not be trained on directly. |
| `training-data/smart-skills/semantic-quality/skill-selection-inventory-v1/skill-inventory.jsonl` | Good as a inventory/material source, but not DPO train-ready by itself. |
| `artifacts/metric-honesty/SS-*.json` | These artifacts are important because they already record `candidate_position_final_authority=false` and `semantic_quality_claimed=false`; they have to be kept as honesty evidence. |

### Which tests are needed

- Permutation of the candidates: the same prompt, the same set of skills, but another
  order. The selection must not depend on the position.
- Source/pair leakage: `source_pair_ids`, `pair_id`, `source_row_id` must not
  change the selection.
- Exact prompt memory: a near-miss prompt must check the meaning, not the exact
  string.
- Ablation: if a concrete learned section is removed, the quality on its scenario
  must fall.
- Export/import/fresh-load: after the checkpoint is loaded, the behaviour and the honest flags
  must be preserved.

## 2. PromptToTaskMachine

File: `43.SmartSkillsDomain/PromptToTaskMachine.cs`

### What is seen in the code

The model selects a learned pattern:

```csharp
var selectedPattern = SelectBestPattern(request, learnedState);
...
var matchedSignalCount = CountMatchingSignals(request, selectedPattern);
```

Section: `43.SmartSkillsDomain/PromptToTaskMachine.cs:120-155`.

The selection itself is built as a count of matched signals:

```csharp
private static PromptToTaskLearnedPattern? SelectBestPattern(...)
...
var score = CountMatchingSignals(request, pattern);
```

Section: `43.SmartSkillsDomain/PromptToTaskMachine.cs:419-428`.

Checkpoint/manifest must not claim semantic quality:

```csharp
if (checkpoint.SemanticQualityClaimed)
    return OperationResult<bool>.Fail("Checkpoint must not claim semantic quality in PTT-04.", ...);
```

Section: `43.SmartSkillsDomain/PromptToTaskMachine.cs:526-532`.

```csharp
if (manifest.SemanticQualityClaimed)
    return OperationResult<bool>.Fail("Manifest must not claim semantic quality in PTT-04.", ...);
```

Section: `43.SmartSkillsDomain/PromptToTaskMachine.cs:606-612`.

### What this means

PromptToTask can now take a prompt and pick a learned pattern by signals.
This is better than a hardcoded exact prompt lookup, but it is still a pattern/signal
baseline.

This does not prove that the model really “understands the prompt of the user” on
new wordings.

### It was -> it must be

| Was (as of now) | Must be before a strong claim |
|---|---|
| PromptToTask selects a pattern by the intersection of signals. | It has to be proven on held-out prompts that a universal task is selected and not a similar source row. |
| There are learned patterns in the checkpoint. | Train-ready DPO rows, split train/held-out, leakage checks are needed. |
| `semantic_quality_claimed=false` is set honestly. | Keep false until there is held-out + ablation + fresh-load + continue-training. |
| Technical refs are excluded in the DPO material. | This has to be continued: the common PromptToTask must learn the universal “prompt -> task”, not repo-specific execution. |

### Which sets and models are affected

| Asset / set | How it has an influence |
|---|---|
| `models/prompt-to-task/prompt-to-task-v1/prompt-to-task-v1-checkpoint.json` | This is a baseline learned-pattern asset, not a final semantic model. |
| `training-data/smart-skills/semantic-quality/prompt-to-task-expanded-v1/prompt-to-task-expanded-dpo.jsonl` | Now the rows have `training_allowed=false`; this is material for preparing train-ready DPO, not a ready train set. |
| `training-data/smart-skills/semantic-quality/seed-v1/smart-skills-dpo-seed.jsonl` | Can be a source of examples, but it has to be checked that paths, names of files, exact prompt ids do not get into the train payload. |
| `artifacts/dpo-quality/*` and `artifacts/dpo-material-quality/*` | Must become gate evidence: which rows may be moved from materialized to train-ready. |

### Which tests are needed

- Prompt paraphrase test: the same task, another wording.
- Negative near-miss: a similar prompt, but another boundary of the task.
- No path/title leakage: the path of a file or the name of a document must not be
  the key to the decision.
- DPO quality gate: chosen/rejected must differ by the meaning of the task, not
  by a technical detail.

## 3. OrchestrationReasoningMachine

File: `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs`

### What is seen in the code

The model selects a learned guide pattern:

```csharp
var chosenPattern = ChooseBestPattern(request, learnedGuideState);
...
var matchedSignalCount = CountMatchingSignals(request, chosenPattern);
```

Section: `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:139-158`.

The pattern passes through required signals:

```csharp
if (!SatisfiesRequiredSignals(request, pattern))
    continue;

var score = CountMatchingSignals(request, pattern);
```

Section: `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:469-474`.

Checkpoint/manifest must not claim semantic quality either:

```csharp
if (checkpoint.SemanticQualityClaimed)
    return OperationResult<bool>.Fail("Checkpoint must not claim semantic quality in OR-04A.", ...);
```

Section: `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:608-614`.

```csharp
if (manifest.SemanticQualityClaimed)
    return OperationResult<bool>.Fail("Manifest must not claim semantic quality in OR-04A.", ...);
```

Section: `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:693-699`.

### What this means

OrchestrationReasoning now does not “think like an architect” in the full sense. It
selects a prepared reasoning pattern by required signals. This can be
a good first common layer, especially if the DPO is made with quality, but so far it is
not a proven reasoning model.

### It was -> it must be

| Was (as of now) | Must be before a strong claim |
|---|---|
| Selection of the scenario through `ChooseBestPattern` and `CountMatchingSignals`. | It has to be proven that the model selects the right orchestration plan on new analyses and not on familiar refs. |
| Learned patterns lie in the checkpoint. | Train-ready DPO rows + held-out rows from new `sonnet local - analyzes` are needed. |
| Material rows often have `training_allowed=false`. | They must not be trained from directly. First quality gate -> train-ready copy. |
| Reports can say “orchestration reasoning”. | For now write “universal orchestration baseline / learned pattern selection” if the gates are not passed. |

### Which sets and models are affected

| Asset / set | How it has an influence |
|---|---|
| `models/orchestration-reasoning/orchestration-reasoning-v1/orchestration-reasoning-v1-checkpoint.json` | Baseline learned-pattern model; keep `semantic_quality_claimed=false`. |
| `training-data/smart-skills/semantic-quality/orchestration-reasoning-expanded-v1/orchestration-reasoning-expanded-dpo.jsonl` | Materialized DPO material, but `training_allowed=false`; a train-ready promotion is needed. |
| `training-data/orchestration-reasoning/orchestration-reasoning-dpo-pairs.jsonl` | There are Binding/source rows, but `dpo_train_ready=false`; this is a registry, not a permission to train. |
| `training-data/orchestration-reasoning/orchestration-reasoning-held-out-guide-pattern-fixtures.jsonl` | A very important held-out layer: it must check new universal scenarios without source leakage. |
| `C:/Users/usr01/Documents/xiigen/sonnet local - analyzes/xiigen-file-analysis-state.json` | A source of new analyses; a repeatable importer is needed that turns only the universal reasoning part into DPO material. |

### Which tests are needed

- Source-disjoint held-out: analyses that were not in the train split.
- Near-miss orchestration: a similar context, but another right strategy.
- No source-ref route: `source_row_id`, filename, title, path, line ref must not
  be the key to the answer.
- DPO quality: rejected must be plausible but wrong for one
  concrete reason.
- Dashboard/API scenario: show that the API returns the honest status baseline
  and does not write `semantic_quality_claimed=true`.

## 4. ProjectWiki KNN / PromptFlowGrounding

Files:

- `42.ProjectWikiDomain/OrchestrationKnnStore.cs`
- `42.ProjectWikiDomain/PromptFlowGroundingModel.cs`
- `42.ProjectWikiDomain/OrchestrationPlanMachine.cs`

### What is seen in the code

The KNN store stores training pairs and looks for the nearest pair by Jaccard:

```csharp
public OrchestrationTrainingPair? FindNearest(string prompt, PairMode? mode = null)
    => FindNearestWithScore(prompt, mode)?.Pair;
```

```csharp
Jaccard(promptTokens, Tokenize(pair.Prompt).ToHashSet(StringComparer.OrdinalIgnoreCase))
```

Section: `42.ProjectWikiDomain/OrchestrationKnnStore.cs:29-42`.

In `PromptFlowGroundingModel` there is not only KNN but also trained weights:

```csharp
private readonly OrchestrationKnnStore _knn = new();
private readonly Dictionary<string, OrchestrationFlowGroundingWeights> _weights = new(StringComparer.Ordinal);
```

```csharp
_knn.Add(pair);
_weights[pair.FlowRef] = BuildWeights(pair);
```

Section: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs:5-18`.

The runtime first computes the weighted score:

```csharp
var best = _weights
    .Select(pair => new
    {
        FlowRef = pair.Key,
        Score = ScoreTokens(tokens, pair.Value.FlowRefWeights),
        Weights = pair.Value
    })
```

Section: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs:28-37`.

Then it uses KNN as additional nearest evidence:

```csharp
var nearest = _knn.FindNearestWithScore(queryText, PairMode.Mode1LearnedFlowGrounding);
```

Section: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs:42`.

`OrchestrationPlanMachine` uses grounding and then the nearest learned pair:

```csharp
var grounding = _promptFlowGroundingModel.TryGround(prompt, contract);
...
var learned = _promptFlowGroundingModel.FindLearnedPair(prompt, contract, grounding);
```

Section: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs:86-94`.

The Mode 2 fallback directly uses the nearest plan:

```csharp
var nearestPlan = _mode2Knn.FindNearest(prompt, PairMode.Mode2Generalization);
var planText = _routeComposer.RenderMode2Plan(nearestPlan, contract, prompt);
```

Section: `42.ProjectWikiDomain/OrchestrationPlanMachine.cs:109-110`.

### What this means

KNN should not automatically be considered an error here.

In `PromptFlowGroundingModel` it appears as a part of the architecture of the model:

- there are trained pairs;
- there is `_weights`;
- there is weighted scoring;
- there is KNN nearest evidence.

That is, the right question is not “why is KNN here?” but:

> Is KNN an honestly described component/memory layer inside the learned grounding
> model, or does the report speak as if one nearest-neighbor lookup by itself were
> the whole trained model?

### It was -> it must be

| Was (as of now) | Must be |
|---|---|
| The audit earlier sounded as if KNN were suspicious by itself. | KNN must be audit-triggered, not forbidden. |
| Mode 1 uses weights + KNN. | The documentation must say: KNN is a part of the learned grounding architecture if the final decision rests on trained weights/state and passes ablation. |
| Mode 2 uses a KNN fallback. | The documentation must honestly call it fallback/baseline if Mode 2 is not claimed as a full learned semantic plan. |
| The test must “disable KNN”. | The test must check the claim scope: the KNN component may be left; it is forbidden only to pass off the fallback KNN as the whole trained model. |

### Which sets and models are affected

| Asset / set | How it has an influence |
|---|---|
| `training-data/orchestration-reasoning/orchestration-reasoning-dpo-pairs.jsonl` | If the rows are used for KNN/weights, the train payload and the provenance refs have to be separated. |
| `training-data/orchestration-reasoning/orchestration-reasoning-held-out-guide-pattern-fixtures.jsonl` | Must check that nearest evidence does not simply recognize the source row. |
| `models/orchestration-reasoning/orchestration-reasoning-v1/*` | If the model claims learned grounding/reasoning, manifest/report must describe the role of KNN: component, fallback or baseline. |
| `docs/plans/ORCHESTRATION-MACHINE-TRAINING-PLAN-v20.md` and state/evidence | If KNN was taken there as forbidden, the wording has to be made more precise: only an unlabelled final shortcut is forbidden. |

### Which tests are needed

- KNN role test: the report explicitly writes `knn_role=model_component` or
  `knn_role=fallback_baseline`, not simply “learned”.
- Weighted-state ablation: if the trained weights are removed, Mode 1 must lose
  quality or refuse the claim.
- Source-disjoint nearest test: the nearest pair must not be exact/source-id
  memory.
- Fallback honesty test: the Mode 2 KNN fallback must not switch on
  `semantic_quality_claimed=true`.

## 5. Summary table of affected sets

| Set / model | Current status | What to do |
|---|---|---|
| `models/skill-selection/skill-selection-v1/skill-selection-v1-checkpoint.json` | Baseline checkpoint; there is candidate-position and source-pair provenance; semantic quality false. | Do not throw it away. Do not consider it a final semantic model. Check candidate-order/source-id leakage. |
| `training-data/smart-skills/semantic-quality/skill-selection-training-v1/skill-selection-q5-04r-semantic-training.jsonl` | Material/held-out-like rows; many rows are explicitly not train eligible. | Do not train directly. Make a train-ready copy after the DPO quality gate. |
| `training-data/smart-skills/semantic-quality/skill-selection-inventory-v1/skill-inventory.jsonl` | Inventory material from skills. | Use as source/reference, not as ready DPO. |
| `models/prompt-to-task/prompt-to-task-v1/prompt-to-task-v1-checkpoint.json` | Learned-pattern baseline. | Keep the claim at false until there is held-out/ablation/continue-training. |
| `training-data/smart-skills/semantic-quality/prompt-to-task-expanded-v1/prompt-to-task-expanded-dpo.jsonl` | Universalized material, but `training_allowed=false`. | Move a part of the rows to train-ready only through quality/leakage review. |
| `models/orchestration-reasoning/orchestration-reasoning-v1/orchestration-reasoning-v1-checkpoint.json` | Learned-pattern baseline. | Do not claim full reasoning quality. |
| `training-data/smart-skills/semantic-quality/orchestration-reasoning-expanded-v1/orchestration-reasoning-expanded-dpo.jsonl` | Good universal material, but not a training approval. | Make a repeatable pipeline from new `sonnet local - analyzes`. |
| `training-data/orchestration-reasoning/orchestration-reasoning-dpo-pairs.jsonl` | Binding/source registry; `dpo_train_ready=false`. | Use as a registry; train only after the gate. |
| `training-data/orchestration-reasoning/orchestration-reasoning-held-out-guide-pattern-fixtures.jsonl` | Held-out fixtures. | Extend with new analyses and near-miss cases. |

## 6. What does not have to be corrected

It is not necessary to delete all dictionaries, KNN and pattern matching.

They may stay if they:

- are inside a permitted level;
- are honestly called a baseline/component/internal detail;
- do not become a hidden final authority;
- do not learn from source ids, pair ids, candidate order, filenames;
- do not give `semantic_quality_claimed=true` without gates.

## 7. What has to be corrected

1. Reports and documentation must stop sounding as if the baseline
   were already a semantic model.
2. Sets with `training_allowed=false` or `training_eligible=false` must not be fed
   into training directly.
3. Candidate-position and source-pair fields must be provenance-only.
4. KNN must be described by its role:
   - model component;
   - memory/retrieval layer;
   - candidate retriever;
   - fallback baseline.
5. Every role needs its own test:
   - component quality;
   - fallback honesty;
   - source-disjoint behavior;
   - no exact prompt/source id leakage.

## 8. The result

There is no need to start from zero.

But the current models have to be considered not final semantic models but a mixture of:

- permitted architectural shells;
- baseline/internal mechanisms;
- KNN/model components;
- quarantined DPO material;
- honest `semantic_quality_claimed=false` assets.

The right next repair is not “delete everything” but:

1. Honestly mark the roles of the mechanisms.
2. Rebuild only those train sets where the training signal is contaminated by
   candidate order/source ids/technical execution refs.
3. Add tests that will not let a baseline pass as a semantic model.
4. Only after this raise the claim of the model.
