# COLLISION-FRAGILITY-01 — does a mended model become more fragile: does it break faster the second time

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDF01/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 67. It **does not change** the cards of the experiments 57, 58, 59 and does not
relaunch them.

## Why it was needed

Three experiments in a row built a clear picture of how outdated documentation spoils training:

| Experiment | What is established |
|---|---|
| 57 | one outdated lesson is enough to demolish three quarters of the correction; two — to flip it over |
| 58 | mixing in corrected lessons intermixed softens the damage 28 times, but does not save the sign |
| 59 | corrected lessons as a block **repair**: the sign returns at the third lesson, but the reserve is restored only by half — +0.463 against the original +0.836 |

From the experiment 59 follows a question that nobody has asked yet and that is more important for the product than
the previous ones. The mending restored the answer fully, but **the reserve — only by half**. So
the model after the mending is in a different state than it was originally. The question is direct:

**does a mended model break faster than an intact one?**

If yes — a repeated mending is not a way out: each cycle of spoiling and repair leaves the model more fragile, and
sooner or later it will have to be rolled back to a saved point. If no — the repair is stable, and
the cycle can be used.

## The single factor — the schedule of the lessons

The number of lessons, the trained start, the correcting preference step, the speed of training, the optimizer
and the seed are identical in both arms. Only what is taught and in which order differs. There are
thirty lessons instead of twenty, in three blocks of ten:

| Arm | Lessons 1–10 | Lessons 11–20 | Lessons 21–30 |
|---|---|---|---|
| **A — reference point** | outdated | outdated | outdated |
| **B — mending and a second spoiling** | outdated | **corrected** | outdated |

The arm A gives the curve of continuous spoiling: how the advantage behaves if nobody intervened.
The arm B gives the curve "broke, mended, broke again".

## How the fragility will be measured

**Two sections of spoiling on one and the same curve of the arm B and on the arm A** are compared:

1. **The first spoiling** — lessons 1–10 (identical in both arms, they serve as a check of the coincidence).
2. **The second spoiling** — lessons 21–30 of the arm B, starting from the mended state.

The fragility is counted as the number of lessons until zero is crossed:

- if the second time zero is crossed **earlier** than the first time — the mended model is more fragile;
- if at the same lesson — the repair is stable;
- if later — the repair even strengthens.

Next to it the depth of the fall by the thirtieth lesson in both arms is compared.

## Assigned paths

| Purpose | Path |
|---|---|
| Host | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDF01` |
| Input | `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDF01/Run.ps1` |
| Result | `CDF01/results-NN` — the entry itself chooses the first free number |

The logic is copied from the node of the experiment 59; the nodes of the experiments 57, 58, 59 and the product code are **only
read**.

## What counts as the result

1. **The curve of the advantage over all thirty lessons** in both arms, with a mark of which text
   each lesson taught.
2. **The coincidence of the first ten lessons** for both arms — a mandatory check: until the eleventh
   lesson the arms teach one and the same and must coincide.
3. **The number of the lesson of the second spoiling at which the advantage crosses zero again**, in comparison with
   the number of the lesson of the first spoiling.
4. **The depth by the thirtieth lesson** in both arms.
5. The number of right characters of the answer and the behaviour of the examination rows — next to it.

A negative outcome is a full-fledged result: if a mended model breaks noticeably
faster, then the cycle "spoiling — repair" is not endless, and this must be known before people
start to rely on it.

## Limits declared in advance

One run per arm. Ten lessons per block are inherited from the experiment 59 so that the curves are
comparable. The retention of one pinned row is measured, and not the general quality of the model. One
cycle of spoiling and repair: what will be after three cycles, this experiment does not answer. The model and the speed
of training are inherited from the experiment 57. A transfer to the product is decided by Luba.

