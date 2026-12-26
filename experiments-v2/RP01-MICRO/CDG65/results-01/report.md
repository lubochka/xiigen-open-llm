# Experiment 141: a yardstick was found, but not the one I was looking for, and for three experiments in a row I checked the wrong property

26 October 2026. The node CDG65, the run `results-01`. The card
[COLLISION-REPAIR-DISCRETE-READOUT-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-DISCRETE-READOUT-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed, including the check for the absence of new measurements.
The main prediction is refuted in the first part of three.**

The substantive result is unexpected and useful: **the discrete quantity is not more stable than the advantage in
level, but its verdict on which arm is higher is consistent at 96.7% of the stopping points against 56.2%
for the advantage.** That is, a yardstick for a comparison was found; it is just that for three experiments in a row I checked the wrong
property.

## The built-in checks: all agreed

1. **Lessons 1–410 of the arm "by five"** matched the arm of the same name of experiment 140 on all fourteen
   previous quantities **and** on all five readings of the advantage: **7790 values compared, zero
   divergences**.
2. **Lessons 1–410 of the arm "by twenty"** — the same: **7790 values, zero**.
3. **The number of measuring passes remained exactly 14 814**, as in experiment 140. The new recording did not
   add a single pass: both quantities really are taken from one and the same pass.
4. **The composition of the stretch is the previous one**, and at each lesson five advantages and five shares of right
   tokens are recorded.

## What the discrete quantity showed

The share of right tokens with a forced feed of the right prefix, over the stopping points
290…410:

| Pair | Right tokens, grain size 5 | Spread of the share | Spread of the advantage |
|---|---|---:|---:|
| Sign | 5…14 of 21 | 0.428571 | 0.249369 |
| Signum | 3…9 of 21 | 0.285714 | 0.270466 |
| Direction | 2…6 of 23 | 0.173913 | 0.367374 |
| Polarity | 2…6 of 25 | 0.160000 | 0.335097 |
| SignOf | 5…11 of 22 | 0.272727 | 0.336771 |

The median of the spread of the share is 0.272727 against a median of the spread of the advantage of 0.335097, a ratio of
**0.81**. The prediction demanded **less than 0.2**. With a grain size of twenty the ratio is 0.49, also
far from the required one.

**The first part of the prediction is refuted: the discrete quantity is not more stable than the advantage in
level.** The second came true, the quantity did not degenerate: each pair takes from five to ten
different values. The third came true, and it is discussed below.

## The decisive point: the stability of a level and the stability of a difference are not one and the same

Here is what I missed, and this is the main lesson of the run.

| | Share of right tokens | Advantage |
|---|---:|---:|
| spread of the level, grain size 5 | 0.156335 | 0.136591 |
| spread of the level, grain size 20 | 0.183345 | 0.317982 |
| **spread of the difference between the arms** | 0.269625 | 0.382217 |
| **average difference** | **+0.097243** | **−0.022577** |
| **the sign of the difference is constant at** | **96.7% of the points** (117 of 121) | **56.2%** (68 of 121) |

By the advantage the verdict on which arm is better is almost a toss of a coin: 53 points for one
arm, 68 for the other. By the share of right tokens the verdict is one and the same at **117 stopping points out of
121**.

The level of both quantities wanders approximately equally. But with the share of right tokens **the difference between
the arms keeps its sign**, and with the advantage it does not.

## For three experiments in a row the property I checked was not the right one

I built experiments 139, 140 and 141 around the question "how stable is the **level**". For a comparison
of two arms something else is important: **how stable is the difference**. These are different properties, and I did not
tell them apart.

The price of the mistake is concrete: **the check for the consistency of the difference could have been made directly on
the data of experiment 139**: there were both arms with full trajectories there, and nothing new had to be
started. I did not do this because I was looking for a stable level.

There is no justification for the mistake, but experiment 140 was not wasted: it established the independence of the wanderings of the pairs and
proved by a built-in check that the measurement does not disturb the training. Both facts remain in force.

## What this yardstick can do and what it cannot

**It can answer "which arm is better".** The sign of the difference is constant at 96.7% of the stopping points.

**It cannot answer "how much better".** The spread of the difference is 0.269625 with an average difference of
0.097243, a ratio of **2.77**. The size of the effect cannot be stated from one point.

**Averaging over the pairs works here, unlike with the advantage.** The consistency of the verdict for
separate pairs:

| Pair | Grain size 5 is higher at |
|---|---:|
| Sign | 107 of 121 (88%) |
| Signum | 100 of 121 (83%) |
| Direction | **46 of 121 (38%)** |
| Polarity | 73 of 121 (60%) |
| SignOf | 110 of 121 (91%) |
| **average over five** | **117 of 121 (96.7%)** |

The separate pairs diverge strongly, the pair Direction even gives the opposite verdict, but their average is
consistent at 96.7%. For the advantage the same averaging over five pairs gave only 56.2%. That is,
averaging over the pairs is useful, but only for the discrete quantity.

The cause is visible in the connection of the levels of the two arms: for the share of right tokens it is +0.054 (the arms move
separately, and the difference keeps its sign), for the advantage it is −0.325 (the arms move **in antiphase**, which
inflates the spread of the difference).

## What this gives back to the thread

Experiment 139 cancelled the conclusion of experiment 138 that a grain size of five is better than a grain size of twenty, as
not backed by one point of the advantage. **The new yardstick gives the same verdict at 117 stopping
points of 121** with an average difference of +0.097 of the share of right tokens, that is, about two tokens
of twenty two.

This is **not a proof that experiment 138 was right**: that conclusion was made with an unfit yardstick and remains
withdrawn. This is an independent confirmation of the same order by another quantity whose verdict
is reproduced at almost all stopping points.

The other comparisons cancelled by experiment 139 are **not restored** by this run: each of
them needs its own recalculation by the discrete quantity, and there are no data for them: the previous runs did not record
the share of right tokens on the held-out pairs.

## The score of the predictions

The main prediction is refuted in the first part of three; the second and the third came true.

The rivals: the first (the quantity degenerated) is refuted; **the second came true as literally worded**, "the spread of the share
of right tokens is not less than one fifth of the spread of the advantage", but its own conclusion "not one of
the three ways gives a yardstick" **is wrong**: a yardstick for a comparison was found. I worded this rival
just as badly as the prediction, having confused the stability of the level with fitness. The third
(the verdict is not consistent) is refuted. The fourth (the instrument is broken or passes were added)
is refuted.

The count of the thread: 131, zero of five; 132, 134, 135, 136, refuted; 133, came true, but the cause
was found by reading the code; 137, refuted by the rule; 138, 139, came true; 140, 141,
refuted. **Three hits of eleven.**

## What is next

**The nearest step is not a new run but a recalculation.** The discrete quantity has to be recorded for those
settings that the thread has already compared, and the consistency of the difference has to be checked for each pair
of arms. Only after this can one say which of the conclusions cancelled by experiment 139 are restorable.

**The second step is to check the yardstick itself on a case that is known for certain.** A high consistency
of the verdict does not mean that the verdict is right: a yardstick can be consistently wrong. What is needed is a case where
the right answer is known in advance.

This is the assignment for the next experiments and not conclusions of this one.

## The limitations of this run

1. **The consistency of the verdict is checked on one pair of arms**, a grain size of five against twenty.
   It is not carried over to other comparisons.
2. **A high consistency does not mean correctness.** A yardstick can consistently give a wrong
   verdict; this is a separate question that was not checked here.
3. **This yardstick does not give the size of the effect:** the ratio of the spread of the difference to its size is 2.77.
4. **The separate pairs diverge:** one of the five gives the opposite verdict. The consistency is
   a property of the average over five and not of each pair.
5. **The share of right tokens is taken with a forced feed of the right prefix.** Free
   generation was not measured.
6. **The five pairs were written by the author of the experiment** and differ only in names; one ability, the rule
   of the sign.
7. **The stopping points are 290…410**, two grain sizes, one length of the interval of 23, one training rate.
8. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
9. This is a diagnostic instrument. The product code did not change, the cards and the results of other experiments
   did not change, the file of the source data did not change.

## The cost of the run

The acquisition is 60 updates. Two arms of 410 lessons each (820 training updates), 2 correcting
preference steps, **14 814 measuring passes, exactly as many as in experiment 140**.

**The time is 2 hours 6 minutes 3 seconds (from 00:42:52 to 02:48:55) with a declared budget of 110–150
minutes. The run fitted into the budget.** The way of estimating "take a direct timing of a run with the same
load" worked for the second time in a row; the recalculation by the volume of work failed four times out of six.
