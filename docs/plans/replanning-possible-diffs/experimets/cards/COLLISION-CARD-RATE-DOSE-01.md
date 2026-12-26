# COLLISION-CARD-RATE-DOSE-01 — does the damage saturate at the card speed, or does it grow linearly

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG25/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 99. It **does not change** the cards of the experiments 57–59, 67–98 and
does not relaunch them.

## Where the question came from

The experiment 98 measured the damage from ten spoiled lessons at the card speed `1e-5`: the pit
of depth **0.0343** instead of 1.4316 at the speed of the thread. And right there a number appeared in the report
that is **not measured even once**, — my own estimate:

> to get the same pit at the rate of the card, about **420 spoiled
> lessons** would be needed instead of ten

This is a recount by the damage per lesson, that is, an assumption of **linearity**. It directly
contradicts another conclusion of the thread. The experiment 89 at the speed `3e-3` showed that the damage
**saturates**: by the tenth spoiled lesson the curve has already settled on a shelf, and further
bad lessons add little.

If the saturation is a property of **the number of lessons**, then at `1e-5` forty spoiled lessons too will give
a little more than ten, the estimate of 420 lessons is wrong, and the contamination at the working speed
is self-limited. If the saturation is a property of **the travelled distance** (the model ran into
the edge of where it can be moved), then at `1e-5`, where over one hundred lessons the model did not move
at all, the shelf is still very far away, the growth will be linear, and the estimate of 420 lessons is right.

These are different conclusions for the product, and opposite by the sign of the alarm.

## The single factor — the length of the portion of spoiled lessons

Both arms go at the card speed `1e-5`. The acquisition is common and goes at the former `3e-3`,
therefore the reference point is one. The portion starts at the lesson 81 in both arms. After the portion in
both arms there are ten lessons of restoration.

| Arm | Length of the portion | Lessons in total |
|---|---|---|
| **A** | **10 spoiled** — as in the whole thread | 100 |
| **B** | **40 spoiled** — four times longer | 130 |

The arm A is exactly the arm "lessons at 1e-5" of the experiment 98 and serves as a built-in check.

Forty is chosen as the longest portion at which the run stays short: by the estimate
of the experiment 98 this is about one tenth of the way to "the same pit", and this is enough to distinguish
a line from a shelf.

## What counts as the result

1. **The advantage of all four rows over all lessons** in both arms.
2. **The depth of the pit at four marks**: after 10, 20, 30 and 40 spoiled lessons. This is
   exactly the curve of the dose at the card speed — what the thread has not measured until now.
3. **The ratio of the damage from forty lessons to the damage from ten.** Linearity gives around **4.0**;
   saturation, as at `3e-3`, gives noticeably less than **2.0**.
4. **The winning back over ten lessons of restoration** after the long portion. At `1e-5` after
   the short portion it was zero and even slightly negative.
5. **Built-in check number one**: all one hundred lessons of the arm A must coincide with the arm
   "lessons at 1e-5" of the experiment 98 byte by byte.
6. **Built-in check number two**: the first ninety lessons of the arms A and B must coincide
   with each other byte by byte — until the end of the short portion the arms are indistinguishable by construction.

## The prediction declared in advance

I expect **a linear growth**. Concretely: the damage from forty lessons will be **0.12…0.15**, that is,
the ratio to the short portion will be **3.5…4.4**, and the advantage after the portion will stay deep in
plus, around **+0.69…+0.72**.

The basis: the saturation at `3e-3` comes when the advantage has already fallen to −0.48, that
is, the model has gone almost the whole way down available to it. At `1e-5` after forty lessons it will be, by
a linear estimate, at +0.70 — still at the very beginning of the way, far from any edge. So
there is nowhere for a shelf to come from.

The winning back over ten lessons of restoration I expect again around zero, within ±0.03.

If the damage turns out **saturated** — the ratio less than 2.0, — then my estimate of 420 lessons from
the report of the experiment 98 is **refuted**, and I will mark that report. The conclusion for the product will then become
softer: the contamination at the working speed is self-limited, and a long stream of bad documents
harms a little more than a short one.

If the growth is linear, the conclusion will become **harsher** than the reassuring reading of the experiment 98: the damage at
the working speed is small per lesson, but **accumulates without self-limitation**, and one must protect oneself
against the volume of the stream, and not against a separate bad document.

## Limits declared in advance

One run per arm. Four marks of the dose are four points, and not a continuous curve.
The long portion is brought to forty lessons, and not to 420, therefore the conclusion about linearity will be
right **on the measured section**, and a transfer to 420 lessons will remain an estimate. The acquisition in
both arms goes at `3e-3`. The arms come to the portion in an identical state by construction,
but have different lengths, therefore their "end of the run" is different and one must compare the marks, and not
the last lesson. One affected row, `Abs`; experiment 87 showed that the numbers depend on the row.
The speed of the preference steps does not change and stays `1e-5`. The advantage is measured, and not the general
quality of the model. The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to the product
is decided by Luba.

