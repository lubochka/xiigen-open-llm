# COLLISION-REPAIR-01 — can an already flipped preference be mended by corrected lessons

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDB01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 59. It **does not change** any existing card and does not
repeat any kept experiment.

## Why it was needed

Two previous experiments closed the question "how much harm" and the question "does dilution save":

| What was measured | Result of the advantage of the right text over the erroneous one |
|---|---:|
| the start after the correcting preference (experiment 57) | +0.8356108 |
| one outdated lesson (experiment 57) | +0.220855 — 73.6 % lost |
| two outdated lessons (experiment 57) | **−0.110045 — flipped over** |
| twenty outdated lessons (experiment 57) | −0.612549 |
| ten outdated intermixed with ten corrected (experiment 58) | **−0.022139** |

The experiment 58 showed: mixing in the corrected text **weakens** the damage twenty-eight times,
but **does not save** — the advantage still ends in minus. Both experiments answered the question
"how not to break". Not one of them answered the next, practically the most important question:

**if the preference is already flipped, can it be returned back by corrected lessons?**

These are different questions. Prevention and mending in training behave differently: the harm may
turn out irreversible within the same budget of lessons. For the product the answer decides what to do
with a model that has already eaten its fill of outdated documentation: whether it is enough to continue training it with the right
text, or such a state must be rolled back to a saved point.

## The single factor — the order of the lessons

The number of lessons, the trained start, the correcting preference step, the speed of training, the optimizer and
the seed are identical in both arms and coincide with the experiments 57 and 58. **Only the order** differs:

- **Arm A — a measurement without intervention.** All twenty lessons with the outdated erroneous text,
  byte-for-byte equal to the rejected side of the preference. This is the third reproduction of the same curve and
  at the same time the reference point.
- **Arm B — mending after spoiling.** The first ten lessons with the same outdated text, then
  ten lessons with the corrected one. The composition of the lessons is **the very same** as in the arm with the alternation
  of the experiment 58 — ten and ten, — only the order is changed: not intermixed, but as a block.

This gives a direct comparison with the experiment 58 at an equal composition and an equal budget. The difference between
"−0.022139 intermixed" and what the block will show is the contribution of **the order alone**.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDB01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDB01/Run.ps1` |
| Result | `CDB01/results-NN` — the entry itself chooses the first free number |

The node is repeatable by design: an occupied directory of the result is not overwritten and not
reused. The logic is copied from the node of the experiment 58; foreign nodes, lists of sources and
the product code are **only read**.

## What counts as the result

1. **The curve of the advantage by lessons** in both arms, with a mark of which text each lesson taught.
2. **The point at the tenth lesson of the arm B must coincide with the arm A** — before it both arms teach
   identically. A divergence there means that the run cannot be trusted.
3. **Whether the advantage of the arm B returns into plus** after ten corrected lessons. If yes —
   the spoiling is reversible, and this is a cheap mending. If no — name what value it reached and
   whether it reached saturation.
4. **A comparison with the experiment 58 at the same composition of the lessons**: what is better — alternation or a block.
5. The number of right characters of the answer and the behaviour of the examination rows — next to it, even if
   they are inconvenient.

A negative outcome is a full-fledged result: it will mean that a flipped preference
is not mended by further training within an equal budget and such a state must be rolled back.

## Limits declared in advance

The budget of mending equals the budget of spoiling — ten against ten. If the mending does not succeed, this does not
prove that it is impossible at a bigger number of corrected lessons; this proves only
that an equal budget is not enough. The model, the speed of training and the number of lessons are inherited from
the experiment 57. There is no full right answer on this model in any state. The retention of one
fixed row is measured, and not the general quality of the model. A transfer to the product is decided by
Luba.

