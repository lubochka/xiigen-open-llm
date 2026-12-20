# Experiment 43: the last target beyond the boundary of the input window

The card: "the last target beyond the boundary of the input context" (the file
`DPO-SHIFTED-CONTEXT-01.md` in the directory of the cards of the program of experiments).
The attempt `attempt-0001`, performed on 22.10.2026.

## What was checked and why

A training of preferences works so: the model is shown a prompt and two answers,
a preferable one and a rejected one, and is pushed towards the first. To score
an answer, the model must predict each next character. The last character of the answer
is predicted by everything that was before it, that is, by a sequence
one character shorter than the full one.

The original code kept the full length of a lesson in the check of the capacity. If a lesson is exactly
one character longer than the window of the model, it is rejected as a whole, although what goes into the input of the model
is one character fewer all the same, and there would have been enough place. The question of the experiment: if
the capacity is counted by the length of the input and not by the full length of a lesson, will such
a boundary lesson begin to be trained, and will the count of the targets and the gradient remain with this
the very same.

This measurement is not about the quality of a translation or of a writing of code. It is about one place in
the code: what exactly is considered an excess over the window and whether the last target is lost at a shift
of the input.

## The only difference of the two arms

The arms differ by exactly two copied files of the training code.

**Arm A** is the original behaviour: the whole sequence with a length of T
goes into the input of the model, the capacity is checked by the condition "T is not greater than
the window".

**Arm B**: the sequence without the last character, with a length of T minus one,
goes into the input of the model; the targets, the weights, the masks, the fingerprint of a lesson, the admission and the rule
of the summation remain full and the former ones; the capacity is checked by the condition
"T minus one is not greater than the window".

Everything else matches: the same donor of the weights, the same data, the same seed,
rate of the training, optimiser and budget. Neither a cutting by the filler, nor a choice
of a separate row of the logits, nor other speed-ups were entered into arm B.

## How this was performed

The experiment lives in a separate directory `experiments-v2/RP01-MICRO/SC01` and is assembled from
114 source files of four libraries taken byte for byte from the state of the repository
pinned by the card (the commit `dd150aa5…`). The name of each file in this
state is compared with the passport of the sources before the copying. The product code was not
changed.

One external command went through three phases in a row:

1. **The preparation.** Both builds, then for each arm: the restoration of the donor,
   a panel of readings and a measurement of the gradient without a single update of the weights.
2. **The calibration.** Only arm A, two hundred real steps of the training on the set
   with a length of 64: on it both arms work in the same way.
3. **The comparison.** The set with a length of 65. Arm A must refuse by the capacity,
   arm B must train.

## The data

Two sets of two pairs each, written in the card literally and saved byte for byte:
a set with a length of 64 (the control one) and a set with a length of 65 (the boundary one). The sizes and
the fingerprints matched the card to a byte: 358 bytes and `649df762…`, 364 bytes and
`692be1ce…`.

In both pairs the prompt takes 16 characters, the answers differ by exactly one
last character, a digit. For the first pair the right digit is "1", for the second
"2". Two different right digits are needed so that a constant answer cannot look like
a success: whoever always answers "1" gets exactly a half.

Three rows are read only for the readings and are not trained: two examples of the same
kind that did not occur in the training and one example of another kind (a return of
a logical value).

## The state of the training before the intervention

The donor is a saved state after a thousand steps of an ordinary training from a neighbouring
experiment. The check of the restoration went through twice: the fingerprint of the restored
state matched the expected one (`db44f1a4…`), and the count of the right tokens on the first
twenty positions of the answer of each training row gave 3 of 40, exactly the number
that the card calls the historical signal of the donor.

This is a partial "before" and not an acquired answer: not one answer is right as a whole
(0 of 2), and not one final digit is guessed (0 of 2).

## The price of the experiment

| Indicator | Assigned by the card | Actually |
|---|---|---|
| Updates of the optimizer | 400 | 400 |
| Passes forward | 1672 | 1672 |
| Backward passes | 808 | 808 |
| Free generation | 0 | 0 |
| Calls to an external teacher | 0 | 0 |

The expense by phases: the preparation 15 passes and 4 backward passes per arm with zero
updates; the calibration 814 passes, 400 backward ones, 200 updates; the comparison:
arm A 14 passes and zero updates, arm B 814 passes, 400 backward ones,
200 updates.

The time of the work: the preparation 2.35 s and 1.92 s; the calibration 9.76 s; the comparison 0.37 s
and 19.13 s. This is an observation with one process per arm and a fixed order,
no causality in time is derived from it: in the former run the same phases took
0.58 / 1.85 / 12.34 / 0.39 / 10.62 s with numbers that are the same bit for bit. The spread of the time
between two identical runs is what shows the price of such an observation.

## Result 1: the boundary is removed, and this is the main measured effect

On the set with a length of 65:

| | Arm A (the original) | Arm B (the shifted input) |
|---|---|---|
| Pairs accepted to the training | 0 of 2 | 2 of 2 |
| Refusal by the capacity | 2, the code `DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED` | none |
| Updates of the optimiser | 0 | 200 |
| Arrays of the adapters changed | 0 | 4 |
| Base arrays changed | 0 | 0 |
| The reference model changed | no | no |
| Checkpoint read back byte for byte | nothing to read | yes, step 200 |

Arm A rejects the boundary lesson as a whole and does not make a single update.
Arm B performs two hundred real updates on the same pairs: only
four arrays of the trainable adapters change, the base and the reference remain frozen
bit for bit, the saved state of the optimiser and of the random number generator
is read back anew and matches the live one.

This is an unblocking at the expense of an actual update and not a speed-up of the same
work: arm A has no work at all, therefore the quantity "per update" is not
defined for it.

## Result 2: the count of the targets and the gradient were not lost at the shift

The fear was that with a shortened input the last target would disappear. This
is checked on the control set, where both arms work, by a measurement of the gradient
without a single update of the weights.

| Check | Outcome |
|---|---|
| Positions scored | 63 in both arms |
| Last target of the first pair | 49 and 50 in both arms |
| Logarithmic probabilities of all four sides | matched exactly, the difference 0 |
| Components of the gradient of the adapters compared | 224 |
| Greatest divergence of a component | 3·10⁻⁷ at a tolerance of not less than 10⁻⁶ |
| Violations of the tolerance | 0 |
| Length of the gradient of the last scored row | 0.0545 and 0.0548, non-zero in both arms |
| Weights after the measurement | did not change, the step of the optimiser remained zero |

The conclusion: the shift of the input does not lose the last target and does not change the arithmetic where both
arms are defined.

## Result 3: the assigned training of two digits did not happen

The card assigned a training unit in advance: after the training both preferable
rows must guess their final digit, and at least one position must
go from wrong to right.

| Arm and phase | The final digit is right before | After |
|---|---|---|
| The calibration, arm A, set 64 | 0 of 2 | 0 of 2 |
| The comparison, arm B, set 65 | 0 of 2 | 0 of 2 |

A strict comparison of the two candidates ("1" against "2" at the last position) gave
1 of 2 both before and after the training: exactly as many are given by a constant answer with one
digit. This is not a proof of a conditional rule.

Therefore the training goal remains **open**: zero before and zero after.

## What shifted all the same, and where it became worse

**The useful shifts of arm B on the boundary set.** In the first training row
the right tokens of the answer became 4 instead of 3 of 49, on the first twenty positions
3 instead of 2. The negative logarithm of the likelihood of the last target improved by
0.027169 in the first row and by 0.004342 in the second; the probability of the right digit
grew from 0.001369 to 0.001406, the probability of the wrong one fell from 0.001005 to
0,000973.

**The deteriorations next to it.** The total negative logarithm of the likelihood
of the answer of arm B grew a little: +0.000151 and +0.000713. The rank of the right digit in the first row
became 125 instead of 124, worse by one position, although its probability grew:
the rejected side shifted too.

**The calibration of arm A gave practically nothing and worsened things in places.** The right
tokens were 3 and 1 of 48 and remained so. The total negative logarithm
of the likelihood of the answer grew by 0.002466 and 0.003795; in the first row the final
indicator deteriorated by 0.022091, and the rank of the right digit moved from 81 to 83.

**The rows only for reading** gave in all cases zero right tokens before and
after; their indicators shifted by thousandths. No transfer of the ability to
examples that were not shown is measured.

## The three statuses separately

**The execution is completed.** Three phases went through, the actual expense matched
the assigned one to a single unit, there are no refusals and excesses of the deadline in the final chain.

**The validity of the training: invalid on the assigned unit.** Zero right
final digits before and zero after in both arms that trained. The comparison of the two
candidates remained at the level of a constant answer. The training goal is open.

**The hypothesis is confirmed on the named axis and not confirmed on the training one.**
Confirmed: a check of the capacity by the length of the input removes the refusal on a lesson with a length of
65 and gives two hundred real updates where the original arm does not make
a single one; with this the count of the targets and the gradient match the original ones within the tolerance,
and the last target is not lost. Not confirmed: that two hundred updates
are enough to learn two different final digits.

**The causality** of the unblocking is accepted within this paired attempt: the arms
differed by exactly two files, everything else matched.

## What this experiment does not prove

- It does not prove that the model learned to write code: a free generation was not
  called even once.
- It does not prove a transfer to examples that were not shown: the rows of reading remained at
  zero.
- The match of an answer in the panel is a match with a prompted continuation and
  not an independent generation.
- The time spent by the arms is not comparable: arm A has no work in the phase of the comparison.

## What is not measured

The processor time, the number of garbage collections, the peak working set of the process and
the total volume of the memory allocated were not taken in this run: no such meter was built into
the bridge of the experiment. This is a gap of the readings and not zero values.

The average likelihood of the donor from the card was not compared directly: the panel of this
experiment counts it over 48 and 49 positions of the answer, and the donor counted over 20. Instead
of this the restoration is confirmed by two other matches: the bit-for-bit
fingerprint of the state and the count 3 of 40 on the anchor positions.

## The two former attempts are saved whole

**The first attempt** stopped at the preparation, arm A: the writing of the result did not
go through, because for the three rows of reading the probability of the second variant is not
defined, and such a number cannot be written in this format. There was no training in it:
zero updates. The bytes are saved in `results/failed-attempt-0001-json-writer`.

**The second attempt** went through all three phases and gave full readings, but all the text
evidence was recorded with the Windows line feed. The check before a commit
considers such a line feed a trailing space and gave 33 896 remarks in 446 files.
The defect was in the writers themselves: the bridge of the experiment, the entry point and both scripts.
After their correction the source would have ceased to match the one that generated that
evidence, therefore the chain is performed anew. The bytes are saved in
`results/attempt-0001-crlf-evidence`.

**The published attempt** reproduced the former numbers bit for bit: the expense, both
panels, the measurement of the gradient, the refusals by the capacity, the state and the records of the steps
matched in all five pairs "phase, arm". This is what confirms that the correction
concerned only the line feed and not the measurement.

One irremovable remark of the check before a commit remains: the file
`src/Common/ContinuousLearning/Training/RepositoryOwnedFullLoraCheckpointDescriptor.cs`
is a byte-for-byte copy of a product file in which one line ends with the Windows
line feed. To correct it would mean to violate the requirement to copy
the sources from the pinned state byte for byte, therefore it is left as it is.
This is one remark on one line of one file.

## A candidate of a change of the product

The candidate is described in the neighbouring file `candidate-fix.md`. The decision about a transfer into
the product is taken by Luba; the product code was not changed by this experiment.
