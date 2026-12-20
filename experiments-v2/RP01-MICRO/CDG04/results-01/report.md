# Experiment 78: my prediction is refuted: what decides is not the match of characters but the weakening of the rivalry itself; the repair turned out to be almost a zero-sum game between the rows

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED_AS_PREDICTED_MAGNITUDE`: the fork is resolved but in the direction
opposite to my declared prediction; the conclusion of experiment 77 is downgraded.

The raw files: [the summary](n63c-probe.json),
[the arm with the near partner](A_partner_near/dose-curve.json),
[the arm with the middle partner](B_partner_mid/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-REPAIR-SPILLOVER-CAUSE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-SPILLOVER-CAUSE-01.md).

## What was being separated

Experiment 77 left a fork: the far row that was not repaired gained +0.294, and the middle one that was not repaired
only +0.045. There are two explanations: **a weakened rivalry** (the place of the collision received
half as many lessons) or **a match of characters** (the repair of the near row teaches the pattern `-x`, and
the right answer of the far one is `-n`).

The device of the separation: the place of the collision receives **exactly 25 lessons of repair in both arms**,
so the rivalry is weakened **equally** and drops out of the comparison. Only
the identity of the partner changes.

| Arm | The partner in the repair | Which pattern is learned |
|---|---|---|
| A | near `Magnitude` | `-x`, the same pattern as in the far one |
| B | middle `Sign` | `-1`, another pattern |

## The built-in check is passed

Arm A matched the arm of the targeted repair of experiment 77 **byte for byte over all hundred lessons and all
eleven fields**, including the labels of the lessons. The ninth exact reproduction in a row.

## The main number: the prediction is refuted

The far row `Negate`, which was **not repaired in either arm**, the reference point −0.2692:

| Arm | End | Shift |
|---|---:|---:|
| A: the partner teaches `-x` | +0.0414 | **+0.3106** |
| B: the partner teaches `-1` | −0.0151 | **+0.2541** |
| **the difference** | | **+0.0565** |

I predicted that in arm B the gain would be about **+0.045**, as for the middle row in
experiment 77. It came out **+0.254**, five and a half times more.

**What decides is not the match of characters but the weakening of the rivalry itself.** The match of characters gives
only an addition: by the end of the run +0.057 of +0.311, that is about **18 %**.

## An honest reservation: by the average of the last cycle the share comes out different

| Measure | The shift of the far one in A | The shift of the far one in B | The share of the match of characters |
|---|---:|---:|---:|
| by the end of the run | +0.311 | +0.254 | **18 %** |
| by the average of the last 20 lessons | +0.282 | +0.103 | **63 %** |

The two measures agree in **the direction** (the near partner helps the far row more) but
diverge in **the size** threefold. One run cannot fix the share, and I do not fix it.
What is stable with both measures: the gain in arm B is large (+0.254 and +0.103 against
the predicted +0.045), so **the weakening of the rivalry is a real and large
component**, and my prediction is wrong by any measure.

## The side pair gives a second, independent check

Each of the two rows is measured both when it is repaired and when it is not:

| Row | When it is repaired | When it is not repaired |
|---|---:|---:|
| near `Magnitude` | +0.4100 (arm A) | **−0.3074** (arm B) |
| middle `Sign` | +0.3894 (arm B) | **−0.3302** (arm A) |

Two texts of different meaning behave **almost identically**: repaired, about +0.40; not repaired,
about −0.32. The identity of the row is almost unimportant; what matters is whether it is repaired or not. This independently
confirms the same conclusion: the point is not the kinship of the texts.

## A new observation: the repair is almost a zero-sum game

| Row | Reference | The end of A | The end of B |
|---|---:|---:|---:|
| the place of the collision | +0.8356 | +0.1157 | +0.2206 |
| near | +0.1723 | **+0.5824** | −0.1350 |
| middle | +0.3243 | −0.0059 | **+0.7136** |
| far | −0.2692 | +0.0414 | −0.0151 |
| **the sum of the set** | **+1.0630** | **+0.7335** | **+0.7841** |

The arms are almost mirror reflections: what one row gained the other one lost, and
**the sum of the set almost did not change** (0.734 against 0.784, a difference of 7 %). Moving the repair from
one row to another does not make the set healthier, it only chooses who will be healthy.

This is a natural continuation of experiment 76: the lessons compete. Here it is visible how rigidly:
with an unchanged budget the choice of the partner almost does not change the total.

## A correction to experiment 77

The conclusion of experiment 77 "the neighbourhood for the repair is set by the match of the characters of the text and not by the meaning"
**is downgraded**. The match of characters gives a contribution, but it is not what explains that asymmetry.

The real explanation of the asymmetry of experiment 77 (+0.294 of the far one against +0.045 of the middle one):
the far row **almost did not suffer from the spoiling** (experiment 77 measured a damage of +0.017 for it), so
the weakening of the rivalry is visible in it in a pure form. The middle one suffered strongly (−0.375), and
the same weakening only partly covered its own damage. What differed was not
the benefit but how much damage it compensated.

## What follows from here for the product

1. **Selecting the check set by the match of characters and patterns is not the main lever.** It
   gives an addition, but what mainly decides is how many lessons the repaired row takes for itself.
2. **The main lever is not to give the whole repair to one row.** The very division of the repair in two
   raised the far row that was not repaired by +0.25…+0.31 regardless of who the partner was.
3. **The choice of the partner is a choice of who will be healthy and not a way to make the set healthier.** The sum
   of the set almost does not change from a replacement of the partner.
4. **To raise the set as a whole, not another partner is needed but another budget or another
   schedule**, that is the direction of experiment 76 and not of experiment 77.

## The limits

1. **One run per arm.**
2. **The share of the match of characters is not fixed**: two lawful measures give 18 % and 63 %. Only
   the stable part is named: the direction and that the rivalry is large.
3. **One measured far row**; the side pair gives a second check but inside the same
   set.
4. **"The match of characters" is established by eye from the texts** and not computed by a measure; the experiment
   distinguishes two causes but does not measure the match by a number.
5. **All rows are short declarations of functions in C#** in the vocabulary of this model.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic forward passes,
2 preference steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of
the external teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 83: the conclusion "the repair is almost a zero-sum
> game" **is narrowed**. It is true for what was measured here: with a fixed narrow sharing
> a replacement of the partner almost does not change the sum of the set (7 %). But it **is not a law about
> repair in general**. Experiment 83 widened the set of the repair from one row to four with the same
> budget and received +1.2702 against −0.0688, that is a gain of +1.339. The sharing took almost nothing
> away from the place of the collision (+0.226 against +0.239) and gave to all the others. The zero sum
> describes **a rearrangement** inside a narrow set and not **a widening** of the set. The original
> text is kept.
