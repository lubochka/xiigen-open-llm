# Experiment 115: the probe finally took place and showed that the dose of the spoiling does not govern the depth of the pit at all: the pit is gained over the first five pairs of lessons, and a further alternation of spoiling and correction raises the row

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`: the run went through completely, both built-in checks are clean.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: **the main yardstick is for the first time in this line
applicable**, and both my numeric predictions on it missed; the question of the card received
a partial answer, and at the same time the cause of all three former failures was revealed.

The raw files: [the summary](n63c-probe.json),
[a dose of 15 lessons](A_dose_15/dose-curve.json),
[a dose of 5 lessons](B_dose_5/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-RECOVERY-BY-PIT-DEPTH-03](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-RECOVERY-BY-PIT-DEPTH-03.md).

## The first check of the card: the composition of the window from the labels of the lessons

Before any conclusions, as written in the card:

| Arm | Spoiled, for the second row | Correcting, for the same row | Filler | To the first row |
|---|---:|---:|---:|---|
| **A, the full dose** | **15** | **15** | 0 | 15 spoiled, 15 correcting |
| **B, the small dose** | **5** | **5** | **20** | 15 spoiled, 15 correcting |

Exactly what is declared. The ratio of spoiled and correcting ones is one to one in both
arms, the schedule of the first row did not change. The repair named after experiment 114 succeeded:
the structure of the window came out as intended and this time without a side change.

## The pit is positive: the experiment took place

| Arm | The advantage before the window | The advantage at the end of the window | Pit |
|---|---:|---:|---:|
| a dose of 15 | +0.164419 | −0.044101 | **+0.208519** |
| a dose of 5 | +0.164419 | −0.088173 | **+0.252591** |

For the first time in this line (experiments 113, 114 and this one) the spoiling registered in both arms, and
the main yardstick is applicable. The obligation from the card to close the line with a non-positive pit was not
triggered.

**But my zeroth prediction missed, even in direction.** I expected a pit three times shallower, in the band
0.04…0.10. A pit **21 per cent deeper** came out: three times less attention to the second row gave not
a shallower pit but a deeper one.

## The main yardstick: the share won back

| Arm | Pit | The rise over 60 lessons of repair | The share won back |
|---|---:|---:|---:|
| a dose of 15 | 0.208519 | **+0.113648** | **54.5 %** |
| a dose of 5 | 0.252591 | **+0.119629** | **47.4 %** |

I declared a band of 90…250 per cent. It came out 47.4, **a miss**.

The main thing in this table is not the share but the rise: with pits differing by 21 per cent the rises
differ by 5 per cent, that is they are practically the same. The repair of a neighbour gives an almost
constant gain, and the share is this gain divided by the pit.

In order not to take noise for a result, I repeated the computation with averages over ten lessons instead of
single points: the pits 0.202623 and 0.253204, the rises +0.112050 and +0.124392, the shares 55.3 and 49.1
per cent. The conclusions are the same.

## Why the pit did not become shallower: the dose does not govern its depth at all

This is the most valuable thing in the run, and it is measured and not supposed.

Both arms **match byte for byte up to and including lesson 102**; they begin to diverge from lesson
103, where the filler goes in the arm of the small dose. And this is what happens in this common part:

| Moment | The advantage of the second row | What is received by this moment |
|---|---:|---|
| lesson 80 | +0.164419 | the window has not begun yet |
| lesson 100 | **−0.095476** | 5 spoiled and 5 correcting lessons are given to the second row |
| lesson 140, arm A | −0.044101 | 10 more spoiled and 10 correcting are added |
| lesson 140, arm B | −0.088173 | nothing more is given to the second row, 40 lessons passed |

By lesson 100 the pit is already **0.259895**, **deeper than the final pit of either arm**. Further:

* arm A receives ten more spoiled and ten correcting lessons for the same row, and
  the row **rises** by 0.051375;
* arm B receives nothing, and the row rises by 0.007303, that is it almost stands still.

Hence a direct conclusion: **the pit is gained over the first five pairs of lessons, and a further alternation
of spoiling and correction in the ratio of one to one does not deepen the row but slowly raises it.**
The dose of the spoiling in this range is not a lever of the depth of the pit at all.

This explains all three failures of the line at once: in experiments 113, 114 and 115 I turned in three different ways
a quantity that does not govern what I wanted to govern. The difference between the arms here (0.044)
is not a consequence of the dose but a consequence of **where inside the window the last touch of the row happened**:
in arm A the last spoiled and correcting lessons fall on lessons 139 and 140, right at
the measurement; in arm B the last lesson of the row is the hundredth, and then forty lessons go without it.

## A check for noise

The curve inside the window is not monotonic and jerks: the largest jump over one lesson is 0.129147, and
the lowest point falls not on the end of the window but on lesson 96 in arm A (−0.167547) and on lesson 121
in arm B (−0.174778), and in arm B in the middle of the lessons of the filler.

The spread at the measurement itself is smaller: over ten lessons before the end of the window the span is 0.021374 in arm A and
0.013824 in arm B, before the end of the repair 0.001226 and 0.001132. The difference of the pits between the arms
(0.044) exceeds the local spread by a factor of two to three. This is enough to call it a difference and not
enough to build exact numbers on it.

## The fourth row: the third prediction came true, and the oddity of experiment 114 is explained

I expected the unexplained observation of experiment 114 to repeat: the row `Negate`, which is trained
on the right text as the filler, will end **not higher** than the one that is not trained at all.

| Measurement | Arm A, not trained | Arm B, trained 20 times |
|---|---:|---:|
| the rise over 60 lessons of repair (as experiment 114 measured it) | **+0.066977** | **−0.047566** |
| the change over the whole window and the repair, lessons 80→200 | +0.027746 | **+0.627696** |

The prediction came true and at the same time removed the riddle. The oddity was **a consequence of the choice
of the stretch**. At the end of the window the row trained by the filler stands high (+0.412192), and the untrained
one low (−0.302301); over the next sixty lessons the first slides slightly from the height, the second
rises slightly from the bottom. On the stretch "the last sixty lessons" this looks like a paradox,
on the stretch of the whole experiment like a direct and large influence of the training: +0.63 against +0.03.

Experiment 114 did not show this because I looked only at the last sixty lessons.
I added a note to the report of experiment 114.

A side observation: ten lessons of the filler gave +0.595136, twenty +0.627696. Doubling the number of lessons
added five per cent. The same saturation as for the pit, only from the other side.

## The first row

| Arm | The pit of the first row | Rise | End | Right characters |
|---|---:|---:|---:|---:|
| a dose of 15 | 0.078655 | +0.096761 | +0.165503 | 22 of 23 |
| a dose of 5 | 0.135762 | +0.127291 | +0.138926 | 22 of 23 |

Twenty lessons of the filler sank the first row over the window more strongly than ten lessons of the neighbour:
a pit of 0.136 against 0.079. This agrees with the displacement measured by experiment 100. By the end of the repair
both rows give 22 right characters of 23.

## What this means for the conclusion of experiment 112

Experiment 112 compared the share won back for two forms of the mistake: a swap of the branches, 54.5 per cent
with a pit of 0.2085, an absence of the condition, 187.5 per cent with a pit of 0.0313; and concluded that the repair
of a neighbour rolls back a damage of any form, and with an excess.

I promised to **withdraw** this conclusion if the share won back grows with a shallow pit. The experiment did not
create a shallow pit, so the named condition did not occur, and I will not withdraw the conclusion on that ground.

But this run gives something else, and this must be said directly. Inside one form of the mistake the rise is almost
constant: +0.113648 and +0.119629 with pits differing by 21 per cent. In experiment 112 the rise
of the other form was **+0.058685**, half as much. That is, in terms of the size of the repair itself the other form
of the mistake rolled back **twice as weakly**, and the 187 per cent are large only because the pit in
the denominator is small.

Therefore I **downgrade** the wording of experiment 112 and do not withdraw it: as a share of the pit the statement is true and
measured; as the force of the repair it is wrong. This is exactly the rule that I derived after experiment 108:
compare a transfer on the primary quantities and not on a ratio in which two differences cancel each
other. I added a note to the report of experiment 112.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the pit in the arm of the small dose | 0.04…0.10 | **+0.252591** | **a miss, even in direction**: deeper and not shallower |
| the share won back | 90…250 % | **47.4 %** | **a miss** |
| the fourth row will turn out not higher | — | −0.047566 against +0.066977 | **came true** and is explained |

Two of three missed. But unlike experiments 113 and 114, "a miss" is a result here: the probe
took place, the yardstick was applied, and what turned out mistaken was my idea of what sets
the depth of the pit.

## What follows from this

1. **For the thread.** The question of the card received a partial answer: the share won back depends on the depth
   of the pit, and depends almost entirely through the denominator, because the repair gives an almost constant
   gain. It is checked in a narrow band of depths 0.21…0.25; this does not transfer to the band of experiment 112
   (0.03).
2. **The line is closed but for a new reason.** Not because the probe did not take place (it did)
   but because the measured structure of the pit makes a fourth attempt through the dose
   senseless: the dose is not a lever. To get a shallow pit, one must change not the number of lessons but
   something else, for example the force of a lesson or the share of the spoiling inside a pair, and this is already another question and
   another card.
3. **For the product.** One practical observation usable beyond the probe: a damage
   of a neighbouring row is gained very quickly and then almost stops growing, and a repair gives a gain limited
   in size. So the damage is determined mainly by the fact of the spoiling and not by its
   quantity. A transfer to the product is decided by Luba.
4. **For my work.** The rule after experiment 114, "name what the measured thing depends on", I
   followed, and it did not save me, because I named the dependence wrongly. I add to it
   a check: **if a quantity is declared a lever, show on the data of a past run that it is
   one before building an arm on it.** I had had the data for such a check since
   experiment 109.

## The limits

1. **Two points of the depth are checked**, 0.2085 and 0.2526, that is a band 21 per cent wide. About
   shallow pits the experiment still says nothing.
2. **The arms differ not only in the number of lessons** but also in the position of the last touch of the row
   inside the window. The run cannot separate these two influences.
3. **One run per arm.** The difference of the pits exceeds the local spread by a factor of two to three, not more.
4. **There is one form of the mistake**, a swap of the branches.
5. **The node records the right characters of the answer only for the first row.**
6. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

**The built-in checks.** The arm of the full dose matched the arm "a dose of 15" of experiment 114 entirely: 2800
values, zero divergences: **the fiftieth exact reproduction in a row**. The first eighty
lessons of both arms matched each other: 1120 values, zero divergences.

The expense (measured, the field `budget.scoringForwards`): 3254 diagnostic passes, 2 preference
steps, 400 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1281.7 seconds.
