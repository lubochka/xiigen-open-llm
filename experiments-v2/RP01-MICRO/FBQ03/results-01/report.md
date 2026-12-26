# Experiment 62: after the correction the check costs almost nothing, and along the way it became clear that it was too early to name the percentages of the two previous experiments

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the Transformer of the project with low-rank adapters, preference training.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the trained start is confirmed: both lessons are answered
entirely right, 33 characters of 33, and the answer is preserved after ten updates.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: it was not possible to claim a share of the check in the time:
the measured difference lies inside the spread of the repetitions of one and the same setting.

The raw files: [arm A](A/arm-result.json), [arm B](B/arm-result.json), [the comparison](verdict.json),
the card: [FROZEN-BASE-CHECK-SHARE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/FROZEN-BASE-CHECK-SHARE-01.md).

## What was measured

Experiments 60 and 61 showed that the correction of the way of comparing the bits of the frozen base speeds up
the training. Hence the question: how much does **the whole check entirely** cost? Arm A performs it in the already
corrected form, arm B returns control at once without performing a single comparison.
The original text of the check is kept entirely in arm B and not edited: exactly one
line with a return is added.

This is a measuring switch-off and not a proposal to remove the check. The decision about its fate is yours.

## The check really changes nothing

All seven checks of equality passed: the starting and the final state, all ten steps, both
panels, the step of the optimizer, the number of updates. The trained start is confirmed again: 33 characters of 33
on both lessons, and as many after the updates.

That is, the check is a pure insurance without a side effect. It was worth confirming this separately.

## The direct result of the run

| Measurement | The check is performed | There is no check | Difference |
|---|---:|---:|---:|
| Time per update | 9 222 ms | 8 005 ms | −13.2 % |
| Processor time per update | 8 547 ms | 7 791 ms | −8.8 % |
| Bytes allocated | 18 791 523 408 | 18 785 033 864 | −0.0345 % |

If everything had ended with this, the conclusion would be "the check costs 13 % of the time". But this must not
be done, and here is why.

## The main thing: put all six measurements together

Over three experiments six measurements of one and the same work in three settings of the check have accumulated:

| Experiment | Arm | Variant of the check | Time per update | Processor time per update |
|---|---|---|---:|---:|
| 60 | A | element by element | 10 188 ms | 9 641 ms |
| 60 | B | by byte ranges | 7 750 ms | 7 509 ms |
| 61 | A | element by element | 10 549 ms | 9 589 ms |
| 61 | B | by byte ranges | 8 900 ms | 8 070 ms |
| 62 | A | by byte ranges | 9 222 ms | 8 547 ms |
| 62 | B | **there is no check** | 8 005 ms | 7 791 ms |

Two conclusions follow from this, and the second cancels my previous percentages.

**The first. The direction is confirmed firmly.** Both measurements of the element-by-element comparison, 10 188 and
10 549, are above **all three** measurements of the comparison by byte ranges, 7 750, 8 900 and 9 222.
The ranges do not cross. The correction is really faster, and this is explained neither by
the order (experiment 61) nor by an accidental outlier.

**The second. It was too early to name percentages.** Three measurements of **one and the same** setting, the comparison
by byte ranges, gave 7 750, 8 900 and 9 222 milliseconds: **a spread of 19 %** between
the repetitions with completely identical work. This is comparable with the measured effects themselves.

Hence a direct consequence for this experiment: the measurement "there is no check" gave 8 005 ms, and this value
**lies inside** the spread of the repetitions of the setting "there is a check" (7 750…9 222). So
**after the correction the price of the check is indistinguishable from zero at this precision of measurement.** The 13.2 %
claimed above are not a result but noise.

And a consequence for the previous experiments: the "minus 23.9 %" and "minus 15.6 %" said there have to be lowered
to "the direction is confirmed, the value is not established". The conclusion itself about the benefit of the correction
remains: it is held by the ranges that do not cross and not by the percentages.

## What follows from this in practice

1. **The correction is worth taking**: in all five comparisons where both settings met it is
   faster.
2. **There is no need to decide the fate of the check**: after the correction it stopped being a noticeable item
   of the expense. The question about its frequency, for the sake of which this experiment was set up, falls away by itself.
3. **Percentages of time in this series must not be named without repetitions.** In order to speak about
   a value, not fewer than five repetitions of each setting with an alternation of the order are needed: this is
   a separate experiment design.

## A side confirmation of the artefact of the order

Experiment 61 established that the peak of the working set follows the position in the queue and not the arm.
Here this was confirmed for the third time: the arm without the check went first, and its peak is 1 798 909 952
against 1 092 489 216 of the second. The first process is higher again. The statement of experiment 60 about a gain in
memory remains withdrawn.

## The limits

1. **One run per arm.** The whole report is exactly about this: one run per arm turned out in this series
   to be insufficient for percentages, although sufficient for a direction.
2. **The machine is not isolated**: an outside load is a probable cause of the spread of 19 %.
3. **What is measured is the share on this model and this budget.** On a model of another size the share will be
   different: the check goes round the whole base, and the training touches only the adapters.
4. **The switch-off of the check is a measuring device inside the copy of the experiment.** The product code did not
   change; the nodes of experiments 04, 60 and 61 were only read.
5. **There was no independent check.**

Expense: 8 diagnostic forward passes per arm, 10 preference updates per arm,
generations and calls of an external teacher: zero.
