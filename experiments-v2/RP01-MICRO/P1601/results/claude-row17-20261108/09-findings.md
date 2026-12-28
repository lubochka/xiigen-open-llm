# An independent check of the experiment "does the generalized unit hear the order, the roles and the scope of action"

Date of the check: 8 November 2026. The experiment being checked is the seventeenth row of the queue of experiments
(row `Q017` in the file `cards/00-execution-index.md`, line 205), the result recorded
on 28 October 2026 in the folder `results/attempt-0001`.

Checker: Claude Opus 5, the requested mode is strengthened reasoning
(`requested_model: opus-5`, `requested_reasoning_effort: max`). The platform does not disclose separate
metadata of the model during the work, therefore the mode is confirmed only by
the text of the work order (`mode_verified_from_work_order=true`).

This is an independent check of someone else's recorded result. I am not the executor of this experiment,
I did not edit the card, did not change the product code, did not write to the version repository.

## The direct answer to the main question

**The training in this experiment is real.** The statement "two real training passes over
eight lessons" is confirmed by the saved state and not only by the text of the report.

The proof is not in the counters (they are easy to write) but in the fact that I, **with my own
calculation, completely reproduced the behaviour of the trained unit from the saved bytes**:

- I took the eight saved memory vectors of every arm and the twelve saved
  request vectors;
- found the nearest neighbour myself and computed the similarity myself;
- got **12 of 12 matches in the chosen lesson, 12 of 12 in the confidence number and
  12 of 12 in the answer itself, in each of the two arms**.

This means that the recorded answers are really produced by the search for the nearest neighbour
over the trained memory and not written into the report. If the memory had been empty, substituted or
not involved in the answers, the matches would have been not 24 of 24 but a few accidental ones.

Additionally I restored the whole second arm from the first: I took the eight vectors of the arm
without directed pairs, added the claimed single factor (a stable hash of a
directed pair of neighbouring words, the weight two, into the second half of the vector, then the common
normalization) and received **8 of 8 vectors of the second arm to the last digit
of a single-precision number**. That is, the claimed factor is really the only
difference of the arms, and it is really applied by the algorithm that is described.

### Three different things that must not be mixed

| What exactly | Did it happen | What it is proven by |
|---|---|---|
| (a) a check, a saving and a repeated opening of the data | yes, but this is **not** the main proof | the snapshot before the training, the receipts, the snapshots of the state |
| (b) a change of the trained state | **yes** | the memory went from zero records to eight records with computed vectors; the splitting vocabulary was trained from zero to 309 units of the requested 320; before the training all twelve observations returned the refusal "there is no trained unit" and an empty answer |
| (c) a real launch of the training with measurements | **yes** | exit zero, the process number 15488, its own counters of time and memory allocations, and, the main thing, the answers are reproducible from the trained state (24 of 24) |

The condition of the work order "if there was no training or it cannot be confirmed, repeat the experiment"
**did not occur**. Therefore I did not repeat the training, and doing it would have been a direct
violation of the card: it forbids repeating a training section that is already paid for.

### An important limit of this "training"

Eight of the twelve right answers are **an exact recall**: the requests of the training
part match the texts of the lessons verbatim, the similarity equals one. Only the four
exam rows can be counted as generalization, and they are close paraphrases of the same
family (this is honestly said in the report itself too). The cold comparison "zero against
twelve" is weak too: before the training the unit did not exist at all, that is, what is compared is
"there is a memory" against "there is no memory". The meaningful bar here is the constant answer, which
gives six of twelve; both arms gave twelve of twelve and exceeded this bar.

## The integrity of the bytes: the needed material is whole

I checked this before any conclusions from binary contents, as the work order requires.

| Check | Result |
|---|---|
| all 34 files of the experiment: the working file against the object in the history | divergences **0** |
| the state files of both arms: carriage-return bytes | **692** in each, the same in the working file and in the history: the class of corruption "cut-out returns" did not touch them |
| the result files: were they edited after the writing | **not one** (there are no edits after the creation) |
| binary weight files in this experiment | **there are none at all**: the whole state is textual, therefore the nineteen corrupted weight files have no relation to this experiment |
| the conversion of line endings at the checkout from the repository | switched off (`core.autocrlf = false`, there are no rules for these paths), so substitutions are not masked |

Where there are no carriage returns, this is the nature of the record and not traces of a cutting-out: the splitting
vocabulary is written as one line without line endings at all, the output files are written
with a line feed, twelve lines per arm.

**The search is confirmed on material known to be present** (the rule of a negative
search). The counter of carriage returns finds 692 of them in the state file, so it
is able to see them at all. The query "was the file edited after its creation" finds 268 edits
on a file of the project rules known to be edited, so it is able to find edits at all.
My first control was chosen badly (I took a file of the experiment that had no edits anyway);
I noticed this and replaced the control instead of declaring a negative result.

## The eight claimed numbers: what was confirmed

| No. | Claimed in the row of the queue | Verdict | What it is confirmed by |
|---|---|---|---|
| 1 | two real passes over 8 lessons; 12 cold observations without a native output, then 12 requests each | **confirmed** | the counters: passes 2 of 2, presentations of lessons 16, additions to the memory 16, native requests 24 of 24, cold observations 12; the snapshot before the training: records of the memory 0, trainings of the vocabulary 0, native requests 0, all 12 answers empty; the order in the code confirms that the cold snapshot is written before both arms |
| 2 | the arm without order and the arm with directed bigrams: on the training part 8 of 8, on the exam 4 of 4, refusals 0 | **the numbers are confirmed, the wording is inexact** | according to the files of the arms and of the outputs: 8, 4, 0 in both arms; I recounted it myself, 12 of 12 in both arms. But the first arm must not be called "a set without order", see finding 1 |
| 3 | both arms acquired 12 answers; between the arms 0 acquired and 0 lost | **confirmed but incomplete** | the lists of the acquired and of the lost are empty; before the training there are 0 answers. However, the equality of the answers hides a change of the chosen witness lesson in 2 of 4 exam rows, see finding 3 |
| 4 | a pure collision of a set without order is not reproduced | **confirmed, and the cause is found** | two pairs with the same set of words have different occupied coordinates; the flag "the vectors matched" is false, the similarity is 0.676 instead of one. I name the cause in finding 1 |
| 5 | the confidence of all four exam answers fell, and it is a cosine and not a probability | **confirmed** | 0.8367 / 0.8018 / 0.6000 / 0.6000 moved to 0.7223 / 0.6599 / 0.4457 / 0.4052, all four are lower. That it is a cosine I proved by a recomputation: all twelve values in both arms are reproduced as a scalar product of vectors of unit length, a match to the fourth digit 12 of 12 |
| 6 | the allocations during the training, 429904 against 247720 bytes, are observed in a fixed order, a causal saving is not established | **confirmed, the disclaimer of causality is strengthened** | the numbers are taken from the external window of the measurement of the training. The disclaimer of causality is not just appropriate but mandatory: the second arm does **more** work (four extra hashes per lesson) and yet allocated less; the heap before the training of the first arm is 1112888 bytes against 2606520 of the second: the second ran in an already warmed-up process |
| 7 | the payload of the vector 2048 bytes and the vocabulary 5773 bytes are equal between the arms; the state as JSON is larger by 283 bytes | **confirmed exactly** | 2048 = 8 vectors × 64 numbers × 4 bytes; the vocabularies of the two arms are **the same byte for byte** (one and the same checksum); 9628 − 9345 = 283 from the actual sizes of the files. Part of these 283 bytes is the differing text of the metrics in the description of the model and not only the contents of the vectors |
| 8 | exit 0, working time 1.6406412 s, the build 15.384406 s with one warning CS8604; there are no repeats | **confirmed partly, one divergence** | exit 0, the working time and the build time match the receipts. One warning CS8604 is true **for the build of 28 October**. There are no repeats, and I proved that this is ensured by the code and not by a promise. But on today's tree the build gives **three** warnings, see finding 5 |

## What I found beyond what is recorded

### Finding 1. The first arm is not blind to order, and the cause is not the one that might be supposed

The report honestly writes that a pure collision could not be reproduced but does not name
the mechanism. The mechanism is this: the "set" is assembled not from words but from **splitting units**
(of the trained BPE vocabulary), and the splitting crosses the boundaries of words. Therefore the set of units itself
depends on the order of the words.

The proof on a pair with a verbatim identical set of words:

- "review code then implement change" occupies the coordinates 10, 12 (twice), 15, 24;
- "implement change then review code" occupies the coordinates 12, 15, 16, 17, 24.

The words are the same, there are five units in both cases, but the occupied coordinates are different. So the order
of the words leaks already through the splitting. This, and not a property of the added channel, is the real cause why the setup
of the experiment could not create a pure collision.

The practical conclusion: the comparison in this experiment is not "the order is not heard" against "the order
is heard" but "the order is heard weakly and accidentally" against "the order is heard more strongly". This
weakens the hypothesis but does not cancel what was measured.

### Finding 2. The added channel itself loses the order because of collisions

This, in my opinion, is the most important thing for the decision on the transfer. The directed pairs are placed into the
second half of the vector by the remainder of the division by 32. For the first lesson the four
directed pairs got into only **two** cells:

- "review → code" and "implement → change" both into cell 35;
- "code → then" and "then → implement" both into cell 40.

That is, exactly the difference of order that the factor had to add is partly
destroyed by a collision. Over all eight lessons 2, 3, 4, 4, 3, 4, 4, 4 cells are occupied
of four possible pairs, that is, there are collisions in three lessons of eight.

This gives a mechanical explanation of the main result of the experiment: the accuracy did not grow, while
the confidence on the exam fell in all four rows. The channel adds noise from the collisions
together with the signal of order. A transfer into the product in the current form (the width 32) is not
justified by this, and this is an argument stronger than just "the benefit is not established".

### Finding 3. In the second arm the witness lesson changed in half of the exam rows

The count "12 of 12" and "acquired 0, lost 0" does not show this, because the final
answer (the route and the steps) matched. But the chosen nearest lesson changed:

| Exam row | The first arm chose | The second arm chose |
|---|---|---|
| "review code before implementing change" | the lesson "review code then implement change" | the same lesson |
| "inspect code before implementing change" | the lesson "review code then implement change" | the lesson "inspect code then implement change": **a change** |
| "implement change before reviewing code" | the lesson "implement change then review code" | the same lesson |
| "implement change before inspecting code" | the lesson "implement change then review code" | the lesson "edit module before inspecting it": **a change** |

In the second row the change is a clear improvement: the request contains the verb "inspect", and the second
arm found a lesson with the same verb, while the first wrongly pointed to a lesson with the verb
"review". This is a real measured useful gain on the axis "the correctness of the attribution
of evidence", which is neither in the report nor in the row of the queue. In the fourth row the change
is disputable: the chosen lesson shares the verb "inspecting" with the request but loses "implement
change". In all: the attribution of evidence changed in 2 rows of 4, of them clearly
better is 1.

### Finding 4. The second half of the vector in the first arm is completely empty

The lists of features of all eight lessons are empty, therefore in the first arm only 32
coordinates of 64 are occupied, and the second half is zeros. The added factor turns out to be the only
tenant of the second half. This is not an error, but it clarifies the limit of the conclusion: what is compared is not two
equally filled schemes but "half of the scheme" against "half of the scheme plus a new
channel".

### Finding 5. The experiment no longer builds with the same set of warnings

A fresh build today: exit 0, errors 0, but there are **three** warnings and not one:

- that same CS8604 about a possible empty text is in place, in the same line 318;
- two new CS0618: the product flag "use the confidence threshold" is declared obsolete.

The cause is established and not assumed: this flag in the product file
`00.Core/LogicalContracts.cs` was marked obsolete by an edit of **2 November 2026**, that is,
five days after the build of the experiment of 28 October. The sources of the experiment itself did not change:
their checksums match, and in the history they are only added, never edited.

So the claim "one warning" is true for its build and is outdated for the current
tree. This is not a flaw of the result, but at any future repeat of the experiment the number of warnings
will be different, and this must be known in advance.

## What I did natively and what only by a recomputation

Contract 46 states explicitly: a static recomputation that does not call the real code is not
an executed native acceptance. Therefore I separate the two honestly.

**Executed natively (real commands, real exits):**

- a real build of the project of the experiment in the configuration Release: exit **0**, errors 0,
  warnings 3, time 19.0 s (the builder's own time 17.76 s);
- a real launch of the built executable file: exit **nonzero**
  (3762504530, the code of an unhandled exception), an unhandled exception
  "file `runtime.claim` already exists" on line 25 of the program.

The second launch is exactly the check of the claim "there are no repeats". The protection against a repeat stands
**before** the error handling block, therefore a repeated launch fails earlier than any write.
I took the checksums of all 26 result files before and after both operations:
**changed 0, added 0, deleted 0**. The training already paid for cannot be repeated, and
the proofs cannot be accidentally overwritten either.

**Performed by a recomputation on my side (not a native acceptance):** the reproduction of
24 answers of 24, the restoration of 8 vectors of the second arm of 8, the recomputation of all
values of similarity and distance, the restoration of the integer counters from the normalized
vectors, the analysis of the hash collisions. These conclusions rest on the saved bytes and on
the source that was read, but the real code was not called for them.

## What I did not check, directly and without embellishment

- **I did not make a fresh full repeat of the experiment with new numbers, and it is impossible without an edit
  of the code of the experiment.** The output folder is hard-coded in two places: the launch script, line 5, and
  the program, line 14. There is neither a command-line argument nor an environment variable for another folder,
  and all the writes are protected by the mode "create only". I did not bypass this restriction,
  did not edit the code of the experiment, did not make a side copy of the project. If fresh numbers are nevertheless needed,
  this is a separate decision of the owner: a minimal edit of the shell of the experiment so that the output folder
  is set by an argument. I did not make such an edit and do not consider myself entitled to assign it.
- **I did not check that the splitting vocabulary was trained "correctly"**, only that it was trained
  (309 units of the requested 320) and that both arms received a vocabulary identical byte for byte.
- **I did not derive the vectors of the first arm anew from the texts of the lessons.** I restored the second
  arm from the first plus the claimed factor. So the factor is proven completely, while the original
  encoding of the text in the first arm I took as given from the saved bytes. For a
  full check of this link a call of the real splitting would be needed, that is, a new
  launch.
- **I did not launch the common test set of the solution** (the work order forbids it) and **did not perform a single
  writing command of the version repository**.
- **There was no independent check of my own work**: I am the only checker.

## The conclusion for the decision on the acceptance

1. The training is real, the state of the trainable unit really changed from the training,
   and the recorded answers are reproducible from this state. The assessment "fit for the named
   unit" is confirmed.
2. Of the eight claimed numbers **seven are confirmed completely**, one (the build
   warnings) is true only for its date and is not reproduced today, with an established
   cause in the product code and not in the experiment.
3. Two wordings of the record are worth weakening: to call the first arm "a set without order" is
   inexact (the order leaks through the splitting), and "acquired 0, lost 0" is true
   for the answers but hides a change of the witness lesson in two exam rows of
   four.
4. Holding the transfer is the right decision, and it now has a mechanical cause:
   the directed pairs collide through the remainder modulo 32 and lose part of the very order
   for the sake of which they were introduced.
5. There is nevertheless one modest useful improvement not recorded earlier: the correctness
   of the attribution of the witness lesson on the exam. It does not change the accuracy of the answers and does not
   justify the transfer by itself.

The decision on the acceptance is made by the owner of the work on the basis of these bytes. I do not make it and
do not start the next experiment.

## Where the proofs lie

- the machine proofs of this check: `10-verification-evidence.json` next to this file;
- the verbatim outputs of the real commands: `11-native-build-and-run.log` next to this file;
- the recorded result being checked: `../attempt-0001/` (not changed).
