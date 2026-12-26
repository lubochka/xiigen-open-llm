# COLLISION-LESSON-RATE-01 — are not all conclusions of the thread a consequence of an inflated speed of training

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG23/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 97. It **does not change** the cards of the experiments 57–59, 67–96 and
does not relaunch them.

## Where the question came from

In **all** forty experiments of the thread the lessons go at the speed `3e-3`. This is not the card value, and
the node itself honestly declares the deviation right in the summary of the result:

> the speed of training of the acquiring phase 3e-3 instead of the card 1e-5

The deviation was made deliberately: at the card speed acquisition is unreachable in a reasonable
time. But it creates a caveat that has not been checked even once until now and hangs over the whole
thread: **what of the found is a property of training, and what is a consequence of the speed inflated three hundred
times?**

The experiment 94 showed how important this is. There a preference step at `1e-5` turned out powerless
against the damage inflicted by lessons at `3e-3`, and the gap in the speeds explained almost everything.
If both the damage and the repair in the thread are measured at an atypical speed, then the numbers may not
transfer anywhere.

This experiment answers directly, and, unlike the alignment of the speed of preferences, it
**is feasible without an edit of the product code**: the speed of the lessons is set by a constant in the
node itself.

## The single factor — the speed of training of the lessons

One hundred lessons per arm, the schedule as in the experiments 92 and 93: eighty corrections of the affected
row, a portion of ten spoiled lessons, ten lessons of restoration. The acquisition in
both arms is common and goes at the former speed, therefore **the reference point of the arms is one and the
same**.

| Arm | Speed of the lessons of the arm |
|---|---|
| **A** | **3e-3** — as in all experiments of the thread |
| **B** | **3e-4** — ten times lower |

The arm A is exactly the arm "narrow restoration" of the experiment 93 and serves as a built-in check.

A tenfold lowering is chosen as the biggest at which the effect certainly stays
observable: by the curves of the experiments 89 and 91 it is visible that the damage from ten lessons is big with a large
margin.

## What counts as the result

1. **The advantage of all four rows over all one hundred lessons** in both arms.
2. **The depth of the pit after the portion** at two speeds — this is a direct measure of how much
   the damage measured by the thread depends on the speed.
3. **The winning back over ten lessons of restoration** at two speeds.
4. **Whether the qualitative picture is kept**: whether the row goes into minus, whether it returns, whether
   the extraneous rows move in the same direction.
5. **Built-in check**: all one hundred lessons of the arm A must coincide with the arm "narrow
   restoration" of the experiment 93 byte by byte.

## The prediction declared in advance

I expect that **the qualitative picture will be kept, and the numbers will decrease not ten times, but less**.
Concretely: the pit after the portion will come out not −0.476, but about −0.15…−0.30, that is, the row will
still go into minus; the winning back over ten lessons will be about a half of the pit instead of
the present twice the pit.

The basis: training is non-linear in the speed, and ten lessons at `3e-3` are already far
beyond the point of saturation (experiment 89), and at `3e-4` — closer to the linear section.

If at the lowered speed the row **does not go into minus at all**, this will be the most important
caveat to the whole thread: then the crossing of zero is a property of the inflated speed, and not
of the collision of versions, and all formulations about "the model starts to prefer the error" will have to
be narrowed to this speed. I will do this and mark the reports.

## Limits declared in advance

One run per arm. Two speeds are checked, and not a curve. The acquisition in both arms
goes at the former speed `3e-3`, therefore the experiment answers the question "how the speed influences
spoiling and repair", but not the question "what would be if the whole model trained slower".
One affected row, `Abs`; experiment 87 showed that the numbers depend on the row. The speed of the preference
steps does not change and stays `1e-5` — it cannot be aligned without an edit of the product
code, see the boundaries of the experiment 95. The advantage is measured, and not the general quality of the model. The model and the lessons
are inherited from experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

