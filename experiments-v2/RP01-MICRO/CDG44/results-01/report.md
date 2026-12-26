# Experiment 118: a hundred lessons of another row made the model older and six times worse at being repaired: what helps is not the age but the practice of the very same row

25 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`: the run went through completely, all three built-in checks are clean.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: all four declared
predictions are refuted; the main one in the direction that I named in the card as the third, the least expected.

The raw files: [the summary](n63c-probe.json),
[a hundred extra lessons to another row](A_extra_to_other_row/dose-curve.json),
[a hundred extra lessons to the same row](B_extra_to_same_row/dose-curve.json),
[the course of the work](progress.log),
the card: [COLLISION-REPAIR-AGE-VS-SAME-ROW-PRACTICE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-AGE-VS-SAME-ROW-PRACTICE-01.md).

## First, a correction of the names of the rows inherited from the former reports

While checking which column belongs to which row, I compared it with the set itself and found
a mistake in the naming that has carried over from the former reports of this thread. The set has four
rows, and two of them were confused:

| Row | What it is | Where its number is in the raw data |
|---|---|---|
| `Abs` | **the repaired and the repairing row**: it is spoiled by an outdated text, its right text is then used for the repair, the node counts its answer in characters | the field "advantage" (`meanLogPMargin`) and "right characters" |
| `Magnitude` | the outside row "the same rule, another name"; nobody trains it and nobody spoils it | "the advantage of the untrained row one" |
| `Sign` | **the damaged neighbouring row, the main yardstick of the whole thread**: it is spoiled in the window, and one watches whether the repair of the neighbour raises it | "the advantage of the untrained row two" |
| `Negate` | the far row, another rule; in this experiment it is this row that gets the hundred extra lessons of arm A | "the advantage of the untrained row three" |

**What was wrong.** The reports of experiments 116 and 117 called "the first row" in the tables the field
that really belongs to `Magnitude` and not to `Abs`. The advantage of the repaired
row `Abs` itself was not shown in those reports at all. The main yardstick of those experiments, the rise
of the damaged `Sign`, is named and counted **rightly**, so their main conclusions are in force.
A side discussion suffered: the reasoning about "a saturation of the first row" in experiments 116 and 117 was
really about `Magnitude`. A note about this is added to the report of experiment 117; the original text
there is not rewritten.

## The first check of the card: the composition of both arms from the labels of the lessons

Before any conclusions, as written in the card:

| Arm | Lessons of `Abs` before the window | Lessons of `Negate` before the window | In the window: spoiled `Abs` / correcting `Abs` / spoiled `Sign` / correcting `Sign` | Lessons of repair of `Abs` | Filler | Total |
|---|---:|---:|---|---:|---:|---:|
| **A, a hundred extra lessons to ANOTHER row** | **80** | **100** | 15 / 15 / 15 / 15 | 60 | 0 | 300 |
| **B, a hundred extra lessons to THE SAME row** | **180** | 0 | 15 / 15 / 15 / 15 | 60 | 0 | 300 |

Exactly what is declared. Both arms received 300 lessons each, the same window and the same
repair; only who got the hundred lessons before the window differs.

## The main yardstick: the absolute rise of the damaged row `Sign` over sixty lessons of repair

| Model | Lessons in total before the repair | Lessons of `Abs` before the repair | **The rise of `Sign` over the repair** | The share of the pit |
|---|---:|---:|---:|---:|
| the short window of experiment 116 | 140 | 95 | +0.113648 | 54.5 % |
| the long window of experiments 116 and 117 | 240 | 120 | **+0.172254** | 90.1 % |
| a hundred lessons to the same row, experiment 117 and arm B here | 240 | 195 | +0.158957 | 96.8 % |
| **A, a hundred lessons to another row** | **240** | **95** | **+0.028757** | the measure is inapplicable |

I declared a band of **+0.13…+0.18**. It came out **+0.028757**, six times less and four times lower
than the weakest known quantity. This is the same third branch that I recorded in the card as
the least expected: "below +0.10, practice on another row does not simply fail to help, it hinders".

**The share of the pit is inapplicable here, and this is not an excuse but a thing declared in advance.** The pit is counted as
the level before the window minus the level at the end of the window. In arm A the damaged row entered the window already
at −0.026479 and **left it higher**, at −0.006783, that is the pit came out negative,
−0.019697, and the share is a senseless −146 per cent. It was for this very case that the card in advance
declared the absolute rise the main yardstick and the share the second. Without this replacement the experiment would have stayed
without a main yardstick.

## Why so: the repair of the repaired row itself is the same everywhere, but it transfers differently

Here is the core of the finding. The advantage of the repaired row `Abs` itself by the beginning of the repair and by its end:

| Model | `Abs` at the beginning of the repair | `Abs` at the end | The gain of `Abs` | The rise of `Sign` |
|---|---:|---:|---:|---:|
| the short window of experiment 116 | −0.062211 | +0.449734 | +0.511945 | +0.113648 |
| the long window | −0.059171 | +0.463443 | +0.522614 | +0.172254 |
| a hundred lessons to the same row | +0.020459 | +0.436928 | +0.416470 | +0.158957 |
| **A, a hundred lessons to another row** | −0.064180 | **+0.411111** | **+0.475291** | **+0.028757** |

The repaired row is repaired practically equally in all four models: it ends at
+0.41…+0.46, the gain is +0.42…+0.52. In the gain, arm A is even higher than two of the three. But
**the transfer** of this repair to the damaged neighbour differs by a factor of six, and the minimum is exactly
where the model learned another row for a hundred lessons before that.

So the point is not how well the repaired row itself was repaired: this quantity is almost
constant. The point is **what the model learned shortly before the repair**.

## What a hundred extra lessons before the window did (lessons 80 → 180)

| Row | A: a hundred lessons of the other row, `Negate` | B: a hundred lessons of the same row, `Abs` |
|---|---:|---:|
| `Abs`, repaired | +0.955779 → **+0.161631** (−0.794148) | +0.955779 → +0.985825 (+0.030047) |
| `Magnitude` | +0,147397 → +0,064629 (−0,082768) | +0,147397 → +0,137616 (−0,009780) |
| `Sign`, the main yardstick | +0.164419 → **−0.026479** (−0.190898) | +0.164419 → +0.119697 (−0.044722) |
| `Negate` | −0,263070 → **+0,665309** (+0,928379) | −0,263070 → −0,329393 (−0,066323) |

A hundred lessons of another row damaged `Sign` **4.3 times** more strongly than a hundred lessons of the same row
(0.190898 against 0.044722) and almost swept the repaired `Abs` away, by 0.794148.

It is also clear why the skew is of such a size. `Negate` was the only row where the model
answered **wrongly**: its advantage was negative, −0.263070. To learn it, the model
had to shift by 0.928, and all the others paid for this shift. A hundred lessons of `Abs`, on the contrary,
retrained a row that was already right (+0.955779): the model almost did not move
(+0.030047) and almost did not touch the neighbours.

## Practice on another row turned out more destructive than the breakage itself

The right characters of the answer of the repaired row `Abs` in arm A by stages:

| The stage of arm A | The worst answer | The answer at the end of the stage |
|---|---:|---:|
| lessons 1–80, its own row | 22 of 23 | 22 of 23 |
| lessons 81–180, **the other row** | **9 of 23** | 10 of 23 |
| lessons 181–240, the window of the breakage | 14 of 23 | 21 of 23 |
| lessons 241–300, the repair | 21 of 23 | 22 of 23 |

The answer began to crumble at lesson 88 and reached nine characters of twenty-three by lesson 117,
**on the lessons of the other row and not in the window of the breakage.** For comparison: in arm B and in all three
former models the worst answer over the whole arm was 20–21 characters of 23, and exactly in the window.
A hundred lessons of an outside row spoiled the answer twice as strongly as a breakage arranged on purpose.

The reverse side is curious too: the window drops **the advantage** of the repaired row more strongly (in arm B from
+0.985825 to +0.020459, that is by 0.965) but almost does not touch the answer. Practice on another row
drops the advantage more weakly (by 0.794) and destroys the answer. The advantage and the answer diverged again,
the ninth time in the thread.

## The bottom of the pit turned out not constant

Experiment 117 found that the bottom of the pit of three models is practically the same, −0.1659 against −0.1675, and
recorded this as "a breakage drops the row to one and the same place regardless of how much
the model was trained". Here it is different for the first time:

| Model | The entry into the window | The bottom in the window | The exit from the window |
|---|---:|---:|---:|
| the short window of experiment 116 | +0.164419 | −0.167547 | −0.044101 |
| the long window | +0.164419 | −0.167547 | −0.026673 |
| a hundred lessons to the same row | +0.119697 | −0.165907 | −0.044462 |
| **A, a hundred lessons to another row** | **−0.026479** | **−0.101572** | **−0.006783** |

Arm A sank over the window by only 0.075, and the former ones by 0.33 and 0.29. A row that has already
been dropped by practice on another row almost does not suffer from the breakage: there is nowhere to drop it any more in the same way.
The wording of experiment 117 must be narrowed to what is measured: the bottom is the same for models that enter
the window from their ordinary level. A note is added to the report of experiment 117.

## The form of the repair in arm A is not a plateau but a hill

| Arm | The first 10 lessons of repair | The next 50 |
|---|---:|---:|
| B, a hundred lessons of the same row | +0.123819 | +0.035138 |
| **A, a hundred lessons to another row** | **+0.051667** | **−0.022910** |

In arm A the repair raised the damaged row to +0.058987 by lesson 260 and then **dragged it
back down**, to +0.021975 by lesson 300. There has not been such a form in the thread yet: the repair of the neighbour
itself began to displace it. A plausible cause is visible in the numbers: `Negate`, sped up to
+0.665309, sank to +0.294803 over the same sixty lessons of repair: the model was redistributing
the weights between three rows, and there was not enough room for the damaged one in this redistribution.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the rise of `Sign` over the repair in arm A | +0.13…+0.18 | **+0.028757** | **a miss**, six times lower; the third, least expected branch |
| the level of `Sign` before the window at lesson 180 | +0.09…+0.17 | **−0.026479** | **a miss**, went below zero |
| the level of `Sign` at the end of the window | −0.03…−0.06 | −0.006783 | **a miss**; the prediction held only in arm B (−0.044462) |
| the worst answer of `Abs` over arm A | 20 of 23 | **9 of 23** | **a miss**, twice as bad, and the source of the harm is different |

Zero of four. There has not been such a thing in the thread yet, and the cause is the same: I considered a hundred lessons of another
row a mild way to "age" the model, and they turned out to be the most destructive event in
the whole experiment, more destructive than a breakage made on purpose.

## What follows from this

1. **The question of the card received an answer but not the one that was built into its structure.**
   It is impossible to separate "the age of the model" and "the practice of the repairing row" in the intended way: the way
   of aging turned out not neutral. But the negative part is proven firmly: **the age
   counted in lessons does not explain the force of the repair.** A model with 240 lessons, a hundred of them
   on another row, is repaired four times worse than a model with 140 lessons.
2. **The number of lessons of the repairing row by itself does not explain it either.** The short arm of experiment
   116 and arm A here have an equal number, 95 lessons of `Abs` each, and the rise is 0.114 against 0.029. Between
   them stand a hundred lessons of another row, and only they.
3. **What explains it is the state of the model before the repair, or more exactly what it learned last.**
   The repair of the repaired row itself is the same in all four models (+0.42…+0.52), but its transfer
   to the neighbour differs sixfold.
4. **The conclusion of experiment 117 must be narrowed.** "A strong repair is given by the volume of training before the breakage" is true
   only for training **of the very row by which the repair is later done**. Training an outside row is
   worse than an absence of extra training altogether.
5. **The price of training depends on how wrong the model was.** A row where the model
   answered wrongly cost a shift of 0.93, and all the neighbours paid for it. A row where the model
   was already right cost 0.03 and almost did not touch the neighbours. Expensive training is training on what
   the model did not know.
6. **For the product.** If a model has a broken place that one is going to cure, then
   further training it at this time on something outside, especially on what it was wrong in,
   is not neutral: it both deepens the broken place itself and cuts the ability to be cured
   sixfold. A transfer to the product is decided by Luba.
7. **A new open question.** What exactly cuts the transfer: the very fact of recent training on another row
   or that this training on another row was **expensive** (the model was wrong and shifted strongly)?
   They can be separated by an arm where a hundred extra lessons go to another row in which the model
   **is already right**: then the shift will be small, as for its own row, while the row itself will still be another row.
8. **For my work.** I built the experiment on a silent assumption that lessons of the far,
   "least connected" row are a mild way to add age to a model. The assumption was
   neither measured nor declared as a risk in the predictions, although I partly
   named it in the limits section of the card. The rule that I add to the rules of experiments 107, 116 and 117: **if
   the only factor of an experiment is introduced through a new action that has not yet been measured in the thread,
   its own size must be predicted by a separate band on a par with the main yardstick**: then
   a miss in the assumption is visible at once and not in hindsight.

## The limits

1. **The intended separation did not take place.** The experiment does not separate the age of the model from the practice
   of the repairing row, because the chosen separator, the lessons of the far row, turned out
   destructive. It proves only that the number of lessons does not explain the force of the repair.
2. **The "other row" here is one specific row**, the far `Negate`, and it is also the only one in
   which the model was wrong before the beginning. These two properties are not separated in this run; their
   separation is the next question.
3. **The share of the pit in arm A is inapplicable** because of the negative pit; all conclusions rest on
   the absolute rise declared the main yardstick in advance.
4. **One run per arm.**
5. **One form of the mistake**, a swap of the branches.
6. **The node records the right characters of the answer only for the row `Abs`.**
7. **One rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

**The built-in checks.** The arm "a hundred extra lessons to the same row" matched the arm "a hundred extra
lessons before the window" of experiment 117 in full: 4200 values, zero divergences: **the fifty-third
exact reproduction in a row**. The first eighty lessons of both arms matched each other: 1120
values, zero divergences. Additionally the first eighty lessons of arm A matched experiment
117: 1120 more values, zero divergences.

The expense (measured, the field `budget.scoringForwards`): 4854 diagnostic passes, 2 preference
steps, 600 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2273.0 seconds.
