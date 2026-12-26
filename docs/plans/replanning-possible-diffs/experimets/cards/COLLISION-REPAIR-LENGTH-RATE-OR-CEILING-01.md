# COLLISION-REPAIR-LENGTH-RATE-OR-CEILING-01 — is the lag of the transfer of the repair closed by a longer repair or does it hit a ceiling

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG60/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the question that was named by
[the experiment 135](../../../../experiments-v2/RP01-MICRO/CDG59/results-01/report.md) itself.

## What is known and what remained unclear

The experiment 135 found the main thing in the whole thread: **the length of the interval almost does not change how broken the row
is — it changes how well a later repair reaches the row.** Two arms
entered the repair in an almost identical state, but ended apart:

| Length of the interval | At the entry into the repair (lesson 170) | After 60 lessons of repair | The rise over the repair |
|---:|---:|---:|---:|
| 23 | −0,065312 | −0,022663 | **+0,042648** |
| 35 | −0,085993 | +0,056130 | **+0,142122** |

The arm "twenty-three" stood at the entry into the repair **better** by 0.021 and ended **worse** by 0.079.
The difference is created entirely by the sixty lessons of repair: the rise differs threefold.

What is main for practice is unclear: is this a difference of **speed** or a difference of **ceiling**. If of speed —
a longer repair will close the lag, and the thread gets a working knob. If of ceiling — a longer
repair will not help, and the past of the interval sets a limit that is not taken by the repair.

## The single studied factor

**The duration of the repair: 180 lessons instead of 60.** Everything else repeats the experiment 135 character for character:
the same material, the same checkpoint, the same acquisition, the same two intervals (35 and 23),
the same pre-window block of 110 lessons, the same window of breakage of 60 lessons, the same full speed of the thread.

The composition of the arms:

- the arm "thirty-five": 65 foreign lessons, 10 lessons of Magnitude, 35 foreign lessons of the interval,
  window 60, **repair 180** — in total 350 lessons;
- the arm "twenty-three": 77 foreign lessons, 10 lessons of Magnitude, 23 lessons of the interval, window 60,
  **repair 180** — in total 350 lessons.

The design gives three measurements for the price of one: the lesson-by-lesson curve records each lesson, therefore
the level after 60, 120 and 180 lessons of repair is read from one run (lessons 230, 290 and 350).

## The built-in checks declared in advance

These are the strongest checks in the whole thread: up to the lesson 170 nothing can differ, because
the duration of the repair does not influence what goes before the repair.

1. **The lessons 1–170 of the arm "thirty-five"** must coincide bit by bit with the arm "thirty-five"
   of the experiment 135: **2380 reconciled values** (170 lessons × 14 values).
2. **The lessons 1–170 of the arm "twenty-three"** must coincide bit by bit with the arm "twenty-three"
   of the experiment 135: **2380 values**.
3. **The lessons 1–65 of both arms** must coincide bit by bit with each other: **910 values**.
4. **The composition by labels:** 65 / 10 / 35 and 77 / 10 / 23 in the pre-window block, 350 lessons per arm,
   180 lessons of repair each; slowdown labels of the interval — **zero**.

## The yardsticks declared in advance

1. **The level of the damaged row Sign after 60, 120 and 180 lessons of repair** in each arm
   (lessons 230, 290, 350).
2. **The difference between the arms** at the same three marks. At the mark 60 it is known in advance and
   must be exactly 0.078793 — this is a consequence of the checks 1 and 2.
3. **The increment by thirds of the repair** in each arm: 170→230, 230→290, 290→350.
4. **Saturation:** the ratio of the increment of the third third to the increment of the first in each arm.
5. **The geometry of the trainable additions** at the end of the repair: the length of the input vector, the length of the output
   vector, the biggest absolute value.
6. **The advantage of the nearest outside row Magnitude** at the end of the repair — a check that a long
   repair does not spoil what was already learned.
7. **The full expense** as three separate numbers: the lessons of acquisition, the lessons of the arms, the steps of preference
   training; plus the measurement passes and the time.

## The main prediction

**This is a difference of speed and of ceiling at once: the lag will shrink, but will not close.**

The checked parts:

1. **Both arms continue to grow:** the level at the lesson 350 is higher than the level at the lesson 230 in both
   arms.
2. **The lag shrinks, but remains:** the difference between the arms at the lesson 350 lies in the band
   **0.020…0.060** against the known 0.078793 at the lesson 230.
3. **The curve saturates, and does not accelerate:** in each arm the increment of the last third of the repair
   (290→350) is **not bigger** than the increment of the first third (170→230).

The basis. The repair is training on one and the same corrected material, and such curves almost
always saturate: the first lessons give more than the last ones. Therefore the third part is expected with confidence.
The first and second parts rest on a weaker consideration: since the rise over the first 60 lessons
differs threefold, and the states at the entry almost coincide, most likely both causes work —
the arm "twenty-three" is both slower and hits a lower limit.

A warning about the strength of the basis: the band 0.020…0.060 in the second part is chosen as "the middle between
full closing and full preservation", and not derived from a mechanism. This is the weakest part
of the prediction. The score of the thread by the main predictions is one hit of five.

## The rival predictions

1. **A difference of ceiling.** The lag at the lesson 350 is not less than 0.070, that is, it practically did not
   change or grew. Then the duration of the repair is not a knob: the past of the interval sets
   a limit that is not taken by the repair, and the thread must look for another knob.
2. **A difference of speed.** The lag at the lesson 350 is less than 0.020. Then the whole difference was in
   time, a longer repair closes the problem, and this is a direct practical conclusion.
3. **A long repair harms.** In some arm the increment of one of the thirds is negative, that is,
   the level falls when the repair continues. Then the repair has its own price, and its duration
   cannot be increased blindly.
4. **The instrument is broken.** Any built-in check gives a divergence, a slowdown label appears,
   the difference at the lesson 230 is not equal to 0.078793, or the level goes beyond −0.40…+0.60.

## The honest score of the former predictions of this thread

Experiment 131 — not one of five came true. Experiment 132 — the main one refuted. Experiment 133 — came true
in all parts, but the cause was found by reading the code before the run. Experiment 134 — refuted in all
four parts. Experiment 135 — refuted in both parts, the third rival came true. Result: **one
hit of five**, and it is on the easiest question.

## What counts as the result

Any of the four outcomes is useful and closes the question "speed or ceiling":

- **speed** — the thread gets a knob: prolong the repair;
- **ceiling** — there is no knob, and the next step looks for it in the composition of the repair, and not in its duration;
- **mixed** — both causes work, and both will have to be taken into account;
- **harmful repair** — the duration has its own price, and this is more important than both.

## The limitations declared in advance

1. **Two lengths of the interval are two lengths.** The conclusion about speed and ceiling relates to the pair 23 and
   35, and not to the whole series.
2. **Three marks by the duration of the repair** (60, 120, 180) are three points; between them the shape is not
   measured, and the report will not draw a curve.
3. **The band 0.020…0.060 in the second part of the main prediction is chosen as a middle**, and not
   derived from a mechanism; this is a declared weakness of the prediction.
4. **One speed of training is checked** — the full one; nothing is transferred to a tenth.
5. **The material of the repair does not change.** Only its duration is checked; the composition of the repair is
   the subject of a separate experiment.
6. **The gain is counted from different lessons of the practice:** with the length 35 the practice ends at lesson 75,
   with the length 23 at lesson 87.
7. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
8. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before the window.
9. All readings are taken with a forced feeding of the right prefix; free generation
   is not measured.
10. This is a diagnostic instrument. The product code does not change, the cards and results of other
    experiments do not change.

## The budget of expense declared in advance

The arms grow from 230 to 350 lessons, that is, the lessons of the arms become 700 instead of 460. The experiment 135
took 59 minutes 37 seconds at 460 lessons of the arms, therefore **80–120 minutes** is expected: 60 lessons
of acquisition, 2 arms of 350 lessons each, one correcting preference step per arm,
of the order of 5600 measurement passes.

The budget is intentionally set wider than in the experiment 135: there a band of 30–50 minutes was declared, but
the run took 59 minutes 37 seconds, and the band turned out to be named wrongly. A sign of malfunction
is declared to be an excess **above 240 minutes**, that is, twice the upper bound.

