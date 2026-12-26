# The number of a node kind without a table of names: after a change of the numbering the trained memory answers with the same numbers, but they can no longer be read as categories

Domain (the subject topic of the training): a programming language, the recognition of the structure of C#: by one place in the code to name the kind of the next node of the parse tree (the check profile "the structure and classification of C#", number D02 in the card).
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without switching.
Checker: the check was not performed. A separate independent checker was not assigned; a self-check is not an independent check.
execution_status: **COMPLETED**. Both arms passed the whole assigned chain to the end, exit code 0, refused rows of the panel 0.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is a trained memory of structural vectors of the product nearest-neighbour predictor (`StructuralKnnPredictor`, the number of neighbours 1). The raw data before and after: [the panel before any training](before.json), [two trainings](arms.json), [the panel after the training](after.json), [the panel after the reload of the state](reload.json). Before the training there is no memory and the right answers are 0 of 12 in both arms; after the training both arms give 12 of 12. This is an acquired behaviour and not a retained one.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** on two indicators: the right answers after the reload of the state with a changed numbering (0 of 12 against 12 of 12) and the readability of the own records of the state (15 labels of 15 are read as a nonexistent category against 0 of 15).
Sources: the passport is the block "The current experiment" at the start of the card "Label codec, tie-break and the file boundaries of structural kNN" (`docs/plans/replanning-possible-diffs/experimets/cards/P27-structural-codec.md`), the subcase "the compatibility of the categories of the parse tree at writing and reading"; the set M-CODE is from the document of sets (`docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md`); the execution contract (`.../34-P-experiment-execution-contract.md`); the command is `pwsh -NoProfile -File .../P2701/Run-Experiment.ps1`. Nearby: [the schema of node kinds and both decoding maps](kind-schema.json), [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [fingerprints of the inputs](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the saved state of arm A](states/A_state.json), [the saved state of arm B](states/B_state.json), [time](timing.json), [the run log](run.log). The fingerprint of the repository at the moment of the run is `9c0edc7f80`.

## The hypothesis

The trained memory answers the question "which kind of node goes next". Both the features of the request and the answer itself are recorded by the numbers of node kinds. The present product takes the number directly from the numeric value of the node kind: the remainder of a division by 200 (`12.SemanticCompiler/Prediction/StructuralKnn.cs`, the method `StructuralVectorExtractor.NodeTypeId`, lines 159–162). The statement being checked was: if a state recorded by such numbers is read where the numbering of node kinds has shifted (another version of the Roslyn parser), the memory will stop being compatible with itself; and if a versioned table "the name of the node kind → the number of the feature" is saved next to the state and is applied in the same way at writing and at reading, the compatibility will be preserved. It was checked separately that an unknown category gives an explicit refusal and not the nearest accidental category.

## What was changed

One factor: by what the number of a node kind is assigned in the four fields of the kind (the node itself and its three ancestors) and in the label of the answer.

**Arm A** is the original numeric encoding of the product: the number = the remainder of a division of the numeric value of the node kind by 200. In the saved state there are only numbers, there is no table of names in it.
**Arm B** is a versioned table "the name of the node kind → the number of the feature" (the schema version `p2701-kind-name-codec-v1`), which is saved **together** with the state and is applied in the same way at the training and at a request. The names of node kinds do not depend on the numbering.

Further both arms do literally one and the same: they receive a structural vector by the product feature parser (`StructuralVectorExtractor.Extract`, lines 95–156), train the product memory (`StructuralKnnPredictor.Train`, lines 177–181) and ask it by the product predictor (`StructuralKnnPredictor.Predict`, lines 207–224).

There are no copies of product algorithms in the experiment. The host of the experiment substitutes only the four fields of the node kind in an already built product vector, and takes the other six fields (the place among the neighbours, the number of neighbours, the depth in the method, the depth of the scope, the file number, the syntactic role) from the product as they are. The identity is checked on the run itself: for all **122 nodes of both files** the vector assembled by the host with the product encoder is equal byte for byte to the vector of the product `Extract`, the divergences are 0. So the only working factor is the encoder of the node kind.

The diagnostic shift of the numeric values of node kinds (+7) is applied **only when a copy of the saved state is read** and represents another version of the parser. It does not change the reference: the reference is the **name** of the kind of the next node, which Roslyn itself computes on the requested file.

The comparison with the design snapshot named by the passport (`6e58d068db`): both named product files matched it byte for byte, divergences 0 ([comparison](source-snapshot-compare.json)). The first of them is executed in the experiment; the second (the consumer `35.ExperimentsV2/Experiments/E09StructuralKnn.cs`) was compared for the sake of the origin and was not executed in this run.

## What it was checked on

The training is two files of the set M-CODE verbatim: `LoopSeed` (four methods with counting loops) and `GuardSeed` (four methods with an input check). The parsing gave 71 and 51 nodes, that is, 70 + 50 = 120 neighbouring pairs inside the files; no pairs were built between the files. Both arms received one and the same order of nodes.

The declared schema is all the node kinds that the encoder has to encode at all (the kind of the node and the kinds of its three ancestors): **17 different kinds**. There is **not a single** collision of the original encoding on this material: all 17 remainders of a division by 200 are different. On this axis the material gives no contrast, and no conclusion about collisions is made from here.

The panel is the first 6 nodes of every file, 12 requests per arm. The reference of a row is the name of the kind of the next node in the same traversal order in which the training pairs were collected. The reference is not put into the answer: the forecast always returns the product `Predict`.

| Budget | Assigned by the passport | Actually |
|---|---:|---:|
| Trainings of the memory | 2 | 2 |
| Presentations at the training | ≤ 2560 | 240 |
| Requests: panel A right after the training | 12 | 12 |
| Requests: panel B right after the training | 12 | 12 |
| Requests: panel B after the reload | 12 | 12 |
| Requests: panel A after the reload | not in the budget line | 12 |
| Requests: the control of an unknown category | not in the budget line | 1 |
| **Requests to the memory in all** | **36** | **49** |
| Observations with an empty memory (counted separately) | — | 24 |
| Repeats of the run | 0 | 0 |

Above the budget line **two** groups were performed, both are listed separately and were not silently added to the main count "36":

1. **Panel A after the reload, 12 requests.** The budget line names only arm B after the reload. But the mandatory control of the same card requires "to separate the right forecasts at the training and the errors after the reload", and the errors after the reload arise exactly in arm A: without its panel this control cannot be fulfilled, and the comparison of the arms at the main stage would have stayed one-sided.
2. **The control of an unknown category, 1 request.** It is directly named in the controls of the card. Arm B refuses **before** the access to the memory, therefore it does not spend a request; arm A spends one.

The data, the factor, the number of trainings and the ceiling of presentations did not change.

## What was really trained

**The memory of the unit** was trained and not neural weights: the structural predictor has neither layers, nor an optimizer, nor a random number generator. There are 0 neural updates, and this is not "there was no training" but a different kind of trainable unit. Before the training every arm has 0 vectors, after it 120 each.

Before the training the memory is empty, and the predictor by its construction returns 0 without computing distances. This is an observation of the infrastructure (`NO_TRAINED_UNIT`) and not a forecast of a trained unit; the right answers are 0 of 12 in every arm. After the training both arms answer right 12 of 12: the behaviour is acquired.

The fingerprints of the sequences of pairs of the arms **differ** (`0f02735ea6…` for A, `12390e3834…` for B), and this is how it must be: exactly those numbers differ that the encoder assigns. Everything else matches: the order of the nodes, the number of pairs (120 and 120), the size of the memory (120 and 120) and the six non-encoding fields of every vector.

## What came out

### 1. The summary table

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right forecasts right after the training, of 12 | 0 | 12 | 0 | 12 | Both arms were trained; the parity control is passed |
| Rows where the answers of A and B matched, of 12 | — | 12 | — | 12 | With the same schema the factor changes nothing |
| Right forecasts after the reload with a shift, of 12 | — | 0 | — | 12 | The main difference of the factor: +12 in favour of B |
| Rows lost after the reload, of 12 | — | 12 | — | 0 | A loses everything, B loses nothing |
| Exact hits into the memory after the training, of 12 | — | 12 | — | 12 | The same: all the right answers are exact hits |
| Exact hits into the memory after the reload, of 12 | — | 0 | — | 12 | For A the property of an exact hit is destroyed |
| Different numbers in the answer after the reload, of 12 rows | — | 6 | — | 6 | There are still six numbers; they have no meaning any more |
| Different **decoded** answers after the reload | — | 1 | — | 6 | For A all 12 answers are read in the same way: "there is no such category" |
| Labels of the state read as another category, of 15 | — | 15 | — | 0 | The state of A is incompatible with its own reading |
| Node kinds in the vectors of the state read as another category | — | 16 of 16 | — | 0 of 17 | The same on the input side, not only in the answer |
| Vectors in the memory after the training | 0 | 120 | 0 | 120 | The training took place in both arms |

### 2. With the same schema the arms are indistinguishable: this is a mandatory control, and it is passed

All 12 rows gave the same decoded answer: `MethodDeclaration`, `PredefinedType`, `ParameterList`, `Block`, `ReturnStatement`, `NumericLiteralExpression`, twice each, because both files of the set begin in the same way. The numbers differ in this (for A `75, 21, 106, 192, 5, 149`; for B `9, 14, 12, 1, 15, 10`), and this is right: the number depends on the encoder and the category does not. The distance to the nearest neighbour equals 0 in all 24 rows.

### 3. After a change of the numbering what breaks in arm A is not the search for the neighbour but the reading of the answer

This is the main and the most exact result, and it is finer than "arm A fell apart".

After the reload arm A returned **the same six numbers** as before it (`75, 21, 106, 192, 5, 149`), in the same order. That is, the former nearest neighbour was found: the search survived. Something else was destroyed: it became impossible to read these numbers as categories: under the new numbering all 15 different labels of the saved state do not correspond to a single existing node kind. The right answers became 0 of 12 against 12 of 12 before the reload.

Why the search survived is measured and not assumed. The distances to the nearest neighbour became 5; 7; 8.5; 8.5; 8.5; 8.5 (and the same six values for the second file). This is exactly the sum of the penalties for a difference of the node kind fields in the weighted distance formula (`StructuralVector.DistanceTo`, lines 27–35): 3 for the first ancestor, 2 for the node itself, 2 for the second ancestor, 1.5 for the third one. The root class declaration has only one ancestor, therefore 3 + 2 = 5; a method declaration has two of them, therefore 3 + 2 + 2 = 7; the others have three, therefore 8.5. This penalty is added equally to **every** record of the memory, therefore the order of the records was decided by the remaining six fields, which do not depend on the encoder. On this material they were enough. On a material where the node kinds really distinguish the records the search would break too, but this is an assumption and not a measurement, and this is how it is recorded here.

Arm B at the same stage gave 12 of 12 at distance 0 in all rows: by reading the saved table of names it restored the same feature numbers that it had written.

### 4. An unknown category: only arm B has a refusal

The probe node kind is the loop statement `while` (`WhileStatement`), it does not occur in the training material once.

Arm B found that there is no such name in the saved table and returned an explicit refusal `UNSUPPORTED_KIND` **before** the access to the memory: the request to the memory did not even take place. Arm A has nothing to refuse with: it has neither a table of names nor the notion "there is no such kind in the schema". It computed the number 16, asked the memory, received the answer 149 at distance 8.5 and gave it out. This is exactly "the nearest accidental category" instead of a refusal: under the new numbering 149 does not correspond to any node kind.

### 5. The remainder of a division makes even a uniform shift nonuniform

A side measured observation. The shift of the numbering is uniform (+7), but after the remainder of a division by 200 three kinds of 17 jump over the boundary: `EqualsValueClause` 196 → 3, `VariableDeclaration` 194 → 1, `VariableDeclarator` 195 → 2. That is, the numbers do not simply "shift by seven": part of them falls into the very start of the range, where with another composition of the material they would collide with foreign kinds. No collisions arose on our material (0 groups), therefore the conclusion does not go further than this observation.

### 6. Expenses

| Quantity | Left-hand arm A | Right-hand arm B | Difference |
|---|---:|---:|---:|
| Time of training the memory, ms | 0.8731 | 0.0133 | the first in order is more expensive |
| Allocated at the training, bytes | 2,944 | 2,944 | 0 |
| Time of the panel of requests | not measured | not measured | not measured |
| Allocated on the panel | not measured | not measured | not measured |

The order is always A, then B; the first arm carries the one-time preparation of the runtime, therefore the difference in the training time is **not declared** to be caused by the factor. The comparable quantity here is the allocations at the training, and they are the same. The time and the allocations over the request panels were not taken in this run and stay unmeasured; no new run was made for the sake of obtaining them.

The processor time of the whole process is 843.75 ms, the accumulated peak of the working set 54,398,976 bytes. The build 29.8505673 s, the run 2.4669499 s, 32.3175172 s in all with the limits 600 / 900 / 1800 s. The build: 0 errors, 10 warnings, all of them in a product project and without a relation to the experiment.

The shape of the model: there are no layers, this is not applicable, what is trained here has a list of vectors instead of weights. The architecture levels Unit/Flow are not involved: the predictor is called directly as a component, there are no wrappers of the level of a logical unit, a flow or an orchestrator on this path.

## How many answers are an exact hit into the memory and how many are a real generalization

The honest answer: **there is not a single case of a real generalization in this experiment.**

The panel is built on the same two files that are part of the training. All 12 right answers of arm A and all 12 right answers of arm B right after the training were received at a distance to the nearest neighbour of **exactly 0**, that is, by an exact hit into a record of the memory collected from this very place of this very file. After the reload arm B has the same 12 of 12, also at distance 0.

A leak of an exact memory is not excluded here: it is present deliberately and is counted separately (the row "exact hits into the memory" in the table). This setup did not assign and did not perform a held-out independent exam on an unseen structure. Therefore everything that is measured belongs to the preservation and the right reading of what is already learned and not to the ability to answer about a new structure.

A useful side conclusion from the same fact: the indicator "an exact hit into the memory" does **not distinguish** the arms at the stage right after the training (12 of 12 in both). It begins to distinguish them only after the reload (0 against 12).

## The gains and the deteriorations

The useful measured improvements of the right-hand arm over the left-hand one:

1. The right answers after the reload of the state with a changed numbering: 12 of 12 against 0 of 12 (+12). 0 rows are lost against 12 lost ones.
2. The readability of the own records of the state: 0 labels of 15 are read as another category against 15 of 15; on the input side 0 of 17 against 16 of 16.
3. The behaviour on an unknown category: an explicit refusal `UNSUPPORTED_KIND` before the access to the memory against the given number 149, which does not correspond to any category.
4. The property of an exact hit into the memory is preserved after the reload (12 of 12 at distance 0) against its full loss (0 of 12, distances 5–8.5).

The deteriorations and unpleasant facts next to it:

1. **There is no gain in accuracy under ordinary conditions at all.** While the schema of writing and reading is one, the arms are indistinguishable: 12 of 12 both, a match of all 12 rows. The benefit of B shows itself only at a change of the numbering.
2. **Arm B is more expensive in the state.** Its saved file carries an extra table of 17 rows "name → number". On this material it is a trifle, but it is a constant price for every saving, and it is not measured separately in bytes here.
3. **The generalization is not proven for either arm** (see the previous section): all the right answers are exact hits into the memory.
4. **The contrast on collisions was not received:** on 17 node kinds the remainder of a division by 200 turned out to be unambiguous, 0 groups of collisions. It must not be asserted from this experiment that the original encoding loses categories because of collisions.
5. **The panel of 12 rows is narrower than it seems.** The first 6 nodes of both files of the set are one and the same sequence of kinds (`int Start() { return 1; }` is the same in `LoopSeed` and `GuardSeed`), therefore 6 different positions repeated twice were checked and not 12 different ones.
6. The time and the allocations over the request panels are not measured.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned set and the assigned panel saving a trained memory without a table "the name of the node kind → the number of the feature" makes it incompatible with its own reading as soon as the numbering of node kinds changes: 15 labels of 15 stop corresponding to any category, the right answers fall from 12 of 12 to 0 of 12, the property of an exact hit into the memory is lost completely. A versioned table, saved together with the state and applied in the same way at writing and reading, holds 12 of 12 and distance 0. Both arms are trained on one order of nodes with the same number of pairs, and the substitution touches exactly four fields of the node kind: for all 122 nodes the vector of arm A equals the product one byte for byte. The training took place: from an empty memory and 0 right answers to 120 vectors and 12 right answers after it.

**What the measurement does not prove and did not measure.** There is no generalization to an unseen structure here: the panel lies inside the training, all the right answers are exact hits into the memory. A real change of the version of the Roslyn parser was not performed; it is represented by a shift of the numeric values by +7 when a copy of the state is read. The behaviour on a corpus of more than two files, with another composition of node kinds and with a nonuniform (and not a constant) shift of the numbering was not checked. The conclusion "the search for the neighbour survived" belongs only to this material and is explained by the fact that the penalty for a difference of the node kind fields is the same for all records; on a material where the node kinds really distinguish the records the search would break too: this is an assumption and not a measurement. Collisions of the remainder of a division by 200 are absent on this material, therefore nothing is proven about them. The difference in time was received at the fixed order A, then B, and is not declared to be caused by the factor.

**A separate honest limit on the product.** In the present code there is **no** saving and reading of this state **at all**. The product consumer trains and asks the memory in one process and on one version of the parser: `12.SemanticCompiler/SemanticCompilerFacade.cs`, the method `TrainStructuralKnn` (lines 256–280) collects the pairs and calls `Train`, the method `PredictStructuralNextTokens` (lines 353–365) calls `PredictFromNode` right there; neither an export, nor an import, nor a state file exists for `StructuralKnnPredictor`. So the measured breakage is **not a found defect of working code but a measured price of an error that will be made by the first one who begins to save this memory to disk or to share it between versions of the parser**. Therefore the candidates below are preventive, and a transfer into the product is not proposed as an urgent one.

The exact source methods and the proposed candidates for the decision of Luba (the main code is not changed automatically):

1. `12.SemanticCompiler/Prediction/StructuralKnn.cs`, the method `StructuralVectorExtractor.NodeTypeId` (lines 159–162). Now the number of a node kind is the remainder of a division of the numeric value of the kind by 200, and nowhere is it accompanied by the numbering it was computed by. The candidate: when this memory gets a saving, to save together with it a versioned table "the name of the node kind → the number of the feature" and to build the numbers only through it. The measured price of the absence of such a table is 0 right answers of 12 instead of 12 and 15 unreadable labels of 15.
2. `12.SemanticCompiler/Prediction/StructuralKnn.cs`, the class `StructuralKnnPredictor` (lines 166–243). Now it has neither an export nor an import of the state, therefore the way of saving will be invented by the very first caller, who will most likely write bare numbers, as arm A did. The candidate: if a saving of the state is needed at all, to add it at once together with the schema version and the table of names, and when a mismatching version is read, to refuse explicitly and not to trust the numbers.
3. `12.SemanticCompiler/Prediction/StructuralKnn.cs`, the method `StructuralKnnPredictor.Predict` (lines 207–224). Now it returns a bare number and cannot say "I do not know such a category": for an unknown node kind it will return the nearest neighbour anyway. The candidate: a separate entry that returns an explicit refusal for a node kind outside the declared schema. The measured price of the absence of a refusal is the answer 149 for the knowingly unknown `while`, which does not correspond to any category.

The raw data: [the fingerprints of the inputs and sources](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the schema of node kinds and the decoding maps](kind-schema.json), [the panel before any training](before.json), [two trainings](arms.json), [the panel after the training](after.json), [the panel after the reload and the control of an unknown category](reload.json), [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [final status](status.json), [the saved state A](states/A_state.json), [the saved state B](states/B_state.json), [the build log](build.log), [the run log](run.log), [the console transcript](console-transcript.log), [time](timing.json). The input texts of the set lie nearby in the folder `fixtures`.

## The binding of the launch and waiting tool

The launch tool was chosen before the command was issued, according to the schema of the available tools of the current environment: a synchronous launch of the PowerShell shell with a documented limit of 600 000 ms for one call. This limit is sufficient with a large margin: the assigned limits of the experiment are 600 s for the build and 900 s for the run, actually 29.9 s and 2.5 s. The command was issued once, there are no repeats; the exit code was read from the same call (`0`). The claim for exclusive execution was created before the first parsing and the first access to the memory (`execution.claim`) and was kept.
