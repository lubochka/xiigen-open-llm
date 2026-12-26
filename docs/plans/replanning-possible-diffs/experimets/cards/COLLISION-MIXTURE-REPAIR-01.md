# COLLISION-MIXTURE-REPAIR-01 — is a diluted spoiling repaired by what was not in the mixture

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
**Accounting of the execution of 27.10.2026: RESULT_RECORDED:** [report 1](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CDG30/results-01/report.md>).
These are links to the saved results, not a new run and not a general verdict of success of the whole card. The preliminary protocol below is kept; its old NOT_RUN does not cancel the found run. A later new recipe is not counted as executed merely because of a historical report. A repeat of the original scenario is not assigned by this update.

**Continuation:** [the single index and the new queue Q](00-execution-index.md#next-contract). The presence of open corrections does not mean an absence of new experiments. Before any repeat reconcile the exact ID/attempt with the report; do not launch an already completed run and do not overwrite its output. On STOP/NEXT from Luba stop the previous work immediately; do not continue its reports, retries or checks instead of the new ID.
<!-- END result-navigation-2026-10-27 -->



24 October 2026. A new card of the experiment 104. It **does not change** the cards of the experiments 57–59, 67–103 and
does not relaunch them.

## Where the question came from

The experiment 103 found something unexpected: a diluted spoiling **stops being repairable**. At a pit of 0.9554
sixty lessons of direct correction brought the advantage only up to **+0.3837**, that is, up to 40
percent of the pit, and the arm settled on a plateau by the third ten of lessons and from the fourth went
back. For comparison, a continuous portion at a pit of 1.4316 won back 92.4 percent.

The report of the experiment 103 put forward a hypothesis for this and directly called it a hypothesis, and not a conclusion:

> In the diluted portion the model alternately learned now the right, now the outdated text and came
> to **a stable mixture**, from which a direct repair does not pull it out: each correcting
> lesson it has already seen intermixed with a spoiled one and does not consider it new.
>
> The checkable consequence of this hypothesis: a diluted spoiling must be repaired not by a repetition of the same
> correction, but by something that was not in the mixture.

This experiment checks the consequence. If the hypothesis is right, material from outside the mixture must shift
the plateau. If the plateau is not shifted by anything, then it is a property of the state of the model, and not
of the presented material, and the hypothesis must be discarded.

## What is "outside the mixture" here and why

The mixture had only lessons: the right text and the outdated text, presented in turn.
**There was no preference step in the mixture** — it was done exactly once, at the very start of the arm, before
all lessons.

A preference step differs from a lesson not by force, but by the way of action: a lesson presents
the right text and pulls the model towards it, and a preference step takes **a pair** and pushes down
the wrong text **relative to** the right one. If the plateau arises because the right
text stopped being news, then a mechanism working with the wrong text directly must not run into this
plateau.

This is also a product question by itself: preference steps are a regular mechanism of the product
trainer, and knowing whether they repair what lessons do not repair is useful regardless of the hypothesis.

## The single factor — what is used to repair

The speed of the lessons `3e-3`. Both arms get **one and the same** diluted spoiling: eighty
lessons of correction of the affected row, then ten spoiled lessons every other one, lessons 81–100.
Further the arms diverge.

| Arm | What is used to repair | Lessons in total |
|---|---|---|
| **A** | **sixty lessons of repetition** of the correcting text | 160 |
| **B** | **sixty preference steps** on the same affected pair; there are no lessons of repair at all | 100 |

The arm A is exactly the arm "diluted portion, long repair" of the experiment 103 in full, all one hundred
and sixty lessons, and serves as a built-in check.

The mechanics of the cycle of preference steps is carried over from the experiment 96 without changes: the numbers of the steps go from
the second, because the first was taken by the correcting step at the start of the arm.

## What counts as the result

1. **The advantage of the affected row after each of the sixty preference steps** and after each
   of the sixty lessons of repetition. These are two curves of repair that must be laid side by side.
2. **Whether the repair by preference steps runs into the same plateau around +0.38.** This is exactly the answer.
3. **The right characters of the answer** on both paths of repair. The experiment 103 found that the repetition of lessons
   kept the answer incomplete for fifteen lessons; whether this repeats with another mechanism.
4. **The increment over each ten preference steps** — whether it weakens in the same way as for the lessons.
5. **The loss on the right text** along the repair by preference steps. The experiment 103 found that at
   the repair by lessons it reaches the bottom and grows again.
6. **Built-in check number one**: all one hundred and sixty lessons of the arm A must coincide with
   the arm "diluted portion, long repair" of the experiment 103 byte by byte.
7. **Built-in check number two**: the first one hundred lessons of the arms A and B must coincide with
   each other byte by byte.

## The prediction declared in advance

**The main one.** I expect that the repair by preference steps **will not run into** the plateau +0.38 and by
the sixtieth step will bring the advantage to **+0.45…+0.60**.

The basis: the experiment 96 measured that a preference step after a warm-up of fifteen steps gives
about 0.0065 of the advantage per step. Sixty steps at such a pace give about 0.30 on top of
the original +0.0003, that is, around +0.30; the warm-up will add to this. The upper bound is taken with
a margin for the case that the steps work stronger on a damaged state.

**Second.** I expect that the answer will recover **without** fifteen lessons with an incomplete answer,
because a preference step does not present the right text and must not temporarily
shake it.

**Third.** I expect that the increment per ten steps will weaken slower than for the lessons: for the lessons
the third ten gave +0.0228, and the fourth went into minus; for the preference steps I expect a positive
increment in all six tens.

If the repair by preference steps **settles on the same plateau** around +0.38, the hypothesis of a stable
mixture is **refuted**: the plateau will turn out to be a property of the state of the model, and not of what is
presented to it. This will be more important than a confirmation, because it will close a whole direction of explanations.

## Limits declared in advance

One run per arm. Sixty preference steps and sixty lessons are **not an equal
cost**: a preference step is more expensive than a lesson by computation and works with a pair, and not with one
text. The experiment compares the mechanisms at an equal number of applications, and not at an equal cost, and
says this directly. The speed of the preference steps stays the card `1e-5` and is not
aligned with the speed of the lessons `3e-3`: it cannot be aligned without an edit of the product code,
see the boundaries of the experiment 95, therefore the difference of the mechanisms is mixed with the difference of the speeds, and the experiment cannot
separate them. This limitation is essential and named in advance. One speed of the lessons,
`3e-3`; one affected row, `Abs`. Experiments 87 and 97–99 showed that the numbers are tied to the row and to
the speed. The right characters of the answer are counted at a prompted continuation. The arms are of different length
in lessons (160 and 100), the comparisons are made by the marks of the schedule and by the number of the application
of repair. The acquisition is common and goes at `3e-3`. The model and the lessons are inherited from experiments 57, 69,
73 and 88. A transfer to the product is decided by Luba.

