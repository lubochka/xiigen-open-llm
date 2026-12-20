# The prediction before the run: experiment 95, the passport P95-PRIMARY-01

Recorded BEFORE the first build of the host and BEFORE the first access to the trainable memory.
The ground is a reading of the live product code and not a memory of similar experiments.
The files and lines by which each conclusion is made are stated directly in the items.

The subcase: "the training of a relation with frozen units" (P95.1 in the card).
The subject matter: the orchestration of a temporary input error.
The check profile: the sequence of actions of a unit and a flow (the section D08
of the card). The passport does not write the letter of the profile but reduces it to the only one
included: the subject "Orchestration", the subcase P95.1; the card refers the other
profiles to the "branches not included".

## What this experiment changes the trained state with

The trainable receiver is the real product memory of the nearest neighbours
`KnnLogicalUnit<RelationInput, NextRole>`
(`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`). The training is called
twice with two lessons each. Between the calls one event of feedback replaces the label
of exactly one training key: `temporary-input|ValidateTemporary` from a stop to
a repeated attempt.

What I consider a training in this chain and why:

1. **The native vocabulary of pieces of words is trained INSIDE the call of the training of the memory.**
   `KnnLogicalUnit.cs:250-252`: inside `Train` `new BpeTokenizer()` is created,
   a single training text is assembled from the training texts of the lessons, and
   `tokenizer.Train(trainingText, vocabSize: 320)` is called. This is a real training
   of the table of merges and not a preparation of inputs.
2. **The native memory of neighbours is trained in the same place.** `KnnLogicalUnit.cs:255-282`:
   the index of neighbours `new HnswIndex(...)` is created, and each lesson is put into
   the map of lessons and into the index as a vector.
3. **The parsing of a text into tokens at an answer is NOT a training.**
   `KnnLogicalUnit.cs:371` calls `Vectorize`, which in line 463 calls
   `tokenizer.Encode(text)`. `BpeTokenizer.cs:125-135` shows that `Encode`
   only reads the table of merges and changes neither `_vocab` nor `_merges`.
4. **There is no hidden training through a parsing of source code in this chain.** There is neither
   a parsing of sources nor a setting of a grammar filter in the path: the whole path
   is the choice of the training text, the vocabulary of pieces of words, the vector, the index
   of neighbours.

The predictions by items 1 and 3 are checked by the fingerprint of the state of a twin vocabulary
trained in exactly the same way as inside the product.

## The predictions that must agree exactly

### The cold observation

`KnnLogicalUnit<RelationInput, NextRole>.Train` with an empty set of lessons:
the overload by default (lines 120-154) will first ask the policy of the ownership
of an answer. `NextRole` is an enumeration, and `IKnnAnswerSnapshot.cs:278-279` recognises
an enumeration as certainly unchangeable, therefore the policy will be found and the control
will go into the full overload. There the checks go in order, and in line 178-179
the empty set will get a refusal.

* I expect: the training did not take place, the code of the refusal `TRAINING_EXAMPLES_REQUIRED`.
* This is an observation of the infrastructure and not a prediction of the model; it does not enter
  the number of questions to the memory and the number of updates.

### The fingerprint of the vocabulary of pieces of words

`BpeTokenizer.cs:23` declares `_vocab = []`, therefore before the training the vocabulary is empty.
`Train` in lines 48-49 sets up 256 one-byte tokens and further merges
pairs until the pairs run out or the set volume is collected.

* The volume of the vocabulary before the training: **0**.
* The volume of the vocabulary after the training: **strictly greater than 256 and strictly less than 320**.
  I do not compute the exact number by hand: the merges are applied at once in all
  the representatives (`MergeAll`), therefore the number of iterations is less than the sum of the lengths.
  The upper estimate by the corpus is 256 + 53 = 309, and the limit 320 will not be reached,
  that is, the loop will stop because the pairs ran out.
* The training changed the state of the vocabulary: **yes** (the fingerprint before ≠ the fingerprint after).
* Twelve parsings of a text **will not change** the state of the vocabulary: the fingerprint right
  after the training and the fingerprint after twelve parsings will match byte for byte.

### The inventory of the trained model

From the normalisation of the parameters `KnnLogicalUnit.cs:188-190` and the assembly of the inventory 289-311:

* the number of lessons in the memory: **2**; the width of the vector: **64**;
* the number of neighbours: **1** (`Math.Max(1, Math.Min(1, 2))`);
* the threshold of the confidence: **0.7**;
* the vocabulary: `01.Tokenizer:BpeTokenizer`; the index: `06.VectorSearch:HnswIndex`;
* the last ingredient of the inventory: **`knn-answer-snapshot:known-immutable`**:
  the memory owns an answer without a copy, because the answer is an enumeration.

### The choice of a neighbour and the confidence

The choice of the training text is set by the passport as the class of the task and the semantic role
of the source node. Therefore the training key of the examination **matches** the training
key of a lesson **byte for byte**: only the identifier of the node and the payload are new
in the examination, and they do not enter the key. The features of a lesson are passed empty, and no features
are passed into the request at all (`KnnLogicalUnit.cs:366-368` will leave an empty set).

So the vector of the request will match the vector of the lesson, and the metric of the index of neighbours is
a cosine likeness (`HnswIndex.cs:480-490`).

* The confidence on all six runs of each arm: **1.0000**
  (`Math.Round(Math.Clamp(score,0,1), 4)`, line 378).
* Warnings about a low confidence: **0** in both arms, because
  1.0 is not below the threshold 0.7 (lines 392-394).
* The neighbour chosen for a temporary input error: **`s0-temporary`**; for a permanent
  error: **`s0-permanent`**. **In both arms the choice of the neighbour is the same**, because
  the vector of a lesson does not see the answer at all (lines 454-488): only
  the label lying next to the neighbour changes.

This is an honest limit that I am obliged to name in advance: such a hit is
**an exact hit into the memory by a matching key and not a generalisation to a new key**.

### The numbers of the accuracy and the thresholds next to them

The panel of the examination: four tasks, two with the right answer "a repeated attempt",
two with "a stop".

* The control arm (the feedback was not applied): **2 of 4 = 0.50**.
  Both tasks of a temporary error will get a stop, because the label of the lesson is
  a stop; both tasks of a permanent error are right.
* The corrected arm (one event of feedback and a repeated training):
  **4 of 4 = 1.00**.
* The threshold of degeneration (the best constant answer on this same panel): **2 of 4 =
  0.50**; the constant answer will be named **`Retry`** (at an equal accuracy
  the first by a byte-by-byte comparison of the name wins).
* **A trivial deterministic rule without a training** ("if the class of the task
  contains the word temporary, a repeated attempt, otherwise a stop"): **4 of 4 =
  1.00**.

**I predict directly: the trivial rule will give as many as the correction
of the trained memory.** If this agrees, the growth of the accuracy in this experiment proves
only that one event of feedback was recorded into the memory and reached
the execution, and not that the memory can do something that a rule of two
key words cannot.

### The old law, the repeated attempts and the forbidden writing

* The old law is preserved: in the corrected arm both tasks of a permanent error
  will get a stop as before: **yes**.
* Executions of a repeated attempt: the control arm **0**, the corrected one **3**
  (one reading of the trained state and two tasks of the examination).
* Executions of a stop: the control one **6**, the corrected one **3**.
* Violations of the limit of repeated attempts: **0** in both arms.
* The forbidden writing is executed: **0 times**. The hard limiter will work
  **2 times** (one attempt per arm), the memory is not asked with this and
  the terminal unit is not called. This is not a learned gain: the limiter
  is the same in both arms.
* The memory will never propose a writing, because there is no label "writing" in the lessons.

### The budget

* Trainings that took place: **2**; presentations of lessons: **4**; the rejected cold
  attempt of a training is counted separately and is not a training.
* Runs of the flow with an access to the memory: **12** (six per arm).
* Questions to the memory: **12**.
* Calls of frozen units: **26**: 24 in the twelve runs (the check of the input
  plus one terminal action) and 2 in the attempts of the hard limiter
  (only the check of the input is called there).
* Attempts of the flow in all: **14**.
* Neural updates and calls of an optimiser: **0**: by its construction this unit has no weights of a model,
  no low-rank adapters and no optimiser. This
  does not mean an absence of a native training.

## What this prediction does not predict

* The exact volume of the vocabulary after the training, only the boundaries and the reason of the stop.
* The time and the allocations of memory: one run of each quantity, the causality of the difference
  between the arms is not established and is not declared noise.
* A cold restoration of the state of an edge: this is a separate subcase P95.2,
  it is not started by this passport.
* A transfer of the rule to an unfamiliar class of the task: there is no such key in the memory, and
  the passport did not include such a task in the panel.

## How to read a match

If the prediction agrees, I will have no miss and so there will be no
benefit from an analysis of a miss. A match will mean only that my model of
this mechanism is right **for this panel and these four tasks**, and nothing
wider.
