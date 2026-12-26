# COLLISION-REPAIR-INTERLEAVE-GRAIN-01 — how fine the alternation of the repair must be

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG62/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



25 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the question that was named by
[the experiment 137](../../../../experiments-v2/RP01-MICRO/CDG61/results-01/report.md) itself.

## What is known and what remained unclear

The experiment 137 found the first working knob of the thread: at an **equal** number of repair lessons, an equal
number of foreign lessons and an evened-out distance of the last repair, a spread-out repair wins over
a dense one:

| Grain size of the block | The repaired row at the end | The nearest outside row at the end |
|---:|---:|---:|
| 1 (alternation by one lesson) | **+0.031890** | **+0.258139** |
| 60 (one continuous block) | **−0.014668** | **−0.079470** |

And the gain by the rows that the repair **did not touch** turned out seven to nine times bigger than
by the repaired one: the dense repair took the neighbouring row through zero, the spread-out one improved it.

Exactly two grain sizes are measured — the finest and the coarsest. What is between them is unknown
completely. The practical question is direct: **is it necessary to alternate by one lesson, or are
blocks of five or of twenty enough?** And the second, no less important: **is the protection of the neighbouring rows
a property of any alternation or only of the finest one?**

## The single studied factor

**The grain size of the block of alternation at a fully unchanged composition of the stretch.** Both arms get
exactly **60 lessons of repair** and exactly **60 foreign filler lessons**, that is, the recovery
stretch equals 120 lessons, and the arm — 290. The length of the interval in both arms is 23 lessons. Only
the size of the block differs:

- **the arm "by five"**: five foreign lessons, five repair ones, and so twelve times;
- **the arm "by twenty"**: twenty foreign, twenty repair ones, and so three times.

In both arms the stretch starts with foreign lessons and **ends with repair ones**, as in both arms
of the experiment 137. The distance of the last repair lesson is the same in all four arms of this pair
of experiments, therefore the four grain sizes — 1, 5, 20 and 60 — form one series with one changed
value.

## The built-in checks declared in advance

1. **The lessons 1–170 of the arm "by five"** must coincide bit by bit with the arm of the experiment 137: **2380
   reconciled values**. The arrangement of the lessons after the window cannot influence what goes before the window.
2. **The lessons 1–170 of the arm "by twenty"** must coincide bit by bit with the same arm: **2380
   values**.
3. **The lessons 1–175 of both new arms** must coincide bit by bit with each other **and** with the dense
   arm of the experiment 137: **2450 values** in each pair. Up to the lesson 175 all three arms give foreign
   lessons, and they diverge only from the lesson 176, when the arm "by five" switches to the repair.
4. **The composition of the stretch:** in each arm exactly 60 lessons of repair and 60 foreign lessons, the stretch
   starts with a foreign lesson, ends with a repair one, in total 290 lessons, zero slowdown labels.
   Additionally the grain size itself is checked: the lengths of consecutive identical labels equal five in
   the first arm and twenty in the second.

The check 3 is doubly strong: it proves not only that the pre-window part is not touched, but also that
the new setting of the grain size reduces to the former one at the grain size 60, that is, the generalization of the instrument
is made without breaking the former behaviour.

## The yardsticks declared in advance

1. **The final level of the repaired row Sign** at the lesson 290 in each arm.
2. **The whole series by the grain size:** four points 1, 5, 20, 60 — two known from the experiment 137 and two
   new.
3. **The final level of the nearest outside row Magnitude** in each arm: whether the protection
   of the neighbours is preserved at a coarser block.
4. **The final level of the third row** in each arm.
5. **The course of the recovery by quarters** of the stretch (lessons 171–200, 201–230, 231–260, 261–290).
6. **The training indicators at the end** — the number of correct tokens and the training error. The experiments 136 and 137
   showed that they are blind at first, and then directed against the result; here this is checked
   for the third time.
7. **The full expense** as three separate numbers: the lessons of acquisition, the lessons of the arms, the steps of preference
   training; plus the measurement passes and the time.

## The main prediction

**The series by the grain size is not monotonic: finer is not always better.**

The checked parts:

1. **Non-monotonicity:** it is not true that the level of the repaired row decreases strictly with the growth
   of the grain size, that is, it is not true that `value(1) > value(5) > value(20) > value(60)`.
2. **Going beyond the band:** at least one of the two new points lies **outside** the band
   −0.014668…+0.031890 bounded by the two known points.
3. **The protection of the neighbours is not unique to the finest alternation:** in **both** new arms
   the nearest outside row at the end is not lower than its value at the entry into the stretch, that is, not
   lower than +0.213147.

The basis. The first and second parts rest on the thread's own data, and not on general
considerations: the thread four times measured some value finer than the former step — the length
of the interval at a tenth of the speed, the length of the interval at the full speed twice and the duration
of the repair — and **all four times** found non-smoothness. To assume smoothness here would mean
to repeat exactly the error that the thread has already admitted as a methodical one.

The third part rests on the size of the effect in the experiment 137: the gap by the neighbouring row there was
0.338, that is, an order bigger than the threshold of distinguishability 0.03. An effect of such a size usually does not
disappear at the move from a block of one lesson to a block of five.

A warning about the strength of the basis: "non-smoothness is found in four other values" is
an inductive argument, and not a mechanism. The concrete values of the new points are not predicted, because
there is nothing to predict them on. The score of the thread by the main predictions is **one hit of
seven**.

## The rival predictions

1. **The series is monotonic and bounded:** the level decreases strictly with the growth of the grain size, both new
   points lie inside the band in the right order. Then the grain size is a smooth knob, and
   the practical rule is simple: alternate as finely as possible.
2. **The grain size almost does not decide:** both new points differ from the finest one by not more than
   0.01. Then only "a block or not a block" matters, and any alternation will do; this is the most convenient
   outcome for practice.
3. **The protection of the neighbours is a property only of a fine alternation:** in at least one new arm
   the nearest outside row at the end is below +0.213147. Then the knob has a threshold of grain size, and
   it must be looked for.
4. **The instrument is broken:** any built-in check gives a divergence, the number of repair lessons in
   an arm is not equal to 60, the lengths of the blocks are not equal to the assigned ones, the stretch does not end with a repair lesson,
   or the level goes beyond −0.40…+0.60.

## The honest score of the former predictions of this thread

Experiment 131 — zero of five. Experiment 132 — refuted. Experiment 133 — came true, but the cause was found
by reading the code before the run. Experiment 134 — refuted. Experiment 135 — refuted. Experiment 136 —
refuted. Experiment 137 — refuted by the rule of the card: of three parts two
meaningful ones came true, the third did not. **Strictly: one hit of seven.**

## What counts as the result

- **The series is non-monotonic** — the grain size cannot be chosen by intuition, a grid is needed; and this is one more
  confirmation of the methodical conclusion of the thread about sparse points.
- **The series is monotonic** — the thread gets a simple rule "finer is better", and this is the first smooth
  series in the whole thread.
- **The grain size almost does not decide** — the most practical outcome: it is enough not to put the repair as one
  block.
- **The protection of the neighbours disappears at a coarse block** — the knob has a threshold, and the next experiment looks for it.

## The limitations declared in advance

1. **Four points by the grain size are four points.** Between 1 and 5, between 5 and 20 and between 20 and 60
   nothing is measured, and the report will not draw a curve.
2. **One length of the interval — 23.** The transfer of the knob to other lengths is not checked in this experiment.
3. **One filler**, another, distant row.
4. **The ratio of the numbers of lessons stays one to one** at all four points; only
   the grain size of the block changes, and not the share of the repair in the stretch.
5. **The distance of the last repair lesson is evened out, the distance of the last foreign one is not:**
   in the arm "by five" the foreign ones end at the lesson 285, in the arm "by twenty" — at the lesson 270.
6. **Four quarters of the stretch are four points** inside each arm.
7. **One learning rate is checked**, the full one.
8. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
9. **The row Magnitude is not a clean held-out yardstick**: it is taught directly in the block before
   the window, therefore its fall is a forgetting of what was learned, and not a spoiling of the untouched. The third row
   has no such caveat.
10. All readings are taken with a forced feeding of the right prefix; free generation
    is not measured.
11. This is a diagnostic instrument. The product code does not change, the cards and results of other
    experiments do not change.

## The budget of expense declared in advance

The composition of the stretch is exactly the same as in the experiment 137: 580 lessons of the arms, the same share of foreign lessons and
repair ones, the same number of measurement passes of the order of 4700. The experiment 137 took 41 minutes 27 seconds.
**35–60 minutes** is expected.

This is the third attempt to name the budget correctly: the experiment 135 was declared as 30–50 minutes and took 59 minutes
37 seconds; the experiment 136 was declared as 80–120 and took 89 minutes 3 seconds, that is, it hit; the experiment 137
was declared as 65–100 and took 41 minutes 27 seconds, that is, a miss on the generous side. Here
the budget is taken **not from a recount by the number of lessons**, which let me down twice, but from a direct measurement
of the experiment with the very same composition of the stretch. A sign of malfunction is declared to be an excess above
120 minutes.

