# N63-AR-CAP: preserve a lesson of one's own adapter in a common limited memory

## Which part of the training mechanism was changed

**Only the eviction** was changed in `16.AutonomousLearning/Training/ReplayBuffer.cs`,
the method `Add`. The limit of the memory is two records. Arm **A** is the original order "first
come, first evicted". Arm **B** deletes the oldest record of the domain that
has more than one record, that is, it leaves a place for each domain. `Sample`,
the coefficient 0.3, the seed 42 and the filter by domain did not change. The copies are
`35.ExperimentsV2/Experiments/Rp01Micro/N63R/ReplayBuffer.A.cs` and `…B.cs`;
the original file is not changed. Only a reading
`Snapshot()` for the report is added identically to both copies.

## How it was checked

What is trained is a real LoRA through
`04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep`; we read
`LlmModel.Forward(training:false)` and compute the likelihood over the tokens of the answer.
`AutonomousTrainer` was not called. Exactly **9 updates** are performed (2 CODE_Q +
2 BUG + 2 in A + 3 in B) and **32 reading passes** (16 examination ones + 16 training ones).
Both arms are restored from one trained state WA: the hash matched, the moments
of the optimizer are loaded, the step number is 2→2→2, the state of CODE_Q is not touched by the gradients of
BUG.

## What actually happened to the memory

| Fact | Arm A | Arm B |
|---|---|---|
| Content of the buffer, actual | B01, B02 | **A07**, B02 |
| Expectation from the code | B01, B02 | A07, B02 |
| `Sample([N01,N02])` actually | N01, N02 | N01, N02, **A07** |
| Updates / tokens | 2 / 159 | 3 / 297 |

The actual compositions are given next to the ones derived from the code and not instead of them.

## The indicators

The likelihood over the tokens of the answer, the smaller, the better.

| Row | W0 | WA = A0 = B0 | A1 | B1 |
|---|---|---|---|---|
| EO01, old rule | 6.914970 | 6.880768 | 6.859062 | **6.846946** |
| EO02, old rule | 6.906098 | 6.866253 | 6.832204 | **6.812943** |
| EN01, new | 7.109771 | 7.097829 | 7.076820 | **7.066195** |
| EN02, new | 7.084902 | 7.073793 | 7.051715 | **7.040158** |
| A01, training reading | 6.995713 | 6.935943 | 6.900525 | **6.883155** |
| A07, training reading | 6.941995 | 6.900836 | 6.866238 | **6.845571** |
| N01, training reading | 7.064489 | 7.050673 | 7.006760 | **6.985817** |
| N02, training reading | 6.984476 | 6.977024 | 6.941022 | **6.922056** |
| Average over the examination | 7.003935 | 6.979661 | 6.954950 | **6.941561** |
| Average rank of the right token, examination | 154.17 | 152.95 | 151.48 | **150.90** |
| Right tokens of the answer | 0 | 0 | 0 | 0 |

| Price and resources | A | B | Difference |
|---|---|---|---|
| Updates | 2 | 3 | +1 |
| Training tokens | 159 | 297 | +138 |
| Time, ms | 25.94 | 86.02 | an observation |
| Processor time, ms | 15.63 | 171.88 | an observation |
| Memory allocated, bytes | 14 667 224 | 30 320 048 | +15 652 824 |
| Weights / optimizer, bytes | 107 244 / 7 384 | 107 244 / 7 384 | 0 |
| Peak memory of the process | 55 238 656 bytes, one common one, not divided by arms | | |
| Layers of the model | 1, the native trainer | | Flow = n/a |

## The conclusion

The factor works as intended: B kept the old lesson A07 and got it in the sample,
A lost it completely. The price is one superfluous update, 138 superfluous tokens and
about 15.7 MB of allocations. After three updates instead of two B is better on all eight
rows.

But **the verdict about the training is invalid**: there are no right tokens of the answer either before
or after: 0 in W0, WA, A1 and B1. Under Luba's rule shifts in thousandths must not be called
the preservation of a skill. The transition W0→WA improved the old likelihood (EO01 −0.0342,
EO02 −0.0398), so this is a further adaptation. The presence of A07 in the memory of B is
a property of the buffer and not the quality of the model. An advantage of a repetition over an equal number
of new lessons is not proved here: such a control is not assigned by the card. For the time and the peak
memory: one process and the order A→B, causality is not established.

A measurable "before" and "after" is shown by a separate instrument:
[N63R-PROBE](../../N63R-PROBE/report.md).

The raw data: `n63-ar-cap.json`, including `raw.learning_signal`. The logs:
`precheck-build.log`, `build.log`, `cycle.log`, `run.log`.
