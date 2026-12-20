# Experiment 97: at a rate ten times lower the row **does not go into minus at all**: the crossing of zero turned out to be a property of an overstated rate and not of the collision of versions

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_REFUTED`: the quantitative part of the prediction was confirmed,
the qualitative one **is refuted**, and this is the very outcome that I named in advance the most important
reservation to the whole thread.

The raw files: [the summary](n63c-probe.json),
[the lessons at 3e-3](A_rate_high/dose-curve.json),
[the lessons at 3e-4](B_rate_low/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-LESSON-RATE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-LESSON-RATE-01.md).

## The built-in check is passed

All hundred lessons of arm A matched the arm "a narrow recovery" of experiment 93 **byte for byte over all
eleven fields**. The twenty-sixth exact reproduction in a row.

## The main thing: there is no crossing of zero

| Key point | A: the lessons at 3e-3 | B: the lessons at 3e-4 |
|---|---:|---:|
| before the portion (lesson 80) | +0.9558 | **+0.9433** |
| **the bottom after the portion (lesson 90)** | **−0.4759** | **+0.1810** |
| after ten corrections | +0.5087 | +0.1723 |
| **lessons in minus over the whole run** | **many** | **zero** |

At the lowered rate the affected row **never went into minus**. The same ten
spoiled lessons in a row left it at **+0.1810**: the model kept preferring
the right text.

I predicted that the row would still go into minus. **This is refuted.**

## The quantitative part of the prediction was confirmed

| Quantity | A: 3e-3 | B: 3e-4 | How many times less |
|---|---:|---:|---:|
| the depth of the pit from the level before the portion | 1.4316 | 0.7623 | **1.9** |

The rate fell ten times, and the damage only 1.9 times. I predicted "less than
ten times", and this is right: the damage is **sharply sublinear** in the rate.

It is exactly this sublinearity that makes the conclusion not obvious: the damage only halved, but
this was enough for the qualitative crossing of zero not to take place.

## The second important thing: the training reaches the same level

Before the portion the row stood at **+0.9558** at the high rate and **+0.9433** at the low one,
a difference of **1.3 %**. Eighty lessons at a rate ten times lower brought the row
practically to the same ceiling.

That is, in this setup **a lowered rate costs nothing in the reached level but
buys almost twice the resistance**.

## Third: the recovery does not work at a low rate

| Won back over ten lessons of recovery | A: 3e-3 | B: 3e-4 |
|---|---:|---:|
| the change of the advantage | **+0.9846** | **−0.0087** |

At the lowered rate ten lessons of recovery gave **nothing**, the advantage even
went down slightly. So the symmetry "three lessons down, three lessons up" from experiment 92 is **also
a property of a high rate** and not a general rule.

The picture comes together so: a low rate spoils more slowly **and** repairs more slowly, but
it slows the spoiling down more strongly than the repair, and therefore does not bring it to the crossing of zero.

## What this changes in the conclusions of the whole thread

Forty experiments, from the 57th to the 96th, went at the rate `3e-3`. What stays and what is narrowed:

| A statement of the thread | What about it |
|---|---|
| the damage grows nonlinearly and saturates | **stays**, confirmed at both rates |
| the placement of the contamination is more important than the quantity | **stays**, measured with an unchanged rate |
| a wide repair is better for the set, a narrow one for the affected row | **stays**, this is about the distribution and not about the rate |
| **the model begins to prefer the wrong text** | **is narrowed to the rate 3e-3** |
| **three bad lessons lead the row into minus** | **is narrowed to the rate 3e-3** |
| **the symmetry "three down, three up"** | **is narrowed to the rate 3e-3** |

All numeric quantities of the thread stay true **for their rate** and comparable with
each other, because the rate was one in all experiments. But they must not be carried over to another rate,
exactly as experiment 87 showed that they must not be carried over to another row.

## What follows from here for the product

1. **Lowering the learning rate is the cheapest protection from contamination** of all
   found by the thread: half the damage and the absence of the crossing of zero, with the same
   reached level.
2. **But it also slows the recovery down more strongly** than the spoiling relative to the budget: at
   a low rate ten lessons repaired nothing. The protection is bought at the price of the speed
   of reaction.
3. **The most alarming wordings of the thread refer to an overstated rate.** If in a product
   the training goes at rates closer to the `1e-5` of the card, the picture will be milder than the measured one.
4. **One must check at one's own rate.** This is the second parameter after the row that
   changes the numbers completely.

## The limits

1. **One run per arm.**
2. **Two rates are checked** and not a curve. What happens at the `1e-5` of the card the experiment does not
   say; `3e-4` is still thirty times higher than it.
3. **The acquisition in both arms went at the former rate `3e-3`.** The experiment answers the question
   "how the rate influences the spoiling and the repair" and not "what would happen if the whole model
   were trained more slowly".
4. **The rate of the preference steps did not change** and stays `1e-5`; it cannot be equalized without
   an edit of the product code, see the limits of experiment 95.
5. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row; now
   the rate is added to this.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 98: the limit named here, "what
> happens at the 1e-5 of the card the experiment does not say", **is closed**. At the rate of the card
> the depth of the pit from the same portion was **0.0343** against 0.7623 at 3e-4 and 1.4316 at
> 3e-3, that is 42 times less than in the thread. But the main thing is different: at 1e-5 **not a thing
> happened, nothing at all**: eighty lessons of correction before the portion changed the advantage by minus
> one thousandth, and ten lessons of recovery by minus 0.027. Therefore the right conclusion is not
> "it is safe at the working rate" but "at this rate and this number of lessons neither a
> spoiling nor a training is visible". Recomputed per lesson: 0.143 at 3e-3, 0.076 at 3e-4, 0.0034 at 1e-5;
> to get the same pit at the rate of the card about 420 spoiled
> lessons would be needed. The original text is kept.
