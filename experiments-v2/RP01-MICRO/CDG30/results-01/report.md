# Experiment 104: the shelf is a property of the repeated material and not of the state of the model. The preference steps repair the same spoiling **evenly, without a shelf and without spoiling the answer**, but more slowly per application

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_CONFIRMED`: the declared condition of a refutation **did not
occur**, two qualitative predictions of three came true exactly, but the main numeric
prediction missed: the preference steps repair more evenly but more slowly than I expected.

The raw files: [the summary](n63c-probe.json),
[the repair by a repetition of a lesson](A_repair_by_lessons/dose-curve.json),
[the repair by preference steps](B_repair_by_dpo/repair-dpo.json),
[the lessons of the spoiling of the same arm](B_repair_by_dpo/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-MIXTURE-REPAIR-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-MIXTURE-REPAIR-01.md).

## Both built-in checks are passed

**The first.** All hundred and sixty lessons of the arm of the repair by a repetition matched the arm "a diluted
portion, a long repair" of experiment 103: **2240 values** are compared, zero divergences. This is the widest
single comparison over the whole thread; the thirty-fourth exact reproduction in a row.

**The second.** The first hundred lessons of both arms matched each other: 1400 values are compared,
zero divergences. The thirty-fifth in a row. The arms came to the repair in one and the same state:
the advantage **+0.000348**.

## The main thing: the preference steps have no shelf at all

The card declared a condition of a refutation: if the repair by preference steps stands still at the same
shelf of about +0.38, the hypothesis of a stable mixture is refuted, and the shelf is a property of the state
of the model.

**It did not stand still.** The gain per ten applications:

| Block of ten repair applications | A repetition of a lesson | A preference step |
|---|---:|---:|
| the first | **+0.246964** | +0.042621 |
| the second | +0.128279 | +0.052707 |
| the third | **+0.022810** | +0.053868 |
| the fourth | **−0.001083** | +0.052743 |
| the fifth | **−0.007389** | +0.051396 |
| the sixth | **−0.006266** | **+0.048393** |

A repetition of a lesson runs out of breath by the third ten and then pulls back. A preference step goes
by **an even straight line**: the spread over six tens is from 0.0426 to 0.0539, and the sixth ten is almost no
weaker than the second.

So the shelf found by experiment 103 **is not a property of the damaged state of the model**.
It is a property of **the repeated material**: the very same correcting text stops working,
and another mechanism on the same state works as if nothing had happened. The hypothesis of a stable
mixture is not proven by this, but its main consequence is confirmed, and the main alternative,
"the model has simply reached the limit", is **closed**.

## But over sixty applications the preference steps lag behind

| What was used for the repair | The advantage at the end | The gain from the start +0.000348 |
|---|---:|---:|
| 60 lessons of a repetition | **+0.383663** | +0.383315 |
| 60 preference steps | **+0.302077** | +0.301729 |

I predicted **+0.45…+0.60**, a miss. The preference steps gave 21 per cent less over an equal number
of applications.

But they did not stop. At the last ten their pace is **+0.004839 per step**. At such a pace
the shelf of the repetition, +0.3837, will be passed at about **the 77th step**, and further the steps will go on, and
the repetition will keep crawling back.

That is, the comparison "which is better" depends on the horizon: up to 77 applications a repetition of a lesson is more profitable,
after that a preference step, and only it has a chance to reach the former ceiling.

## The second and the third predictions came true exactly

**The answer did not suffer a single time.** Over all sixty preference steps the right characters of the answer
were **22 of 23 at every step without a single exception**. For comparison, the repair by a repetition of a lesson
kept the answer incomplete **for fifteen lessons in a row**.

| What was used for the repair | Applications with an incomplete answer |
|---|---:|
| a repetition of a lesson | **15 of 60** |
| a preference step | **0 of 60** |

This is a direct product consequence: a repair by preference steps **does not cause a temporary
worsening of the answer** that accompanies a repair by a repetition.

The loss on the right text during a repair by steps behaves calmly too: `0,6412 → 0,6287`,
a weak even improvement without the fall and the bounce that experiment 103 found during a repair by lessons.

## A side effect: the preference steps are gentler on the neighbours

The advantage of the outside rows at the end of the repair:

| Row | After 60 lessons of a repetition | After 60 preference steps |
|---|---:|---:|
| near | +0.2039 | +0.1361 |
| middle | +0.0908 | +0.1018 |
| far | −0.2097 | −0.2742 |

The difference is not large and goes in different directions; no confident conclusion can be made from here, and I do not
make it. I only note that neither of the two mechanisms breaks the neighbours noticeably.

## What is especially worth noting here

A preference step goes at the rate of the card, **1e-5**, and a lesson at **3e-3**, that is
three hundred times faster. And still sixty applications give a comparable result, and by
evenness a better one. This says that the point is not the force of the influence but its **kind**: a lesson
presents the right text that the model has already seen mixed with the spoiled one, and a preference
step presses the wrong text relative to the right one and is limited by something else.

This experiment cannot separate the contribution of the kind and the contribution of the rate: this is declared in the limits of the card
in advance. But the three-hundredfold gap in the rates makes the explanation "the steps are simply weaker" untenable
in the reverse direction: with such a difference of the rates they would be expected not to work at all.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the advantage after 60 steps | +0.45…+0.60 | **+0.302077** | a miss |
| the answer will not suffer | without a fall | **0 of 60 applications** | an exact hit |
| the gain will not weaken | positive at all six tens | **+0.0426…+0.0539, all positive** | an exact hit |
| the condition of a refutation: a shelf of about +0.38 | must not occur | **did not occur** | the hypothesis held |

## What follows from here for the product

1. **If a repetition of a correction stopped helping, this is not a limit of the model.** Another mechanism on
   the same state works evenly. There is no need to stop the repair on reaching a shelf;
   the mechanism needs to be changed.
2. **A repair by preference steps does not spoil the answer.** A repetition of a lesson kept the answer
   incomplete at fifteen applications; the preference steps at none. Where the quality of the answer matters
   right now, this is a decisive advantage.
3. **A short repair by lessons, a long one by preference steps.** Up to about 77 applications
   a repetition of a lesson gives more; further it goes back, and the preference steps go on.
4. **A combination is reasonable:** the first ten to twenty lessons of a repetition, removing the main part of the pit,
   then a transition to preference steps. This experiment did not check such a combination: this is the next
   step and not a conclusion.

## The limits

1. **One run per arm.**
2. **Sixty steps and sixty lessons are not an equal cost.** A preference step is more expensive
   in computation and works with a pair. The run took 2386 seconds against 1655 of experiment 103 with
   a smaller number of lessons. The experiment compares the mechanisms at an equal number of applications and not at
   an equal price.
3. **The rate of a preference step, `1e-5`, is not equalized with the rate of a lesson, `3e-3`.** The difference
   of the mechanisms is mixed with the difference of the rates, and the experiment does not separate them. This was declared in
   the card in advance. It cannot be equalized without an edit of the product code, see the limits of experiment 95.
4. **The crossing point at about the 77th step is a recomputation from the pace of the last ten and not
   a measurement.** To see it, a run of more than a hundred steps is needed.
5. **The hypothesis of a stable mixture is not proven.** The experiment closed the alternative "the model has reached
   the limit" and confirmed a consequence of the hypothesis; it did not measure the mechanism of the mixture itself.
6. **There is one affected row**, `Abs`; one rate of the lessons, `3e-3`. Experiments 87 and 97–99 showed
   that the numbers are tied to the row and to the rate.
7. **The right characters of the answer are counted with a hinted continuation**, not with a free
   generation.
8. **There was no independent check.** The product code is not changed; the mechanics of the cycle of steps
   are carried over from the node of experiment 96 without changes, the nodes of the former experiments were only read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 2614 diagnostic passes, **62 preference
steps**, 260 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2386.2 seconds.

> A note of 24.10.2026 (the executor), after experiment 105: the combination named here in item 4
> of the conclusions for the product and explicitly marked as "the next step and not a conclusion" **was tested and
> won**. With an equal number of applications of the repair, sixty, twenty lessons of a repetition
> followed by forty preference steps gave **+0.4915** against +0.3837 of sixty
> lessons and +0.3021 of sixty steps, that is 28 per cent more than the best single
> mechanism. The additive estimate of +0.5775 is not reached: the mechanisms add up with a loss
> of about 15 per cent. The conclusion of this report about the evenness of the preference steps is confirmed from
> a high level too: starting from +0.3756, the steps go 1.8 times more slowly (0.00287 against
> 0.00503 per step), but there is no shelf there either: the fourth ten practically equals the first.
> The combination inherited the fall of the answer from the phase of lessons entirely: 15 applications with an incomplete
> answer in the phase of lessons and none in the phase of steps. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 106: the pace of the preference
> steps measured here, 0.00503 per step, became the first of three points. Experiment 105 gave 0.00287 from the level
> +0.3756, experiment 106 gave 0.003508 from the level +0.2473. The three points lie on the straight line
> **pace = 0.00503 − 0.00576 × advantage** with a divergence of three per cent at the middle point.
> It follows from it that the pace dies out at an advantage of about +0.87, that is preference
> steps alone will not bring it to the former ceiling of +0.9558. This is a recomputation from three points and not
> a measurement. The original text is kept.

> **A withdrawal of a statement, 24.10.2026 (the executor), after experiment 107.** The conclusion that
> the pace of the preference steps fades along a straight line and asymptotically stops at about +0.87 without
> bringing it to the former ceiling **is wrong and is withdrawn**. Experiment 107 ran a hundred and fifty
> steps in a row from the same point: the advantage reached **+0.935786**, that is 97.9 per cent
> of the original level of +0.955779, passed the mark of +0.87 at about the 128th step and did not
> slow down: the pace of the last ten is 0.00382 per step against the 0.00093 predicted by the straight
> line. The mistake was not in the number but in the model: the three points of the pace are measured in different short
> windows, each from its own level, and I read three averages as a law of the dependence of the pace on
> the level. Inside one continuous chain the pace behaves differently: 0.00345 at steps 41–80,
> 0.00480 at 81–120, 0.00380 at 121–150: it does not fall but swings and even
> speeds up in the middle. The three measurements themselves stay true averages for their windows; what is cancelled is
> only their reading as a law. The conclusion for the product changes to the opposite one, and for
> the better: **the preference steps bring the repair to the end**, the price is about a hundred
> and fifty steps per damage. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 108: the evenness of a repair
> by preference steps found here **transferred to another affected row**. On the row Magnitude
> the gain over six tens was +0.0422, +0.0356, +0.0326, +0.0322, +0.0323,
> +0.0331: all six are positive, the sixth ten equals 93 per cent of the second; here this
> ratio was 92 per cent. The absence of a shelf for the steps is, in this way, also a general
> behaviour and not a property of the row Abs. The final value over 60 steps diverged, however:
> +0.2341 against +0.3021 here. The original text is kept.
