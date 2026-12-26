# COLLISION-HANDOVER-POINT-01 — where to switch from lessons to preference steps, and whether the steps can repair the answer itself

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG32/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 106. It **does not change** the cards of the experiments 57–59, 67–105 and
does not relaunch them.

## Where the question came from

The experiment 105 showed that the bundle "first lessons, then preference steps" surpasses both
single mechanisms: +0.4915 against +0.3837 and +0.3021 at an equal number of applications. And it itself
recorded in the boundaries what it does not know:

> One point of transition is chosen — twenty lessons. Where it is optimal, the experiment does not say; it only
> shows that this choice is better than both extreme ones.

This experiment checks an earlier transition. And it has a second, more interesting side.

Here is what is known about the state of the model at different points of transition:

| After how many lessons of repair | Advantage | Characters of the answer | Applications with an incomplete answer |
|---:|---:|---:|---:|
| 10 | +0.247312 | **21 of 23 — incomplete** | **10** |
| 20 | +0.375591 | 22 of 23 — full | 15 |
| 30 | +0.398401 | 22 of 23 — full | 15 |

A transition at the tenth lesson **saves five applications with a spoiled answer**, but hands over
to the preference steps a model with **an already spoiled answer**. And all measurements of preference steps
in the experiments 104 and 105 started from a full answer.

Therefore the main question of this experiment is not "where the optimum is", but: **can preference steps repair
the answer itself, and not only the advantage?** The thread did not measure this even once. If they can — an early transition
is profitable twice. If not — an early transition will leave the answer broken forever, and this will be the most
important result.

## The single factor — the point of transition

The rate of the lessons is `3e-3`, the rate of the preference steps is the card's `1e-5`. Both arms get
**one and the same** diluted spoiling: eighty lessons of correction, then ten spoiled
lessons every other one, lessons 81–100. Further both get **sixty applications of repair each**,
but with a different point of transition.

| Arm | Composition of the sixty applications | Lessons in total |
|---|---|---|
| **A** | **20 lessons, then 40 steps** — the point of transition of the experiment 105 | 120 + 40 steps |
| **B** | **10 lessons, then 50 steps** — an early transition | 110 + 50 steps |

The arm A is exactly the arm "bundle" of the experiment 105 in full and serves as a built-in check.

## What counts as the result

1. **The right characters of the answer at each of the fifty steps of the arm of the early transition.** This is
   the main thing. The transition happens at 21 characters; whether the answer returns to 22, and at which step.
2. **The total number of applications with an incomplete answer** in both arms. Known in advance: in the arm A
   there are fifteen of them, all in the phase of lessons. In the arm B there are ten in the phase of lessons plus as many as
   the steps will need.
3. **The advantage at the end of the sixty applications** in both arms. The threshold is known: +0.4915.
4. **The pace of the preference steps started from the level +0.2473**, against 0.00503 from zero (experiment 104) and
   0.00287 from +0.3756 (experiment 105). Three points will give the dependence of the pace on the level.
5. **Built-in check number one**: all one hundred and twenty lessons and all forty steps of the arm A
   must coincide with the arm "bundle" of the experiment 105 byte by byte.
6. **Built-in check number two**: the first one hundred and ten lessons of the arms A and B must coincide
   with each other byte by byte.

## The prediction declared in advance

**The main one — about the answer.** I expect that the preference steps **will return the answer to 22 of 23**, and will do
it within **the first twenty steps**.

The basis is weak, and I admit this: there are no direct data. The argument for — a preference step raises
the right text relative to the wrong one, and exactly their ratio determines which character
will be chosen. The argument against — the experiment 102 showed that the answer and the advantage can move apart, and
a preference step moves exactly the advantage.

**Second — about the total count of the spoiled answer.** I expect that an early transition **will not save**
applications with an incomplete answer: ten lessons plus about ten to twenty steps until
the restoration will give 20…30 against fifteen in the arm A. That is, the seeming saving
will turn into a deterioration.

**Third — about the advantage.** I expect that the early transition will finish **lower** than the late one:
**+0.40…+0.46** against +0.4915. The basis: a recount of the pace by the level gives about 0.0036 per step
from the level +0.2473, that is, +0.18 over fifty steps on top of +0.2473, in total around +0.43.

If the early transition finishes **higher** than +0.4915, then twenty lessons were too many, and
the optimum lies to the left. If the answer **does not recover within fifty steps**, this is more important than all
the numbers: then preference steps repair the advantage, but not the answer, and one can switch to them only
after the lessons have restored the answer.

## Limits declared in advance

One run per arm. Two points of transition are two points, and not a curve; together with the experiment 105 there
will be two of them, and the optimum is not determined by them, but only bounded. Sixty applications in
the arms are equal by number, but not by cost: a preference step is more expensive than a lesson by computation. The speed
of the preference steps stays the card `1e-5` and is not aligned with the speed of the lessons `3e-3`;
the difference of the mechanisms is mixed with the difference of the speeds, as in the experiments 104 and 105. One affected row,
`Abs`; one speed of the lessons. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate.
The right characters of the answer are counted at a prompted continuation, and not at free generation;
the conclusion "the steps repair the answer" will relate exactly to this measure. The arms are of different length in lessons
(120 and 110), the comparisons are made by the number of the application of repair. The acquisition is common and goes at
`3e-3`. The model and the lessons are inherited from experiments 57, 69, 73 and 88. A transfer to the product is decided by Luba.

