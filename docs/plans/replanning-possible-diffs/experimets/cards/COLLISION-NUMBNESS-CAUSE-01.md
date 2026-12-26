# COLLISION-NUMBNESS-CAUSE-01 — why the model goes deaf: what exactly changes inside over the cycles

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDN01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 71. It **does not change** the cards of experiments 57, 58, 59, 67,
68, 69, 70 and does not relaunch them.

## Why it was needed

Four experiments in a row described the fading, and not one explained its cause:

| Experiment | What is established |
|---|---|
| 67 | after the repair the model is not more fragile, but more stable |
| 68 | the resistance grows each cycle, but the repair at the third weakens twofold |
| 69 | over five cycles the swing of the preference shrank from ±0.8 to ±0.13; the model goes deaf |
| 70 | this is not cured by preference steps, and to them it is also three times more deaf |

A description accumulated, but there is no explanation. **This experiment looks inside.**

## Three possible explanations that must be distinguished

The advantage is the difference between how probable the right text is and how
probable the erroneous one is. It can shrink for three different reasons, and they have different consequences:

1. **Both texts become equally probable.** The model stops distinguishing them, but is itself
   confident. Then the matter is the convergence of the two estimates.
2. **The model becomes uncertain about everything.** Both probabilities fall, the difference shrinks
   along with them. Then the matter is a general loss of confidence.
3. **The trainable parameters ran into a ceiling.** The adapters stop growing, and training can no longer
   shift anything. Then the matter is the saturation of the weights themselves.

These three causes require different actions, therefore distinguishing them is more important than adding one more
description.

## What is added — only reading, training is not touched

Three records are added to each lesson, not one of which influences training:

1. **The surprisal of the rejected text** next to the already recorded surprisal
   of the right one. The two curves together will show whether the estimates converge or both drift down.
2. **The length of the vector of trainable parameters** of the adapters, separately for the input and the output
   matrix of each adapter, summed over all adapters.
3. **The largest absolute value** among all trainable parameters — a direct sign
   of running into a ceiling.

The schedule of the lessons, the arms, the start, the speed of training and the seed coincide with the experiment 69 **exactly**,
so that the curves are comparable and the built-in check works.

## The single factor

The same as in the experiments 67–69: **the schedule of the lessons**.

| Arm | One hundred lessons |
|---|---|
| **A** | all one hundred with the outdated text |
| **B** | five cycles "spoiling — repair" |

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDN01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDN01/Run.ps1` |
| Result | `CDN01/results-NN` — the entry itself chooses the first free number |

The logic is copied from the node of the experiment 69; the nodes of the former experiments and the product code are **only read**.

## What counts as the result

1. **Two curves of surprisal** — of the right and the rejected text — over all one hundred lessons in
   both arms.
2. **A direct answer as to which of the three causes is confirmed.** If both curves converge while staying
   low — the first. If both drift up — the second. If the parameters reached a plateau
   before the advantage shrank — the third.
3. **The curve of the length of the vector of parameters** and of the largest absolute value by cycles.
4. **Built-in check**: the advantage over all one hundred lessons must coincide with the experiment 69 byte by byte —
   only readings are added, training is not changed. A divergence means that the diagnostics
   influenced the run, and then it cannot be trusted.

A negative outcome is also a result: if not one of the three causes is confirmed cleanly,
one must honestly say that the explanation is not found, and name what exactly does not fit.

## Limits declared in advance

One run per arm. The three named causes do not exhaust all possible ones; the experiment distinguishes
exactly them. The length of the vector of parameters is a rough measure: it does not show which weights exactly
changed. The retention of one pinned row is measured, and not the general quality of the model.
A transfer to the product is decided by Luba.

