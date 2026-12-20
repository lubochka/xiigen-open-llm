# ATTN-CAUSAL-SCORES-01: skipping the future cells of the attention does not change the training and shortens the time of a pass

The topic is a programming language: the sign of the result of a short C# expression. The trained mechanism is
a real native Transformer with low-rank adapters on `q_proj`/`v_proj`, training with a teacher
by the next token and the optimizer AdamW. This is not DPO, not a search of nearest neighbours and not a classifier
by a string rule.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the unit is a native Transformer with adapters
(the trainer `Trainer.TrainSupervisedNextTokenStep` → the changed state: four trainable arrays
of the adapters → the consumer: reading the next token by a prompt). The qualification is proved by the passage
of the row T1 from "wrong" to "right" over 400 real updates.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the indicator is the time of four real native
updates. The limitation of the attribution is named below and is not hidden.

The raw data: [`common/preparation.json`](common/preparation.json), [`A/result.json`](A/result.json),
[`B/result.json`](B/result.json), [`comparison.json`](comparison.json),
[`execution.json`](execution.json), [`study.json`](study.json),
[`one-factor.diff`](one-factor.diff), [`source-copy-manifest.json`](source-copy-manifest.json),
the full logits of all positions are `A/logits.bin` and `B/logits.bin`, the logs of the steps are [`../logs`](../logs).

## The conclusion

The training really took place, and this is visible by the raw files. Before the lessons the model answered both training rows
with the sign `=`: it simply repeated the last character of the prompt; the right answer stood in
the 229th and the 184th place. After 400 real updates the row `C# result sign: 9-4 =` began to give
`+` as the first choice. This is the acquisition of one row and not a mastering of the rule of the sign: the model answers the second training
row with `+` as well, although `-` is needed there.

On this already trained start the only edit was checked: in an ordinary square causal
pass compute only the cells `столбец ≤ строка` (column ≤ row), and overwrite the upper cells with the mask, as before.
The result in substance: **the training did not change by a single bit, and the time of the pass became shorter**.
All logits of all 21 positions, all four values of the losses, the state of the model, the moments and the step
of the optimizer, the state of the randomness are identical bit for bit in both arms. The time of four real
updates: 110.362 ms against 85.296 ms, that is, 25.066 ms less. The memory allocations matched
to the byte.

An honest boundary: this is one pair of runs. It does not prove a stable average speed-up.

## The acquisition of the common start: W0 → S0

One paid producer, 400 real native updates, the factor is off.

| Row | Before the lessons (W0) | | | After 400 lessons (S0) | | |
|---|---|---:|---:|---|---:|---:|
| | answer | NLL | rank | answer | NLL | rank |
| T1 `9-4 =` → `+` | `=` wrong | 8.415277 | 229 | **`+` right** | **1.347864** | **1** |
| T2 `4-9 =` → `-` | `=` wrong | 7.506494 | 184 | `+` wrong | 2.428025 | 2 |

The losses: the first 6.620899, the last 1.214253. `learning_qualified = true`, acquired `["T1"]`.
The trainable weights really changed, all the values are finite, the snapshot passed the typed
check `ValidateFullCheckpointArtifact` with an explicit topology of the adapters.

## The panel of four rows in both arms

The states: A0 and B0 are before the four updates of the arm, A1 and B1 are after them.

| Row | Reference | A0 | A1 | B0 | B1 |
|---|---|---|---|---|---|
| T1 (training) | `+` | `+` right | `+` right | `+` right | `+` right |
| T2 (training) | `-` | `+` wrong | `+` wrong | `+` wrong | `+` wrong |
| E1 (examination) | `+` | `-` wrong | `-` wrong | `-` wrong | `-` wrong |
| E2 (examination) | `-` | `-` right | `-` right | `-` right | `-` right |
| **Right of 4** | | **2** | **2** | **2** | **2** |

The NLL by rows (identical in both arms):

| Row | before (A0 = B0) | after (A1 = B1) | change |
|---|---:|---:|---:|
| T1 | 1,347864 | 1,327626 | −0,020238 |
| T2 | 2,428025 | 2,403050 | −0,024975 |
| E1 | 3,050160 | 3,049721 | −0,000439 |
| E2 | 2,547559 | 2,526272 | −0,021287 |

The strict ranks of the right answer did not change: T1 = 1, T2 = 2, E1 = 4, E2 = 1 in all four
states. Four updates improved the confidence but did not switch a single answer.
`learning_delta_A` and `learning_delta_B` matched completely, therefore the difference of the training between the arms
equals zero on all axes.

## The price of the training: four real updates

Exactly four calls of the native trainer are measured. The building, the loading, the snapshots, the fingerprints,
the diagnostic readings and the writing of files are outside the window. There is no forced garbage collection and no hidden
warm-up.

| Reading | A (control) | B (edit) | Δ = B − A |
|---|---:|---:|---:|
| Time, ms | 110.362 | **85.296** | **−25.066** (0.773×) |
| Allocations of the thread, bytes | 13 642 776 | 13 642 776 | **0** |
| Processor time, ms | 93.750 | 93.750 | 0.000 |
| Garbage collections 0/1/2 | 2 / 0 / 0 | 2 / 0 / 0 | 0 / 0 / 0 |

The processor time is uninformative here: 93.75 ms are exactly six ticks of the Windows clock of
15.625 ms, that is, the resolution of the counter is coarser than the measured difference. As a separate line of context:
the peak working memory of the process is 45 576 192 bytes for A and 45 641 728 for B; this is not the peak memory
of the training window.

The expense of the producer is recorded separately and is never attributed to the arms: 2296.808 ms,
1 363 348 376 bytes of allocations, 2609.375 ms of processor time for 400 updates.

## Equivalence: the factor did not change a single bit

| What is compared | Result |
|---|---|
| Full logits of all 21 positions, 4 rows, the state "before" | A0 = B0 by the fingerprint, all 4 rows |
| Full logits of all 21 positions, 4 rows, the state "after" | A1 = B1 by the fingerprint, all 4 rows |
| Logits of the last position (256 numbers) | matched bit for bit in all 8 comparisons |
| State of the model | A0 = B0 and A1 = B1 by the summary fingerprint |
| Four values of the losses | the bits matched: 1.1465623 · 1.2090048 · 1.1422932 · 1.2038769 |
| Step and moments of the optimizer | step 404 in both; the moments matched bit for bit |
| State of the randomness | restored and compared in both arms |
| Frozen weights (12 keys) | did not change in either arm |
| Trainable arrays (4 keys) | changed in both arms |
| Finiteness of the values | all the values are finite in both arms |

`numerical_parity = OK`. The restoration of the common start is checked completely: 16 named keys,
16 matching shapes, 16 matching sets of bits; the transfer of the state of the optimizer is accepted, the reverse
output gave the same keys, shapes and moments at step 400.

## The counters of the scalar products

| Quantity | Expected by the card | A | B |
|---|---:|---:|---:|
| Suitable forward passes | 4 | 4 | 4 |
| Length of the sequence | 21 | 21 | 21 |
| Candidate cells | 7056 | 7056 | 7056 |
| Cells computed | A 7056 / B 3696 | 7056 | **3696** |
| Cells skipped | 3360 | 0 | **3360** |

Everything matched to the unit: 47.6 % of the cells of the scores are skipped. In itself this is a mechanical property
of a triangle and not a measured gain; only the measured time is considered a gain here.

## The actual budget of calls

| Work | Assigned | Actually |
|---|---:|---:|
| Producer: updates / forward / backward | 400 / 400 / 400 | 400 / 400 / 400 |
| Producer: diagnostic forward | 4 | 4 |
| Arm A: updates / forward / backward | 4 / 4 / 4 | 4 / 4 / 4 |
| Arm B: updates / forward / backward | 4 / 4 / 4 | 4 / 4 / 4 |
| Arms: diagnostic forward | 16 | 16 |
| Consumer: updates / targets | 8 / 168 | 8 / 168 |
| Producer and consumer: updates of the optimizer / targets | 408 / 8568 | 408 / 8568 |
| Producer and consumer: forward / backward | 428 / 408 | 428 / 408 |
| DPO / generation / external teacher / training of the vocabulary | 0 | 0 |
| Seeds / repetitions / hidden warm-up / order B→A | one set / 0 / 0 / 0 | one set / 0 / 0 / 0 |

The consumer fitted into 5.76 s with a limit of 1800 s: the build 2.39 s, arm A 1.02 s, arm B 0.67 s,
the comparison 0.17 s; all the steps came out with the code 0.

## Concrete improvements

1. **The time of four real updates became shorter by 25.066 ms**, from 110.362 to 85.296 ms,
   that is, to 0.773 of the initial one. This is the only useful measured gain of the experiment.
2. **The training did not suffer by a single bit.** All logits, losses, the state of the model, the moments and the step
   of the optimizer matched. Such an edit does not need a separate proof that it does no harm to the quality:
   the outputs are identical.
3. **The memory did not grow.** The allocations of the thread matched to the byte, the edit creates no new buffers,
   the number of garbage collections is identical.
4. **The counters confirmed the mechanics.** Exactly 3360 of 7056 cells are not computed, exactly as
   the formula of the triangle predicts for the length 21 and four forward passes.

## Concrete deteriorations and the limits of the conclusion

1. **The accuracy did not grow and could not have grown.** 2 of 4 in both arms and in both states.
   This is the same score that a constant answer gives on this panel, therefore by accuracy the result is
   indistinguishable from an answer without a model.
2. **The examination is not learned.** The model answers both examination rows with `-`; one hit of
   two is a consequence of the fact that one of the rows really is negative, and not of a generalisation.
3. **The acquisition is partial: 1 of 2.** The row T2 never became right: the model answers both
   training rows with `+`. For a check of the price this is enough, but it is not a rule of the sign.
4. **One pair of runs.** The arms went as different processes (identifiers 21240 and 17292), therefore
   the just-in-time compilation is paid for by each separately and B did not use the warm-up of A. But there are no repetitions,
   the spread between runs is not measured, and a statement about a reproducible average speed-up **is not
   made**. The card forbids repeating the run without permission.
5. **The processor time did not show anything.** Both arms gave 93.75 ms, six ticks of the clock; the difference
   is smaller than the resolution of the counter. Therefore the gain is confirmed only by the wall time.
6. **A window of four updates is small.** The share of the one-off expenses of the start is noticeable in it, and not only
   the arithmetic of the attention. On long sequences the saving of cells grows quadratically, but
   this experiment did not change the length and does not contain such a measurement.
7. **The cached pass was not touched.** `ScaledDotProductWithPast` and all the other matrix
   multiplications remained as before; generation was not started in this experiment.

## The fingerprints of the sources

| What | Value |
|---|---|
| Pinned core | `26332500f76ea8345256c73ecfd44c0023b7e883` |
| Files of the copy of the sources | 36, of them 33 equal byte for byte, 3 changed |
| Changed copies | `00.TensorCore/Core/SimdOps.cs`, `00.TensorCore/Core/TensorOps.cs`, `03.TransformerModel/Layers/CausalSelfAttention.cs` |
| Fingerprint of the topology of the experiment | `8f58ee5df35f811e786804b8fef417d36461117404c24d8301af61548aa8e0ad` |
| Fingerprint of the setting of the adapters | `728ef9438b5f80b6b04fe3ab835941a556e1b02410b755d0bbc389ada78a4602` |
| Fingerprint of the training set | `5fb81eabe5099672470a6bde4403809282481f4a1ec213846c3e63177e2fd514` |
| Common start | family `h64-causal-scores/v1`, status `COMPLETE`, step of the optimizer 400 |

Two fingerprints are private identifiers of this card; they do not claim the authority of the product
topology. The environment: the development kit `dotnet` 10.0.302, the working environment `net9.0`, execution on
.NET 9.0.18. The build passed without warnings, the only permitted entry ended with the code 0.
The preflight build of the node was made into a temporary directory outside the repository, there was no training in it,
the directory is deleted, its absence is checked by a reading.

## The candidate

The experiment is valid and showed one useful measured improvement, therefore a candidate is created:
[`fix-candidate.md`](fix-candidate.md). The product code was not changed by this experiment; the transfer is
a separate decision of Luba. The card forbids changing the common list of possible edits, and it was not changed.
