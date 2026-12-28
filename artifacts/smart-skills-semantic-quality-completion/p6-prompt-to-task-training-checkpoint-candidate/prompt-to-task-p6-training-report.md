# P6: checkpoint candidate for PromptToTask

## Verdict

A baseline/checkpoint candidate for PromptToTask was created from two P5L rows with the role `train_candidate`. Four rows with the roles `eval_candidate` and `holdout_candidate` are kept separately and did not take part in building the checkpoint candidate.

This is not semantic quality, not source-disjoint eval and not an ablation PASS. The mechanism used is a transparent baseline: the rows are turned into `PromptToTaskLearnedPattern`, then saved through `PromptToTaskMachine.SaveCheckpointAsync`.

## Code path used

- `PromptToTaskMachine.SaveCheckpointAsync`
- `PromptToTaskMachine.LoadCheckpointAsync`
- `PromptToTaskMachine.ImportAsync`
- `PromptToTaskMachine.Translate`

## Counters

- Rows used for P6 training: 2
- Reserved eval/holdout rows: 4
- Learned patterns in the candidate checkpoint: 2

## Checkpoint status

Candidate checkpoint path: `artifacts/smart-skills-semantic-quality-completion/p6-prompt-to-task-training-checkpoint-candidate/prompt-to-task-p6-candidate-checkpoint.json`

Candidate manifest path: `artifacts/smart-skills-semantic-quality-completion/p6-prompt-to-task-training-checkpoint-candidate/prompt-to-task-p6-candidate-manifest.json`

SHA-256 candidate checkpoint: `5483f58c3e3dcaf4938b651cad8aa7faf9ad027142d000cb4f482a96e454cd36`

The Fresh-load/import probe passed inside the focused P6 test. This proves only that the candidate is loaded by the existing PromptToTask lifecycle; it does not prove semantic quality.

## Limitations

P6 was not trained on eval or holdout rows. P6 did not overwrite the existing final model in `models/prompt-to-task/prompt-to-task-v1`. P7 still has to perform the source-disjoint evaluation and ablation controls before any claims about quality.
