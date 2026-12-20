# The corrected presentation of the readings of experiment P02-PRIMARY-01

28 October 2026. This is **a corrected presentation of already recorded numbers** and not a new experiment.
The model was not started: zero forward passes, zero backward passes, zero generations,
zero updates of the optimizer. Not one historical file of the attempt is rewritten or deleted.

## The source of the numbers

| What | Value |
|---|---|
| Source file of the metrics | `experiments-v2/RP01-MICRO/P0201/results/attempt-0001/metrics.json` |
| Fingerprint of the source (SHA-256) | `d5af2e8a13dffc8d3a592df23410e38ca051e01a8fa640ca1e3b195c339c3b40` |
| Size of the source | 9844 bytes |
| Historical report | `experiments-v2/RP01-MICRO/P0201/results/attempt-0001/report.md` (left without changes) |

## What was untrue

The writer of the experiment claimed that the historical field of **one receipt of a step** "stores the share
of steps with a positive reward margin". This is wrong: one receipt stores the share
of the **PAIRS of its step**. Because of this one and the same name denoted two different quantities with
different denominators at once, and the reader thought of seeing one while seeing the other.

## Three quantities that must not be mixed

| Designation | Unit of observation | What is computed | Where it lies |
|---|---|---|---|
| Share of the pairs of a step | a pair inside one step | the weighted share of the pairs of this step with a margin strictly greater than zero | the historical field of each receipt of a step |
| Share of the steps | a step of preference training | the share of the steps of an arm whose average weighted margin is strictly greater than zero | computed by the builder of the report of the experiment |
| Average of the shares of the receipts | a step, but the sign is taken from the level of the pairs | the average over the steps of the share of the pairs of each step | computed only when there are receipts |

In the vector path of the trainer the weights of the pairs are first limited from below by the value 0.01 and only
then normalised to one. Therefore a pair with a zero weight contributes to the share of the pairs not zero
but 0.01 divided by the sum of the weights of the set limited from below.

The share of the pairs of each receipt is taken **before** the update of the weights of its step; the quantities of an arm
are put together after all its steps. The share of the pairs of the final panel and the actual right answers
are taken **after** all the updates of the arm.

## A counterexample taken apart

One step, the margins of the pairs are `[+1, −3]`, equal weights:

- the share of the pairs of the step = 0.5: one pair of two improved;
- the average weighted margin = −1: the step is not counted, the share of the steps = 0.

The same step with the original weights `[0, 1]`: the zero weight is raised to 0.01, the set
is normalised, and the share of the pairs equals 0.01/1.01 and not 0.5.

It is exactly the different signs inside one step that separate these quantities. On the recorded numbers
of experiment P02 the signs inside each step are homogeneous, therefore the share of the steps and the average of the shares
of the receipts accidentally matched there: a match of the data and not a property of the formulas.

## The corrected readings of the arms

The numbers are the same as were recorded; their names and definitions are corrected.

| Quantity | Arm A | Arm B |
|---|---|---|
| Share of the steps with a positive average weighted margin | 0.750 (3 of 4) | 1.000 (4 of 4) |
| Average of the shares of the pairs over the receipts of the steps | 0.750 (shares 0; 1; 1; 1) | 1.000 (shares 1; 1; 1; 1) |
| Share of the training pairs of the final panel that shifted relative to the reference | 1.000 (2 of 2) | 1.000 (2 of 2) |
| Share of the pairs where the policy chose the preferred side | 0.500 (1 of 2) | 0.500 (1 of 2) |
| Actual right answers of the panel | 2 of 4 | 2 of 4 |

The historical 0.750 and 1.000 are kept together with their definitions. The first four
rows of the table are not the correctness of an answer: the model can improve relative
to the reference and all the same answer wrong.

## The time of the ordinary lessons of arm B

The time of the four ordinary lessons **was not measured**. In the corrected presentation it is
recorded as an empty value with a human reason and not as the number zero: a zero would mean
a measured zero time. The experiment was not repeated for the sake of one number.

## The boundary of the new name

The name `step_positive_mean_reward_margin_rate` is proposed to **the scheme of the report** of this experiment.
The historical field of the receipt of the trainer is not renamed, and the already saved bytes of the readings
are not rewritten. The separation and renaming of the indicators changes only the label of the quantities:
the training formula did not change, and this is not an improvement of the training.
