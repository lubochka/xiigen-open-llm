# The record of the publication of experiment 109

This file was added after the files of the experiment had been published by a foreign commit
of a parallel session of the owner. The run was not redone: the training had already taken place,
and repeating a paid attempt for the sake of an own commit is forbidden.

## The final numbers of the experiment

| Indicator | Arm A (the wrong label "20") | Arm B (the right label "14") |
|---|---:|---:|
| Training updates | 4 | 4 |
| Step of the memory of the optimizer | 400 -> 404 | 400 -> 404 |
| Losses of the four presentations | 5.1206 -> 5.0290 | 5.1244 -> 5.0366 |
| Probability of the right answer 14, training row | 7.548e-6 -> 8.199e-6 (+8.6 %) | 7.548e-6 -> 1.009e-5 (+33.6 %) |
| Loss of the reference, training row | 11.7943 -> 11.7115 | 11.7943 -> 11.5044 |
| Probability of the right answer 13, exam 1 | 6.141e-6 -> 6.691e-6 (+9.0 %) | 6.141e-6 -> 7.143e-6 (+16.3 %) |
| Probability of the right answer 25, exam 2 | 2.088e-7 -> 2.918e-7 (+39.7 %) | 2.088e-7 -> 2.278e-7 (+9.1 %) |
| Probability of the sign "+", retention | 0.25979 -> 0.24249 (-6.7 %) | 0.25979 -> 0.25862 (-0.5 %) |
| Accuracy of the generated answer, of 3 | 0 -> 0 | 0 -> 0 |
| Retention of the former skill, of 1 | 1 -> 1 | 1 -> 1 |

The ratio of B to A by the probability of the right answer on the training row: 1.230.
The threshold of degeneration of the numeric area: 1 of 3, above both arms, therefore a mastering of
arithmetic is not claimed, and the transition 0 to 0 is not called a training result.
Negative controls on a real corruption of the data: 7 of 7 with distinguishing power.
The budget: 8 training updates, 8 training passes, 16 accesses to the generator,
16 evaluation passes; assigned and spent exactly, there is no overspending.
One physical attempt of the run, there are no interrupted attempts.

## Who published the bytes of the experiment

The commit `3f43437546daa8c6c5e066886c91bc420b014aba`, the author Luba Karpenko,
November 2, 2026, the title about separating the acceptance of experiment 107 from the scientific result.
There are 46 files in it in total: over the text files 7655 lines are added and 318 deleted,
3 more files are counted as binary. Of them 28 files are mine: 4953 lines added,
1 deleted.

My 27 files of the experiment (4950 added, 0 deleted): the host of the experiment `Experiment.csproj`,
`Program.cs`, `Run-Experiment.ps1`; the independent arithmetic reference
`src/ArithmeticOracle.cs`; the evaluator blind to a corruption `src/AnswerEvaluator.cs`;
the adapter of the vocabulary `src/byte-identity-tokenizer.json`; and 21 files of the result
of attempt 1: `report.md`, `metrics.json`, `arms.json`, `before.json`, `after.json`,
`status.json`, `exit.json`, `stages.json`, `entry.claim`, the receipts of the build and
of the run, two logs, six files in `raw/` and the identity of the start in `state/`.

My 28th file is the restored phrase in the single context of the executor
(`docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md`):
3 lines added, 1 deleted.

The other 18 files of that commit belong to parallel sessions: edits
of cards and of the register of corrections, the live work of the executor of experiment 107 (4 files),
two analysis files on experiment 107 and 7 receipts of runs in the common directory of launches.

## What stayed unclosed

One record in the register of required changes was not added: this file is outside
the paths permitted to the work order, therefore the decision stays with the author of the card.
An independent check of the result was not performed: the attempt had no second worker,
this is a self-check of the executor.
