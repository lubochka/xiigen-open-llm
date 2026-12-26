# Experiment 96: the trained memory of the order of actions answers rightly, but a parallel start of its two copies sped nothing up

The passport `P96-PRIMARY-01`, the subcase "sequential against parallel
alternatives" (96.1), the check profile is the sequence of actions of a unit and
a flow (the section D08 of the card). The host of the experiment: `experiments-v2/RP01-MICRO/P9601`,
the attempt `attempt-0001`. The subject matter of the training: orchestration, the order of actions
and the parsing of the result of a flow.
The outcome: completed, the exit code zero, the build 35.53 s, the run 1.712 s.
No independent check was performed.

## What was changed: one factor

What changed is **the way of the start of two branches**. The data, the lessons, the training texts, the features
of a lesson, the width of the vector 64, the number of neighbours 1, the threshold of the confidence 0, the composition of the panel and
the resolving choice itself match in all the schemes.

- **A**: both branches one after the other in the same thread of execution.
- **B**: both branches go into the thread pool under a limiter of simultaneity of 2,
  then both are waited for together. This is a parallel scheme in the form in which it is
  usually written.
- **B after the correction**: the same contract "we wait for both branches" and the same resolving
  choice, but a work that ends synchronously is not passed into the thread pool:
  the tasks are started, their actual state is checked, and if they are completed,
  the result is taken directly.

**The deciding detail of the mechanism, read before the calculation.** `ExecuteAsync` does not wait
anywhere: the whole work is done synchronously, and an already completed task is given outside:
`Task.FromResult` (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:420`).
So a joint waiting for two such tasks gives no simultaneity at all, and
simultaneity can appear only from a passing of the work into the thread pool. From here come
the construction of arm B, the prediction and the correction.

The unit being measured was not copied: the product project is connected by a reference,
only the sequence of the calls is copied, with the file and the lines of the source
stated. The new logic of the experiment is one file `src/AsyncAlternativesFlowLogic.cs`;
it touches neither the vocabulary of pieces of words, nor the index of neighbours, nor the choice of a neighbour.

**Why the policy of the ownership of an answer is passed explicitly.** The answer of the unit is a record of
three strings. The resolver by default recognises as certainly unchangeable only
a string, an enumeration, the simple types of the runtime and a closed list of value types
(`IKnnAnswerSnapshot.cs:267-296`), and for any other type it refuses. This is not
a guess: the experiment separately called the overload by default and got a real
product refusal `KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED`. The training goes
through the regular overload with an explicit typed policy of copying; in the inventory
of the model its kind is recorded as `custom`.

## What is a training here and what is not: checked by a fingerprint

- **The state changes in exactly one place, inside the call of the training of the memory.** Before
  it a trained instance **does not exist** (the constructor is closed,
  `KnnLogicalUnit.cs:81`), after it there are three filled carriers: the vocabulary of pieces
  of words, the index of neighbours, the map of lessons.
- **All three arms of reading do not change the state.** The fingerprints are taken at four points,
  after the training and after each arm, three carriers for each of the two
  memories: **not one of the twenty-four fingerprints differs** from
  the fingerprint right after the training. This is a measurement and not a promise "the units
  are frozen".
- **The parsing of a text into tokens is not a training**: the fingerprint of the twin vocabulary
  before twelve parsings and after is the same byte for byte.
- **There is no hidden training through a parsing of source code in this chain at all.**
- There are zero neural updates: the memory of the nearest neighbours has neither weights, nor
  low-rank adapters, nor an optimiser, no layers of a model exist.

Two particular facts from the same place. The vocabulary of pieces of words of the two memories is **the same**:
there is one training text, the training of the vocabulary is reproducible. The index of neighbours is
**different** with one and the same vectors: its building rests on a source of randomness common for
the whole process (`06.VectorSearch/HnswIndex.cs:41`). With
this both memories chose one and the same neighbour on all twelve tasks.

## What it was checked on

The set "U-OR: the memory of the order of actions of one subject of orchestration", eight lessons,
four for each route. The panel of one arm is twelve tasks: **an independent
examination of four**, which are not literally in the lessons, and **eight controls
of the preservation**, literal training inputs with their own reference.

The initial state: a trained instance does not exist. Four cold
accesses gave **0 right of 4** with the code `NO_TRAINED_UNIT` and zero accesses to
the search of a neighbour.

## What came out

| Indicator, unit and area | A before | A after | B before | B after | Change |
|---|---:|---:|---:|---:|---|
| Right routes on the independent examination, of 4 | 0 | 4 | 0 | 4 | from zero to four |
| **Threshold of degeneration on the examination, of 4** | 2 | 2 | 2 | 2 | exceeded by both arms |
| **A trivial rule without a training, the examination of 4** | 4 | 4 | 4 | 4 | **as many, it uses no training at all** |
| Right on the controls of the preservation, of 8 | not measured | 8 | not measured | 8 | an exact return of what was learned |
| Threshold of degeneration on the controls, of 8 | 4 | 4 | 4 | 4 | — |
| A trivial rule, the controls of 8 | 8 | 8 | 8 | 8 | there is no growth above the untrained rule |
| The routes of both branches matched, of 12 | not measured | 12 | not measured | 12 | the sign of the supplier does not influence the choice of the neighbour |
| Supplier chosen | no answer | A | no answer | A | the resolving choice is deterministic 12 of 12 |
| Branches waited for / lost | 0 / 0 | 24 / 0 | 0 / 0 | 24 / 0 | the rule "who finished first" was not applied |
| Greatest observed simultaneity | 1 | 1 | 1 | **2** | in arm B the branches overlapped in all 12 accesses |
| Different threads of execution | 1 | 1 | 1 | 2 | arm A is one thread; arm B two |

The resources of the three schemes of reading, twelve accesses of the flow in each:

| Indicator | A (sequentially) | B (the thread pool) | B after the correction | B − A | B corr. − A |
|---|---:|---:|---:|---:|---:|
| Managed memory allocated, bytes | 215 480 | 230 512 | 215 384 | **+15 032** | **−96** |
| Accesses by the fast synchronous path | 0 | 0 | **12** | — | — |
| Median time of an access, ms | 0.1478 | 0.1887 | 0.1790 | +0.0409 | +0.0312 |
| Least / greatest, ms | 0.1299 / 10.0925 | 0.1544 / 0.3114 | 0.1406 / 0.2841 | — | — |
| Sum of the own time of the 24 branches, ms | 11.6697 | 3.7504 | 2.2273 | — | — |
| Processor time of the arm, ms | 15.625 | 0 | 15.625 | unfit | unfit |

The cost of the real training transition: the first reception of the training is 100.8775 ms
declared (213.5148 ms by the wall clock) and 444 576 bytes; the second 1.6619 ms
(1.6828 ms) and 257 848 bytes. The first is more expensive than the second **sixty times with
the same lessons**, the price of the first compilation of the executable code of the training;
the causality was not checked by a separate control.

The budget agreed in all the rows of the passport: 16 lessons, 2 receptions of the training, 4
cold accesses, 8 cold observations of the branches, 24 accesses of the flow and 48
accesses to the memory in the two schemes of the passport, 0 calls of an optimiser. **Beyond
the budget there are two named groups, not one is poured in silently:** the third arm
"B after the correction" (12 accesses of the flow, 24 accesses to the memory) and one call
of the overload of the training by default for the sake of a measurement of the refusal of the policy (no lessons
were accepted, the cost is zero).

## The prediction against the fact

The prediction is recorded in a separate file **before the first build and before the first access
to the memory**, by the live code, with references to the lines. Of fourteen items
**thirteen agreed completely, one partially**.

**There is one miss.** It was predicted that "the median time of the corrected arm will be
about equal to arm A". Actually, from the second presentation on: A 0.1477 ms,
the corrected one 0.1678 ms, that is, 0.0201 ms more. This must not be called
an equality.

The analysis of the miss by the code: arm A waits for the first branch, then starts the second,
therefore the temporary objects of the first are already dead by the beginning of the second; the corrected arm
starts both branches and only then reads both results, therefore the object
graphs of the two branches live at the same time. The numbers of the allocations show that no superfluous
memory is allocated with this at all (−96 bytes against arm A), so this is
only about the lifetime of the objects.

**But the honest conclusion is another one and is more important.** Inside the corrected arm itself the time
of an access fell monotonically from 0.2841 ms at the first presentation to 0.1564 ms at
the twelfth, a drift of 0.128 ms. The measured gap to arm A equals 0.020 ms, that
is, **six times less than the drift inside one arm**. Therefore the miss is not
evidence that the corrected arm is slower; it is evidence that
**the measuring instrument of the time does not distinguish twenty microseconds** with one run,
twelve presentations and a pinned order. The benefit of the analysis: the prediction
is worded more exactly than the instrument allows which the executor himself assembled.
On the axis of the allocations the same item agreed with a resolution of 96 bytes.

## The gains and the deteriorations

**The gain on the axis of the training.** The trained memory of the order of actions can
assign a route: zero right of four in the cold state and four of four
after one reception of the training at a threshold of degeneration of two of four. The answer
really comes from the trained memory: before the training there is no instance, after it
there are three filled carriers, and not one arm of reading changes them.

**The gain on the axis of the correction is the only one that the factor itself gave.**
The correction removed **the whole** overrun of the managed memory of the parallel scheme:
230 512 bytes in arm B against 215 384 in the corrected one, that is, −15 128 bytes
(−6.6%) to arm B and −96 bytes to the sequential arm. The contract is not weakened:
both branches are waited for as before (24 waitings for 12 accesses), lost
branches zero, the resolving choice is the same. The median time from the second presentation on
also improved, but by the weaknesses 1–3 below this is an observation and not a proved
speed-up.

**The deterioration, which was exactly the main guess being checked.** The parallel start
sped nothing up. The simultaneity is a real one: the branches overlapped in all
twelve accesses, on two different threads, and exactly for this reason the result
is clear: arm B allocated 15 032 bytes more, the median time of an access is higher
by 0.0386 ms, and **the own time of the branches themselves grew from 2.23 to 3.75 ms
(+68%)**, that is, each branch became slower under simultaneity. The work
of one branch, the parsing of five or six tokens, a vector with a width of 64 and the search of one neighbour
among eight, is less than the overhead of a transition into the thread pool. The passport directly
permits such an outcome.

**The deterioration next to the gain of the training, and it is a serious one.** A trivial
deterministic rule of three lines, "whichever occurred earlier in the text, a word
of checking (`review` or `inspect`) or a word of work (`implement` or `edit`),
sets the route", gives on the same panel **four of four on the examination and
eight of eight on the controls**, without any training. The trained memory on this
panel is **not more accurate than the untrained rule by a single answer**. This is recorded
**as fields in the raw data** (`trivial_rule_exam_of_4`, `trivial_rule_control_of_8`,
`trivial_rule_text`) and not by a mention in prose. This is the third experiment in a row with such
an outcome, and it is the main limiter of the conclusion: the training proved here an ability
to take the place of a rule and not a superiority over it.

## The weaknesses of the raw data named by the executor himself

1. **The processor time is unfit.** The values 15.625 / 0 / 15.625 ms are a step
   of the system timer and not a measurement. The zero processor time of arm B does not
   mean that it spent no processor; there are no conclusions on this axis.
2. **The order of the arms is pinned, there is one run.** The first presentation of arm A took
   10.0925 ms of the 11.7478 ms of the whole sum, therefore **the full time of the arms must not
   be compared**: by the full time arm B looks five times faster; this is
   an artefact of the order and not a speed-up.
3. **Two different numbers of the time of an arm.** "The time of the arm by its clock" (13.0411 ms for
   A) is greater than the sum of the times of its accesses (11.7478 ms) by 1.29 ms, the overhead
   of the loop. They are not passed off as one number.
4. The field "allocated by the process in all" (3 365 248 bytes) is a cumulative one and is not the cost
   of an arm.
5. **The eight controls are literal training inputs**, the confidence is exactly 1.0, the neighbour
   is the lesson itself. This is an exact return of what was learned, and "12 of 12" must not be given as an indicator
   of quality. The honest number is **4 of 4 on the examination**.
6. **The examination does not distinguish "it chose the needed lesson" from "it chose any lesson of the needed
   group".** In two tasks of four the nearest turned out to be a lesson that does not have the same
   words; the route is right because four lessons are trained
   for each route.
7. **The fingerprint of the index of neighbours is irreproducible between runs** because of the source
   of randomness common for the process; this is not a drift of the result.
8. **The simultaneity is measured by a counter inside the body of a branch**: what is proved is an overlap
   of the measured parts and not the work of two searches on two cores at the same instant.
9. There was no independent check.

## What is NOT proved by this

- **A generalisation**: the examination is built of the same words as the lessons; about new words,
  new routes and more than two classes the experiment says nothing.
- **That a training is more useful here than a rule**: the trivial rule gave as many.
- **A speed-up or a slowdown in time**: only the axis of the allocations
  of memory is fit.
- **The behaviour at a real external delay**: both branches read a local
  memory in tenths of a millisecond; at a waiting for a network the conclusion may become
  the reverse.
- **A common quota of branches, a cancellation and a late result** are the subcases 96.2, 96.3 and
  96.4, they are not started by the passport.
- **The fitness for the product**: an orchestrator of the training with real
  alternative branches and a common owner of the quota is not established yet;
  what was measured is an experimental flow.
- **The preservation of the state between runs**: this memory has no points of saving
  today.

## The candidate of a change of the product: found by a reading of the code, not measured by the experiment

`KnnLogicalUnit.ExecuteAsync` (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`,
lines 351–427) is a method that returns a task, that does not wait anywhere and gives out
`Task.FromResult` (line 420). A caller who sees a task in the signature
naturally writes a transition into the thread pool plus a joint waiting and gets
the overrun measured here: +15 032 bytes and +68% of the own time of the branches on
twelve accesses, without a single gain.

The proposal: to change the type of the return to `ValueTask<...>` in the contract of the unit
(`00.Core/LogicalContracts.cs`, lines 105–110) and in this unit. A synchronously
completed `ValueTask` does not allocate a task object. This does not forbid
simultaneity: whoever needs it still has an explicit transition into the thread pool, and now it
is visible in the code of the caller and not hidden behind the signature.

**The limit is named by the executor:** not all the calling sides of the contract
are found and read: a change of the type of the return touches each implementation and each
consumer; the behaviour of the product tests is not checked; it is not checked whether there are
places where the task is saved, waited for again or passed further (a repeated
waiting for `ValueTask` is inadmissible). It is presented as a proposal for a separate
work and not as a proved improvement.

## Defects of the setting: for the author of the card

1. **The budget line does not foresee accesses for the obligatory controls and
   for the order "make the correction and measure again".** This is **the fifth card
   in a row** with this defect: it was noted by the thirty-sixth, the thirty-seventh and
   the thirty-eighth experiments.
2. **"4 cold requests" does not say which tasks are cold and through which scheme.**
   The layout is chosen by the executor and is called his reading; the author must
   name it.
3. **The frame of the report and the passport name different directories of the results** (the directory
   of the attempt inside the host against a directory by the date). The executor kept to the path
   of the passport, like the ninety-fifth experiment.

An observation, not a defect: the product memory builds the index of neighbours through a source of randomness
common for the whole process (`HnswIndex.cs:41`). On eight vectors
this did not influence the answer, but it excludes the reproducibility of the index between
runs, and a future experiment that needs an index reproducible byte for byte
will run exactly into this line.

## The divergences of the measured files from the published head

The inventory of the fingerprints is taken **before the first build** and again **after the run**:
the head `2004e81030c`, between the inventories not one of the sixteen files changed.

Four measured files diverge from the head; this is analysed line by line. The divergences
in the trainable unit and in the resolver of the policy (22 and 31 lines added, both
places are **only the overload of the training by default**) influence exactly **one
number**: on the head this overload silently chose the common access, and the probe call
would not have refused. The overload with an explicit policy, by which both memories are trained, does not
enter the divergence. In the index of neighbours 200 lines are added and **zero
deleted**, so the addition of vectors, the search of a neighbour and the saving of the state
match the head byte for byte; the new check of the constructor does not work
(the product creates an index with a width of 64), the experiment does not call the loading from a file
at all. The fourth file is the document of the index of the execution, the experiment only reads it.
The other twelve files of the inventory match the head.

The product code, the card, other experiments and the files of the setting of experiments did not change.
The executor did not touch git at all.

## The personal check of the architect

The numbers are accepted on the basis of the raw files and not of the executor's packet.

`before.json`: the cold state 0 right of 4 with the code `NO_TRAINED_UNIT` and
zero accesses to the search of a neighbour; the refusal of a branch does not depend on the input; two receptions
of the training of eight lessons each, 16 presentations; zero neural updates with
a named reason; the fingerprint of the twin vocabulary before and after twelve parsings
matched character for character; a real product refusal of the policy of ownership is obtained with
the full text of the message.

`after.json`: **all twenty-four fingerprints at the four points matched**:
the index of memory A `5200dd2e…` and of memory B `b1fc1c59…` are the same both after
the training and after each of the three arms; the vocabulary of pieces of words of the two memories is
one and the same, the indexes are different; the kind of the policy is `custom` for both.

`metrics.json`: the examination 4 of 4 in all three arms at the threshold of degeneration 2 of 4;
the controls 8 of 8 at the threshold 4 of 8; **the trivial rule 4 of 4 and 8 of 8 is
recorded in separate fields together with the text of the rule**; the match of the routes
of both branches 12 of 12; the supplier A all 12 times; 24 branches waited for, 0 lost in
all three arms; the simultaneity 1 / 2 / 1 and the accesses that overlapped 0 / 12 / 0;
threads 1 / 2 / 1; accesses by the fast synchronous path 0 / 0 / **12**;
the allocations 215 480 / 230 512 / 215 384: the difference to arm A is exactly +15 032 and
−96 bytes; the processor time 15.625 / 0 / 15.625 with a mark of unfitness;
the third arm is marked by the field "beyond the budget of the card" as true, the first two
as false.

I note separately what makes this experiment honest. The executor **read the deciding
detail of the mechanism before the calculation**, that the execution of a unit never waits and gives out
a ready task, and from this he derived arm B, the prediction and the correction.
He **recorded the equality of the trivial rule as fields in the raw data** and not
in prose. He **himself named nine weaknesses of his own measurements**, including that
by the full time his parallel arm looks five times faster,
and refused to make use of this. And he analysed the only miss of the prediction
to the end, having shown that the gap is six times less than the drift inside an arm, that is,
**the miss belongs to the instrument and not to the prediction**.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
