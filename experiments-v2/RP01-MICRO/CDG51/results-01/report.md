# Experiment 125: the break is clamped between thirty and forty lessons, and before it there is a plateau without a slope

25 October 2026. The node `CDG51`, the card `COLLISION-REPAIR-FOREIGN-TAIL-MIDDLE-01`, recorded
before the run. The run took 21 minutes 28 seconds, 3734 forward passes, 460 steps of further training,
an acquisition of 60 updates to 22 characters of 23, there is no exact match.

## What was checked

Experiment 124 found a break: with an age of the close practice of ten lessons the transfer of the repair to the neighbouring
row equals +0.143430, with forty +0.001860. Nothing was measured between these points.
This experiment put two new points inside the interval, twenty and thirty lessons, with
a completely identical composition of the arms.

| Arm | Foreign before the practice | Close practice | Foreign tail | Window | Repair | Total |
|---|---:|---:|---:|---:|---:|---:|
| A, a tail of twenty | 80 | 10 | **20** | 60 | 60 | 230 |
| B, a tail of thirty | 70 | 10 | **30** | 60 | 60 | 230 |

The only differing sign is the age of the last close practice before the breakage.

## The check of the composition, before any conclusions

It agreed completely. In arm A: 80 lessons of the foreign far row, 10 lessons of the nearest outside
row, 20 lessons of the foreign tail, in the window 15 spoiled and 15 correcting of each of the two
rows, 60 lessons of repair. In arm B: 70 + 10 + 30 and the same window and the same repair. In both arms
exactly 100 foreign lessons and exactly 10 lessons of the neighbouring row. There is not a single one of the filler,
and not a single slow lesson.

## The built-in checks: a bitwise match

The first 80 lessons of arm A agreed with the first 80 lessons of the arm "a tail of ten" of experiment 124: 1120
values, zero divergences. The first 70 lessons of arm B agreed with arm A: 980 values,
zero divergences. At lesson 60 all four arms of experiments 124 and 125 showed exactly one and the same:
the advantage of the repairing row +0.185954, of the neighbouring one −0.051403, of the damaged one −0.053608, of the foreign one +0.612843,
the answer 11 characters of 23, precisely as declared in advance. Lesson 81 diverged, as was
required: in arm A it is still a close practice, in arm B already the foreign tail.

## The main yardstick: both points are high, and the order is the reverse of the expected one

| The age of the close practice | The rise of the damaged row over the repair |
|---|---:|
| 0 lessons (four models) | +0.091929 … +0.120240 |
| 10 lessons | +0.143430 |
| **20 lessons (this is arm A)** | **+0.122512** |
| **30 lessons (this is arm B)** | **+0.150735** |
| 40 lessons | +0.001860 |
| 100 lessons | +0.002593 and +0.028757 |

The main prediction was: a monotonic decrease, twenty lessons +0.055…+0.105, thirty lessons
+0.010…+0.055, a gap not less than 0.025 in favour of twenty. **Refuted on all parts.** Both
arms are above their bands, the gap equals −0.028222, that is thirty lessons gave more than
twenty, and thirty lessons gave more than the measured peak at ten.

But two rival predictions came true at once, and they do not contradict each other. The second
rival one, **a late break**: both arms are not lower than +0.100 and diverge by less than 0.030,
came true exactly (+0.122512 and +0.150735, a gap of 0.028222 with a threshold of 0.030). The third rival one,
**non-monotonicity**: any arm exceeds +0.143430 or the order turns over by more than
0.015, came true twice (+0.150735 is above the peak, and arm B is above arm A by 0.028222).

## Where the break really is

It is clamped between thirty and forty lessons: **+0.150735 at thirty against +0.001860 at
forty, a fall of eighty-one times over ten lessons.** This is the narrowest
localization over the whole thread: before, the break was known with a precision of the interval 10…40, now
of the interval 30…40.

Before the break there is no slope at all. Four measured points from zero to thirty lessons of age give
+0.092, +0.143, +0.123, +0.151: this is a band about 0.06 wide without any direction.
An honest reading: inside the first three tens of lessons the age of the practice does **not govern** the transfer;
further the break goes. Formally the third rival prediction about non-monotonicity came true by
the letter, but the spread inside the plateau (0.028 between twenty and thirty) is comparable with the spread
of the plateau itself, and there is one run per arm. Therefore "thirty is better than ten" must not be claimed;
one may claim only "from zero to thirty a plateau, after thirty a break".

## The visible state did not predict the transfer again, but from the other side

In experiment 124 the arms entered the window with a huge difference (0.165367) and left almost identical
(0.001282), and the transfer diverged seventy-seven times. Here everything is the other way round: the arms entered the window
almost identical (**0.015032**) and left with a large difference (**0.078149**), and the transfer
diverged by only 0.028. For two experiments in a row the relation "entry, exit, transfer" turns out
different, and not once did the visible advantage of the damaged row predict how much the repair of the neighbour
would transfer to it.

A separate detail: arm B left the window at **−0.072143**, the lowest exit of
thirteen measured models, the former minimum was −0.044462. And exactly this arm gave the
largest transfer in the experiment. The prediction about an exit in the band −0.05…+0.03 is refuted for arm B.

## What the tail does to the close practice

| Lesson | Arm A: neighbouring / foreign | Arm B: neighbouring / foreign |
|---|---|---|
| 80 | −0,005295 / +0,627145 | +0,428905 / +0,536901 |
| 90 | +0,440318 / +0,504637 | +0,155467 / +0,695108 |
| 100 | +0,245687 / +0,702582 | +0,146896 / +0,513131 |
| 110 | +0,118460 / +0,630176 | +0,109154 / +0,592779 |

The neighbouring row rises on the lessons of practice to about +0.43…+0.44 in both arms, and then
the tail eats it: by lesson 110 +0.118 and +0.109 remain. It is curious that by the end of the tail both arms
come almost to one point on the neighbouring row, although the tails are of different length. The prediction that
at lesson 110 the neighbouring row would be in the band +0.22…+0.36 in arm A and +0.15…+0.28 in arm B
is refuted: both are lower. The prediction about the order of the foreign row (higher in arm B) is refuted too:
arm A turned out higher (+0.630176 against +0.592779).

## The repair of the repairing row worked in both arms

Arm A: a gain of +0.496164, the final level **+0.468592**, 22 characters of 23. Arm B: a gain
of +0.497194, the final level **+0.435866**, but **21 characters of 23**. The levels are inside the declared
band +0.36…+0.51, that is stable for the thirteenth and the fourteenth time in a row; but the prediction
"22 characters of 23 in both arms" is refuted for arm B. This is the second case over the whole thread when
the repairing row ends at 21 characters (the first was in experiment 117).

## The form of the repair: both arms grow to the end

| Model | The first 10 lessons | The next 50 |
|---|---:|---:|
| A tail of 10 | +0.103463 | +0.039966 |
| **A tail of 20** | **+0.070943** | **+0.051569** |
| **A tail of 30** | **+0.088767** | **+0.061967** |
| A tail of 40 | +0.066542 | **−0.064682** |

In experiment 124 it was visible that with an old practice a continuation of the repair already spoils the neighbour
(−0.064682). There is nothing of this here: both arms grow in the late part too, and the arm with a tail
of thirty grows faster than all late stretches of the thread. The prediction about the form is refuted in both
parts: the front splash in arm A is below the declared band, the late stretch in both arms is above it.

## The board of the predictions

| Prediction | Declared | Fact | Outcome |
|---|---|---|---|
| The main one: a monotonic decrease, A +0.055…+0.105, B +0.010…+0.055, a gap ≥0.025 in favour of A | a decrease | +0.122512 and +0.150735, a gap of −0.028222 | **refuted** |
| Rival 1: an early break, both ≤+0.030 | — | both above +0.12 | refuted |
| Rival 2: a late break, both ≥+0.100, a gap <0.030 | — | +0.122512, +0.150735, a gap of 0.028222 | **came true** |
| Rival 3: non-monotonicity, exceeding +0.143430 or a turnover of the order >0.015 | — | +0.150735 and a turnover by 0.028222 | **came true** |
| The second: the built-in checks, 1120 and 980 values, lesson 60 exactly, lesson 81 differs | exact numbers | 0 divergences, all values of lesson 60 matched, lesson 81 diverged | **came true exactly** |
| The third: lesson 110 between the ends of the interval, 8 bands and 2 orders | 8 bands | 4 bands inside, 4 outside; the order of the neighbouring one came true, the order of the foreign one is refuted | partly |
| The fourth: the damaged row at 110 is higher in arm B by not less than 0.02 | ≥0.02 | higher by 0.015 | the direction is right, the threshold is refuted |
| The fifth: an exit from the window of −0.05…+0.03 in both | a band | A +0.006006 inside, B −0.072143 outside | refuted for B |
| The sixth: Abs +0.36…+0.51 with 22 of 23 in both | a band and characters | the levels are inside, B gave 21 of 23 | partly |
| The seventh: the front splash A +0.075…+0.105, B +0.060…+0.090, A ≥ B; the late A −0.020…+0.030, B −0.060…+0.000 | bands | A +0.070943, B +0.088767, A < B; the late +0.051569 and +0.061967 | refuted |
| The eighth: the foreign row at the end A +0.29…+0.35, B +0.32…+0.39, B > A | bands | +0.393447 and +0.529767, B > A | the bands are refuted, the order came true |

Of eleven declared predictions three came true completely, two partly, six
are refuted. This is the third experiment in a row where the main prediction did not come true, and the card
warned about this in advance.

## Conclusions

1. **The break is localized to ten lessons.** It lies between thirty and forty lessons of age
   of the close practice: +0.150735 against +0.001860, a fall of eighty-one times.
2. **Before the break there is no slope.** Four points from zero to thirty lessons lie in the band
   +0.092…+0.151 without a direction. The age inside the first three tens of lessons does not
   govern the transfer; what governs is only whether the threshold is crossed.
3. **The former explanation "the fresher the practice, the better the transfer" is cancelled.** It is replaced
   by a threshold one: the practice works while there are fewer than about three tens
   of lessons between it and the breakage, and stops working almost completely right beyond this threshold.
4. **The visible state does not predict the transfer for the second experiment in a row, but now with the opposite
   relation of the entry and the exit.** The lowest exit from the window over the whole thread (−0.072143) gave the
   largest transfer of this experiment.
5. **The spoiling of the neighbour by a late repair is not a property of a long tail as such.** With
   a tail of forty the late stretch fell by −0.064682, with tails of twenty and thirty it grows
   by +0.051569 and +0.061967. So the fall in experiment 124 is connected with the threshold being already passed
   and not with the length of the tail by itself.

## A new open question

The threshold is named with a precision of ten lessons, but its nature is unknown. Two explanations give
different practical rules. The first: the threshold is tied to **the number of foreign lessons after the practice**;
then it will not shift, however many lessons there were before the practice. The second: the threshold is tied to **the share**
of foreign lessons in the tail relative to the whole stretch before the window; then with a shorter run
it will shift proportionally.

The next step distinguishes them by one run with the same total length: both arms receive a tail of
thirty-five lessons, that is inside the found interval, but a different number of foreign lessons before
the close practice, say thirty-five against sixty-five, with the composition completed by lessons
of the neighbouring row. If the threshold is tied to the number of lessons of the tail, the arms will match; if to the share,
they will diverge.

## The limits

One run per arm, there is no statistical error. The spread inside the plateau (0.028 between twenty and
thirty lessons) is comparable with the difference between the arms, so the order of the points inside the plateau is not
claimed: only the plateau itself and the break itself are claimed. Neither arm repeats a former
run whole, so the built-in check covers only the common beginning of the run, 80 and 70
lessons, and does not cover the behaviour after the beginning of the close practice. The points "a hundred lessons of age"
are taken from experiments 119 and 120, where the close practice was the own row in a dose of 80 lessons and not ten
lessons of the neighbouring one. The row Magnitude is not a clean held-out measure: it is taught directly. The foreign
row is one concrete row, the farthest one, Negate; it receives lessons in both arms and is not
an untouched control. One form of the mistake, a swap of the branches. The rate of all lessons is one,
`3e-3`; preference steps are not used. The numbers refer to these rows and this rate,
only the sign transfers. The node records the right characters of the answer only for the repairing row.
The acquisition is common and goes at `3e-3`. The model and the lessons are inherited from experiments 57, 69, 73 and 88.
A transfer to the product is decided by Luba.
