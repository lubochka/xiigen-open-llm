# Experiment 130: the two axes of the interval do not add up; at the middle length the slowing down costs three times as much, and the thread got its worst result

25 October 2026. The node CDG56, the run `results-01`. The card
`COLLISION-REPAIR-SHORT-SLOW-GAP-01` was written **before** the run and did not change.

The instrument worked cleanly: **all three built-in checks agreed, zero divergences**; this is the best
control of the instrument over the whole thread. Of the six parts of the main prediction five were confirmed,
one is refuted, and refuted by a large amount. All four rival predictions are refuted
as well: none of them expected such a result.

## What was checked

Experiment 129 confirmed inside one schedule that the transfer of the repair grows together with the movement
of the weights, and the same run refuted the wide frame "the size of the trainable additions decides the outcome". The two axes
of the thread, the length of the interval between the practice and the breakage and the rate of the lessons of this interval,
were crossed at exactly one point, at the length thirty. The best length of the thread, ten lessons
(+0.171740), had never been slowed down.

Both new arms got one and the same tenth of the rate of the thread on the lessons of the interval;
only the length of the interval differed.

| Arm | Length of the interval | Head of lessons of other rows | Practice | What it is compared with |
|---|---:|---:|---:|---|
| A | 10 | 90 | 10 | experiment 124, an interval of 10 at the rate of the thread, +0.171740 |
| B | 20 | 80 | 10 | experiment 125, an interval of 20 at the rate of the thread, +0.128518 |

## Three built-in checks: all agreed

1. Lessons 1–100 of arm A matched bit for bit with the arm "interval 10" of experiment 124: **1400 values,
   zero divergences**.
2. Lessons 1–90 of arm B matched bit for bit with the arm "interval 20" of experiment 125: **1260 values,
   zero divergences**.
3. Lessons 1–80 of both new arms matched each other bitwise: **1120 values, zero
   divergences**.

The composition of the arms according to the labels matched the declared one character for character: arm A has 90 `pre-far`, 10 `pre-near`,
10 `pre-far-tail-slow`, 15 `stale`, 15 `stale-second`, 15 `corrected-second`, 75 `corrected`,
230 in all; arm B has 80 `pre-far`, 10 `pre-near`, 20 `pre-far-tail-slow` and the same
window and repair labels, 230 in all. Not one `filler-far`, `pre-far-tail` or `pre-gap-own`.

## The main result: the axes do not add up

| Length of the interval | Rate of the thread | One tenth | Price of the slowdown |
|---:|---:|---:|---:|
| 10 | +0,171740 | **+0,066571** | **−0,105169** |
| 20 | +0,128518 | **−0,161950** | **−0,290468** |
| 30 | +0.078592 | −0.019958 (experiment 129) | −0.098550 |

The card predicted a constant shift downwards of approximately 0.0986, the price of the slowing down
measured at the length thirty. At the lengths ten and thirty this estimate is almost exact (−0.105 and
−0.099). **At the length twenty it misses threefold: −0.290.**

Two conclusions follow from this. The first: adding two independent components is not the right model. The length
of the interval and its rate interact strongly. The second: with the slowing down the dependence on the length
stops being monotonic. At the rate of the thread it falls monotonically (10 → 20 → 30 gives +0.172,
+0.129, +0.079). At a tenth it collapses in the middle: +0.067, **−0.162**, −0.020.

## The thread got its worst result

The final level of the damaged row in arm B equals **−0.161950**: twice as bad as the previous
worst result of the thread (−0.082473, experiment 128) and the worst of the eighteen arms recorded.

This is **the second case in the thread when sixty lessons of repair lowered the damaged row and did
not raise it**: the level at the exit from the window is −0.107080, at the end −0.161950, the rise is **−0.054871**.
The first such case was experiment 128 (a rise of −0.079493).

One can also see where the budget of the repair went. The window of the breakage dropped the repairing row `Abs` itself in arm B
much deeper: the bottom of the pit is −0.236109 against −0.082568 in arm A. After the window the repair raised `Abs`
by +0.573583 in arm B against +0.451412 in arm A, and both rows came practically to one
point (+0.372273 against +0.378711, 22 characters of 23 in both). That is, the repair in arm B spent
almost the whole gain on bringing itself back, and nothing was left for the damaged row.

## The count of the predictions: five of six

1. The final level of arm A in the band 0.00…+0.14: **yes**, +0.066571 with a point estimate of
   +0,07.
2. The final level of arm B in the band −0.05…+0.10: **no**, −0.161950. A miss of 0.11 beyond
   the lower boundary of the band.
3. Arm A is above arm B: **yes**, and the difference of +0.228521 is distinguishable with a large margin. But
   a difference of about +0.043 was expected; the actual one is five times larger.
4. Both arms are below their full-rate twins: **yes**.
5. The gain of the length of the exit vector over the interval: arm A +0.024033 in the band +0.008…+0.070:
   **yes**; arm B +0.034784 in the band +0.015…+0.120: **yes**. The length of the exit vector at
   the entry into the window: arm A 7.256765 in the band 7.24…7.31: **yes**; arm B 7.252578 in the band
   7.23…7.34: **yes**; the difference between the arms 0.004186 with a declared threshold of 0.06: **yes**.
6. The advantage of `Magnitude` at the entry into the window: arm A +0.477913 in the band +0.43…+0.49: **yes**;
   arm B +0.406555 in the band +0.33…+0.45: **yes**; arm A is above arm B: **yes**.

The additional declared expectations came true: the repair of the repairing row ended in the band
+0.3655…+0.5051 with 22 characters in both arms; the sum of the three rows that are not repaired is at the end above −0.10 in
both arms (+0.226027 and +0.219898) and is ordered in the same way as the final level.

The rival predictions:

- "only the number of lessons decides, the rate does not matter": **refuted**: both arms are far from
  their full-rate twins;
- "only the movement of the weights decides": **refuted**: the arms differ from each other by
  0.2285 with an almost equal movement (+0.024 and +0.035) and an almost equal size of the additions;
- "the reverse order": **refuted**;
- "the instrument is broken": **refuted**: all three checks are clean, both levels are inside
  −0,25…+0,35.

## The structural prediction was confirmed more strongly than expected

The card predicted that both new arms would come to the entry into the window with a size of the additions within
0.08 of two states already known, and that with a divergence of the outcomes of more than 0.03 the single axis
"the size of the additions" would be refuted for the second time. Both came true, and with an enormous
margin.

| State | Length of the exit vector at the entry into the window | Final `Sign` |
|---|---:|---:|
| experiment 129, an interval of 30 at a tenth | 7.239527 | −0.019958 |
| experiment 123, no interval | 7.243100 | +0.100326 |
| experiment 130, an interval of 20 at a tenth | 7.252578 | **−0.161950** |
| experiment 130, an interval of 10 at a tenth | 7.256765 | **+0.066571** |

The four states fit into a band of **0.017238** in the size of the trainable additions, and their outcomes
diverge by **0.262277**, fifteen times wider. The size of the additions at the entry into the window does not determine
the outcome. This conclusion now rests on four points and not on two, and two of them are new.

## What was checked and does not explain it either

In order not to replace one refuted axis with another, two obvious candidates were checked
on the raw files of twelve different arms:

- **The level of the damaged row at the entry into the window.** The connection with the final level is weak,
  a coefficient of −0.293. Two arms with an almost identical entry level (−0.311893 and −0.310054)
  finish at +0.171740 and +0.066571.
- **The preservation of the practice.** The best outcome of the thread (+0.100326, no interval) has the highest
  advantage of `Magnitude` at the entry into the window (+0.528742), and the worst (−0.161950) has a middle one (+0.406555).
  The preservation of the practice does not determine the outcome.

The depth of the pit of the repairing row inside the window is ordered together with the outcome **inside the family
of slow intervals** (a pit of −0.236109 in the worst arm, −0.040215 in the best one), but it breaks down at
the move to the full-rate arms: the best result of the thread (+0.171740) has the third deepest
pit (−0.153508). This is an observation and not a law, and it is written down here as a hint for
the next run.

## What this means

**The first.** The harm of the interval has no two independent summands. The length and the rate
interact: one and the same slowing down costs 0.105 at a short length, 0.099 at a long one and
0.290 at a middle one. The interval must not be tuned "by two knobs separately".

**The second.** With the slowing down the middle of the range of lengths is dangerous. At full rate the shorter
the interval, the better; at a tenth the shortest interval is still the best, but
the middle one is worse than the long one. The present data have no explanation for this.

**The third.** The quantity that survives the window of the breakage is still not found. Three candidates
are refuted: the size of the trainable additions (four points in a band of 0.017 give a spread of 0.262),
the level of the damaged row at the entry into the window (a connection of −0.293 over twelve arms), the preservation
of the practice.

**The fourth.** A repair can be not simply useless but harmful: in two arms of the thread out of
eighteen, sixty lessons of repair lowered the damaged row below the level from which they
started. Both such cases are arms with a slow interval.

## What remains to be found out

The main question now: why a middle length with the slowing down is worse than a long one. The nearest check is
to set an interval of 15 and of 25 lessons at the same tenth and to see whether this is one outlier point
or a real pit in the middle.

The second question is a guess written down in the card in advance and **not** checked by this run:
both trainers share the state of the optimizer, therefore slow lessons of other rows can litter the moments
of the optimizer with the direction of other rows while hardly moving the weights. This can be checked by an arm where
the slow lessons of the interval go with a separate state of the optimizer; this requires a change of
the instrument, and not only of its settings.

## The limitations of this run

1. **The built-in checks are partial, as was declared.** Lessons 1–100 of
   arm A and 1–90 of arm B out of 230 had to match; they matched. The remaining lessons of each arm are new, and an error
   of the schedule in them is not caught by these checks.
2. **The pit at the middle length rests on a single run.** The difference between the arms, 0.2285, is far above
   the threshold of distinguishability of 0.03 and is interpreted. But the non-monotonic form over three lengths rests
   on three single runs, and until a repetition it is a finding and not a law.
3. **The share of the gain was transferred correctly, the prediction of the outcome was not.** The transfer of the share 0.0496 from the length
   thirty gave expected gains of +0.019 and +0.035 against the actual +0.024 and +0.035. Both are
   inside the bands. So the miss in the outcome of arm B is not explained by an error in the geometry: the entry into
   the window turned out to be exactly as it was expected, and the outcome did not.
4. **The gain is counted from different lessons.** With the length ten the practice ends at lesson 100, with
   the length twenty at lesson 90, with the length thirty at lesson 80. The comparison of the gains between
   the lengths is approximate; the comparison "slow against full-rate at one length" is
   exact.
5. **Not only the length of the interval changes.** Together with it the whole entry into the window changes: the advantages
   of all three rows that are not repaired, the geometry and the state of the optimizer. The run measures the form
   of the dependence and not the cause.
6. **The state of the optimizer is common to the two trainers**, as in experiments 119, 128 and 129. This run cannot
   separate the littering of the moments from the movement of the weights.
7. **The row `Magnitude` is not a clean held-out measure**: it is trained on directly in the block
   before the window; here it was used as a measure of the preservation of the practice.
8. **One run per arm.** A difference of less than about 0.03 in the final level is not
   interpreted.
9. All indicators were taken with a forced feeding of the right prefix; free generation was not
   measured.
10. This is a diagnostic instrument. The product code did not change, the cards of other experiments did not
    change.

## The cost of the run

The acquisition of the initial trained state took 60 updates and gave 22 right characters
of the answer out of 23 without a complete match. Then two arms of 230 lessons, one correcting
preference step per arm, 3734 measuring passes, 31 minutes (from 11:17:33 to 11:48:10).
The readings of both arms, the checkpoints and the passport of the experiment lie next to this report.
