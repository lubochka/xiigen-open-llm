# COLLISION-PREVENTION-01 — does a preference step after each repair prevent the fading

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDP01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 72. It **does not change** the cards of the experiments 57, 58, 59,
67–71 and does not relaunch them.

## Why it was needed

The experiment 71 explained the fading: the surprisal of the right text does not change, and that **of the erroneous one
collapses** — a model that is alternately taught two almost identical texts learns
that both are admissible. The experiment 70 showed that curing this with preference steps **after** the
model went deaf is useless: a rise of only 0.0020 per step.

But from the explanation follows exactly one incredible check that has not existed yet. A preference
step **pushes down the erroneous text in a targeted way** — exactly the side that
collapses. So it must be applied **not after, but during**: one step after
each repair, while the model is still responsive.

The experiment 70 answered the question "can it be cured". This one answers another: **is it possible not to let it
get ill.**

## The single factor — when the preference steps are applied

One hundred lessons, five cycles "spoiling — repair", as in the experiment 69. Everything — the start, the lessons, the speed
of training, the optimizer, the seed — coincides. One thing differs:

| Arm | One hundred lessons in five cycles | Preference steps |
|---|---|---|
| **A — as it was** | yes | not a single one during the cycles |
| **B — prevention** | yes | **one after each repair**, five in total |

The budget of preference steps of the arm B is five, by the number of cycles. This is **fewer** than the ten
steps with which the experiment 70 unsuccessfully cured an already deaf model. If five in time are enough where
ten late were not enough, the difference will be not in the quantity, but in the moment.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDP01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDP01/Run.ps1` |
| Result | `CDP01/results-NN` — the entry itself chooses the first free number |

The logic is copied from the node of the experiment 71 together with its diagnostics: both surprisals and the lengths
of the vectors of parameters are written here too. The nodes of the former experiments and the product code are **only
read**.

## What counts as the result

1. **The peak after each of the five repairs** in both arms. In the arm without prevention they
   are known: 0.463, 0.576, 0.204, 0.119, 0.064. The question is whether prevention will hold them from
   falling.
2. **The surprisal of the erroneous text** by cycles. Exactly its collapse the experiment 71 named
   the mechanism of the fading; prevention must slow it down, otherwise it does not work for the
   reason for which it was conceived.
3. **Built-in check**: the first ten lessons of both arms and the first block of spoiling must
   coincide — until the first preference step the arms go identically.
4. **The number of right characters of the answer** in both arms: prevention must not spoil the answer.

A negative outcome is a full-fledged result: if five steps made in time change no
more than ten late ones, then the moment is not important, and the matter is only the weakness of the
instrument itself.

## Limits declared in advance

One run per arm. Five preference steps are a budget assigned by the number of cycles, and not
tuned. The experiment compares the **moment** of application, and does not look for the optimal quantity.
The retention of one pinned row is measured, and not the general quality of the model. The model, the lessons and
the speed of training are inherited from experiments 57 and 69. A transfer to the product is decided by Luba.

