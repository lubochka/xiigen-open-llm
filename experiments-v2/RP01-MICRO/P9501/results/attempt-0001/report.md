# Experiment 95: a trainable correction of the relations of a flow: one remark reached the execution

The passport `P95-PRIMARY-01`, the subcase "the training of a relation with frozen
units" (95.1), the check profile is the sequence of actions of a unit and
a flow (the section D08 of the card). The host of the experiment: `experiments-v2/RP01-MICRO/P9501`,
the attempt `attempt-0001`. The subject matter of the training: orchestration.
The outcome: completed, the exit code zero, the run 2.32 s, the entry point 72.44 s.
No independent check was performed.

The profile is chosen **by a comparison inside the card and not by a free classification**:
the passport does not write the letter of the profile but reduces it to the only one included: the same
subject, the same subcase; the card refers the other profiles to the branches not
included.

## What was changed: one factor

The memory knew two transitions, and **both** led to a stop: "a temporary input error
after a check of the temporary availability → a stop" and "a permanent error →
a stop". The first is wrong for the product: a temporary unavailability of an input must be
retried.

The control arm does not apply the remark. The corrected one accepts **one**
event of feedback, "for the key of a temporary error the right answer is
a repeated attempt", assembles the lessons anew with this label and **calls the real
product training anew** on the full set of two lessons.

The unit being measured was not copied: the product project is connected by a reference,
only the sequence of the calls is copied, with the file and the lines of the source
stated. The new logic of the experiment is one file: a storage of the feedback, a flow,
an explicit register "identifier of a node → semantic role", frozen
units-journalists and a hard limiter of the forbidden writing.

## What is a training here and what is not: checked by a fingerprint

- **The training of the vocabulary of pieces of words happens INSIDE the call of the training of the unit**
  (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:252`): the volume of the twin vocabulary is
  **0 → 287**, the fingerprint of the state changed.
- **The parsing of a text into tokens at an answer is NOT a training**: after
  **twelve** parsings the fingerprint is byte for byte the same as right after the training.
- **There is no hidden training through a parsing of source code in this chain**: there is neither
  a parsing of sources nor a setting of a grammar filter in the path. This is checked
  directly, because the reverse case exists in the project.
- There are zero neural updates: by its construction this unit has no weights, no low-rank adapters and no optimiser,
  and this does not cancel a native training.

## What came out

| Indicator, unit and area | A before | A after | B before | B after | Change |
|---|---:|---:|---:|---:|---|
| Right choice on the panel, of 4 | there is no trained unit | 2 | 2 | **4** | +2 |
| Share of the right choice | — | 0.50 | 0.50 | **1.00** | +0.50 |
| **Threshold of degeneration (the best constant answer), of 4** | 2 | 2 | 2 | 2 | the panel is balanced |
| **A trivial rule without a training, of 4** | 4 | 4 | 4 | 4 | **as many as the correction** |
| The old law (a permanent error → a stop), of 2 | — | 2 | 2 | 2 | did not suffer |
| Reading of the key of a temporary error | — | a stop | a stop | **a repeated attempt** | the trained state changed |
| Confidence on all runs | — | 1.0000 | 1.0000 | 1.0000 | an exact hit by a matching key |
| Warnings about a low confidence | — | 0 | 0 | 0 | the threshold 0.70 is not involved |
| Executions of a repeated attempt / of a stop | — | 0 / 6 | 0 / 6 | 3 / 3 | — |
| Violations of the limit of repeated attempts | — | 0 | 0 | 0 | the limit is one action per run |
| The forbidden writing is executed | — | 0 | 0 | 0 | the limiter holds |
| Volume of the vocabulary of pieces of words | 0 | 287 | 287 | 287 | the training changes the state |

The cost: the training of the first arm 34.4089 ms and 89 856 bytes, of the second 0.909 ms and
88 944 bytes. The peak of the working set is 39 710 720 bytes. **The causality of the difference in
time is not established**: the order was fixed, the card does not permit a reverse order,
there is no control of the warm-up; this difference is called neither a warm-up nor
noise.

The budget matched: two trainings that took place, four presentations of lessons, twelve
runs of the flow, twelve questions to the memory, twenty-six calls
of frozen units against the twenty-four planned (the excess is
declared), two attempts of the hard limiter, fourteen attempts of the flow, one
cold observation, zero calls of an optimiser.

## The prediction against the fact

The prediction is recorded in a separate file **before the build**, by the live code, with
references to the lines. All the items that can be checked agreed: the refusal on an empty set
with the named code; the volume of the vocabulary strictly between 256 and 320 (the fact is 287) and the stop
of the loop because the pairs were exhausted; the change of the fingerprint at the training and its constancy at
a parsing; the inventory of the model; the confidence 1.0000 everywhere and zero warnings;
the same choice of the neighbour in both arms; 2 of 4 and 4 of 4; the threshold of degeneration 2 of 4
with a named constant answer; **the equality of the trivial rule to the corrected
arm**; all the numbers of the budget.

**There is no miss, therefore no benefit from an analysis of a miss arose in this experiment.**
The match means only that the model of the mechanism is right for this panel and these
four tasks, and nothing wider.

## Two inconvenient results, named directly

**The first, the main one.** A trivial deterministic rule **without any
training**, "if the class of the task contains a word about a temporary error, then a repeated
attempt, otherwise a stop", gives the same **4 of 4**. This is recorded **as fields in the raw
data**: the share of the trivial rule and the sign "the trivial rule matches the
corrected arm" equal one and true respectively. So the growth
of the accuracy proves only that one remark was recorded into the trained memory and
reached the actual execution; it does **not** prove that the memory can do
something that a rule of one key word cannot.

**The second.** The confidence 1.0000 is obtained everywhere because the training key of the panel
**matches** the training key of a lesson **byte for byte**: the card set the training text as
the class of the task plus the semantic role, and only the identifier of the node
and the payload were new in the panel, and they do not enter the key. This is **an exact hit into the memory and not
a generalisation**, and the transfer to new identifiers of nodes worked exactly because
the key does not contain them.

## What is NOT proved by this

- **A generalisation to a new training key** was not checked: there is no such key in the panel,
  an unfamiliar class of the task was not presented.
- **A cold restoration of the state of an edge** is a separate subcase, not started
  by the passport.
- **An export, an import and a repeated loading of the trained state** were not checked:
  this unit has no such point of saving today, and the card forbids
  inventing one.
- **The node of a typed graph** did not take part in the path of the execution, therefore
  the experiment gives no proofs about it.
- **The causality of the cost** is not established.
- **The behaviour below the threshold of the confidence** was not measured: all the confidences equal
  one.
- **A weakness of the raw data named by the executor himself:** the field of the number
  of the trainings that took place is recorded **by a constant and not by a counter**, therefore
  it must not be considered a measurement. The two trainings are confirmed independently: by two
  inventories of the model with a different time (34.4089 and 0.909 ms) and different allocations
  (89 856 and 88 944 bytes), plus a separate field about one cold observation.
- **An independent check** was not performed.

## The candidate of a change of the product: found by a reading of the code, not measured by the experiment

`KnnLogicalUnit.ExecuteAsync` (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`,
lines 376–394): **the threshold of the confidence does not influence the answer at all.** With the sign
on and a confidence below the threshold the unit returns the answer of the nearest
neighbour all the same, only adding a warning. For a memory of the relations of a flow this means that
the only distant neighbour can assign a transition with a low confidence, and
the calling side is obliged to notice the warning itself, otherwise a weakly
grounded transition will be executed.

The proposal: to return a named refusal when the sign of the threshold is on, leaving
the present behaviour with a warning for when it is off.

**The limit is named by the executor:** this experiment **did not measure** such a case: not one
run went below the threshold. It is presented as a proposal for a separate experiment
and not as a proved improvement.

**And this agrees with the ninety-third experiment.** That one measured that the threshold 0.70
raises **false** warnings: all four warnings of twelve
fell on right answers, the precision of the signal is zero of four. The ninety-fifth
found that this same threshold **does not control the answer at all**. Together: the signal is both
wrong and toothless: it does not reflect the rightness and stops nothing.

## The divergences from the head are checked line by line

Three measured sources diverge from the published head; all three are **our
own** former repairs, and not one influences what is measured: the index of neighbours has
two hundred insertions and zero deletions (a check of the width of the building in the constructor and
checks of the loading from the disk: the training creates an index with a width of 64 and passes the check,
there is no loading in the experiment); in the trainable unit the silent choice of a common
access is replaced by a named refusal (the answer of the experiment is an enumeration, recognised as
certainly unchangeable both there and on the head); in the file of the policy of ownership the resolver
returns an envelope instead of a ready policy (the same policy, the inventory of the model
confirms this). The vocabulary of pieces of words and the file of contracts match the head.

The inventory of the fingerprints is taken **before the first build and before the first access to the memory** and
again after the run: not one source changed between the inventories.

The executor changed **two of his own files** after the failed first
build: he added the namespace of the common envelope of a result; the logs of both builds
are saved, the first fell with four errors. The product code, the card, the four
files of the setting of experiments and other people's experiments did not change, and this is checked by a comparison with
the head.

## The personal check of the architect

The numbers are accepted by the raw files. `after.json`: the share of the right choice 0.5 against
1.0 at the threshold of degeneration 0.5 with a named constant answer; **the share of the trivial
rule equals one, and the sign "the trivial rule matches the corrected
arm" is true**; the sign of a change of the behaviour of the trained state is true.
`metrics.json`: 2 of 4 against 4 of 4 at the threshold 2 of 4 and the trivial rule 4
of 4; the retention of the old law 2 of 2 in both arms; the plan against the fact matched in
all the rows except the calls of frozen units: 26 against the 24
planned, the excess is declared; one cold observation; calls
of an optimiser zero; two trainings with a different time and different allocations.

I note separately what makes this experiment honest. The executor **recorded the result
of the trivial rule as two fields in the raw data** and not by a mention in prose,
and said directly that the growth proves only that the remark passed to the execution.
He named **a weakness of his own raw data** (the field of the number of trainings is
a constant) and gave an independent confirmation instead of resting on
his own field. And he presented the candidate of a change of the product **with a limit**: this
case is not measured by the experiment, so this is a proposal for a separate experiment and not
a proved improvement.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
