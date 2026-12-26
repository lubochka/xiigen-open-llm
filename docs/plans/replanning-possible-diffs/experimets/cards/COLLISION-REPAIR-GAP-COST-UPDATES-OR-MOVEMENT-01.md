# COLLISION-REPAIR-GAP-COST-UPDATES-OR-MOVEMENT-01 — is the interval counted by the number of lessons or by the size of the shift of the weights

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG54/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. A new card of the experiment 128. It **does not change** the cards of the experiments 57–59, 67–127 and
does not relaunch them.

## Where the question comes from

The experiment 127 showed two things at once. The first: the interval between the close practice and the breakage
is counted in lessons, and not by their content — replacing the foreign material of the interval with the right
text of the repairing row did not shift the transfer of the repair (+0.063800 against +0.078592 at the threshold
of distinguishability 0.03). The second, unexpected: the window of breakage works as an eraser. The gap between
the arms by the repairing row entered the window equal to 0.618667, at the bottom of the window it was 0.010229, at
the exit 0.043886, at the end 0.040624.

Hence a riddle. If the window erases the visible advantages of all four rows, then **what survives
the window** and carries the influence of the length of the interval to the final result? The length of the interval changes
the final level of the damaged row by 0.14 between the intervals ten and forty — so
a carrier of the influence exists, but it is not the advantage.

The report of the experiment 127 named the first candidate: the geometry of the trainable additions. A check of this
candidate on the already taken readings, done during the preparation of this card, gives the first
positive hit in the whole thread:

| Interval | Length of the input vector | Length of the output vector | Biggest in absolute value | Advantage of `Abs` at the entry into the window | **Final `Sign`** |
|---:|---:|---:|---:|---:|---:|
| 10 | 15,582020 | 7,623340 | 0,289130 | +0,027149 | **+0,171740** |
| 20 | 15,790295 | 7,922636 | 0,298852 | +0,121193 | **+0,128518** |
| 30 | 15,880754 | 8,053736 | 0,309146 | −0,026162 | **+0,078592** |
| 40 | 15,920404 | 8,097074 | 0,316825 | −0,086935 | **+0,028889** |

All three values of the geometry grow strictly monotonically with the length of the interval, and the final level
of the damaged row strictly monotonically falls. The advantage of the repairing row at the entry into the window
is **not** monotonic (+0.027, +0.121, −0.026, −0.087) — that is, by it the outcome
cannot be predicted, but by the length of the vector of additions it can. This is the first measured value
that survives the window and is ordered with the result.

But monotonicity does not separate two explanations, because the number of lessons and the accumulated shift
of the weights in these four arms grew together. The question: **is the interval counted by the number of updates
or by the size of the shift of the weights?**

## The single studied factor — the speed of the lessons of the interval

In both arms everything is the same except the speed of training on the thirty lessons of the interval: the same
seventy lessons of the foreign distant row `Negate` at the start, the same close practice of ten
lessons of the right text of the nearest outside row `Magnitude`, the same text of the thirty
lessons of the interval (the foreign row `Negate`), the same window of breakage of sixty lessons, the same
repair of the repairing row `Abs` of sixty lessons, the same 230 lessons in total.

| Arm | Beginning | Close practice | An interval of 30 lessons | Window | Repair | Total |
|---|---:|---:|---|---:|---:|---:|
| **A, ordinary interval** | 70 lessons of `Negate` at the speed of the thread | 10 lessons `Magnitude` | the foreign row at **the speed of the thread** 3e-3 | 60 | 60 | **230** |
| **B, cheap interval** | the same | the same | the same foreign row at **a hundredth of the speed** 3e-5 | 60 | 60 | **230** |

The number of updates in the interval is the same in the arms — thirty. Only how
far these thirty updates shift the weights differs.

A hundredth of the speed is chosen not arbitrarily: the experiment 119 measured that the accumulated shift over one hundred
such cheap lessons approximately equals the shift from **one** lesson at the full speed. So
thirty cheap lessons give approximately three tenths of one ordinary lesson of movement — that is,
the interval is "almost zero" by movement and exactly thirty lessons long by the number of steps.

The arm A is exactly the long arm of the experiment 126, which is also the arm "tail thirty" of the experiment 125 and
the arm "foreign interval" of the experiment 127, character for character. This is done on purpose: a full built-in
check of the instrument plus a measured reference point.

## The main yardstick is declared in advance

1. **The final level of the damaged row `Sign` after sixty lessons of repair** — the main
   yardstick, the same as in the experiments 126 and 127.
2. **The advantage of the nearest outside row `Magnitude` at the last pre-window lesson** — a direct
   proof of whether the practice was forgotten or not. This yardstick is new and is declared exactly here,
   because it distinguishes "the practice is forgotten" from "the practice is remembered".
3. **The geometry of the trainable additions at the entry into the window** — the length of the input vector, the length of the output
   vector and the biggest absolute value. This is a check of the candidate for the carrier.
4. **The absolute rise of `Sign` over sixty lessons of repair** — the former main yardstick of the experiments
   118–125, kept for comparability with the whole thread.

## An honest record of the former misses

Of the five last main predictions of this thread four are refuted: in the experiment 123
a collapse was expected, a growth came out; in the experiment 124 a smooth decline was expected, a cliff came out; in the experiment 125
a monotonic decline with the arm A above the arm B was expected, the reverse order came out; in the experiment 127
a gain of the own interval of more than 0.05 was expected, the arms turned out indistinguishable. One came true — the experiment 126.
The point estimates below should not be read as knowledge.

## What counts as the result

1. **The full coincidence of the arm A with the long arm of the experiment 126** — the first check, before any
   conclusions: 230 lessons of 14 fields each, 3220 values, zero divergences.
2. **The coincidence of the starts of the arms**: the lessons 1–80 of both arms must coincide bit by bit (1120 values),
   because up to the lesson 81 the schedules and the speeds are identical. The lesson 81 must differ
   by the label: in the arm A this is `pre-far-tail`, in the arm B — `pre-far-tail-slow`.
3. **The composition of both arms by the labels of the lessons**: in the arm A exactly 70 `pre-far`, 10 `pre-near`, 30
   `pre-far-tail`, 15 `stale`, 15 `stale-second`, 15 `corrected-second`, 75 `corrected`, in total
   230; in the arm B the same numbers, but 30 `pre-far-tail-slow` instead of `pre-far-tail`. Not a single
   `filler-far` and not a single `pre-far-slow` in either arm.
4. **The final level of `Sign` in each arm** — the main yardstick; the arm A must have
   +0,078592.
5. **The advantage of `Magnitude` at the last pre-window lesson** in each arm; the arm A must have
   +0.109154, and it is known that at the lesson 80, right after the practice, it equalled +0.428905.
6. **The geometry of the additions at the entry into the window** in each arm; the arm A must have 15.880754 /
   8.053736 / 0.309146, and at the lesson 80 there was 15.269900 / 7.197000 / 0.264331.
7. **The rise of `Sign` over the repair**; the arm A must have +0.150735.
8. **The rest of the pre-window state** of each arm: the advantage of `Abs` and its answer, the advantage of `Sign`,
   the advantage of `Negate`. The known state of the arm A at the lesson 110: `Abs` = −0.026162 at 8 characters
   of 23, `Sign` = −0,190331, `Negate` = +0.592779. The known state at the lesson 80:
   `Abs` = +0.320878 at 10 characters, `Sign` = −0,292504, `Negate` = +0.536901.
9. **The level of `Sign` at the exit from the window**; the arm A must have −0.072143.
10. **The repair of the repairing row `Abs` itself** — the increment and the final level; the arm A must have
    +0.497194 and +0.435866 at 21 characters of 23.

## The main prediction

**The size of the shift decides, and not the number of updates.** A cheap interval almost does not move the weights,
therefore the practice is not forgotten and the transfer returns almost to the value "there is no interval":

- the final level of `Sign` in the arm B: **+0.14…+0.32**, point estimate **+0.22**;
- the arm B is higher than the arm A by more than **0.05**;
- the advantage of `Magnitude` at the last pre-window lesson in the arm B: **+0.35…+0.50** against +0.109154
  in the arm A, that is, close to the value right after the practice;
- the geometry of the additions at the entry into the window in the arm B is close to the values of the lesson 80, and not of the lesson 110:
  the length of the input vector **15.25…15.45**, of the output one **7.15…7.40**, the biggest in absolute value
  **0,258…0,275**.

The basis. Two estimates give close numbers. The first: the line of the experiment 126 `final level =
0.2195 − 0.00478 × length of the interval` at an effective length of three tenths of a lesson gives +0.218.
The second: the monotonic link of the final level with the biggest absolute value of the additions, computed
over the four known arms, at the value of the lesson 80 (0.264331) gives approximately +0.30. The point
estimate +0.22 is taken by the first, more exact line; the band covers both.

## The rival predictions

1. **The number of updates decides, and not their size.** The final level of `Sign` in the arm B
   **+0.05…+0.11**, the difference between the arms is **not more than 0.03 in absolute value** — while the advantage
   of `Magnitude` stayed high. This would mean that the forgetting of the practice is measured by the very
   fact of the subsequent steps of the optimizer, and not by their size: the moments of the optimizer decay by
   the number of steps regardless of the speed of training. The sign of this reading: a high `Magnitude`
   at the entry into the window at a low final `Sign`.
2. **A cheap interval harms.** The final level of `Sign` in the arm B is **below +0.05**: the model
   enters the window with a high advantage of the repairing row (around +0.32 is expected instead of −0.026) and
   loses more in the window. The sign is a pit of `Abs` inside the window deeper than −0.121975.
3. **Not one of the three.** The final level of `Sign` in the arm B is outside the band **−0.05…+0.35**, or
   the arm A did not reproduce the experiment 126 bit by bit. The second case means a breakage of the instrument, and not
   a finding, and then the experiment is redone.

Additional declared expectations that are not the main yardstick: the repair of `Abs` in both
arms will end in the band **+0.3655…+0.5051** at 21 or 22 characters of 23; the exit from the window by
`Sign` in the arm B in the band **−0.12…+0.05**; the advantage of `Negate` at the entry into the window in the arm B
**+0.45…+0.62** — this value almost does not distinguish the arms, because at the lesson 80 it was
+0.536901, and at the lesson 110 it became +0.592779, and it is written only for completeness.

## What this will mean

If the arm B is higher, then the harm of the interval is the accumulated shift of the weights, and not the number of steps.
Then the rule becomes softer and more controllable: the interval can be made harmless by lowering on it
the speed of training, and the scale of the experiments 123–127 is read as a scale of movement, and not of time.

If the arms coincide at a high `Magnitude`, then the harm is done by the very fact of thirty steps
of the optimizer, and not by their size and not by the forgetting of the practice. This is a harder and more unexpected
rule: then "the close practice" is not lost at all, but something else gets spoiled, and the carrier
turns out to be not the length of the vector of additions, but the counter of steps.

If the arm B is lower, then a high state of the repairing row at the entry into the window is harmful by itself, and
this is a separate finding that will have to be checked on its own.

## The limitations declared in advance

1. **There is no zero speed.** A hundredth of the speed is not zero; thirty cheap lessons
   give approximately three tenths of an ordinary lesson of movement by the calibration of the experiment 119. Therefore the "zero
   interval" in this experiment is approximate, and the point estimate takes this into account.
2. **Not only the movement changes.** Together with the speed the whole pre-window state at
   the entry into the window changes as well: the advantages, the answer of the repairing row, the geometry of the additions. This run cannot separate "the practice was not
   forgotten" and "the whole entry into the window is different"; it answers only the question
   whether the interval is counted in steps or in movement.
3. **The state of the optimizer is common.** The cheap lessons go with a separate trainer with another speed,
   but with the same state of the optimizer, as in the experiment 119. The moments continue the same history, and
   this is done on purpose for comparability, but this is an additional link between the arms.
4. **The geometry of the additions is a candidate, and not a proven carrier.** The monotonicity over four points
   shows a link, and not a cause. The link with the biggest absolute value is approximately linear
   with an error of about 0.01, whereas the line by the number of lessons gives an error of 0.0006; so the number
   of lessons so far stays the best predictor.
5. **The row `Magnitude` is not a clean held-out measure**: it is taught directly in the block
   before the window. Here this does not hinder, because it is used exactly as a measure of the preservation
   of the practice.
6. **One run per arm.** A difference of less than about 0.03 in the final level of `Sign` is not
   interpreted.
7. All indicators were taken with a forced feeding of the right prefix; free generation was not
   measured.
8. This is a diagnostic instrument. The product code does not change, the cards of other experiments do not
   change, nothing is accepted into the canonical tree except the node of the experiment and its readings.

