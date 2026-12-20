# Experiment 89: the guard of the stop of the training read the loss in the scale of the density of the training vector

The host of the experiment: `experiments-v2/RP01-MICRO/P8901`, the attempt `attempt-0001`.
The card: `docs/plans/replanning-possible-diffs/experimets/cards/P89-density-stop.md`.
The subject matter of the training: the C# language, the sign of the result of an integer difference.
The outcome: completed, the exit code zero. The training is valid for the named
unit. The hypothesis of the card is **not confirmed** on the axis of the stop and is confirmed
on another, measured axis, the band of thresholds.
No independent check was performed; a self-check is not called an independent
check.

## What the mechanism is and what was changed

The decision "it is time to stop the training" is taken by the guard of convergence: it compares
the absolute change of the loss between observations with the fixed threshold 0.002 and
stops when two comparisons in a row turned out to be below the threshold.

The defect is in which number it is shown. The product trainer of preferences
accumulates the contribution of the loss of each pair multiplied not only by the normalised weight
of the pair but also by **the strength of the training vector**:

- `11.DPO/DpoTrainer.cs:944` — `var scaledWeight = vectorWeight * vectorSignal;`
- `11.DPO/DpoTrainer.cs:1006` — `lossSum += loss * (IsExact(batch) ? scaledWeight : vectorWeight);`
- `18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1620` — `if (step % windowSteps == 0 && monitor is not null && monitor.ShouldStop(lastMetrics.Loss))`

The denser the training vector, the larger the scale of the published loss and of its
absolute jumps, and the threshold of the guard does not depend on the density at all. So one and
the same threshold means a different sensitivity at a different density.

- **Arm A** (as now): the guard gets the published scaled loss.
- **Arm B** (the correction): the guard gets the same loss in a scale that does not
  depend on the density of the vector. The published number is not replaced and remains in
  the raw data as a separate field.

The gradients, the optimiser, the rate of the training, the training vectors, the material, the threshold
0.002, the window of observation 1 and the limit of 5 steps match in both arms. Exactly
one line of the copy differs.

**The origin of the copy.** It is taken from the bytes of the working tree and not from the published
head: there are unpublished edits of other sessions in the tree. Therefore the program
recorded the fingerprints of all 23 files copied and read into the inventory of sources
(`source-manifest.json`); a repeated check after the run gave zero divergences.
Copied literally: the guard of convergence (`11.DPO/DpoConvergenceMonitor.cs`,
lines 13–73), the formula of the strength of the vector (`11.DPO/DpoTrainer.cs`, lines 1257–1264),
the arithmetic of the normalisation and the scaling (in the same place, lines 935, 940, 943–944,
1006), the loop of the steps together with the question to the guard
(`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, lines 1549–1623).
The product code did not change.

## What it was checked on

The lessons are taken from the bytes of the donor set: `C# result sign: 9-4 =` (right `+`) and
`C# result sign: 4-9 =` (right `-`). The examination: `C# result sign: 8-3 =` (`+`) and
`C# result sign: 3-8 =` (`-`). The reference is the literal sign of an ordinary integer
difference, it is derived before the reading and was not passed into the generation.

The initial state is the common trained start `_shared-learned-starts/h64-rms-row/v1`,
the fingerprint of the weights matched the declared one. Each arm restored an independent
instance; the fingerprints of the starts of both arms matched the common one.

**A departure from the card, found by an independent audit after the publication and
confirmed by me by the raw data.** The card requires restoring not only
the weights but also **the moments and the step of the optimiser** of the donor start (step 400) and
the state of the generator of randomness. The run did not do this: the inventory of the model
`model.json` has `optimizer_dpo.step_before = 0`, and after three steps
`A/optimizer-after.json` shows `step_returned_by_trainer = 3` and
`step_read_back_from_disk = 3`. If step 400 had been restored, after three
updates it would have been 403. So **the optimiser began from zero**, the moments were not
imported, and this assigned condition of the card is not fulfilled.

What follows from this for the conclusion. The measured band of thresholds and the amounts of the jumps
of the loss refer to **a cold optimiser** and not to the assigned continuation
of the training with restored moments. At a cold start the correction of the bias
of the moments in the first steps is different, therefore the trajectory of the loss and its absolute jumps
under the condition of the card could have been different. The comparison of the arms is not affected by this: in
both arms the optimiser is equally cold, and the only factor that differs
remains the only one; but a transfer of the numerical band to the condition with
restored moments is **not grounded**.

A repetition of the experiment is not assigned by this: the card after the comparison of 1 November directly says
"the original experiment is not to be repeated", and the audit does not require an automatic
restart either. A run under the assigned condition of the restoration is a separate
assignment.

The training is a real one: the product trainer of preferences performed three updates
of the weights in each arm, the weights shifted, the reference model remained unchanged,
the state of the optimiser is recorded and read back from the disk. Calls of an external
teacher: **zero**.

The budget: 16 generations, 16 scoring passes, 6 updates (3 per arm) of
the 10 allowed. The build 159 seconds of 600, the run 38 of 1200.

## The main refutation: the card is mistaken in a number

The card asserts "both pairs have a vector of 60 ones: native Signal=2". For
the live code this is **wrong**. The length of the training vector is really 60, but
there are **five** non-empty places in it. The product formula gives 1 + 5/60 = 13/12 =
**1.0833334** and not 2. The card confused the length of the vector with the number of its non-empty
ones.

This is confirmed independently and not by a division of one own number by another. At
the first step the model being trained still matches the reference one, so the advantage equals
zero, and the loss of an exact target at a zero advantage is obliged to equal the natural
logarithm of two. Measured: the unnormalised loss of the first step is
**0.69314720**, the natural logarithm of two **0.69314718**, the divergence
**1.94·10⁻⁸**. The ratio of the published loss to it is **1.0833333**, that is, exactly
13/12. The division by the strength of the vector really restores the unnormalised
loss.

## What came out

**The threshold of degeneration is named next to each number of the accuracy.** On a panel of
four tasks there are two dynamic and two static answers, therefore the best
knowingly silly constant strategy gives **2 of 4**; on an examination of two
tasks **1 of 2**.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Actual updates of the weights | 0 | 3 | 0 | 3 | 0. The factor did not change a single paid step |
| Reason of the exit from the loop | — | a plateau is detected | — | a plateau is detected | the same, both at the third observation |
| Right answers of the panel, of 4 (the threshold of degeneration 2) | 2 | **2** | 2 | **2** | 0. Exactly at the threshold of degeneration: there is no training gain in the accuracy |
| Right answers of the examination, of 2 (the threshold of degeneration 1) | 1 | **1** | 1 | **1** | 0. Also exactly at the threshold |
| Retention of the lesson about `9-4` | right | right | right | right | preserved |
| Retention of the lesson about `4-9` | wrong | wrong | wrong | wrong | not acquired either before or after |
| Values of the adapters changed | 0 | 896 | 0 | 896 | 0. The shift of the weights is the same |
| Length of the shift of the adapters | 0 | 0.00089754 | 0 | 0.00089754 | 0. The same byte for byte |
| Accuracy on the training pairs themselves | not measured | 1 | not measured | 1 | the advantage became positive on both pairs |
| Time of the arm, seconds | — | 8.998 | — | 4.024 | −4.974, but arm A went first and carries a one-time warm-up; no causality is established |
| Processor time of the arm, seconds | — | 1.812 | — | 1.938 | +0.126, within the noise of one run |
| Bytes allocated over the arm | — | 81 407 256 | — | 79 976 616 | −1 430 640 |

**The check of a degeneration of the answer, separately.** The answer did not degenerate into a constant one: the model
gave `+`, `+`, `-`, `-`, that is, the answer depends on the task. But the score matched
the score of a silly constant strategy, because the model answers "plus" to both
lessons and "minus" to both examinations. There are no equal zeros: the training took place and the weights
shifted, but on the panel this did not turn into a single new right answer.

**The actual losses by steps** (they are the same in both arms, only
what the guard sees differs):

- the published scaled one: 0.75090945 → 0.75068295 → 0.75045640
- the one unnormalised by the density: 0.69314720 → 0.69293810 → 0.69272894
- the input of the guard in arm A: the scaled one; in arm B: the unnormalised one

**The absolute changes that are compared with the threshold:** for the scaled one
0.00022650 and 0.00022655; for the unnormalised one 0.00020910 and 0.00020916. The threshold 0.002
is higher than the greatest of them **8.83 times**. Therefore both guards at each comparison
saw "it changed by less than the threshold", both collected two stable comparisons in a row and
both stopped at the third step.

**The final states matched byte for byte:** the fingerprints of the weights of the policy and of the state
of the optimiser of the arms A and B are the same.

## What was predicted before the run

The prediction was recorded before the result: both arms will stop in the same way at
the third step, because both numbers are far below the threshold, and the honest output will be
not a stop but a measured band of thresholds. It came true.

## The useful measured output

The exact band of thresholds is measured in which the factor turns the decision over, and
it is computed from the actual losses of the run and not from the illustrative numbers
of the card: at a threshold **strictly greater than 0.0002091527 and not greater than 0.00022655725**
arm B would see a plateau and would stop at the third step, and arm A would not see one
and would reach the limit of 5 steps. This is a difference of **2 paid updates of 5**, that
is, 40 per cent of the budget of the training, with completely the same gradients.

The width of the band equals **8.3 per cent** of its lower edge, exactly the strength of the vector
minus one: the band scales together with the density. The control of an empty
vector by the product formula gives a strength of 1, that is, with an empty vector the band
shrinks to a point and the factor cannot change anything.

## What this does not prove

- **It is not proved that the factor changes the stop at the present settings.** On this
  material and at the threshold 0.002 it does not. This is an honest negative result on
  the axis of the stop and not a confirmation of the hypothesis of the card.
- **It is not proved that the factor is harmless.** Inside the measured band the decisions of the arms
  diverge by 2 updates of 5. That the threshold 0.002 will always be far from this
  band was not measured.
- **The edge by a different density between the sets is not measured**, which is required by
  the card: both pairs gave the same strength of the vector, therefore there are no observations with a different
  density in one set. The assertion "at a strength of 2 the band would be twice
  as wide" is a conclusion from the copied formula and not a measurement.
- **A training of the subject law of the sign is not proved.** The accuracy did not change and
  equals the threshold of degeneration; the second lesson is not acquired. A shift of the weights and
  a positive advantage on the training pairs are not the same thing as a right answer on
  the examination.
- **The reason of the difference of the time of the arms is not proved:** one run without a control
  of the warm-up and of the order.
- **The forward and backward passes inside the trainer** are not measured by a separate counter:
  the trainer does not accept a measurer of calls.
- **No independent check was performed** in the run itself. After the publication
  an independent audit of the transfers read the raw data and found a departure from
  the card in the state of the optimiser; it is described above and confirmed by me.
- **The band of thresholds is measured with a cold optimiser** and not with the assigned
  restoration of the moments and of step 400. It is not transferred to the condition of the card.
- **The guard gets the loss computed before the update is applied.** The card
  names this directly: the loss is counted earlier than the optimiser applies the step,
  therefore it is a value before the update, and the completed update does not make it
  a score after it. The experiment did not change this and measured exactly what the product shows
  the guard now.
- The card did not change: its refuted number is a separate assignment.

## The candidate of a transfer into the product (a decision of the owner)

The source: `DPO.DpoTrainer.StepVectorCore`, `11.DPO/DpoTrainer.cs`, lines
927–1033. Now one number `Loss = lossSum` goes into the metrics of the step, where for
exact pairs the contribution is multiplied by the strength of the vector (line 1006). It is proposed to accumulate
a second summand next to it, without the multiplication by the strength, and to add it to the metrics
as a separate field, without changing the existing `Loss`; then in
`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, line 1620, to feed the guard
exactly this new field. Then the threshold of the stop will cease to depend on the density
of the training vector, and the published loss and all the existing receipts will remain
the former ones.

## The personal check of the architect

The numbers are accepted by the raw files and not by the packet of the executor:
`A/convergence.json` and `B/convergence.json` (the input of the guard in arm A is
the scaled loss, in arm B the unnormalised one; three records each, the stop at
the third in both); `arms.json` (right 2 of 4 before and after in both arms at the threshold
of degeneration 2; the examination 1 of 2; the retention of the first lesson is right, of the second wrong;
the answers `+ + - -`, there is no constant answer; 896 values of the adapters changed and
the length of the shift 0.000897543068997168, the same in both arms); `comparison.json`
(the common start, the weights after and the state of the optimiser after match; the steps 3 and 3,
the difference 0; the ends of the band 0.0002091527 and 0.00022655725); `status.json` (generations
16, scoring passes 16, updates 6, calls of an external teacher 0).

The check of the natural logarithm of two is recounted anew: the divergence
1.944·10⁻⁸, the ratio to the published loss 1.0833333. Three addresses of the product
code are checked by a search with line numbers on the live files and matched exactly: lines
944 and 1006 in the trainer of preferences, line 1620 in the loop of the training. (The card
names lines 1378 and 1388 for this call; its numbers are outdated, the live code gives
1620.)

**What my first acceptance did not catch.** I checked the convergence, the accuracy, the shift
of the weights, the equality of the final states and the counters of the doses, but did not compare the state
of the optimiser with the requirement of the card. The departure was found by an independent audit
of the transfers after the publication; I confirmed it by `model.json` and
`A/optimizer-after.json` and entered the correction above. The lesson is recorded: a match
of the fingerprint of the weights of the common start does not mean that the moments and the step
of the optimiser are restored: these are separate fields, and they must be compared separately.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
