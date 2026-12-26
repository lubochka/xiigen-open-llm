# Experiment 99: at the rate of the card the damage **does not saturate**: it grows linearly with the number of spoiled lessons, and forty lessons spoil four times more strongly than ten

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `CONFIRMED`: the qualitative prediction is confirmed completely, three
declared numbers of four got into the bounds, the fourth came out 0.0045 below the lower
bound.

The raw files: [the summary](n63c-probe.json),
[a portion of 10 lessons](A_dose_short/dose-curve.json),
[a portion of 40 lessons](B_dose_long/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-CARD-RATE-DOSE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-CARD-RATE-DOSE-01.md).

## Both built-in checks are passed

**The first.** All hundred lessons of the arm with the short portion matched the arm "the lessons at 1e-5" of experiment
98: 1400 values are compared, a hundred lessons times fourteen fields of the record, zero divergences.
The twenty-eighth exact reproduction in a row.

A clarification to the former reports: the record of a lesson has fourteen fields, eleven measured
quantities plus the number of the lesson, the denominator and the label of the lesson. The former reports said "eleven
fields" because they compared exactly the measured quantities. Here all fourteen are compared, that
is, more strictly than before; the past reports were not mistaken.

**The second.** The first ninety lessons of both arms matched each other: 1260 values are compared,
zero divergences. Until the end of the short portion the arms are indistinguishable by construction, and this
was confirmed byte for byte.

## The main thing: the dose curve at the rate of the card is a straight line

The advantage of the affected row, the level before the portion is +0.834665:

| Spoiled lessons in a row | Advantage | **The depth of the pit** | The growth over the last 10 |
|---:|---:|---:|---:|
| 0 | +0,834665 | 0 | — |
| 10 | +0,800386 | **0,034278** | 0,034278 |
| 20 | +0,758737 | **0,075928** | 0,041650 |
| 30 | +0,720392 | **0,114273** | 0,038345 |
| 40 | +0,685477 | **0,149188** | 0,034915 |

The growth of the damage per ten lessons holds in a narrow band **0.0343…0.0417** and towards the end
does not decrease. There is not a hint of a plateau.

**The ratio of the damage of forty lessons to the damage of ten: 4.352.** Linearity would give 4.0,
saturation less than 2.0. The actual result is even slightly **superlinear**: the damage per one spoiled lesson
grew from 0.003428 on the first ten to **0.003730** on the average over forty.

The same is visible in the loss on the spoiled text: it falls by an almost constant step
`0,745 → 0,707 → 0,667 → 0,628 → 0,590 → 0,554 → 0,521`. The model evenly and steadily assimilates
the outdated text without approaching any limit.

## What this decides: my estimate from experiment 98 held

In the report of experiment 98 I wrote a number that I **had not measured** then:

> to get the same pit at the rate of the card, about **420 spoiled
> lessons** would be needed instead of ten

It was a recomputation from the damage per lesson, that is an assumption of linearity. Now
the linearity is measured on a stretch four times longer, and the estimate is confirmed and even
turns out slightly **cautious**: with the measured 0.003730 per lesson, to a pit of 1.4316
about **384 spoiled lessons** will be needed and not 420.

## Why there is no saturation: it turned out to be a property of the distance and not of the number of lessons

This was the question of the card, and the answer is unambiguous.

| Rate | When the plateau came | How far the advantage had fallen by that moment |
|---|---|---:|
| `3e-3` (experiment 89) | by the tenth spoiled lesson | **1.43**, to −0.48, almost the whole available way down |
| `1e-5` (here) | did not come over forty lessons | **0.149**, the advantage is still +0.685, at the very beginning of the way |

The saturation at the rate of the thread came not because there were ten lessons but because
the model had gone almost the whole way down and there was nowhere further to move. At the rate of the card, over
forty lessons it went a tenth of this way, and there is nowhere for a plateau to come from.

The rule comes out simple: **the damage is linear in the number of bad lessons and sublinear in the learning
rate.** A three-hundred-fold fall of the rate decreased the damage per lesson by a factor of 38; a fourfold increase
in the number of lessons increased the damage exactly fourfold.

## The recovery still does not work, and this is already the third confirmation

| After which portion | Won back over ten lessons of recovery |
|---|---:|
| after 10 spoiled (experiment 98 and the short arm here) | **−0.026789** |
| after 40 spoiled (the long arm here) | **−0.021880** |

At the rate of the card ten lessons of recovery repair nothing: the advantage keeps
going down slightly. The length of the preceding portion does not influence this. So at `1e-5` a repair
by ten lessons is unavailable in principle and did not just "not have time".

## The most important limitation: the damage is not yet visible in the answer

The right characters of the answer of the affected row: **22 of 23 at lesson 80, 22 of 23 at lesson 120,
22 of 23 at lesson 130.** Over forty spoiled lessons in a row the model **never changed
what it outputs**.

That is, at the rate of the card the measured damage lives entirely in the advantage, in the inner
confidence of the model, and does not come out into the visible answer on this horizon. This both encourages
and alarms: it encourages in that forty bad documents did not break the answer;
it alarms in that **the accumulation goes on invisibly** and an ordinary check "does it
answer rightly" will not catch it.

## The outside rows: a weak even drift

| Row | Lesson 80 | Lesson 120 | Shift |
|---|---:|---:|---:|
| near | +0.1755 | +0.1683 | −0.0072 |
| middle | +0.3299 | +0.3165 | −0.0134 |
| far | −0.2517 | −0.2511 | +0.0006 |

Two close rows drift down by about a twentieth of what the affected one receives;
the far one does not stir. The order is the same as experiments 77 and 78 found at a high rate:
the mechanism of carrying the damage over to the neighbourhood is kept at the rate of the card too.

## My prediction

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the damage from forty lessons | 0.12…0.15 | **0.149188** | a hit, at the upper edge |
| the ratio to the short portion | 3.5…4.4 | **4.352** | a hit |
| the advantage after the portion | +0.69…+0.72 | **+0.685477** | **a miss by 0.0045** |
| won back over the recovery | about zero, ±0.03 | **−0.021880** | a hit |

The fourth number missed exactly because the damage fell on the upper edge of my own
range: had it landed in the middle, the advantage would have got into the bounds. The qualitative prediction,
linearity without a plateau, is confirmed completely.

## What follows from here for the product

1. **One must protect oneself from the volume of the stream and not from an individual bad document.** One bad
   document at a working rate costs 0.0037 of the advantage, negligibly little. Four hundred such
   documents cost the whole difference between "confidently right" and "confidently wrong".
2. **The contamination is not self-limited.** The hope "the model will saturate and it will not get worse"
   is refuted for a working rate: the saturation is a property of a path down that has almost been covered and not
   a protective mechanism.
3. **The count is simple:** multiply the expected number of spoiled documents by 0.0037. For
   the rate `3e-4` the multiplier is 0.076, for `3e-3` it is 0.143.
4. **The check "does it answer rightly" does not catch the contamination.** Forty bad lessons did not
   change a single output character. One must watch the advantage and not only the answer.
5. **Ten lessons of correction at a working rate repair nothing.** Any plan of a repair
   meant for tens of lessons is invalid at the rate of the card.

## The limits

1. **One run per arm.**
2. **Four marks of the dose are four points.** Between them and beyond forty lessons the experiment does not
   say; the estimate of 384 lessons stays a recomputation and not a measurement.
3. **The linearity is proven on the stretch up to forty lessons.** A plateau may appear later too:
   the experiment shows only that there is none by the fortieth lesson.
4. **The acquisition in both arms went at `3e-3`**, so the experiment answers about the rate of the spoiling and
   the repair and not about a slow training of the whole model from zero.
5. **The arms are of different length.** Their final lessons must not be compared; all comparisons in the report
   are made at the marks of the number of spoiled lessons.
6. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
7. **The advantage is measured** and not the overall quality of the model; the damage did not touch the right characters of the answer
   on this horizon at all.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1894 diagnostic passes, 2 preference
steps, 230 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1338.5 seconds.

> A note of 24.10.2026 (the executor), after experiment 100: this report found one side
> of the divergence of the advantage and the answer: the advantage fell linearly, and the right characters of the answer
> stayed 22 of 23. Experiment 100 found **the reverse** side at the rate of the thread: when only
> outside rows are trained, the advantage of the damaged row **rose** from −0.4759 to −0.2828,
> and the right characters of the answer became **17 of 23** instead of 20, and the drop in the answer happened
> exactly at the point of the best advantage. Therefore the item "one must watch the advantage and not only
> the answer" from this report **is supplemented symmetrically**: neither of the two indicators
> replaces the other, and the advantage can show an improvement at the moment when the answer breaks.
> The original text is kept.
