# Experiment 81: detection has a shelf life: between the 40th and the 80th lesson the recoverability falls from 98.4 % to 1.4 %

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the break is predicted and confirmed, and it is deeper than
predicted; but the prediction "earlier means better" **is refuted**.

The raw files: [the summary](n63c-probe.json),
[switching off after the 20th](A_cut_after_20/dose-curve.json),
[switching off after the 80th](B_cut_after_80/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-DETECTION-DELAY-COST-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-DETECTION-DELAY-COST-01.md).

## Both built-in checks are passed

The first twenty lessons of arm A and the first **eighty** lessons of arm B matched the arm of five
cycles of experiment 73 **byte for byte over all ten compared fields**, zero divergences. Until
the switching off the arms are indistinguishable from the original run, and this is directly proven. The twelfth exact
reproduction in a row.

## The curve of the price of delay

| The source is silent after lesson | Spoiling | Repair | The sum of the set | The share of the reference |
|---:|---:|---:|---:|---:|
| 20 | 10 | 90 | +0,8872 | 83,5 % |
| **40** | 20 | 80 | **+1,0464** | **98,4 %** |
| **80** | 40 | 60 | **+0,0147** | **1,4 %** |
| not switched off | 50 | 50 | −0.2058 | −19.4 % |

| A step of the curve | Change |
|---|---:|
| after the 20th → after the 40th | **+0.159** |
| **after the 40th → after the 80th** | **−1.032** |
| after the 80th → not switched off | −0.221 |

**Detection has a shelf life.** One step of the curve, from the 40th lesson to the 80th, eats
**1.032 of the whole span of 1.252, that is 82 %**. To detect the spoiling at 40 % of the stream and to detect
it at 80 % is the difference between "recovered almost completely" and "did not recover
at all".

The prediction of the break is confirmed, and the break turned out **deeper** than predicted: I expected
a fall to +0.3…+0.5, it came out **+0.015**, that is practically zero.

## A correction to my own intermediate remark

Having seen that switching off after the 20th is worse than after the 40th, I supposed a cause in the course of
the run: ninety lessons of repair to one row harm the others, as in experiments 76 and 78.
**This explanation is not confirmed, the real cause is simpler.**

At the moment of the switching off the set stood at a different height:

| Switching off | The sum at the moment of the switching off | The sum at the end | Recovered |
|---|---:|---:|---:|
| after the 20th | **+0.580** | +0.887 | **+0.307** |
| after the 40th | **+0.920** | +1.046 | +0.127 |
| after the 80th | **−0.207** | +0.015 | +0.221 |

Switching off after the 20th **started from a lower point** and recovered more
(+0.307 against +0.127) but did not catch up to the end. The rivalry has nothing to do with it, or
at least this run does not show it.

The cause of the different height is visible in the run without the switching off: the set **swings together with the cycle**
and still grows in the first two cycles.

| Lesson | The sum of the set without the switching off |
|---:|---:|
| 20 | +0,580 |
| **40** | **+0,920** |
| 60 | +0,231 |
| 80 | −0,207 |
| 100 | −0,206 |

The set reaches **its highest point at the fortieth lesson** and collapses in the third and the fourth
cycles. By the eightieth lesson the destruction is already **finished**: between the 80th and the 100th the sum does not
change (−0.207 and −0.206). There is nothing more to break.

## Why switching off after the 80th almost does not help

| Row | Reference | The end at the switching off after the 80th | Share |
|---|---:|---:|---:|
| the place of the collision | +0.8356 | +0.2378 | **28.5 %** |
| near | +0.1723 | +0.0033 | 1.9 % |
| middle | +0.3243 | −0.0142 | **−4.4 %** |
| far | −0.2692 | −0.2123 | the reference point is negative |

Twenty lessons of repair were enough to raise the sum from −0.207 to +0.015: the recovery goes on, and
even fast per lesson (+0.0111 against +0.0021 at the switching off after the 40th, because
the shortfall is larger). But **one has to start from such a depth that twenty lessons are not
enough for anything**.

This is important to distinguish: switching off after the 80th **is not useless**, it is simply **too late
with the remaining budget**. A recovery is possible but will require many more lessons than
are left.

## What follows from here for the product

1. **The shelf life of detection is the main number of this thread after the very fact of the switching off.**
   Up to 40 % of the stream: a recovery of 98.4 %. At 80 %: 1.4 %. There is a break between them.
2. **Detection must be built on the early part of the stream and not on spot checks at the end.**
   By the time the damage is noticeable by the final quality it is already too late to restore.
3. **Earlier is not always better.** Switching off after the 20th gave less than after the 40th simply
   because the set had not yet risen after the correcting step at that moment. Haste is not
   harmful but does not give a gain beyond what getting in before the break gives.
4. **A spoiling detected late is still worth switching off**, but the budget of the recovery must be
   counted separately: it will have to be several times larger than at an early detection.

## The limits

1. **One run per arm.**
2. **Four points of a curve are four points and not a function.** Where exactly between the 40th and the 80th
   lesson the break lies the experiment does not say. "The shelf life" must not be called an exact number;
   it is proven only that it exists and lies in this interval.
3. **Two points are taken from experiment 79**, that is the comparison is partly between experiments. The built-in
   checks compensate for this: the common stretches matched byte for byte.
4. **The switched-off source is replaced by repair**, so the points of the curve differ also in the number
   of lessons of repair. This experiment cannot separate the two contributions at every point; for the point
   "after the 40th" experiment 80 did it, and there the silence of the source gave 87.7 %.
5. **The repair goes only to the place of the collision**, without sharing with the neighbours.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic forward passes,
2 preference steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of
the external teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 82: **both main conclusions of this report
> are downgraded.**
>
> The first. The wording "detection has a shelf life" **is wrong**. Experiment 82 set
> the missing point (switching off after the 60th lesson gives +0.5775, 54.3 % of the reference point), and
> the fall turned out almost even: the step 40→60 costs −0.469, the step 60→80 costs −0.563, that
> is about **0.026 of the advantage per every lesson of delay**. There is no threshold that one must manage
> to slip through; there is an even steep price of delay. Any speeding up of the detection gives a gain
> and not getting in before some line.
>
> The second. My statement "switching off after the 80th is not useless, it simply did not have enough
> budget" **is refuted by a direct measurement**. The same with a hundred and twenty lessons of repair instead of
> twenty gave **−0.0688** against **+0.0147**, that is the result is **worse**. The set reaches its
> maximum at the hundredth lesson and falls back. The cause is the almost zero sum from experiment 78:
> the place of the collision gained +0.239, and the far row lost −0.203. The right conclusion
> is the opposite of mine: **a spoiling detected late must be rolled back to a saved state and
> not treated.** The original text is kept.
