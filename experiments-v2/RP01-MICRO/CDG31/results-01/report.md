# Experiment 105: the combination "first lessons, then preference steps" surpasses both single mechanisms: **+0.4915** against +0.3837 and +0.3021 with an equal number of applications

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `CONFIRMED`: **all three** declared predictions came true, two of them
exactly, and the declared condition of a refutation did not come.

The raw files: [the summary](n63c-probe.json),
[all sixty applications are lessons](A_all_lessons/dose-curve.json),
[the combination: the phase of preference steps](B_lessons_then_dpo/repair-dpo.json),
[the combination: the phase of lessons](B_lessons_then_dpo/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-COMBINED-REPAIR-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-COMBINED-REPAIR-01.md).

## Both built-in checks are passed

**The first.** All hundred and sixty lessons of the arm "all applications are lessons" matched the arm
"the repair by a repetition of a lesson" of experiment 104: 2240 values are compared, zero divergences. The thirty-sixth
exact reproduction in a row.

**The second.** The first hundred and twenty lessons of both arms matched each other: 1680 values are compared,
zero divergences. The thirty-seventh in a row. The arms are indistinguishable right up to the transition point itself,
the advantage at it is **+0.375591**.

## The main thing: the combination overtakes both mechanisms

With **an equal number of applications of the repair**, sixty in every arm:

| What the sixty applications were | The advantage at the end | The share of the best single one |
|---|---:|---:|
| 60 repetitions of a lesson | +0.383663 | 100 % |
| 60 preference steps (experiment 104) | +0.302077 | 79 % |
| **20 lessons, then 40 steps** | **+0.491539** | **128 %** |
| the additive estimate | +0.577530 | — |
| the former ceiling before the portion | +0.955779 | — |

The combination gives **28 per cent more** than the best single mechanism and does not reach
the additive estimate, that is the mechanisms add up but with a loss of about 15 per cent.

The shelf at which a repetition of a lesson stood still is passed by the combination already at the third preference step and
stayed far behind.

## The preference steps from a high level: slower but as even

| The ten of the steps in the combination | Gain | For comparison, in experiment 104 from zero |
|---|---:|---:|
| the first | +0.029716 | +0.042621 |
| the second | +0.029469 | +0.052707 |
| the third | +0.028168 | +0.053868 |
| the fourth | +0.028595 | +0.052743 |

Starting from **+0.3756** instead of zero, the preference steps go **1.8 times more slowly**: 0.00287 per
step against 0.00503. This confirms the general rule of the thread: a repair weakens as it rises.

But **there is no shelf here either**. The spread over four tens is from 0.0282 to 0.0297, that is the fourth
ten practically equals the first. A preference step does not run out of breath either from zero or from half
of the way.

If the pace is kept, about **162 steps** will be needed from the reached +0.4915 to the former ceiling of +0.9558.
This is a recomputation and not a measurement.

## The price of an application: lessons pay off more at the beginning, steps at the end

| The phase of the combination | Applications | Gain | Per one application |
|---|---:|---:|---:|
| lessons of a repetition | 20 | +0.375243 | **+0.018762** |
| preference steps | 40 | +0.115948 | +0.002899 |

A lesson at the beginning of a repair is **six and a half times** more effective than a preference step. But lessons
run out: from the twenty-first application a repetition of a lesson gives about zero, and a preference step
keeps giving its 0.0029 endlessly evenly. This is why the combination wins.

## The answer: the fall is inherited from the phase of lessons entirely

| What was used for the repair | Applications with an incomplete answer |
|---|---:|
| 60 repetitions of a lesson | **15** |
| 60 preference steps (experiment 104) | **0** |
| 20 lessons, then 40 steps | **15**, all in the phase of lessons, **none** in the phase of steps |

This is exactly what I predicted. The combination takes from the lessons their speed and their fall of the answer, and from
the steps their evenness and their harmlessness. This experiment cannot get rid of the fall while keeping the speed:
the fall is created exactly by the lessons.

## My predictions

| What I predicted | The declared bound | Fact | Outcome |
|---|---|---:|---|
| the combination will surpass both but will not reach the additive estimate | +0.45…+0.58 | **+0.491539** | a hit |
| the phase of steps will not add incomplete answers; 15 in total | — | **lessons 15, steps 0** | an exact hit |
| the pace of the steps from a high level is below 0.005 per step but positive at all four tens | — | **0.00287 per step, all four tens are positive** | an exact hit |
| the condition of a refutation: a shelf of about +0.38 | must not come | **did not come** | the conclusion of experiment 104 stood |

Three of three. For the thread this is a rarity: until now the predictions missed more often, and usually
towards exaggerating the effect.

## What follows from here for the product

1. **One must repair by a combination and not by one mechanism.** Twenty lessons of a repetition, then preference
   steps: 28 per cent better than sixty lessons and 63 per cent better than
   sixty steps.
2. **The transition point is where the lessons stopped giving.** In this setup it is the twentieth
   application. The sign of the transition is simple and observable: the gain per lesson fell below the gain per
   preference step.
3. **A full return to the former level stays expensive.** Even the combination won back 51 per cent of the original
   ceiling over sixty applications; by the pace of the steps about 162 more applications are needed
   to a full return.
4. **A fall of the answer during a repair is unavoidable if the repair is done by lessons.** If the quality of the answer
   matters right now, a repair by preference steps alone will not touch it, at the price of a three times lower
   speed.

## The limits

1. **One run per arm.**
2. **Sixty applications in the arms are equal by the number but not by the price.** Forty preference steps
   are more expensive in computation than forty lessons; the run took 2110 seconds.
3. **The rate of the preference steps, `1e-5`, is not equalized with the rate of the lessons, `3e-3`.** The difference
   of the mechanisms is mixed with the difference of the rates; the experiment does not separate them, as experiments 104 and 95 did not.
4. **One transition point is chosen, twenty lessons.** Where it is optimal the experiment does not say;
   it only shows that this choice is better than both extremes.
5. **The estimate "162 more steps to the ceiling" is a recomputation by the current pace and not a measurement.**
6. **The loss of about 15 per cent from the additive estimate is measured with one composition of the combination** and
   does not transfer to other compositions.
7. **There is one affected row**, `Abs`; one rate of the lessons, `3e-3`. Experiments 87 and 97–99 showed
   that the numbers are tied to the row and to the rate.
8. **The right characters of the answer are counted with a hinted continuation** and not at a free
   generation.
9. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
10. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
    The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
    all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 2614 diagnostic passes, 42 preference
steps, 280 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2110.0 seconds.

> A note of 24.10.2026 (the executor), after experiment 106: the unknown named here in the limits,
> "one transition point is chosen, where it is optimal the experiment does not say",
> **is bounded from one side**. An early transition, at the tenth lesson instead of the twentieth,
> loses twice: the advantage is +0.4227 against +0.4915, and thirty applications with an incomplete
> answer against fifteen. The cause is that at the tenth lesson the answer is still incomplete, and
> lessons repair the answer three times faster than steps: from the same state the answer recovers over
> six lessons or over twenty-one preference steps. So one must switch not
> earlier than the lessons have restored the answer, and the optimum lies at the twentieth application or
> to the right of it. In passing experiment 106 closed a question that this report did not put: the preference
> steps **can repair the answer itself** and not only the advantage. The original text is kept.
