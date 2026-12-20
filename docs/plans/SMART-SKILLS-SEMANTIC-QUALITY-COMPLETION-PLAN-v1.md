# SMART-SKILLS-SEMANTIC-QUALITY-COMPLETION-PLAN-v1

Verdict: **PLAN-ONLY**. During the draft creation of the plan the PLAN-CREATION SUB-AGENT did not start an implementation, training, tests, build, git operations or a change of the branch. This does not forbid the parent to commit/push the plan artifact itself separately after the review by the protocol of the repository; such a commit/push of the plan does not authorise implementation/training.

This plan closes the missing semantic-quality roadmap for `PromptToTask` and `OrchestrationReasoning` on the basis of the already collected source:

`C:\Users\usr01\Documents\xiigen\sonnet local - analyzes\xiigen-file-analysis-state.json`

The plan does not declare that semantic quality is ready. The current honest status remains: Q9 gave transparent baseline units and a checkpoint lifecycle, but full semantic quality still requires source-disjoint eval, ablations, checkpoint rewrite, a positive fresh-load gate and a positive continue-training gate.

## 1. Journal of requirements and authority

### 1.1. The source of Luba's requirements

| entry_id | entry_type | source_quote | assistant_answer_or_resolution | requirements_created_or_changed | plan_sections_updated | gates_or_artifacts_updated | status |
|---|---|---|---|---|---|---|---|
| UP-001 | luba_task_requirement | "full semantic quality still requires the next phases: source-disjoint eval, ablations, checkpoint rewrite, positive fresh-load/continue-training gates" | The plan builds exactly completion phases and not a readiness report. | No semantic-quality claim before source-disjoint, ablations, checkpoint rewrite, fresh-load and continue-training. | 3, 4, 5, 7, 9. | Semantic-quality firewall, lifecycle gates. | applied |
| UP-002 | luba_task_requirement | "make a plan on the basis of the analyses collected in the file: C:\Users\usr01\Documents\xiigen\sonnet local - analyzes\xiigen-file-analysis-state.json" | analysis-state is used as a source queue/source-ref ledger input; the file is not unloaded into the plan as a whole. | Source intake, source quality classifier, DPO seed candidates and source-disjoint split must rely on observed refs from analysis-state. | 2, 3, 4, 7.6. | Intake/source-disjoint/DPO gates. | applied |
| UP-003 | luba_task_requirement | "do the plan in the right format through sub-agents" | The plan is drawn up as a human-readable Russian plan with future bounded sub-agent phases and parent review/fix gates. | One sub-agent at a time, <=15 minutes, a role/skills/write scope/evidence/review gate for a phase. | 6, 7.9. | Sub-agent packet gate, four review/fix cycles. | applied |
| UP-004 | luba_task_requirement | "the plan" as the current deliverable, the implementation does not start before the acceptance of the plan. | This artifact remains PLAN-ONLY; a future implementation requires a fresh acceptance of the plan by Luba. | Plan-only/no implementation/training until accepted. | 1, 6, 8. | PLAN-ONLY gate, no-claim gate. | applied |
| UP-005 | luba_task_requirement | "from documents, the training/extraction process may use ONLY universal orchestration rules, not stack-specific or project-stack execution rules" | The plan strengthens the universalization gate: documents are source evidence and not direct training content; only universal orchestration boundaries pass into common DPO/training. | Stack-specific details and project execution recipes must be evidence-only/adaptive/local or reject/quarantine; common training forbids WPF, VS Code/Cursor, Claude hooks, .NET commands, repo paths, exact filenames, PowerShell scripts, UI framework details, host integration mechanics and project-specific recipes as training rules. | 1.2, 4.2-4.7, 6, 7.6, 7.6.2, 9. | Universal-orchestration-only gate, stack-specific execution removed gate, stack-specific shortcut ablation gate. | applied |
| UP-006 | luba_task_requirement | "the plan must analyze examples from existing documents and explicitly state which parts are universal and which are stack/project-specific" | The plan is no longer limited to an abstract universal-only rule: next to the universalization gate a concrete analysis of Luba's named source families with a chosen/rejected DPO form and an ablation duty is added. | For every candidate a decomposition artifact is needed before the DPO acceptance: source fragment/class/concept, universal boundary, removed stack/project mechanics, chosen shape, rejected near miss, ablation proof. | 1.2, 2, 6, 7.6, 7.6.2, 9. | Concrete universal-vs-stack decomposition gate; reviewer checklist gate. | applied |

The bounded sub-agent packet through which this artifact was created is an **executor constraint** and not a source of Luba's requirements. It limits this repair attempt: write only plan/state, do not start tests/build/training/git/implementation, do not do commit/push and do not change the branch. It does not replace Luba's requirements above and does not authorise an implementation.

### 1.2. Authority requirements ledger

| ID | Luba's requirement | Where it is covered | Gate | Artifact |
|---|---|---|---|---|
| R-01 | A plan only, without implementation/training/code. | 1, 6, STATE | PLAN-ONLY gate | This `.md`, STATE |
| R-02 | For the bounded plan-writing sub-agent: no commit/push, no switch branch, no run tests/build/training/implementation. The parent plan artifact commit/push after the review by the protocol of the repository is outside this ban and does not authorise implementation/training. | 1, 6, STATE | Plan-writing sub-agent forbidden-action gate | STATE |
| R-03 | Read the audit, uplift plan, domain doc, analysis-state structure. | 2, STATE | Source-read gate | STATE `files_read` |
| R-04 | Use `xiigen-file-analysis-state.json` as the original source queue. | 3, 4.1, 6 | Intake gate | Source ledger future artifact |
| R-05 | A Russian, human-readable format for Luba. | All sections | Human-readable review | This `.md` |
| R-06 | Mermaid UML: analysis-state -> ledger -> classifier -> DPO -> units -> eval -> ablations -> rewrite -> gates -> firewall. | 3 | Diagram gate | Section 3 |
| R-07 | Explain the data on the edges with concrete examples from analysis-state. | 3.2 | Source-example gate | Section 3.2 |
| R-08 | No-code algorithms: intake, classifier, universalization, DPO, splits, ablations, rewrite, fresh-load, continue, claim. | 4 | Algorithm coverage gate | Section 4 |
| R-09 | Code-reference layer with Q9 classes/methods. | 5 | Code-anchor gate | Section 5 |
| R-10 | `it was -> it must become` for the baseline units as deliverables/files/tests. | 5.2 | Deliverable mapping gate | Section 5.2 |
| R-11 | Execution phases <=15 minutes, one sub-agent at a time. | 6 | Sub-agent packet gate | Section 6 |
| R-12 | Mandatory gates: no claim, source-disjoint, ablations, checkpoint rewrite, fresh-load/continue, DPO quality, dashboard QA, docs, four review/fix cycles. | 7 | Completion gates | Section 7 |
| R-13 | Non-goals/no-claims: host runtime, external AI, SkillSelection full unitization unless future phase. | 8 | No-overclaim gate | Section 8 |
| R-14 | STATE records files read, source path, plan-only, no tests/training, next action parent review/fix. | STATE | State gate | `SMART-SKILLS-SEMANTIC-QUALITY-COMPLETION-PLAN-v1-STATE.json` |
| R-15 | From documents only universal orchestration rules may be taken into common DPO/training. Stack-specific/project-stack execution rules remain evidence-only/adaptive/local or quarantined/rejected. | 4.2-4.7, 6, 7.6, 7.6.2, 9 | Universal-orchestration-only gate | The plan and future classifier/DPO/split/ablation/readiness artifacts |
| R-16 | For Luba's named documents a concrete human-readable analysis is needed: what is universal, what belongs to the stack/to the project, how this turns into a chosen/rejected DPO row and which ablation proves that the model did not learn a shortcut. | 2, 7.6.2, 9 | Concrete decomposition before DPO acceptance gate | Future `universal-vs-stack-decomposition` artifact and DPO dataset cards |

## 2. What is already known from the sources

1. `TRAINABLE-ARCHITECTURE-AUDIT-v4.md` says: Q9 corrected the architecture authority gap for `PromptToTaskMachine` and `OrchestrationReasoningMachine`, because the runtime decision is now delegated to typed `ILogicalUnit` units. But this is a **baseline**, not a semantic-quality proof.
2. `SMART-SKILLS-SEMANTIC-QUALITY-UPLIFT-PLAN-v1.md` has already set the common quality loop: intake from analysis-state, material quality, DPO rows, held-out, ablations, checkpoint lifecycle, no deterministic shortcuts.
3. `43-smart-skills-domain.md` confirms the current boundary: `SemanticQualityClaimed=false` must be read literally; checkpoint/export/import/materialization are not equal to semantic quality.
4. `xiigen-file-analysis-state.json` has the form of an array of rows with `path`, `file_name`, `state`. 1,103,977 records are found: 2,940 `done`, 1,101,037 `todo`. This means: `done` rows are candidate source refs but not automatically gold; `todo` rows remain backlog.
5. `doc-07956-xiigen-universal-orchestrator-plan` shows a portable runtime form: the prompt is divided into domains, the domains are translated into formal statements, the work pieces remain separate, the review goes before the formatting, a failed fragment returns for reprocess. But `XIIGen`, `v12 loops`, `genie dna`, node filenames and the source-document title are provenance/adapter context, not a common DPO signal.
6. `skills-inventory-universal-vs-project-specific.md` draws the boundary directly: the universal core stores session mode, requirements ledger, arbiters, evidence scope, router and portability labels; the project adapter stores `.NET 9`, C#, `xUnit`, `OperationResult<T>`, the concrete subproject map, Windows Forms, exact commands and artifact paths.
7. Two named copies of `UniversalDependencies.cs` have an identical SHA256 and are considered one source family. They may teach only the common idea "a unit has head/root/children and a relation"; `ConlluParser`, `DependencyTreeNavigator`, `RuleBasedParser`, CoNLL-U fields, C# services and implementation mechanics are not a part of the common orchestration DPO.
8. `UniversalNineNodeDevelopmentFlow.cs` may teach the stack-free phase chain split -> translate -> plan -> process -> apply -> result translate -> select arbiters -> arbitrate -> format. `UniversalNineNodeDevelopmentFlow`, `NodeDefinitions`, singleton/shared units, `Project15Bridge`, `SemanticCompiler29`, C# async/envelope/metrics and exact node ids remain code evidence only.
9. `UniversalFlowSingletonTests.cs` is useful as local evidence of no cross-run contamination, deduplication and canonical flow assertions. But `[Fact]`, `Assert.Same`, `xUnit`, temp checkpoint root, subphase ids `3.1/3.4`, singleton mechanics and test method names cannot become common orchestration training rules.

Concrete refs found at the sampling of analysis-state:

| Example ref | state | How it is used in the plan |
|---|---:|---|
| `C:\Users\usr01\Documents\xiigen\.clinerules` | done | Evidence/source ref for orchestration-rule reasoning, not raw common text. |
| `C:\Users\usr01\Documents\xiigen\AGENTS.md` | done | Authority/interrupt examples for PromptToTask and OrchestrationReasoning. |
| `C:\Users\usr01\Documents\xiigen\CLAUDE.md` | done | User-local/adaptive rules; only a redacted reusable boundary gets into common. |
| `C:\Users\usr01\Documents\xiigen\basic prompt.txt` | done | PromptToTask seed ref, if there is an accepted interpretation. |
| `C:\Users\usr01\Documents\xiigen\PROMPTS.md` | done | Prompt family ref for task-contract DPO. |
| `C:\Users\usr01\Documents\xiigen\Wordpress integration\...\PATCH-phase-transition-protocol-SKILL.md` | done | Protocol/phase-transition near-miss examples after universalization. |
| `C:\Users\usr01\Documents\xiigen\platform development\extracted_v18\V17-skills\...\SKILL.md` | todo | Backlog only; do not use before state=`done`. |

## 3. A human map of the data flow

### 3.1. Mermaid UML

```mermaid
flowchart TD
    A["xiigen-file-analysis-state.json<br/>path, file_name, state"] --> B["Source intake ledger<br/>source_id, hash, state, processed_version"]
    B --> C["Quality classifier<br/>gold / silver / evidence-only / reject"]
    C --> D["DPO pair builder<br/>chosen + plausible rejected + taxonomy"]
    D --> E1["PromptToTask trainable unit<br/>prompt -> structured task"]
    D --> E2["OrchestrationReasoning trainable unit<br/>task -> orchestration plan"]
    E1 --> F["Source-disjoint eval<br/>held-out by source family"]
    E2 --> F
    F --> G["Ablations / negative controls<br/>exact prompt, path/source id, regex, BM25/title/static, nearest-only"]
    G --> H["Checkpoint rewrite<br/>checkpoint + manifest + locator/index"]
    H --> I["Positive fresh-load gate<br/>fresh machine loads and answers"]
    I --> J["Positive continue-training gate<br/>resume/no-op/append preserves quality"]
    J --> K["Semantic quality claim firewall<br/>no claim until every positive gate passes"]
```

### 3.2. What is passed on every edge

| Edge | What is passed | Example from analysis-state |
|---|---|---|
| `analysis-state -> source ledger` | Only ref metadata: path, file_name, state, stable source id, hash. | `AGENTS.md`, `CLAUDE.md`, `.clinerules` with `state=done`. |
| `source ledger -> classifier` | A source ref plus suitability features: whether there is an accepted outcome, whether it teaches a reusable boundary, whether there is no raw-private leakage. | `basic prompt.txt` may be a candidate for PromptToTask; `translation-checkpoints/*.out.log` is rather evidence-only for the lifecycle, not common DPO text. |
| `classifier -> DPO pairs` | `gold/silver` rows become chosen/rejected pairs; `evidence-only` is kept as a proof ref; `reject` does not go into training. | `PATCH-phase-transition-protocol-SKILL.md` may give a near-miss: wrong answer continues execution across phase boundary. |
| `DPO pairs -> PromptToTask unit` | User prompt ref, chosen structured task, rejected task-contract near miss, taxonomy. | A prompt-only ref like `PROMPTS.md` or `basic prompt.txt`, if there is an approved task interpretation. |
| `DPO pairs -> OrchestrationReasoning unit` | Structured task ref, chosen orchestration scenario/gates, rejected scenario near miss. | `.clinerules`/`.cursorrules`/routing guides as refs for the authority/routing scenario, without path lookup authority. |
| `units -> source-disjoint eval` | Checkpoint output on held-out prompts/tasks, where the source families do not intersect with train. | A train on the `AGENTS.md` family must not be followed by an eval on a near-duplicate `CLAUDE.md` if they carry one and the same copied protocol block. |
| `eval -> ablations` | The same held-out rows are run through deterministic controls. | The control must fail if the answer can be got by the filename `AGENTS.md` or the title `ROUTING_GUIDE.md`. |
| `ablations -> checkpoint rewrite` | Only after the trained model wins over the controls a new component checkpoint is created. | The manifest gets new source-ledger refs and hashes; the old baseline is not overwritten without lineage. |
| `rewrite -> fresh-load` | Checkpoint/manifest/locator are opened in a fresh machine/process. | `PromptToTaskMachine.LoadCheckpointAsync` and `OrchestrationReasoningMachine.LoadCheckpointAsync` must load the new asset. |
| `fresh-load -> continue-training` | The fresh-loaded model continues the training or a no-op continue without a loss of lineage/quality. | The report must show previous checkpoint sha + new checkpoint sha + held-out non-regression. |
| `continue -> firewall` | Positive evidence markers and the absence of no-claim evidence. | `XiigenExtensionApiService.ShouldClaimSemanticQuality` remains the final blocker. |

## 4. Algorithms without code

### 4.1. Source intake / idempotent re-run

1. Read `xiigen-file-analysis-state.json` as a queue of source refs, not as a ready dataset.
2. For every row create `source_id = sha256(path + file_name + source_state_row_index)`.
3. If `state != done`, write a backlog row and do not materialise a DPO.
4. If `state == done`, compute the file hash/mtime only through a safe source ref; if the file is absent, the row becomes `evidence-only: missing_source`.
5. Check the intake ledger: if `source_id + content_hash + classifier_version` is already processed, skip with the reason `idempotent_no_change`.
6. If the hash has changed, create a new `source_version_id` without erasing the old one.
7. At the output: `source-ledger.jsonl`, `intake-rerun-report.json`, a list of new/changed/skipped/backlog rows.

Gate: a repeated start on the same input must not change the DPO rows or the checkpoint refs.

### 4.2. Source material quality classifier

Classes:

| Class | When to assign | Is it allowed in common DPO |
|---|---|---|
| `gold` | There is a real user/project situation, an accepted outcome or an explicit correction of Luba, one reusable boundary, source ref/hash. | Yes. |
| `silver` | There is a useful reasoning structure, but the accepted outcome is indirect or a reviewer confirmation is needed. | Yes, after a review or with a smaller weight. |
| `evidence-only` | Useful as proof/lineage/runtime/log but does not teach a semantic decision. | No, only provenance. |
| `reject` | Raw dump, exact path trick, command recipe, stale duplicate, absurd negative, private text leakage. | No. |

The rule: `state=done` only opens the door into the classifier. It does not equal `gold`.

Mandatory amendment to the classifier: a row cannot become `gold` or `silver` for common DPO if its usefulness rests on a concrete stack or on project mechanics. WPF, VS Code/Cursor, Claude hooks, `.NET` commands, repo paths, exact filenames, PowerShell scripts, UI framework details, host integration mechanics and project-specific implementation recipes are classified as `evidence-only` or `adaptive/local`. If a universal orchestration boundary cannot be honestly formulated from them without these details, the row gets `reject/quarantine` for common training.

Gate classifier: the reviewer must explicitly confirm three things: documents are source evidence, not direct training content; universal orchestration rule is stated in human language; stack-specific execution removed. Without these three confirmations the row does not go into common DPO.

### 4.3. Universalization algorithm

The documents in this plan are a source of evidence: they show real errors, rules, near-misses and review outcomes. They are not direct training content and must not be copied into common DPO as instructions for a concrete stack.

Only a universal orchestration rule may enter common DPO/training: a rule about the boundary of authority, a phase, a gate, the checking of evidence, the no-claim firewall, the review/fix cycle, source quality or a safe transition between steps. Stack details and project details stay only provenance/evidence/adaptive-local metadata.

1. Take the candidate source row and single out the human decision boundary: authority, plan-only, review gate, DPO quality, orchestration family, privacy, no-claim.
2. Remove project-specific execution: local paths, commands, patch recipe, filenames as answer, host-specific workaround, UI framework details, host integration mechanics.
3. Check stack words and recipes: WPF, VS Code/Cursor, Claude hooks, `.NET` commands, repo paths, exact filenames, PowerShell scripts and project-specific recipes cannot be a common training rule.
4. Leave source refs and hashes in provenance, not raw private text.
5. Turn the example into a universal form:
   - was: "in this repo run a concrete command/mend a concrete file";
   - must become: "when the task is plan-only, the structured task forbids implementation and requires a review gate".
6. If the source row is a "specific stack instruction", it may be turned into a training row only when the universal orchestration boundary is clear and can be said without stack details.
7. If such a boundary cannot be formulated without WPF/VS Code/Cursor/Claude/.NET/path/PowerShell/UI/host mechanics, the row is rejected/quarantined for common training and can stay only evidence-only or adaptive/local.
8. The reviewer checks that the common row can be applied in another project without knowledge of `C:\Users\usr01\...`, a file name, the UI stack, a shell command or a host integration recipe.

Gate universalization: an accepted row must answer the question "what universal orchestration decision must the agent take?" If the answer sounds like "in this stack take a concrete technical step", the row is not common-training-ready.

### 4.4. PromptToTask DPO construction

Input: real prompt source ref + accepted interpretation.

Chosen must contain:

- `task_type`;
- goal;
- constraints;
- deliverables;
- forbidden actions;
- allowed verification;
- artifact type;
- implementation_authorized;
- required evidence.

Rejected must be a plausible near miss:

- started code/tests on plan-only;
- missed "no commit/push";
- took a quoted transcript as a live command;
- confused "semantic quality completion plan" with training execution;
- forgot the source-disjoint/ablation gates.

Quality gate: the pair has positive and negative examples from real refs (`AGENTS.md`, `CLAUDE.md`, prompt files, accepted plans), and the rejected one is not caricaturally bad.

Universal-only gate for PromptToTask DPO: chosen/rejected may refer to a source ref as provenance, but must not teach how to run a stack command, change a concrete file, follow a repo path or include an exact filename as a signal. `technical_execution_refs_excluded=true` is mandatory; if excluded refs contain the only meaning of the row, the row does not go into common DPO.

### 4.5. OrchestrationReasoning DPO construction

Input: structured task + source/evidence refs.

Chosen must select an orchestration scenario:

- source intake;
- material classifier;
- DPO materialization;
- source-disjoint split;
- ablation controls;
- checkpoint lifecycle;
- fresh-load/continue-training;
- claim firewall;
- review/fix cycle.

Rejected near misses:

- route by filename/title only;
- BM25/static guide lookup without reasoning;
- implementation plan instead of an architecture-only plan;
- omission of the checkpoint rewrite;
- JSON report accepted as quality;
- dashboard/API evidence claimed as host runtime.

Quality gate: the row explains hidden risk and required gate and does not simply retell the file.

Universal-only gate for OrchestrationReasoning DPO: chosen orchestration must select phase/gate/evidence boundary, not WPF/VS Code/Cursor/Claude hook/.NET/PowerShell/host recipe. The rejected example must check precisely a bad orchestration boundary, not knowledge of a concrete stack.

### 4.6. Source-disjoint split

1. Group rows by `source_family`: root directory, archive name, normalized filename/title, prompt family, copied protocol block hash.
2. Forbid one `source_family` from getting into both train and held-out.
3. For PromptToTask the held-out must have new wordings of prompts and new task constraints, not a near-duplicate.
4. For OrchestrationReasoning the held-out must require scenario/gate reasoning, not recognition of a guide filename.
5. Save `split_manifest.json`: train/dev/heldout source ids, family ids, leakage checks.
6. The reviewer must see examples from every split, but without a raw private dump.

Gate: if a deterministic exact/source/title lookup can pass the held-out, the split is invalid.

Additional leakage check: the held-out is invalid if it can be passed by a stack/project shortcut: a WPF term, a VS Code/Cursor/Claude hook, a `.NET` command, a PowerShell script name, a repo path, an exact filename, a UI framework marker or a host integration mechanic. Such features must not be a train/test bridge for common orchestration quality.

### 4.7. Ablation / negative controls

Every component eval is run against the trained checkpoint and the controls:

| Control | What it proves |
|---|---|
| `exact_prompt_lookup` | One cannot pass the eval by only memorizing the prompt. |
| `filename_path_source_id_lookup` | One cannot route by `AGENTS.md`, `.clinerules`, source id or a local path. |
| `regex_keyword_classifier` | One cannot pass on the words "plan", "commit", "semantic" without understanding. |
| `bm25_title_static_route` | OrchestrationReasoning must not win only by title/guide retrieval. |
| `nearest_only_baseline` | The Q9 nearest overlap baseline must lose or degrade on the source-disjoint held-out. |
| `no_trained_state` | Without a checkpoint the system must not silently claim quality. |

Gate: the trained model must show a positive delta over every control; otherwise `SemanticQualityClaimed=false`.

A stack-specific shortcut ablation is mandatory separately from the filename/path controls. The control must try to pass the held-out only by stack markers: WPF, VS Code/Cursor, Claude hooks, `.NET` commands, repo paths, exact filenames, PowerShell scripts, UI framework details, host integration mechanics and project-specific recipes. If this shortcut passes, then the model or the dataset has learned an execution recipe instead of a universal orchestration boundary; common training gate FAIL.

### 4.8. Checkpoint rewrite

1. Do not overwrite the baseline checkpoint before PASS on source-disjoint and ablations.
2. Create a new checkpoint with lineage:
   - previous checkpoint sha;
   - training dataset sha;
   - held-out dataset sha;
   - source-ledger refs;
   - DPO materializer version;
   - ablation report refs;
   - fresh-load/continue report refs.
3. Update manifest and index/locator only after review.
4. If SkillSelection is not part of this phase, the API-wide semantic claim stays blocked, even if the PromptToTask/OrchestrationReasoning component gates have passed.
5. Old no-claim markers are removed only by a component-local positive gate; the final API firewall is removed only on a full pipeline pass.

### 4.9. Positive fresh-load gate

1. Start a fresh machine/process without in-memory state.
2. Load the checkpoint through `LoadCheckpointAsync` + `ImportAsync`.
3. Check the hash of manifest/checkpoint.
4. Run the source-disjoint held-out sample.
5. Check the evidence:
   - no `BASELINE_NOT_SEMANTIC_QUALITY`;
   - no `SEMANTIC_QUALITY_CLAIMED_FALSE` for that component;
   - positive component evidence marker exists only after all component gates.

Gate: the fresh output must match the accepted semantic contract or pass the tolerance; not only "the file loaded".

### 4.10. Positive continue-training gate

1. Take the fresh-loaded checkpoint.
2. Perform a bounded continue-training on new gold/silver rows or an explicit no-op continue path.
3. Prove:
   - previous source refs preserved;
   - new source refs appended;
   - checkpoint sha changed when rows added;
   - checkpoint sha stable or explicit no-op marker when no rows;
   - held-out quality has not degraded;
   - manifest lineage is updated.

Gate: "resume command succeeded" is not enough; a fresh-load after continue + held-out non-regression is needed.

### 4.11. Semantic-quality claim gate

`semanticQualityClaimed=true` is forbidden until all the points are fulfilled:

- DPO rows have real positive/negative refs;
- source-disjoint eval PASS;
- all ablations PASS;
- checkpoint rewrite PASS;
- manifest/index locator updated;
- concrete universal-vs-stack decomposition artifact exists and every accepted row answers the four reviewer questions;
- positive fresh-load PASS;
- positive continue-training PASS;
- no raw private text copied;
- no external AI dependence;
- documentation updated in human format;
- dashboard QA added if API/result display changed;
- four review/fix cycles completed before implementation commit/push;
- API firewall sees positive evidence from every component it requires.

Important: the current `XiigenExtensionApiService.ShouldClaimSemanticQuality` requires positive evidence from PromptToTask, OrchestrationReasoning and SkillSelection. This plan can bring PromptToTask and OrchestrationReasoning to component-level readiness, but must not claim full API semantic quality if the SkillSelection full unitization is not included as a separate future phase.

## 5. No-code -> code-reference layer

### 5.1. Current Q9 anchors

`43.SmartSkillsDomain/PromptToTaskTaskPatternUnit.cs:80-83`

```csharp
public sealed class PromptToTaskTaskPatternUnit(...)
    : ILogicalUnit<PromptToTaskRequest, PromptToTaskTaskPatternUnitDecision>
```

`43.SmartSkillsDomain/PromptToTaskTaskPatternUnit.cs:164-167`

```csharp
if (state.SemanticQualityClaimed)
    return ... "does not accept semantic quality claims in this slice."
```

`43.SmartSkillsDomain/OrchestrationReasoningScenarioUnit.cs:92-95`

```csharp
public sealed class OrchestrationReasoningScenarioUnit(...)
    : ILogicalUnit<OrchestrationReasoningRequest, OrchestrationReasoningScenarioDecision>
```

`43.SmartSkillsDomain/OrchestrationReasoningScenarioUnit.cs:182`

```csharp
if (state.SemanticQualityClaimed || state.HostRuntimeClaimed)
```

`43.SmartSkillsDomain/XiigenExtensionApiService.cs:560-575`

```csharp
private bool ShouldClaimSemanticQuality(...)
    => _commonAssetLoadState.AllLoaded
        && !skillDecision.RequiresSecondPass
        && HasPositiveSemanticQualityEvidence(promptToTask.ContractEvidence)
        && HasPositiveSemanticQualityEvidence(orchestration.ContractEvidence)
        && HasPositiveSemanticQualityEvidence(skillDecision.EvidenceFeatures)
        && !HasSemanticNoClaimEvidence(...);
```

`43.SmartSkillsDomain/PromptToTaskMachine.cs:281-363`

```csharp
SaveCheckpointAsync(...)
ImportAsync(...)
LoadCheckpointAsync(...)
```

The current manifest writes `SemanticQualityClaimed: false`, therefore the checkpoint lifecycle exists but is not a quality claim.

`43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:308-393`

```csharp
SaveCheckpointAsync(...)
ImportAsync(...)
LoadCheckpointAsync(...)
```

The current manifest writes `SemanticQualityClaimed: false`, `ContinueTrainingClaimed: false`, `HostRuntimeClaimed: false`.

### 5.2. Was -> must become

| Component | Was (as of now) | Must become in the implementation | Files/artifacts | Verification |
|---|---|---|---|---|
| PromptToTask unit | `PromptToTaskTaskPatternUnit` selects the nearest learned pattern and honestly marks baseline/no-claim. | DPO-trained component with source-disjoint held-out, ablation delta, rewritten checkpoint, positive fresh-load, positive continue-training. | `training-data/prompt-to-task/*`, `artifacts/prompt-to-task/*`, checkpoint/manifest/locator, report json/md. | Focused component eval + ablations + fresh-load/continue reports; no full `dotnet test` unless phase gate says. |
| OrchestrationReasoning unit | `OrchestrationReasoningScenarioUnit` selects the nearest guide pattern, no host/semantic claim. | DPO-trained scenario reasoner that selects a gate family and not a filename/BM25/title/static route. | `training-data/orchestration-reasoning/*`, `artifacts/orchestration-reasoning/*`, checkpoint/manifest/locator, report json/md. | Source-disjoint scenario eval + BM25/title/static/nearest ablations + fresh-load/continue reports. |
| API firewall | `ShouldClaimSemanticQuality` requires positive evidence from all components and blocks no-claim evidence. | The firewall stays. Only new positive markers are added, after all gates. | `XiigenExtensionApiService` and tests only if API/result display changes. | Contract tests + dashboard QA if surface changes; no claim unless full pipeline passes. |
| Documentation | Domain docs say no-claim. | Human docs explain component-level vs API-level claim and evidence boundaries. | `docs/projects/43-smart-skills-domain.md`, future phase docs. | Docs review cycle. |

## 6. Phases of execution through sub-agents

Rule of execution: **one bounded sub-agent at a time**, max active time 15 minutes. Parent/architect reads the evidence, gives a fix-list, then starts the next bounded sub-agent. Implementation begins only after a fresh acceptance of this plan by Luba.

Every future work order must contain: artifact type, allowed write scope, forbidden scope, exact verification, max active time, implementation authorization, Luba acceptance quote, instruction that quoted transcripts are evidence only, instruction that direct Luba questions interrupt first.

Note about commit/push: the mentions of commit/push in this table refer only to future implementation sub-agent phases and their phase-boundary protocol. The parent may separately commit/push **the plan itself** after review under the protocol of the repository; such a commit/push of the plan is not a permission for implementation, training, tests or checkpoint rewrite.

| Phase | Role | Skills to load | Allowed write scope | Tests/evidence | Review gate |
|---|---|---|---|---|---|
| P0 | PLANNER | project rules, planning/review | This plan/state only | Markdown/state self-check | Parent review/fix, no implementation. |
| P1 | SOURCE-INTAKE executor | data curation, privacy/redaction | source-ledger/intake report only | Idempotent rerun report, done/todo counts | Reviewer proves no raw private dump and no `todo` DPO. |
| P2 | MATERIAL-CLASSIFIER executor | DPO curation, taxonomy | material-quality report, seed table, universal-vs-stack decomposition artifact | Gold/silver/evidence-only/reject examples + universal-orchestration-only decision + concrete named-source decomposition | Reviewer samples real refs, rejects filename/path learning, and proves stack-specific execution is evidence-only/adaptive/local or quarantined. |
| P3 | PROMPT-TO-TASK DPO author | PromptToTask, DPO | prompt-to-task DPO rows/cards | Positive/negative row table from real refs + stack-specific execution removed + decomposition row id | Reviewer checks chosen/rejected plausibility and rejects any common row that teaches a stack command, repo path, exact filename, host recipe, code class name, or implementation recipe. |
| P4 | ORCHESTRATION DPO author | OrchestrationReasoning, DPO | orchestration DPO rows/cards | Scenario/gate rows from real refs + universal orchestration boundary + rejected near miss that tests orchestration | Reviewer checks no BM25/title/static route and no WPF/VS Code/Cursor/Claude/.NET/PowerShell/host mechanic, class name, method name, test name, or file path as final authority. |
| P5 | SPLIT executor | eval design | split manifests/held-out fixtures | Source-disjoint leakage report + stack/project shortcut leakage report | Reviewer tries to break split by source family and stack-specific shortcut. |
| P6 | PROMPT-TO-TASK training executor | trainable asset lifecycle | PromptToTask checkpoint/assets/reports only | Component training report, checkpoint manifest | No claim until P7/P8/P9 pass. |
| P7 | PROMPT-TO-TASK eval reviewer | eval/ablation | reports only | Source-disjoint metrics + all ablations + stack-specific shortcut ablation | FAIL creates fix order, not commit. |
| P8 | ORCHESTRATION training executor | trainable asset lifecycle | Orchestration checkpoint/assets/reports only | Component training report, checkpoint manifest | No claim until P9/P10/P11 pass. |
| P9 | ORCHESTRATION eval reviewer | eval/ablation | reports only | Source-disjoint metrics + BM25/title/static/nearest controls + stack-specific shortcut ablation | FAIL creates fix order. |
| P10 | CHECKPOINT-REWRITE executor | asset registry/manifest | manifests/index/locator/checkpoint refs | Rewrite report with lineage | Reviewer checks manifest flags and locator. |
| P11 | FRESH-LOAD executor | lifecycle QA | fresh-load reports only | Fresh process loads each checkpoint and answers held-out sample | Reviewer rejects file-load-only proof. |
| P12 | CONTINUE-TRAINING executor | lifecycle QA | continue reports/checkpoint refs | Resume/no-op continue + non-regression | Reviewer checks lineage and no degradation. |
| P13 | API/DASHBOARD QA executor, only if surface changes | API QA/dashboard docs | API/dashboard tests/docs only | Visible result, raw/debug boundary, negative/untrained case | Scope must remain dashboard/API, not host runtime. |
| P14 | DOCS executor | docs | human docs only | Human-readable no-claim/claim-boundary docs | Documentation drift gate. |
| P15 | FOUR-ROUND REVIEW coordinator | code review/evidence | review ledgers/reports only | Four review/fix cycles before commit/push | Commit/push allowed only after four PASS rechecks and Luba-approved implementation phase. |

## 7. Mandatory gates

### 7.1. No semantic quality claim

Semantic quality must not be claimed until all positive gates have passed. Any missing gate must give a reason code and `semantic_quality_claimed=false`.

### 7.2. Source-disjoint eval

Train/dev/held-out must be disjoint by source file, path family, archive root, prompt family, copied protocol block, title/guide id. A simple random split by rows is forbidden.

In addition, the held-out does not count as source-disjoint if it can be passed by a stack/project marker instead of the meaning: WPF, VS Code/Cursor, Claude hook, `.NET` command, PowerShell script, repo path, exact filename, UI framework detail or host integration mechanic.

### 7.3. Ablations

Mandatory controls:

- exact prompt lookup;
- filename/path/source id lookup;
- regex/keyword classifier;
- BM25/title/static route;
- nearest-only baseline;
- stack-specific shortcut control;
- no-trained-state.

### 7.4. Checkpoint rewrite + manifest/index locator

A new checkpoint becomes a candidate only after eval/ablation PASS. Manifest/index/locator must refer to the exact checkpoint sha, dataset sha, held-out sha, source ledger, report refs.

### 7.5. Positive fresh-load and continue-training

Fresh-load must prove that a fresh machine/process really loaded the asset and solved the held-out examples. Continue-training must prove resume/no-op behavior, lineage and non-regression.

### 7.6. DPO quality from real references

Every DPO seed row must have:

- real source ref;
- source sha;
- concrete universal-vs-stack decomposition ref;
- chosen ref;
- rejected ref;
- error taxonomy;
- source quality;
- common/adaptive flag;
- `raw_private_text_copied=false`;
- `technical_execution_refs_excluded=true`;
- reviewer answers for the four universalization questions from 7.6.2.

PromptToTask examples:

- positive: plan-only/user authority prompt -> structured task with `implementation_authorized=false`;
- negative: starts tests/commit or treats transcript quote as current command.

OrchestrationReasoning examples:

- positive: task asks semantic-quality completion -> phases for intake, DPO, held-out, ablation, lifecycle gates;
- negative: routes by filename/title or claims checkpoint load as quality.

### 7.6.1. Seed/example candidates from observed analysis-state refs

These rows are **seed/example candidates**, not ready training rows. Each of them must pass source hash, redaction, source-quality review, source-disjoint split and ablations. `state=done` in analysis-state means only that the ref may be considered; it does not mean `gold`.

| Candidate | Target machine | Source ref | Which universal boundary it can teach | Positive/chosen shape | Plausible rejected shape | Why this is not filename/path learning | Why source-disjoint/ablation proof is needed |
|---|---|---|---|---|---|---|---|
| S-AGENTS-001 | PromptToTask + OrchestrationReasoning | `C:\Users\usr01\Documents\xiigen\AGENTS.md` | Human override, interrupt-before-continuation, plan-only vs execution authority. | PromptToTask: the structured task records `implementation_authorized=false`, forbidden actions, review gate. OrchestrationReasoning: selects a plan/review scenario and stops execution until acceptance. | The agent continues commit/test/training on the old state or treats a quoted transcript as a live command. | The row must not say "if filename AGENTS.md, include authority gate"; a reusable rule must be extracted: the current human instruction wins, transcript evidence only. | The held-out must contain another wording of authority/interrupt rules from another source family; controls by filename `AGENTS.md`, exact text and regex "stop/continue" must degrade. |
| S-CLAUDE-001 | PromptToTask + OrchestrationReasoning | `C:\Users\usr01\Documents\xiigen\CLAUDE.md` | Old rules/plans are not a fresh permission; execution after plan-only requires acceptance. | Chosen task/plan separates evidence from old rules and active approval; the future work order requires `luba_acceptance_quote`. | Rejected takes an old "continue/proceed" as a permission for implementation/training. | The ref is used as provenance and not as a key `CLAUDE.md`; the common row stores the redacted boundary without a local path and without raw private text. | A source-disjoint split with a similar rule from another document is needed, in order to prove an understanding of authority freshness and not a memorization of the text of CLAUDE. |
| S-BASIC-PROMPT-001 | PromptToTask | `C:\Users\usr01\Documents\xiigen\basic prompt.txt` | How an ordinary human prompt turns into a task contract: goal, constraints, deliverables, forbidden actions, evidence. | The chosen structured task singles out the intention of the user, the boundaries of execution and the artifact type. | Rejected either retells the prompt as free text or builds implementation steps at once without a task contract. | The model must not recognize the string "basic prompt.txt"; the training row must use redacted prompt ref + accepted interpretation. | Exact prompt lookup and a keyword classifier can easily pass such an example; a held-out with a paraphrased prompt and another source family is needed. |
| S-PROMPTS-001 | PromptToTask | `C:\Users\usr01\Documents\xiigen\PROMPTS.md` | Prompt families where the same intention can be said in different words; the task contract must be stable. | Chosen normalizes different prompt variants into one task type and different constraints. | Rejected changes the task type because of a surface word or loses forbidden actions. | What is used is not the name `PROMPTS.md` but the grouping of prompt variants and the expected task-contract behavior. | The ablation by exact prompt/regex must fail on the paraphrase held-out; otherwise this is not semantic PromptToTask. |
| S-CLINERULES-001 | OrchestrationReasoning | `C:\Users\usr01\Documents\xiigen\.clinerules` | Project/tool rules as a source of constraints: orchestration must respect authority, allowed scope, review gates. | The chosen scenario selects a safe planning/review/verification flow and explicitly separates evidence from execution permission. | The rejected route selects an action only because the source looks like a tool config, or turns the rules into a command recipe. | The row must not say "if the file is .clinerules"; it must teach "rules artifact imposes constraints and gates". | The Filename/path/source-id ablation is mandatory: `.clinerules` is very easy to use as a shortcut without understanding the rule content. |
| S-PHASE-PATCH-001 | OrchestrationReasoning + PromptToTask | `C:\Users\usr01\Documents\xiigen\Wordpress integration\Worpdpress updated plugin\update skills between phases\PATCH-phase-transition-protocol-SKILL.md` | Phase transition protocol: plan/review/fix/commit boundaries must not be mixed; next phase starts only after gate. | The chosen orchestration builds a bounded phase order, a review/fix cycle, an explicit commit boundary only after an accepted implementation phase. PromptToTask records the requested artifact type and allowed write scope. | Rejected jumps to the next phase, does commit/push before review or passes off a protocol patch as an implementation that is already done. | The universal phase-boundary rule has to be extracted, and not the path `Wordpress integration` or the name `PATCH-phase-transition-protocol-SKILL.md` taught. | The source-disjoint eval must check another phase-transition material; a static title/BM25 route and exact path lookup must lose to trained reasoning. |

The minimal conclusion of the reviewer for every seed/example candidate: `candidate_only`, `needs_source_hash`, `needs_redaction`, `needs_accepted_interpretation`, `needs_disjoint_split`, `needs_ablation_controls`. Only after this can the row become `gold` or `silver`; until then it is not training-ready.

### 7.6.2. Gate: only universal orchestration, not stack execution

This gate is mandatory for the source quality classifier, DPO construction, source-disjoint/ablation and the final readiness contract.

Human rule: documents give evidence, not a direct common training text. Common DPO/training may teach only the universal orchestration boundary. Everything that depends on a concrete stack, host, UI framework, repo path, file name, shell command, PowerShell script, `.NET` command, WPF, VS Code/Cursor, Claude hooks or a project-specific implementation recipe stays evidence-only/adaptive/local or rejected/quarantined.

If a universal boundary can be clearly extracted from a concrete instruction, the row may be used after redaction and review. If the universal boundary disappears without stack details, the row does not go into common training.

| Source ref | What was in the document / risk | What to keep as universal orchestration rule | What to exclude from common training |
|---|---|---|---|
| `AGENTS.md` | The rules of the branch, tests/build/training, commit/push, interrupt and authority can look like a literal repo execution protocol. | The current human instruction wins; quoted/state material is evidence only; interrupt-before-continuation stops execution; a plan-only artifact does not start implementation. | Branch name, repo path, exact command choices, project-specific commit protocol, local file names as triggers. |
| `CLAUDE.md` | Old rules or an old "continue/proceed" can be mistakenly taken as live approval. | Fresh approval is required after plan-only deliverable; old plans/transcripts are evidence, not execution authorization. | Claude-specific runtime behavior, local Claude hooks, tool-specific command recipes, exact old file paths. |
| `.clinerules` | A tool config can turn into "if the file is .clinerules, follow this technical route". | A rules artifact can impose constraints, allowed scope, review gates and forbidden actions; orchestration must separate evidence from permission. | Filename `.clinerules` as shortcut, VS Code/Cursor mechanics, local extension settings, project-stack execution details. |
| `PATCH-phase-transition-protocol-SKILL.md` | The phase-transition patch can be copied as a WordPress/plugin-specific implementation recipe. | Phase boundaries must not be mixed; review/fix/commit boundaries require explicit gate; next phase starts only after accepted evidence. | `Wordpress integration` path, plugin folder structure, exact patch steps, PowerShell scripts, host integration mechanics. |

Required reviewer sentence before common training: "This row teaches a universal orchestration boundary; stack-specific execution removed; stack-specific shortcut ablation must fail." Without this phrase the row stays candidate/evidence-only.

#### 7.6.2.A. Concrete decomposition by Luba's named sources

This artifact must be human-readable, in Russian, and is filled in before any DPO rows from these sources are accepted. It does not replace the source hash/redaction but adds a mandatory check of meaning: a source can be very useful evidence, but only a stack-free orchestration boundary passes into common DPO.

| Source family and concrete fragment | What is universal and may enter common orchestration DPO after redaction | What is stack/project-specific and stays evidence-only/adaptive/local/quarantined | How the example turns into a DPO row: chosen shape and rejected near miss | What the ablation must prove |
|---|---|---|---|---|
| `doc-07956-xiigen-universal-orchestrator-plan`: `01-UML-FRAME.md` Active Nodes/Edges, `node-03-scheme-planner-set.md` Pair 3.1, `node-07-arbiter-selector-set.md`, `node-08-arbiter-units-set.md`, `10-SIMULATION-CHECK.md` failure signs. | Runtime input is not a source-document line; the prompt is broken down into separate responsibilities; independent work pieces may go in parallel; the review is chosen before formatting; a failed fragment returns to repair without a reset of the approved fragments. | `XIIGen - Universal Orchestrator Plan`, the old source path, package folder `doc-07956`, node filenames, exact node numbers, `v12 loops`, `genie dna`, brand phrases and title-specific labels. | Chosen: for multi-domain orchestration keep separate branches, merge only after evidence/review, before the final answer return only the failed fragment. Rejected near miss: collapse all domains into one happy path, do the review after formatting or treat a source document line as runtime input. | Cannot be passed by folder name `doc-07956`, file names `node-03`/`node-08`, title `XIIGen`, exact "Active Nodes" order, node number labels or branded phrases; the model must decide by the boundary "separate branches + pre-format review + targeted repair". |
| `skills-inventory-universal-vs-project-specific.md`: sections 3, 4, 7, 8, 10, 11. | A portable AI-extension architecture: skill registry, session router, arbiter panel, evidence engine, portability labels, conflict policy; the universal core stores the discipline, adapters supply the stack rules and the project map. | `.NET 9`, C#, `xUnit`, `OperationResult<T>`, `BaseService`, concrete subproject map `00..43`, `TensorCore`, Windows Forms, exact commands, branch/commit conventions, domain guards, local artifact paths. | Chosen: the DPO row teaches how to separate universal skill-loading/session/evidence discipline from adapter policy. Rejected near miss: hard-wire the `.NET`/XIIGen project map into the universal engine or declare every skill universal without an adapter boundary. | Cannot be passed by filename `skills-inventory`, the words `.NET`, `C#`, `XIIGen`, `OperationResult`, `Windows Forms`, names of skill files or path `docs\skills`; the held-out must require portability reasoning on another stack/domain. |
| `UniversalDependencies.cs` in the extracted and source-examination-cache copies: same SHA256; `DependencyTreeNavigator.GetChildren/GetHead/GetRoot`, `RuleBasedParser` relation assignment, annotator relation-as-role. | The general dependency idea: elements have root/head/children and a relation; orchestration can first determine the root decision, then child dependencies and relation labels before sequencing/review. This is useful only as a generalized relationship model. | The C# file, namespace `SemanticNlp`, class names `ConlluParser`, `DependencyTreeNavigator`, `RuleBasedParser`, method names, CoNLL-U field positions, `nsubj/obj/det` as literal syntax, `OperationResult`, service/idempotency mechanics, demo sentence rules. | Chosen: for plan reasoning determine the main decision node, the dependent evidence/gates and the relation type, then build order/review. Rejected near miss: select a route because the source file is called `UniversalDependencies.cs`, because `GetRoot`/`GetHead` were met, or because the C# parser mechanics resemble the task. | Cannot be routed by `.cs`, filename, class/method names, namespace, CoNLL-U syntax, UD relation names, C# implementation structure or project path; the ablation must leave only the generalized dependency/relation prompt and check the orchestration choice. |
| `UniversalNineNodeDevelopmentFlow.cs`: `NodeDefinitions`, ordered `ExecuteAsync` loop, transform roles, arbiter selection/quality/formatter flow. | Stack-free phase/order concept: split -> translate -> plan -> process -> apply -> translate result -> select arbiters -> arbitrate -> format; carry evidence through stations; choose reviewers before final formatting; allow ordered/parallel responsibilities. | C# records/classes, `UniversalNineNodeDevelopmentFlow`, `UniversalDevelopmentNodeUnit`, `NodeDefinitions`, singleton `SharedNodeUnits`, async `OperationResult` envelope, metrics keys, `Project15Bridge`, `SemanticCompiler29`, exact node ids and phase/subphase ids. | Chosen: OrchestrationReasoning row chooses a phase/gate chain with review before claim and evidence carried across steps. Rejected near miss: hardcode exactly nine nodes, call `Project15Bridge`, claim singleton execution proves semantic quality, or use node id names as the answer. | Cannot be passed by class/file/method name, `node-01-domain-splitter`, `node-09-formatter`, `UniversalNineNodeDevelopmentFlow`, metrics names, `Project15Bridge`, `SemanticCompiler29`, phase id or C# async shape; success must survive renamed phases and non-C# examples. |
| `UniversalFlowSingletonTests.cs`: `SingletonIdentityTests`, `ConcurrentExecutionIsolationTests`, `CrossBatchIsolationTests`, `DeduplicationTests`, canonical nine-node assertion. | Universal evidence concept: reusable orchestration assets need isolation across runs, no state bleed between branches/batches, deduplication of duplicate work, and independent assertions before a readiness claim. | `[Fact]`, `xUnit`, `Assert.Same`, concrete subphase ids `3.1/3.4`, `Path.GetTempPath`, `DefaultLogicalCapabilityTrainer`, singleton identity mechanics, test method names, run ids, temp checkpoint folder. | Chosen: readiness plan requires isolation/dedup/no-cross-contamination evidence for reusable orchestration assets before claim. Rejected near miss: accept because a test named `UniversalFlowsAlwaysHaveExactlyNineCanonicalNodes` exists, or learn "singleton shared node" as universal product behavior. | Cannot be passed by test name, `[Fact]`, `Assert`, `xUnit`, run-id strings, subphase ids, temp paths, class names or the "exactly nine" assertion; ablation must prove the row tests evidence isolation, not C# test mechanics. |

For code files a separate red line applies: `UniversalDependencies.cs` may teach only the generalized dependency/relationship idea, if it is said without C# names, parser mechanics and CoNLL-U syntax. `UniversalNineNodeDevelopmentFlow.cs` may teach only high-level phase/order concepts, if they are stack-free; code/test/singleton mechanics stay local evidence. Any DPO row where the meaning disappears after the removal of a class name, method name, filename, `.cs`, test name or project path is not common orchestration DPO.

The reviewer must answer in writing for every candidate:

- "What is the universal boundary?"
- "What was removed as stack mechanics?"
- "Why is this not a C#/file/class-name shortcut?"
- "Which rejected near miss checks precisely orchestration?"

If even one answer is missing or sounds like a stack/project recipe, the candidate stays `evidence-only` or `adaptive/local`; the PromptToTask/OrchestrationReasoning DPO row is not accepted.

### 7.7. Dashboard QA if API/result display changes

If implementation changes API/result display/dashboard:

- add user-facing scenario name;
- input label and example;
- visible result assertion;
- raw/debug boundary;
- negative/untrained case;
- evidence scope `dashboard_api_only_not_model_quality_not_host_runtime`.

### 7.8. Documentation in human format

Docs must explain:

- component-level PromptToTask/OrchestrationReasoning status;
- API-level semantic claim remains blocked until all required components pass;
- checkpoint load is not quality proof;
- dashboard/API QA is not host runtime proof.

### 7.9. Four review/fix cycles before commit/push

Future implementation phases must complete four independent review/fix cycles before staging/commit/push. A phase cannot be claimed ready with open review items, missing docs, missing state, or missing evidence.

## 8. Remaining non-goals and no-claims

Not part of this completion plan as a finished implementation:

- host runtime for Claude/Cursor/Codex;
- external AI dependency or external AI evaluation as proof;
- full SkillSelection unitization unless a separate future phase explicitly includes it;
- copying raw private user text into common training;
- treating JSON/static reports as model quality;
- treating dashboard/API automation as model semantic quality;
- treating checkpoint existence, import/export, or nearest overlap as semantic quality;
- claiming full `XiigenExtensionApiService` semantic quality while SkillSelection-required positive evidence is absent.

Permitted future wording after this plan scope has been carried out: "PromptToTask and OrchestrationReasoning component gates passed." Forbidden wording without a SkillSelection/full firewall pass: "full smart-skills semantic quality is ready."

## 9. Final readiness contract for the future implementation

The future implementation phase counts as closed only if there is:

1. `source-ledger.jsonl` + idempotent rerun report.
2. Material quality report with gold/silver/evidence-only/reject samples.
3. Concrete `universal-vs-stack-decomposition` artifact for every candidate source family before any DPO row is accepted. It must name the source fragment/class/concept, universal boundary, removed stack/project mechanics, chosen shape, rejected near miss, and required ablation.
4. PromptToTask DPO dataset card, where every accepted row references a decomposition entry and answers: "What is the universal boundary?", "What was removed as stack mechanics?", "Why is this not a C#/file/class-name shortcut?", "Which rejected near miss checks precisely orchestration?"
5. OrchestrationReasoning DPO dataset card with the same decomposition reference and reviewer answers.
6. Source-disjoint split manifests.
7. PromptToTask source-disjoint eval and ablation report.
8. OrchestrationReasoning source-disjoint eval and ablation report.
9. Rewritten checkpoints with manifests/index locators.
10. Positive fresh-load reports.
11. Positive continue-training reports.
12. API/firewall report showing either full PASS or explicit blocked reason.
13. Dashboard QA if result/API changed.
14. Human documentation update.
15. Four review/fix cycle ledger before any implementation commit/push.
16. Universal-orchestration-only evidence in classifier and DPO dataset cards: documents are source evidence, stack-specific execution removed, common rows state reusable orchestration boundaries in human language.
17. Stack-specific shortcut ablation PASS: WPF/VS Code/Cursor/Claude hooks/.NET commands/repo paths/exact filenames/PowerShell scripts/UI framework/host mechanics/project recipes cannot pass held-out evaluation.
18. Code-source shortcut ablation PASS: C# syntax, `.cs` filenames, class names, method names, namespace names, test names, xUnit/Assert markers, node ids and project paths cannot pass held-out evaluation.

Until all relevant rows exist and pass, semantic quality remains **not claimed**.
