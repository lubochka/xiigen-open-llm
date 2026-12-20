# Experiment 80: the prediction of the architect BEFORE the run

Recorded by the parent-architect before the work order was issued. It was not passed to the executor.

## What the passport assigns

Arm A: the preservation = the preserved ones / (6 × the number of examples of the stacks 0..2), that is,
the denominator is **a theoretical maximum**, six markers for each example.
Arm B: the numerator is the markers that were present in the raw text and were preserved
after the normalisation; the denominator is the number of the ones **actually present** in the raw
text. The list of the markers: task, promise, def, injectable, ienumerable, yield.
The predictions of the classifier are common.

## The prediction

1. **Arm A is systematically lower than arm B.** The denominator of A equals six per
   example, the denominator of B the number of markers actually present, and it cannot
   exceed six. Therefore A ≤ B always, and an equality is possible only if
   all six markers are present in each example at the same time. For
   synthetic examples of four different stacks this is impossible: the markers
   belong to different languages (task and ienumerable to one family, promise to
   another, def and yield to a third), therefore in one example there are certainly fewer
   than six of them.

2. **The gap will be a large one and not a cosmetic one.** If one or two markers of six
   are present in a typical example, A understates the preservation about three
   to six times. I expect A in the region of one fifth to one third of B. I do not
   predict exact numbers: they depend on the content of the synthetic examples, which I did not
   read.

3. **The accuracy of the determination of the stack will NOT change by a single row.** The predictions
   of the classifier are common for the two arms, the factor touches only the report about
   the markers. If the accuracy changes, the setting is violated.

4. **This is a correction of the measuring instrument and not of the model.** The rule of the owner directly says:
   a correction of the measuring instrument is a success of trustworthiness, and a change of a caption or of units does not
   equal a physical improvement. Therefore the gain of arm B must not be recorded as
   an improvement of the preservation of the markers: the preservation did not change, its
   measurement changed. The report is obliged to say this directly.

5. **Arm A may have a paradox that must be checked separately:** if there was not a single
   marker in an example, B has a denominator of zero and is obliged to exclude such
   an example or to mark it explicitly, and A will add six to
   the denominator all the same. So A punishes for the absence of what could not be there at all.
   I require it to be checked in fact whether there are such examples, and their number to be recorded.

6. **The budget:** one training on 48 rows, 12 main predictions plus 12
   repeated ones by stacks, 12 basic calls of the markers, two reports about the markers by
   the saved 45 rows, zero additional trainings, the generator is not started with a new
   initial number.

## What the experiment will not prove

It will not prove that the markers are preserved well or badly, only which of the two
fractions answers the question "what share of the markers present survived".
It will prove nothing about the quality of the determination of the stack: the predictions are common. It will not prove
the behaviour on real files: the examples are synthetic, generated with a fixed
initial number. An independent checker is not involved.
