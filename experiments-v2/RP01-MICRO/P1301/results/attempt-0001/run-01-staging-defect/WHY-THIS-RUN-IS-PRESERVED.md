# The first run of the attempt attempt-0001: a staging defect in the adapter of the experiment

This folder keeps the FULL raw data of the first run of the same single
attempt `attempt-0001`. Nothing is deleted or rewritten. No new folder of an
attempt (`attempt-0002`, `results-02`) was created: there is one attempt, it has two
runs, and the first one is kept here whole.

## What happened

Six attempts of the eight worked exactly by the passport: the non-numeric training
vectors were rejected by the product finiteness check upstream
(`18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1822`,
code `DPO_PREFERENCE_BOUNDS_INVALID`), the inner section was not reached,
the trained state did not change.

Two attempts of the finite control (`A/C4-FINITE` and `B/C4-FINITE`) were admitted
by the product boundary but did not reach the trainer: the training lease refused with
the code `LEGAL_TEACHER_TRAINING_CONTENT_INVALID` and the text
«A bounded canonical CodeDocumentation DPO training run id is required».

## The cause is a defect of the adapter of the experiment and not of the product or of the factor

The product rule `IsCanonicalDpoTrainingRunId`
(`14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs`)
admits in the identifier of a run only Latin letters, digits and the characters
`-`, `_`, `.`, `:`. The adapter of the experiment assembled the identifier from the human
label of the attempt of the form `A/C4-FINITE`, that is, with a slash. The product rejected
such an identifier rightly.

This is an unambiguous error of building the call inside the host of the experiment. It changes
neither the measured factor, nor the inputs, nor the initial state, nor the seed, nor the budget.

## What was spent by the first run

| Quantity | Spent |
|---|---:|
| Optimizer updates | 0 |
| Presentations of pairs to the trainer | 0 |
| Training forward passes | 0 |
| Training backward passes | 0 |
| One-character generations of the panel | 4 |
| Evaluation passes of the panel | 4 |
| Observations of the guard (counted separately) | 4 |

Not a single change of the trained state happened: the fingerprints of the weights,
of the adapters and of the state of the generator in all eight attempts matched the common
"before" snapshot byte for byte. Therefore the training dose of the attempt is not spent.

## What was done next

The defect of the adapter was corrected before the next call of the model, as the rule
"The implementation does not cancel the contract" requires: the identifier of the lease is now assembled
separately from the human label and has the form `P13-PRIMARY-01.arm-A.C4-FINITE`.
The factor, the inputs, the initial state, the seed and the budget did not change. The second run
of the same attempt is recorded in `results/attempt-0001/` next to this folder.

The claim for the execution of the first run is kept here too, as the file
`execution.claim`; at the root of the host of the experiment it is removed, so that the corrected run
of the same attempt could create its own. No deletions of raw data were made.
