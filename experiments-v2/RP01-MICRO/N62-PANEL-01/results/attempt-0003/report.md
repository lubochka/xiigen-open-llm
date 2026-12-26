# N62-PANEL-01, attempt 3: positions 05, 06 and 07 of the queue

The date: 27 October 2026. There was no training: zero calls of Train, zero steps
of the optimizer, `stateUnchanged = true` in all four readings.

## Positions 05 and 06 are closed by an identity of bytes and not by a repeated reading

The audit of 23 October assumed that positions 04, 05 and 06 have matching initial and
final states and that therefore one panel can be reused. This
assumption is checked by a direct comparison of the files and not taken on trust.

| experiment | arm A, step 1 | arm A, step 2 | arm B, step 1 | arm B, step 2 | file of the lessons |
|---|---|---|---|---|---|
| N62-R1-01 (position 04) | `294447b6…` | `f0135918…` | `294447b6…` | `f0135918…` | `abb353b3…` |
| N62-R2-01 (position 05) | `294447b6…` | `f0135918…` | `294447b6…` | `f0135918…` | `abb353b3…` |
| E-OPT-STEP-01 (position 06) | `294447b6…` | `f0135918…` | `294447b6…` | `f0135918…` | `abb353b3…` |
| LF-03-01 (position 07) | `24511f71…` | none | `24511f71…` | none | another |

All twelve files of weights of positions 04, 05 and 06 have exactly two different
fingerprints for the whole trio, and their file of the lessons is one and the same. So a reading of these
weights on this material cannot give another result: these are the same bytes on
both sides. To repeat the measurement would be not a check but a rewriting of the same
number.

The conclusion of attempt 1 is carried over to positions 05 and 06 word for word: the training qualification did not
take place, 0 of 2 exact answers before and after, 0 of 8 matching words, the right sign
of the gap 1 of 2 both before and after.

What this does **not** close. For position 05 the audit demands that the result be bound separately
to the actually executed arm B: the saved passport does not ensure this,
and the identity of the weights does not replace such a binding. This remains an open item of
position 05 and has nothing to do with the training qualification.

## Position 07 is measured separately

It has another material, one lesson about the postfix increment, and one
update per arm instead of two.

| state | gap | likelihood of the right one | likelihood of the wrong one | exact answer at the beginning | matching words |
|---|---:|---:|---:|:---:|---|
| the base before the training | +0.129081 | −7.727688 | −7.856769 | no | 0 of 12 |
| arm A, 1 update | +0.132634 | −7.725840 | −7.858474 | no | 0 of 12 |
| arm B, 1 update | the same bytes | the same bytes | the same bytes | no | 0 of 12 |
| **the qualified start** | **+2.165904** | **−0.000013** | −2.165917 | **yes** | **12 of 12** |

The free answer before and after the training matches character by character and is
an incoherent set of tokens. The gap shifted by 0.0035: this is not an acquisition
of the answer, and the saved report of the experiment says the same: the first token is wrong before and
after.

On the same lesson the qualified start outputs the answer word for word: "It writes 10
because postfix increment assigns the old value to y." Its likelihood of the right
answer is −0.000013 against −7.73 of the saved states, a difference of
five orders of magnitude.

**The conclusion for position 07: the training qualification did not take place.** For
this case the audit named a fallback way, a new check from the package `h512-postfix-one/v1`,
and it is exactly this one that is read here as a reference of what a mastering looks like.

## What is honestly not proved

The exact answer is counted by the beginning of the string: the generation does not stop at the end of
the sentence and goes on outputting noise. The right sentence is output entirely.

The panel does not explain why one update gave nothing. The resource conclusions
of the original experiments, less allocated memory, remain right as mechanical
observations inside runs that taught nothing.

The comparison "one update against the qualified start" is a comparison of different
budgets of training and not an A/B comparison of a factor.

## The files

`results/attempt-0003/comparison.json` and this report; the receipts of the product
meter are in `training-artifacts/experiments/code-documentation-simulation/n62-panel-01-a0003-lf0301-*`.
