# COLLISION-REPAIR-MASSED-VERSUS-SPACED-01 — a spread-out repair transfers better than a dense one at an equal number of lessons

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG61/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the question that was named by
[the experiment 136](../../../../experiments-v2/RP01-MICRO/CDG60/results-01/report.md) itself: the duration
of the repair is checked and rejected as a knob, the next step looks for it in **the composition and order** of the repair.

## What is known and what remained unclear

The thread knows three things about the repair, and all three are obtained in the last two experiments:

1. **The transferability of the repair is what the length of the interval changes**, and not the size of the breakage
   (experiment 135): two arms entered the repair almost identically, but diverged by 0.078793.
2. **More repair does not help** (experiment 136): at 60, 120 and 180 lessons of repair the lag
   grew — +0.078793, +0.130690, +0.164918. There is no knob "teach longer".
3. **The training indicators are blind to this** (experiment 136): at the end both arms gave 22 correct tokens
   of 23 and an error of 0.000076 against 0.000078, while the held-out row differed by 0.165.

It is unknown whether the transfer depends on **the order** of the lessons of repair at their unchanged number. In all
arms of the thread the repair went as one dense block in a row. A classic observation about the learning of people and
models says that spaced repetition transfers better than massed, but in this thread it
was not checked even once.

## The single studied factor

**The order of the lessons of repair at their equal number.** Both arms get exactly **60 lessons of repair**
and exactly **60 foreign filler lessons** after the window of breakage — 120 lessons of the recovery
stretch, the arm equals 290 lessons. Only the arrangement differs:

- **the arm "dense"**: first all 60 foreign lessons, then all 60 lessons of repair in a row;
- **the arm "spread-out"**: a foreign and a repair lesson alternate one to one.

The length of the interval in both arms is one and the same — **23 lessons**, that is, the lagging case of the experiment
135, which has the most room for an improvement. Everything up to the lesson 170 repeats the arm "twenty
three" of the experiments 135 and 136 character for character.

**The distance of the last lesson of repair is evened out on purpose.** In both arms the last lesson
of the recovery stretch is a repair one. Without this the arm with the repair at the start would lose
simply because sixty foreign lessons go after it, and the experiment would measure the distance, and not
the arrangement.

## The built-in checks declared in advance

1. **The lessons 1–170 of the arm "dense"** must coincide bit by bit with the arm "twenty-three" of the experiment 136:
   **2380 reconciled values**.
2. **The lessons 1–170 of the arm "spread-out"** must coincide bit by bit with the same arm of the experiment 136:
   **2380 values**.
3. **The lessons 1–171 of both new arms** must coincide bit by bit with each other: **2394 values**.
   At the lesson 171 both arms give a foreign lesson, they diverge from the lesson 172.
4. **The composition by labels:** in each arm 77 / 10 / 23 in the pre-window block, 60 lessons of the window, and in
   the recovery stretch exactly **60 lessons of repair and 60 foreign filler lessons**;
   the last lesson of each arm is a repair one; in total 290 lessons; zero slowdown labels of the interval.

The checks 1 and 2 are strong by construction: the arrangement of the lessons AFTER the window cannot influence what
goes before the window.

## The yardsticks declared in advance

1. **The final level of the damaged row Sign** at the lesson 290 in each arm.
2. **The difference between the arms** at the lesson 290 — the main value of the experiment.
3. **The course of the recovery by quarters** of the stretch (lessons 171–200, 201–230, 231–260, 261–290) in
   each arm: whether it is seen that the dense block gives a jump, and the spread-out one — steps.
4. **The level after each repair lesson** in the spread-out arm — a check that what is reached is not lost
   on the foreign lesson between them.
5. **The advantage of the nearest outside row Magnitude** at the end: the experiment 136 showed that a long
   repair takes it through zero; here it is checked whether this price depends on the arrangement.
6. **The training indicators at the end** — the number of correct tokens and the training error in each arm.
   The experiment 136 showed that they are blind to the effect; here this is checked for the second time.
7. **The full expense** as three separate numbers: the lessons of acquisition, the lessons of the arms, the steps of preference
   training; plus the measurement passes and the time.

## The main prediction

**A spread-out repair transfers better than a dense one at an equal number of lessons.**

The checked parts:

1. The final level of the spread-out arm is **higher** than the final level of the dense one.
2. The difference between the arms is **not less than 0.03** in absolute value, that is, it exceeds the threshold
   of distinguishability declared by the thread.
3. In the spread-out arm the level does **not fall** on the foreign lessons so much as to eat the rise
   of the previous repair lesson: the increment over each quarter of the stretch is positive.

The basis. Two considerations, both weak separately. First: in the dense arm sixty foreign
lessons go as one block and take the weights far from the corrected state, and the subsequent
repair block starts from a worse point. Second: the experiment 136 showed that the repair in this thread does not
saturate, but goes in waves, so each repair lesson is valuable, and splitting may give more
than a block.

A warning about the strength of the basis: the thread has not measured the arrangement even once, the prediction has no
support in the thread's own data, and the classic observation about spaced repetition is obtained on
other tasks and at another duration. The score of the thread by the main predictions is **one hit
of six**.

## The rival predictions

1. **A dense repair is better.** The final level of the dense arm is higher by 0.03 or more. Then
   splitting the repair harms, and the cause most likely is that the foreign lessons between the repair ones
   each time knock down what was reached.
2. **The arrangement does not decide.** The difference between the arms is less than 0.03 in absolute value. Then the order
   of the lessons is not a knob, and the next step looks for it in the content of the repair, and not in its schedule.
3. **The spread-out one is better, but pays dearly with neighbouring rows.** The spread-out arm wins on
   the repaired row and at the same time takes the nearest outside row Magnitude down more strongly.
4. **The instrument is broken.** Any built-in check gives a divergence, the number of repair lessons in
   an arm is not equal to 60, the last lesson of an arm is not a repair one, or the level goes beyond −0.40…+0.60.

## The honest score of the former predictions of this thread

Experiment 131 — zero of five. Experiment 132 — refuted. Experiment 133 — came true, but the cause was found
by reading the code before the run. Experiment 134 — refuted. Experiment 135 — refuted, the third
rival came true. Experiment 136 — refuted, the first rival came true. **One hit of six.**

## What counts as the result

Any of the outcomes is useful:

- **the spread-out one is better** — the thread for the first time gets a knob, and it is cheap: the same number of lessons,
  another order;
- **the dense one is better** — also a knob, with the reverse sign, and this is an unexpected result;
- **the arrangement does not decide** — the order is closed, the content of the repair remains;
- **a gain with a price on the neighbouring rows** — there is a knob, but it has a price, and it must be measured.

## The limitations declared in advance

1. **One length of the interval — 23.** The conclusion is not transferred to other lengths without a check.
2. **One ratio of one to one.** Other densities of alternation (one to three, three to one)
   are not measured.
3. **One filler**, another, distant row. Another material between the repair lessons can
   behave differently; this is the subject of a separate experiment.
4. **The distance of the last repair lesson is evened out**, but the distance of the last foreign lesson is
   not: in the dense arm the foreign lessons end at the lesson 230, in the spread-out one — at the lesson 289.
5. **Four quarters of the stretch are four points.** The shape between them is not measured.
6. **One learning rate is checked**, the full one.
7. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
8. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before the window.
9. All readings are taken with a forced feeding of the right prefix; free generation
   is not measured.
10. This is a diagnostic instrument. The product code does not change, the cards and results of other
    experiments do not change.

## The budget of expense declared in advance

The arms equal 290 lessons, that is, 580 lessons of the arms against 700 in the experiment 136, which took 89 minutes
3 seconds. **65–100 minutes** is expected: 60 lessons of acquisition, 2 arms of 290 lessons each, one
correcting preference step per arm, of the order of 4700 measurement passes.

A sign of malfunction is declared to be an excess **above 200 minutes**, that is, twice the upper
bound.

