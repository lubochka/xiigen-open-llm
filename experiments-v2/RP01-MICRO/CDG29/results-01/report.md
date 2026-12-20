# Experiment 103: the stickiness is confirmed and turned out stronger than predicted: a diluted spoiling **stops being repaired** at a level of 0.38, while a solid one reaches 0.85

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `CONFIRMED`: four declared predictions of five came true, including
the main one. The fifth missed towards **an underestimation** of the phenomenon: the stickiness turned out twice
as strong as I expected.

The raw files: [the summary](n63c-probe.json),
[a solid portion, a long repair](A_solid_long_repair/dose-curve.json),
[a diluted portion, a long repair](B_spread_long_repair/dose-curve.json),
[the course of the work](progress.log),
the card: [COLLISION-REPAIR-HORIZON-BY-DENSITY-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-HORIZON-BY-DENSITY-01.md).

## Both built-in checks are passed

**The first.** The first hundred and ten lessons of the solid arm matched the arm "one to one" of experiment
102: 1540 values are compared, zero divergences. The thirty-second exact reproduction in a row.

**The second.** The first hundred and twenty lessons of the diluted arm matched the arm "one to two"
of experiment 102: 1680 values are compared, zero divergences. The thirty-third in a row.

This is the strongest pair of checks over the whole thread: **both** arms of
the previous experiment are reproduced whole, 2800 values without a single divergence.

## The main thing: a diluted spoiling is not repaired longer, it stops being repaired

| | A solid portion | A diluted portion |
|---|---:|---:|
| the depth of the pit | **1.4316** | **0.9554** |
| the advantage after 60 lessons of repair | **+0.847547** | **+0.383663** |
| the share of the pit won back over 60 lessons | **92.4 %** | **40.1 %** |
| lessons of repair with an incomplete answer | **2** | **15** |
| the former ceiling before the portion | +0.955779 | +0.955779 |

The arm that got **one and a half times less** damage ends **0.46 lower**.

## The diluted arm stood still and went back

The gain of the advantage by tens of the lessons of repair:

| The ten of the lessons of repair | The solid arm | The diluted arm |
|---|---:|---:|
| the first | +0.984571 | +0.246964 |
| the second | +0.127842 | +0.128279 |
| the third | +0.096037 | **+0.022810** |
| the fourth | +0.076592 | **−0.001083** |
| the fifth | +0.026830 | **−0.007389** |
| the sixth | +0.011542 | **−0.006266** |

The solid arm is repaired more and more slowly but **does not stop**: the sixth ten still gives
+0.0115, and the movement goes up.

The diluted arm practically stands still by the third ten and from the fourth **goes back**.
The last thirty lessons of repair worsened it by 0.0147. It came to a shelf at about **+0.39**
and does not rise higher.

This is not "repaired longer". This is **not repaired at all** within the available horizon. Sixty lessons
of direct correction, three times more than in any former experiment of the thread, did not move it from
forty per cent.

## The fourth inconsistency of the advantage with the answer

In the diluted arm at lesson 100 the advantage was **+0.000348** with a **full** answer, 22 of 23.
Then fifteen lessons of direct repair: the advantage grew to **+0.247**, and the answer all this time
was **incomplete, 21 of 23**, and returned to 22 only at lesson 116.

That is, the repair **first spoiled the answer and at the same time improved the advantage**. The thread meets
such a divergence already for the fourth time (experiments 99, 100, 101 and this one), and for the first time inside
a repair and not a spoiling.

## The loss on the right text again behaves not like the advantage

In both arms the loss on the right text reaches its bottom in the middle of the repair and then **grows
again**, although the advantage in the solid arm keeps improving:

| | the bottom of the loss | the lesson of the bottom | the loss at the end |
|---|---:|---:|---:|
| the solid arm | 0.5433 | 110 | **0.6118** |
| the diluted arm | 0.5776 | 140 | **0.5886** |

In the course of a long repair the model presses the wrong text down more and more and at the same time gradually
loses the right one. The advantage grows at the expense of the second term and not the first.

## Why it most probably comes out so

The experiment does not give a direct measurement of the cause, and this is a hypothesis and not a conclusion. But the data
push towards it. In a solid portion the model learned only the outdated text for ten lessons in a row:
this is a sharp but uniform shift, and ten lessons of the right text roll it back almost
entirely. In a diluted portion the model learned now the right, now the outdated text in turn and
came to **a stable mixture**, out of which a direct repair does not pull it: it has already seen every
correcting lesson mixed with a spoiled one and does not consider it new.

A checkable consequence of this hypothesis: a diluted spoiling must be repaired not by a repetition of the same
correction but by something that was not in the mixture. This is the next experiment.

## My predictions

| What I predicted | The declared bound | Fact | Outcome |
|---|---|---:|---|
| the solid arm at the end | +0.80…+0.92 | **+0.847547** | a hit |
| the diluted arm at the end | +0.60…+0.75 | **+0.383663** | **a miss: twice as bad** |
| neither will reach the ceiling | — | 0.8475 and 0.3837 against 0.9558 | a hit |
| there will be no failures of the answer; lessons with an incomplete answer 2 and 15 | — | **exactly 2 and 15** | an exact hit |
| the return of the repair will fall below 0.03 per ten by the sixth | — | the solid one 0.0115; the diluted one went into minus from the fourth | a hit |

The only miss is towards an underestimation: I expected the diluted arm to lag behind but
to catch up to +0.60…+0.75. It stood still at +0.38. The phenomenon is stronger than I supposed.

## What follows from here for the product

1. **The advice "dilute a stream of bad documents" from experiment 102 needs a serious reservation.**
   Dilution really lowers the depth of the damage and saves the answer at the moment, but
   the payment turns out to be **an almost irremovable residual damage**.
2. **Dilution exchanges a short deep wound for a shallow constant one.** Which is more profitable depends
   on what is dearer: a failure of quality for a time or a ceiling of quality forever. This is
   a product decision and not a technical one.
3. **A long repair by one and the same text is useless after the third ten of lessons.** In
   the diluted case it is even slightly harmful. Long rows of a monotonous
   repair must not be planned.
4. **A repair can temporarily spoil the answer.** Fifteen lessons of correction kept the answer
   incomplete. If a repair is watched by the answer, a fall right after the beginning of the repair is
   expected and not a reason to stop the repair.
5. **What cures a diluted spoiling is an open question.** A repetition of the same correction does not
   work; the hypothesis of a stable mixture points out that another material is needed.

## The limits

1. **One run per arm.**
2. **Sixty lessons of repair are one horizon.** "Is not repaired over sixty" does not mean
   "is never repaired"; but a negative gain over the last three tens is an argument in
   favour of a shelf and not of a slow rise.
3. **The arms come to the repair with a different depth of the damage.** This is a consequence of the studied
   factor and not an interference, but the experiment compares the outcomes and not the speed of the repair at an equal
   damage. An equal damage with a different density is a separate work.
4. **The explanation through "a stable mixture" is a hypothesis** and not a measurement. The experiment did not check it.
5. **There is one rate, `3e-3`;** one affected row, `Abs`. Experiments 87 and 97–99 showed that
   the numbers are tied to the row and to the rate.
6. **The right characters of the answer are counted with a hinted continuation** and not at a free
   generation.
7. **The arms are of different length** (150 and 160 lessons); the comparisons are made by the marks of the schedule.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 2534 diagnostic passes, 2 preference
steps, 310 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1655.4 seconds.

> A note of 24.10.2026 (the executor), after experiment 104: the hypothesis of a stable mixture
> put forward here in the section "Why it most probably comes out so" **is checked by its
> consequence and stood**. Experiment 104 took the same damaged state and repaired it not
> by a repetition of the same lesson but by sixty preference steps. No shelf appeared at all:
> the gain by tens of applications held in the band +0.0426…+0.0539 and at the sixth ten
> was almost the same as at the second. So the shelf of +0.38 found here **is not
> a property of the damaged state of the model**: the main alternative, "the model has reached
> the limit", is closed. It is a property of the repeated material. In addition: a repair by preference
> steps did not spoil the answer a single time of sixty, while a repair by a repetition
> kept it incomplete for fifteen applications in a row. Over sixty applications the steps give
> less (+0.3021 against +0.3837) but do not stop and, by the pace of the last ten,
> pass the shelf of the repetition at about the 77th step. Therefore the conclusion "is not repaired at all" from
> this report is specified: it is not repaired **by a repetition of the same lesson**. The original text
> is kept.

> A note of 24.10.2026 (the executor), after experiment 108: the shelf of a repair
> by a repetition of a lesson found here **transferred to another affected row**. On the row Magnitude the gain by
> tens of applications was +0.3075, +0.0864, +0.0276, +0.0097, +0.0011, −0.0031:
> the same form: a quick first ten, a shelf by the third, going into minus by the sixth. The outcome
> of thirty lessons is +0.4476 against +0.4552 of sixty, a difference of 0.0076. So the shelf is not
> a property of the row Abs but a general behaviour of a repetition. The absolute sizes diverged
> strongly: a pit of 0.5946 against 0.9554 here, and a share won back of 72.2 per cent against 40.1.
> The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 109: the shelf of the repair found here
> received a direct product application. With two damaged rows, thirty lessons
> taken from an almost repaired row and given to an untouched one cost the first 0.0860 and brought
> the second 0.2626, a threefold return. The total quality of the two rows came out +0.5577 at a sharing
> against +0.3811 at a concentration, that is 46 per cent more. The shelf, in this
> way, is not simply a limit of the repair but a rule of distributing the budget: finishing a row beyond
> the shelf is expensive and useless when there is an untouched damage next to it. The original text
> is kept.
