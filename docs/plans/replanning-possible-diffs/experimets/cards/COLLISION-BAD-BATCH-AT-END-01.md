# COLLISION-BAD-BATCH-AT-END-01 — the worst realistic case: a spoiled portion came right before the rollout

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG17/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 91. It **does not change** the cards of the experiments 57–59, 67–90 and
does not relaunch them.

## Where the question came from

The experiment 90 measured one bad lesson at the end of the stream and showed two things: the blow from one
document is almost full (−0.615 from the baseline), and only a subsequent right
further training saves. And it recorded a caveat in the boundaries:

> The spoiled lesson is one. The case when there are **several bad lessons and they stand at the end** was not
> checked, and by the saturation curve of the experiment 89 it must be much worse.

This is exactly **the worst realistic case** that the thread is able to set up: a spoiled
portion of data came last, and right after it the model goes into work. In operation
this is how it happens — the contamination comes as a portion, and not evenly, and it is discovered only
afterwards.

All former measurements were softer: either the contamination went intermixed with corrections, or after
it time remained for further training. Here nothing remains.

## The single factor — how many bad lessons at the end

One hundred lessons per arm, all spoiled ones stand **at the very end**, in a row, nothing after them.

| Arm | Bad lessons at the end | Right ones before them |
|---|---:|---:|
| **A** | **1** | 99 |
| **B** | **10** | 90 |

The arm A is exactly the arm "the bad lesson is the last" of the experiment 90 and serves as a built-in check.

## What to compare it with

All comparisons are already measured by this thread on the same row and the same baseline:

| Location of the contamination | Damage to the affected row |
|---|---:|
| one lesson at the start, 99 corrections after | −0.108 |
| one lesson at the end | −0.175 |
| ten lessons scattered, with corrections between | −0.704 |
| fifty lessons scattered | −0.772 |
| **ten lessons at the end, without corrections after** | **arm B** |

## What counts as the result

1. **The advantage of all four rows over all one hundred lessons** in both arms.
2. **The damage from the own baseline** and the place of the arm B in the table above.
3. **Whether the worst case will exceed everything measured.** If yes — the thread gets an upper
   bound of harm, and this number must be known.
4. **The size of the blow over ten lessons** in comparison with the blow over one (−0.305 from the same
   level, measured by the experiment 90): whether the harm adds up or saturates here too.
5. **Built-in check**: all one hundred lessons of the arm A must coincide with the arm "the bad lesson
   is the last" of the experiment 90 byte by byte.

## The prediction declared in advance

I expect **the worst result of the whole thread**: the damage to the affected row **worse than −0.9**, that is, the final
advantage goes into minus, around −0.1…−0.3. The basis: the row enters the blow with a reserve of +0.9656,
one lesson removes 0.305 from this level, and by the saturation curve of the experiment 89 ten lessons give
about 6.5 times more than one — this is more than enough to cross over zero.

If the damage turns out noticeably smaller than −0.9, then the armour of the trained row works stronger
than follows from the experiment 90, and the saturation comes earlier. This is also useful: then the upper
bound of harm is lower than it seems.

## Limits declared in advance

One run per arm. Two sizes of the portion are checked, and not a curve. The portion stands close up at
the end; the case "a portion at the end, but then a little further training" is not checked, although it
is practically important and suggests itself as the next one. The advantage is measured right after the last
lesson, without a pause — exactly so looks the state by the moment of the rollout. One affected row,
`Abs`; experiment 87 showed that the numbers depend on the row. The advantage is measured, and not the general quality
of the model. The model, the lessons and the speed of training are inherited from experiments 57, 69, 73 and 88. A transfer to
the product is decided by Luba.

