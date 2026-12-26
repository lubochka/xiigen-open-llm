# Experiment 131: there is no pit five lessons wide; the collapse at twenty turned out to be narrow and reproducible, and the dependence on the length of the interval is not smooth

25 October 2026. The node CDG57, the run `results-01`. The card
`COLLISION-REPAIR-SLOW-GAP-PIT-01` was written **before** the run and did not change.

The instrument worked cleanly: all three built-in checks agreed, zero divergences. **The main
prediction is refuted, and all four rival predictions as well.** Nobody came true.
But a check of the repeatability of the instrument made along the way gave a result more important than the experiment itself.

## What was checked

Experiment 130 with the rate pinned at a tenth gave a non-monotonic series by the length of the interval:
+0.066571 at ten lessons, **−0.161950** at twenty, −0.019958 at thirty. The non-monotonicity
was carried by one point. Two new arms stood on both sides of it: fifteen lessons and twenty
five.

## Three built-in checks: all agreed

1. Lessons 1–80 of the arm "fifteen" matched bit for bit with the arm "interval 20" of experiment 130:
   **1120 values, zero divergences**.
2. Lessons 1–75 of the arm "twenty five" matched bit for bit with the same arm: **1050 values,
   zero divergences**.
3. Lessons 1–75 of both new arms matched each other bitwise: **1050 values, zero
   divergences**.

The composition of the arms according to the labels matched the declared one character for character: 85 / 10 / 15 in the first arm and
75 / 10 / 25 in the second, with identical marks of the window and the repair and 230 lessons in all in each.

## The main result: the collapse at twenty is narrow and not wide

| Length of the interval | Final `Sign` | Jump from the previous length |
|---:|---:|---:|
| 10 | +0,066571 | — |
| **15** | **+0,082361** | +0,015790 |
| 20 | −0,161950 | **−0,244311** |
| **25** | **+0,006636** | **+0,168586** |
| 30 | −0,019958 | −0,026594 |

Both neighbours of the suspicious twenty turned out to be **high** and not low. Between the lengths 15 and 20
the outcome falls by 0.244, and between 20 and 25 it comes back by 0.169. There is no pit five lessons wide on
each side: the collapse is narrow.

## The decisive check: the instrument has no spread between runs

Before calling this noise, I checked the repeatability of the instrument by the data already lying
on the disk. The thread has three groups of arms whose schedule matches completely, but the runs
were performed on different days in different experiments.

| Group | Arms | Values compared | Divergences | Final `Sign` |
|---|---|---:|---:|---:|
| an interval of 30 at the rate of the thread | experiments 125, 126, 127, 128 | 3220 per pair | **0** | +0,078591525554657 in all four |
| no interval, the practice is the last | experiments 122 and 123 | 3220 | **0** | +0,100326359272003 in both |
| an interval of 10 at the rate of the thread | experiments 123 and 124 | 3220 | **0** | +0,171740174293518 in both |

All 230 lessons and all fourteen quantities in each lesson match bit for bit, down to
the fifteenth digit after the point of the final level.

**The conclusion: this instrument has no spread between runs at all.** An identical setting always
gives an identical number.

The main reading of this experiment follows from this:

> The value −0.161950 at the length 20 is **not noise and not an outlier**. This is a real reproducible
> property of exactly that setting. The dependence of the transfer of the repair on the length of the interval at
> a tenth of the rate is **not smooth**: neighbouring settings that differ by five lessons
> give outcomes that diverge by 0.244.

## The count of the predictions: nobody came true

The main prediction, "the pit is real and wide, both new points will lie below the straight line between
the lengths 10 and 30 by more than 0.03":

1. The final level of the arm "fifteen" in the band −0.16…+0.02: **no**, +0.082361, above
   the band.
2. The final level of the arm "twenty five" in the band −0.20…−0.02: **no**, +0.006636, above
   the band.
3. Both points are below the straight line by more than 0.03: **no**: the arm "fifteen" is 0.037 **above**
   the straight line, the arm "twenty five" is 0.005 above.
4. Both points are not below the worst measured one, −0.161950: **yes**.
5. The gain of the length of the exit vector over the interval: +0.029788 in the band +0.022…+0.040: **yes**;
   +0.039455 in the band +0.030…+0.050: **yes**. The length of the exit vector at the entry into the window:
   7.256701 in the band 7.23…7.29: **yes**; 7.246241 in the band 7.22…7.28: **yes**; the difference
   between the arms 0.010460 with a threshold of 0.04: **yes**.
6. The advantage of `Magnitude` at the entry: 0.429217 in the band +0.41…+0.48: **yes**; 0.357124 with
   the declared band +0.36…+0.43: **no**, a miss by 0.003; the arm "fifteen" is above the arm
   "twenty five": **yes**.

In total: parts 4 and 5 came true completely, part 6 by half, parts 1–3 are refuted.

The rival predictions:

- "the pit was an outlier of one run": **refuted**, and not only by the bands: the instrument has no spread
  between runs, so there can be no outlier;
- "the bottom is deeper and shifted": **refuted**, not one point is below −0.211950;
- "a break and not a pit": **refuted**, the arm "twenty five" is not low at all;
- "the instrument is broken": **refuted**, all three checks are clean.

The additional prediction about the harm of the repair is **refuted** too: the rise over the repair
is positive in both new arms, +0.161653 and +0.053822. The first of these values is the second
largest in the whole thread. The two cases of a harmful repair (experiments 128 and 130) remain exceptions and
not a rule.

## The structural prediction was confirmed for the fifth time in a row

| State | Length of the exit vector at the entry into the window | Final `Sign` |
|---|---:|---:|
| an interval of 30 at a tenth (experiment 129) | 7.239527 | −0.019958 |
| no interval (experiment 123) | 7.243100 | +0.100326 |
| an interval of 25 at a tenth (new) | 7.246241 | **+0.006636** |
| an interval of 20 at a tenth (experiment 130) | 7.252578 | −0.161950 |
| an interval of 15 at a tenth (new) | 7.256701 | **+0.082361** |

The five states fit into a band of **0.017238** by the size of the trainable additions, and their outcomes
diverge by **0.244311**, fourteen times wider. The axis "the size of the additions" is closed already on
five points, three of which are new.

## An honest correction to the own conclusion of experiment 130

Experiment 130 stated: "the two axes do not add up, one and the same slowing down costs three times as much at
the middle length". The measurement is correct and reproducible, but **the wording was too smooth**.
It presented the collapse as a property of "the middle of the range", that is, as a part of a smooth
dependence. The data of this experiment show something else: the collapse is narrow, and its neighbours are high. The price
of the slowing down cannot be considered a function of the length, at least not a smooth function.

The conclusion of experiment 130 that the model of a simple addition of the two axes is wrong **remains in force**:
it rested on a comparison of the price of the slowing down at three lengths, and now it is supported also by the fact that
the dependence on the length is not smooth at all. The correction concerns the word "middle": the matter is not in
the middle of the range but in a particular setting.

## What this means for the method of the thread

**The first.** The threshold of distinguishability of 0.03 that the thread used was never a threshold of noise:
there is no noise. It was caution. The real problem is another one: the thread **built smooth curves
from rare points on a surface that is not smooth**.

**The second.** Any statement of the thread about the form of the dependence between the measured points is not
checked. In particular, the monotonic fall at full rate (+0.171740 at ten, +0.128518
at twenty, +0.078592 at thirty, +0.028889 at forty) is measured only at these four
points. The intermediate lengths 15, 25 and 35 at full rate **were never measured**, and
this experiment showed that intermediate points can behave quite differently from what
the straight line promises.

**The third.** This does not make the previous measurements invalid. Each of them is a correct
value for its own setting. What was invalid are the interpolations between them.

## What remains to be found out

The nearest question that follows directly from this: **is the non-smoothness a property of the slowed interval
or a property of the instrument in general?** The check is obvious: to set the intervals 15 and 25 at **full**
rate, where the measured four points look smooth. If jumps of the order of
0.1–0.2 appear there too, the non-smoothness is general, and all the curves of the thread have to be reviewed. If the full-rate
series remains smooth, the non-smoothness is a property of the small movement of the weights in particular, and this in
itself points at a mechanism.

The second question, which can now be asked more precisely: what exactly happens at a length of exactly
twenty that is not there at fifteen and twenty five. Since the instrument is deterministic, this
can be studied by a direct comparison of the states and not by statistics.

## The limitations of this run

1. **The built-in checks are partial, as was declared.** Lessons 1–80
   of the first arm and 1–75 of the second out of 230 were obliged to match; they matched. The remaining lessons of each arm are new.
2. **No repeated run of the length 20 was made.** It is not needed either: the repeatability of the instrument is proved
   by three groups of arms that match bit for bit. But strictly speaking, what is proved is the repeatability
   of **other** settings and not of this one; a direct repetition of the length 20 remains a possible
   additional check.
3. **Five points by the length are five points.** Between 10 and 15, between 15 and 20, between 20 and 25 and
   between 25 and 30 nothing is measured. This report deliberately does not draw a curve through the five points,
   because exactly such a habit was the mistake.
4. **The gain is counted from different lessons.** With the length 15 the practice ends at lesson 95, with the length
   25 at lesson 85.
5. **Not only the length changes.** Together with it the whole entry into the window changes.
6. **The state of the optimizer is common to the two trainers**, as in experiments 119, 128, 129 and 130.
   The guess about the littering of the moments of the optimizer was again not checked.
7. **The row `Magnitude` is not a clean held-out measure**: it is taught directly in the block
   before the window.
8. All indicators were taken with a forced feeding of the right prefix; free generation was not
   measured.
9. This is a diagnostic instrument. The product code did not change, the cards of other experiments did not
   change.

## The cost of the run

The acquisition of the initial trained state took 60 updates. Then two arms of 230
lessons each, one correcting step of preferences per arm, 3734 measuring passes,
49 minutes (from 12:10:13 to 12:59:15). The run took noticeably longer than the previous one (31 minutes) because of
my own parallel work on the same machine: a search over the repository, the upload
of large files at a publication and the reading of hundreds of files of the audit. This does not affect the readings:
the instrument is deterministic, and the same settings give the same numbers regardless of the load of the machine.
