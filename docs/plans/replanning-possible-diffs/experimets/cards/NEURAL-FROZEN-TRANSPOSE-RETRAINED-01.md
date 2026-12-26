# NEURAL-FROZEN-TRANSPOSE-RETRAINED-01 — the same saving on the transposed matrix, but on a trained start

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed limit CORE/LEARN:** Check the kernel parity on the assigned real learning path: independent tensors/gradients/updates and a non-zero correct readout. The negative control detects the return of an error, the positive one keeps the lawful path; isolated0→0 is not training quality. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** The name diagnostic/reader/qualification does not free a new program from the assigned real training. Use the concrete learner, data, start and budget of this card; a trained checkpoint is a start, not a replacement of the training section. Zero for a control arm or a reader is admissible after a common Train; a whole program at zero is not accepted. Before/after and a non-zero acquired/kept skill are mandatory, the state/counters and an independent answer do not substitute for each other. A historical readback is not launched as a new experiment; its separate training repeat is given in the passport. The full catalogue and the addressed exceptions: [37](../37-full-catalogue-learning-coverage.md), the rule: [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->
<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FTR01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card. It **does not change** the card
[NEURAL-FROZEN-TRANSPOSE-01](NEURAL-FROZEN-TRANSPOSE-01.md) and does not overwrite its saved
result. This is a corrected setup assigned by the review of all fifty-six experiments.

## Why it was needed

The review of 23 October named experiment 02 the first of seven that need not a repeat but a
**corrected setup**: «a new check of the two arms of the same resource factor on a really trained
start. Four cold updates did not give a right answer; a separate long probe only
of one arm does not replace such a pair.»

What was in the original experiment and why this is not enough:

| What was measured | Value | Why the conclusion is incomplete |
|---|---:|---|
| Optimizer updates | 4 | Too few to learn anything at all |
| Correct answers on the exam before and after | 0 of 2 → 0 of 2 | The training did not take place, so «the price of the same training trajectory» was measured on a trajectory that taught nothing |
| Bytes allocated | 13 647 840 → 12 140 448 | The saving is real, but it cannot be called the price of training |
| Cache misses and hits | 8 and 24 | The mechanism works as intended |

A separate long probe of 400 updates exists, but it has **no second arm** and no
full portable state. The review directly forbade counting it as a completed repeat.

## The single factor does not change

It is the same as in the original card: **how the transposed frozen matrix is obtained**.

- **Arm A**: transpose it anew each time, with the original code.
- **Arm B**: transpose it once per layer instance and then take the ready one.

The experimental edit already exists and lies next to the original experiment
(`one-factor.diff`); here it is only read. The trainable low-rank adapters are recomputed
in both arms each time; only the unchanged base is cached.

## What is added compared with experiment 02

Exactly one thing: **an acquisition section before the measured window**.

Both arms first learn on the same two training rows **with the cache switched off**, until both rows
are answered correctly, with a hard ceiling of three thousand updates and an inspection every
twenty-five. This section is common; it is not measured and is not part of the price comparison. Since it
is identical in both arms, the trained start must match **byte for byte**; this is checked
by fingerprints of the weights, the optimizer moments and all recorded logits.

Then comes the measured window: **exactly four native updates**, with the same settings as in
the card of experiment 02: the same learning rate, the same order of rows, the same optimizer. The difference
from the original experiment is only in the input state: trained instead of cold.

Each arm is executed as a **separate process**, as in the original experiment. This is not a convenience: the counter
of allocations, the counters of garbage collections and the peak working set of neighbours in one process cannot be separated.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FTR01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FTR01/Run.ps1` |
| Result | `FTR01/results-NN` — the entry itself chooses the first free number |

The copy of the sources is taken from the original experiment 02 and is **only read**. The product code is not
changed. The results directory is always new: an occupied one is not overwritten.

## Model, data and state — nothing needs to be chosen

Everything is inherited from the card of experiment 02 without changes: vocabulary 256, window 64, hidden size 64,
one block, four query heads and two key-value heads, inner size 176; base seed
62001, adapter seed 62002, stream `frozen-transpose-probe-v1`, targets `q_proj`/`v_proj`, rank 4,
alpha 8, dropout 0; optimizer AdamW with the same coefficients; learning rate one thousandth;
representation: UTF-8 bytes without merges.

| Purpose | Row | Answer |
|---|---|---|
| Training 1 | `C# result sign: 9-4 =` | `+` |
| Training 2 | `C# result sign: 4-9 =` | `-` |
| Exam 1 | `C# result sign: 8-3 =` | `+` |
| Exam 2 | `C# result sign: 3-8 =` | `-` |

## What counts as the result

1. **Whether the training took place before the measured window.** The number of correct training answers at the entry of the window
   must be greater than at the cold start. If it stayed zero, the resource conclusion remains
   just as incomplete as in experiment 02, and this must be said directly.
2. **Whether the trained start of the arms matched**: fingerprints of the weights, moments and logits.
3. **Whether the course of training in the measured window matched**: four loss values, the final fingerprints
   of the weights and moments, all logits after the window. Without this the difference in price is worth nothing.
4. **Whether the learned answer was kept** after four updates in both arms.
5. **Separate price**: allocated bytes, time, CPU time, garbage collections, memory peak,
   bytes retained by the cache, misses and hits.

A negative outcome is a full result. If the acquisition does not reach two correct
answers out of two within three thousand updates, this is written directly, and the rule of the sign is
**not declared**: the review warned that one hit out of two equals a constant answer and
proves nothing.

## Limits declared in advance

The ceiling of the acquisition is finite and assigned in advance; not reaching it is not fitted to success
by increasing the budget. The rule of the sign is not declared without two correct answers out of two. What is measured is
the price of four updates, not of the whole training; the saving on copying is not turned into
a measured speedup. Time and CPU time are noisy by nature, one execution per arm.
This is an experiment of supervised training with low-rank adapters; about preference training it directly
proves nothing. Luba decides on the transfer into the product.

