# COLLISION-REPAIR-SHORT-SLOW-GAP-01 — what decides at a short length of the interval: the number of lessons or their speed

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG56/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The diagnostic thread about the collision of corrections, experiment 130. Node `CDG56`.
The card is written **before** the run and does not change after the run.

## Where the question comes from

The experiment 129 showed: inside one schedule (70 foreign lessons, 10 lessons of practice, 30 lessons
of the interval) the transfer of the repair to the damaged row grows together with the measured movement of the weights
and saturates. The same run refuted the wider frame of its own card: the arm of the experiment
123 without an interval has practically the same length of the output vector of additions (7.243100 against
7.239527), but ends at +0.100326 against −0.019958. The size of the additions does not determine the outcome.

A summary of all sixteen 230-lesson arms of the thread, taken from the raw files before writing this
card, shows a link between the movement of the weights **after the end of the practice** and the final level
of the damaged row:

| Movement of the weights over the interval | Length and speed of the interval | Final level of `Sign` |
|---:|---|---:|
| +0.000000 | no interval, the practice is last | **+0.100326** |
| +0.002699 | 30 lessons, a hundredth of the speed | **−0.082473** |
| +0.042512 | 30 lessons, a tenth | **−0.019958** |
| +0.200218 | 30 lessons, a third | **+0.090184** |
| +0.390608 | 10 lessons, the speed of the thread | **+0.171740** |
| +0.704841 | 20 lessons, the speed of the thread | **+0.128518** |
| +0.856720 | 30 lessons, the speed of the thread | **+0.078592** |
| +0.960750 | 30 lessons with its own text, the speed of the thread | **+0.063800** |

The picture is not monotonic. At zero movement the level is good; at a tiny movement it
falls below zero; then it grows to a peak around +0.39 and decays again. The experiment 129 saw
only the ascending branch, because it did not go beyond the limits of one length.

The two axes — the length of the interval and its speed — intersect at exactly one point: the length 30. The best
length of the thread, 10 lessons (+0.171740), **was not slowed even once**. There the two axes give directly
opposite expectations, and this is the main unmeasured question of the thread.

## The single studied factor — the speed of the interval at short lengths

Both arms get the interval at **a tenth** of the speed of the thread (3e-4 against 3e-3). The text
of the interval, its place (right before the window, after the practice), the length of the pre-window block (110
lessons), the window of breakage (60 lessons), the repair (60 lessons) and everything else coincide with the already
measured full-speed arms of the same lengths.

| Arm | Length of the interval | Head of foreign lessons | Practice | Speed of the interval | Compared with |
|---|---:|---:|---:|---|---|
| A | 10 | 90 | 10 | 3e-4 (a tenth) | experiment 124, the arm "interval 10", +0.171740 |
| B | 20 | 80 | 10 | 3e-4 (a tenth) | experiment 125, the arm "interval 20", +0.128518 |

The exact values of the knobs of the instrument: the length of the arm 230, the start of the window 110, the window 60, the speed of the lessons
3e-3, the number of foreign pre-window lessons 100, the length of the tail of the interval 10 in the arm A and 20 in the arm B,
the interval is foreign (not with its own text), the slow speed is applied only to the lessons
of the interval, the speed of the interval 3e-4.

## The main yardstick is declared in advance

1. **The final level of the damaged row `Sign` after sixty lessons of repair** — the main
   yardstick, the same as in the experiments 126–129.
2. **The geometry of the trainable additions at the entry into the window** — the length of the input vector, the length of the output
   vector and the biggest absolute value.
3. **The advantage of the nearest outside row `Magnitude` at the last pre-window lesson** — a measure
   of the preservation of the close practice.
4. **The sum of the advantages of the three unrepaired rows** (`Magnitude` + `Sign` + `Negate`) at the last
   lesson of the practice, at the entry into the window, at the exit from the window and at the end — a measure of the accompanying
   destruction.
5. **The absolute rise of `Sign` over sixty lessons of repair** — the former main yardstick of the experiments
   118–125, kept for comparability with the whole thread.

## An honest record of the former misses

Of the seven last main predictions of the thread five are refuted, two came true. Refuted:
experiment 123 (a collapse was expected, a growth came out), experiment 124 (a smooth decline was expected, a cliff came out), experiment
125 (the reverse order of the arms was expected), experiment 127 (a gain of the own interval of more than
0.05 was expected, the arms turned out indistinguishable), experiment 128 (a gain of the cheap interval was expected, the
worst result of the thread came out). Came true: experiment 126 and experiment 129 (all six parts).

Written separately: in the experiment 129 the main prediction came true, but **the wider frame of the same
card was refuted** — the table gathered only the arms with an interval, and because of this error
of selection the single-link picture "the size of the additions decides" looked convincing. Therefore the table at
the start of this card is gathered over **all** 230-lesson arms of the thread without selection. The point estimates
below should not be read as knowledge.

## What counts as the result

1. **Three built-in checks of the instrument**:
   - the lessons 1–100 of the arm A must coincide bit by bit with the lessons 1–100 of the arm "interval 10"
     of the experiment 124 (1400 values): in both 90 foreign lessons and 10 lessons of practice at the speed
     of the thread;
   - the lessons 1–90 of the arm B must coincide bit by bit with the lessons 1–90 of the arm "interval 20" of the experiment
     125 (1260 values): in both 80 foreign lessons and 10 lessons of practice at the speed of the thread;
   - the lessons 1–80 of both new arms must coincide bit by bit with each other (1120 values): up to
     the lesson 81 both arms are foreign lessons at the speed of the thread.
2. **The composition of the arms by the labels of the lessons**: in the arm A exactly 90 `pre-far`, 10 `pre-near`, 10
   `pre-far-tail-slow`, 15 `stale`, 15 `stale-second`, 15 `corrected-second`, 75 `corrected`,
   in total 230. In the arm B — 80 `pre-far`, 10 `pre-near`, 20 `pre-far-tail-slow` and the same
   window and repair labels, in total 230. Not a single `filler-far`, `pre-far-tail` or `pre-gap-own`
   in either arm.
3. **The geometry of the additions at the entry into the window** in each arm.
4. **The final level of `Sign`** in each arm — the main yardstick.
5. **The advantage of `Magnitude`** at the last pre-window lesson in each arm.
6. **The rest of the pre-window state**: the advantage of `Abs` and the number of right characters of the answer, the advantage
   of `Sign`, the advantage of `Negate`.
7. **The level of `Sign` at the exit from the window** and **the sum of the three unrepaired rows** at four points.
8. **The repair of the repairing row `Abs` itself** — the increment and the final level.

The known reference values with which the new points are compared. The arm "interval 10" of the experiment
124: the end of the practice at the lesson 100 — the output norm 7.232732, `Magnitude` +0.486659, `Sign`
−0.332107, `Negate` +0.459898; the entry into the window — 7.623340, `Magnitude` +0.396890; the increment over
the interval +0.390608; the final `Sign` +0,171740, `Abs` +0.365503 at 22 characters of 23. The arm
"interval 20" of the experiment 125: the end of the practice at the lesson 90 — 7.217795, `Magnitude` +0.440318,
`Sign` −0,337073, `Negate` +0.504637; the entry into the window — 7.922636, `Magnitude` +0.118460; the increment
+0.704841; the final `Sign` +0,128518, `Abs` +0.468592 at 22 characters. The arm "interval 30 at
a tenth" of the experiment 129: the increment over the interval +0.042512, the entry into the window 7.239527, `Magnitude`
+0.372149, the final `Sign` −0.019958. The arm "without an interval" of the experiment 123: the entry into the window 7.243100,
`Magnitude` +0.528742, the final `Sign` +0.100326.

## The main prediction

**Both axes act: the length of the interval and its speed. At a short length the length decides, but
the slowdown still costs approximately as much as it cost at the length 30.** The experiment 129
measured the price of the slowdown at the length 30: from the full speed to a tenth the level fell from
+0.078592 to −0.019958, that is, by 0.0986. The prediction transfers this price to the lengths 10 and 20
as a constant shift down.

Six parts:

1. the final level of `Sign` in the arm A (interval 10 at a tenth): **0.00…+0.14**,
   point estimate **+0.07**;
2. the final level of `Sign` in the arm B (interval 20 at a tenth): **−0.05…+0.10**,
   point estimate **+0.03**;
3. the arm A is higher than the arm B. The expected difference +0.043 is close to the threshold of distinguishability 0.03, therefore
   it is declared in advance: a difference smaller than 0.03 will be recorded as "indistinguishable", and not as
   a confirmation;
4. both arms are strictly below their full-speed twins: the arm A below +0.171740, the arm B
   below +0.128518;
5. the increment of the length of the output vector of additions over the interval: the arm A **+0.008…+0.070**, the arm B
   **+0.015…+0.120**; the length of the output vector at the entry into the window: the arm A **7.24…7.31**, the arm B
   **7.23…7.34**, and the difference between the arms by this value **less than 0.06**;
6. the advantage of `Magnitude` at the entry into the window: the arm A **+0.43…+0.49**, the arm B **+0.33…+0.45**, and
   the arm A higher than the arm B.

The basis for the bands of the increment. At the length 30 a tenth of the speed gave 0.0496 of
the full-speed increment (+0.042512 against +0.856720). Transferring this share gives +0.019 for
the arm A and +0.035 for the arm B. The bands are three times wider than the transfer, because the share is measured at one
length and may not hold at others.

The basis for the bands of `Magnitude`. At the length 30 a tenth of the speed gave 0.177 of
the full-speed loss of the practice (−0.056756 against −0.319750). The transfer gives a loss of 0.016 for
the arm A (from +0.486659) and 0.057 for the arm B (from +0.440318).

**An additional structural prediction.** Both new arms will come to the entry into the window with a length
of the output vector within 0.08 of the already measured 7.243100 (experiment 123, without an interval) and
7.239527 (experiment 129, interval 30 at a tenth). If at the same time their final levels
diverge from these two by more than 0.03, then the single axis "size of the additions" will be refuted
for the second time, now on an independent pair of points.

## The rival predictions

1. **Only the number of lessons decides, the speed does not matter.** This is the direct line of the experiment 127, which
   found that the content of the interval does not change the outcome. Then the arm A lies in **+0.14…+0.20**,
   the arm B in **+0.10…+0.16**, and each differs from its full-speed twin by less
   than 0.03.
2. **Only the movement of the weights decides.** This is the line of the experiment 129, extended from one length to
   all. Then both arms fall into the dip: **−0.09…+0.02**, they are indistinguishable from each other within
   0.03 and indistinguishable from the arm "interval 30 at a tenth" (−0.019958).
3. **The reverse order.** The arm B is higher than the arm A by more than 0.03: a long slow
   interval is better than a short slow one.
4. **Not one of those listed, or the instrument is broken.** Any of the three built-in checks gives
   a divergence, or the final level goes beyond −0.25…+0.35.

## What this will mean

If the main prediction comes true — the harm of the interval has two independent components: the number
of lessons and the speed, and they add up almost without interaction. Then the tuning of the interval
makes sense by both knobs, and the best point of the thread (a short interval at the full speed)
is explained by both components being small at the same time.

If the rival 1 comes true — the movement of the weights is not the cause at all, and the experiment 129 measured
a side value that inside one schedule simply changed in agreement with something
else. Then "count the lessons" becomes a working rule, and the whole axis of the size of the additions goes into
diagnostics.

If the rival 2 comes true — on the contrary, the length of the interval by itself does not matter, and only
the total movement matters, and then a full-speed short interval is good only because it
falls into the peak by movement. This will unite the eight points of the table into one curve and will make
the next step of the thread a search for the cause of the dip at a tiny movement.

The dip at a tiny movement in any case stays the strangest place of the thread: thirty
almost motionless lessons harm more strongly than thirty fast ones. One plausible cause,
which this run does **not** check: both trainers share the state of the optimizer, therefore
slow foreign lessons may clog the moments of the optimizer with a foreign direction, almost without moving
the weights. This guess is written here as future work, and not as a conclusion.

## The limitations declared in advance

1. **The built-in checks are partial.** What must coincide is the lessons 1–100 of the arm A and 1–90 of the arm B, out of
   230. The other lessons of each arm are new, and an error of the schedule in them is not
   caught by these checks.
2. **The share of the increment is measured at one length.** The value 0.0496 is taken at the interval 30 and
   is transferred to 10 and 20 without proof. The bands are widened threefold exactly for this reason; if
   the actual increment goes beyond the band, this is a miss of the prediction, and not a breakage of the instrument.
3. **The increment is counted from different lessons.** At the length 10 the practice ends at the lesson 100, at
   the length 20 — at the lesson 90, at the length 30 — at the lesson 80. The comparison of increments between different
   the lengths is approximate; the comparison "slow against full-rate at one length" is
   exact.
4. **Not only the movement changes.** Together with the rate the whole entry into the window changes: the advantages
   of all three rows that are not repaired, the geometry and the state of the optimizer. The run measures the form
   of the dependence and not the cause.
5. **The state of the optimizer is common to the two trainers**, as in experiments 119, 128 and 129. This run cannot
   separate the littering of the moments from the movement of the weights.
6. **The row `Magnitude` is not a clean held-out measure**: it is taught directly in the block
   before the window; here it is used as a measure of the preservation of the practice.
7. **One run per arm.** A difference of less than about 0.03 in the final level is not
   interpreted.
8. All indicators are taken with a forced feeding of the right prefix; free
   generation is not measured.
9. This is a diagnostic instrument. The product code does not change, the cards of other experiments do not
   change.

