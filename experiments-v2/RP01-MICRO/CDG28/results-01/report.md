# Experiment 102: the sign is refuted in a decisive way: the answer was spoiled for 22 lessons in a row, and the loss on the right text stayed all this time in the band "everything is fine"

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: of six declared numbers one was confirmed. But the main
question received a decisive answer, and exactly according to the criterion written in the card in advance.

The raw files: [the summary](n63c-probe.json),
[a density of one to one](A_density_one_to_one/dose-curve.json),
[a density of one to two](B_density_one_to_two/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-ALARM-BAND-DENSITY-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-ALARM-BAND-DENSITY-01.md).

## Both built-in checks are passed

**The first.** All hundred and ten lessons of the arm "one to one" matched the arm "a solid portion"
of experiment 101: 1540 values are compared, zero divergences. The thirty-first exact
reproduction in a row.

**The second.** The first eighty lessons of both arms matched each other: 1120 values are compared,
zero divergences.

## The main thing: 1 hit of 22

The card required counting the share of hits **only** over the lessons where there are fewer than 22 characters of the answer
and declared: below 40 per cent the sign must be thrown out and not repaired by thresholds.

| Measurement | Declared | Actual |
|---|---|---:|
| lessons with fewer than 22 characters | — | **22** |
| hits on them | 40…75 % | **1 = 4.5 %** |
| errors "promised more characters than there are" | prevail | **21 of 21** |
| errors "a false alarm" | — | **0** |

Four and a half per cent against the declared lower bound of forty. **The sign
is refuted by the card's own criterion.**

The prediction about the direction of the error was confirmed completely: the sign errs **only in one
direction: it misses the spoiling**. Not a single false alarm over the whole run.

## Why it misses: it is blind exactly where it is needed

The answer in the arm "one to two" held at 21 characters **for 22 lessons in a row**, from the 85th to the 115th. This is
what the loss on the right text showed at this time:

| Quantity | Value |
|---|---:|
| the loss on the right text at these 22 lessons | **0.6393 … 0.8425** |
| of them **below 0.82**, that is in the band of a guaranteed 22 characters | **21 of 22** |
| the peak of the loss over the whole run | **0.8441** |

That is, the answer was spoiled almost over the whole length, and the loss was almost all this time
showing "everything is fine". The point is not a poor calibration of the thresholds: **in the area where
the spoiling of the answer begins the loss simply does not change noticeably.** There is nowhere to shift the thresholds:
the values 0.64 and 0.84 occur both with 22 characters and with 21.

Experiment 101 found one counterexample and proved that the sign is insufficient. Experiment 102 found twenty-two
and showed that it is also useless.

## The repair of the schedule worked only halfway, and this turned out unimportant

Experiment 101 named its failure and its repair: the step of four is too soft, a step of two is needed. The step
is decreased. The result:

| What was promised | Actual |
|---|---|
| not fewer than 8 lessons in the area 0.82…1.30 | **2 lessons** |
| the peak of the loss 0.95…1.10 | **0.8441** |

The repair gave an accumulation three times stronger than before (the loss on the correcting lessons inside the window
grew from 0.009 to 0.025) but still did not reach the alarming area.

However, this **did not influence** the main question, and this is the point. The answer was spoiled **without**
the loss entering the alarming area. There is no reason to populate the area any more: it turned out that
the spoiling of the answer happens to the left of it.

## The curve of the density: any dilution gives almost the whole benefit

| The density of the ten spoiled lessons | Pit | The peak of the loss | The minimum of characters |
|---|---:|---:|---:|
| **one to one** (in a row) | **1.4316** | 1.1970 | **20** |
| **one to two** | **0.9554** | 0.8441 | 21 |
| **one to four** | **0.8875** | 0.7600 | 21 |

The curve is sharply nonlinear. The solid portion stands apart: a twofold dilution removes **87 %**
of the whole difference between the solid one and the one thinned four times. Further thinning adds little.

My prediction of the pit in the band 1.05…1.20 **did not come true**: the actual value is 0.9554, below both schemes
of the recomputation. I assumed that the damage changes smoothly between the measured points; in reality what decided
was the very presence of at least one correcting lesson between the spoiled ones.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| lessons in the area 0.82…1.30 | at least 8 | **2** | a miss |
| the peak of the loss on the right text | 0.95…1.10 | **0.8441** | a miss |
| the pit at the end of the window | 1.05…1.20 | **0.9554** | a miss |
| the minimum of characters | 20 | **21** | a miss |
| the share of hits on the informative lessons | 40…75 % | **4.5 %** | a miss, below the rejection threshold |
| the direction of the error | missed spoiling prevails | **21 of 21** | **a hit** |

Five misses of six, and all five in one direction: I overestimated how strongly
a thinned portion spoils the model. The only hit is the direction of the error of the sign.

## What follows from here for the product

1. **The loss on the right text must not be used as an alarm signal.** It misses
   the spoiling in 21 cases of 22 and does not give a single false alarm, that is it is silent exactly when
   it is needed.
2. **We have no cheap indirect sign of the quality of the answer.** The advantage deceives in both
   directions (experiments 99, 100, 101), the loss on the right text is blind (this experiment). What remains is
   to measure the answer directly.
3. **A direct measurement of the answer is cheaper than it seems.** The right characters of the answer are counted by the same
   pass as the loss; no separate expensive check is required. The thread measured them all
   the time and looked in the wrong place.
4. **Diluting a stream of bad documents is the most profitable measure of those found.** One
   correcting document between two bad ones removes 87 per cent of the difference between a solid
   stream and one thinned four times. Thinning further is almost useless.
5. **A solid stream of bad documents is qualitatively more dangerous than a diluted one** and not simply
   quantitatively: only it dropped the answer to 20 characters and only it led the advantage into minus.

## The limits

1. **One run per arm.**
2. **Twenty-two informative lessons are one episode of a spoiling** and not twenty-two
   independent observations: they go in a row and are strongly connected. The share of 4.5 per cent proves
   the blindness of the sign in this episode and does not measure it exactly.
3. **The alarming area is still not populated.** No experiment checked the thresholds above 0.85; their
   status stays retrospective. But the practical need for them fell away: the spoiling of the answer
   begins to the left.
4. **Three points of the density are three points.** The conclusion "87 per cent of the benefit comes from the first
   dilution" rests on them and does not check intermediate values.
5. **There is one rate, `3e-3`;** one affected row, `Abs`. Experiments 87 and 97–99 showed that
   the numbers are tied to the row and to the rate.
6. **The right characters of the answer are counted with a supplied continuation**, not with a free
   generation. This is a measure of holding the right text and not a full check of the quality of the answer.
7. **The arms are of different length** (110 and 120 lessons); the comparisons are made at the marks of the schedule.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1894 diagnostic passes, 2 preference
steps, 230 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1369.0 seconds.

> A correction of 24.10.2026 (the executor), on the same day: the section "Why it misses"
> says that the answer held at 21 characters "for 22 lessons in a row, from the 85th to the 115th". The words
> "in a row" are wrong, and I correct them. There really are 22 lessons with an incomplete answer, but
> only fifteen of them go in a continuous series, lessons 101–115, already during the repair.
> From the 85th to the 100th the answer **flickered** in time with the schedule: 21 characters at a spoiled lesson, 22 at
> the next correcting one (lessons 85, 87, 93, 94, 95, 97, 99). All other numbers of the section
> are right: 22 lessons with an incomplete answer, the band of the loss 0.6393…0.8425, 21 of 22 below 0.82,
> the share of hits 1 of 22. The conclusion about the blindness of the sign does not change from the correction and is even
> strengthened: the sign notices neither the flickering in the window nor the fifteen lessons in a row during
> the repair. It is separately worth noting what the original text did not name: during the repair
> the answer stayed incomplete for fifteen lessons, while after a solid portion it
> recovered in three. A diluted spoiling takes longer to repair than a concentrated one: this is
> a reservation to the conclusion about the benefit of dilution, and it is checked by a separate experiment.

> A note of 24.10.2026 (the executor), after experiment 103: the advice "dilute a stream of bad
> documents" from the section about the curve of the density **receives a serious reservation**. Experiment 103
> extended the repair from twenty lessons to sixty and showed: a solid portion is won back
> by 92.4 % (the end is +0.8475 with a pit of 1.4316), and a diluted one only by 40.1 % (the end is
> +0.3837 with a pit of 0.9554). The diluted arm reaches a plateau at about +0.39 by the third
> ten of the lessons of repair and goes back from the fourth. The arm that got one and a half
> times less damage ends 0.46 lower. Dilution, thus, trades
> a short deep wound for a shallow but almost irremovable one. The numbers of this report are right;
> the conclusion for the product changes: the choice between a solid and a diluted stream is a choice
> between a failure of quality for a time and a ceiling of quality forever. The original text is kept.
