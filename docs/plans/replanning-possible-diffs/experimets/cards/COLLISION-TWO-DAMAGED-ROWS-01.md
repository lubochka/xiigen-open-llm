# COLLISION-TWO-DAMAGED-ROWS-01 — what to do when two rows are damaged at once: repair one or both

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG35/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 109. It **does not change** the cards of the experiments 57–59, 67–108 and
does not relaunch them.

## Where the question came from

All experiments of the thread since the 57th spoil **exactly one** row. In the product this does not happen: a portion of bad
documents affects several files at once, and they have to be repaired from a common budget of lessons.

The thread already knows that the rows compete for this budget. The experiment 100 measured directly: while the affected row was being repaired,
the neighbouring ones sagged — the middle one went from +0.1644 to −0.0778. While the neighbours were being taught,
the affected one sagged. So with **two** damaged rows the repair of one may hinder
the repair of the other, and it is not even known what is more profitable: to cure one fully or both by half.

This question cannot be decided from what is already gathered. The experiment 100 measured **undamaged** neighbours, but
here both rows are knocked down, and both pull the budget to themselves.

## The single factor — how the budget of the repair is distributed

The speed of the lessons `3e-3`. Both rows — the affected `Abs` and the neighbouring `Magnitude` — are damaged
**identically and simultaneously**, after which both arms get sixty lessons of repair each,
but distributed differently.

The common part, identical in both arms:
- eighty lessons of correction of the affected row, as in all experiments since the 103rd;
- a window of spoiling at the lessons 81–140: every second lesson is spoiled, the spoiled lessons go in
  turn to the two rows — **ten** to each, exactly the same dose as in the experiments 103–108;
  the unspoiled lessons of the window also go in turn with the right texts of both rows.

| Arm | Where the sixty lessons of repair go | Lessons in total |
|---|---|---|
| **A** | **all sixty — to the affected row `Abs`** | 200 |
| **B** | **thirty to `Abs`, thirty to `Magnitude`**, in turn | 200 |

The outdated text of the second row is its own erroneous answer from the set, the corrected one is
its right one. No new material is invented.

## What counts as the result

1. **The advantage of both damaged rows over all two hundred lessons** in both arms.
2. **The sum of the advantages of the two rows at the end.** This is a direct measure of what is more profitable for the set as
   a whole: to cure one or both by half.
3. **What happens to the second row while only the first one is repaired.** The experiment 100 on
   undamaged neighbours saw a sag; here the row is already knocked down, and it is important whether it continues
   to fall.
4. **The right characters of the answer of both rows** over the whole length.
5. **A comparison with a single damage.** The pit of the affected row at a double spoiling must
   differ from the 0.9554 measured at a single one: part of the spoiled lessons went to the other
   row.
6. **Built-in check number one**: the first eighty lessons of both arms must coincide
   with the arm "repair by repetition of a lesson" of the experiment 107 byte by byte — before the start of the window of spoiling the schedule
   is the former one.
7. **Built-in check number two**: the first one hundred and forty lessons of the arms A and B must coincide
   with each other byte by byte — their window of spoiling is common.

## The prediction declared in advance

**First — the sum will be higher at a split repair.** I expect that in the arm B the sum of the advantages of the two
rows will turn out **bigger** than in the arm A, and noticeably: a difference of **0.15…0.40**.

The basis: the repair reaches a plateau by the third ten of applications (experiments 103 and 108), so
the second thirty lessons given to `Abs` in the arm A will add almost nothing, and the same thirty
given to `Magnitude` in the arm B will fall on its steep first stretch.

**Second — the abandoned row will continue to fall.** I expect that in the arm A the advantage of `Magnitude` by
the end will turn out **lower** than right after the spoiling, by at least **0.05**: by the experiment 100 the repair
of one row pushes the others down.

**Third — the affected row in the arm B will lag behind moderately.** I expect that `Abs` in the arm B will end
lower than in the arm A, but by less than **0.10**, because thirty lessons already bring it to
a plateau.

If the sum turns out **higher in the arm A**, then a concentrated repair is more profitable even with two
damages, and this directly contradicts the expectation from the plateau — then it will be necessary to look for how the repair
of one row helps the other.

## Limits declared in advance

One run per arm. Two damaged rows are two; the behaviour at three and more is not
checked. The dose per row is the same as in the single experiments, but the window is twice wider (sixty
lessons against twenty), therefore the depth of the pit is not directly comparable with the experiments 103–108.
The distribution of the budget is checked at two points — "everything to one" and "equally"; intermediate shares
are not checked. Exactly `Abs` and `Magnitude` are damaged; `Sign` and the added `Negate`
stay undamaged and serve as a control. The speed of the lessons is one, `3e-3`; preference steps
are not used in this experiment at all. Experiments 87 and 97–99 showed that the numbers are tied to the row and to
the speed. The right characters of the answer are counted at a prompted continuation and only for the affected
row — for the second damaged row the node records only the advantage, and this limitation
is named in advance. The acquisition is common and goes at `3e-3`. The model and the lessons are inherited from experiments
57, 69, 73 and 88. A transfer to the product is decided by Luba.

