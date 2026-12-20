# EXTENSION-IMPLEMENTATION-PLAN-v1.md
# STATUS: SUPERSEDED: the canonical plan is now `docs/plans/ORCHESTRATION-AND-PROMPT-TO-TASK-FULL-EXTENSIONS-PLAN-v3.md` (fuller and more exact about the code). This file is left as a short companion for reading; the only source of authority is v3.
# Part A: readable documentation of the CURRENT implementation. Part B: the forward plan (the TARGET state, not implemented yet).
# Date: 2026-06-04 | Branch: codex/chat-gpt-5.5 | Area: 43.SmartSkillsDomain

---

## §0. Class diagram: current state

```mermaid
classDiagram
    class ILearningMachine {
        <<interface Level 5>>
        +TrainBatchAsync()
        +EvaluateAsync()
        +ExportAsync()
        +ImportAsync()
        +GetOrchestratorAsync()
    }

    class ILogicalOrchestrator {
        <<interface Level 4>>
        +RunAsync(LogicalOrchestratorRequest)
    }

    class SkillSelectionMachine {
        <<TRAINABLE implemented>>
        -_candidatePositionWeights Dictionary~int,int~
        +TrainMachineBatchAsync()
        +DecideFromTrainedState()
        +ExportAsync()
        +ImportAsync()
        +GetOrchestratorAsync()
    }

    class SkillSelectionOrchestrator {
        <<Level 4 implemented>>
        +RunAsync()
    }

    class PromptToTaskMachine {
        <<STUB deterministic>>
        +Translate(PromptToTaskRequest)
        Always returns not_ready
    }

    class OrchestrationReasoningMachine {
        <<STUB deterministic>>
        +Plan(OrchestrationReasoningRequest)
        Always returns not_ready
    }

    class SkillSelectionRequest {
        +Prompt
        +ProjectRoot
        +AvailableSkillIds
        +HostFacts
        +UserPromptSourceEntryId
    }

    class SkillSelectionDecision {
        +SelectedSkillIds
        +RejectedSkillIds
        +EvidenceFeatures
        +Confidence
        +RequiresSecondPass
        +DecisionText
    }

    class SkillSelectionCheckpoint {
        +CandidatePositionWeights Dictionary~int,int~
        +TrainedPairIds
        +TrainedPromptKeys
        +AccuracyAtExport
    }

    ILearningMachine <|.. SkillSelectionMachine : implements
    ILogicalOrchestrator <|.. SkillSelectionOrchestrator : implements
    SkillSelectionMachine --> SkillSelectionOrchestrator : GetOrchestratorAsync() returns
    SkillSelectionMachine --> SkillSelectionRequest : accepts as input
    SkillSelectionMachine --> SkillSelectionDecision : gives the decision
    SkillSelectionMachine --> SkillSelectionCheckpoint : saves/loads
    PromptToTaskMachine ..> ILearningMachine : does NOT implement
    OrchestrationReasoningMachine ..> ILearningMachine : does NOT implement
```

**Note to the diagram.** The dashed arrows labeled "does NOT implement" mean that the class is deliberately not attached to the hierarchy: these are stubs. Only `SkillSelectionMachine` is a full member of the hierarchy `ILearningMachine`.

---

## §1. Description of the algorithms: current implementation (originally in Russian)

### 1.1 PromptToTask: "Turning a prompt into a task"

**What it does today:** Accepts a user request (prompt) and returns a structured answer stating that the inference is not implemented yet. This is a deliberate stub: the class exists, the contracts are defined, but the algorithm inside is intentionally empty.

**Algorithm (simplified):**
1. Gets the object `PromptToTaskRequest` with the fields: the identifier of the prompt, the text of the prompt itself, its SHA-256 hash, the source of the origin, the user's language, constraints and context fields.
2. Returns `StructuredTaskContract` with the fixed value `TaskType = "not_ready_no_semantic_task"`, that is, it always says "the task is not defined, the inference is not ready".
3. If a loader of the trained state (`IPromptToTaskLearnedStateLoader`) was passed when the machine was created, the machine accepts it but does not use it anyway: the path to the inference is not implemented even when the state is present.

**Honest assessment:** This is not a trained model. This is a skeleton: the right interfaces, the right data types, but there is no algorithm that would analyse the prompt and give a meaningful result. The DPO signal (for the future training) is described in the contracts but is not written to any storage.

**Status:** DETERMINISTIC STUB

---

### 1.2 OrchestrationReasoning: "Planning of the orchestration"

**What it does today:** Accepts a structured task (the result of PromptToTask) and must give a plan of which steps and components are needed for performing it. Today this is also a stub.

**Algorithm (simplified):**
1. Gets `OrchestrationReasoningRequest`: it includes the identifier of the request, the structured task from PromptToTask, references to the state of the guide model, identifiers of corpus packages, the adaptive context and policies.
2. Returns `OrchestrationScenarioPlan` with the fixed `ScenarioId = "not-ready-no-orchestration-inference"`: it always says "the plan is not ready".
3. The risk field (`RiskFlags`) always contains the flag `"NO_ORCHESTRATION_INFERENCE_IMPLEMENTED"`.
4. Similarly to PromptToTask, it can accept a loader of the trained state through the constructor but does not use it.

**Honest assessment:** The same situation as with PromptToTask. The right structure, the right types, but there is no planning algorithm inside. The machine is not registered in the main orchestrator (`15.OrchestratorModel`), therefore even if it worked, the system would not call it automatically.

**Status:** DETERMINISTIC STUB

---

### 1.3 SkillSelection: "Choice of the needed skills"

**What it does today:** This is the only one of the three components that is really trained. The machine stores numeric weights for the positions of the candidate skills, updates them during training on pairs "right choice / wrong choice" and uses them at the inference.

**Training algorithm (simplified):**
1. Accepts a list of pairs `SkillSelectionMachinePair`: every pair contains a prompt, the "right" decision (chosen) and the "wrong" decision (rejected).
2. For every pair calls the internal method `LearnPair()`, which updates the dictionary `_candidatePositionWeights`: the numeric weights for the positions of the candidates.
3. Returns the training result with `ContractOnly: false`, that is, the state really changes. **But it is important (honestly):** `LearnPair()` is a **positional frequency counter**: it does `_candidatePositionWeights[index]++` for the position of every chosen skill. This is a statistical heuristic "by the position of the candidate" and **not semantic learning**. This agrees with the fact that `AccuracyAtExport = 0.0`, and `EvaluateAsync` returns `PassesGate=false`.

**Inference algorithm (simplified):**
1. Gets `SkillSelectionRequest` with the prompt, the project root, the available skill identifiers, the host data and the identifier of the source.
2. If there are no weights, returns `NO_TRAINED_STATE_AVAILABLE`.
3. If there are weights, chooses the best candidate by the positional weights, forms the list of the chosen and rejected skills, gives the confidence (`Confidence`) and an explanation of the decision.

**Algorithm of saving/loading (ExportAsync/ImportAsync):**
1. `ExportAsync`: checks the directory of saving, calls `SaveCheckpointAsync`, which serialises `SkillSelectionCheckpoint` (including the dictionary of the weights) and the manifest `SkillSelectionCheckpointManifest` into files.
2. `ImportAsync`: checks the identifier of the machine and the domain tag, reads the files of the checkpoint and the manifest, restores the weights through `LoadCheckpoint`.

**Orchestrator:** `GetOrchestratorAsync()` returns `SkillSelectionOrchestrator`, which implements the interface `ILogicalOrchestrator` (level 4 of the hierarchy). This means that the component can be called through the standard orchestration mechanism.

**Honest assessment:** SkillSelection is a really working trainable component. The weights are updated, the result of the inference depends on the trained state, ExportAsync/ImportAsync are implemented and save/restore the state on disk. However: the method `EvaluateAsync` returns zeros ("scaffold only"), the method `TrainBatchAsync` (the common interface ILearningMachine) also returns zeros. There is no training runner: the training cannot be started automatically. In `15.OrchestratorModel` it is NOT registered (confirmed: a search over 15.OrchestratorModel does not find SkillSelection, PromptToTask or OrchestrationReasoning).

**Status:** PARTLY READY (TRAINABLE, persistence implemented, runner missing)

---

## §2. Detailed information by components

### 2.1 PromptToTask

| Element | Fact |
|---------|------|
| Main class | `PromptToTaskMachine` in `43.SmartSkillsDomain/PromptToTaskMachine.cs` |
| Interface | A simple `sealed class`: does NOT implement `ILearningMachine` |
| Key method | `Translate(PromptToTaskRequest) -> OperationResult<PromptToTaskResponse>` (~line 37) |
| Returns | `TaskType = "not_ready_no_semantic_task"` always |
| Constant of the state | `LoadedStateReadyStatus = "loaded_state_ready_no_inference_implemented"` |
| Indexing | DETERMINISTIC: is not trained, does not change |
| DPO signal | Described in `PromptToTaskContracts.cs`: only a contract, is not written |
| Orchestrator | Not registered in `15.OrchestratorModel` |
| Training runner | ABSENT |

**Label:** ⚠️ STUB

---

### 2.2 OrchestrationReasoning

| Element | Fact |
|---------|------|
| Main class | `OrchestrationReasoningMachine` in `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs` |
| Interface | A simple `sealed class`: does NOT implement `ILearningMachine` |
| Key method | `Plan(OrchestrationReasoningRequest) -> OperationResult<OrchestrationReasoningResponse>` (~line 37) |
| Returns | `ScenarioId = "not-ready-no-orchestration-inference"` always |
| Risks | `RiskFlags` always contains `"NO_ORCHESTRATION_INFERENCE_IMPLEMENTED"` |
| Constants | `NotTrainedStatus = "not_trained_no_learned_guide_state"`, `LoadedGuideStateReadyStatus = "loaded_guide_state_ready_no_inference_implemented"` |
| Inference | DETERMINISTIC: is not trained, does not change |
| DPO signal | Described in `OrchestrationReasoningContracts.cs`: only a contract, is not written |
| Orchestrator | Not registered in `15.OrchestratorModel` |
| Training runner | ABSENT |

**Label:** ⚠️ STUB

---

### 2.3 SkillSelection

| Element | Fact |
|---------|------|
| Main class | `SkillSelectionMachine` in `43.SmartSkillsDomain/SkillSelectionMachine.cs` (line 10–12) |
| Interface | Implements `ILearningMachine<SkillSelectionDomain>` + `IMachineTraining<SkillSelectionDomain>` |
| State | `_candidatePositionWeights = new Dictionary<int, int>()` (line 27) |
| Training | `TrainMachineBatchAsync` → `LearnPair()` updates the weights (lines 41–55), `ContractOnly: false`. **Type of training: positional frequency counter (`_candidatePositionWeights[index]++`), NOT semantic learning** |
| Inference | `DecideFromTrainedState`: chooses by the weights; without weights `NO_TRAINED_STATE_AVAILABLE` (lines 57–93) |
| Export | `ExportAsync`: implemented, checks the folder, calls `SaveCheckpointAsync` (lines 158–170, 211–229) |
| Import | `ImportAsync`: implemented, reads the files of the checkpoint and the manifest, restores the weights (lines 173–209) |
| `TrainBatchAsync` | Returns zeros ("contract scaffold only"): the common interface ILearningMachine is not ready |
| `EvaluateAsync` | Returns zeros, `PassesGate: false` (lines 143–156) |
| Orchestrator | `GetOrchestratorAsync()` returns `SkillSelectionOrchestrator : ILogicalOrchestrator` (Level 4) |
| Registration | NOT registered in `15.OrchestratorModel` (confirmed by a search: SkillSelection/PromptToTask/OrchestrationReasoning are absent in 15.OrchestratorModel) |
| Training runner | ABSENT |
| DPO writer | ABSENT: the pairs are not saved automatically |

**Label:** 🔶 PARTLY READY

---

## §3. Summary table of the readiness

| Component | Inference | Training (LearnPair) | Persistence (Export/Import) | DPO writer | Training runner | Registration in the orchestrator |
|------------|----------|----------------------|---------------------------------|--------------|-----------------|---------------------------|
| PromptToTask | ⚠️ stub | ⚠️ none | ⚠️ none | ⚠️ only a contract | ⚠️ none | ⚠️ none |
| OrchestrationReasoning | ⚠️ stub | ⚠️ none | ⚠️ none | ⚠️ only a contract | ⚠️ none | ⚠️ none |
| SkillSelection | 🔶 works when there are weights | 🔶 a frequency counter by position (`ContractOnly: false`), not semantics | ✅ implemented (files on disk) | ⚠️ none | ⚠️ none | ⚠️ there is an orchestrator, but it is NOT registered in 15.OrchestratorModel |

**Legend:**
- ✅ implemented: the code is written and works
- 🔶 partly: a part of the functionality is implemented
- ⚠️ stub / none: the code is absent or returns a fixed "not ready"

---

## §4. Known gaps (the GAP list from the reconnaissance)

| GAP | Component | Description |
|-----|------------|----------|
| GAP-1 | PromptToTask | Not in the ILearningMachine hierarchy. The inference is not implemented. The training runner is absent. |
| GAP-2 | OrchestrationReasoning | Not in the ILearningMachine hierarchy. The inference is not implemented. The training runner is absent. |
| GAP-3 | SkillSelection | The training runner is absent. The registration in 15.OrchestratorModel is not confirmed. |
| GAP-4 | All three | The DPO signals are only contracts. There is no writer/saver of real pairs. |
| GAP-5 | PromptToTask, OrchestrationReasoning | There are no ILogicalUnit/ILogicalFlow wrappers: there is no entry point into the ILearningMachine hierarchy. |

**Note:** GAP-6 from the original reconnaissance (ExportAsync/ImportAsync NOT_READY for SkillSelection) is refuted by a direct reading of the code. These methods are **implemented** in `SkillSelectionMachine.cs` (lines 158–229) with real file I/O. The reconnaissance map was outdated in this point.

---

*Part A describes the code IN ITS CURRENT STATE. Below is Part B: the forward plan (the target state, not implemented yet).*

---

## PART B: Forward plan (target state, NOT implemented yet)

> **Everything described below is the target state. None of this is implemented yet. The implementation will start only after Luba's explicit approval.**

---

### §B0: Target class diagram (Mermaid classDiagram, imported into draw.io)

```mermaid
classDiagram
    direction TB

    class ILearningMachine {
        <<interface>>
        +TrainBatchAsync()
        +EvaluateAsync()
        +ExportAsync()
        +ImportAsync()
        +GetOrchestratorAsync()
    }

    class ILogicalOrchestrator {
        <<interface>>
        +RunAsync(LogicalOrchestratorRequest) LogicalOrchestratorResult
    }

    class ILogicalFlow {
        <<interface>>
        +ExecuteAsync(LogicalFlowRequest) LogicalFlowResult
    }

    class ILogicalUnit {
        <<interface>>
        +ExecuteAsync(LogicalUnitRequest) LogicalUnitResult
    }

    class PromptToTaskMachine {
        CommonModel: checkpoint+manifest
        +TrainBatchAsync()
        +EvaluateAsync()
        +ExportAsync()
        +ImportAsync()
    }

    class OrchestrationReasoningMachine {
        CommonModel: checkpoint+manifest
        +TrainBatchAsync()
        +EvaluateAsync()
        +ExportAsync()
        +ImportAsync()
    }

    class SkillSelectionMachine {
        CommonModel: checkpoint+manifest
        +TrainBatchAsync()
        +EvaluateAsync()
        +ExportAsync()
        +ImportAsync()
    }

    class PromptToTaskUnit {
        <<ILogicalUnit wrapper>>
        +ExecuteAsync(UserPrompt) StructuredTaskContract
    }

    class OrchestrationReasoningUnit {
        <<ILogicalUnit wrapper>>
        +ExecuteAsync(StructuredTaskContract) OrchestrationScenarioPlan
    }

    class SkillSelectionUnit {
        <<ILogicalUnit wrapper>>
        +ExecuteAsync(OrchestrationScenarioPlan) SkillSelectionDecision
    }

    class PromptToTaskFlowAdapter {
        <<registered in 15.OrchestratorModel>>
        +ExecuteAsync(LogicalFlowRequest)
    }

    class OrchestrationReasoningFlowAdapter {
        <<registered in 15.OrchestratorModel>>
        +ExecuteAsync(LogicalFlowRequest)
    }

    class SkillSelectionFlowAdapter {
        <<registered in 15.OrchestratorModel>>
        +ExecuteAsync(LogicalFlowRequest)
    }

    class CommonModel {
        <<base weights, llm_mvp_core>>
        checkpoint
        manifest
        +AtomicWrite()
    }

    class AdaptiveModel {
        <<per-user delta, user side>>
        adaptiveOverlay
        +IncrementalTrain(DPO-pair)
    }

    class InferenceEngine {
        <<Inference = base + overlay>>
        +Infer(input) output
    }

    class XiigenExtensionApiContract {
        <<extension boundary>>
        +Handle(XiigenExtensionRequest) XiigenExtensionResponse
    }

    class CursorExtension {
        <<host extension>>
    }

    class ClaudeExtension {
        <<host extension>>
    }

    class CodexExtension {
        <<host extension>>
    }

    ILearningMachine <|.. PromptToTaskMachine : implements
    ILearningMachine <|.. OrchestrationReasoningMachine : implements
    ILearningMachine <|.. SkillSelectionMachine : implements

    ILogicalOrchestrator <|.. ILearningMachine : GetOrchestratorAsync()

    ILogicalUnit <|.. PromptToTaskUnit : implements
    ILogicalUnit <|.. OrchestrationReasoningUnit : implements
    ILogicalUnit <|.. SkillSelectionUnit : implements

    ILogicalFlow <|.. PromptToTaskFlowAdapter : implements
    ILogicalFlow <|.. OrchestrationReasoningFlowAdapter : implements
    ILogicalFlow <|.. SkillSelectionFlowAdapter : implements

    PromptToTaskMachine --> PromptToTaskUnit : is wrapped in
    OrchestrationReasoningMachine --> OrchestrationReasoningUnit : is wrapped in
    SkillSelectionMachine --> SkillSelectionUnit : is wrapped in

    PromptToTaskUnit --> PromptToTaskFlowAdapter : is adapted to
    OrchestrationReasoningUnit --> OrchestrationReasoningFlowAdapter : is adapted to
    SkillSelectionUnit --> SkillSelectionFlowAdapter : is adapted to

    PromptToTaskMachine --> CommonModel : "checkpoint+manifest (atomic write)"
    OrchestrationReasoningMachine --> CommonModel : "checkpoint+manifest (atomic write)"
    SkillSelectionMachine --> CommonModel : "checkpoint+manifest (atomic write)"

    AdaptiveModel --> InferenceEngine : "adaptiveOverlay"
    CommonModel --> InferenceEngine : "base weights"

    PromptToTaskMachine --> InferenceEngine : uses
    OrchestrationReasoningMachine --> InferenceEngine : uses
    SkillSelectionMachine --> InferenceEngine : uses

    CursorExtension --> XiigenExtensionApiContract : "XiigenExtensionRequest"
    ClaudeExtension --> XiigenExtensionApiContract : "XiigenExtensionRequest"
    CodexExtension --> XiigenExtensionApiContract : "XiigenExtensionRequest"

    XiigenExtensionApiContract --> PromptToTaskUnit : "StructuredTaskContract"
    XiigenExtensionApiContract --> OrchestrationReasoningUnit : "OrchestrationScenarioPlan"
    XiigenExtensionApiContract --> SkillSelectionUnit : "SkillSelectionDecision"

    PromptToTaskUnit ..> AdaptiveModel : "DPO-pair"
    OrchestrationReasoningUnit ..> AdaptiveModel : "DPO-pair"
    SkillSelectionUnit ..> AdaptiveModel : "DPO-pair"
```

*Dashed line = target, not implemented yet.*

---

### §B1: Description of the target algorithms (originally in Russian, without code, with references to the classes)

#### 1. PromptToTask (target)

**Target state.** The class `PromptToTaskMachine` must implement the interface `ILearningMachine`: become a full trainable member of the hierarchy. Today the contracts for this machine exist in `43.SmartSkillsDomain/PromptToTaskContracts.cs`, but there is no real training and inference: any call returns the stub `not_ready`. In the target state:

- `PromptToTaskMachine` contains trained weights and, when `ExecuteAsync` is called through the wrapper `PromptToTaskUnit` (which implements `ILogicalUnit`), returns a real structured result of the type `StructuredTaskContract` on the basis of these weights and not a stub string.
- The persistence is implemented after the sample of the already working `SkillSelectionMachine`: an atomic write of the checkpoint file and the manifest file. No partial writes: either both files are updated atomically or neither.
- The DPO writer forms the pairs `(chosen, rejected)` during the work of the machine and saves them in the storage for the subsequent training.
- The training runner reads the accumulated DPO pairs, trains `PromptToTaskMachine`, updates checkpoint+manifest.
- `PromptToTaskFlowAdapter` is registered in `15.OrchestratorModel` and becomes the entry point through the standard `ILogicalFlow`.
- As input the unit accepts the user prompt in a raw form; as output it gives a structured task (`StructuredTaskContract`) suitable for the handover to the next step of the pipeline.

#### 2. OrchestrationReasoning (target)

**Target state.** The class `OrchestrationReasoningMachine` repeats the same circuit: implements `ILearningMachine`, is wrapped in `OrchestrationReasoningUnit` (which implements `ILogicalUnit`), registers `OrchestrationReasoningFlowAdapter` in `15.OrchestratorModel`. The contracts for this machine are fixed in `43.SmartSkillsDomain/OrchestrationReasoningContracts.cs`. In the target state:

- The inference reads the trained weights and returns a real plan of the orchestration scenario (`OrchestrationScenarioPlan`) and not the stub `not-ready`.
- Persistence: the same atomic scheme checkpoint+manifest.
- The DPO writer records the orchestration choices and forms pairs for the training.
- The training runner trains the machine on the accumulated pairs.
- The input of the unit is a structured task (`StructuredTaskContract`) from `PromptToTaskUnit`; the output is a plan of the orchestration scenario (`OrchestrationScenarioPlan`), passed further to `SkillSelectionUnit`.

#### 3. SkillSelection (target)

**Target state.** `SkillSelectionMachine` already has a working persistence (ExportAsync/ImportAsync are implemented). However, the choice of a skill inside the machine relies on a positional frequency counter (`_candidatePositionWeights[index]++`) and not on trainable semantic features. In the target state:

- The counter of positions is replaced by a real trainable selector: the decision is taken on the basis of semantic features of the request and the context, trained through DPO pairs, and not by the frequency of the candidate's position.
- The already real persistence is kept and supplemented by a DPO writer for accumulating training pairs.
- The training runner starts the training on these pairs.
- `SkillSelectionFlowAdapter` is registered in `15.OrchestratorModel`.
- Readiness criterion: `EvaluateAsync` returns `PassesGate=true` with a numerically measured accuracy; in the decision path there is no choice exclusively by the position of the candidate.

#### 4. Separation common/adaptive model (target)

**Target state.** The model layer is divided into two clearly delimited levels:

- **CommonModel (the common model)**: the base weights that we train. It lives in the repository `llm_mvp_core` (the directory checkpoint+manifest). We create, save, import, export and upgrade it. This is the very training on our DPO sets. The user does not write to the common model directly.
- **AdaptiveModel (the adaptive model)**: a per-user delta (an overlay on top of the base weights). It lives on the user side, not in our repository. It is trained exclusively on DPO pairs formed from the interactions of the concrete user.
- **Inference** = common base + adaptive overlay. `InferenceEngine` joins both sources at every request.
- Only we perform the upgrade of the common model; the user's training writes only to the adaptive overlay and does not affect the common one.

#### 5. Cold-path: "not found → ask the AI → DPO → train the adaptive one" (target)

**Target state.** If a request has passed through `PromptToTaskUnit` → `OrchestrationReasoningUnit` → `SkillSelectionUnit` and the confidence of the result turned out to be below the threshold (or the answer is not found), the cold-path is started:

1. The extension addresses the configured external AI: the only permitted external dependency. The call takes place only when explicitly enabled and only when there is a permission (gated).
2. The answer of the external AI is processed: DPO pairs of the form `(chosen = confirmed answer, rejected = failed local attempt)` are formed.
3. The pairs are added to the adaptive set of the concrete user.
4. An incremental continued training of `AdaptiveModel` of this user on the new pairs is started.
5. The request is repeated locally with the updated adaptive model.

The whole cold-path is local logic from llm_mvp_core, except for the only explicitly permitted call of the external AI.

#### 6. Online improvement: "change → improve the user's model" (target)

**Target state.** When the user corrects or refines the result of the system's work, the correction event automatically initiates a cycle of improvement:

1. From the pair "the original result of the system - the user's correction" a new DPO pair is formed: the user's correction becomes `chosen`, the original result becomes `rejected`.
2. `AdaptiveModel` of this user gets an incremental training step on this pair.
3. At the next request of the same type the adaptive model takes this correction into account.

An ablation test must prove that the gain of accuracy is explained by the adaptive delta and not by a deterministic lookup: when the overlay is switched off, the result must return to the base accuracy of the common model.

#### 7. The boundary of the Extension API (target)

**Target state.** The host extensions (`CursorExtension`, `ClaudeExtension`, `CodexExtension`) interact with the system exclusively through `XiigenExtensionApiContract`. The contracts `XiigenExtensionRequest`, `XiigenExtensionResponse` and `XiigenDebugTrace` are already fixed in the file `43.SmartSkillsDomain/XiigenExtensionApiContracts.cs`: this is a ready foundation of the boundary. In the target state:

- The host passes a concrete task to `XiigenExtensionRequest` and gets a concrete answer in `XiigenExtensionResponse`. No internal kitchen is visible from outside.
- The host has no direct access to the machines (`PromptToTaskMachine`, `OrchestrationReasoningMachine`, `SkillSelectionMachine`), the checkpoint files, the manifest files, the DPO storage and `AdaptiveModel`.
- `XiigenExtensionApiContract` itself routes the call through `PromptToTaskUnit` → `OrchestrationReasoningUnit` → `SkillSelectionUnit` and activates the cold-path if necessary.
- All missing operations not covered by the current contract are added to it as a forward extension, but within the same boundary.

#### 8. Ban on external tools (target/rule)

**Target state.** This is at the same time an architectural rule and a target:

- The only permitted external AI call is the cold-path "ask the AI" (§B1.5), and it is protected by an explicit enabling and a permission.
- All other steps of the pipeline (`PromptToTaskUnit`, `OrchestrationReasoningUnit`, `SkillSelectionUnit`, `InferenceEngine`, the DPO writer, the training runner) are exclusively local logic implemented from scratch in `llm_mvp_core`.
- No external AI services, external ML frameworks or third-party instruments are used without Luba's explicit permission.
- An extension that violates this rule cannot be considered compliant with this plan.

---

*Part B is the target state. The implementation does not start before Luba's explicit approval.*

---

## §B2: Roadmap of the phases (forward)

| Phase | What we do | Class / file | Gate B (measurable readiness condition) | Closes |
|------|-----------|--------------|---------------------------------------|-----------|
| F1 | PromptToTask → a trainable unit: implements ILearningMachine + an ILogicalUnit wrapper; persistence checkpoint+manifest (atomically, the sample is SkillSelection); a DPO writer; a training runner; registration of ILogicalFlow in 15.OrchestratorModel | PromptToTaskMachine, PromptToTaskContracts.cs, 15.OrchestratorModel/Logical | A live call of translating a prompt returns a real task from the trained state (NOT the string not_ready); export→import restores the same state; the registered flow is really called | GAP-1, GAP-5 |
| F2 | OrchestrationReasoning → a trainable unit: the same circuit | OrchestrationReasoningMachine, OrchestrationReasoningContracts.cs, 15.OrchestratorModel/Logical | A live call of planning returns a real scenario from the trained state (NOT the string not-ready); registered; export→import round-trips | GAP-2, GAP-5 |
| F3 | SkillSelection upgrade: replace the positional frequency counter by a trainable semantic selector; keep the persistence; add a DPO writer and a runner; registration in 15 | SkillSelectionMachine.cs, SkillSelectionContracts.cs, 15.OrchestratorModel/Logical | EvaluateAsync gives PassesGate=true with a real accuracy; registered; in the decision path there is no choice only by the position | GAP-3, GAP-4 |
| F4 | Separation common/adaptive: the directory of the common checkpoint+manifest IN THE REPO (we train/save/export/import/upgrade); the format of the adaptive overlay on the user side; inference = base + overlay | a new directory of models in the repo + manifest; loader base+overlay | The common model is loaded from the repo; the adaptive one is laid on top; the probes of the upgrade (old→new), of a fresh load and of continuing the training (resume) pass | check #5 |
| F5 | Cold-path + online loops: the input of the external AI's answer (gated by a permission), the synthesis of DPO from the answer and from the corrections, an incremental continued training of the adaptive model, a repeated local run | XiigenExtensionApiContract + DPO writers + adaptive runner | A "not found" request, after ONE answer of the AI, gives on the repeated run the right local answer from the adaptive model; an ablation proves that this is the adaptive delta and not a deterministic lookup | capability 4 and 5 |
| F6 | The boundary of the Extension API: the only surface (concrete task → concrete answer) | XiigenExtensionApiContracts.cs | The host calls only the API (XiigenExtensionRequest→XiigenExtensionResponse); the internal types (machines/checkpoints/DPO) do not leak outside | check #7 |
| F7 | The hosts Cursor/Claude/Codex + a check: thin adapters; a prompt suite through the REAL entry point of the host; a proof "correction → delta of the adaptive model" | the extension repositories claude-/codex-/cursor-xiigen-smart-skills | The prompt suite of every host passes through its real entry point (command / chat participant); a user's correction gives a measurable delta of the adaptive model | check #9 |

the phases F1–F7 are a plan, not implemented yet; the order of the execution is through bounded sub-agents after Luba's approval.

## §B3: References of the training sources

The training sources are divided into two categories: common (ours, kept in the repo) and adaptive (the user's, kept on the user side).

| Set | Where it lives | Who trains | Format |
|-----|-----------|-------------|--------|
| The common DPO set (ours) | in the repo llm_mvp_core | WE | the XIIGEN format: Pair[ID]/A/B/Reason/Phrasing-B per node file |
| The user's adaptive DPO set | on the user side | the user (runtime) | the pairs are built from the answers of the external AI (cold-path) and from the user's corrections (online) |

The strategies of negative pairs exist as EXTERNAL candidate sources in the user folder `C:\Users\usr01\Documents\xiigen\extensions  - orchestration based on our data\`: the files `PROMPT-TO-TASK-DPO-NEGATIVE-STRATEGY-v1.md` and `ORCHESTRATION-REASONING-DPO-NEGATIVE-STRATEGY-v1.md` (confirmed by a search). In the repository `llm_mvp_core/docs/plans/` they are NOT present yet. By the rule "the common sets live in the repo" they must first be imported into the repository as a training source and checked, and only then used; before the import their content must not be asserted. The adaptive sets are only with the user.

## Coverage matrix of the 9 checks of the plan

| # | Check (verbatim) | Where it is closed | Status |
|---|---------------------|-------------|--------|
| 1 | The plan includes the needed references of the training sources and is written by the rules of the user's readable format | §B3 (sources) + the format §0–§3 (Part A) and §B0–§B1 (Part B): UML, a description without code in Russian, references to the code | ✅ covered |
| 2 | All requirements of the user are taken into account | capabilities 1–6 are decomposed into F1–F7; §B1.1–B1.8 | ✅ covered |
| 3 | If one mentally imagines that the plan is implemented, it covers all tasks defined by the user | §B2 closes GAP-1..5 and capability 4/5; all three machines become trainable and registered | ✅ covered |
| 4 | No deterministic algorithm is hidden in the plan at any stage instead of a learning unit | §B1 (the inference reads the TRAINED state); Gate F1/F2 (NOT the string not_ready); Gate F3 (no choice only by the position); Part A honestly marks the current stubs and the positional counter | ✅ covered |
| 5 | The models as well as the sets are kept in the repo, separated: common (we train it; save/import/export/upgrade) and adaptive for the user | §B1.4 + F4 + §B3 | ✅ covered |
| 6 | The user's remarks and way of working are entered into the agent files and skills (architect, planning, plan review) | OUTSIDE this document: governance commit a9b62903: OP-50 (R1–R7), plan-review FC-20..24, architect FAIL-25..27, planning-startup gates | ✅ covered (in governance) |
| 7 | The logic is in the repo llm_mvp_core; the agent is as simple as possible: sets of checks with an API (concrete task → concrete answer) and not the internal kitchen | §B1.7 + F6 (XiigenExtensionApiContract is the only boundary) | ✅ covered |
| 8 | Ban on external AIs and tools not required by the task; if they are needed, request a permission | §B1.8 + Gate F5 (the only external AI = cold-path, gated by a permission) | ✅ covered |
| 9 | The plan includes the implementation of the extensions Cursor, Claude, Codex and their check | §B1 (hosts) + F7 (adapters + a prompt suite through the real entry point) | ✅ covered |

*End of Part B. This is a forward plan (the target state). The implementation only after Luba's approval, through bounded sub-agents.*
