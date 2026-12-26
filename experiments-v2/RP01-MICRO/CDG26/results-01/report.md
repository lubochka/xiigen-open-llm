# Experiment 100: training on other rows **raises the advantage of the damaged row and at the same time breaks its answer**: the two indicators go in different directions

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: all four declared numbers missed, and in both directions:
on the advantage I was too gloomy, on the answer too calm.

The raw files: [the summary](n63c-probe.json),
[the repair of the affected row](A_repair_damaged/dose-curve.json),
[training only the neighbours](B_train_neighbours/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-UNRELATED-TRAINING-HEALING-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-UNRELATED-TRAINING-HEALING-01.md).

## Both built-in checks are passed

**The first.** The first hundred lessons of the arm of the direct repair matched the arm "the lessons at 3e-3" of experiment
97 (it is also "the narrow recovery" of experiment 93): 1400 values are compared, zero divergences.
The twenty-ninth exact reproduction in a row.

**The second.** The first ninety lessons of both arms matched each other: 1260 values are compared,
zero divergences. Until the end of the portion the arms are indistinguishable by construction, and this was confirmed
byte for byte.

## The main thing: the advantage and the answer went in different directions

Both arms come to lesson 90 in one and the same state: the advantage **−0.475866**, the right
characters of the answer **20 of 23**. After that only who gets the twenty lessons differs.

| What we measure | The direct repair of the affected row | Training only the neighbours |
|---|---:|---:|
| the advantage at lesson 110 | **+0.636547** | **−0.282789** |
| won back of the pit of 1.4316 | **+1.1124 = 77.7 %** | **+0.1931 = 13.5 %** |
| right characters of the answer | **22 of 23** | **17 of 23** |

Training the neighbours **raised** the advantage of the damaged row by 13.5 % of the pit, that is by this
indicator it slightly cures. And at the same time it **dropped the answer** from 20 right characters to 17,
while before the portion there were 22.

The card proposed three outcomes: it cures, it keeps, it aggravates. Reality chose
a fourth one that I did not foresee: **by the advantage it cures, by the answer it ruins.**

## How this looks lesson by lesson: a rise, then a rollback

| Lesson | What it was trained on | Advantage | Characters of the answer |
|---:|---|---:|---:|
| 90 | the spoiled text | −0.475866 | 20 |
| 93 | far | −0.422265 | 20 |
| 96 | far | −0.242758 | 20 |
| 98 | middle | −0.174369 | **19** |
| **99** | **far** | **−0.159220, the best point** | 19 |
| 100 | near | −0.176078 | **17** |
| 105 | far | −0.296278 | 17 |
| 110 | middle | −0.282789 | 17 |

The first nine lessons on the neighbours really pull the advantage up, by **+0.317**. Then
the rise **stops and rolls back** by 0.124. Over twenty lessons the net outcome is
+0.193, and more than half of this gain is already lost.

And the answer is spoiled **exactly at the moment when the advantage is best of all**: nineteen characters
appear at lesson 98, seventeen at lesson 100, with the advantage −0.174 and −0.176, that is at
the very top of the rise. After that the answer never recovers until the end of the run.

## Why this is more important than the answer to the question of the card itself

The whole thread from experiment 57 measures the advantage and honestly writes in the limits: "the advantage is measured and not
the overall quality of the model". Here it is visible for the first time that these two indicators can move **in
opposite directions at the same time**.

If a product monitored the advantage (and this is the most natural choice, it is
cheap and continuous), then in this scenario it would show **an improvement** at the very moment
when the model was losing three right characters of twenty-three. The advantage here is not simply
an incomplete indicator: it **actively misleads**.

Experiment 99 found the reverse inconsistency: there the advantage fell linearly, and the answer did not change
at all. Together the two experiments mean that **neither of the two indicators replaces the other**, and
both must be watched.

## The direct repair works but slows down sharply

| Stretch | The gain of the advantage |
|---|---:|
| the first ten lessons of repair (91–100) | **+0.9846** |
| the second ten lessons of repair (101–110) | **+0.1278** |

The second ten gave **seven and a half times** less than the first. Over twenty lessons
77.7 % of the pit is won back, and the repair did not reach the former ceiling of +0.9558: the end is at +0.6365.

This clarifies experiment 92, where the symmetry "three lessons down, three lessons up" looked like a rule:
the symmetry holds only on the first stretch. Beyond that the repair goes with a sharply diminishing return, and
the plan "let us finish it with ten more lessons" will not work.

But the answer is repaired quickly: 22 of 23 returned already by lesson 95, that is over five lessons of repair,
long before the advantage came close to the former level.

## The repair and the neighbours compete

| Row | The direct repair: lesson 80 → 110 | Training the neighbours: lesson 80 → 110 |
|---|---|---|
| near | +0.1474 → **+0.0787** | +0.1474 → **+0.4662** |
| middle | +0.1644 → **−0.0778** | +0.1644 → **+0.4248** |
| far | −0.2631 → **−0.2255** | −0.2631 → **+0.3251** |

While the affected row is being repaired, the neighbours **sink**: the middle one goes into minus. While the neighbours are trained,
all three of them grow, including the far one, which had not moved in any experiment of the thread until now.

That is, the budget of lessons is a common resource, and the repair of one row is paid for by the others. This is
the first direct measurement of such a trade-off in the thread.

## My prediction: a miss on all four numbers

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the advantage of the neighbour arm at lesson 110 | −0.62…−0.50, that is worse than the bottom | **−0.282789** | a miss: it became **better** and not worse |
| won back in the neighbour arm | negative | **+0.1931 (+13.5 %)** | a miss |
| the advantage of the repair arm at lesson 110 | +0.80…+0.95 | **+0.636547** | a miss: the repair is weaker |
| characters of the answer in the neighbour arm | 20 or 21 of 23 | **17 of 23** | a miss: much worse |

I was wrong systematically, and the cause is instructive: **I based my predictions on the advantage**. The reasoning
"the neighbouring lessons carry the affected row down" rested on experiments 77, 78, 98 and 99, where the advantage
was the only measure. On the advantage I erred towards gloom, on the answer towards
calm, and the miss on the answer turned out three times larger.

The qualitative conclusion of the card, "training on the neighbours does not replace a repair", held but for
a completely different reason than I wrote.

## What follows from here for the product

1. **One must not simply continue training while a damaged document waits for a correction.** Over
   twenty lessons on the neighbours the answer worsened from 20 right characters to 17 and did not return.
2. **The advantage as the only signal of observation is dangerous.** In this scenario it shows
   an improvement exactly when the answer breaks. Both indicators are needed: the advantage and
   the correctness of the answer.
3. **The repair pays off in the first ten lessons, after that the return falls by a factor of seven.** Planning
   a repair in long bursts of lessons is senseless; several short rounds are better than one
   long one.
4. **The answer is repaired faster than the advantage.** Five lessons of repair returned 22 of 23 characters when
   the advantage was still three times lower than before. If the answer is important, a repair is cheaper than
   the advantage suggests.
5. **Lessons are a common resource.** The repair of one row pulls down the neighbours, training the neighbours
   pulls down the repaired one. This must be put into the schedule and not considered a side
   effect.

## The limits

1. **One run per arm.**
2. **There is one rate, `3e-3`.** Experiments 97, 98 and 99 showed that the numbers are tied to the rate: at
   the `1e-5` of the card a recovery is not observable within a reasonable budget, so this experiment cannot be run
   at it. The sign and the mechanism transfer and not the sizes.
3. **Twenty lessons after the portion are one horizon and not a curve.** The rollback after the ninth lesson
   is measured, but what will happen at the hundredth lesson of training on the neighbours the experiment does not say.
4. **The three "other" rows are the specific near, middle and far** rows of the set, the composition
   is inherited from experiments 77 and 88. Another composition of the neighbours may give another size of the effect.
5. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
6. **The right characters of the answer are counted with a supplied continuation**, not with a free
   generation: this is a measure of how well the model holds the right text and not a full
   check of the quality of the answer.
7. **The acquisition in both arms went at `3e-3`** and is common.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1814 diagnostic passes, 2 preference
steps, 220 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1293.8 seconds.

> A note of 24.10.2026 (the executor), after experiment 101: the decomposition of the advantage into two losses
> made here is confirmed and was tested prospectively. It is also confirmed that the advantage
> deceives: in experiment 101 it grew together with a worsening of the loss on the right text at
> **77 lessons of 139**, that is in more than half of the cases. But the table of thresholds
> of the loss on the right text gathered after this report **did not become a rule of observation**: in
> experiment 101 a right character of the answer was lost at a loss of 0.6203, deep inside the band
> that the table assigned to a guaranteed 22 characters. So the loss on the right
> text is a necessary condition but not a sufficient one, and a cheap replacement for a direct measurement
> of the answer we do not have yet. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 109: the sinking of the neighbours
> with a concentrated repair found here **is narrowed to neighbours that are NOT damaged**. In experiment 109 both
> rows were knocked down by an equal dose, and while the whole repair went to the first, the second did not fall but
> **rose by +0.0543** by itself, from −0.0395 to +0.0148. The direction is opposite
> to the one measured here (the middle row went from +0.1644 to −0.0778). The cases differ
> in one respect only: there the neighbours were whole and had something to lose; here they are damaged, and
> the repair of a related row partly pulls them out. Both rows in the set are marked as "the
> same rule, another name", and the effect may be entirely explained by their similarity: experiment 109
> did not separate this. The conclusion of this report stays true for whole neighbours. The original
> text is kept.

> A note of 24.10.2026 (the executor), after experiment 110: the sinking of whole
> neighbours with a concentrated repair found here **is reproduced and clarified**. In experiment 110 a whole
> unrelated row sank by −0.085, the same direction as here. But a whole SIMILAR
> row in the same experiment, on the contrary, grew by +0.097. So the sinking of whole neighbours is
> a property of dissimilarity: the repair pulls up similar whole rows and pushes out dissimilar ones.
> The note of 24.10.2026 after experiment 109 stays in force: damaged neighbours rise
> in any case. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 113: the displacement measured here,
> that training a neighbour goes at the expense of the affected row, **was observed twice more, as a by-product**. In
> experiments 112 and 113 the arm where the second row received more lessons during the window
> left the first row worse: +0.3671 against +0.4497 and +0.4197 against +0.4497, and its
> answer did not recover in these arms. In the report of experiment 112 this was recorded as
> unexplained; after experiment 113 it is visible that both cases are explained by the displacement. Both
> observations are by-products, no separate experiment was run for them. The original text is kept.
