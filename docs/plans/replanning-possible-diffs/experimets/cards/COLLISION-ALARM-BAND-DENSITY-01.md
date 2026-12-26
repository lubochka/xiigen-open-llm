# COLLISION-ALARM-BAND-DENSITY-01: one-to-one density; populate the alarm area and check the thresholds where they matter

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG28/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 102. It **does not change** the cards of the experiments 57–59, 67–101 and
does not relaunch them.

## Where the question came from

The experiment 101 itself named its failure and its fix. It had to lead the loss on the right
text through the alarm area 0.82…1.30, where the table of thresholds is almost empty, — and did not:

> The alternation "one spoiled lesson per three correcting ones" turned out to be too soft: three
> repair lessons manage to return the loss almost to the original level, and no accumulation
> happens. [...] To populate the alarm area, a density of spoiled lessons is needed
> between continuous and one quarter — for example one spoiled per one correcting.

This experiment performs exactly this fix and repeats the measurement.

The question remained the former one and it is important: **is it visible by the loss on the right text that the answer
started to spoil?** The experiment 101 found one counterexample and proved that the loss is not sufficient. But it
did not say how often it errs and in which direction, — because it did not collect data in the alarm
area at all. Without this one can neither accept the feature nor reject it as
useless.

The accumulated picture by the density of arrival of ten spoiled lessons:

| Density | Pit | Peak of the loss on the right | Minimum of characters |
|---|---:|---:|---:|
| one in one, in a row (experiments 92, 97, 100, 101) | 1.4316 | 1.197 | 20 |
| **one in two — measured here** | ? | ? | ? |
| one in four (experiment 101) | 0.8875 | 0.760 | 21 |

The middle is missing, and exactly in it lies the alarm area.

## The single factor — the density of arrival of ten spoiled lessons

The speed of the lessons `3e-3`, as in the experiments 97, 100 and 101. Eighty lessons of correction of the affected
row, then **exactly ten spoiled lessons**, then twenty lessons of repair of the affected
row. Each unspoiled lesson in both arms teaches the corrected text of the affected row.

| Arm | How the ten spoiled lessons are laid out | Lessons in total |
|---|---|---|
| **A** | **continuously**, lessons 81–90 | 110 |
| **B** | **every other one**, lessons 81–100: spoiled are 81, 83, 85 … 99 | 120 |

The arm A is exactly the arm "continuous portion" of the experiment 101 and the arm "repair of the affected row"
of the experiment 100 in full; it serves as a built-in check.

## What counts as the result

1. **The loss on the right text, the loss on the wrong one, the advantage and the right characters of the answer
   for each lesson of both arms.**
2. **How many lessons fell into the loss area 0.82…1.30.** This is a direct measure of whether
   the experiment performed its task of collecting data. If there turn out to be zero of them again, the fix did not succeed and this
   must be said directly.
3. **The share of hits of the thresholds, counted ONLY over the lessons where there are fewer than 22 characters.** The general share
   over all lessons is given in the report, but is not considered the main one: the experiment 101 showed that it
   is created by the majority and misleads.
4. **In which direction the feature errs** on these lessons: it promises more characters than there are, or
   fewer. For the product these are different errors: the first misses the spoiling, the second raises a false
   alarm.
5. **The pit and the peak of the loss at the density one in two** — the middle point of the curve of density.
6. **Built-in check number one**: all one hundred and ten lessons of the arm A must coincide with
   the arm "continuous portion" of the experiment 101 byte by byte.
7. **Built-in check number two**: the first eighty lessons of arms A and B must coincide
   with each other byte by byte.

## The prediction declared in advance

**First — the population of the alarm area.** I expect **no fewer than eight** lessons of the arm B with a loss
on the right text in the area 0.82…1.30 and a peak of the loss in the band **0.95…1.10**. The basis:
a gap of one repair lesson instead of three must give an accumulation about twice as fast
as at one in four, where the peak was 0.760, but noticeably below the continuous 1.197.

**Second — the damage.** The pit at the end of the window will be in the band **1.05…1.20**. The basis: an interpolation
between the measured points gives 1.069 at linearity in the inverse step and 1.160 at linearity
in the logarithm of the step; the truth is expected between them.

**Third — the characters of the answer.** I expect that the minimum will go down to **20 of 23**, as at the continuous
portion, but later and briefly.

**Fourth — the rule of thresholds itself.** I expect that on the lessons with fewer than 22 characters the share of hits
will turn out to be **between 40 and 75 percent**, that is, the feature will work better than random, but
noticeably worse than the retrospective table promised. I also expect that **the prevailing error is
promising more characters than there are**, that is, missing the spoiling: exactly such was the only
error of the experiment 101.

If the share of hits turns out to be above 90 percent, the feature is rehabilitated and the case of the lesson 94 was
an edge one. If below 40 percent, the feature is useless and must be thrown out of consideration,
and not fixed by thresholds.

## Limits declared in advance

One run per arm. One speed, `3e-3`; one affected row, `Abs`. The experiments 87 and 97–99
showed the binding of the numbers to the row and to the speed, therefore the thresholds and shares obtained here
relate to this row and this speed. The right characters of the answer are counted at a prompted
continuation, and not at free generation. The share of hits on the lessons with fewer than 22 characters
will be counted over a small number of lessons, and the report must name this number next to the share:
a share over five lessons and a share over fifty are values of different reliability. The arms are of different length
(110 and 120 lessons), the comparisons are made by the marks of the schedule. The acquisition is common and goes at
`3e-3`. The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

