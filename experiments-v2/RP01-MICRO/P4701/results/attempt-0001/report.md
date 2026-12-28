# The condition of a transition got lost in the memory address: what changes if it is put back into the address

The experiment "the memory address of the next-predicate prediction cache" (number P47-PRIMARY-01,
subcase P47.1), attempt 1, 30 October 2026.

---

## For a person who sees the project for the first time

There is a small memory in the project that gives hints. It tries to guess which action
comes next in the code: after a check for an empty reference the return of a value, after
a load a saving, and so on. It works like a notebook: "at such and such an
address the answer is such". When a question comes, the notebook looks for the row with the most similar
address and, if the similarity is not below the threshold, gives out its answer.

The whole essence of the matter is what is taken as the address. Now the address is **a portrait of the file**:
the shares of each kind of action among all the actions of this file. There is one portrait for the whole
file. But there are many questions to one file: "what comes after a check for an empty reference?",
"what comes after the return of a value?". All these different questions get **into one and the same
row of the notebook**. Several of them are recorded, but the first always answers: with equal
similarity the lookup keeps the record that it met earlier. The others
become unreachable: physically they lie in the notebook, but their
turn never comes.

One thing was checked: if the mark "and which action is it now?" is added to the address,
will the distinction return.

**It returned.** On the panel where this defect is visible the memory began to answer right
12 times of 12 instead of 8 of 12, without losing a single right answer. The four
corrected answers are exactly those four cases where earlier an early record of another transition
hid the right one.

But the measurement has an important reservation, and it must not be passed over: **on the reference
panel it turned out to be impossible to distinguish the two variants**, because the old variant
answered all four questions right anyway. It answered so not because it distinguishes but
because it was lucky with the order: the first record of each file by chance turned out to be
exactly the transition that the reference asks about. More details are in the section "The limit of the
conclusion".

---

## What exactly was compared

Two variants of one and the same memory are compared. **Exactly one thing** differs,
the form of the address:

| | What the address consists of | Length of the address |
|---|---|---|
| The variant "as now" (arm A) | the portrait of the file (22 positions) + a tail of six zeros | 28 |
| The variant "with the condition" (arm B) | the same portrait of the file + a mark of the current action on six positions | 28 |

The length of the address is made the same on purpose, so that the comparison does not depend on
the size. The tail of zeros does not influence the similarity at all: it adds neither a common
part nor a length; therefore the variant "as now" numerically matches what the
product does today.

**The predicted action is not part of the address in either variant.** This is important:
otherwise the memory would simply read the answer from the question itself.

Everything else is common to the variants: the same twelve transitions, the same order
of feeding the files, the same labels of the answers, the same similarity threshold 0.85, the same fallback
path. The memories are built independently and from scratch, by real calls of the product write method.

### The data

The dictionary of the set (a local codec of this experiment, not product designations):
0 is a check for an empty reference (NULL_CHECK), 1 is the return of a value (RETURN),
2 is a load (LOAD), 3 is a saving (SAVE), 4 is a call (CALL), 5 is a waiting (AWAIT).

The training files, in the order in which they are fed:

| File | Project | Sequence | Transitions |
|---|---|---|---|
| f1 | A | 0, 1, 0, 1 | 0→1, 1→0, 0→1 |
| f2 | A | 2, 3, 2, 3 | 2→3, 3→2, 2→3 |
| f3 | B | 0, 3, 0, 3 | 0→3, 3→0, 0→3 |
| f4 | B | 4, 5, 4, 5 | 4→5, 5→4, 4→5 |

Twelve transitions in all. The check files do not overlap with the training ones in their
source: t1 of project A is 0, 1; t2 of project A is 2, 3; t3 of project B is 0, 3;
t4 of project B is 4, 5.

There are two deliberate conflicts in the set. The first is between the projects: the action "a check for an
empty reference" leads to the return of a value in project A and to a saving in project B.
The second, which is the subject of the experiment, is inside a file: in the file f1 the return of a value
goes after a check for an empty reference, and after the return of a value again a check.
One file, one portrait, two different right answers.

---

## The main table

| Indicator | A before | A after | B before | B after | Change and meaning |
|---|---|---|---|---|---|
| Reference panel, right of 4 | 0 | 4 | 0 | 4 | No change. The variants cannot be distinguished: the old one has no margin left, see "The limit of the conclusion" |
| Control panel, right of 12 | 0 | 8 | 0 | 12 | **+4.** Here the defect is visible, and it closed completely |
| Refusals on the reference panel | 4 | 0 | 4 | 0 | An empty memory refuses everyone; after the recording there are no refusals |
| Refusals on the control panel | — | 0 | — | 0 | Both memories always found an address; departures to the fallback path: 0 |
| Wrong answers on the control panel | — | 4 | — | 0 | Four confident hits on the record of another transition disappeared |
| Different addresses in the memory | 0 | 4 | 0 | 8 | There was one address per file, now there is one per pair "file and current action" |
| Collisions on write | 0 | 8 | 0 | 4 | A collision is a write into an already occupied address |
| Of them destructive | 0 | **4** | 0 | **0** | A destructive one is when the early record that took the address carries a DIFFERENT answer |
| Records in the memory | 0 | 12 | 0 | 12 | Both memories accepted all twelve transitions |
| Fingerprint of the state | e3b0c44298fc… | bccd7f9e3d7f… | e3b0c44298fc… | 684a457dc79a… | The state changed through the write in both, and differs between the variants |

The rows "before" of both variants are the same: this is one cold panel on an empty
memory, where the fallback path is empty too. Four calls, four refusals, zero right.

**The limit of a constant answer.** Among the four reference questions the right answers are
the return of a value, a saving, a saving, a waiting. The most frequent answer is a saving,
it occurs 2 times of 4. So an answerer that knows nothing at all and
always says "a saving" would get 2 of 4. A result at the level of 2 of 4
is not a distinction. Both variants gave 4 of 4 and exceeded the limit. On the
control panel the right answers are 1, 0, 1, 3, 2, 3, 3, 0, 3, 5, 4, 5; the most
frequent is a saving, 4 times of 12, that is, the limit equals 4 of 12. Both variants are
above the limit here too: 8 of 12 and 12 of 12.

---

## What exactly was corrected, by name

Four rows where the old variant answered wrong and the new one right. There is not a
single lost row.

| File | Current action | Right answer | Answer of the variant "as now" | Answer of the variant "with the condition" |
|---|---|---|---|---|
| f1 | the return of a value (1) | a check for an empty reference (0) | the return of a value (1) | a check for an empty reference (0) |
| f2 | a saving (3) | a load (2) | a saving (3) | a load (2) |
| f3 | a saving (3) | a check for an empty reference (0) | a saving (3) | a check for an empty reference (0) |
| f4 | a waiting (5) | a call (4) | a waiting (5) | a call (4) |

The regularity is visible to the naked eye: in all four cases the old variant
repeated the answer of the **first** transition of its file. For the file f1 the first
transition is "after a check goes a return", and to the question "what comes after a return?"
the notebook gave out the same row: "a return". This is not an error of guessing, this is a read
of another transition's record at a matching address.

---

## Why it came out so: collisions of addresses

A collision is when a record is put at an address that is already taken.

In the variant "as now" all three transitions of one file have one address. So
there are two collisions per file, eight in all. Of them four are **destructive**:
the early record that took the address carries another answer, and the right record becomes
unreachable. The other four are harmless: they repeat the already recorded answer
(in each file the third transition matches the first).

In the variant "with the condition" there are eight addresses, one per pair "file and current
action". Four collisions remain, but **all of them are harmless**: an address is taken
again only by the pair that has the very same answer.

The number of destructive collisions, 4 against 0, exactly equals the number of corrected
answers. This is the mechanism of the gain and not a coincidence of the statistics.

---

## The chain of real training

The reference answer was not substituted into the answer of the mechanism anywhere: it takes part only in
the comparison of an already obtained answer.

1. **The writer.** The real product write method `Add`, the file
   `35.ExperimentsV2/Infrastructure/PredicateCache.cs`, line 19. Twelve
   calls for each variant, 24 in all.
2. **The changed state.** The fingerprint of the memory before the write is `e3b0c44298fc…`
   (an empty memory) for both variants; after the write `bccd7f9e3d7f…` for the variant
   "as now" and `684a457dc79a…` for the variant "with the condition". Both states
   are dumped row by row into the folder `states/`.
3. **The ordinary consumer.** The real product read method `Lookup`,
   lines 21-31 of the same file, together with its measure of similarity `CosineSim`
   (lines 44-51) and the threshold 0.85 from the constructor (line 15). Thirty-six
   calls: four cold ones plus sixteen per variant.
4. **The fallback path.** The real product writer of the pair statistics of neighbours
   `BuildBigram` from the file `35.ExperimentsV2/Experiments/E30PredicateCache.cs`,
   lines 107-117, called through reflection. In both variants it is the same, which
   is proved by the match of the fingerprint `9bbd155d321c…`. After the training the fallback path
   was not needed even once: each question found an address with the similarity 1.0 in the memory.

The protection from an empty run checked before giving out the result: exactly 24 records,
exactly 36 calls, the fingerprint of the state of both variants changed, the memories have
12 rows each, the fallback paths match. At any mismatch the run would have returned code 9.

---

## What is copied and what is taken from the product as it is

The memory, the writer, the reader, the measure of similarity, the threshold, **was not copied at all**.
The experiment calls the real product code. Only two things are copied, and both with
a full header in the file `src/PredicateCacheAddressCopy.cs`:

- **the assembly of the address** (lines 33-42 of the source), because this is the changed
  quantity of the experiment. The arithmetic is carried over literally: an array of exactly 22 positions,
  a screening out of numbers outside the bounds, an addition of one for each occurrence, a division
  of each position by the sum. Only the call of the code parser is not carried over: the card
  explicitly assigns the dictionary of the set and gives the sequences directly;
- **the reading side of the fallback path** (lines 60-61 of the source), because it
  is not put into a separate method and it is impossible to call it separately.

### A forced deviation from the pattern, named honestly

A neighbouring experiment of the same family connects the product mechanism by an ordinary reference
to the project. Here this did not work. The build with the reference failed with the error

```
21.AgentInfrastructure/Logical/KnnLogicalUnit.cs(223,37):
error CS0103: The name 'VerifyTrainedMemoryConsistency' does not exist in the current context
```

This is an uncommitted live edit of the **second executor** in the common working tree:
the method is already called but not yet written. The project of the experiments refers to this project,
therefore its build is blocked by someone else's work. The foreign file was not edited, not
rolled back and is not part of the measurement.

The workaround: instead of a reference to the built library the product sources are connected
directly **at their product paths**. They were not copied to the disk, not edited
and are compiled byte for byte as they are; their fingerprints are reconciled twice,
by the launcher before the build and by the working process before the first call to the
mechanism (3 fingerprints of 3 and 10 reference lines of code of 10 matched).

The price of the workaround: the types of the product memory turned out to be in the assembly of the experiment and not in the assembly
of the product. This does not influence the behaviour, none of them reads its own assembly,
but this is a difference from the neighbouring experiment, and it is recorded in the acceptance document.

---

## The resources

| Quantity | Value |
|---|---|
| The whole run | 975.294 ms |
| The variant "as now": write / read | 2.367 ms / 0.607 ms |
| The variant "with the condition": write / read | 0.116 ms / 0.183 ms |
| Memory allocated by the thread: "as now" / "with the condition" | 88 976 bytes / 76 488 bytes |
| Peak of the working set of the process | 36 933 632 bytes |
| Processor time of the process | 562.5 ms |

**2.367 ms and 0.116 ms must not be compared.** The variant "as now" was executed
first and absorbed the one-time warm-up of the environment and of the reflection. This experiment
makes no conclusion about the speed: it is not designed for it.

Not measured (and this is not a zero):

- the peak of the working set for each variant separately: there is one process, and nothing can divide
  the peak between the variants;
- the quantity in bytes taken by the structure of the memory itself: there is no direct measurement;
- the time of the build by a separate measurement: it is recorded only in the build log.

---

## The limit of the conclusion: what the measurement proves and what it did not measure

**Proved.** On twelve control questions an addition of the current action to
the address of the memory removes all four destructive collisions of addresses and raises the number
of right answers from 8 of 12 to 12 of 12, without losing a single answer that was right before.
Both numbers are above the limit of a constant answer, which equals 4 of 12. The gain is explained
by a mechanism and not by statistics: the four corrected rows match by name the
four destructive collisions.

**Not proved, although it looks proved.** The reference panel **did not measure**
a distinction. Both variants gave 4 of 4, and this is not evidence in favour of the old
variant but an absence of a margin for a measurement. The reason is in the structure of the set itself:
the portrait of each check file matched the portrait of the training one of the same name,
and the first record of each training file turned out to be exactly the transition that
the reference asks about. The old variant answered right by the luck of the feeding order and not
because it distinguishes the questions. If the order of the transitions inside the files were
the reverse one, the old variant would give 0 of 4 on the same panel. This is a weakness of the set
and not a result, and it should be removed in the next experiment of this family.

**What the measurement did not concern at all:**

- **The conflict between the projects remained unchecked in essence.** The variant "with the
  condition" really separated the addresses "the file f1, the current one is a check for an empty
  reference" and "the file f3, the current one is a check for an empty reference", but their similarity
  equals 0.833333 with the threshold 0.85, a margin of only 0.016667. The same goes for the pair of addresses with
  the current action "a saving" in the files f2 and f3. This is a **brittle** separation: it rests
  on the threshold and not on the structure of the address. At the threshold 0.83 both variants would merge,
  and the conflict between the projects would return. The experiment did not vary the threshold.
- **The size.** Twelve transitions, four files, six kinds of actions, two
  projects. The behaviour at the real size of a code base does not follow from this.
- **A real parser of code.** The sequences of actions are set by the dictionary
  of the set directly. How the portraits of files built by a real
  parser from real C# code would behave was not measured.
- **The speed and the memory as the size grows.** The read goes over the whole list; with
  a doubling of the number of addresses the enumeration doubles too. The variant "with the condition" creates
  twice as many different addresses (8 against 4), that is, it pays for the distinction
  with an enumeration. At this size the difference cannot be distinguished, at a large one it was not measured.
- **The product applicability.** No calls of this memory were found in product code outside
  the experimental class. This is not a product path but a stub, and
  the result speaks about the stub.
- **The level of the training hierarchy.** A search for the nearest neighbour by the cosine with a threshold is
  a technique and not one of the five permitted architectural levels, and here it is not wrapped
  into anything. The verdict: a basic mechanism must be marked as basic.
  It has no saving of the state at all: neither a snapshot, nor an export, nor an import, nor
  a continuation of the training.
- **An independent check was not performed.**

---

## Where the proofs lie

All the paths are from the root of the working copy `C:/Projects/llm_mvp_core`.

| What | Path |
|---|---|
| Project of the experiment | `experiments-v2/RP01-MICRO/P4701/Experiment.csproj` |
| Working process | `experiments-v2/RP01-MICRO/P4701/Program.cs` |
| Copy of the assembly of the address with a header | `experiments-v2/RP01-MICRO/P4701/src/PredicateCacheAddressCopy.cs` |
| Launcher | `experiments-v2/RP01-MICRO/P4701/Run-Experiment.ps1` |
| Acceptance document | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/status.json` |
| Total numbers | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/metrics.json` |
| All 36 calls row by row, the collisions, the table of the similarity of addresses | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/arms.json` |
| Cold panel | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/before.json` |
| Summary after the training | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/after.json` |
| States of both memories before and after | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/states/` |
| Reconciliation of the product sources | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/source-hashes.json` |
| Resources | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/timing.json` |
| Build log and output of the run | `experiments-v2/RP01-MICRO/P4701/results/attempt-0001/build.log`, `run-stdout.log`, `run-exitcode.txt` |

The head of the branch at the moment of the run is `9c4cd705903bffd4f5d19a5a3e0aadea5b69b34b`,
the same as at the first reading of the product sources.

---

## The three fields of the acceptance document

- **The execution: COMPLETED.** The build 0, the run 0, one measuring run,
  24 records of 24, 36 calls of 36, the product snapshot matched completely,
  the protection from an empty run is passed.
- **The training: VALID_FOR_NAMED_UNIT** for the product memory of the next-predicate
  prediction cache. The writer, the changed state and the ordinary consumer
  are named and confirmed by fingerprints; cold 0 right of 4 against 4 of 4 and
  12 of 12 after the write.
- **The hypothesis: SUPPORTED_FOR_NAMED_METRIC_ON_CONTROL_PANEL_ONLY.** It is supported on the
  control panel (8 of 12 against 12 of 12 with a limit of 4 of 12), it is not measurable
  on the reference panel because the old variant has no margin.
