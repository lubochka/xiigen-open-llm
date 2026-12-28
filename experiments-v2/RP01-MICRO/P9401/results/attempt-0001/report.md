# Experiment 94: a typed set of results: what a lesson puts into the memory as the value of an answer

The passport `P94-PRIMARY-01`, the subcase "many→many by the cardinality of the set". The card:
`docs/plans/replanning-possible-diffs/experimets/cards/P94-typed-many-results.md`
(369 lines). The host of the experiment: `experiments-v2/RP01-MICRO/P9401`, the attempt
`attempt-0001`. The subject matter of the training: orchestration.
The outcome: completed, the exit code zero, one run.
The training is valid for the named unit. The hypothesis is confirmed for
the named measure. No independent check was performed.

**The passport does not assign a check profile**: it lists the applicable subcases
for each profile and pins none. Judging by the assigned data, the executor
took the profile of the choice of an intention and a route and called this **its own classification and
not an assignment of the passport**. It is recorded so.

## What was changed: one factor

The factor: **what a lesson puts into the memory as the value of its answer.** The answer of a lesson is
a set of typed references to abilities. Arm A puts only the first reference
of the set, arm B the whole set ordered by a byte-by-byte comparison
of the identifiers. Nothing else differs.

The real product mechanism was executed, through a reference to the project: the trainable
unit of the nearest neighbours (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`:
the training in line 160, the output in 351, the building of the vector 454–488), inside it
a real vocabulary of pieces of words (`01.Tokenizer/BpeTokenizer.cs:42`) and a real
index of neighbours (`06.VectorSearch/HnswIndex.cs:89`). **Not a single line of the product
algorithm is copied**: only the sequence of the calls is transferred
as a copy, and for each copy the file and the lines of the source are stated.
The new logic of the experiment is only an adapter that decides what a lesson puts into the memory.

## About the training inside the parsing: checked and not supposed

The warning of the audit about the chain "the parsing of a source → the prediction of kinds →
the setting of a grammar filter → the training of the filter" does **not
refer** to this chain: there is neither a parsing of source code nor a grammar filter in the path.
But the conclusion is applied to the executor's own path, and this is the main thing:

- **There is a training here, and it is called a training and not a preparation of inputs.**
  The learned vocabulary of pieces of words arises INSIDE one call of the training
  of the unit (`KnnLogicalUnit.cs:252`) and nowhere else. Two trainings, one per
  arm, eight lesson intakes. The ordered volume of the vocabulary is 320, actually
  **278** were learned: the training broke off before the limit, because no pairs for a merge
  were left.
- **The parsing of a text into tokens is not a training, and this is proved by a fingerprint.**
  The state of the vocabulary before nine parsings and after them is one and the same fingerprint.
  The application of the merges only reads the table.
- There are zero neural updates: this unit has no weights of a model, no low-rank continued training and
  no optimiser.
- A limit is named: the fingerprint is taken from **a twin** of the vocabulary trained on the same
  text, because the private state of the unit is not accessible from outside.

## What it was checked on

The training set is assigned by the passport and did not change: four lessons where the answer is
a set of two, one, one and zero references. The features of a lesson are passed empty
on purpose, so that the reference does not get into the vector. The panel is the same four questions plus
a fifth, **rearranged** one, which was not in the training; the rearrangement was not added
to the training.

The cold state: there is no trained unit in the host; an empty training is forbidden by
the product contract with a named code, and a fake empty unit is forbidden by
the card; therefore the five cold observations are an answer of the infrastructure and not
a prediction of the model.

## What came out

| Indicator | Cold | Arm A | Arm B | Threshold of degeneration |
|---|---:|---:|---:|---:|
| Whole sets matched, of 5 | 0 | **3** | **5** | **2** |
| Recall by references (of 6) | 0 | 0.6667 | **1.0** | 1.0 is reachable by a constant answer |
| Precision by references | — | 1.0 | 1.0 | 0.75 for a constant answer |
| Nodes actually called | 0 | 5 | 8 | the ceiling of the card is 16 |
| The empty set remained explicitly empty | — | yes | yes | — |
| **A trivial rule of two words** | — | — | **5 of 5** | — |

Row by row: four training questions: arm A is right on three and errs on the one where
the answer consists of two references; arm B is right on all. The fifth, the rearranged one:
arm A again gives out one reference, arm B both, the confidence is **0.5774** against
1.0 on the training ones.

Four answers of five are **an exact return of a learned string and not a generalisation**:
the text of the question is literally equal to the training one.

**The search of a neighbour is frozen: this is proved by a measurement.** For each of the five questions
the pair "neighbour chosen, confidence" matched in the arms: five matches of five.
This is essential, because the source of randomness of the index of neighbours is common and
uninitialised, that is, the levels of the nodes in the arms are certainly different, and the answer
is still the same. Repetitions of the fifth question gave the same neighbour, the same confidence,
the same answer. The manifests of the trained models matched in all the significant fields.

The cost consists of observations **without an established reason**: the time of the training is 169.415 ms
for arm A against 0.556 ms for arm B (arm A went first, this is almost certainly
the primary warm-up of the common path; there was no separate control); allocated for
the training: 70 640 and 69 712 bytes; for the five questions 32 568 and 34 008 bytes: arm B
takes 1 440 bytes more, the direction can be explained (six references against four,
the policy of ownership copies the array both on intake and on output), but one run
is not enough to establish the cause. The peak of the working set of the process is 37 879 808 bytes, the whole
program 0.877 s. The build 48.1 s of 600, the run 2.9 s of 900, the entry point 86.4 s
of 1800.

The budget: ten real calls are assigned, actually twelve,
**two** beyond the budget: they are declared separately and not dissolved. The permitted
level of the hierarchy of the training is a logical unit; the executed depth is one
level. The vocabulary of pieces of words, the index of neighbours, the policy of ownership and the adapter
are named internal details and not levels.

## The prediction against the fact

The prediction is recorded in a separate file before the first build, the numbers are computed from
the live code. **All thirteen items agreed**, including the exact ones: the refusal of the policy
by default with exactly the named code; the volume of the learned vocabulary in the predicted
window 274–281 (actual 278); the confidence 1.0 on the four training questions; and
**the confidence of exactly 0.5774 on the rearranged question**: it is derived from
the construction of the code as two divided by two times the root of three, because the division into
pieces leaves a leading space, the rearranged word was not a training piece,
there is no pair "a space plus the first letter" in the corpus, so it will be tokenized into two
tokens; the actual tokens matched the predicted ones, there are exactly two in common with the first
lesson.

**And the executor said directly: there is no miss, and so no benefit from an analysis of a miss
arose here.** The match means exactly one thing: the model of the mechanism is right for
**this** panel. It is not checked on a panel of a larger size, where the traversal of the graph
will cease to be exhaustive and the common source of randomness will be able to change
the answer. This is more honest than declaring a full hit a proof of the reliability
of the model.

## The gains and the deteriorations

The gain: with one and the same learned search and the same memory the keeping of the full
set gives five sets of five against three of five and a recall of 1.0 against
0.6667. The deterioration: arm B allocated 1 440 bytes more for the five questions,
the reason is not established by one run. No change: the precision by references is 1.0 in both
arms: the truncation does not add false references, it only loses real ones.

## What is NOT proved by this

1. **A learned ability to distinguish requests is not proved.** A trivial
   deterministic rule of two key words gives on this panel **five of
   five**, exactly as many as arm B, without any training. So five
   of five by itself says nothing about an ability, and the panel cannot distinguish
   this. This number is recorded **as a field in the raw data** and not only in words.
2. **A defect of the product is not proved.** Arm A is a deliberate artificial
   limitation of the experiment, the card explicitly provides for this. The measurement showed
   **the reverse** of the assertion about a defect: the product unit transfers
   a typed set whole.
3. **A generalisation is not proved.** Four answers of five are an exact return of a learned
   string; the fifth came by two common tokens, that is, by a match of words and not
   by an understood rearrangement.
4. **The reason for the difference in the cost is not proved:** there is one run, the order of the arms
   is fixed, the warm-up was not controlled.
5. **The refusal of the policy of ownership by default is measured on the working tree and not on
   the published head.** On the head the resolver returns the policy of common
   ownership, and the same check would pass with another state. The main comparison
   of the arms is not affected by this: in both arms the policy is passed explicitly, and this path on
   the head and in the working tree is the same byte for byte.
6. **It is not measured whether the set given out is protected from damage by the recipient**: this is read in
   the code and was not checked by a measurement.
7. The other subcases of the card are not assigned and not touched.
8. No independent check was performed.

## The divergences of the measured bytes from the head are checked line by line

Of the fifteen files described four diverged from the head at the moment of the run.
For each it is checked line by line whether the divergence influences what is measured: in the trainable
unit **only** the overload of the training without a policy is changed (the experiment calls
the overload with an explicit policy), the methods executed match the head
byte for byte; in the file of the policy of ownership only the resolver by default is changed,
which the experiment does not call; **our own** prohibition of
an unfit width of the building and checks of the loading are added in the index of neighbours: the prohibition is not triggered (the experiment
calls a width of 64), the experiment does not call the loading, and all six methods executed
match the head byte for byte; the fourth file is the index of the execution of the experiments,
the source of the assignment and not executable code.

**Separately and important: the file of the index of neighbours changed AFTER the run.** The manifests before
the build and after the run gave one fingerprint: not one of the fifteen files changed during the
experiment. But now another version lies in the tree, recorded by
a parallel work (this is our own repair of the checks between nodes). The measured bytes
of this file no longer lie on the disk, and the measured numbers describe exactly them.
The executor did not roll back somebody else's edit and checked that in the present version too all
six methods executed match the head byte for byte; therefore the conclusion that
the search of a neighbour is unchanged is transferred to the present bytes. The other fourteen
files match the measured ones as before.

## The personal check of the architect

The numbers are accepted on the basis of the raw files. `metrics.json`: cold zero sets of five,
arm A three, arm B five, the threshold of degeneration two, **the trivial rule five**;
the recall by references 0.6667 against 1.0 with a precision of 1.0 in both arms; the calls
of nodes five and eight at the ceiling sixteen; real trainings two, lessons per
training four, lesson intakes eight, neural updates zero; the field "the parsing
of a text into tokens trains" is **false**; the freezing matched in all the questions;
calls beyond the budget two, declared; the protection from an empty run: cold
zero matched, after the training five in arm B, "this is not zero into zero" is true.
`status.json`: the outcome is completed, the training is valid for the named unit,
the hypothesis is confirmed for the named measure.

I note separately what makes this experiment strong. The executor **recorded the result
of the trivial rule as a field in the raw data** and did not merely mention it in prose: five of
five for a rule without a training is placed next to five of five for the corrected arm, and
it is impossible to hide this. The executor said that **there is no miss in the prediction and therefore
no benefit from an analysis of a miss arose**, instead of passing off a full
hit as a proof of reliability. And the executor called arm A **its own
artificial limitation**, directly stating that the measurement showed the reverse
of the assertion about a defect of the product.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
