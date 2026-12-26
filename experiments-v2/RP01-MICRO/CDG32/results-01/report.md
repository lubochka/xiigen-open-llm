# Experiment 106: an early transition is worse on both indicators at once. But the preference steps **can repair the answer itself**: it returned at the 21st step

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_CONFIRMED`: two declared predictions of three came true,
the third missed **by exactly one step**.

The raw files: [the summary](n63c-probe.json),
[a late transition: lessons](A_handover_at_20/dose-curve.json) and
[steps](A_handover_at_20/repair-dpo.json),
[an early transition: lessons](B_handover_at_10/dose-curve.json) and
[steps](B_handover_at_10/repair-dpo.json), [the course of the work](progress.log),
the card: [COLLISION-HANDOVER-POINT-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-HANDOVER-POINT-01.md).

## Both built-in checks are passed

**The first.** The arm of the late transition matched the arm "the combination" of experiment 105 **entirely, both in
the lessons and in the preference steps**: 1680 values over a hundred and twenty lessons and 360 values over
forty steps, zero divergences. The thirty-eighth exact reproduction in a row, and for the first time
the cycle of preference steps itself is reproduced byte for byte together with the lessons.

**The second.** The first hundred and ten lessons of both arms matched each other: 1540 values are compared,
zero divergences. The thirty-ninth in a row.

## The main thing: an early transition loses twice

| | A late transition (20 lessons + 40 steps) | An early transition (10 lessons + 50 steps) |
|---|---:|---:|
| the state at the transition point | +0.375591, the answer is **full** | +0.247312, the answer is **incomplete** |
| the advantage after 60 applications | **+0.491539** | **+0.422689** |
| applications with an incomplete answer | **15** | **30** |

An early transition gives **14 per cent less** of the advantage and **twice as many** applications with
a spoiled answer. The seeming saving, "let us switch earlier, do fewer lessons,
spoil fewer answers", turned into exactly the opposite.

The cause is simple: lessons repair the answer faster than steps. From the same state after ten lessons
the answer recovers in **six lessons** (so it was in the arm of the late transition: it stayed
incomplete until the 115th lesson) or in **twenty-one preference steps**. Lessons are three and a half
times faster precisely in terms of the answer.

## But the preference steps do repair the answer after all

This is the main new knowledge that the thread did not have. The condition of a refutation from the card,
"if the answer does not recover over fifty steps, then the steps repair the advantage but not the answer",
**did not occur**.

| Step | Advantage | Characters of the answer |
|---:|---:|---:|
| 1 | +0,250443 | 21 |
| 10 | +0,286919 | 21 |
| 20 | +0,325411 | 21 |
| **21** | **+0.329041** | **22, recovered** |
| 50 | +0,422689 | 22 |

The answer returned at the twenty-first step and did not fail any more. My prediction "within
the first twenty steps" missed **by one step**, so close that I consider it necessary
to say this directly and not to credit myself with a hit.

What is important for the product: the preference steps are **not only a means of raising confidence**. They
restore the answer itself too, just three times more slowly than lessons.

## A side result, but the most valuable one: the pace of the steps is a straight line against the level

Now the thread has three measured points of the pace of the preference steps, taken from three different levels
of the advantage:

| The level from which the steps were started | The pace per step | Where from |
|---:|---:|---|
| +0.0003 | **0.00503** | experiment 104 |
| **+0.2473** | **0.003508** | **this experiment** |
| +0.3756 | **0.00287** | experiment 105 |

The three points lie on a straight line almost ideally. The line drawn through the two extreme ones predicts
**0.003607** for the middle level; the actual value is **0.003508**, a divergence of three per cent.

The equation of this straight line: **pace = 0.00503 − 0.00576 × advantage**.

A conclusion that the thread had not made yet follows from it: the pace becomes zero at an advantage of about
**+0.87**. That is, **the preference steps alone will not bring the model to the former ceiling of
+0.9558**: they will asymptotically stop at about +0.87. This is a recomputation from three points and not
a measurement, and it must be checked by a separate experiment.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the answer will return within 20 steps | — | **at the 21st step** | a miss by one step |
| an early transition will not save anything: 20…30 applications with an incomplete answer | against 15 | **30** | a hit, at the upper bound |
| the advantage of the early transition | +0.40…+0.46 | **+0.422689** | a hit |
| the condition of a refutation: the answer will not recover | must not occur | **did not occur** | the steps repair the answer |

## What follows from here for the product

1. **One must switch to preference steps not earlier than the lessons have restored the answer.**
   An early transition loses both in confidence and in the time spent with a spoiled answer. The sign
   of readiness for the transition is simple and observable: the answer is full again.
2. **The preference steps repair the answer too** but three times more slowly than lessons. If the answer is already
   broken, it is cheaper to finish the work with lessons than to wait for the steps to do it.
3. **Of the two checked transition points the late one is better.** The optimum lies at the twentieth lesson or
   to the right; to the left it is definitely worse.
4. **The preference steps by themselves will not bring it to the former level.** According to three measured
   points their pace dies out at an advantage of about +0.87, while the original ceiling is +0.9558. The last
   stretch, if it is needed, will have to be closed by something else.

## The limits

1. **One run per arm.**
2. **Two transition points are two points.** Together with experiment 105 it is known that the tenth lesson
   is worse than the twentieth; where exactly the optimum between the twentieth and the sixtieth is the experiments do not say.
3. **The straight line "the pace against the level" is built from three points** and is extrapolated beyond them;
   the conclusion about an asymptote of about +0.87 is a recomputation and not a measurement.
4. **Sixty applications in the arms are equal in number but not in price.** Fifty steps are more expensive than
   fifty lessons; the run took 2731 seconds.
5. **The rate of the preference steps, `1e-5`, is not equalized with the rate of the lessons, `3e-3`**; the difference
   of the mechanisms is mixed with the difference of the rates, as in experiments 104 and 105.
6. **There is one affected row**, `Abs`; one rate of the lessons, `3e-3`. Experiments 87 and 97–99 showed
   that the numbers are tied to the row and to the rate.
7. **The right characters of the answer are counted with a hinted continuation**, not with a free
   generation; the conclusion "the steps repair the answer" refers exactly to this measure.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 2614 diagnostic passes, 92 preference
steps, 230 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2731.4 seconds.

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
