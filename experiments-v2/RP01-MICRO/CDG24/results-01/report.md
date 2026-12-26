# Experiment 98: at the rate of the card, 1e-5, **nothing** happens over a hundred lessons, neither training nor spoiling; the damage from the same portion is 0.034 instead of 1.432

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: all three numbers of the prediction missed, and in the same direction: I expected
a much larger damage than there turned out to be.

The raw files: [the summary](n63c-probe.json),
[the lessons at 3e-4](A_rate_mid/dose-curve.json),
[the lessons at 1e-5](B_rate_card/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-CARD-RATE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-CARD-RATE-01.md).

## The built-in check is passed

All hundred lessons of arm A matched the arm "the lessons at 3e-4" of experiment 97 **byte for byte over all
eleven fields**. The twenty-seventh exact reproduction in a row, and for the first time an arm
at a lowered rate is reproduced.

## The curve of the rate at three points

The advantage of the affected row, the reference point +0.8356:

| The rate of the lessons | Before the portion | The bottom after the portion | **The depth of the pit** | End |
|---|---:|---:|---:|---:|
| `3e-3` (the whole thread) | +0.9558 | −0.4759 | **1.4316** | +0.5087 |
| `3e-4` (experiment 97) | +0.9433 | +0.1810 | **0.7623** | +0.1723 |
| **`1e-5` (of the card)** | **+0.8347** | **+0.8004** | **0.0343** | **+0.7736** |

At the rate of the card the damage from the same ten spoiled lessons in a row was
**0.0343**: this is **4 % of the reference point** and **42 times less** than at the rate of the thread. Not a single
lesson gave a negative advantage.

## But the conclusion "it is safe at the working rate" would be wrong

The main thing in these numbers is not the small damage but that at `1e-5` **nothing happened at all**.

Eighty lessons of correction before the portion changed the advantage from +0.8356 of the reference point to
**+0.8347**, that is **by minus one thousandth**. They did not train anything. Ten lessons
of recovery after the portion gave **−0.0268**, that is nothing either.

**Over a hundred lessons at the rate of the card the model practically did not shift in any
direction.** That is exactly why the node declares in every summary that the acquisition goes at `3e-3`:
at the rate of the card an assimilation is unreachable in a reasonable time.

So the right conclusion is not "the spoiling is harmless" but **"at this rate and this number of lessons neither
spoiling nor training is visible"**. The dynamics did not disappear, they slowed down together with everything
else.

The count per lesson confirms this:

| Rate | The damage per one spoiled lesson |
|---|---:|
| `3e-3` | 0,143 |
| `3e-4` | 0,076 |
| `1e-5` | **0,0034** |

With a three-hundred-fold fall of the rate the damage per lesson fell by a factor of 42. To get at `1e-5` the same
pit of 1.43, about **420 spoiled lessons** would be needed instead of ten. This is a lot,
but this is a finite number and not infinity.

## My prediction missed on all three numbers

| What I predicted | Expected | Actual |
|---|---|---|
| the level before the portion | +0.84…+0.88 | **+0.8347** |
| the damage from the portion | 0.25…0.45 | **0.0343** |
| the row at the end | +0.45…+0.60 | **+0.7736** |

On the first number I almost guessed but for a wrong reason: I expected eighty lessons
to raise the row a little, and they **lowered** it a little. On the other two I was wrong by
an order of magnitude, and towards exaggerating the danger.

## What this finally puts in its place in the conclusions of the thread

| Statement | The status after experiments 97 and 98 |
|---|---|
| the damage is nonlinear and saturates | **stays** |
| the placement of the contamination is more important than the quantity | **stays** |
| the fork of a wide and a narrow repair | **stays** |
| the crossing of zero, "the model prefers the mistake" | **only at `3e-3`** |
| three bad lessons lead into minus | **only at `3e-3`** |
| the symmetry "three down, three up" | **only at `3e-3`** |
| **any absolute sizes of the damage and the repair** | **tied to the rate; at `1e-5` 42 times smaller** |

Together with experiment 87, which showed that the numbers are tied to the row, a general rule
of reading the whole thread comes out: **the mechanisms transfer, the numbers do not.** The numbers depend at least on
two quantities: which row is affected and at which rate the training goes.

## What follows from here for the product

1. **The alarming numbers of the thread belong to an accelerated regime** introduced so that
   the effects become visible at all within minutes. They must not be carried over to working settings.
2. **But one must not calm down either.** At the rate of the card nothing happens over
   a hundred lessons; a real training goes for a number of steps orders of magnitude larger, and there the same mechanisms
   will show themselves, just more slowly.
3. **The recomputation is simple:** the damage per one spoiled lesson is measured for three rates.
   Multiply it by the expected number of spoiled documents in your stream.
4. **One must check at one's own rate and on one's own row.** These are two parameters, each of
   which changes the numbers completely.

## The limits

1. **One run per arm.**
2. **Three points of the rate are three points.** Between them the experiment says nothing.
3. **The acquisition in both arms went at `3e-3`**, so the experiment answers about the rate of the spoiling and
   the repair and not about a slow training of the whole model from zero.
4. **A hundred lessons are a short horizon for `1e-5`.** The conclusion "nothing happens" refers
   exactly to this number of lessons, and the estimate "about 420 lessons to the same pit" is a recomputation from
   the damage per lesson and not a measurement.
5. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 99: the limit named here, "the estimate
> of about 420 lessons to the same pit is a recomputation from the damage per lesson and not a measurement",
> **is partly closed**. The linearity is measured on a stretch four times longer: forty spoiled
> lessons in a row gave a pit of 0.1492 against 0.0343 from ten, the ratio is **4.352** against 4.0 for
> strict linearity. There is no plateau; the damage per lesson even grew slightly, from 0.003428 to 0.003730.
> Therefore the estimate held and turned out cautious: to a pit of 1.4316 about **384**
> spoiled lessons are needed and not 420. The stretch up to forty lessons is measured, beyond that the estimate stays
> a recomputation. Experiment 99 also added what this report did not measure: over forty spoiled
> lessons the right characters of the answer stayed 22 of 23, that is at the rate of the card the damage
> accumulates **invisibly for the answer**. The conclusion "neither spoiling nor training is visible" is clarified: the spoiling
> goes on and accumulates linearly, it just does not come out into the output text on this horizon.
> The original text is kept.
