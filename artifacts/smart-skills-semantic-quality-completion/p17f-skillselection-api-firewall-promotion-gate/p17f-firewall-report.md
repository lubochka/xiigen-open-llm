# P17F: API/firewall promotion gate after SkillSelection P17D/P17E

## A short conclusion
P17F confirms through the real `XiigenExtensionApiService.ShouldClaimSemanticQuality` that the P17D runtime improvement and the P17E lifecycle import/export are useful component evidence for SkillSelection, but they do not give the right to claim semantic quality, SkillSelection readiness, full API readiness or final model readiness.

## What is supported now
- The SkillSelection candidate passed the runtime improvement gate in P17D: source-disjoint rows passed, shortcut leaks were zero, diagnostics-only rows stayed excluded.
- The SkillSelection candidate passed the lifecycle import/export gate in P17E through the production `LoadCheckpointAsync`, `ExportAsync`, `ImportAsync`, a repeated load and held-out non-regression.
- The API firewall stays active: component evidence alone is not `SEMANTIC_QUALITY_CLAIMED_TRUE`.

## What stays blocked
- Full semantic quality claim.
- SkillSelection readiness claim.
- Full API readiness claim.
- Final model ready claim.
- Dashboard or host runtime readiness claim.

## Why
`ShouldClaimSemanticQuality` requires an explicit positive semantic-quality signal from PromptToTask, OrchestrationReasoning and SkillSelection at the same time, the absence of no-claim evidence, the absence of `CandidatePositionScaffoldEvidence`, the absence of a second pass and loaded common assets. P17D/P17E did not create such a full positive signal; they closed component runtime/lifecycle evidence only.
