# INITIAL-GRADIENT-COPY-QUALIFIED-01: how much memory the removed extra copy of the initial gradient saves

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFG01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of experiment 66. It **does not change** the cards of experiments 07, 60–65 and does not
relaunch them.

## Why it was needed

This is the **last** resource factor of the family 04–07 that had not been measured again. The panel proved today
that all four experiments measured the cost where there was no training. The factor of experiment 04 was measured again
by experiment 60, of experiment 06 by experiment 64, of experiment 05 by experiment 65. The factor of experiment 07 remained.

## The single factor

At the start of the backward pass the initial gradient was copied twice: once by an external call
and once more inside the storage of the tensor, which by design always makes its own copy.

- **The arm A — as it was**: an external copy of the initial gradient plus a copy inside the storage.
- **The arm B — the correction**: the external copy is removed; the defensive copy stays in place, because
  the storage still makes it.

Assigning the gradient directly is not allowed, and the design of the storage does not change. This is the removal of exactly
one extra copying, and not a weakening of the protection.

The result of training must coincide **byte by byte**.

## What is added compared with experiment 07

The same as in experiments 64 and 65: **a trained start** and **allocated bytes** as the metric, three
repetitions per setting with an alternating order. Time is recorded next to it as an observation; experiment 65
showed that its spread reached forty percent, so there will be no conclusions about time here.

## The prediction declared in advance

The initial gradient has the shape of the logits: the length of the sequence by the size of the vocabulary. In this
lesson the prompt is 91 characters plus the answer of 33 characters, that is, 124 positions; the vocabulary is 629 words; a floating-point
number is 4 bytes.

One copy: 124 × 629 × 4 = 311 984 bytes plus a header. There are two backward passes per update
— the right and the rejected sides. **The expected saving is about 624 thousand bytes per update.**

This prediction is recorded **before** the run. If the measured value diverges strongly from it, then
something else was measured, and I will say so directly.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFG01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFG01/Run.ps1` |
| Result | `LFG01/results-NN`, inside it one folder per run |
| Trained start | the same package as in experiments 60–65, reconciled by the fingerprint |

The sources and both variants of the factor are taken from the host of experiment 07 and **are only read**. The product
code does not change.

## Budget and order assigned in advance

Ten updates per run, six runs, three per setting, order `A B B A B A`.

## What counts as the result

1. **Allocated bytes per update**: three values, the median and the spread for each setting.
2. **The size can be named only if the ranges do not overlap.**
3. **Whether the measured value agreed with the prediction** of 624 thousand bytes.
4. **Whether the training coincided byte for byte in all six runs.**
5. **Whether the trained start was confirmed**: 33 characters out of 33 on both lessons.

A negative outcome is a full-fledged result.

## Limits declared in advance

Three repetitions are three points. The saving is proportional to the length of the sequence and the size of the vocabulary;
on other data the size will be different, but the formula above allows recomputing it. What is measured is
one copying inside the backward pass, and not the whole training. Time is not derived. The transfer to
the product is decided by Luba.

