# COLLISION-BAD-LESSON-POSITION-01 — does it matter when the single bad lesson appeared in the stream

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG16/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 90. It **does not change** the cards of the experiments 57–59, 67–89 and
does not relaunch them.

## Where the question came from

The experiment 89 measured the limit case: one spoiled lesson per hundred. The damage came out small —
14 % of what fifty lessons give, — and ninety-nine right lessons returned
the affected row to 87 % of the baseline.

But in the boundaries of that report a caveat is recorded without which the conclusion is incomplete:

> The spoiled lesson stood **first** — the most favourable case for repair. At a bad
> lesson at the end of the stream the result will almost certainly be worse; the experiment did not check this.

Without this check the conclusion "one bad document is almost harmless" has nothing to rest on: it
is measured only for a document after which ninety-nine corrections passed.

The question is direct and practical: **does it matter when a bad document got into the stream?** If
it matters, then the supervision must watch the **freshness** of the contamination, and not only its
quantity, and the rule "count the units of spoiled documents" from the experiment 89 will have to
be supplemented. If it does not matter — the rule remains simple.

## The single factor — the position of the bad lesson

One hundred lessons per arm, exactly **one** of them is spoiled, the other ninety-nine are
right. Everything else is identical.

| Arm | Position of the spoiled lesson | How many corrections after it |
|---|---|---:|
| **A** | **first** | 99 |
| **B** | **last** | **0** |

The arm A is exactly the arm with one bad lesson of the experiment 89 and serves as a built-in check.

## What counts as the result

1. **The advantage of all four rows over all one hundred lessons** in both arms.
2. **The damage from the own baseline** at a bad lesson at the start and at the end.
3. **The ratio of these two damages** — a direct measure of how important the freshness is.
4. **A comparison with the known points**: one lesson at the start gives −0.1079, ten lessons
   scattered give −0.7036, fifty give −0.7716.
5. **Built-in check**: all one hundred lessons of the arm A must coincide with the arm of one bad
   lesson of the experiment 89 byte by byte.

## The prediction declared in advance

I expect that **the position will turn out important, but not decisive**: the damage at a bad lesson at the end
will be **two to four times bigger** than at the start, that is, within −0.2…−0.4, and still
noticeably smaller than from ten scattered lessons.

The basis for "important": after the last lesson there is not a single correction, and the experiment 89 showed
that the corrections remove the bigger part, though not all of it. The basis for "not decisive": by
the hundredth lesson the model saw the right text ninety-nine times in a row and must be
much more confident in it than it was at the first lesson, — one step against such confidence must
shift less.

If the damage at the end turns out comparable with the damage from ten lessons or bigger, the conclusion is harsh:
**freshness is more important than quantity**, and the supervision must be built on the last arrived data.
If the difference turns out small, the rule from the experiment 89 remains simple and one needs to count only
the quantity.

## Limits declared in advance

One run per arm. Two extreme positions are checked, and not a curve; what happens at
a bad lesson in the middle of the stream, the experiment will not say. The spoiled lesson is one — the case when
there are several bad lessons and they stand at the end is not checked. One affected row, `Abs`;
experiment 87 showed that the numbers depend on the row. The advantage is measured right after the last lesson:
in the arm B this means a measurement right after the blow, without any pause, and this is
deliberate — exactly so looks the state of the model by the moment of the rollout. The model, the lessons and
the speed of training are inherited from experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

