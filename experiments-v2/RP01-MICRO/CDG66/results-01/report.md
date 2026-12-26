# Experiment 142: the yardstick passed the check, but the advantage passed it too: the cause lies in the size of the effect and not in the nature of the quantity

26 October 2026. The node CDG66, the run `results-01`. The card
[COLLISION-REPAIR-KNOWN-ANSWER-VALIDATION-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-KNOWN-ANSWER-VALIDATION-01.md)
was written **before** the run and did not change.

**The check on an answer known in advance is passed: the discrete yardstick saw an effect known to be real
at 100% of the stopping points.** The main prediction is at the same time refuted in the third part:
the advantage passed the same check at 100% too. The second rival came true, and this is exactly the weakness
that the card had declared in advance.

Separately: **one of the four built-in checks did not agree, and the defect is again in my check and
not in the instrument.** This is the third such case in a row, and below I name the common cause.

## A correction of the name of a row, made before the run

While preparing this experiment, I read the schedule of the lessons line by line and found that **since experiment 134 I had wrongly
called the row Sign "the repaired one"**. The trained row of the set is Abs. The row Sign is spoiled in the window, and
after the window it is not trained on anything. So the thread measured **the transfer of a repair of one row to another,
damaged one**; this is exactly what I called the transferability of the repair, so the substance of the conclusions does not
change; only the name was wrong. The correction is written down in the card, in the header of the instrument
and in the common index of findings; the published reports are not rewritten.

## The built-in checks

1. **Lessons 1–410 of the arm "repair of Abs"** matched the arm "by five" of experiment 141 on all quantities:
   **11 890 values compared, zero divergences.** The arm that does the same thing was reproduced
   entirely. (In the card I named 9840: there I counted the number of quantities per lesson wrongly, there are 29 of them and
   not 24.)
2. **Lessons 1–170 of both arms did not agree**: the divergence begins at lesson 112. The analysis is
   below.
3. **The number of measuring passes is exactly 14 814**, as in experiments 140 and 141.
4. **The composition of the stretch is identical in both arms:** 240 lessons of the stretch each, 120 repair lessons and 120
   lessons of other rows, 48 blocks of five, the stretch ends with a repair lesson.

### Why the second check did not agree: a mistake in my card and not in the instrument

I declared that the arms must match up to lesson 170, because "the choice of the text of the repair influences
only the lessons after the window". **This is wrong.** The text of the repair is used also by the lessons with the label
`corrected` **inside** the window: the schedule of the window alternates `stale`, `corrected`, `stale-second`,
`corrected-second`, and there are exactly **fifteen** lessons `corrected` inside the window.

A direct check confirms the analysis: the arms match bit for bit on lessons **1–111** (zero
divergences) and diverge exactly at lesson **112**, the first lesson with the label `corrected`.

So the arm "repair of Sign" trains the row Sign not on 120 lessons but on **135** (fifteen in the window
plus one hundred and twenty after it). The only factor under study still remains exactly one
logical value, and the answer known in advance does not change but only becomes stronger.
What was wrong were the boundary in the declared check and the words "after the window" in the description.

## The check on an answer known in advance is passed

Arm B was trained on the text `// file: Sign.cs` directly; arm A was never trained on it.

| What is measured | Arm B is higher at | Average difference |
|---|---:|---:|
| the pair Sign, share of right tokens | **121 of 121 (100%)** | +0.489965 |
| average over five pairs, share of right tokens | **121 of 121 (100%)** | +0.208050 |
| the pair Sign, advantage | **121 of 121 (100%)** | +0.694633 |
| average over five pairs, advantage | **121 of 121 (100%)** | +0.355069 |

Right tokens at the last lesson: arm A has **7 of 21**, arm B **19 of 21**.

**The discrete yardstick passed the check.** It sees an effect known to be real and very large without
making a mistake at a single stopping point.

## But the advantage passed it too, and this changes the conclusion of experiment 141

The third part of the prediction, that the advantage would give a consistency below 95%, **did not come true**: it gave
the same 100%. The second rival came true.

The card declared this weakness in advance word for word: "on a very large effect the advantage may
cope no worse than the discrete quantity; experiment 141 measured an effect of a medium size".

Setting the two experiments side by side gives an exact picture:

| Effect | Consistency of the advantage | Consistency of the share of right tokens |
|---|---:|---:|
| medium (grain size 5 against 20, experiment 141) | **56.2%** | **96.7%** |
| very large (direct training, experiment 142) | **100%** | **100%** |

**The conclusion: the fitness of a yardstick is set by the size of the effect and not by the nature of the quantity.** The advantage works
on large effects and fails on medium ones; the share of right tokens works on both. Therefore
the discrete quantity remains preferable, but the statement of experiment 141 "the advantage is unfit"
has to be narrowed to "the advantage is unfit on medium effects".

## A finding beyond the card: the transfer goes by the similarity of the name and not by the rule

The pairs from the second to the fifth were never trained, and the answer for them was not known in advance:

| Pair | Arm B is higher at | Average difference | Contains "Sign" |
|---|---:|---:|---|
| Signum | 121 of 121 (100%) | +0.324675 | yes |
| SignOf | 115 of 121 (95.0%) | +0.109316 | yes |
| Direction | 86 of 121 (71.1%) | +0.077614 | no |
| Polarity | 75 of 121 (62.0%) | +0.038678 | no |

Training on the text `Sign.cs` is transferred strongly to `Signum` and `SignOf`, and noticeably more weakly to
`Direction` and `Polarity`. The rule in all four pairs is **one and the same**; only
the name of the function and of the variable differs.

This is an observation over four points, and I do not make it a conclusion. But it directly suggests
an assumption that can be checked: **the model remembers the connection "name → body" and not the rule.** It is checked
directly, by pairs with the same rule and deliberately dissimilar names against pairs with similar
names and a different rule. This is the assignment for the next experiment and not a conclusion of this one.

## The price of training Sign for the other rows

| | The arm "repair of Abs" | The arm "repair of Sign" |
|---|---:|---:|
| the trained row Abs, right tokens | 22 of 23 | **11 of 23** |
| the neighbouring row Magnitude | +0.081535 | **−0.076696** |
| the third row Negate | +0.671163 | +0.630167 |

Having stopped repairing Abs, arm B lost half of its right tokens and led the neighbouring row through
zero. The card had declared this asymmetry in advance: with a constant number of lessons one cannot begin
to treat one row without ceasing to treat another.

## For the third time in a row a defect in my check and not in the instrument

Experiment 138: a wrong expectation of the number of blocks. Experiment 139: a comparison of a full number with a rounded
literal. Experiment 142: a wrong boundary of the match of the arms.

The cause is common: **I wrote the check from my own idea of the code and not from the code itself.** In
all three cases the data were right, and the expectation was mistaken.

The mending for the future is concrete: **derive the boundary of a built-in check from the branching conditions in
the code** and not from the prose of the card, and before declaring a check read through the branch on which
it rests. In this experiment such a reading would have given the right boundary, lesson 111 and not 170,
because the label `corrected` inside the window is visible right in the schedule.

## The score of the predictions

The first and the second parts came true, the third did not. The main prediction is refuted. The rivals:
the first (the yardstick does not pass) is refuted; **the second (both quantities pass) came true**; the third
(direct training does not raise the pair) is refuted with a large margin; the fourth (the instrument is broken)
**partly came true as literally worded**, one built-in check did not agree, but the cause is in the card and
not in the instrument.

The count of the thread: 131, zero of five; 132, 134, 135, 136, refuted; 133, came true, but the cause
was found by reading the code; 137, refuted by the rule; 138, 139, came true; 140, 141, 142,
refuted. **Three hits of twelve.**

## What this gives the thread

**There is an instrument for a comparison, and its area of fitness is known.** The share of right tokens
averaged over five pairs: checked on a case known for certain (100%) and consistent on
a medium effect (96.7%). The advantage: checked on a large case (100%), fails on a medium one
(56,2%).

**What the check did not prove:** that the yardstick is right on **medium** effects, for the sake of which it was
looked for. The known case was very large. This limitation is declared in the card in advance and
remains in force.

## The limitations of this run

1. **The check on a known answer checked only a very large effect.** The correctness of the yardstick
   on medium effects is not proved.
2. **One known case is just one case.**
3. **The observation about the transfer by the similarity of the name is four points**, it is not considered a conclusion.
4. **The arms differ not only in that they treat Sign but also in that they stop treating Abs.**
   This cannot be removed with a constant number of lessons and is declared in advance.
5. **Arm B trains Sign on 135 lessons and not on 120**, as is said in the card: fifteen lessons
   `corrected` stand inside the window.
6. **The share of right tokens is measured while the right prefix is force-fed.**
7. **One grain size of the block: five**, one interval length: 23, one training rate.
8. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
9. This is a diagnostic instrument. The product code did not change, the cards and the results of other experiments
   did not change, the file of the source data did not change.

## The cost of the run

The acquisition is 60 updates. Two arms of 410 lessons each (820 training updates), 2
correcting preference steps, 14 814 measuring passes.

**The time is 1 hour 49 minutes 43 seconds (from 03:02:29 to 04:52:12) with a declared budget of 110–150
minutes.** The run finished 17 seconds before the lower boundary: in fact an exact hit.
The way of estimating "take a direct timing of runs with the same load" worked for the third time in a row.
