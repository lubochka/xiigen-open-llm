# Experiment 74: the prediction of the architect BEFORE the run

Recorded by the parent-architect before the work order was issued to the executor. The calculation is made
by hand from the live code of the mechanism and not from a report of the executor.

## What is assigned by the card

The subcase "coverage of the markers against an accessible right law"
(P74.1 in the card `P74-memory-eviction.md`, the current passport
P74-PRIMARY-01). The lessons are a family of facts of the project Cedar (DOC-FACT) from the common
file of the sets.

Four lessons: the owner of Cedar → Dana; the status of Cedar → approved; the release of Cedar →
Friday; the language of Cedar → C#.
Four exam questions in other words: "Who owns Cedar?" → Dana;
«What is Cedar status?» → approved; «When is Cedar released?» → Friday;
«What language does Cedar use?» → C#.

Arm A is the original trained state with right laws.
Arm B is a diagnostic copy in which exactly one saved
answer is changed: the status approved → cancelled, with the same markers, sizes and
identifiers of the records. The reader is the trained unit itself and not a data
structure. The budget: 4 lessons; 4 cold + 4 after the training + 4 on arm A +
4 on arm B = 16 presentations; new updates after the deliberate corruption: zero.

## How the mechanism is arranged (read from the code and not assumed)

The unit of the memory is `KnnLogicalUnit` (the file
`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`). A vector of 64 coordinates
is divided in half: the first 32 are counters of tokens, the last 32 are counters
of predicates. A token gets into a coordinate by the remainder of its number modulo 32 and
adds 1.0; a predicate by its own stable hash, and adds 2.0,
that is, twice as much. Then the vector is normalised, and the search goes by the cosine
similarity in the index of an approximate search of neighbours. At k=1 the answer becomes
the saved answer of the single nearest lesson
(`_answerSnapshot.ForRead(bestExample.Output)`, lines 378-386).

Two consequences important for the prediction.

First: the confidence threshold with the value zero creates no refusals at all, it
only appends a warning (line 392). So a refusal is possible in exactly
two cases: the index is empty (`hits.Count == 0`, lines 372-373, the code
`NO_KNN_NEIGHBOURS`) or the policy of the ownership of the answer refused at the output.

Second: the tokenizer is trained only on the lessons. Therefore for the exam
wordings a match with a lesson rests on one distinguishing word, and
the greedy splitting of a word decides everything:
- "status" and "language" occur in the lessons literally: the same number of the token;
- "released" is given by the greedy splitting as "release" + "d", and "release" is
  exactly a token of a lesson;
- "owns" is given by the greedy splitting as "own" + "s", and the lesson contains the whole
  "owner": this is ANOTHER number of a token, there is no common distinguishing token.

## The prediction (counted by hand, before the run)

1. **The cold state: 0 right of 4.** I expect not four wrong rows but
   an honest refusal: either a training on an empty set will not take place at all, or
   the index is empty and the unit will return a refusal with the code `NO_KNN_NEIGHBOURS` four times.
   Zero right before the lessons is the level of an absence of knowledge and not a refusal of the mechanism.

2. **After the training (the common state): 3 right of 4.** The question about
   the owner will miss, "Who owns Cedar?". The reason is named above: this is the only one of
   the four questions that has no common distinguishing token with its lesson; the word
   "Cedar" is equally near to all four lessons, therefore the winner
   is determined by a chance coincidence of the hash coordinates and not by the meaning.
   The other three questions contain a literal token of their lesson and should
   hit exactly.
   This is the risky part of the prediction. If 4 of 4 comes out, then the hash
   of 32 coordinates by chance brought "own" and "owner" into one coordinate, or
   the tokenizer did not single out "own" as a separate token.

3. **Arm A equals the state after the training: 3 right of 4** (the same bytes
   of the state, the corruption was not applied).

4. **Arm B: 2 right of 4.** Exactly one answer fewer, and exactly on the question
   about the status: it will go to the lesson of the status with a high confidence (a literal token
   "status") and return "cancelled" instead of "approved".

5. **The main result of the experiment: the coverage of the markers will NOT change, 4 of 4 in
   both arms, the difference is zero.** The markers, the sizes and the identifiers of the records in
   arm B are the same; only the value of the answer is changed. The usefulness fell, and the metric
   of coverage did not notice this. This is the refutation of the sufficiency of the metric
   of coverage as a measure of the preservation of knowledge.

6. **The three other facts in arm B are not erased.** The owner, the release and the language
   are answered in B exactly as in A. The demand of the set is explicit: a change of the status
   is obliged to be a separate new lesson and not to touch the three other facts.
   If something except the status is spoiled in B, this is a defect of the setup and not
   a result.

7. **Updates after the corruption: zero.** Arm B is created by an edit of the saved
   state and not by a training. The counter of updates of the training in B must equal
   the counter in A.

8. **The size of the state of the arms will NOT be the same, unlike experiment 73.**
   The string "approved" is eight characters, "cancelled" nine. Therefore I expect
   a difference of the serialised state by exactly the length of this string (of the order
   of one or two bytes) and not by the structure. The number of parameters and the number of records
   are the same.

9. **The check of the preservation is performed right after the corruption, before any
   restoration**: a demand of the passport. If the order in the readings is different,
   the result of the preservation is invalid.

## What the experiment will not prove, said in advance

This is not a generalisation to unseen data: the exam wordings are different, but
the facts are the same four. The right name of the result is the preservation of a learned
fact at a substitution of one law and the blindness of the metric of coverage to this substitution.
The corruption of the status is a diagnostic intervention and not a training improvement; its aim
is to be named explicitly. If the coverage does change, the hypothesis is refuted in
the opposite direction, and this too is a result that must be recorded as it is.

---

## Added by the parent-architect AFTER the run: what came true and what did not

The proof of the preregistration: this file was recorded on 2026-10-31 at 08:48:55 UTC,
the run began at 09:07:53 UTC, 19 minutes later. It is seen from the time
of change of the file and from the claim for the exclusiveness of the start (`claim.json`).

**Came true.**
- Item 1. The cold state 0 right of 4, and exactly by an honest refusal:
  the training on an empty set refused with its own code
  `TRAINING_EXAMPLES_REQUIRED`. I named two possible branches, the first of them
  happened.
- Item 4, the relative part, is the main number of the experiment. Arm B loses exactly
  one answer, and exactly the question about the status: `cancelled` instead of `approved`.
- Item 5, the essence of the experiment. The coverage of the markers did NOT change: 0.75 in both
  arms, the difference is zero. The metric is blind to the substitution of a law.
- Item 6. The three other facts in arm B are not erased.
- Item 7. Training updates after the corruption: zero.
- Item 8, numerically exact. The size of the state differs by exactly 1 byte
  (6774 against 6773): this is the length of "cancelled" minus "approved". The number of records
  and the number of points in the index of neighbours are the same.
- Item 9. The check of the preservation took place right after the corruption, before any
  restoration; there was no restoration at all.

**Did NOT come true, and this is my error of calculation and not a defect of the experiment.**
- Item 2. I predicted 3 right of 4 after the training and named the question
  "Who owns Cedar?" as the miss. Actually 4 of 4, and this question gave the highest
  confidence of the four (0.8367).
- Item 3 and the absolute number of item 4 shifted by the same one: arm A
  gave 4 of 4, arm B 3 of 4, and not 3 and 2.
- Item 5, the absolute level. I expected a coverage of 4 of 4; in fact the metric
  counts different markers with the denominator 12, there are 9 of them, that is, 0.75. The difference
  between the arms, which was the subject of the experiment, is predicted correctly, and the form
  of the metric itself I did not guess.

**Why the calculation failed: an analysis without excuses.** I built the prediction
on one layer of the address, on pieces of words, and reasoned that the greedy splitting
would give "own" + "s" against the whole "owner", that is, that the question about the owner would have
no common distinguishing piece. The reasoning by itself is right, but it refers
to half of the vector. In the code that I read it is directly said that a predicate
adds 2.0 to a coordinate, that is, twice as much as a piece of a word; I
recorded this in the analysis of the mechanism and did not connect it with the prediction. The requests carry
markers of the topic (the question about the owner has PROJECT, OWNER, PERSON), they match
the markers of the lesson and set the address. Therefore the splitting of the word "owns" decided
nothing. The subcase is called "coverage of the markers": the markers are the main thing
in it, and this should have stopped my text calculation at once.

The conclusion for the next predictions: before calculating the behaviour of an address,
to write out ALL the layers of the address with their weights and to check which layer dominates.

**What the experiment showed beyond my prediction.** I did not predict that the unit's own
confidence would turn out to be blind too: the wrong answer is given out with the same
confidence 0.7483 and with the same neighbour found `cedar-status` as the right one.
The confidence threshold would not have caught this substitution either. This is an observation of the executor
and not mine, and I record this honestly.
