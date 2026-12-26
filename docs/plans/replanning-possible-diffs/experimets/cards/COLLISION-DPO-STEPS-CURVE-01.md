# COLLISION-DPO-STEPS-CURVE-01 — do preference steps keep accelerating and how many of them are really needed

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG22/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 96. It **does not change** the cards of the experiments 57–59, 67–95 and
does not relaunch them.

## Where the question came from

The experiment 95 found something unexpected: preference steps **do not fade out, but accelerate**. The increment grew
monotonically from +0.0050 at the first step to +0.0085 at the tenth — by 70 %, — and the sum of ten steps
turned out 46 % bigger than the sum of ten single ones.

From this I made a rough estimate and honestly called it a rough estimate:

> If the increment reaches a shelf around 0.0085–0.010 per step, then from −0.4031 to +0.5087
> about **one hundred steps** are needed. This is **a rough estimate by the tail of the measured curve**, and not
> a measurement: the increments are still growing, and the curve was not taken that far.

The estimate stands on the assumption that the acceleration is about to end. And it may not end.
If the increments keep growing, the hundred will turn out strongly overestimated, and the conclusion "preferences
are practically powerless" will have to be softened.

This experiment replaces the estimate by a measurement.

## The single factor — how many preference steps

The first ninety lessons in both arms are byte-identical: eighty corrections of the affected
row, then a portion of ten spoiled lessons. Further — only preference steps.

| Arm | Preference steps |
|---|---:|
| **A** | **10** |
| **B** | **50** |

The arm A is exactly the arm "ten preference steps" of the experiment 95 and serves as a built-in
check.

## What counts as the result

1. **The advantage of the affected row after each step** in the arm B — a full curve of fifty
   points instead of ten.
2. **The form of the increment**: it keeps growing, reaches a shelf or starts to fall.
3. **A check of my estimate.** If the increments reach a shelf around 0.0085–0.010, over
   fifty steps about +0.45 will accumulate, and the row will end up around +0.05. If the acceleration
   continues — noticeably more.
4. **How many steps are needed up to the level of ten lessons** (+0.5087) — by the measured curve, and not
   by the estimate.
5. **What happens to the extraneous rows** over fifty steps: the lessons have a compression towards
   the mean (experiment 87), for preferences it was not measured.
6. **Built-in check**: the first ninety lessons of the arms A and B must coincide byte by byte, and
   all one hundred lessons of the arm A and its ten steps — with the arm "ten preference steps"
   of the experiment 95.

## The prediction declared in advance

I expect that **the acceleration will slow down, but will not stop**: the increment will reach about 0.012–0.015 by
the fiftieth step, the sum over fifty steps will be **+0.45…+0.60**, and the affected row
will end up around **+0.05…+0.20**. From here up to the level of ten lessons
twenty to forty more steps will be needed, that is, **70–90 in total**, and not a hundred.

The basis: the increments grew with a slowdown — the additions between neighbouring steps decreased from
0.0010 to 0.0001, — so the curve of the increment itself reaches a shelf, but the shelf is above 0.0085.

If the acceleration, on the contrary, speeds up and fifty steps outweigh ten lessons, the conclusion of the experiments 94
and 95 about the weakness of preferences will have to be softened substantially, and I will do it.

## Limits declared in advance

One run per arm. Two numbers of steps are checked, and not a continuous dependence, but the curve
by each step inside the arm B is taken fully. The speed of training of preferences is
still `1e-5` against `3e-3` for the lessons, and it cannot be aligned here — see the boundaries
of the experiment 95. One affected row, `Abs`; experiment 87 showed that the numbers depend on the row. The advantage
is measured, and not the general quality of the model. The model, the lessons and the learning rate are inherited from
experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

