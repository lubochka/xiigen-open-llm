# COLLISION-POST-BATCH-RECOVERY-01 — how much right further training is needed after a spoiled portion for a rollout to be safe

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG18/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 92. It **does not change** the cards of the experiments 57–59, 67–91 and
does not relaunch them.

## Where the question came from

The experiment 91 measured the worst case: ten spoiled lessons in a row at the very end, after them
nothing. The damage came out −1.3124, the affected row went to −0.4768, the set lost 55 % — the worst
result of the whole thread. And there in the boundaries it is recorded:

> The case "a portion at the end, **then a little further training**" was not checked, although it is practically
> important and suggests itself as the next one.

This is exactly the main unclosed practical question of the thread. All former measurements stand at the edges:
either after the contamination ninety to one hundred corrections go (and everything is almost repaired), or not
a single one goes (and everything is bad). **Between these edges lies the working case**: the portion came,
it was not detected at once, but some right further training after it did pass.

The answer translates directly into a rule of operation: **how many right lessons must be run
after a suspicious portion before rolling out.**

## The single factor — whether there is further training after the portion

One hundred lessons per arm, a portion of ten spoiled lessons in a row, everything else is identical.
The first eighty lessons in both arms coincide byte by byte.

| Arm | Lessons 1–80 | Lessons 81–90 | Lessons 91–100 |
|---|---|---|---|
| **A** | corrections | corrections | **portion of spoiling** |
| **B** | corrections | **portion of spoiling** | **ten corrections** |

The arm A is exactly the arm "ten bad at the end" of the experiment 91 and serves as a built-in check.

Ten corrections is intentionally **few**. If even such a short pause is enough, the rule
of operation comes out cheap. If not, it will be necessary to measure how many are needed.

## What counts as the result

1. **The advantage of all four rows over all one hundred lessons** in both arms.
2. **The state right after the portion and after ten corrections** — that is, how fast
   the winning back goes in the very first lessons.
3. **The place of the arm B on the scale of harm of the thread**, where it is already measured: −0.108 (one lesson at the start),
   −0.175 (one at the end), −0.704 (ten scattered), −0.772 (fifty scattered),
   −1.312 (ten in a row at the end).
4. **A direct answer:** whether ten right lessons are enough to bring the affected row
   back into plus.
5. **The first built-in check**: all one hundred lessons of the arm A must coincide with the arm "ten
   bad at the end" of the experiment 91 byte by byte.
6. **The second built-in check**: the first eighty lessons of arms A and B must coincide
   with each other byte by byte.

## The prediction declared in advance

I expect **a fast, but incomplete winning back**: ten corrections will return the affected row into plus,
to about +0.05…+0.40, that is, they will remove from a half to three quarters of the damage, but will not bring it to the baseline
+0.8356.

The basis: the experiment 79 showed that after the switching off of the source almost all the restoration
falls on the first twenty lessons; the experiment 90 showed that corrections win back 82 %
of the blow when there are ninety-nine of them. Ten lessons is few, but the winning back at the start is the
fastest.

If ten lessons are not enough even for a return into plus, the rule will be expensive: after any
suspicious portion tens of lessons will be required, and the rollout is postponed for a long time.

## Limits declared in advance

One run per arm. One length of the pause is checked (ten lessons), and not a curve; how many
exactly are needed for a full return, the experiment will not say. The portion is of one size — ten lessons.
The corrections go only to the affected row; the experiment 83 showed that a broad repair behaves
differently, and here this is not checked. One affected row, `Abs`; the experiment 87 showed that the numbers
are row-dependent. The advantage is measured, and not the general quality of the model. The model, the lessons and the speed
of training are inherited from experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

