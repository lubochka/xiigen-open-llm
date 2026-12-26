# COLLISION-DETECTION-DELAY-COST-01 — the cost of delay: how late one can detect the spoiling and still recover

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG07/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



23 October 2026. A new card of the experiment 81. It **does not change** the cards of the experiments 57–59, 67–80 and
does not relaunch them.

## Where the question came from

The experiments 79 and 80 together proved the main thing: switching off the spoiled source is the only
lever of the thread that gives an order of magnitude (87.7 % of the effect), and it is 22–26 times stronger than any
tuning of the schedule of repair. From this immediately follows a product question to which
there is no answer: **how fast the spoiling must be detected**.

Both past cards switched off the source at one and the same moment — after the fortieth lesson — and
both honestly recorded in the boundaries that the experiment does not give the curve "the later switched off, the worse", but
gives one point of it. This card builds the curve.

There is already a basis to consider the question non-trivial. The experiment 79 showed that the destruction goes
**non-linearly**: over the first forty lessons the set lost 0.143, and over the next sixty — 1.126,
that is, almost eight times faster. If so, then the restoration too must depend on
the moment of detection sharply, and not smoothly.

## Two arms — two new points of the curve

One hundred lessons per arm, an equal number of lessons, the switched-off source is replaced by repair — everything
as in the arm with the silent source of the experiment 79, **only the moment of switching off** differs.

| Arm | The source is silent after the lesson | Lessons of spoiling | Lessons of repair |
|---|---:|---:|---:|
| **A** | **20** | 10 | 90 |
| **B** | **80** | 40 | 60 |

Together with the already measured points a curve of four values is obtained:

| Moment of switching off | Lessons of spoiling | Sum of the set | From where |
|---|---:|---:|---|
| after the 20th | 10 | ? | this arm A |
| after the 40th | 20 | **+1.0464** | experiment 79 |
| after the 80th | 40 | ? | this arm B |
| not switched off | 50 | **−0.2058** | experiment 79 |

## What counts as the result

1. **The advantage of all four rows over all one hundred lessons** in both arms.
2. **The sum of the set at the end of each arm** and its place on the curve of four points.
3. **The form of the curve**: smooth or with a cliff. If between switching off after the 40th and after
   the 80th lies a cliff, the detection has a **shelf life**, and it must be named by a number.
4. **The first built-in check**: the first twenty lessons of the arm A must coincide with
   the first twenty lessons of the arm of five cycles of the experiment 73 byte by byte.
5. **The second built-in check**: the first eighty lessons of arm B must coincide with
   the first eighty lessons of the same arm of the experiment 73 byte by byte. Before the switching off both arms
   are indistinguishable from the original run, and this is directly checked.

## The prediction declared in advance

I expect **a sharply non-linear** curve, and not a smooth one: switching off after the 20th will give a little more
than after the 40th (there is almost no damage there yet, nothing to restore), and switching off after
the 80th will fall through **strongly** — of the order of the middle between +1.05 and −0.21, that is, around +0.3…+0.5.
The basis: the damage by the eightieth lesson in the arm without switching off already amounted to −1.21 of
−1.27, that is, almost all of it.

If the curve turns out smooth, then the damage is reversible almost independently of the moment of detection,
and I overestimated the urgency of detection. This is also a full-fledged result, and then I will downgrade
the formulation "the cost of delay is non-linear" from the report of the experiment 79.

## Limits declared in advance

One run per arm. Four points of the curve are four points, and not a function; between them
the experiment says nothing. Two of them are taken from the experiment 79, that is, the comparison is partly
between experiments; the built-in checks compensate for this, proving the byte-by-byte coincidence of the common
sections. The switched-off source is replaced by repair, therefore the arms with a different moment
of switching off have a different number of lessons of repair; this experiment cannot separate these two contributions at each point
of the curve — for one point the experiment 80 did this. The repair goes only to the place
of the collision. The advantage is measured, and not the general quality of the model. The model, the lessons and the speed
of training are inherited from experiments 57, 69, 73 and 79. A transfer to the product is decided by Luba.

