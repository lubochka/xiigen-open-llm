# COLLISION-CYCLES-01 — does the cycle "spoiling — repair" withstand three repetitions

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDC01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 68. It **does not change** the cards of the experiments 57, 58, 59, 67 and
does not relaunch them.

## Why it was needed

The experiment 67 answered the question of fragility and answered unexpectedly: after one cycle "broke —
repaired" the model became **more stable**, and not more fragile. Zero was crossed at the third lesson instead of
the second, the first outdated lesson ate 51 % of the reserve instead of 74 %, and the depth of the fall was
15 % smaller.

And the experiment 67 itself honestly recorded what it does not say: **what will be after three cycles.** This
question is exactly what is closed here, because the practical conclusion depends on it. If the stability
grows with each cycle — the scheme "periodic spoiling and repair" itself is safe. If it grows
once and then is exhausted — one must know at which cycle.

## The single factor — the number of cycles

Sixty lessons in six blocks of ten. Everything else — the trained start, the correcting preference
step, the speed of training, the optimizer, the seed — coincides with the experiments 59 and 67.

| Arm | 1–10 | 11–20 | 21–30 | 31–40 | 41–50 | 51–60 |
|---|---|---|---|---|---|---|
| **A — reference point** | spoiling | spoiling | spoiling | spoiling | spoiling | spoiling |
| **B — three cycles** | spoiling | **repair** | spoiling | **repair** | spoiling | **repair** |

The arm A gives the curve of continuous spoiling over all sixty lessons. The arm B goes through three full
cycles "broke — repaired".

## What will be measured

For each of the three cycles one and the same three quantities are counted, already used in
the experiment 67:

1. **At which lesson of the block of spoiling the advantage crosses zero.** In the first cycle this was at the second
   lesson, in the second — at the third.
2. **What share of the reserve the first outdated lesson of a block eats.** It was 73.6 %, then 51.1 %.
3. **To what value the repair restores.** After the first repair it was +0.463086.

Three values of each quantity will show whether the stability grows, holds or is exhausted.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDC01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDC01/Run.ps1` |
| Result | `CDC01/results-NN` — the entry itself chooses the first free number |

The logic is copied from the node of the experiment 67; the nodes of the experiments 57, 58, 59, 67 and the product code are **only
read**.

## What counts as the result

1. **The curve of the advantage over all sixty lessons** in both arms with a mark of which text
   each lesson taught.
2. **The coincidence of the first ten lessons** for both arms and the coincidence of the first thirty lessons
   of the arm B with the experiment 67 — two built-in checks of the run.
3. **Three numbers for each of the three quantities** and a direct conclusion: whether the stability grows, holds or
   falls.
4. **Up to what level the third repair reaches** in comparison with the first.
5. The number of right characters of the answer and the examination rows — next to it.

A negative outcome is a full-fledged and important result: if at the third cycle the repair stops
pulling the advantage into plus, then the scheme has a limit, and it must be named by a number.

## Limits declared in advance

One run per arm. Ten lessons per block are inherited from the experiments 59 and 67 so that the curves are
comparable. Three cycles are three points, and not a law: what will be at the tenth cycle, the experiment does not answer.
The retention of one pinned row is measured, and not the general quality of the model. The model and the speed
of training are inherited from the experiment 57. A transfer to the product is decided by Luba.

