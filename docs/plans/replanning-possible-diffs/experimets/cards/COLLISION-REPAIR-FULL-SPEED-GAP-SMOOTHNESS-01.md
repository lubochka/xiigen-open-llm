# COLLISION-REPAIR-FULL-SPEED-GAP-SMOOTHNESS-01 — is the non-smoothness a property of the slowed interval or a property of the instrument in general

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG58/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the question that
[the experiment 131](../../../../experiments-v2/RP01-MICRO/CDG57/results-01/report.md) named as the nearest one
and formulated itself: "is the non-smoothness a property of the slowed interval or a property of the instrument
in general? The check is obvious: put the intervals 15 and 25 at the **full** speed, where the measured
four points look smooth".

## Why this question is more important than the other open ones

The experiment 131 proved two things. The first: the instrument has no spread between runs — three groups of arms with
an identical schedule from different experiments coincided bit by bit (3220 values each, zero divergences).
The second: at a tenth of the speed the dependence of the transfer of the repair on the length of the interval is **not
smooth** — the neighbouring lengths 15, 20, 25 gave +0.082361, −0.161950 and +0.006636, that is, a spread
of 0.244 between settings that differ by five lessons.

From here follows a conclusion about the method, which the experiment 131 wrote down directly: the thread **built smooth curves from
sparse points**. At the full speed only four lengths are measured, and they look almost perfectly
linear:

| Length of the interval | Final `Sign` | Step from the previous length |
|---:|---:|---:|
| 10 | +0,171740 | — |
| 20 | +0,128518 | −0,043222 |
| 30 | +0,078592 | −0,049926 |
| 40 | +0,028889 | −0,049703 |

The intermediate lengths 15, 25 and 35 at the full speed **were not measured even once**. If there too
jumps of the order of 0.1–0.2 appear, the non-smoothness is general, and every conclusion of the thread about the shape of the dependence
between the measured points will have to be revised. If the full-speed series stays smooth,
the non-smoothness is a property exactly of the small movement of the weights, and this by itself points to the mechanism.

## The single studied factor

**The length of the interval at the full speed of the thread.** Fifteen lessons in one arm against
twenty-five in the other, both at the speed 3e-3 — the same at which all full-speed arms of the thread went.
Everything else repeats the experiment 131 character for character: the same material, the same checkpoint, the same
acquisition, the same pre-window block of 110 lessons, the same window of breakage of 60 lessons, the same repair
of 60 lessons, in total 230 lessons per arm.

The difference from the experiment 131 is exactly one: the interval goes at the full speed, and not at a tenth.

The composition of the arms:

- the arm "fifteen": 85 lessons of the foreign distant row, 10 lessons of the nearest outside row
  Magnitude, 15 foreign lessons of the interval **at the full speed**, window 60, repair 60;
- the arm "twenty-five": 75 foreign lessons, 10 lessons of Magnitude, 25 foreign lessons of the interval
  **at the full speed**, window 60, repair 60.

## The built-in checks declared in advance

These checks must agree; if any one does not agree, the instrument is declared broken, and
the readings of the factor are not read. They are strong, because the speed of the interval cannot influence
the lessons that go **before** the interval.

1. **The arm "fifteen", lessons 1–95** must coincide bit by bit with the arm "fifteen" of the experiment 131
   (1330 reconciled values: 95 lessons × 14 values). These lessons go before the start of the interval,
   therefore its speed does not concern them.
2. **The arm "twenty-five", lessons 1–85** must coincide bit by bit with the arm "twenty-five"
   of the experiment 131 (1190 values).
3. **The lessons 1–75 of both new arms** must coincide bit by bit with each other (1050 values): up to
   the seventy-sixth lesson both arms go identically.
4. **The composition by labels** must coincide with the declared one: in the arm "fifteen" exactly 85 labels
   of the foreign distant block, 10 labels of the close practice, 15 labels of the tail **without the slowdown mark**,
   then the window and repair labels; in the arm "twenty-five" — 75, 10 and 25 respectively. The appearance
   of the slowdown mark means that the factor is set wrongly and the run is invalid.

## The yardsticks declared in advance

1. **The final level of the damaged row Sign** after sixty lessons of repair, separately in
   each arm. This is the main yardstick of the thread.
2. **The deviation from the straight line** between the measured neighbours: for the length 15 — from the line 10→20
   (middle +0.150129), for the length 25 — from the line 20→30 (middle +0.103555).
3. **The monotonicity of the five** 10, 15, 20, 25, 30: whether the decrease is preserved.
4. **The biggest step between neighbouring measured lengths** in the five.
5. **The geometry of the trainable additions at the entry into the window**: the length of the input vector, the length of the output
   vector, the biggest absolute value of an addition — the same yardstick by which the thread checked
   "whether the size of the additions decides".
6. **The advantage of the nearest outside row Magnitude** at the last pre-window lesson and at the entry into
   the window.
7. **The rise over the repair** in each arm: the level of the row Sign at the entry into the repair and at the exit.
8. **The full expense** as three separate numbers: the lessons of acquisition, the lessons of the arms, the steps of preference
   training; plus the measurement passes and the time.

## The main prediction

**The non-smoothness is a property of the slowed interval, and not of the instrument: the full-speed series will stay
smooth.**

The checked parts:

1. The final level of the arm "fifteen" lies in the band **+0.120…+0.180** (the middle of the line
   ±0,03).
2. The final level of the arm "twenty-five" lies in the band **+0.074…+0.134**.
3. The monotonicity of the five is preserved: 10 > 15 > 20 > 25 > 30.
4. No step between neighbouring lengths of the five exceeds **0.06** in absolute value.

The basis. The four measured full-speed points lie almost on a straight line: the steps −0.043222,
−0.049926, −0.049703, that is, the slope holds within 0.007 per ten lessons. Such
stability over three consecutive intervals does not look like a surface with jumps of 0.24. The drop at
a tenth of the speed is more plausibly explained by the fact that at a small movement of the weights the result is decided
not by the accumulated shift, but by a subtle interaction with the window of breakage, and this interaction sharply
depends on the exact number of lessons.

## The rival predictions

1. **The non-smoothness is general.** At least one of the two new points deviates from the line by more than
   0.1. Then the conclusion is heavy: all curves of the thread built from sparse points are not checked, and
   every statement about the shape of the dependence must be revised.
2. **The non-smoothness is general, but weak.** The deviation of one of the points lies between 0.03 and 0.1. Then
   the straight line is an acceptable approximation, but not a proven shape, and the conclusions of the thread about the values remain,
   and the conclusions about the shape require a separate check.
3. **The monotonicity is broken without a big jump.** The order of the five breaks, but all deviations
   are smaller than 0.03. Then the noise of the shape is comparable with the declared threshold of distinguishability, and the threshold itself
   will have to be revised.
4. **The instrument is broken.** Some built-in check does not agree; the readings of the factor are not read, and
   the next step is the mending of the instrument, and not a conclusion about smoothness.

## The honest score of the former predictions of this thread

In the experiment 131 not one of the five declared predictions came true. In the experiment 132 the main
prediction was refuted in full. In the experiment 133 the main prediction came true in all four
parts, but the question there was easy: the cause had already been found by reading the code before the run. Here
the cause is not known in advance, therefore the weight of the prediction is closer to the experiments 131 and 132 than to 133.

## What counts as the result

- **The non-smoothness is local** (the main prediction), if both points fell into the declared bands and
  the monotonicity is preserved. Then the full-speed curves of the thread remain fit as
  an approximation, and the special behaviour of the slowed interval becomes a separate subject.
- **The non-smoothness is general** in any other case. This is an allowed and very useful outcome: it
  makes the thread stop interpolating and explicitly marks all former statements about the shape
  of the dependence as unchecked.

## The limitations declared in advance

1. **Two new points are two points.** Between 10 and 15, between 15 and 20, between 20 and 25 and between 25 and
   30 still nothing is measured. The report consciously will not draw a curve through five points.
2. **One speed is checked.** The conclusion about smoothness relates to the full speed of the thread and is not
   transferred either to a tenth or to intermediate speeds.
3. **Not only the length of the interval changes.** Together with it changes how many foreign lessons stand before
   the close practice, because the total length of the pre-window block is fixed at 110 lessons. This is the same
   limitation as in all arms of the thread starting from the experiment 125.
4. **The state of the optimizer is common to the two trainers**, as in experiments 119, 128, 129, 130 and 131.
   The guess about the clogging of the moments of the optimizer is again not checked here.
5. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before the window.
6. **All readings are taken with a forced feeding of the right prefix**; free
   generation is not measured.
7. **No repeated run of the already measured lengths is made.** The repeatability of the instrument is proven in
   the experiments 131, 132 and 133; here it is checked only by the built-in coincidence of the pre-window lessons.
8. This is a diagnostic instrument. The product code does not change, the cards and results of other experiments
   do not change.

## The budget of expense declared in advance

The order of the experiment 131 is expected: 60 lessons of acquisition, 2 arms of 230 lessons each, one
correcting preference step per arm, of the order of 3700 measurement passes, 30–50 minutes.
An excess of this order by more than twice is declared a sign that the instrument does not do what
is assigned.

