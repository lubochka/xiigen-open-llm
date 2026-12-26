# COLLISION-UNRELATED-TRAINING-HEALING-01 — does training on other rows heal a damaged row if the row itself cannot be touched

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG26/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 100. It **does not change** the cards of the experiments 57–59, 67–99 and
does not relaunch them.

## Where the question came from

In all experiments of the thread from the 92nd to the 99th the repair after a portion of spoiled lessons **always included
the corrected text of the affected row itself**. The narrow repair gave it all lessons, the wide one
distributed them in a circle to the whole set — but the corrected text of the affected row was in the distribution
always.

In the product the most frequent case is different: **the affected file cannot be rewritten right now**.
The source is unavailable, the owner is unavailable, the correction is not agreed, the document is frozen. And
the training does not stop meanwhile — the stream of other documents goes on.

The thread says nothing about this case. Three outcomes are possible, and they require different actions:

1. **It heals.** Training on the neighbours by itself pulls the damaged row back. Then
   it is enough to continue the ordinary work.
2. **It preserves.** The damage freezes and waits for the repair. Then the queue for the correction need not
   be hurried, but it cannot be forgotten either.
3. **It aggravates.** Training on the neighbours continues to sink the damaged row. Then
   continuing the training before the repair is **more dangerous than stopping it**, and this changes the order
   of actions at the detection of contamination.

## The single factor — who gets the lessons after the portion

The speed of the lessons `3e-3`, as in the whole thread from the 57th to the 97th experiment: at it the damage is big and
the recovery is observable within a reasonable budget. Eighty lessons of correction of the affected row,
a portion of ten spoiled lessons, then **twenty** lessons after the portion.

| Arm | Who gets the twenty lessons after the portion | Lessons in total |
|---|---|---|
| **A** | **only to the affected row** — the corrected text, as in the experiments 92, 93 and 97 | 110 |
| **B** | **only to the three other rows** in a circle; the affected one is not touched even once | 110 |

The arm A is a continuation of the arm "lessons at 3e-3" of the experiment 97 (which is also "narrow recovery" of the experiment
93) by ten more lessons, and its first one hundred lessons serve as a built-in check.

Twenty lessons instead of ten are taken because by the experiment 97 ten narrow lessons are enough only
for a return to +0.5087 from the pit −0.4759; at twenty it is visible whether the repair reaches the former
ceiling, and the arm B gets twice as many possibilities to show healing, if there is any.

## What counts as the result

1. **The advantage of all four rows over all one hundred and ten lessons** in both arms.
2. **The advantage of the affected row at the lessons 100 and 110** in both arms — this is the answer.
3. **The share of the pit won back over twenty lessons**, in each arm. The pit is counted from the level
   before the portion at the lesson 80.
4. **The sign of the movement in the arm B**: up, standing or down. This is the choice between "heals",
   "preserves" and "aggravates".
5. **What happens to the three other rows** in the arm B — they are trained, and their advantage
   must grow; if it grows, and the affected one falls, this is a direct measurement of displacement.
6. **The right characters of the answer of the affected row** at the lessons 80, 90, 100 and 110 in both arms. By
   the experiment 97 at this speed they fall from 22 to 20 of 23 and return at a narrow repair;
   whether they return without it is a separate product question.
7. **Built-in check number one**: the first one hundred lessons of the arm A must coincide with the arm
   "lessons at 3e-3" of the experiment 97 byte by byte.
8. **Built-in check number two**: the first ninety lessons of the arms A and B must coincide
   with each other byte by byte.

## The prediction declared in advance

I expect the outcome **"aggravates"**, but a weak one.

Concretely: in the arm B the advantage of the affected row at the lesson 110 will turn out **lower** than at the lesson 90,
approximately in the band **−0.62…−0.50** against −0.4759 at the bottom, that is, twenty lessons on the neighbours
will sink it by **0.03…0.15** more. There will be no winning back at all: the share of the won-back pit will be
**negative**.

The basis is double. First: the experiments 98 and 99 showed that at the card speed even lessons
with the **corrected** text slightly lowered the advantage of the affected row — so an ordinary lesson by
itself pushes the neighbouring rows down, regardless of meaning. Second: the experiments 77 and 78 measured
the transfer of damage to the neighbourhood — training one row moves close rows, and the sign of this
movement was negative.

In the arm A I expect a strong recovery: from +0.5087 at the lesson 100 to **+0.80…+0.95** at the lesson
110, that is, a return almost to the ceiling +0.9558.

By the characters of the answer I expect 22 of 23 in the arm A and **20 or 21 of 23** in the arm B, that is, that without
a direct repair the answer is not mended.

If the arm B shows **a growth** of the advantage, the prediction is refuted, and the conclusion for the product will be
opposite and much calmer: ordinary work heals the contamination by itself.

## Limits declared in advance

One run per arm. The speed is one, `3e-3`; the experiments 97, 98 and 99 showed that the numbers are bound to the speed,
therefore the values of this experiment cannot be transferred to the working speed — we transfer
only the sign and the mechanism. Twenty lessons after the portion are one horizon, and not a curve; "heals
more slowly than over twenty lessons" this experiment will not be able to tell from "does not heal" and will say
this directly. The three "other" rows are the concrete near, middle and far rows of the set;
their composition is inherited from the experiments 77 and 88. The affected row is one, `Abs`; the experiment 87 showed that
the numbers depend on the row. The advantage and the right characters of the answer are measured, and not the general quality
of the model. The acquisition is common and goes at `3e-3`. The model and the lessons are inherited from experiments 57, 69, 73
and 88. A transfer to the product is decided by Luba.

