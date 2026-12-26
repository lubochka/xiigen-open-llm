# FROZEN-BASE-CHECK-REPEATS-01: how much faster exactly the correction is, if measured by repetitions

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Addressed STATE/LEARN boundary:** Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** The name diagnostic/reader/qualification does not free a new program from the assigned real training. Use the concrete learner, data, start and budget of this card; a trained checkpoint is a start, not a replacement of the training section. Zero for a control arm or a reader is admissible after a common Train; a whole program at zero is not accepted. Before/after and a non-zero acquired/kept skill are mandatory, the state/counters and an independent answer do not substitute for each other. A historical readback is not launched as a new experiment; its separate training repeat is given in the passport. The full catalogue and the addressed exceptions: [37](../37-full-catalogue-learning-coverage.md), the rule: [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->
<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ04/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of experiment 63. It **does not change** the cards of experiments 04, 60, 61 and 62 and
does not relaunch them.

## Why it was needed

Experiment 62 discovered something unpleasant about the method of the three previous experiments: **three repetitions of one and the same
settings gave 7 750, 8 900 and 9 222 milliseconds per update — a spread of 19 % at fully
identical work.** The percentages named in experiments 60 and 61 could not be obtained from one ordered pair,
and I already downgraded them there to "the direction is confirmed, the size is not
established".

Experiment 62 itself recorded what is needed next: not fewer than five repetitions of each setting with
an alternating order. This experiment does exactly that.

## What is measured

The factor is the former one and the code is the same: how the bits of the frozen base are compared.

- **Setting A** — element by element, as it was.
- **Setting B** — by whole byte ranges, the correction.

Only **the method of measurement** changes: instead of one run per setting — **five each**, and
the order alternates, so that no setting is systematically first or second.

| Run | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Setting | A | B | B | A | B | A | A | B | A | B |

The order is assigned in advance and chosen so that the sum of the positions of both settings is almost
the same: 27 against 28. This equalizes the gift of the warmed cache, which in experiment 61 turned out
noticeable.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ04` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/FBQ04/Run.ps1` |
| Result | `FBQ04/results-NN`, inside it one folder per run |
| Trained start | the same package as in experiments 60, 61 and 62, checked by the fingerprint |

The hosts of experiments 04, 60, 61 and 62 **are only read**. The product code does not change.

## The budget assigned in advance

Ten updates per run, ten runs — five per setting. The numbers are assigned before the run.
The volume of the storage will not grow much at that: the training is deterministic and identical in all
runs, therefore the snapshots of the model coincide byte by byte and already lie in the storage — this was checked in
experiment 61.

## What counts as the result

1. **Five values of time per update for each setting**, and not one.
2. **The median and the bounds for each setting.** If the ranges do not overlap, the size can
   be named, and it is taken as the distance between the medians.
3. **Whether the ranges overlap.** If yes, the honest conclusion is "the difference is smaller than the own
   spread of the measurement", and no percentage is named.
4. **Whether the training coincided byte by byte in all ten runs.** This is a mandatory condition: without
   it the comparison of the price is invalid.
5. **The spread inside a setting** is a separate quantity that must be named directly: it is
   the measure of trust in all previous percentages of this series.

A negative outcome is a full-fledged result: if at honest repetitions the ranges overlap,
it will have to be admitted that even the direction that seemed firm rested on a small number of points.

## Limits declared in advance

Five repetitions are five points, and not strict statistics; the median and the bounds are named as
observations, confidence intervals are not computed. The machine is not isolated: an outside load
stays a probable cause of the spread and is not controlled. The price on this model and
this budget is measured. A transfer to the product is decided by Luba.

