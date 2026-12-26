# BACKWARD-SCRATCH-QUALIFIED-01: how much memory one temporary array per call saves instead of an array per position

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BWS01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of experiment 65. It **does not change** the cards of experiments 05, 60–64 and does not
relaunch them.

## Why it was needed

Today's panel proved that the resource numbers of experiments 04, 05, 06 and 07 were measured where
there was no training. The factor of experiment 04 was re-measured by experiment 60, the factor of experiment 06 by experiment 64. **The factor
of experiment 05 stays not re-measured**, and this experiment closes it.

Experiment 63 showed that time must not be measured on this machine: within sixteen minutes it
slows down twofold. Experiment 64 showed that allocated bytes, on the contrary, are measured with a precision of
0.0003 % and allow naming the magnitude. The factor of experiment 05 by its nature saves exactly
memory, therefore the method taken is the same one that worked in experiment 64.

## The single factor

At the backward pass of preference training a softmax is computed for every active target
position. It needs a temporary array as long as the vocabulary.

- **Arm A, as it was**: a new temporary array **for each position**.
- **Arm B, the correction**: one temporary array **per call of the backward pass**, which
  is reused at all positions.

The array is local to the call, therefore the correct and the rejected side each have their own; there is no common
array for the two sides. All elements are overwritten completely at each position, therefore
values are not carried over between positions. When there are no active positions, the method returns
earlier, and the array is still not created.

The result of training must coincide **byte for byte**: only the place from which the memory
for the intermediate computations is taken changes. If it diverges, the conclusion on the cost is invalid, and the
divergence itself becomes a far more important finding.

## What is added compared with experiment 05

The same as in experiment 64: **a trained start** instead of a clean one and **allocated bytes** as the metric,
three repeats per setting with an alternation of the order. Time is recorded next to it as an observation and
is not a conclusion.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BWS01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BWS01/Run.ps1` |
| Result | `BWS01/results-NN`, inside it one folder per run |
| Trained start | the same package as in experiments 60–64, reconciled by the fingerprint |

The sources and both variants of the factor are taken from the host of experiment 05 and **are only read**. The product
code does not change.

## Budget and order assigned in advance

Ten updates per run, six runs, three per setting, order `A B B A B A`.
The sums of positions are 11 against 10.

## What counts as the result

1. **Allocated bytes per update** in each setting: three values, the median and the spread.
2. **The magnitude may be named only if the ranges of the three repeats do not overlap.** The same
   criterion as in experiments 63 and 64 is observed just as strictly.
3. **Whether the training coincided byte for byte in all six runs.**
4. **Whether the trained start was confirmed**: 33 characters out of 33 on both lessons.
5. **Reconciliation of the magnitude with the design**: the saving must be close to the product of the size
   of the vocabulary, the number of active positions and the size of a floating-point number, multiplied by the number
   of backward passes per update. If the measured number is far from this estimate, then
   something else was measured, and this must be said.

A negative outcome is a full-fledged result: if the saving turns out to be inside the spread, the factor
gives no measurable benefit at this volume.

## Limits declared in advance

Three repeats are three points. The saving is proportional to the size of the vocabulary and the number of active positions in
the lesson; on other data the share will be different. One backward pass inside a training
step is measured, not the whole training. No conclusion on time is drawn here at all. Luba decides the transfer into the product.

