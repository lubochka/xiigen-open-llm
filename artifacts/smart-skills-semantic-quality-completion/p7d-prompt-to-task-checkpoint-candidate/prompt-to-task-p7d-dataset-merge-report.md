# P7D: checkpoint candidate for PromptToTask

## Verdict
The P7D checkpoint candidate was created for the parent check. It combines two already existing P6 train patterns and three parent-approved P7C train-only rows. The evaluation and holdout rows of P7 were not used.

## What changed compared with P6
P6 contained 2 learned patterns. P7D contains 5 learned patterns: 2 from P6 and 3 new universal PromptToTask patterns from P7C. The new patterns describe not the project stack but the transformation of a request into a task contract: goal, inputs, limits, artifacts, prohibitions and check.

## What is excluded from model authority
The provenance fields of the row are kept only for audit: row id, source family, safe ref and hash/pointer. They are not part of learnedSignals and must not serve as the ground for choosing an answer. Also, the raw private prompt was not copied, and file names, paths, classes, tests or exact phrases of the source were not used.

## Limitations
This is only a checkpoint candidate for P7D. It does not prove a P7 pass, semantic quality, API readiness or the readiness of the final model. The next honest step is the parent check, then a separate P7 rerun on the source-disjoint eval/holdout and the ablation controls.

## Rows used
- P6 train patterns: 2.
- P7C parent-approved train-only rows: 3.
- P7 eval/holdout rows in training: 0.

## Artifacts
- checkpoint: `artifacts/smart-skills-semantic-quality-completion/p7d-prompt-to-task-checkpoint-candidate/prompt-to-task-p7d-candidate-checkpoint.json`
- manifest: `artifacts/smart-skills-semantic-quality-completion/p7d-prompt-to-task-checkpoint-candidate/prompt-to-task-p7d-candidate-manifest.json`
- source manifest: `artifacts/smart-skills-semantic-quality-completion/p7d-prompt-to-task-checkpoint-candidate/prompt-to-task-p7d-source-manifest.json`
- lifecycle export: `artifacts/smart-skills-semantic-quality-completion/p7d-prompt-to-task-checkpoint-candidate/prompt-to-task-p7d-lifecycle-export.json`
