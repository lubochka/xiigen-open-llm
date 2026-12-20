# The prediction of the ninety-seventh experiment, recorded BEFORE the first build

The passport is "a trainable composition of a higher-order graph" (in the card
`P97-PRIMARY-01`), the subcase "an update of a higher-order relation" (in the card
`P97.1`), the check profile "the sequence of actions of a unit and a flow"
(in the card `D08`), the subject matter of the training is orchestration.

This file is recorded by the live code of the working tree, with references to the lines, **before**
the creation of the files of the host of the experiment, before the first build and before the first access to
the trained memory. I did not observe a single number below: everything is counted by a reading
of the code. The value of the file is in the analysis of a miss, therefore both the exact numbers are named below and
the conditions under which the prediction is recognised as wrong.

The head of the reading: `2004e81030c96aff71762b24585242048ed2ef9d`, the branch
`codex/dpo-implementation`. The snapshot of the design named by the card:
`6e58d068db4de36b82afff49fd8a8f98eba8eb9c`.

## 1. What is arranged in the experiment and where the training is here

The trainable receiver is the product memory of the nearest neighbours
`KnnLogicalUnit<MotifRequest, OrderedMotifIds>`
(`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the class is declared in line 38).
The real training happens inside one call of the training:

- the vocabulary of pieces of words is trained on the training text (lines 250–252: `new
  BpeTokenizer()`, then `tokenizer.Train(trainingText, vocabSize: 320)`);
- the index of neighbours is built anew (lines 255 and 281: `new HnswIndex(m: 8,
  efConstruction: 64, efSearch: 32)` and `index.Add(...)`);
- the map of lessons is filled with the answers taken into ownership (lines 270–280).

The reading of the trained state is `ExecuteAsync` (lines 351–427): it only
computes the vector of the request (line 371), searches for a neighbour (line 372) and gives out the answer
of the nearest lesson (lines 377–385). There is not a single assignment into the vocabulary, the index
or the map of lessons on this path. **The prediction:** the fingerprints of all three
carriers of the trained state after the run of twenty accesses will match
the fingerprints right after the training. If at least one fingerprint changes without a new
training, the prediction is wrong and this is a defect of the product.

The parsing of a text into tokens (`01.Tokenizer/BpeTokenizer.cs`, `Encode`, lines
125–136) only reads the table of merges: there are no assignments into the vocabulary inside `Encode`,
it calls `RegexSplitter.Split` and `ApplyMerges`. **The prediction:** the parsing
of a text is not a training, and this will be proved by the match of the fingerprint of the state
of a twin vocabulary before and after twenty parsings. There is no parsing of source code (the very
one that trained covertly in past experiments) in the path of this experiment at all:
not a single access to Roslyn and no setting of a grammar filter.

One factor of the experiment is **the content of the map of lessons**, that is, the answer that the memory
gives out for the class of the task "normalise before the saving". Everything else
matches: the same two training inputs, the same training text, the same width of the vector
64, the same one neighbour, the same threshold of the confidence 0.70, the same implementations of the units,
the same topology of the graph, the same panel.

## 2. What I expect from the training: the numbers

Arm A is the initial trained state: for both classes of tasks the memory keeps
the order "first save, then transform" (M2, M1). Arm B is one training
correction only for the class "normalise before the saving", entered by a repeated
real training on a set of two rows.

The right final answer is the value that actually got into the storage:

| Class of the task | Right order | Right value in the storage |
|---|---|---|
| normalise before the saving | first transform (M1, M2) | `cedar` / `pine` |
| save before the normalisation | first save (M2, M1) | `Cedar` / `PINE` |

| Indicator | Prediction |
|---|---:|
| The examination, arm A, right of 8 | 4 |
| The examination, arm B, right of 8 | 8 |
| The threshold of degeneration of the examination by the order (the best constant order) of 8 | 4 |
| The threshold of degeneration of the examination by the final value (the best constant answer) of 8 | 2 |
| A trivial rule without a training, the examination of 8 | 8 |
| The control of the preservation of the memory, the return of the learned order, arm A of 2 | 2 |
| The control of the preservation of the memory, the return of the learned order, arm B of 2 | 2 |
| The controls as a subject answer, arm A of 2 | 1 |
| The controls as a subject answer, arm B of 2 | 2 |
| The confidence of each of the 20 accesses to the memory | 1.0 |
| Warnings "the confidence is below the threshold" | 0 |
| Receptions of a real training of the memory | 2 |
| Presentations of lessons | 4 |
| Accesses of the flow over the panel | 20 |
| Accesses to the trained memory | 20 |
| Calls of frozen units | 80 |
| Attempts with an unlawful graph | 2 |
| Accesses to the memory in the unlawful attempts | 0 |
| Calls of units in the unlawful attempts | 0 |
| Neural updates | 0 |

**The main honest prediction, and it is also the most unpleasant one.** The trivial
deterministic rule "if the class of the task begins with the word "normalise",
the order (M1, M2), otherwise (M2, M1)" gives 8 of 8 on this panel, that is, **exactly
as many as the trained memory after the correction**. The training does not
add a single right answer here in comparison with a rule of one line.
I predict this in advance and do not consider this a reason to rewrite the panel: the gain
of the experiment lies not in the accuracy but in the proof that the final value in
the storage is controlled exactly by the trained memory and not by the wiring of the graph.

Why the threshold of degeneration by the order equals 4 of 8: there are exactly two classes
of tasks of four rows each on the panel, therefore any constant order takes one class whole
and loses the second. Arm A gives 4 of 8, that is, **exactly the threshold of degeneration**: its
result is not better than the best constant answer. I predict this in advance, so as
not to pass off 4 of 8 as a partial skill afterwards.

## 3. Predictions about the construction of the product that will check themselves

**The policy of the ownership of an answer is obliged to be passed explicitly.** The answer of the memory is
`OrderedMotifIds` with an array of the identifiers of the motifs inside. The resolver by
default (`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`,
`ResolveDefault`, lines 232–248) recognises as certainly unchangeable only a string,
an enumeration, the simple types and a closed list of seven value types (lines
195–204, 267–296). A record with an array does not enter this list. **The prediction:**
the training through the overload by default (`KnnLogicalUnit.cs`, lines 120–154)
will refuse with the code `KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED` before the first row
of the set is even read, therefore the training will go through the overload with an explicit policy
(lines 160–348) and `KnnAnswerSnapshot.FromCopy` with a copy of the nested array. In
the inventory of the trained model the state of ownership will be named `custom`
(`KnnLogicalUnit.cs`, line 310, and `IKnnAnswerSnapshot.cs`, lines 251–263).

**The threshold of the confidence 0.70 blocks nothing.** The card says that
an unlawful graph must not be accepted by a high trained weight. But in the product
the threshold of the confidence generates only a warning (`KnnLogicalUnit.cs`, lines
392–394: at `request.Flags.UseConfidenceFloor` and a confidence below the threshold a line of a warning
is added to the answer), and the answer itself is returned as a successful one.
**The prediction:** the threshold 0.70 will not reject a single answer in this experiment, and
the rejection of an unlawful graph is obliged to be performed by my own hard
check of the order of the roles before the access to the memory. If I relied on the threshold,
the unlawful graph would pass.

**The confidence will equal one, and this is not a generalisation.** The choice of the training text
by the passport is `класс задачи | подпись мотива M1 | подпись мотива M2` (the class of the task | the signature of motif M1 | the signature of motif M2). The signatures
of the motifs are frozen and the same in all the rows, and the identifiers of the nodes and the payload
do not enter the choice of the text at all. So eight examination rows give
only **two different texts of a request, and each literally matches one of the two
training texts**. The vector is built from the same text and the same features
(`KnnLogicalUnit.cs`, lines 454–488), the features of the predicates are not passed, therefore
the vector of the request will be equal bit for bit to the vector of its own lesson, and the score of a neighbour is
a cosine closeness (`06.VectorSearch/HnswIndex.cs`, lines 480 and 520–554,
the sorting by the descending score in lines 513–518). **The prediction:** the confidence is
1.0 on all twenty accesses; that is, the trained memory works here as
an exact return of what was learned and not as a generalisation. The independence of the examination in this
experiment is ensured not by a novelty of the text of the request but by a new payload and
renamed identifiers of the nodes, and this checks the execution of the graph and not
the memory.

**The passport of a node of the graph will not be able to say honestly "trained".** The typed node
`LogicalUnitDynamicGraphNode` checks its passport through
`DynamicGraphValidation.Validate` (`21.AgentInfrastructure/Logical/LogicalUnitDynamicGraphNode.cs`,
line 276), and the check requires: a role from the closed list `trained_node`,
the role of a generator of candidates, `diagnostics_only`
(`00.Core/DynamicGraphValidation.cs`, lines 17–18 and 96–97); the sign of being trained
is obliged to match the role (lines 115–117); and for a trained passport
a reference to a published checkpoint and a reference to its inventory are obligatory (lines 120–125).
An ordinary memory of the nearest neighbours has no point of saving today; this is directly
recorded in the product (`IKnnAnswerSnapshot.cs`, lines 50–56). **The prediction:**
the passports of the nodes in this experiment will have to be declared `diagnostics_only` with the sign
of being trained "no", although the memory behind the node is really trained. This is a defect
of the expressiveness of the passport and not of my experiment, and it will go into the candidates of a change
of the product.

**The hard requirements of the node that I am obliged to keep, otherwise the run will fall with
a named refusal** (all are `LogicalUnitDynamicGraphNode.cs`): the identifier
of the unit in the request is obliged to match the identifier of the node (lines 315–316, the code
`DYNAMIC_GRAPH_NODE_REQUEST_UNIT_MISMATCH`); the names of the types of the input and the output in
the passport are obliged to match the actual types (lines 280–292); the answer of the unit
is obliged to return the same identifier, role and subject matter as the request (lines
325–330); the type of the output of a candidate is obliged to match the one requested (lines 370–371);
the list of the identifiers of the units is obliged to contain the main identifier (lines
361–365), the list of the references to the trace the main reference (lines 390–394), five
references of the passing are obliged to be non-empty (lines 397–404), and a declaration about
the semantic quality of a candidate is forbidden until the passport has declared it (lines
405–410).

## 4. The fingerprints of the trained state: what will change and what will not

The initial state and the state after the correction were trained on **the same training
text**: the correction changes only the answer of a row, and the choice of the training text does not see
the answer. Therefore:

- the fingerprint of the state of the vocabulary of pieces of words of the two states **will match**;
- the fingerprint of the map of lessons **will differ**: the answer of one row is changed;
- the fingerprint of the saved index of neighbours: the vectors and the identifiers are the same, but
  the building rests on a source of randomness common for the whole process
  (`06.VectorSearch/HnswIndex.cs`, line 41: `private static readonly Random
  _rng = new()`), therefore a bit-for-bit match of the file is **not obliged** to take place.
  I predict a match as the more probable one with two records, but I declare
  in advance: a difference of the fingerprint of the index is not a quality of the training.

Hence the strong assertion of the experiment: **one correction changes exactly one of the three
carriers of the trained state, the map of lessons, and this is enough to
turn over the final value in the storage on four rows of the examination of eight.**
And the honest limit of the same assertion: the side of the search of a neighbour is the same in both arms,
therefore the experiment measures the answering side of the memory and not its ability
to distinguish similar requests.

## 5. Which correction I expect to make and measure again

The expected finding: the signatures of the motifs take more place in the text of the request than
the distinguishing class of the task, and the feature level of the vector (the second half of
the 64 coordinates, `KnnLogicalUnit.cs`, lines 458–477) remains empty, because
the features of the predicates are not passed. That is, half of the trained representation is not
used at all, and the distinguishing part is diluted by a constant one.

The expected correction, as a separate third arm beyond the budget of the card and by
a direct order of the owner "make a correction of what the experiment found and measure
again": to take the constant signatures of the motifs out of the text into the feature level through
`predicate_ids` in the description of the request (`KnnLogicalUnit.cs`, lines 366–368), leaving in
the text only the class of the task. **The prediction about the correction:** the accuracy will not
change (8 of 8 remains 8 of 8), because it already rests against the ceiling; what will change is
the separability: the closeness between the vectors of the two classes of tasks must fall, that is,
the margin to an erroneous neighbour will grow. If the closeness does not fall or the accuracy
sinks, the correction is recognised as useless and will be recorded so.

I declare in advance: if the actual finding turns out to be another one, I mend and measure again
exactly it, and analyse this prediction as a miss.

## 6. What this prediction does not promise

- It does not promise that the training is more useful than the trivial rule: the reverse is predicted.
- It does not promise a transfer to other check profiles, other subject matters and
  other subcases of the card.
- It promises neither a cold observation before the training nor an unloading and a loading
  of the trained state: the card does not assign them to this passport, and they are not in
  the budget.
- It does not promise that a difference in the time between the arms is caused by the factor: there is one
  run, the order of the arms is pinned, the first arm carries the cost of the first compilation
  of the executable code.
- It does not promise a reproducibility of the fingerprint of the index of neighbours between runs.
