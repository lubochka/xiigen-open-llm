# ROPE-TRAIN-TABLE-01, the tables of positions are reused inside a lesson: the training came out the same bit for bit, the gain is negligible

> Historical: this same directory contains `blocked.json` from the first attempt, where I erroneously refused to prepare the common start. The present verdict below replaces it: the preparation is performed, both arms worked through.

## What was changed

One factor. At each training pass the layer of positional coefficients counts the frequencies, the positions and a pair of tables of cosines and sines anew. Arm A leaves this as it is. Arm B keeps one pair of tables for the last length not greater than 64 at a zero shift: at the same length it is reused, at another one it is built anew; the tables do not change in place, therefore the backward pass reads those captured earlier. The formulas, the data of the tables, the open path of obtaining the frequencies, the path of an answer without a training and the path with a cache of keys are not touched; only the obtaining of the frequencies in the training pass is changed. The switch is off at the readings and is switched on before the measured training. 36 sources are taken from the pinned state `0b76ab950d82534f5904005dda096545505ae307`.

## What was learned on

The common start is prepared by this same card, by branch A, once: 400 training steps on two pinned rows, four common readings. Before the training both rows are predicted wrongly, after it one is right. This is an acquisition of one row, not a general law of the sign: 1 of 2 equals a constant answer. The losses fell from 6.62 to 1.15, the price is 3 672 ms and 3 219 ms of the processor. Then each arm restored the weights, the optimiser (step 400) and the generator and made 4 steps of the training and 8 readings.

## A0/A1 against B0/B1 and the price of the training

| Indicator | A | B |
|---|---:|---:|
| The start A0/B0: the weights of the adapters | set | **the same bit for bit** |
| Losses of the four steps | 1.146562 / 1.209005 / 1.142293 / 1.203877 | **the same** |
| Final weights, optimiser (step 404), frozen ones | set | **the same bit for bit** |
| The training panel before → after: "9-4" | right, the loss 1.347864 → 1.327626 | the same |
| The training panel before → after: "4-9" | wrong, 2.428025 → 2.403050 | the same |
| The check panel: "8-3" | wrong, 3.050160 → 3.049721 | the same |
| The check panel: "3-8" | right, 2.547559 → 2.526272 | the same |
| The mechanism: buildings of the tables / reuses | 4 / 0 | **1 / 3** |
| Tables held, bytes | 0 | 1 344 |
| **Allocated over the four steps, bytes** | 13 640 016 | **13 623 456 (−16 560, −0.12%)** |
| Time of the four steps, ms | 93.571 | 110.826 |
| Processor time, ms | 78.1 | 109.4 |
| Garbage collections 0/1/2 | 2 / 1 / 0 | 2 / 1 / 0 |
| The peak memory of the process, bytes | 41 885 696 | 41 832 448 |

## The gains and the deteriorations

There is one gain: 16 560 bytes fewer are allocated (−0.12%). The mechanism is confirmed: instead of four buildings of the tables one and three reuses. The equivalence is strict: all four losses, the final weights, the optimiser, the frozen parameters and all eight readings matched.

The deteriorations next to it: 1 344 bytes of tables are held, the time is greater by 17.3 ms, the processor time by 31.2 ms. I do not consider the difference in time a signal: one process per arm about 100 ms long with a warm-up of the environment, and the difference in the processor is two steps of the counter. Only the saving of the allocations is deterministic.

## The limits and the proposed order

The training side is weak, and this is honest: after 400 common and 4 own steps one training row of two and one check row of two are right; four steps shifted the loss by thousandths. The experiment measures the price of the training, not the ability to count the sign. No candidate is written out: 0.12% of the allocations with an uninterpretable time is not a ground to edit the product. The verdict: `NO_GAIN` in the time and the processor, a narrow success on the axis of the allocations, `INCONCLUSIVE` for long sequences and large models.

The raw data: [arm A](A/code-sign.json), [arm B](B/code-sign.json), [the passport of the preparation](../../_shared-learned-starts/h64-rope-table/v1/preparation.json), [the set of the family](../../_shared-learned-starts/h64-rope-table/v1/bundle.json); in the host: [the only factor](../one-factor.diff), [the passport of the sources](../source-manifest.json), the journals of the builds and of the starts.
