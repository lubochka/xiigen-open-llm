# P7F: repair of the missing PromptToTask coverage

## Verdict
The P7F checkpoint candidate was created for the parent review. It adds two train-only rows from independent local sources and does not use the P7 eval/holdout rows as training.

## What was repaired
P7E showed that the P7D candidate found a trained pattern for two reserved rows, but found no pattern for `P5H-DPO-PTT-002` and `P5H-DPO-PTT-005`. P7F repairs exactly the missing coverage: a broad contract of intention, limits and result; and also a contract of missing context, inputs and acceptance criteria.

## Accepted train-only materials
- `P7F-PTT-TRAIN-001`: redacted material about setting a new task. Universal behaviour: turn a user prompt into a task contract with intention, limits, expected result, inputs and check boundaries.
- `P7F-PTT-TRAIN-002`: redacted material about a phase template. Universal behaviour: single out the missing inputs, the mandatory context, the check and the acceptance criteria before execution.

## What was removed
Removed from the training surface: project names, paths, file names, commands, tool-specific instructions and private wordings. Source family, safe ref and hash are left only in the provenance metadata.

## Why this is not an eval-informed mapping
P7F does not add a production-code mapping and does not train on `P5H-DPO-PTT-002`, `P5H-DPO-PTT-005` or other reserved rows. The new learned signals are taken from train-only sources and formulate a general class of behaviour, not the full reserved combination of P7E.

## Limitations
This is a checkpoint candidate and evidence for review. It is not the final model asset, does not overwrite the P6/P7D/common checkpoint, does not claim P7 PASS and does not claim semantic quality.
