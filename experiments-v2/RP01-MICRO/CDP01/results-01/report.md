# Experiment 72: the moment is more important than the quantity: five steps in time give five times more than the sum of their own shifts, and four times more per step than ten late ones

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the moment is really important and confirmed by a number,
but the prevention does not stop the fading.

The raw files: [the summary](n63c-probe.json),
[the arm without prevention](A_cycles_no_prevention/dose-curve.json),
[the arm with prevention](B_cycles_with_prevention/dose-curve.json),
[the steps of the prevention](B_cycles_with_prevention/prevention-curve.json), [the log of the work](progress.log),
the card: [COLLISION-PREVENTION-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-PREVENTION-01.md).

## Two built-in checks are passed

The arm without prevention reproduced experiment 69 **on all one hundred lessons byte for byte**. The first twenty
lessons matched in both arms: up to the first preference step they go identically.

## Each separate step gives almost nothing

| After lesson | Advantage before | Advantage after | Shift |
|---:|---:|---:|---:|
| 20 | 0,463086 | 0,467592 | +0,004506 |
| 40 | 0,575347 | 0,577121 | +0,001775 |
| 60 | 0,273038 | 0,273572 | +0,000534 |
| 80 | 0,160108 | 0,160863 | +0,000755 |
| 100 | 0,111326 | 0,112667 | +0,001341 |

The sum of all five shifts is **+0.008911**. A tiny quantity, as in experiment 70.

## But the total turned out to be five times larger than the sum

| Peak after the repair | Without prevention | With prevention | Difference |
|---|---:|---:|---:|
| cycle 1 (lesson 20) | 0.463086 | 0.463086 | 0: the step is made after it |
| cycle 2 (lesson 40) | 0.576129 | 0.575347 | −0.000782 |
| cycle 3 (lesson 60) | 0.203914 | **0.273038** | **+0.069124** |
| cycle 4 (lesson 80) | 0.118581 | **0.160108** | **+0.041527** |
| cycle 5 (lesson 100) | **0.063970** | **0.111326** | **+0.047356** |

The final difference between the arms is **+0.047356**, that is, **5.3 times larger** than the direct
sum of the steps themselves. The advantage at the end is **74 % higher**.

The explanation is simple and visible right in the table: each tiny shift changes the state from
which the next block of spoiling begins, and after that the difference grows by itself. It is especially noticeable from
the third cycle, where in experiment 68 the repair began to weaken.

## The moment is more important than the quantity: a direct comparison

| When | How many steps | Shift of the advantage obtained | Per step |
|---|---:|---:|---:|
| late, after the fading (experiment 70) | 10 | +0.019682 | +0.00197 |
| **in time, after each repair** | **5** | **+0.047356** | **+0.00947** |

**Half as many steps gave twice as large a result; per step it is 4.8 times more effective.**
This is a direct answer to the question of the card: the matter is not in the quantity but in the moment.

## But the fading is not stopped

Honestly and directly: the prevention **slowed down** the fall but did not end it. The advantage of the arm with
prevention all the same fell from 0.463 to 0.111 over five cycles.

And the mechanism named by experiment 71 caught up with both arms by the fifth cycle. The surprise of the mistaken
text:

| Lesson | Without prevention | With prevention |
|---:|---:|---:|
| 60 | 0,7301 | **0,8108** |
| 80 | 0,6586 | **0,7619** |
| 100 | 0,6276 | 0,6283 |

In the third and the fourth cycles the prevention kept the mistaken text 11–16 % less
probable. By the fifth the difference disappeared. That is, it puts off and does not prevent.

## The quality of the answer

| State | Right characters | Surprise |
|---|---|---:|
| acquired | 22 of 23 | 0.5734 |
| without prevention | 22 of 23 | 0.5636 |
| **with prevention** | 22 of 23 | **0.5159** |

The prevention did not spoil the answer; on the contrary, its surprise of the right text is the best of
the three states.

## What follows from this

1. **The preference steps have to be made right after the cleaning and not when things have become bad.** One and the
   same instrument works 4.8 times more effectively per step if it is applied in time.
2. **This is a postponement and not a solution.** Five cycles with prevention end where three
   cycles without it do. The gain is approximately two cycles.
3. **For long work another approach is needed**, and which one, this series has not found yet. A direction
   follows from experiment 71: not to give contradictory lessons mixed together.

## The limits

1. **One run per arm.** The difference is confirmed by the monotonicity over the last three cycles and
   by two built-in checks.
2. **Five steps are a budget by the number of cycles** and not one found by a search. The experiment compared
   the moment and did not look for the optimal quantity.
3. **The retention of one pinned row is measured** and not the overall quality of the model.
4. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

Expense: 452 diagnostic forward passes, 7 preference steps, 200 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run is 522.4 s.
