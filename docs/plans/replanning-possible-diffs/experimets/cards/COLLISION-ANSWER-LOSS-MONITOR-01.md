# COLLISION-ANSWER-LOSS-MONITOR-01 — does the loss on the right text predict the quality of the answer if the prediction is declared in advance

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG27/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 101. It **does not change** the cards of the experiments 57–59, 67–100 and
does not relaunch them.

## Where the question came from

The experiment 100 found a divergence that devalues the main indicator of the whole thread. The training
of three extraneous rows **raised** the advantage of the damaged row from −0.4759 to −0.2828 and
at the same time **dropped** its answer from 20 right characters to 17.

A decomposition of the advantage into two parts explained why. The advantage is the difference of the loss on the
wrong text and the loss on the right one. In that arm both losses grew, but on the wrong one
faster:

| The arm of training the neighbours | loss on the right | loss on the wrong | advantage |
|---|---:|---:|---:|
| lesson 90 | 1.165 | 0.689 | −0.476 |
| lesson 110 | 1.643 | 1.360 | −0.283 |

The model did not recall the right text — it forgot the wrong one faster than the right one.
The advantage showed an improvement where a general loss of the row was going on.

After this I collected the link of the loss on the right text with the number of right characters of the answer over
all 650 lessons of the six available arms:

| Right characters | Loss on the right text |
|---:|---|
| 22 of 23 | 0.490 … 0.814 |
| 21 | 0,737 … 0,882 |
| 20 | 0,910 … 1,197 |
| 19 | 1,145 … 1,191 |
| 17 | 1,269 … 1,688 |

The link is almost strictly ordered. But this is a **retrospective**: the regularity is found on the same
data by which it is described, and 595 of 650 lessons stand at one level of 22 characters. The alarm
area, where the answer starts to fall apart, rests on two lessons for nineteen characters and
twelve for twenty-one. Such a support is not sufficient to call this a rule
of observation for the product.

This experiment checks the link **in advance** and on a schedule that did not exist in the thread: the prediction
is declared in this card before the run, and the schedule intentionally leads the loss slowly through the whole
area from 0.7 to 1.3.

## The single factor — how the same ten spoiled lessons are laid out

The speed of the lessons `3e-3`, as in the experiments 97 and 100. Eighty lessons of correction of the affected row,
then **one and the same total number of spoiled lessons — ten**, then twenty lessons of repair
of the affected row.

| Arm | How the ten spoiled lessons are laid out | Lessons in total |
|---|---|---|
| **A** | **as a continuous portion**, lessons 81–90, as in the experiments 92, 97 and 100 | 110 |
| **B** | **one after every three good ones**, lessons 81–120 | 140 |

In the arm B every fourth lesson is spoiled, the other three are the corrected text of the affected row.
The total number of spoiled lessons is identical, only the density of their arrival differs.

The arm A is exactly the arm "repair of the affected row" of the experiment 100 in full, all one hundred and ten lessons,
and serves as a built-in check.

Such a layout is chosen for the sake of the measured value itself: a slow alternation must lead
the loss on the right text upward in small steps and hold it for a long time in the area 0.7…1.3,
where the present table is almost empty.

## What counts as the result

1. **The loss on the right text, the loss on the wrong one, the advantage and the right characters of the answer
   for each of the lessons of both arms.** These are four values per lesson, and the main thing is their mutual
   behaviour, and not each one separately.
2. **How many lessons fell into the loss area 0.7…1.3** in the arm B. The more of them, the
   more reliable the calibration of the alarm area.
3. **Whether the prediction of the characters of the answer by the thresholds of the loss coincided**, declared below, for each
   lesson of the arm B. Count the share of hits, and not a general impression.
4. **How many times the advantage and the loss on the right text pointed in different directions** over the run.
   This is a direct measure of how unreliable the advantage is as a signal.
5. **The difference of the final damage between a continuous and a sparse portion** at an identical number
   of spoiled lessons — a side but independent result.
6. **Built-in check number one**: all one hundred and ten lessons of the arm A must coincide with
   the arm "repair of the affected row" of the experiment 100 byte by byte.
7. **Built-in check number two**: the first eighty lessons of arms A and B must coincide
   with each other byte by byte.

## The prediction declared in advance

**The main prediction — the rule of observation.** For each lesson of the arm B I declare in advance
the number of right characters of the answer by the loss on the right text alone, by the thresholds from
the table above:

| Loss on the right text | Predicted characters |
|---|---:|
| less than 0.82 | 22 |
| 0,82 … 0,90 | 21 |
| 0,90 … 1,20 | 20 |
| 1,20 … 1,27 | 19 |
| more than 1.27 | 17 or fewer |

I expect **no less than 85 % hits** over all one hundred and forty lessons of the arm B, counting as a hit an exact
coincidence of the number of characters. If the hits turn out to be fewer than 70 %, the rule of observation
is refuted and in such a form is not fit for the product.

**The second prediction — the behaviour of the loss.** I expect that in the arm B the loss on the right text
will be saw-toothed: a spoiled lesson raises it, the three following ones lower it, but not completely,
and the general level slowly creeps upward. I expect that it **will not exceed 1.20** over the whole section
of the sparse portion, because three quarters of the lessons there correct the affected row.
Therefore the answer in the arm B **will not go down below 20 characters** — against 17 in the arm of training
the neighbours of the experiment 100.

**The third prediction — the damage.** The sparse portion will turn out **softer** than the continuous one: the advantage at
the end of the portion in the arm B will be higher than −0.4759 in the arm A, about in the band **−0.10…+0.20**.
The basis: the experiment 91 found that ten bad lessons in a row at the end are about 1.87 times worse
than ten scattered ones, and here the scattering also alternates with direct repair.

**The fourth prediction — the divergences.** I expect **no fewer than five** lessons on which the advantage and
the loss on the right text moved in different directions, because the saw-toothed alternation
creates many opportunities for this.

## Limits declared in advance

One run per arm. One speed, `3e-3`; the experiments 97, 98 and 99 showed the binding of the numbers to
the speed, therefore the thresholds of the loss confirmed here relate to this speed and this
row. One affected row, `Abs`; the experiment 87 showed that the numbers are row-dependent, and the thresholds almost
certainly too — a check of the thresholds on another row remains separate work. The right
characters of the answer are counted at a prompted continuation, and not at free generation. The thresholds
are taken from a retrospective over six arms and by themselves are not an independent measurement;
the independence is given only by the fact that they are declared before this run. The number of levels of characters
is small, therefore a high share of hits is partly explained by the fact that most lessons
stand at 22 characters; the report must show the share of hits separately for the lessons where the characters
are fewer than 22. The acquisition is common and goes at `3e-3`. The model and the lessons are inherited from experiments 57, 69,
73 and 88. A transfer to the product is decided by Luba.

