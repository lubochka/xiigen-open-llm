# COLLISION-RECALIBRATION-01 — can preference steps return the sensitivity to a deaf model

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**The addressed boundary LEARN/METRIC:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the right answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately. Distinguish the scale, the denominator, the trajectory mean, last-pre-update and the final checkpoint; unknown is not 0. The negative witness is an identical outcome at gained/lost or a substitution of the final by the average; the positive one — the same raw give the right row-by-row output. A recount of the kept raw is a separate check of the meter with Train0; it does NOT replace the mandatory updates/training cycle of this card. Do not add new unassigned auxiliary training; a source proof, a scientific launch and a formatter check have different statuses.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN full-catalogue-learning-2026-10-27 -->
> **A full training cycle is mandatory (27.10.2026).** In this diagnostic comparison perform the acquisition/continuation, the damaging and the correcting lessons assigned below, and not only recount the metric of the kept curve. Record the initial trained state before the factor and the final state after real updates; before/after are taken from the already assigned panels, without hidden additional calls. Show the correctness and the retention together with the margin, an independent gold and all deteriorations. A new programme with zero Train does not close the card; the old receipts are kept. The exact schedule and budget below are not replaced by another dose. The full catalogue and the boundaries of the check — [37](../37-full-catalogue-learning-coverage.md), the rule — [30](../30-failure-recovery-and-learning-validity.md).

> **Executor:** the model of the current session, a Russian report, the exact H/R/entry from the card and skills/launch-wait from [31](../31-tool-discovery-and-wait.md). After launch wait for the terminal of the same handle in the current turn, without duplicates and a polling service. STOP/NEXT from Luba are immediate: do not continue the previous experiment with a report or cleanup. This is a documentary contract; runtime is not allowed now.
<!-- END full-catalogue-learning-2026-10-27 -->
<!-- BEGIN result-navigation-2026-10-27 -->
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDR02/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 70. It **does not change** the cards of experiments 57, 58, 59, 67,
68, 69 and does not relaunch them.

## Why it was needed

The experiment 69 went through five cycles "spoiling — repair" and discovered not a failure of the repair, but **a fading**:
the swing of the preference shrank from ±0.8 to ±0.13, the peak after the fifth repair is only +0.064.
The model keeps giving the right answer, 22 characters of 23, but almost stopped distinguishing
the right text from the erroneous one.

Hence a direct practical question that has not been asked yet: **can its
sensitivity be returned without touching the lessons — by preference steps alone?**

If yes, a deaf model has a cheap mending, and the scheme of periodic cleanups can be
applied longer. If no — the fading is irreversible within this instrument, and the only
way out after several cycles is a rollback to a saved point.

## Why a series of steps is checked, and not one

In the original setting one correcting preference step raised the advantage from +0.825412 to
+0.835611, that is, by only **0.0102**. One step is a weak instrument, and checking
the restoration with it is pointless: it will show nothing in either direction.

Therefore **a series of ten preference steps in a row** is checked, with a reading of the advantage after
each. Ten is assigned in advance and is not tuned by the result.

## The single factor — the state to which the series is applied

The lessons, the trained start, the speed of training, the optimizer and the seed coincide with the experiment 69.
Exactly one thing is added: **after one hundred lessons both arms are given a series of ten preference
steps** on the same correcting pair.

| Arm | One hundred lessons | Then |
|---|---|---|
| **A** | all one hundred with the outdated text — a deeply damaged state, the advantage around −0.76 | ten preference steps |
| **B** | five cycles of spoiling and repair — a deaf state, the advantage around +0.06 | ten preference steps |

So one and the same instrument is checked on two different illnesses: on a deep damage and
on a loss of sensitivity.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDR02` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDR02/Run.ps1` |
| Result | `CDR02/results-NN` — the entry itself chooses the first free number |

The logic is copied from the node of the experiment 69; the nodes of the former experiments and the product code are **only read**.

## What counts as the result

1. **The curve of restoration**: the advantage after each of the ten preference steps, separately
   for each arm.
2. **Whether the advantage of the deaf arm returned** to a level comparable with the original +0.836, or
   stayed in its narrow band.
3. **What the same ten steps do with the deeply damaged arm** — whether they pull it out of
   minus at all.
4. **Two built-in checks**: the first ten lessons coincide for both arms; the first one hundred
   lessons coincide with the experiment 69.
5. The number of right characters of the answer before and after the series — separately: it is important to check that
   the restoration does not spoil the answer itself.

A negative outcome is a full-fledged result: if ten preference steps change almost nothing,
then the fading is not cured by this instrument, and after several cycles there remains
only a rollback to a saved point. This is a direct practical indication.

## Limits declared in advance

One run per arm. Ten preference steps are a budget assigned in advance, and not found
by a search; if the restoration goes on, but does not finish within ten steps, it will be
written so. The retention of one pinned row is measured, and not the general quality of the model.
The model, the lessons and the speed of training are inherited from experiments 57 and 69. A transfer to the product is decided by
Luba.

