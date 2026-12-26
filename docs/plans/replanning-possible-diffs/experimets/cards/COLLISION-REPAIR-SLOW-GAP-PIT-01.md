# COLLISION-REPAIR-SLOW-GAP-PIT-01 — the pit at a medium length of a slow interval: an outlier of one run or the real shape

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG57/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The diagnostic thread about the collision of corrections, experiment 131. Node `CDG57`.
The card is written **before** the run and does not change after the run.

## Where the question comes from

The experiment 130 fixed the speed of the interval at a tenth of the speed of the thread and changed only its
length. It came out non-monotonic:

| Length of the interval | Rate of the thread | One tenth | Price of the slowdown |
|---:|---:|---:|---:|
| 10 | +0,171740 | **+0,066571** | −0,105169 |
| 20 | +0,128518 | **−0,161950** | **−0,290468** |
| 30 | +0,078592 | −0,019958 | −0,098550 |

At the full speed the dependence on the length decays monotonically. At a tenth the middle
falls through: the length 20 is worse than both the length 10 and the length 30, and so much that this is the worst
result of the thread over eighteen arms, and the repair there lowered the damaged row instead of
raising it.

Exactly one point makes the picture non-monotonic. At one run per arm this may be both
the real shape and an outlier. The card of the experiment 130 declared in advance that a difference of less than 0.03 is not
interpreted; here the difference from the neighbours is big (0.2285 and 0.1420), but it is carried by **one**
point, and until a repeated check this is a finding, and not a law.

## The single studied factor — the length of the interval inside the dip

Both arms get the same tenth of the speed (3e-4) on the lessons of the interval. Only
the length of the interval differs: **15 lessons against 25**. These are two points on both sides of the suspicious
length 20.

| Arm | Length of the interval | Head of foreign lessons | Practice | Between which measured points it stands |
|---|---:|---:|---:|---|
| A | 15 | 85 | 10 | between 10 (+0.066571) and 20 (−0.161950) |
| B | 25 | 75 | 10 | between 20 (−0.161950) and 30 (−0.019958) |

The exact values of the knobs of the instrument: the length of the arm 230, the start of the window 110, the window 60, the repair 60,
the speed of the lessons 3e-3, the number of foreign pre-window lessons 100, the length of the tail of the interval 15 in the arm A
and 25 in the arm B, the interval is foreign, the slow speed is applied only to the lessons
of the interval, the speed of the interval 3e-4.

## The main yardstick is declared in advance

1. **The final level of the damaged row `Sign` after sixty lessons of repair** — the main
   yardstick, the same as in the experiments 126–130.
2. **The geometry of the trainable additions at the entry into the window** — the length of the input vector, the length of the output
   vector and the biggest absolute value.
3. **The advantage of the nearest outside row `Magnitude` at the last pre-window lesson** — a measure
   of the preservation of the close practice.
4. **The rise of `Sign` over sixty lessons of repair** — a separate yardstick, because exactly it
   became negative in two arms of the thread and shows whether the repair harms.
5. **The sum of the advantages of the three unrepaired rows** at the last lesson of the practice, at the entry into the window, at
   the exit from the window and at the end, plus **the depth of the pit of the repairing row `Abs` inside the window**. The depth
   of the pit is added here because in the experiment 130 it was three times bigger in the worst arm
   (−0.236109 against −0.082568) and turned out to be the only value ordered together with
   the outcome inside the slow family.

## An honest record of the former misses

Of the eight last main predictions of the thread six are refuted, two came true in full.
Refuted: experiment 123 (a collapse was expected, a growth came out), 124 (a smooth decline was expected, a
cliff came out), 125 (the reverse order of the arms was expected), 127 (a gain of the own interval was expected),
128 (a gain of the cheap interval was expected, the worst result of the thread came out), 130 (five parts of
six came true, but the second part missed by 0.11 and refuted the model of a constant price
of the slowdown). Came true in full: experiment 126 and experiment 129.

Written separately: the card of the experiment 129 was refuted in the part of the wide frame, and the card
of the experiment 130 — in the part of the model of adding two axes. Both errors were in **the model**, and not in
the measurement: the declared bands of the geometry and of the increments in the experiment 130 came true all of them,
only the predicted outcome missed. Therefore below the bands of the geometry are narrow, and the bands of the outcome
are wide and honestly separated into two scenarios.

## What counts as the result

1. **Three built-in checks of the instrument**:
   - the lessons 1–80 of the arm A must coincide bit by bit with the lessons 1–80 of the arm "interval 20" of the experiment
     130 (1120 values): in both the first 80 lessons are the foreign distant row at the speed of the thread;
   - the lessons 1–75 of the arm B must coincide bit by bit with the lessons 1–75 of the same arm of the experiment 130
     (1050 values);
   - the lessons 1–75 of both new arms must coincide bit by bit with each other (1050 values).
2. **The composition of the arms by the labels of the lessons**: the arm A — exactly 85 `pre-far`, 10 `pre-near`, 15
   `pre-far-tail-slow`, 15 `stale`, 15 `stale-second`, 15 `corrected-second`, 75 `corrected`,
   in total 230. The arm B — 75 `pre-far`, 10 `pre-near`, 25 `pre-far-tail-slow` and the same
   marks of the window and the repair, 230 in all. Not one `filler-far`, `pre-far-tail` or `pre-gap-own`.
3. **The geometry of the additions at the entry into the window** in each arm.
4. **The final level of `Sign`** in each arm — the main yardstick.
5. **The advantage of `Magnitude`** at the last pre-window lesson and at the entry into the window.
6. **The rise of `Sign` over the repair** in each arm: positive or negative.
7. **The depth of the pit of `Abs` inside the window** and the increment of `Abs` after the window.
8. **The sum of the three unrepaired rows** at four points.

The known reference values. The family "a tenth", already measured: the length 10 — the end
of the practice at the lesson 100 output 7.232732, entry into the window 7.256765, increment +0.024033, `Magnitude`
+0.477913, the final `Sign` +0.066571, the rise over the repair +0.087558, the pit of `Abs` −0.082568; the length
20 — the end of the practice at the lesson 90 output 7.217795, entry 7.252578, increment +0.034784,
`Magnitude` +0.406555, the final `Sign` −0.161950, the rise over the repair −0.054871, the pit of `Abs`
−0.236109; the length 30 — the end of the practice at the lesson 80 output 7.197016, entry 7.239527, increment
+0.042512, `Magnitude` +0.372149, the final `Sign` −0.019958, the rise +0.087198, the pit of `Abs`
−0,170076.

## The main prediction

**The pit is real: the middle of the range of lengths at a slowdown is really worse than the edges, and both new
points will lie below the line connecting the lengths 10 and 30.** The line between the measured ends gives
+0.044939 for the length 15 and +0.001674 for the length 25. The prediction is that both new
points will turn out noticeably below these values, that is, the dip has a width, and is not one
point.

Six parts:

1. the final level of `Sign` in the arm A (interval 15): **−0.16…+0.02**, point estimate
   **−0,06**;
2. the final level of `Sign` in the arm B (interval 25): **−0.20…−0.02**, point estimate
   **−0,10**;
3. both points are below the line between the lengths 10 and 30 by more than 0.03: the arm A below +0.044939,
   the arm B below +0.001674;
4. both points are not lower than the worst measured one (−0.161950) by more than 0.05, that is, the bottom of the pit
   stays near the length 20, and does not move further;
5. the increment of the length of the output vector of additions over the interval: the arm A **+0.022…+0.040**, the arm B
   **+0.030…+0.050**; the length of the output vector at the entry into the window: the arm A **7.23…7.29**, the arm B
   **7.22…7.28**; the difference between the arms **less than 0.04**;
6. the advantage of `Magnitude` at the entry into the window: the arm A **+0.41…+0.48**, the arm B **+0.36…+0.43**, and
   the arm A higher than the arm B.

The basis for the bands of the geometry. The measured increments at a tenth are +0.024033, +0.034784,
+0.042512 for the lengths 10, 20, 30; the growth is sublinear. Interpolation gives +0.029 for the length 15 and
+0.039 for the length 25. The bands are approximately twice wider than the interpolation. The end of the practice for all
known heads lies in a narrow band 7.197016…7.232732, therefore the entry into the window predictably
lies around 7.25.

The basis for the bands of `Magnitude`. The measured values at the entry are +0.477913, +0.406555,
+0.372149; interpolation gives +0.442 and +0.389.

**An additional structural prediction.** Both new arms will again come to the entry into the window with
a length of the output vector within 0.04 of the already known 7.256765, 7.252578 and 7.239527. If
their outcomes at the same time diverge by more than 0.03, then the number of states of almost one size
of additions with different outcomes will grow from four to six, and the axis "size of the additions" will be
finally closed.

**An additional prediction about the harm of the repair.** The rise of `Sign` over sixty lessons of repair
will be negative in at least one of the two new arms, and this arm will be the one that has
a deeper pit of `Abs` inside the window.

## The rival predictions

1. **The pit at the length 20 is an outlier of one run.** Then both new points will lie on the line between
   the lengths 10 and 30: the arm A in **+0.02…+0.07**, the arm B in **−0.03…+0.03**, and each
   differs from the value of the line (+0.044939 and +0.001674) by less than 0.03. In this case
   the non-monotonicity of the experiment 130 is recognized as noise, and the dependence on the length at a slowdown — as
   monotonic as at the full speed.
2. **The bottom is deeper and shifted.** Any of the new arms is below −0.211950, that is, below the worst
   measured point by more than 0.05. Then the real bottom lies not at the length 20, and the next
   run must look for it between the new points.
3. **A cliff, and not a pit.** The arm A is high (above +0.02) and the arm B is low (below −0.10), that is,
   the dip starts sharply between the lengths 15 and 20 and further does not recover. Then
   the recovery at the length 30 (−0.019958) would itself be an outlier.
4. **Not one of those listed, or the instrument is broken.** Any of the three built-in checks gives
   a divergence, or the final level goes beyond −0.35…+0.25.

## What this will mean

If the main prediction comes true — a slow interval has a real pit by length, and
"make the interval shorter" stops being a safe rule: shortening from 30 to 20
worsens the result, and further shortening to 10 improves it again. This must be taken into account
everywhere where cheap foreign lessons stand between the practice and the correction.

If the rival 1 comes true — the non-monotonicity was the noise of one run, and the honest conclusion of the experiment
130 about "an interaction of the axes" will have to be weakened to "the price of the slowdown is not constant, but
the dependence on the length is monotonic". Then it will also have to be admitted that single runs of this thread
give a spread of the order of 0.2 by the final level, and the whole threshold of distinguishability 0.03 must be
revised. This would be the most important result of the run, even if an unpleasant one.

If the rival 2 or 3 comes true — the shape of the dependence is more complex than two points of inflection, and the next
step of the thread is a dense grid by length at one speed, and not new separate points.

## The limitations declared in advance

1. **The built-in checks are partial.** What must coincide is the lessons 1–80 of the arm A and 1–75 of the arm B, out of
   230. The other lessons of each arm are new, and an error of the schedule in them is not
   caught by these checks.
2. **There is no repeated run of the same arms.** This experiment checks the pit with new lengths, and not
   by a repetition of the length 20. If both new points lie low, this will confirm the width of the pit, but
   will **not** prove that the single measurement −0.161950 is reproducible. A direct check
   of reproducibility is a separate future run of the same length 20.
3. **The bands of the outcome are wide on purpose.** The model of the shape is unknown; a narrow band here would be
   a false precision. The bands of the geometry are narrow, because the geometry in the experiment 130 was predicted
   exactly.
4. **The gain is counted from different lessons.** With the length 15 the practice ends at lesson 95, with the length
   25 at lesson 85. The comparison of the increments between the lengths is approximate.
5. **Not only the length changes.** Together with it the whole entry into the window changes: the advantages of the three
   unrepaired rows, the geometry and the state of the optimizer.
6. **The state of the optimizer is common to the two trainers**, as in experiments 119, 128, 129 and 130.
   The guess about the clogging of the moments of the optimizer with a foreign direction is again **not**
   checked by this run.
7. **The row `Magnitude` is not a clean held-out measure**: it is taught directly in the block
   before the window.
8. **One run per arm.** A difference of less than about 0.03 in the final level is not
   interpreted.
9. All indicators are taken with a forced feeding of the right prefix; free
   generation is not measured.
10. This is a diagnostic instrument. The product code does not change, the cards of other experiments do not
    change.

