# COLLISION-REPAIR-KNOWN-ANSWER-VALIDATION-01 — a check of the yardstick itself on a case with an answer known in advance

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG66/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



26 October 2026. The card is written **before** any run and does not change after the run.
This is a direct execution of the second of the two steps that were named by
[the experiment 141](../../../../experiments-v2/RP01-MICRO/CDG65/results-01/report.md) itself.

## First — a correction of my error in the name of the row

Preparing this experiment, I read the schedule of the lessons in the instrument line by line and discovered that **since the experiment
134 I called the row Sign "repaired", and this is wrong.** I correct it right here, before a new run.

How it is actually arranged:

- the trained row of the set is **Abs** (`// file: Abs.cs`);
- in the window of breakage **two** rows are spoiled: Abs gets lessons with its outdated answer
  (label `stale`), and Sign — lessons with its **wrong** answer (label `stale-second`), and both
  get lessons with right answers there as well (`corrected`, `corrected-second`);
- **after the window** the lessons of repair (label `corrected`) teach **only Abs**. The row Sign after the window
  is not taught with anything.

So `heldoutMarginTwo` is not "the repaired row", but **a damaged row that after
the window was left without treatment**, and the thread all this time measured **how the repair of one row
is transferred to another, damaged one**. The essence of the conclusions does not change from this: exactly this is what I
called "the transferability of the repair", and all numbers, comparisons and built-in checks remain in
force. Only the name of the row was wrong.

I do not rewrite the published reports of the experiments 134–141; the correction lives here and in the common
index of findings.

## What is known and what remained unclear

The experiment 141 found a yardstick for comparison: by the share of correct tokens averaged over five pairs, the verdict
about which arm is higher holds at **96.7%** of the stopping points against **56.2%** for the advantage.

But the experiment 141 itself wrote down a limitation: **high consistency does not mean correctness.**
A yardstick can stably give a wrong verdict. This can be checked only on a case where
the right answer is known **in advance, from the design of the experiment, and not from the readings**.

## The single studied factor

**What the lessons of repair after the window teach: the row Abs or the row Sign.**

- **The arm "repair Abs"** — exactly what all arms of the thread did: the lessons of repair teach the right
  answer of Abs. The row Sign is not taught after the window.
- **The arm "repair Sign"** — the lessons of repair teach the right answer of Sign. Everything else is the same.

The answer known in advance: **the arm that for 120 lessons in a row teaches exactly Sign must be
better by the row Sign than the arm that does not teach Sign at all.** This follows from the schedule
of the lessons, and not from the readings. If the yardstick does not show this, it is unfit, and the whole comparative
building of the thread collapses.

Everything else repeats the experiment 141 character for character: the grain size of the block five, the stretch 240 lessons, the arm
410 lessons, the interval 23 lessons, the same five pairs of the sign rule, both values — the advantage and the share
of correct tokens.

## A subtlety declared in advance: direct training against generalization

The five pairs measure one rule with different names. The lessons of repair in the arm "repair Sign" teach
**exactly the first pair** (`// file: Sign.cs`). Therefore:

- for **the first pair** the answer is known firmly: direct training must raise it;
- for **the pairs from the second to the fifth** the answer is **not known**: this is a question of generalization, and it is
  measured here, but it does not enter the check of the yardstick.

The check of the yardstick is built on the first pair and on the mean over five; the result for the pairs 2–5
is recorded separately as an independent finding.

## The built-in checks declared in advance

1. **The lessons 1–410 of the arm "repair Abs"** must coincide bit by bit with the arm "by five" of the experiment 141
   by all fourteen former values, five advantages and five discrete readings:
   **9840 reconciled values** (410 lessons × 24 values). This is the biggest check of the thread.
   The arm "repair Abs" does exactly the same as that arm did, therefore it must coincide entirely.
2. **The lessons 1–170 of both arms** must coincide bit by bit with each other: **4080 values**
   (170 × 24). The choice of the text of the repair cannot influence what goes before the window.
3. **The composition of the stretch** is identical in both arms: 240 lessons of the stretch each, 120 lessons of repair and
   120 foreign ones each, blocks of five, the end of the stretch is a repair one, in total 410 lessons.
4. **The number of measurement passes** must stay equal to 14 814, as in the experiments 140 and 141.

## The yardsticks declared in advance

1. **The consistency of the verdict by the discrete value:** at what share of the stopping points 290…410
   the arm "repair Sign" is higher by the mean share of correct tokens of the five pairs.
2. **The same for the first pair separately** — where the answer is known firmly.
3. **The same by the advantage** — for the comparison of the two values on one and the same known case.
4. **The size of the difference** by both values: the mean and the spread.
5. **Generalization:** the difference for the pairs from the second to the fifth separately from the first.
6. **What became of the row Abs** in the arm "repair Sign": it is no longer repaired after the window.
7. **The full expense** in three separate numbers plus the measurement passes and the time.

## The main prediction

**The discrete yardstick passes the check on the known answer, and the advantage does not.**

The checked parts:

1. **For the first pair** the arm "repair Sign" is higher by the share of correct tokens **at not less than 95%**
   of the stopping points.
2. **By the mean of the five pairs** — also at not less than 95%.
3. **The advantage gives a noticeably worse consistency**: by the mean of the five pairs it is below 95%.

The basis. The first and second parts rest on the design of the experiment: 120 lessons of direct training
of exactly the text that is measured — the strongest influence that the thread is able to
produce at all, and it is an order bigger than the effects because of which the yardstick broke. The third part
rests on the experiment 141, where the advantage gave 56.2% where the discrete value gave 96.7%.

A warning about the strength of the basis: the third part is the weakest. On a **very big** effect
the advantage may cope no worse than the discrete value; the experiment 141 measured an effect of medium
size. If the third part does not come true, this will mean that the advantage is fit for big
effects and unfit for medium ones, and not that it is fit in general. The score of the thread by the main predictions is
**three hits of eleven**.

## The rival predictions

1. **The yardstick does not pass the check.** For the first pair the consistency is below 95%. Then the discrete
   yardstick is unfit even on a case known for certain, the conclusion of the experiment 141 is withdrawn, and the thread stays
   without an instrument of comparison at all.
2. **Both values pass.** The advantage also gives not less than 95%. Then the matter is not in the nature
   of the value, but in the size of the effect: both yardsticks are fit for big effects and unfit for medium ones.
3. **Direct training does not raise the measured pair.** The mean difference for the first pair is close to
   zero. Then what is in question is not the yardstick, but the very link between training and reading, and this is the
   heaviest of the possible findings.
4. **The instrument is broken.** Any built-in check gives a divergence, or the number of measurement
   passes differs from 14 814.

## The honest score of the former predictions of this thread

Experiment 131 — zero of five. Experiments 132, 134, 135, 136 — refuted. Experiment 133 — came true, but
the cause was found by reading the code before the run. Experiment 137 — refuted by the rule of the card. Experiments
138 and 139 — came true. Experiments 140 and 141 — refuted. Result: **three hits of eleven**.

## What counts as the result

- **The yardstick passes** — the thread for the first time has a checked instrument of comparison, and it is possible
  to recount what was cancelled by the experiment 139.
- **The yardstick does not pass** — there is no instrument, and this must be known before new conclusions are built
  on the yardstick.
- **Both values pass** — the threshold of fitness is set by the size of the effect, and not by the choice of the value;
  this is also a definite and useful answer.
- **Direct training does not raise the pair** — the link of training and readings is in question, and one cannot go
  further while this is not sorted out.

## The limitations declared in advance

1. **The check on the known answer checks only one direction:** that the yardstick notices a very
   big and certainly real effect. It does not prove that the yardstick is right on medium effects,
   for the sake of which it was looked for.
2. **The pairs from the second to the fifth do not enter the check of the yardstick** — for them the answer is not known in advance.
3. **One known case is one case.**
4. **The share of right tokens is measured while the right prefix is force-fed.**
5. **One block size: five**, one interval length: 23, one learning rate.
6. **The row Abs in the arm "repair Sign" is not repaired after the window**, therefore the arms differ not
   only in that they treat Sign, but also in that they stop treating Abs. This is unavoidable at
   a constant number of lessons and is declared in advance.
7. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
8. This is a diagnostic instrument. The product code does not change, the cards and results of other
   experiments do not change, the file of the source data does not change.

## The budget of expense declared in advance

The load is exactly the same as in the experiments 140 and 141: arms of 410 lessons each, 820 training
updates, 14 814 measurement passes. The experiment 140 took 2 hours 7 minutes 20 seconds, the experiment 141 —
2 hours 6 minutes 3 seconds.

The band is taken from these two direct measurements: **110–150 minutes**. This way of estimation worked
twice in a row, whereas a recount by the volume of work let me down four times of six. A sign
of malfunction is declared to be an excess above 300 minutes.

