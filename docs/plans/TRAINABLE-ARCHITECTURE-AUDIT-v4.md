# TRAINABLE-ARCHITECTURE-AUDIT-v4

Verdict: **PASS_WITH_LIMITATIONS**.

Q9 with the baseline commit `e57aee281b9f8c5f54d7308beb046fb968894277` corrected an important architectural place: `PromptToTaskMachine` and `OrchestrationReasoningMachine` now delegate the runtime selection to separate typed `ILogicalUnit` units and do not keep the deciding logic as a hidden private scorer/dictionary inside the machine class. This improves the boundary of responsibility, makes the state/load/nearest evidence visible and lowers the risk of a false semantic-quality claim. But Q9 does not turn the baseline overlap into a full semantic model: semantic quality is still **not claimed**, host runtime is not claimed, the checkpoint rewrite and the positive fresh-load/continue-training gates stay future work.

```mermaid
classDiagram
direction LR
class PromptToTaskMachine
class PromptToTaskTaskPatternUnit {
  <<ILogicalUnit>>
  LoadState()
  FindNearestPromptToTaskPatterns()
}
class PromptToTaskTypedState
class PromptToTaskResponse
class OrchestrationReasoningMachine
class OrchestrationReasoningScenarioUnit {
  <<ILogicalUnit>>
  LoadState()
  FindNearestOrchestrationGuidePatterns()
}
class OrchestrationTypedState
class OrchestrationResponse
class XiigenExtensionApiService {
  semantic-quality firewall
}
PromptToTaskMachine --> PromptToTaskTaskPatternUnit : delegates
PromptToTaskTaskPatternUnit --> PromptToTaskTypedState : loads
PromptToTaskTaskPatternUnit --> PromptToTaskResponse : baseline response
OrchestrationReasoningMachine --> OrchestrationReasoningScenarioUnit : delegates
OrchestrationReasoningScenarioUnit --> OrchestrationTypedState : loads
OrchestrationReasoningScenarioUnit --> OrchestrationResponse : baseline response
XiigenExtensionApiService --> PromptToTaskResponse : checks evidence
XiigenExtensionApiService --> OrchestrationResponse : checks evidence
```

## PromptToTask

As it is now: the machine loads the learned state and passes the decision to the unit: `43.SmartSkillsDomain/PromptToTaskMachine.cs:120-122` (`new PromptToTaskTaskPatternUnit(...); var unitDecision = unit.Decide(request);`).

The unit is an explicit logical unit: `43.SmartSkillsDomain/PromptToTaskTaskPatternUnit.cs:81-83` (`: ILogicalUnit<PromptToTaskRequest, PromptToTaskTaskPatternUnitDecision>`).

The loading of the state is moved out into the unit and goes through user/cache first, then the common fallback: `43.SmartSkillsDomain/PromptToTaskTaskPatternUnit.cs:285-286` (`=> loadUserState() ?? loadCommonState();`).

The nearest baseline is also in the unit: `43.SmartSkillsDomain/PromptToTaskTaskPatternUnit.cs:224-232` (`FindNearestPromptToTaskPatterns(...)`, `LoadState()`, `BuildSignalSet(...)`).

The semantic false evidence stays explicit: `43.SmartSkillsDomain/PromptToTaskMachine.cs:193-197` (`BASELINE_NOT_SEMANTIC_QUALITY`, `SEMANTIC_QUALITY_CLAIMED_FALSE`, `NO_TRAINING_CHECKPOINT_OR_ASSET_CLAIM`); `43.SmartSkillsDomain/PromptToTaskTaskPatternUnit.cs:273-281` (`SemanticQualityClaimed: false` and `Nearest/KNN-style overlap is a transparent baseline`).

Why it is better: runtime authority no longer looks like a closed scorer inside the machine. The selection goes through a named unit, with typed state and a visible evidence surface.

What is still weak: the nearest/KNN-style overlap stays a baseline and not a proof of source-disjoint semantic generalization. There is no positive semantic-quality claim, no checkpoint rewrite, no fresh continue-training proof and no ablation evidence.

Tests: not run here. According to the parent Q9 evidence: focused tests PASS 62/62, extended lifecycle/API tests PASS 59/59. Local refs: `Tests/PromptToTaskMachineStateLoadingTests.cs:87-90`, `Tests/PromptToTaskContractsTests.cs:374-435`, `Tests/PromptToTaskMachineAssetLifecycleTests.cs:51-53`.

## OrchestrationReasoning

As it is now: the machine delegates the learned-guide decision to the unit: `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:139-142` (`new OrchestrationReasoningScenarioUnit(...); var unitDecision = unit.Decide(request);`).

The unit is an explicit logical unit: `43.SmartSkillsDomain/OrchestrationReasoningScenarioUnit.cs:93-95` (`: ILogicalUnit<OrchestrationReasoningRequest, OrchestrationReasoningScenarioDecision>`).

The loading of the state is also user/cache first, then the common fallback: `43.SmartSkillsDomain/OrchestrationReasoningScenarioUnit.cs:306-307` (`=> loadUserState() ?? loadCommonState();`).

The nearest baseline is in the unit: `43.SmartSkillsDomain/OrchestrationReasoningScenarioUnit.cs:244-252` (`FindNearestOrchestrationGuidePatterns(...)`, `LoadState()`, `BuildSignalSet(query)`).

The Semantic/host false evidence stays explicit: `43.SmartSkillsDomain/OrchestrationReasoningMachine.cs:496-501` (`BASELINE_NOT_SEMANTIC_QUALITY`, `HOST_RUNTIME_CLAIMED_FALSE`, `SEMANTIC_QUALITY_CLAIMED_FALSE`, `NO_TRAINING_CHECKPOINT_OR_ASSET_CLAIM`); `43.SmartSkillsDomain/OrchestrationReasoningScenarioUnit.cs:293-302` (`HostRuntimeClaimed: false`, `SemanticQualityClaimed: false`, transparent baseline note).

Why it is better: scenario selection is no longer hidden in the machine. The unit makes the decision boundary readable: typed state, nearest guides, confidence/margin and no-claim evidence are next to each other.

What is still weak: this is not a full semantic planner and not a host runtime proof. The unit honestly returns baseline evidence but does not prove reasoning quality on source-disjoint held-out tasks and does not close the checkpoint/continue-training/ablation gates.

Tests: not run here. According to the parent Q9 evidence: focused tests PASS 62/62, extended lifecycle/API tests PASS 59/59. Local refs: `Tests/OrchestrationReasoningStateLoadingTests.cs:91-94`, `Tests/OrchestrationReasoningContractsTests.cs:390-463`, `Tests/XiigenExtensionApiContractsTests.cs:365-367`.

## API firewall

`XiigenExtensionApiService` now requires positive semantic evidence from all three components and blocks no-claim evidence. This is important: baseline units can be useful, but the API must not turn them into a semantic-quality claim.

Key refs:

- `43.SmartSkillsDomain/XiigenExtensionApiService.cs:19-24`: positive marker `SEMANTIC_QUALITY_CLAIMED_TRUE` and no-claim markers `BASELINE_NOT_SEMANTIC_QUALITY`, `SEMANTIC_QUALITY_CLAIMED_FALSE`.
- `43.SmartSkillsDomain/XiigenExtensionApiService.cs:570-575` — positive evidence required for PromptToTask, OrchestrationReasoning, SkillSelection, and no no-claim evidence allowed.
- `43.SmartSkillsDomain/XiigenExtensionApiService.cs:577-583` — helper methods for positive/no-claim checks.
- `Tests/XiigenExtensionApiContractsTests.cs:338-340` and `365-367` — baseline/no-claim evidence blocks semantic quality.

## Remaining work

- Full semantic training/eval for PromptToTask and OrchestrationReasoning.
- Checkpoint rewrite as a real result of the training/eval lifecycle.
- Positive fresh-load gates and positive continue-training gates.
- Held-out source-disjoint eval without source/prompt/pair leakage.
- Ablations and negative controls.
- Dashboard QA if the scope requires UI/API runtime evidence.
- Host runtime is not claimed.
- `SkillSelection` stays a separate target of the unitization/eval lifecycle if it is not closed by another phase.

Result: Q9 closes the former architectural authority gap for PromptToTask and OrchestrationReasoning but honestly leaves semantic quality in the state **not claimed**.
