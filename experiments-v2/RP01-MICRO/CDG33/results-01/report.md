# Experiment 107: there is no asymptote. Over a hundred and fifty preference steps the model returned to **+0.9358**, 98 per cent of the former level. My recomputation was wrong

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: the main prediction is refuted with a huge margin, the third
is weakly refuted, only the second was confirmed.

The raw files: [the summary](n63c-probe.json),
[a short chain: lessons](A_dpo_40/dose-curve.json) and [steps](A_dpo_40/repair-dpo.json),
[a long chain: lessons](B_dpo_150/dose-curve.json) and [steps](B_dpo_150/repair-dpo.json),
[the course of the work](progress.log),
the card: [COLLISION-DPO-ASYMPTOTE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-DPO-ASYMPTOTE-01.md).

## Both built-in checks are passed

**The first.** The short chain matched the arm "a late transition" of experiment 106 entirely: 1680
values over the lessons and 360 over forty steps, zero divergences. The fortieth exact
reproduction in a row.

**The second.** The long chain matched the short one over the first hundred and twenty lessons and the first forty
steps: 1680 plus 360 values, zero divergences. The forty-first in a row.

## The main thing: the straight line broke, and the model returned almost to the original level

| Step | Actual | My straight line | A constant pace |
|---:|---:|---:|---:|
| 40 | +0,491539 | +0,5701 | +0,5795 |
| 80 | +0,629599 | +0,6325 | +0,6674 |
| 120 | **+0,821737** | +0,6820 | +0,7554 |
| 150 | **+0,935786** | +0,7124 | +0,8213 |

At the eightieth step the straight line still held: the prediction +0.6325 against the actual +0.6296,
a divergence of half a per cent. And then it fell apart. By the hundred and fiftieth step the actual value outran it by
**0.22**, and the constant pace by 0.11.

The pace of the last ten is **0.00382 per step**. The straight line predicted 0.00093, that is a miss by a factor of
four. The declared condition of a refutation ("the advantage above +0.80 or the pace above 0.0018")
is met on both counts at once.

**There is no asymptote at about +0.87.** The advantage passed this mark at about the 128th step and
did not slow down.

## The most important thing: the preference steps bring the repair to the end

| | Value |
|---|---:|
| the level before the spoiling | +0.955779 |
| the level after a hundred and fifty steps | **+0.935786** |
| the share restored | **97.9 %** |
| the pace at the end | 0.00382 per step, does not fade |

The model returned practically to where it was knocked from. With the pace kept, it would pass the remaining 0.02
in five more steps.

This completely changes the conclusion of experiment 106. There I wrote that the preference steps "will asymptotically
stop at about +0.87" and "will not bring it to the former ceiling". **This is wrong.** The steps do bring it.

## Why my recomputation turned out wrong

The three points on which the straight line stood are measured **in different short windows**, each from its own
level: sixty steps from +0.0003, fifty from +0.2473, forty from +0.3756. I read them as
a dependence of the pace on the level. They really lay on a straight line, but this turned out to be a coincidence
of three averages over different windows and not a law.

Inside **one continuous chain** the pace behaves differently: steps 41–80 gave 0.00345 per step,
steps 81–120 **0.00480**, steps 121–150 0.00380. It does not fall as it rises; it
swings and even speeds up in the middle.

A lesson for the future, and it is methodological: **an average over a short window is a bad estimate of the instantaneous
speed, and three such averages can be joined by a straight line that means nothing.** Three points
that lay on a line with a divergence of three per cent looked convincing exactly because there were
three of them.

## The answer did not suffer a single time

The right characters of the answer over all hundred and fifty steps are **22 of 23 at each**, not a single
fall. Together with experiments 104, 105 and 106 this is already **more than three hundred applications of preference
steps in a row without a single spoiling of the answer**. The second prediction was confirmed.

## The loss on the right text did grow a little after all

| Point | The loss on the right text |
|---|---:|
| the beginning of the chain | 0.6225 |
| the minimum (on the way) | **0.6122** |
| the end of the chain | **0.6566** |

The third prediction, "the loss will not begin to grow", is **weakly refuted**: it went down to
0.6122 and then grew to 0.6566. The growth is small and did not touch the answer, but it exists, and
the direction is the same as during a long repair by lessons in experiment 103. So this is a property of a long
repair in general and not only of lessons.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the advantage after 150 steps | +0.66…+0.76 | **+0.935786** | **a miss by 0.22** |
| the pace of the last ten | below 0.0013 | **0.00382** | a miss by a factor of four |
| the answer will stay full | 22 of 23 at all steps | **22 at all 150** | a hit |
| the loss on the right text will not grow | — | **grew from 0.6122 to 0.6566** | a weak miss |

I was wrong not in the number but in the model: I took three averages for a law. This is the third check of my
own unchecked number in the thread: experiment 99 confirmed such a number, experiment 102
refuted one, this one refuted it too, and in my favour: reality turned out better than my
forecast.

## What follows from here for the product

1. **The preference steps repair the damage completely.** They have no ceiling: over a hundred and fifty
   steps 97.9 per cent of the original level is restored, and the pace does not fade. The conclusion of experiment 106 about
   a ceiling of +0.87 is withdrawn, the corresponding reports are marked.
2. **The price is known.** About a hundred and fifty preference steps per damage, about
   forty minutes of machine time in this setup. Expensive but predictable and without a risk for
   the answer.
3. **The best known recipe of a repair is now this:** twenty lessons of a repetition removing
   the main part of the pit, then preference steps to the needed level. Lessons give the speed, steps
   the completeness.
4. **Not a single spoiling of the answer over more than three hundred preference steps** in four experiments in a row.
   This is the safest of the mechanisms of repair found by the thread.
5. **Be careful with short measurements of speed.** Three averages over different short windows
   added up to a convincing straight line that turned out wrong by a factor of three. The speed of a repair must be
   measured along one long chain.

## The limits

1. **One run per arm.**
2. **A hundred and fifty steps are one horizon.** The conclusion "there is no ceiling" is proven up to +0.9358; what
   happens above the original level the experiment does not say.
3. **The pace inside the chain is not constant** (0.00345, 0.00480, 0.00380 in blocks of forty). This experiment does not propose
   any simple model of the pace and does not undertake to, exactly because
   the previous attempt of this kind turned out wrong.
4. **The three former points of the pace are not cancelled as measurements**, only their reading
   as a law is cancelled: each stays a true average for its window.
5. **The run lasted 3881 seconds**, the longest in the thread.
6. **The rate of the preference steps is `1e-5`**; there is one affected row, `Abs`; one rate of the lessons,
   `3e-3`. Experiments 87 and 97–99 showed that the numbers are tied to the row and to the rate.
7. **The right characters of the answer are counted with a hinted continuation**, not with a free
   generation.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 3494 diagnostic passes, **192 preference
steps**, 240 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 3881.1 seconds.
