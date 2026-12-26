# The learnability probe N63I: at what budget training can be measured at all

The purpose: Luba's instruction of 20.10.2026: "if there was no successful training either before or after, the test cannot be considered valid" and "the test has to be corrected like the 2nd one, so that the training can be measured both before and after".
The executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session). The checker: the check was not performed.
The status: completed. This is a diagnostic probe, **not** the experiment of card No. 08 and not its repetition. The raw data are [probe-result.json](probe-result.json), the build log is [build.log](build.log).

## What was changed

Nothing in the logic of the training. The probe calls the same update rule `Trainer.TrainSupervisedNextTokenStep` that `ProductionSupervisedTrainingStepExecutor` calls inside `IncrementalTrainer`. That is, the teacher is the same, the probe simply stands one layer below the admission plan and does not check it again: the blocking of the admission is already proved by experiment No. 08 itself.

The only changed factor is **the number of updates**: slices at 0, 2, 10, 50, 200 and 1000. The model (1 layer, hidden 16, 2 heads, 1 KV head, FFN 32, context 64, vocabulary 256), a byte BPE without merges on the same three sources, LoRA of rank 2 on q/v with the seed 20261020, AdamW without weight decay and a learning rate of 0.0003: everything as in arm B of experiment No. 08. The same two admitted short rows are trained; the long one is not trained and not assessed.

The contract of the assessment is the same as in the panel of No. 08: teacher-forced, a positive loss, the full vocabulary, the place of the right token and the accuracy of the answer from the same forward pass. The base of the probe is deterministic for reproducibility; in No. 08 the base was not seeded, therefore a byte-for-byte match with it is not claimed.

## What came out

| Updates | Loss of the answer on the training rows | Place of the right token | Training rows with at least one right token | Completely exact answer |
|---:|---:|---:|---:|---:|
| 0 | 6.689562 | 139.300 | 0 of 2 | 0 of 2 |
| **2** | **6.684100** | **138.925** | **0 of 2** | 0 of 2 |
| 10 | 6.668073 | 137.850 | 0 of 2 | 0 of 2 |
| 50 | 6.570729 | 131.550 | 0 of 2 | 0 of 2 |
| 200 | 6.068864 | 101.875 | 0 of 2 | 0 of 2 |
| **1000** | **4.766696** | **51.825** | **2 of 2** | 0 of 2 |

The training loss: 6.6477337 at the first step → 4.9733405 at the thousandth, the smallest over the run is 4.8945184.

The state at 1000 updates, row by row: `One.cs` has 2 right answer tokens of 20, the loss of the answer is 4.712, the place 46.25; `Two.cs` has 1 of 20, the loss 4.821, the place 57.40. The examination ones `Three.cs` and `Four.cs` have 0 right, the loss 5.528 and 5.769, the place 78.55 and 92.71. The control `Pos.cs` has 0 right, the loss 5.808, the place 95.86. The long row was not assessed at any point.

## The gains and the deteriorations

The main answer: **training works on this configuration, but the first right answer token appears only at 1000 updates**: this is 500 times the budget of card No. 08. The improvement is monotonic on all axes: the loss of the answer on the training rows fell from 6.690 to 4.767, the place of the right token moved 139.3 → 51.8, the training loss decreased by a factor of 1.34.

The row "2 updates" is highlighted because this is the point of card No. 08. There are no right tokens at it, as there are none at 10, 50 and even 200. So the zeros of experiment No. 08 are a consequence of the budget and not of a breakage of the training, and its training verdict remains invalid: a valid training test inside two updates on this fixture does not exist.

There are no deteriorations on any axis. The examination rows and the control of another construction improved in the loss and the place too, although no right tokens appeared there.

What is not reached: a completely exact answer is not obtained at any point, including 1000. A generalisation to new files is not shown: right tokens are only on the training rows.

## The limit of the conclusion and a proposal

The probe proves: the native chain of the SFT training in this configuration really moves the answers in the right direction and with a sufficient budget brings the training rows to right tokens. So the measurements of card No. 08 refer to a working teacher.

The probe does not prove: a generalisation to the examination, a complete reproduction of a file, the fitness of 1000 updates as the right budget and anything about the admission plan: it is not checked here.

A proposal for the documentation session, the product code is not changed by this: for the training part of card No. 08 to become valid under the rule "measurable both before and after", its budget must allow at least the appearance of a right answer token. According to this curve the threshold lies between 200 and 1000 updates with a learning rate of 0.0003; it is cheaper to raise the learning rate or to shorten the answer, but this is already another factor with its own recipe. The current card forbids increasing the steps, therefore changing its budget is not a decision of the executor.
