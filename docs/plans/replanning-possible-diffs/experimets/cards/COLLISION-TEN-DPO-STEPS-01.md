# COLLISION-TEN-DPO-STEPS-01 — ten preference steps against ten lessons: a comparison by an equal number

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG21/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 95. It **does not change** the cards of the experiments 57–59, 67–94 and
does not relaunch them.

## Where the question came from and why it is not the one that suggested itself

The experiment 94 compared **one** preference step with **ten** lessons and honestly wrote down that
the units are not comparable. There it also named a direct check: to repeat the recovery step at
the speed of the lessons, so as to separate the speed from the state of the model.

**This check is not feasible here, and here is why.** The creation of a preference trainer for
low-rank adapters goes through `CreateForProjectLora`, which rigidly substitutes
`DefaultLearningRate`; it has no overload with a speed, and the constructor that accepts a speed
is closed. To set another speed, one would have to edit the common product
code that all nodes of the thread use. I will not do this: the rule of the thread is that the product
code is not touched. The check stays open and is recorded as such.

But something else is feasible, and this removes the main weakness of the experiment 94: **to compare ten preference
steps with ten lessons**, that is, by an equal number of applications of each means.

## The single factor — what one recovers with, at an equal number of applications

The first ninety lessons in both arms are byte-identical: eighty corrections of the affected
row, then a portion of ten spoiled lessons.

| Arm | Recovery |
|---|---|
| **A** | **ten ordinary lessons** with the right text |
| **B** | **ten preference steps** on the affected pair, step numbers 2–11 |

The arm A is exactly the arm "recovery by lessons" of the experiment 94 and serves as a built-in
check.

## What counts as the result

1. **The advantage of all four rows** after each way of restoration.
2. **How much one preference step wins back and how this adds up over ten.** The experiment 94
   gave one point: +0.0050 per step. If the addition is linear, ten will give about +0.05.
3. **A direct answer:** whether the path of preferences at the default settings can compare with
   lessons at an equal number of applications.
4. **The readings of each step**: the rewards relative to the reference model and the advantage of the rewards. By
   them it is visible whether the step weakens as it approaches or stays the same.
5. **Built-in check**: all one hundred lessons of the arm A must coincide with the arm
   "recovery by lessons" of the experiment 94 byte by byte, and the first ninety lessons of the arms A and B — with
   each other.

## The prediction declared in advance

I expect that **ten preference steps will turn out to be too few**: the affected row will rise approximately
to −0.42…−0.35, that is, it will stay deep in minus, whereas ten lessons bring it to
+0.5087. The basis: one step gave +0.0050, and if the addition is at least approximately linear, ten
will give about +0.05 from the bottom −0.4759.

If the steps turn out strongly non-linear and ten give noticeably more than the sum of ten single ones —
this by itself is a finding about how the mechanism works.

If, contrary to the expectation, ten steps catch up with the lessons, the conclusion of the experiment 94 will have to be softened:
then the matter was only in the number of applications, and not in the settings.

## Limits declared in advance

One run per arm. The comparison is equal by **the number of applications**, but is still not equal by
computational cost: a preference step computes the reference model too. The speed of training
of the two means still differs three hundred times, and this experiment does not even it out —
it cannot be evened out without editing the product code, see above. The affected row is one, `Abs`;
experiment 87 showed that the numbers depend on the row. The advantage is measured, and not the general quality of the model.
The model, the lessons and the speed of training are inherited from experiments 57, 69, 73 and 88. A transfer to the product
is decided by Luba.

