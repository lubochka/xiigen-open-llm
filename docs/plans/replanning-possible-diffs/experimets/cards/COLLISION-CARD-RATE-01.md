# COLLISION-CARD-RATE-01 — what happens at the card speed of training 1e-5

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG24/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 98. It **does not change** the cards of the experiments 57–59, 67–97 and
does not relaunch them.

## Where the question came from

The experiment 97 changed the speed of the lessons for the first time and found the main limitation of the whole thread: at `3e-4`
the affected row **does not go into minus even once**, whereas at `3e-3` it falls through to
−0.4759. The crossing of zero turned out to be a property of an inflated speed.

And there the boundary is recorded:

> Two speeds are checked, and not a curve. What happens at the card `1e-5`, the experiment does not
> say; `3e-4` is still thirty times higher than it.

The card `1e-5` is **the value from the original card of the experiment** and the same speed that stands
by default at the preference step in the product trainer (`DefaultLearningRate`). That is, this is
not an arbitrary point, but **the setting with which the product actually works**.

If on it the picture turns out even softer, the conclusion for the product will be direct: the horrors measured by the thread
are a consequence of the acceleration introduced for the sake of the speed of the experiments, and not of what happens in
real operation.

## The single factor — the speed of training of the lessons

One hundred lessons per arm, the schedule as in the experiments 92, 93 and 97: eighty corrections of the affected
row, a portion of ten spoiled lessons, ten lessons of restoration. The acquisition in
both arms is common and goes at the former speed `3e-3`, therefore the reference point is one.

| Arm | Speed of the lessons of the arm |
|---|---|
| **A** | **3e-4** — as in the arm B of the experiment 97 |
| **B** | **1e-5** — the card one |

The arm A is exactly the arm "lessons at 3e-4" of the experiment 97 and serves as a built-in check.

## What counts as the result

1. **The advantage of all four rows over all one hundred lessons** in both arms.
2. **The level before the portion.** At `3e-4` eighty lessons brought the row to +0.9433,
   almost to the ceiling. At `1e-5`, thirty times slower, they may not reach the ceiling —
   and this is important in itself: then the damage will have to be compared from different levels.
3. **The depth of the pit after the portion** at the three speeds together: `3e-3` gives 1.4316, `3e-4` gives
   0.7623, `1e-5` is measured here.
4. **The winning back over ten lessons of restoration**, which at `3e-4` was already zero.
5. **Built-in check**: all one hundred lessons of the arm A must coincide with the arm "lessons at
   3e-4" of the experiment 97 byte by byte.

## The prediction declared in advance

I expect two things at once.

First: **eighty lessons at `1e-5` will not bring the row to the ceiling.** It will stay
approximately at the level of the baseline +0.8356 or slightly higher, around **+0.84…+0.88**, instead of +0.9433.

Second: **the damage from the portion will turn out small, but noticeable** — around **0.25…0.45** instead of 0.7623,
that is, again sublinearly, and the row will stay deep in plus, around **+0.45…+0.60**.

The basis: from `3e-3` to `3e-4` the damage fell 1.9 times at a tenfold fall of the speed;
if the same order of sublinearity is kept, at a further thirtyfold fall the damage
will decrease about two to three times.

If the damage turns out **negligible** — say, less than 0.1, — the conclusion will be even harsher in favour
of the product: at the working speed ten spoiled documents in a row are practically harmless, and
the whole alarm of the thread relates only to the accelerated mode.

## Limits declared in advance

One run per arm. Three points of speed are three points, and not a curve. The acquisition in both
arms goes at `3e-3`, therefore the experiment answers the question about the speed of spoiling and repair, and not about
what would be at a slow training of the whole model. If the arms come to the portion at different
levels, the comparison of the depth of the pit will have to be made from the own level of each arm, and this
will be said in the report explicitly. One affected row, `Abs`; the experiment 87 showed that the numbers
are row-dependent. The advantage is measured, and not the general quality of the model. The model and the lessons
are inherited from experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

