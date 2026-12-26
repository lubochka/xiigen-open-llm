# KH-COST-01: one C# tree at the preparation of a learning row

Domain: programming in C#; the mechanism is a table of nearest examples. The executor is the default model of the session; there was no checker.

**Execution: performed.** The build and both arms passed with code 0; the budget is the assigned one.

**Learning validity: valid.** Before training there are no answers; after, 4 of 4 in both arms with the families distinguished; a constant answer would give 2 of 4.

**Hypothesis: the equivalence with a resource gain is confirmed.** The prepared rows and answers matched bitwise; the allocations and time of B are smaller.

| Passport | Value |
|---|---|
| Source | `12.SemanticCompiler/Prediction/FileActionKnn.cs`, copies of the arms in `35.ExperimentsV2/Experiments/Rp01Micro/KHC` |
| Budget | 2 trainings, 12 presentations (6 unique), 16 logical queries = 8 empty + 8 predictions; generations, warmup and repetitions 0 |
| Parameters | admission threshold 4, neighbours 3, 30 features, 6 memory rows |
| Raw data | `experiments-v2/RP01-MICRO/KHC/results/arm-A.json` and `arm-B.json` |

## What was changed

The single factor is the number of text parses when preparing a training row: the feature function and the label function each build their own tree from the same text. Arm A is verbatim native; the only difference is the namespace. In arm B two overloads taking a ready tree were added; the string ones are kept and delegate to them. The rest did not change.

| Expectation by the source | A | B |
|---|---:|---:|
| Text parse sites for six training rows | 12 | 6 |

This is a reading of the source, and not a parser counter; the exam is not included here.

## What it was checked on

Six training rows of two structural families, three each: with a loop over an array and without a loop. The exam is four other rows of the same families, two each: the names and numbers differ, the structure is the same. The reference is taken from the rubric of the card; the labelling was not called on the exam.

## What came out

| Metric | A before | A after | B before | B after / difference with A |
|---|---|---|---|---|
| Four answers and rubric | empty, 0 of 4 | 4 of 4; with a loop 2/2, without a loop 2/2 | empty, 0 of 4 | 4 of 4; matched A |
| Memory size / actual trainings | 0 rows | 6 rows / 1 | 0 rows | 6 rows / 1 |
| Preparation and training: time / CPU / bytes allocated | — | 188.474 ms / 140.625 ms / 5 014 352 | — | 148.907 ms / 156.250 ms / 4 975 976 |
| Peak working set of the process | — | 39 653 376 | — | 39 596 032 |

| Equivalence | Result |
|---|---|
| Six labels | matched |
| Six vectors of 30 coordinates | matched bitwise, divergence 0 |
| Four answers after training | matched |

## The gains and the deteriorations

Gain: at bitwise identical rows and answers arm B allocated 38 376 bytes less (−0.77%) and prepared 39.567 ms faster (−21%).

Worsenings next to it: the CPU time of B is higher by 15.625 ms — exactly one step of the counter, that is, the resolution limit, and not a signal. The share of the memory gain is small: most of the five megabytes is the warm-up of the parser; both arms pay it.

## The limit of the conclusion

One launch per arm, the order A then B, without warmup and repetitions. Proven: removing the repeated parse does not change the rows and answers and lowers the allocations. Not proven: the stability of the time gain, big files and sets, transfer to independent families — the exam is close to the training rows. Allocated bytes do not equal occupied memory; the process peak does not equal the training peak.

The candidate is in `candidate.md`. The product did not change.

A divergence in the card: the placement table names this path as the output, the command a directory in the host. The raw data follow the command, the reports the table.
