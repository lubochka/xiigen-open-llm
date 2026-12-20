# The experiment about the warm start of a trial network: the finiteness of the numbers of both arms now decides whether the comparison is fit

The domain: a programming language, the recognition of the structure of a method in C#.
The executor: Claude Opus 5 (claude-opus-5), the default mode of the session.
Checker: the check was not performed.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the copied trial network
of the form 22 → 32 → 22, the raw readings before and after are in `arms.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC.

The sources: the card of the experiment about the warm start; the published evidence of the second
attempt (`results/attempt-0002/prestep`); the raw data of this attempt in this same
directory.

## What was changed

**The measuring instrument** was changed and not the training. One factor: what exactly the contract of the verdict
considers a condition of the fitness of the comparison.

The former contract checked the completeness of the comparison, the exact doses, the match of the starting
states, the fact of a change of the state by the training, the sameness of the panel, then
the fitness of the warm start and the presence of an acquisition in at least one arm.
It computed the finiteness of the numbers and recorded it next to this but did not include it in the decision.

The new contract checks the finiteness of the final state and of all the assigned
readings of **each** arm earlier than it looks at the acquisition. A not-a-number in at least
one arm makes the comparison unfit and leaves the hypothesis open, even
if the second arm clearly learned something. The field of the execution with this remains
completed: the run ended normally, it is exactly the training comparison that becomes
unfit.

The former contract is reproduced in the harness anew and not by a call of the summary check
of the second attempt. Otherwise the comparison of the two contracts would check itself.

## What it was checked on

The frozen set is taken literally from the raw data of the second attempt: six pairs
of the preparation from two files of the first project, six new pairs from two files of the second
project, a panel of sixteen rows, twelve training controls and four
examination ones.

The training is real, the counters are taken from the networks themselves: the preparation 600 updates,
the cold arm 60, the warm arm 60, 720 in all. The panel is presented
64 times at four points. Beyond the panel the negative control took another
32 readings at zero updates: this is listed separately and is not
included in the main result.

The planned and the actual budget matched: the plan 600 plus 60 plus 60 equals 720,
the fact is the same. The card orders the preparation not to be repeated and a ready snapshot to be taken;
the work order of the executor orders a real training and a recount of the price of the six hundred
preparatory updates. A full-scale training is chosen, because the prohibition
of the card exists for the sake of saving the budget, and the budget is not exceeded. This is a deviation
from the letter of the card, and it is named here directly.

### The limits of distinguishability and the intersection of the examination, before any conclusion

The ceiling of a constant answer over the whole panel is 6 of 16: so much the best
single unchanging answer gives. The ceiling of any function of the actual input of the model
is 12 of 16; no deterministic model with only the current step at the input will rise
higher. The grouping is made by the input of the model and not by
the names of the files and not by the numbers of the examination rows: the model does not see them.

The intersection of the examination with the training: all 4 of 4 examination rows literally
repeat a training pair by the input **and** by the right answer, if one counts
against the union of the preparation and the new training. This is **an exact recollection** and not
a generalisation.

A clarification that the former text did not make: four of four is about the warm
arm, which saw both the preparation and the new training. The cold arm did not see the
preparation, therefore for it only
2 of 4 rows are an exact recollection, and the others are a really unfamiliar input. So
the comparison of the arms by the examination compares a recollection of one arm with a partly
unfamiliar input of the other, and it must not be interpreted as an equal check.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right over the whole panel, rows of 16 | 0 | 6 | 8 | 11 | The outcome of the warm arm is higher by 5, but it started already with 8 right ones, which were given by 600 preparatory updates; these outcomes must not be compared by one number. The ceiling of a function of the input is 12, that is, what is reached is below the ceiling |
| Right on new material, rows of 8 | 0 | 6 | 0 | 7 | The benefit of the warm start is exactly 1 row at this dose |
| Old trained rows, of 6 | 0 | 0 | 6 | 3 | The warm arm lost 3 of 6: this is a price and not noise |
| The narrow measure "only old inputs", of 4 | 0 | 0 | 4 | 4 | It holds completely and alone would hide the loss above |
| Non-numeric coordinates of the state, of 2486 | 0 | 0 | 0 | 0 | The clean run is numerically sound in both arms |
| Rows with non-numeric readings, of 16 | 0 | 0 | 0 | 0 | There are no non-numbers in the readings at any point |

The cost of a real training transition: the cold arm 60 updates,
the warm arm 60 updates plus 600 updates of the preparation, that is, the full price
of the warm arm is 660 against 60 of the cold one. The difference of the full price is
600 updates in favour of the cold arm. A saving of new examples must not be
attributed to a free base: the base cost ten times more than the new
training itself.

The time: the preparation 35.415 ms, the cold arm 3.238 ms,
the warm arm 3.58 ms. These numbers are an observation without an established reason, and
the arms must not be compared by them. The first execution of the code pays for its preparation for
the work, and this payment falls entirely on the arm that goes first, here on
the cold one. There is no separate control of the order of the start in this experiment, therefore the difference
of time between the arms is not attributed to anything. Only the number of updates and the composition
of the data are the same in the arms.

The structure of the model: three layers, all three trainable, 2486 coordinates of the state. The levels of
units and flows are not applicable: the isolated host of the experiment calls the copied
network directly.

### The reproduction of the past attempt: a match to a byte

Four fingerprints of the states matched the published fingerprints of the second attempt:
all four matched. The initial state, the warm state, the state
after the cold arm and the state after the warm arm are reproduced bit by bit
by another harness. This is stronger than a match of percentages: the weights themselves matched.

### The measuring instrument: what exactly the two contracts distinguish

| Case | Non-numeric coordinates of the state | Rows with non-numeric readings | Former contract | New contract |
|---|---:|---:|---|---|
| A clean record | 0 and 0 | 0 and 0 | VALID_FOR_NAMED_UNIT / SUPPORTED_FOR_NAMED_METRIC | VALID_FOR_NAMED_UNIT / SUPPORTED_FOR_NAMED_METRIC |
| A not-a-number in the embedding of one arm | 1 | 0 | VALID_FOR_NAMED_UNIT / SUPPORTED_FOR_NAMED_METRIC | INVALID_NON_FINITE_STATE_OR_READOUT / OPEN |
| A not-a-number in a bias of the output layer of one arm | 1 | 16 | VALID_FOR_NAMED_UNIT / SUPPORTED_FOR_NAMED_METRIC | INVALID_NON_FINITE_STATE_OR_READOUT / OPEN |

The negative control spoils a **copy** of the snapshot of the weights of the cold arm: one
coordinate becomes a not-a-number, the snapshot of the real arm and the files on the disk do not
change, the readings are taken at full scale from a separate network. Therefore the non-numbers here are
real and not written into a record.

The second place of the spoiling appeared not by the plan but after the analysis of a fall. The first run
fell on my own assertion that a not-a-number in the state will necessarily
appear in the readings too. The assertion is wrong: the cut-off of negative values extinguishes
a not-a-number from the embedding: the comparison "a not-a-number is greater than zero" is false, the cut-off gives out an honest
zero, the hidden layer is zeroed, and the logits are obtained from the biases of the output layer alone,
that is, quite numeric ones. This is an analysis of the third class: my assertion is corrected
and not the product and not the numbers. The conclusion from the analysis is stronger than the former assertion and directly
explains the wording of the audit: the finiteness of the state **and**
of the readings must be checked, because at a spoiling in the embedding all 16 readings remain
numeric, and by the readings alone such a spoiling is not visible at all.

## The gains and the deteriorations

The gain in the trustworthiness of the measuring instrument: the correction of the verdict is a success on the axis
of trustworthiness. A not-a-number in exactly one arm now makes the comparison unfit and
leaves the hypothesis open; the former contract on the same observations declared
the comparison fit and the hypothesis confirmed. This is a gain of trustworthiness and not
a physical speed-up and not a growth of the accuracy.

The gain on new material: 1 right row of 8 in favour of the warm
start, confirmed by an independent full-scale run.

The deteriorations next to it. First: the warm arm lost 3 of 6 old trained
rows right after the intervention; the retention is taken before any restoration
of the state, therefore this is a loss of a skill and not a rollback. Second: the full price of the warm
arm is 660 updates against 60 of the cold one. Third: the number of right ones
reached is below the ceiling of a function of the input, that is, the panel still has a margin
of distinguishability, and the "success" does not run into the ceiling.

## The limit of the conclusion and the candidate of a change

What the measurement proves. The finiteness of the state and of the readings of each arm can and
must govern the fitness of a training comparison; the distinguishing control
showed this in two independent places of the spoiling. The former conclusion of the second attempt about the benefit
of one row of eight at this dose is confirmed by an independent full-scale run and
by a bitwise match of four states.

What the measurement does not prove, and this is named honestly. First: it does not prove a generalisation
of the warm start: the examination here is an exact recollection for the warm arm and
only a partly unfamiliar input for the cold one. Second: it does not prove a rate of training:
one point of the budget is measured and not a curve of doses. Third: on a clean
run both contracts answer the same, because there are no non-numbers there, therefore
a clean run by itself cannot distinguish the two contracts; only
a spoiled finiteness distinguishes them. Fourth: nothing of this speaks about a spoiling of the already
published weights of the second attempt: its own diagnostics is finite, and this is
confirmed by its own bytes.

A candidate of a change for a decision of the owner. The source place: the computer of the verdict
of the experimental host of the second attempt (`attempt-0002/Program.cs`, the list
of checks of the completeness of the comparison in lines 520–538 and the choice of the training fitness in
lines 660–664). The proposed edit: to introduce a stage of finiteness between the completeness
of the comparison and the qualification of the start, with a separate name of the unfitness
`INVALID_NON_FINITE_STATE_OR_READOUT`, checking the final state and all
the assigned readings of each arm; the field of the execution is not to be changed with this. A working
model of such a stage is `src/FinitenessGovernedVerdict.cs` of this attempt. The main
code does not change automatically; the transfer is a separate decision of the owner.

No new starts were made for the sake of composing this report: all the numbers are filled in
by the run itself.