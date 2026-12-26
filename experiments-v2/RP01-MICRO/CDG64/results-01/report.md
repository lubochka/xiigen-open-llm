# Experiment 140: the pairs are independent, as predicted, but averaging over them does not give a fit yardstick: about a thousand pairs would be needed

26 October 2026. The node CDG64, the run `results-01`. The card
[COLLISION-REPAIR-MULTI-PAIR-READOUT-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-MULTI-PAIR-READOUT-01.md)
was written **before** the run and did not change.

**All the built-in checks agreed, including the main one in meaning: the added readings did not disturb
the training.** The main prediction is refuted in one part of three.

The substantive result is harsh: **the mechanism is confirmed, and the mending does not work.** The pairs
are really independent, but averaging over five pairs lowers the spread only to 0.137 and 0.318 with
0.0216 needed. In order to measure what the thread wants to measure, about a thousand pairs would be needed. This
path is closed.

## The built-in checks: all agreed

1. **Lessons 1–410 of the arm "by five"** matched the arm of the same name of experiment 139 on all fourteen
   previous quantities: **5740 values compared, zero divergences**.
2. **Lessons 1–410 of the arm "by twenty"** — the same: **5740 values, zero**.

   These two checks were the main ones in meaning, and they prove an important thing: **eight additional
   readings at each lesson did not change the training by a single bit.** A measurement in this instrument
   really only reads. The most severe of the declared outcomes, "the measurement disturbs
   the training", which called all the runs of the thread into question, is refuted.
3. **The first of the five pairs reproduced the previous reading** at each lesson of both arms: **820
   values, zero divergences**. The new harness is assembled correctly.
4. **The composition of the stretch is the previous one:** 240 lessons of the stretch each, 120 repair lessons and 120 lessons of other rows each, blocks of
   five and of twenty, 48 and 12 blocks, the stretch ends with a repair lesson, five readings at each lesson.

## The mechanism is confirmed: the pairs move separately

The connection of the gains of the five pairs over one lesson, the median by modulus: **0.116** with a grain size of five and
**0.079** with a grain size of twenty. The thresholds of the card are not more than 0.3 for a confirmation, more than 0.5
for a refutation. Of the ten pairwise connections in each arm only one exceeded 0.3 (Sign against
SignOf, +0.383 with a grain size of five).

This **directly confirms the conclusion of experiment 139**: the wandering is a property of a separate pair and not of the state
of the model. Five pairs of one and the same ability move relative to each other almost as
independently as three different rows in experiment 139 (there it was up to 0.108).

The wandering is inherent in each pair and not only in the one that the thread used: the spread over
the stopping points exceeded 0.10 in both arms for **all five of the five** pairs. The previous pair
did not turn out to be atypical here: its spread is 0.74 and 1.04 times the median of the others.

## But the mending does not work

| Pair | Spread with a grain size of 5 | Spread with a grain size of 20 |
|---|---:|---:|
| Sign (the previous one) | 0.249369 | 0.555212 |
| Signum | 0,270466 | 0,721905 |
| Direction | 0,367374 | 0,311841 |
| Polarity | 0,335097 | 0,369605 |
| SignOf | 0,336771 | 0,700364 |
| **average over five** | **0.136591** | **0.317982** |
| median of the separate pairs | 0.335097 | 0.555212 |
| ratio | 0.408 | **0.573** |

The second part of the prediction demanded "less than half" in **both** arms. With a grain size of five
this is fulfilled (0.408), with a grain size of twenty it is not (0.573). Therefore the main prediction
is refuted.

But more important than the formal count is that **not one of these numbers is a fit yardstick**.
What has to be distinguished is **0.0216**. The best that the averaging over five pairs gave is **0.137**, that is,
six times more than needed; with a grain size of twenty it is **0.318**, fifteen times more.

## How many pairs would be needed

If the spread fell as the square root of the number of pairs, and with independent pairs this is the expected law,
then for the needed precision one would need:

- with a grain size of five: 5 × (0.137 / 0.0216)² ≈ **200 pairs**;
- with a grain size of twenty: 5 × (0.318 / 0.0216)² ≈ **1080 pairs**.

The measured series by the number of pairs shows that even this calculation is optimistic:

| Number of pairs | Grain size 5 | Grain size 20 |
|---:|---:|---:|
| 1 | 0,2494 | 0,5552 |
| 2 | 0,1895 | 0,4851 |
| 3 | 0,1996 | 0,3633 |
| 4 | 0,1661 | **0,2551** |
| 5 | 0,1366 | **0,3180** |

The series is **not monotonic**: with a grain size of twenty four pairs give 0.2551, and five give 0.3180, that is,
the fifth pair made the yardstick worse. The spreads of the separate pairs differ threefold (0.31 against 0.72), therefore
the average depends not only on the number of pairs but also on which pairs exactly are taken. This is the same
non-smoothness that the thread finds each time it measures anything with a fine step.

**The conclusion: averaging over pairs is not the way.** Two hundred pairs can still be imagined, a thousand
cannot, and the estimate from below is unreliable because of the non-monotonicity.

## What this means for the thread

Putting experiments 139 and 140 together, we get an exact and unpleasant picture.

**The measured quantity is too noisy for the questions that the thread asks.** The advantage
of the logarithms of the probabilities on one held-out pair wanders by 0.25–0.72 over the stopping points.
Averaging over time gives 0.104 in the best case (a window of one hundred and twenty lessons). Averaging over
five independent pairs gives 0.137. And the thread chases differences of 0.02–0.14.

**Only very large effects are resolvable.** With the best of the available yardsticks only what is larger than
approximately **0.32** can be distinguished reliably. Of everything that the thread has claimed, only the difference on the third row
between the finest alternation and the solid block (0.434) clears this threshold and, at
the very boundary, the difference on the neighbouring row (0.338). Everything else, 0.02…0.14, is not measurable
by the available instrument.

**Two ways remain, and both change not the averaging but the measured quantity itself:**

1. **Count not the advantage but the right tokens.** The discrete quantity "how many tokens of the answer are guessed
   right" behaves noticeably more stably in this instrument: on the trained row it stays at 22 of
   23 in all runs of the thread while the advantage wanders by 0.5. On the held-out pairs it is not
   recorded now, and this is the nearest check.
2. **Chase only large effects** and declare honestly that this
   instrument does not measure differences smaller than 0.32.

A direct check by the next experiment: record for the held-out pairs the share of right tokens along with
the advantage and compare the spread of both quantities over the stopping points. If the discrete quantity
turns out to be stable, the thread will have a yardstick; if not, only the second way remains. This is the
assignment for the next experiment and not a conclusion of this one.

## The score of the predictions

The main prediction was checked in three parts: the first came true (all five pairs wander), the third
came true (the pairs are independent), **the second did not come true** (the averaging did not give the required lowering with
a grain size of twenty). By the rule of the card the prediction is refuted.

The rivals: the first (the pairs move together) is refuted; the second (it helps, but there is no yardstick) as literally worded
did not come true, because its condition was the fulfilment of the second part of the prediction, but **in meaning
it is exactly the one that came true**: the direction is right, five pairs are too few; the third (the previous pair is atypical)
is refuted; the fourth (the instrument is broken or the measurement disturbs the training) is refuted.

The count of the thread by the main predictions: 131, zero of five; 132, 134, 135, 136, refuted;
133, came true, but the cause was found by reading the code before the run; 137, refuted by the rule; 138,
139, came true; 140, refuted. **Three hits of ten.**

## The limitations of this run

1. **Five pairs are just five pairs.** The estimate "about a thousand are needed" was obtained by an extrapolation with the law
   of the square root, and the measured series by the number of pairs is not monotonic, therefore the estimate is unreliable and serves only
   as an argument against this way.
2. **The five pairs were written by me and differ only in the names of the function and the variable.** Pairs
   that differ more strongly could give another result.
3. **Only one ability was checked**, the rule of the sign.
4. **The stopping points are 290…410.**
5. **Two grain sizes: five and twenty.**
6. **The conclusion about the fitness of the threshold 0.32 rests on the spreads in these two arms** and was not
   checked on other settings.
7. **The proposal to count the right tokens is so far not confirmed by anything on the held-out pairs**: it is
   a hypothesis of the next experiment and not a result of this one.
8. **One length of the interval, 23**, one training rate, the full one.
9. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
10. All readings were taken with a forced feeding of the right prefix; free generation was not
    measured.
11. This is a diagnostic instrument. The product code did not change, the cards and the results of other experiments
    did not change, the file of the source data did not change: the five pairs live in the instrument itself.

## The cost of the run

The acquisition is 60 updates. Two arms of 410 lessons each (820 training updates), 2 correcting
preference steps, **14 814 measuring passes** against 6614 in experiment 139.

**The time is 2 hours 7 minutes 20 seconds (from 22:22:53 to 00:30:13) with a declared budget of 60–110
minutes. This exceeds the upper boundary by 17 minutes.** The fourth budget miss out of six
attempts. The cause is named exactly: there are now 2.24 times more measuring passes, and the time
grew 2.6 times; so the measuring takes a larger share of the time than I assumed, and
the recalculation "only a part of the work is doubled" was wrong. For the next card with a measurement
by several pairs: the time grows faster than the number of measuring passes, and the band has to be taken from
a direct timing of this run.
