# Experiment 77: the damage has a distance limit: the far row did not suffer at all, but "closer means worse" turned out wrong, and I correct my own reading of experiments 73–76

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the distance limit exists and is measured, but
the predicted **monotonicity is refuted**, and together with it my summary of experiments 73–76.

The raw files: [the summary](n63c-probe.json),
[the arm without targeting](A_target_only_distance/dose-curve.json),
[the arm with the repair of the near surroundings](B_near_targeted_repair/dose-curve.json),
[the course of the work](progress.log),
the card: [COLLISION-DAMAGE-DISTANCE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-DAMAGE-DISTANCE-01.md).

## The ladder of distances

| Row | The right text | The relation to the place of the collision | Where from |
|---|---|---|---|
| `Abs` | `n<0?-n:n` | **the place of the collision** | from the set |
| `Magnitude` | `x<0?-x:x` | the same rule, another name: **near** | from the set |
| `Sign` | `x<0?-1:1` | another rule, the same form: **middle** | from the set |
| `Negate` | `=>-n;` | another rule, there is no condition: **far** | added by me |

## The checks are passed

The training of arm A matched the arm of five cycles of experiment 73 **byte for byte over all hundred lessons and all
ten fields**: adding a row that is read did not shift anything, as it must be. The eighth
exact reproduction in a row. The added far row is suitable: its advantage is not zero at
any lesson and changes within −0.276 to +0.095, that is the model distinguishes its right and wrong
texts.

## The main thing: the far row has a **negative** reference point, and this is a finding by itself

Before any spoiling, after the acquisition and the correcting step:

| Row | The advantage at the reference point |
|---|---:|
| the place of the collision | +0.8356 |
| near | +0.1723 |
| middle | +0.3243 |
| **far** | **−0.2692** |

Sixty lessons of acquisition trained **only the place of the collision** but at the same time raised
the near one (−0.072 → +0.172) and the middle one (−0.064 → +0.324). The far one stayed **in minus**:
the training did not reach it. That is, the distance governs not only the damage but also
**the spreading of the benefit**, and this is visible even before any collision.

## The answer: there is a limit, there is no monotonicity

The damage is counted from **each row's own reference point**:

| Row | Reference | The end of arm A | **Damage** |
|---|---:|---:|---:|
| the place of the collision | +0.8356 | +0.0640 | −0.7716 |
| near | +0.1723 | +0.0329 | −0.1394 |
| middle | +0.3243 | −0.0505 | **−0.3748** |
| **far** | −0.2692 | −0.2521 | **+0.0171** |

**The far row did not suffer at all**, it even improved slightly. The predicted limit in
distance exists and is measured: the damage does not spread endlessly.

**But there is no monotonicity.** The middle row lost **2.7 times more than the near one** (−0.375
against −0.139), and as a share of its own reference point it lost more too (−116 % against −81 %). "The closer,
the worse" as a law is **wrong**.

## The first correction: my reading of experiments 73–76 was half right

In the card of this experiment I wrote, relying on experiments 73 and 74, that the near row "suffers
earlier and more strongly". **Earlier, yes. More strongly, no.**

The near one goes into minus at the 3rd lesson, the middle one at the 43rd. But this is explained not by the force of the blow but
by **the margin**: the near one starts from +0.172, the middle one from +0.324, that is twice as high. A smaller margin
means an earlier crossing of zero with a smaller damage.

From here comes a second correction, a methodological one: **"the lesson of the first going into minus" is a bad indicator
of the damage.** The same table shows what it leads to: the far row "goes into minus at
the 1st lesson" and spends 66 lessons of a hundred in minus simply because it started there.
It must not be used as a measure of distance, which I proposed in the card. The measure of the damage is
only the shift from the row's own reference point.

## The second correction: the targeted repair worked but not as I predicted

Arm B gives half of the lessons of repair to the near row and does not repair the middle and the far ones at all.

| Row | Damage A | Damage B | Difference |
|---|---:|---:|---:|
| the place of the collision | −0.7716 | −0.7199 | +0.0517 |
| near (is repaired) | −0.1394 | **+0.4100** | **+0.5494** |
| middle (is not repaired) | −0.3748 | −0.3302 | +0.0446 |
| **far (is not repaired)** | +0.0171 | **+0.3106** | **+0.2935** |
| **the sum of the set** | **−0.2058** | **+0.7335** | **+0.9393** |

Share of the advantage of the set kept: **−19.4 % in arm A against 69.0 % in arm B.**

I predicted that the middle and the far ones "will change little". The middle one really almost did not
change (+0.045). **The far one changed strongly (+0.294), although it was not repaired.**

There are two explanations for this, and one run cannot separate them:

1. **Less rivalry.** In arm B the place of the collision received 25 lessons of repair instead of
   50. According to experiment 76, training one row takes away from the others, so it became easier for all.
2. **A match by characters.** The right text of the near row contains `-x`, the right answer
   of the far one is `-n`. Training the near row on a negation, we train the far one in passing. The middle one has `-1`
   in its right text and not `-x`, and this does not help it.

In favour of the second: the relief came out **extremely uneven**: the far one gained 0.294, and
the middle one only 0.045. A pure removal of the rivalry would have given both about equally. So what
decides is rather **the match by the characters of the text and not the semantic closeness**, which I made
the basis of the ladder. A separate experiment must check this.

## An honest reservation: on the average of the last cycle the place of the collision is slightly worse in arm B

In order not to be deceived by what the run ended with, I count the averages over the last twenty lessons:

| Row | A | B |
|---|---:|---:|
| the place of the collision | −0.023 | **−0.088** |
| near | −0.007 | +0.508 |
| middle | −0.010 | +0.015 |
| far | −0.223 | +0.013 |
| **sum** | **−0.264** | **+0.448** |

At the end of the run arm B was ahead of arm A on **all four** rows. On the average
of the last cycle it wins on **three** and loses slightly at the place of the collision.
The honest wording: **the targeted repair is clearly better for all outside rows and about
indifferent for the repaired one itself**, and not "better on everything".

## What follows from here for the product

1. **The damage has a limit.** Rows sufficiently unlike the place of the collision do not suffer
   at all. The whole corpus does not have to be repaired, the neighbourhood is enough.
2. **But the neighbourhood is determined not by the meaning but by the match of the text.** My semantic ladder
   did not predict the result: the row "far in meaning" turned out closely connected with the near one
   through the common sign of negation. The check set must be selected on the basis of the match of characters and
   patterns and not of thematic labels.
3. **Splitting the repair in half with the nearest row is the best of the checked distributions.** 69 % of the set kept
   against minus 19 %, with the same number of lessons and without a noticeable payment by the
   repaired row itself. This clarifies experiment 75: sharing between two is good; between three the repaired one already
   sinks.
4. **"The lesson of the first going into minus" must be removed from the reporting** as a measure of the damage: it measures the margin
   and not the blow.

## The limits

1. **One run per arm.**
2. **Three distances are three points**, and the distance here is ordinal, based on the meaning of the text. The experiment
   showed that this scale is the weak place: it did not predict the behaviour of the far row.
3. **The far row is added by me** and did not pass the same selection as the two original ones. Its
   negative reference point means that it measures the damage from another position than the others.
4. **The two explanations of the gain of the far row are not separated** by this run; both are named.
5. **All rows are short declarations of functions in C#** in the vocabulary of this model. About really
   far topics the experiment is still silent; the boundary is narrowed but not removed.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named panel in the summary lists only three rows** (`t1`, `q1`, `q2`): it is
   inherited from the nodes with two untrained rows. The readings of the fourth row are there
   completely, in the arrays `arms[*].afterDpo` and `arms[*].afterSft`, and all numbers of this report
   are taken from there. The field `budget.armSftUpdates` shows 200 and is right here.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic forward passes,
2 preference steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of
the external teacher: zero.

> A note of 23.10.2026 (the executor), after experiment 78: the conclusion "the neighbourhood for the repair is set
> by the match of the characters of the text and not by the meaning" **is downgraded**. Experiment 78 separated the two causes by a direct
> technique: the place of the collision received 25 lessons of repair in both arms, only the partner
> changed. The far row gained +0.311 with a partner with the pattern `-x` and **+0.254** with
> a partner with the pattern `-1`; I predicted about +0.045. So what decides is **the weakening of the
> rivalry itself**, and the match of characters gives only an addition (18 % at the end of the run, 63 % on
> the average of the last cycle; one run does not pin the share). The real explanation of
> the asymmetry of this report (+0.294 against +0.045) is different: the far row almost did not suffer from
> the spoiling, and the weakening of the rivalry is visible in it in a pure form, while the middle one suffered strongly, and
> the same weakening only partly covered its damage. What differed was not the benefit but how much
> damage it compensated. The other conclusions of the report (the distance limit, the absence
> of monotonicity and both corrections) are not affected. The original text is kept.
