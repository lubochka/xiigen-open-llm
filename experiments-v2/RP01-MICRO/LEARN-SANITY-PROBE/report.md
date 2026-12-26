# A probe of learnability: why experiment No. 02 had 0 of 2 before and 0 of 2 after

The purpose: a direct request of Luba: "to build the experiment exactly so that the learning model has positive indicators, so that we make sure that they are not broken".
The executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session). The checker: the check was not performed.
The status: completed. This is a diagnostic probe, not a row of the queue, it has no card. The raw data are [probe-result.json](probe-result.json), the build log is [build.log](build.log).

## What was changed

Nothing in the logic of the training. The probe takes the same native teacher `Trainer.TrainSupervisedNextTokenStep`, the same sources that were compiled in experiment `NEURAL-FROZEN-TRANSPOSE-01` (taken from that experiment's own folder `src`, the cache of the expanded matrices is switched off), the same seeds `62001`/`62002`, the same AdamW, the same learning rate of 0.001 and the same data.

The only changed factor is **the number of training steps**: slices at 0, 4, 20, 100 and 400 steps. Additionally two measurements are added that experiment No. 02 did not have: the answers on the **training** examples (the experiment looked only at the exam) and **the place of the right answer** among all 256 variants, a graded measure that moves even before the first exact hit.

## What it was checked on

The training examples: `C# result sign: 9-4 =` → `+` and `C# result sign: 4-9 =` → `-`. The exam: `C# result sign: 8-3 =` → `+` and `C# result sign: 3-8 =` → `-`. The order of the examples is 0,1,0,1,…

The control of the match with experiment No. 02: the first four values of the training loss in the probe, 6.620899 / 6.627405 / 6.5470405 / 6.5654087, match experiment No. 02 element by element. That is, at the fourth step the probe is exactly at its point and then continues the same run.

## What came out

| Steps | Training: exact of 2 | Training: loss | Training: place of the answer of 256 | Exam: exact of 2 | Exam: loss | Exam: place of the answer of 256 |
|---:|---:|---:|---:|---:|---:|---:|
| 0 | 0 | 7,9609 | 206,5 | 0 | 8,0153 | 215,0 |
| **4** | **0** | **7,8659** | **202,0** | **0** | **7,9746** | **213,0** |
| 20 | 0 | 7,2823 | 173,0 | 0 | 7,7118 | 201,0 |
| 100 | 0 | 3,8370 | 9,5 | 0 | 4,6269 | 30,0 |
| 400 | 1 | 1,8879 | 1,5 | 1 | 2,7989 | 2,5 |

The training loss: 6.620899 at the first step → 1.2142531 at the four hundredth, the smallest over the run is 1.150903.

The actual answers at 400 steps. Training: `9-4` → `+` (right, place 1), `4-9` → `+` (wrong, the right `-` is in place 2). Exam: `8-3` → `-` (wrong, the right `+` is in place 4), `3-8` → `-` (right, place 1).

## The gains and the deteriorations

There are positive indicators of learnability, and they are monotonic on all six axes of the table. The main thing: the place of the right answer on the training examples moved from 206.5 to 1.5 of 256, on the exam from 215.0 to 2.5. The training loss fell by a factor of 5.5. Exact hits appeared both on the training examples and on the exam, 1 of 2 in each case.

The row "4 steps" is highlighted because this is the point of experiment No. 02. At it the right answer stands in the 202nd place of 256, that is, the training had practically not begun. **The zeros in experiment No. 02 are a consequence of the budget of 4 steps and not of a breakage of the training.**

What is not reached: the model learned that the answer is the sign `+` or `-`, but it still confuses the direction of the sign, 1 of 2 in both sets. The right answer is at the same time always in the first four of 256. There are no deteriorations compared with the beginning on any axis.

## The limit of the conclusion and the candidate of a change

The probe proves: the native chain of the training, the forward pass, the backward pass, the clipping of the gradient, the AdamW step, really changes the answers of the model in the right direction, and the improvement reaches new tasks and not only the memorised ones. So the measurements of the price in experiment No. 02 refer to a working teacher.

The probe does not prove: that the same configuration is able to learn the direction of the sign up to 2 of 2; that 400 steps are the right budget for the cards; anything about DPO, large models and the restoration of a state. The time and the processor time were not measured here.

No change of the product code is proposed: the defect is not in the code but in the setup of the experiment. Three concrete causes why card No. 02 cannot show learnability, for a decision of Luba and of the documentation session:

1. **A budget of 4 steps.** According to this curve, a noticeable movement begins after 20 steps, exact hits by 400. The card forbids going beyond 4 steps, therefore a positive indicator does not fit into it.
2. **The loss is computed over the whole row** (`full_sequence_sft = true`): the real answer takes one position of approximately twenty two, the rest of the training signal goes into predicting the question itself. The loss of about 6.6 at the start is mainly the prediction of the question and not of the answer.
3. **The measurement looked only at the exam.** Experiment No. 02 did not measure the answers on the training examples at all, therefore even a fit to its own examples could not be seen. This is the cheapest edit: such a measurement costs nothing and at once tells "did not learn" from "broken".

A proposal for future cards with neural training: add to them a measurement on the training examples and the place of the right answer, and choose the budget of steps so that at least one positive indicator is reachable. Card No. 02 was not changed by this experiment.
