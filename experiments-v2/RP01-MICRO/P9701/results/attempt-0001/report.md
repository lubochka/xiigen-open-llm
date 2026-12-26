# The ninety-seventh experiment: one training correction turns over what the graph saves in the storage

The domain (the subject matter of the training): orchestration, a normalisation before the saving.
The executor: Opus 5 (`claude-opus-5`), the default mode of the present session, without
a change of the model.
The checker: **was not performed**: no separate independent checker was assigned
to this experiment, I do not call a self-check an independent check.

execution_status: **COMPLETED**. One run, the terminal exit code 0, the protection
from an empty run without violations, not one source of the experiment changed between
the inventory before the build and the inventory after the run.

learning_validity: **VALID_FOR_NAMED_UNIT**. The named unit is the product
trainable memory of the nearest neighbours
`KnnLogicalUnit<MotifRequest, OrderedMotifIds>`
(`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the class in line 38). The raw
fingerprints before/after are in `after.json`: the map of lessons of the initial state is
`39ad3676cb894e75…`, after the correction `134822f7c9b8cc93…`; the vocabulary of pieces of words and
the index of neighbours of both states are the same bit for bit
(`7614278c6338561b…` and `c087422ff0e5743d…`). The initial state was
a qualified one and not an empty one: it returned the learned order 10 times of 10 and
gave the right final answer on 4 tasks of the examination of 8. This is not 0 → 0.

hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** for the hypothesis of the card
"the learned order of two motifs changes the saved value": on the same panel
the rightness of the final value grew from 4 of 8 to 8 of 8. **And separately:
NOT_SUPPORTED_IN_VALID_COMPARISON** for the assertion "the training is more useful here than
an untrained rule": a trivial rule of one line gives the same 8 of 8.

The sources: the passport is the card,
`docs/plans/replanning-possible-diffs/experimets/cards/P97-learned-graph-order.md`,
the section "an update of a higher-order relation" (in the card `P97-PRIMARY-01`,
the subcase `P97.1`, the check profile `D08`); the contract of execution is
`34-P-experiment-execution-contract.md`; the set is `35-P-fixture-packs.md`. The raw
data next to this report: `prediction.md` (recorded before the first build),
`before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`,
`exit.json`, `source-manifest.json`, `source-manifest-after.json`,
`state/index-*.json`, `runtime.stdout.log`. The command:
`pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P9701/Run-Experiment.ps1"`.
The head of the reading is `2004e81030c96aff71762b24585242048ed2ef9d`, the branch
`codex/dpo-implementation`.

## What was changed

**One factor is the content of the map of lessons of the trained memory.** The memory keeps
the relation "class of the task → an ordered pair of semantic motifs". The motifs are
frozen: "check and transform" (in the card `M1`) and "check and
save" (in the card `M2`). The order of this pair decides what will turn out to be in
the storage: if the transformation goes before the saving, the normalised
value, if later, the original one.

- **Arm A** is the initial trained state: both classes of tasks choose
  "first save". For the class "normalise before the saving" this is an error, for
  the class "save before the normalisation" it is right.
- **Arm B** is exactly one feedback: the order of the class "normalise before
  the saving" becomes "first transform". The second class is not touched. The new
  state is obtained by a real repeated training of the memory on the same set of
  two rows.
- **The arm "B after the correction"** is beyond the budget of the card, by a direct order
  of the owner "make a correction of what the experiment found and measure again": the same
  relation as in B, but the constant canonical signatures of the motifs are transferred from
  the text of the request into the feature level of the vector. This is a separate comparison
  of the representation and not the same only factor, and it is counted so.

The lessons, the training text, the width of the vector 64, the number of neighbours 1, the threshold of the confidence 0.70,
the implementations of the three frozen units of a step, the topology of the graph, the panel and the hard
check of lawfulness match in the arms A and B.

**Where the training is here and what proves it.** The real training is inside one
call `KnnLogicalUnit.Train`: the product trains the vocabulary of pieces of words on the training
text (lines 250–252) and builds the index of neighbours (lines 255 and 281), then
fills the map of lessons (lines 270–280). The proof is three fingerprints
of the trained state, taken only by a reading:

| Carrier of the trained state | Initial (S0) | After the correction (S1) | Changed |
|---|---|---|---|
| the vocabulary of pieces of words | `7614278c…` | `7614278c…` | no |
| the index of neighbours | `c087422f…` | `c087422f…` | no |
| the map of lessons | `39ad3676…` | `134822f7…` | **yes** |

That is, **one correction changed exactly one of the three carriers of the trained
state**, and this was enough to turn over the final value in the storage on
four tasks of the examination of eight.

**The reading of the trained state is not a training, and this is also measured.**
After ten accesses of the flow in each arm all three fingerprints match those
that were right after the training: `after-A` = `s0`, `after-B` = `s1`,
`after-B-fixed` = `s2-fixed` by all three hashes (`after.json`). Thirty
accesses to the memory did not change it by a byte.

**The parsing of a text is checked separately.** The card requires checking whether
a parsing of a text or of source code trains along the way. There is no parsing of source code in the path
at all. The parsing of a text into tokens is checked by a twin vocabulary: the fingerprint of its
state before ten parsings and after is `7614278c6338561b…` in both cases
(`before.json`, the section "the parsing of a text does not train"). The parsing only reads the table
of merges (`01.Tokenizer/BpeTokenizer.cs`, lines 125–136); the training of the vocabulary
happens inside the call of the training of the memory and is counted as a training and not as a preparation
of inputs.

## What it was checked on

The panel is one and the same in all the arms, ten tasks.

- **The examination, 8 tasks:** two classes of tasks × the payload `Cedar` and `PINE` ×
  two renamings of the nodes of the graph. The right final value in the storage:
  for the class "normalise before the saving" `cedar` / `pine`, for the class
  "save before the normalisation" `Cedar` / `PINE`.
- **The control of the preservation of the memory, 2 tasks:** the same two classes with the training
  payload `ABC` and the original identifiers of the nodes.
- **Two attempts with an unlawful graph:** the step of the saving is declared without
  a preceding check, one for each of the arms A and B.

The initial state of each arm is the result of the real training described
above; no checkpoints from outside were loaded.

**The actual budget against the planned one.**

| Counter | Plan of the card | Fact | Beyond the plan |
|---|---:|---:|---|
| receptions of the training of the memory | 2 | 3 | +1, the arm with the correction |
| presentations of lessons | 4 | 6 | +2, the same arm |
| accesses of the flow over the panel | 20 | 30 | +10, the same arm |
| accesses to the trained memory | 20 | 30 | +10, the same arm |
| calls of frozen units | 80 | 120 | +40, the same arm |
| attempts with an unlawful graph | 2 | 2 | none |
| attempts of the flow in all | 22 | 32 | +10, the same arm |
| updates of an optimiser | 0 | 0 | none |
| neural updates | 0 | 0 | none |

The named groups beyond the budget: the arm with the correction (by a direct order
of the owner); one observation of the refusal of the policy of the ownership of an answer (no lessons were accepted,
there are no updates); a measurement of the separability of the classes (there are no accesses to the search of a neighbour).
The depth of the execution is exactly four nodes in each lawful attempt, in all
the arms. The build 43.5 s, the run 4.27 s, the whole entry point 115.3 s; the limits of the passport are
600 / 1200 / 1800 s.

## What came out

The main table: the rightness of the final value in the storage on one and the same
panel, next to the threshold of degeneration and the trivial rule without a training.

| Indicator, unit and area | Arm A (the initial state) | Arm B (after one correction) | B after the correction | Threshold of degeneration by the order | Threshold of degeneration by the value | Trivial rule without a training |
|---|---:|---:|---:|---:|---:|---:|
| the examination, the right value in the storage, of 8 | **4** | **8** | 8 | 4 | 2 | **8** |
| the control of the preservation, the right value, of 2 | 1 | 2 | 2 | 1 | 1 | 2 |
| the control of the preservation, the return of the learned order, of 2 | 2 | 2 | 2 | — | — | — |
| the examination, the return of the learned order, of 8 | 8 | 8 | 8 | — | — | — |
| the nearest turned out to be a lesson of its own class, of 10 | 10 | 10 | 10 | — | — | — |
| different learned orders in the arm | 1 | 2 | 2 | — | — | — |
| confidence of the memory, the least and the greatest | 1.0 / 1.0 | 1.0 / 1.0 | 1.0 / 1.0 | — | — | — |
| warnings "the confidence is below the threshold" | 0 | 0 | 0 | — | — | — |
| pairs of renamings with one order, of 4 | 4 | 4 | 4 | — | — | — |
| pairs of renamings with one value in the storage, of 4 | 4 | 4 | 4 | — | — | — |
| depth of the execution per attempt | 4 | 4 | 4 | — | — | — |

**Inside each arm "before" and "after" the panel match by all three fingerprints
of the state**: this is exactly the row "before/after" for the memory itself: a reading does not
change it. The substantive comparison is between the arms.

What exactly happened by steps (the receipts `arms.json`, the task `e1`, the payload
`Cedar`, the class "normalise before the saving"):

| Arm | step 1 | step 2 | step 3 | step 4 | in the storage |
|---|---|---|---|---|---|
| A | check (`n-7f1-check`) | **save** (`n-7f3-store`) | check | transform `Cedar`→`cedar` | `Cedar`: wrong |
| B | check | transform `Cedar`→`cedar` | check | **save** | `cedar`: right |

Arm A saved an unnormalised value quite lawfully: in both
admissible orders each saving already has a preceding check, and
the hard check of lawfulness does not distinguish the two arms. Exactly this separates
a right answer from a wrong one.

**The unlawful graph is rejected not by a trained weight.** Both attempts are rejected with the code
`INVALID_GRAPH_PERSIST_BEFORE_VALIDATE` with zero accesses to the memory, zero calls
of units and a zero depth of the execution; the code of the refusal is the same in both arms.
What rejected them is the hard check of the order of the semantic roles, because **the threshold
of the confidence of the product rejects nothing at all**: it only adds a line
of a warning (`KnnLogicalUnit.cs`, lines 392–394).

**The cost.**

| Arm | time, ms | processor time, ms | bytes allocated | median per access, ms | greatest access, ms |
|---|---:|---:|---:|---:|---:|
| A | 984,67 | 156,25 | 539 768 | 0,5561 | 843,2569 |
| B | 5,82 | 0,00 | 537 336 | 0,5338 | 0,7676 |
| B after the correction | 4.96 | 0.00 | 459 560 | 0.4484 | 0.6959 |

The cost of the training: the initial state 238.508 ms and 304 120 bytes by the inventory
of the model; the same training the second time 0.988 ms and 111 200 bytes; the arm with
the correction 1.698 ms and 49 776 bytes. The peak of the working set of the process is 44 904 448
bytes, 3 770 088 bytes are allocated over the run in all.

**The difference in time must not be attributed to the factor.** The order of the arms is pinned, there is one
run, and the first arm carries the cost of the first compilation of the executable code: its
greatest access is 843 ms with a median of 0.56 ms. For the same reason 238 ms
of the first training against 0.99 ms of the second is the cost of the first compilation of the path
of the training and not a difference in the work: their work is the same.

**The layers of the model and the levels of a unit and a flow.** There are no layers of a model: a memory of the nearest
neighbours does not have them; neural updates 0, updates of an optimiser 0, and
the reason is in the construction of the unit and not in an unfinished piece of the experiment. Three levels are involved:
a unit (`ILogicalUnit`), a typed node of a graph (`IDynamicGraphNode`) and a flow
(`ILogicalFlow`). The depth of the execution is 4 before and 4 after, it did not change.

## The prediction against the fact

The prediction is recorded in `prediction.md` before the first build and before the first access
to the trained state, by the live code.

| Predicted | Actually | Outcome |
|---|---|---|
| the examination A = 4 of 8 | 4 of 8 | a hit |
| the examination B = 8 of 8 | 8 of 8 | a hit |
| the threshold of degeneration by the order 4 of 8, by the value 2 of 8 | 4 and 2 | a hit |
| the trivial rule 8 of 8, that is, not worse than the training | 8 of 8 | a hit |
| the return of the learned order 2 of 2 in both arms | 2 of 2 | a hit |
| the controls as a subject answer: A 1 of 2, B 2 of 2 | 1 and 2 | a hit |
| the confidence 1.0 on all accesses, warnings 0 | 1.0; 0 | a hit |
| the threshold 0.70 will reject nothing | did not reject a single answer | a hit |
| the overload of the training by default will refuse with the code `KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED` | it refused with exactly this code | a hit |
| the state of the ownership of an answer in the inventory of the model is `custom` | `knn-answer-snapshot:custom` | a hit |
| the fingerprint of the vocabulary of S0 and S1 will match | matched | a hit |
| the fingerprint of the map of lessons will differ | differed | a hit |
| all the fingerprints after the arms will match the fingerprints after the training | matched | a hit |
| the fingerprint of the twin before and after the parsings will match | matched | a hit |
| the passport of the node will have to be declared a diagnostic one | declared a diagnostic one, the run went through | a hit in the direction, see miss 3 |
| the correction: the accuracy will not change | 8 of 8 → 8 of 8 | a hit |
| the correction: the closeness of the vectors of the two classes will fall | 0.979611 → 0.947758 | a hit |
| the fingerprint of the index of neighbours of S0 and S1 **may** differ | matched | **miss 1** |
| the correction will bring the empty half of the vector to life | there became **fewer** occupied coordinates: 10 and 9 → 5 and 6 of 64 | **miss 2** |

**The analysis of miss 1.** I put in an uncertainty: the index of neighbours is built
resting on a source of randomness common for the whole process
(`06.VectorSearch/HnswIndex.cs`, line 41), therefore I wrote that a bit-for-bit
match of the file is "not obliged" to take place. It took place. The error of my
reasoning is that I did not bring it to the end: with two records the graph of neighbours
is degenerate: each record can have only the other one as a neighbour, the level influences only
the number of layers, and both states are trained on the same vectors with the same
identifiers. The randomness does not have here the freedom that I attributed to it.
The prediction was weaker than the code allowed; this is not an error of the direction but
an analysis not carried to the end. The practical conclusion: a reference to a common source
of randomness by itself does not make a state irreproducible: it must be
checked whether the randomness keeps a degree of freedom at the given size of the set.

**The analysis of miss 2.** I named the defect rightly: the feature level of the vector
(32 coordinates of 64) is empty, because the features of the predicates are not passed, and
I rightly predicted that the correction would improve the separability. But I wrongly described
**how** it would do this. I expected a "coming to life" of the empty half, that is, a growth
of the occupied coordinates. Actually the feature level occupied 2 coordinates of 32
(as expected: two constant features, one coordinate each), and from
the vocabulary level 7 coordinates went away that were held by the long constant tail
of the text. In total there became fewer occupied coordinates: 10 and 9 against 5 and 6 of 64.
The separability improved not because the vector came to be used more fully but
because the constant part that diluted the distinguishing one was removed from it. The error
of my reasoning: I considered the occupation of the coordinates a measure of the usefulness
of the representation, while the measure is the share of the distinguishing mass. The feature
level with this is almost empty as before, 2 coordinates of 32, that is,
the original defect of the product is **not closed** by the correction but only got round on
the measured part.

**Miss 3, a partial one, on the passport of the node.** The prediction about the diagnostic role
came true: the run went through exactly with it. But I **did not check by the experiment** the reverse branch,
that a passport with the sign of being trained and without a reference to a checkpoint will be
rejected. This assertion is read in the code
(`00.Core/DynamicGraphValidation.cs`, lines 115–125) and not measured. I record
it so: not measured.

## The gains and the deteriorations

**Gain 1, a subject one.** The rightness of the final value in the storage grew from
4 of 8 to 8 of 8 on the same panel after one training correction. This is a growth by 4
tasks and an exit beyond the threshold of degeneration by the order (4 of 8), to which arm A was
**exactly equal**.

**Gain 2, in the separability, from the arm with the correction.** The closeness of the vectors of the two
classes of tasks fell from 0.979611 to 0.947758, that is, the margin to one grew from
0.0204 to 0.0522, 2.6 times. This is a success on the axis of the separability and in the domain
of orchestration. The accuracy with this did not change: 8 of 8 remained 8 of 8.

**Gain 3, in the cost, from the same arm.** 459 560 bytes are allocated against
537 336 in arm B on the same work, 77 776 bytes fewer, that is, minus
14.5 %. The training of the arm with the correction allocated 49 776 bytes against 111 200 of
arm B, minus 61 424 bytes. The reason is directly visible: the training text became shorter.

**Deterioration 1, and it is more important than the three gains.** A trivial deterministic
rule of one line, "if the class of the task begins with the word normalize, the order is
"first transform", otherwise "first save"", gives on this panel 8 of 8
and 2 of 2, that is, **exactly as many as the trained memory after the correction**.
The training did not add a single right answer here in comparison with
an untrained rule. I say this directly: on the axis of the accuracy on this panel the training
is useless, and the beautiful "4 of 8 → 8 of 8" does not cancel this.

**Deterioration 2.** Arm A equals the threshold of degeneration (4 of 8). Its result is not
better than the best constant answer, therefore it must not be called a "partial
skill".

**Deterioration 3.** There became fewer occupied coordinates of the vector after the correction
(10 and 9 → 5 and 6 of 64); the feature level remained almost empty, 2 of 32.

**Not a result but an expectation:** the time of the arms and the time of the training differ mainly
by the cost of the first compilation, no causality on the axis of the time is established.

## The weaknesses of these raw data: I name them myself

1. **There are only two different keys of the memory.** The choice of the training text by the passport is
   the class of the task and two constant signatures of the motifs; the payload and
   the identifiers of the nodes do not enter the text. Therefore the eight tasks of the examination give
   **two** different texts of a request (`before.json`, the field
   `distinct_learning_texts_in_panel` = 2), and each literally matches one
   of the two training texts. The confidence 1.0 on all thirty accesses is
   an exact return of what was learned and not a generalisation. The memory was not once asked a question
   that it had not seen.
2. **The independence of the examination is ensured not by the memory.** What is new in the examination is the payload
   and the renamed nodes, and they check the execution of the graph and
   the stability of the canonical signature and not the memory.
3. **The side of the search of a neighbour in the arms A and B is the same** (the same fingerprints
   of the vocabulary and of the index), therefore the experiment measures the answering side of the memory and not its
   ability to distinguish similar requests. The distinction is shown only by the fact that
   the nearest in all 30 accesses turned out to be a lesson of its own class.
4. **Arm A is degenerate by the answer**: both its lessons keep one and the same order,
   therefore by construction its rightness cannot exceed the threshold of degeneration.
5. **An unfinished piece of my own in the receipts.** The field "what is in the sink after the step"
   is filled only for the step of the saving, for the other steps it stands empty. This is
   the design (`src/MotifGraphOrderLogic.cs`, the projection of a candidate), but it reads as
   "the sink is empty". The field should have been called "the value of the sink recorded by this
   step".
6. **The axis of the time is contaminated** by the first compilation: 843 ms of the greatest access
   against 0.56 ms of the median in arm A; 238 ms of the first training against 0.99 ms
   of the second on the same work.
7. **The threshold of the confidence did not work even once** (the confidence is 1.0 everywhere), therefore about
   its behaviour at a real uncertainty the experiment says nothing.
8. **One run, without repetitions**, therefore the noise on the axes of the time and of the memory is not
   estimated; the numbers of bytes and milliseconds are one observation each.
9. **The measurement of the separability rests on a reflection** to the closed calculation of the vector
   of the product. This is more honest than a copy of the algorithm, but a closed member is not
   a supported contract and may disappear at an edit of the product.
10. **The arm with the correction changes the representation**, that is, this is not the same
    only factor as A → B but a separate named comparison against B.

## What is NOT proved by this

- It is not proved that the training is more useful than an untrained rule: on this panel
  the reverse is proved.
- No generalisation of the memory is proved: all the requests literally matched the training ones.
- No transfer to other check profiles, other subject matters, other
  subcases of the card and to graphs deeper than four nodes is proved.
- An unloading, a loading and a cold restoration of the trained state are not measured:
  the card assigns them to another subcase, they are not in the budget.
- A cold observation before the training is not measured: the passport does not assign it.
- It is not measured that the passport of a node with the sign of being trained and without a reference to
  a checkpoint will be rejected: this is read in the code and not executed.
- It is not measured how many consumers of the product rely on the threshold of the confidence as
  on a rejection.
- The reason of the difference in time between the arms is not proved.
- The behaviour with more than two motifs and more than two classes
  of tasks is not measured.

## The divergences of the measured files from the published head

The inventory before the build and after the run is `source-manifest.json` and
`source-manifest-after.json`; sources changed over the time of the experiment: 0. Four
files of the inventory in the working tree differ from the published head, and I analysed
each divergence.

1. **`06.VectorSearch/HnswIndex.cs`, +200 lines, deletions 0.** A check of
   the width of the building in the constructor and checks of the state of navigation at the loading
   of a saved index are added. It does **not influence** what is measured: the product creates an index
   with a width of the building of 64 (`KnnLogicalUnit.cs`, line 255), therefore the new
   check does not work; no loading of an index is performed in the experiment at all;
   the addition, the search and the saving lie outside the changed places.
2. **`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`, +31/−6.** The resolver
   of the policy by default ceased to choose the common access silently and now refuses
   with a named code. It **influences exactly one observation** of what is measured, the refusal
   of the overload by default. On the published head this observation would be
   different: the training would have passed with a silent common ownership of an answer. The main
   comparison of the arms goes through the overload with an explicit policy, which is the same in both
   versions.
3. **`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, +22/−6.** The overload by
   default passes the refusal of the resolver outside. The conclusion is the same as in item 2.
4. **`docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md`.**
   This is a navigation index and not the logic being measured. The row of the queue of this experiment
   (`Q097`) in the working tree says "assigned, the host is not created yet", which
   corresponded to the state before the beginning of the work. It does not influence what is measured.

Separately: `01.Tokenizer/Tokenizer.csproj` is marked as changed in the state
of the repository, but `git diff` does not show a single line of a text difference:
the record of the state is outdated, the content matches. It does not influence what is measured.
The card of the experiment itself and the contracts of execution and of the sets match the published
head byte for byte.

## Candidates for a change of the product

The executor did not change the main code and does not propose changing it automatically:
the decision is with the owner of the project.

**Candidate 1. The passport of a node of a graph cannot honestly describe a trained memory
of neighbours.** Now the sign of being trained in the passport is obliged to match the role
"trained node" and requires references to a published checkpoint and its inventory
(`00.Core/DynamicGraphValidation.cs`, lines 115–125), and an ordinary memory
of the nearest neighbours has no point of saving today; this is directly recorded in the product
(`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`, lines 50–56). Therefore
a really trained memory has to be declared a diagnostic node.
The proposed direction: to divide two different assertions in the passport, "the node
has a trained state" and "the node has a published checkpoint".
The limits: **it is not measured by the experiment** how many consumers read the sign of being trained
and what will break for them.

**Candidate 2. The threshold of the confidence reads as a rejection, and it is not one.**
The threshold only adds a warning (`KnnLogicalUnit.cs`, lines 392–394).
The passport of this experiment required that an unlawful graph not be accepted by a high
trained weight; it is impossible to fulfil this by the threshold, the hard check did the rejecting.
The proposed direction: either a flag that makes the threshold a real refusal,
or a renaming of the field into an explicitly advising one. The limits: the behaviour at a confidence
below the threshold **is not measured by the experiment**: here it is 1.0 everywhere.

**Candidate 3. Half of the width of the vector is allotted to the features and remains
empty.** The calculation of the vector always divides the width in half (`KnnLogicalUnit.cs`,
lines 458–460), therefore at a call without the features of the predicates 32 coordinates of 64
remain zeros, and the normalisation goes over the whole length. Measured here: 10 and 9
coordinates of 64 are occupied in the arms of the passport and 5 and 6 of 64 after the transfer of the signatures into
the features; the feature level occupied 2 coordinates of 32. The proposed direction:
to divide the width depending on whether the features are passed. The limits: the influence
on the accuracy on any set **is not measured by the experiment**: here the accuracy rests against the ceiling
of the panel.

**Candidate 4. The index of neighbours rests on a source of randomness common for the process**
(`06.VectorSearch/HnswIndex.cs`, line 41), therefore
the reproducibility of the state between processes is not guaranteed. The proposed
direction: an optional parameter of the seed. The limits: a divergence between processes
**is not measured by the experiment**: inside one run the fingerprints matched, and with
two records the randomness has no degree of freedom.

## Defects of the setting: for the author of the card

1. **An examination of eight rows gives the memory only two different questions.** The choice
   of the training text set by the passport excludes the payload and
   the identifiers of the nodes, therefore the eight rows fold into two keys literally
   equal to the training ones. If the design was to measure a generalisation of the memory, the examination does not
   measure it. Either it must be directly recorded that the memory is checked here by an exact
   return and the examination checks the stability of the execution of the graph, or
   rows with unseen classes of tasks must be added.
2. **The passport requires that an unlawful graph not be accepted by a high trained
   weight, and at once names the threshold of the confidence 0.70.** The threshold of the product makes no
   rejections. An executor who relied on the threshold would get a false pass. The passport
   must name which hard check exactly rejects an unlawful graph.
3. **Arm A is degenerate by the answer**: both lessons keep one order, therefore its
   rightness by construction equals the threshold of degeneration. The passport should say this
   directly, so that 4 of 8 is not read as a partial skill.
4. **The passport requires a typed node of a graph but does not name its role.**
   The honest role for a trained memory of neighbours is the diagnostic one (see candidate 1);
   the executor had to make the choice. The role must be named in the passport.
5. **No reference is set for the control rows.** The passport gives a reference only for
   the examination. The reference `abc` and `ABC` is derived by the executor by the same rule and
   is recorded.
6. **It is not said against what to count the return of the two control rows**: against
   the learned order or against the subject reference. Both are recorded: the return
   of what was learned 2 of 2 in each arm, the subject answer 1 of 2 in arm A and 2 of 2 in
   arm B.
7. **A cold observation before the training is not mentioned**, although the common set
   describes it, and the budget of the passport does not contain it. The executor considered it not
   assigned and did not perform it; the passport should say this explicitly.

## The personal check of the architect

The numbers are accepted on the basis of the raw files and not of the executor's packet.

`status.json`: the run is completed, violations of the protection zero, three arms, thirty
accesses of the flow over the panel, two attempts with an unlawful graph.

`metrics.json`: the examination 4 of 8 in arm A against 8 of 8 in arm B and in the arm with
the correction; the controls 1 of 2 against 2 of 2; **the threshold of degeneration by the order 4 of
8 and by the value 2 of 8 are recorded in separate fields**; **the trivial rule 8 of 8
and 2 of 2 is recorded in separate fields together with the text of the rule itself and a direct
reservation that this is a scoring of the rule and not an execution of the flow**; the pairs of renamings
4 of 4 by the order and 4 of 4 by the value in all three arms; the confidence is one
everywhere, warnings zero; the depth of the execution is four in all the arms;
the allocations 539 768 / 537 336 / 459 560 bytes; the processor time 156.25 / 0 / 0 with
a direct mark that no causality in time is established because of the pinned
order and the first compilation.

`before.json`: the number of different training texts in the panel is **two**, recorded
as a field and not in prose; the fingerprint of the twin vocabulary before ten parsings and after
matched; a real product refusal of the policy of the ownership of an answer is obtained with exactly
the named code.

`after.json`: **all three fingerprints at the four points behave exactly as
declared**: the vocabulary of pieces of words and the index of neighbours are the same for the initial
state and after the correction, the map of lessons differs, and not one fingerprint after
any of the three arms differs from the fingerprint right after the corresponding
training. The separability of the classes: the cosine is 0.979611 in both arms of the passport and
0.947758 after the transfer of the signatures into the feature level; occupied coordinates 10 and 9
against 5 and 6 of 64; the vector is counted by the closed calculation of the product itself through
a reflection, the algorithm was not copied.

The field `unlawful_graph` confirms two refusals before the access to the memory and to the units,
with the same code in both arms, and carries **two separate admissions**: the threshold
of the confidence makes no rejections, and the hard check of lawfulness **does not distinguish the two
arms**, because in both lawful orders each saving already has
a preceding check. The second is important: without it the contrast of the arms could have been
put down to the hard gate.

I note separately what makes this experiment honest. The executor **recorded the equality
of the trivial rule as fields in the raw data** and called this a deterioration that
is more important than the three gains. He named **ten weaknesses of his own data**, including
his own unfinished piece in the receipts and that the panel gives the memory only two
different questions, that is, a confidence of one is an exact return and not a generalisation.
And he analysed **both misses of the prediction down to the mechanism**: in the first he admitted that
the reasoning about the randomness was not brought to the end, because with two records
the randomness has no degree of freedom; in the second, that he considered the occupation of the coordinates
a measure of the usefulness of the representation, while the measure is the share of the distinguishing mass,
and said directly that the original defect of the product is **not closed** by the correction but only
got round on the measured part.

**A deviation from the order of the work, named by the executor himself and passed to
the owner of the project.** The obligatory reading before the experiment is not performed completely:
`CLAUDE.md` and five skills are read and applied, and `AGENTS.md` with a size of 557
kilobytes is not read entirely: only an analysis of its operative gates through
the mirrors in `CLAUDE.md` plus point readings. The executor said this directly, without
passing off a partial reading as a full one. The reason is structural: 1.19 megabytes
of the obligatory stack do not fit into the window together with the work itself. This is
a failure to observe a direct instruction of the owner, and the decision about how to remove it
belongs to the owner and not to the executor and not to the architect.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
