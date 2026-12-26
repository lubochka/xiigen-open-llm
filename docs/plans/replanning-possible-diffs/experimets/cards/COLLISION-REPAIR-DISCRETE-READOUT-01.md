# COLLISION-REPAIR-DISCRETE-READOUT-01 — the share of correct tokens instead of the advantage as the measured value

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG65/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



26 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the question that was named by
[the experiment 140](../../../../experiments-v2/RP01-MICRO/CDG64/results-01/report.md) itself.

## What is known and what remained unclear

The experiments 139 and 140 together closed both ways of averaging and named the cause:

- **one stopping point** gives a spread of 0.249 and 0.555 at a distinguished value of **0.0216**;
- **averaging over time** (a window of one hundred and twenty lessons) leaves 0.104;
- **averaging over five pairs** leaves 0.137 and 0.318; by the square-root law it would take
  200–1080 pairs, and the series by the number of pairs is non-monotonic;
- the cause is established: the pairs wander **independently** of each other (the median of the link of the increments
  0.116 and 0.079), that is, the wandering is a property of each separate pair, and not of the state of the model;
- the experiment 140 proved with a built-in check that **the measurement does not disturb training**: eight
  additional readings per lesson did not change a single bit of 5740 reconciled values per arm.

The conclusion of the experiment 140: what must be changed is not the way of averaging, but **the measured value itself**. The advantage
of the logarithms of probabilities is a continuous difference sensitive to each shift of the weights.

It is unknown whether a **discrete** value behaves more stably. There is an indirect argument: on
the trained row the share of correct tokens holds at 22 of 23 in all runs of the thread, while the advantage
wanders by 0.5. But on **held-out** pairs it was not recorded even once.

## The single studied factor

**The measured value: the share of correct tokens instead of the advantage of the logarithms of probabilities.**

For each of the five pairs of the sign rule it is recorded how many tokens of the right answer the model
guesses at a forced feeding of the right prefix, and the total number of such tokens. These two
numbers **are already computed** inside the same pass by which the advantage is now computed, therefore
**no additional measurement passes are added at all**.

Everything else repeats the experiment 140 character for character: the same two grain sizes of the block (five and twenty), the
same stretch of 240 lessons, the same arms of 410 lessons, the same five pairs. The new record is only
a reading of what is already computed.

## The built-in checks declared in advance

1. **The lessons 1–410 of the arm "by five"** must coincide bit by bit with the arm of the same name of the experiment 140 by
   all fourteen former values **and** by all five readings of the advantage: **7790
   reconciled values** (410 lessons × 19 values). This is the biggest check of the thread.
2. **Lessons 1–410 of the arm "by twenty"** — the same: **7790 values**.
3. **The number of measurement passes must stay the former one — 14 814**, because the new record
   does not add a single pass. A divergence means that the harness is assembled wrongly.
4. **The composition of the stretch** is the former one: 240 lessons of the stretch each, 120 repair lessons and 120 lessons of other rows each, blocks of
   five and of twenty, the end of the stretch is a repair one, in total 410 lessons; at each lesson five
   readings of the advantage and five shares of correct tokens.

The check 3 is unusual for the thread and important: it distinguishes "added a reading of what is already computed" from
"added a new measurement".

## The yardsticks declared in advance

1. **The spread of the share of correct tokens** of each of the five pairs over the stopping points 290…410, in each
   arm, in shares of the total number of tokens.
2. **The spread of the advantage** of the same pairs at the same points — it is known from the experiment 140 and serves as a measure
   of comparison.
3. **The ratio of the first to the second** for the median pair in each arm.
4. **The number of different values** of the share of correct tokens for each pair: a check that the value did not degenerate into
   a constant.
5. **The consistency of the verdict:** at what share of the stopping points 290…410 one and the same arm
   turns out higher by the mean of the five shares of correct tokens.
6. **The same consistency by the advantage** — for comparison.
7. **The full expense** in three separate numbers plus the measurement passes and the time.

## The main prediction

**A discrete value is noticeably more stable than the advantage, at the same time does not degenerate into a constant, and
gives a consistent verdict about which arm is higher.**

The checked parts:

1. **Stability:** the spread of the share of correct tokens of the median pair is **less than one
   fifth** of the spread of the advantage of the same pair, in both arms.
2. **Not constant:** no fewer than three pairs of five take **at least two different values**
   of the share of correct tokens on the section 290…410, in at least one arm.
3. **A consistent verdict:** by the mean of the five shares of correct tokens one and the same arm
   turns out higher **at more than ninety percent** of the stopping points.

The basis. The share of correct tokens changes only when at some position the
winner among all possible tokens changes, and the advantage changes from any shift of the weights. This is
a difference in the nature of the values, and not an assumption about the data. An indirect confirmation: on the trained
row the share of correct tokens holds constant in all runs of the thread.

A warning about the strength of the basis: the same nature also creates the main risk — the value may
turn out **too** coarse and stand on one value, then the first part will come true, and the second
will not, and the yardstick will be stable, but blind. The third part is the strongest claim: it requires
not only stability, but also the ability to distinguish the arms. The score of the thread by the main predictions is
**three hits of ten**.

## The rival predictions

1. **The value degenerated into a constant.** Not a single pair takes more than one value.
   Then the yardstick is stable and blind, and only one way remains — to chase only effects
   bigger than 0.32, as the experiment 140 established.
2. **Discreteness does not help.** The spread of the share of correct tokens is not less than one fifth
   of the spread of the advantage. Then the matter is not the nature of the value, and not one of the three checked ways
   gives a yardstick.
3. **Stable and not constant, but the verdict is not consistent.** The first two parts came true, the third
   did not: the arm that is higher changes at more than ten percent of the stopping points. Then
   the yardstick is fit for the description of one arm, but not for the comparison of two.
4. **The instrument is broken or the harness added passes.** Any built-in check gives a divergence,
   or the number of measurement passes differs from 14 814.

## The honest score of the former predictions of this thread

Experiment 131 — zero of five. Experiments 132, 134, 135, 136 — refuted. Experiment 133 — came true, but
the cause was found by reading the code before the run. Experiment 137 — refuted by the rule of the card. Experiments
138 and 139 — came true fully. Experiment 140 — refuted by the second part of three. Result: **three
hits of ten**.

## What counts as the result

- **The yardstick is found** — the thread gets an instrument and can recount everything that the experiment 139 cancelled
  as unsupported.
- **Stable, but blind** — the way is closed, the rule remains «we distinguish only effects bigger than
  0,32».
- **Discreteness does not help** — the third way in a row is closed, and the thread must revise the
  questions themselves, and not the instrument.
- **Stable and sighted, but the verdict is not consistent** — the yardstick is fit for description, but not for
  comparison; this is also a definite answer.

## The limitations declared in advance

1. **The share of correct tokens is taken at a forced feeding of the right prefix**, like all
   readings of the thread. Free generation is not measured, and the conclusion is not transferred to it.
2. **Five pairs are five pairs**, and all of them are written by the author of the experiment, differing only by names.
3. **One ability is checked** — the sign rule.
4. **The stopping points are 290…410**, two grain sizes, one length of the interval of 23, one training rate.
5. **The consistency of the verdict is checked on two arms**, which differ by the grain size of the block. To
   other pairs of arms the conclusion is not transferred.
6. **Stability by itself does not mean correctness.** If the discrete value turns out
   stable and sighted, it does not follow from this that its verdict is right; this is the next question.
7. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
8. This is a diagnostic instrument. The product code does not change, the cards and results of other
   experiments do not change, the file of the source data does not change.

## The budget of expense declared in advance

The number of measurement passes stays the same — 14 814, — because the new record does not add
a single pass. The arms are the same: 410 lessons each, 820 training updates.

The experiment 140 with exactly the same load took **2 hours 7 minutes 20 seconds**. The band is taken from this
direct measurement with a margin for the spread of the machine: **110–150 minutes**. This way of estimation — to take
a direct measurement of a run with the same load — is the only one that worked in this thread; a recount
by the volume of work let me down four times of six. A sign of malfunction is declared to be an excess
above 300 minutes.

