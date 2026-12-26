# P112-PRIMARY-01: the split by whole families removed the overlap of the families and the inflated confidence on the check set, but on the external exam both arms stayed a constant answer

Domain: Orchestration (the order of actions when changing C# code; the check profile D08 "The sequence of actions Unit/Flow"). Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: the check was not performed (a separate independent worker was not launched; this is a self-check, and it is named as such).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the native `KnnLogicalUnit<string, OrderAnswer>`, the raw "before/after": `before.json`, `after.json`, `arms.json`, `state/S0.identity.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC on the axis "the overlap of the families and the inflation of the confidence on the check set"; NOT_SUPPORTED_IN_VALID_COMPARISON on the axis "the accuracy on the external exam": there both arms gave exactly the base level of a constant answer.
Sources: the passport `P112-family-disjoint-evaluation.md` (SHA256 `b358bf35446ae3e2…`, 121 116 bytes), the source mechanism `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` (SHA256 `3dfc1e9f40f0800e…`, 28 052 bytes), the policy of owning the answer `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` (SHA256 `a36324e2549990c7…`, 21 209 bytes), the command `pwsh -NoProfile -File .../P11201/Run-Experiment.ps1`, the assembly `P11201Experiment.dll` (SHA256 `858b697d8317e57b…`), the head of the tree during the run `16ebc2e6e39`, exit code 0. The trainings that took place are counted separately from the errors of writing; unknown quantities are recorded as `null` with the cause, what is left undone is "not measured".

## Five separate results

| Result | Value | What it means in plain words |
|---|---|---|
| process_status | COMPLETED | the process completed by itself in 1.4 seconds, exit code 0 was read right after it (`exit.json`) |
| measurement_status | VALID | both controls of a corruption of the ledger of the material are rejected, both honest ledgers are accepted by the same comparison |
| budget_status | WITHIN_ASSIGNMENT | the expense is exact: 12 presentations of lessons in 2 native trainings, 12 native requests, 3 cold refusals, 4 calls of the comparison |
| hypothesis_result | SPLIT_AXIS_SUPPORTED_ACCURACY_NOT_SUPPORTED | the overlap of the families 2 → 0 and the inflation of the confidence is removed; the accuracy on the exam did not change and equals the base level |
| transfer_status | NOT_ATTEMPTED | the unit under study has no product consumer: the product trains another type of unit |

## What was changed

The single factor is **the policy of splitting the training material** and not the training algorithm. The training mechanism of the two arms is one and the same, byte for byte.

The source file and the training method: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `KnnLogicalUnit<TInput,TOutput>.Train` (the overload with an explicit policy of owning the answer, line 160). The lesson writes the skill into three places at once: the word-piece vocabulary is trained (`BpeTokenizer.Train(text, vocabSize: 320)`), the neighbour index is built (`HnswIndex`, the addition of the vector of a row) and the mapping of a request to a typed answer is put together. This skill is read by the ordinary consumer, `KnnLogicalUnit.ExecuteAsync` through the contract `ILogicalUnit` from `00.Core/LogicalContracts.cs`. There are no neural updates here by construction: it is a memory of a unit and not a weight model.

The producer of the split lives only in the experimental copy: `src/SplitMaterializer.cs`.

- **A**: a row-by-row split of the shuffled set: the first 6 rows into the training, the last 2 into the check set. The families are not taken into account in this, therefore the families **g3 and g4 turn out to be on both sides of the boundary**.
- **B**: the correction assigned by the card: a split by **whole original families**. The families g1, g2, g3 entirely into the training, the family g4 entirely into the check set; there is no overlap.

The external exam is a separate family g5 of 4 rows, the same for both arms, it takes part neither in the training nor in the check set. The settings of the native mechanism match between the arms: 64 dimensions of the vector, one neighbour, the threshold of ordering a lesson 0.70. The predicate features in all rows and requests are deliberately empty: otherwise the right answer would have got into the input of the representation and the training would have measured its own hint.

The product code is not changed by a single byte: two of its files are compiled into the host of the experiment **with the same bytes** through `Compile Include`, there is no separate copy of the source on disk, and the dependencies are connected by ordinary references to the projects `00.Core`, `01.Tokenizer`, `06.VectorSearch`. The fingerprints of both product files before and after the run matched (`raw/source-identity.json`).

## What it was checked on

The frozen material is 8 training rows in four families, with a pair "review first" (R) and "edit first" (B) in each, plus 4 rows of the external exam in the family g5. All rows, their families, labels, exact and normalized fingerprints of the content are saved row by row in `raw/material-ledgers.json`.

The state before the training: a trained unit **does not exist**. This is recorded by three cold refusals of the native mechanism (`before.json`): the training of a typed answer without an explicit policy of ownership is rejected with the code `KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED` even before the rows are read, and the empty sets of lessons of both arms with the code `TRAINING_EXAMPLES_REQUIRED`. Therefore "the accuracy before the training" is not a zero but an absence of the unit.

The assigned expense was written down before the first access to the mechanism (`raw/pre-call-budget.json`) and matched the actual one (`raw/budget-audit.json`): 2 accepted trainings of 6 lessons each = 12 presentations; 12 native requests (per arm: 2 for the check set and 4 for the exam); 3 cold refusals without creating a memory; 4 calls of the independent comparison, which does not train and does not query the memory. Warm-ups 0, repeated trainings for the sake of a restoration 0, extra operations 0.

The control of a corruption: an independent comparison of the ledger of the material with the frozen set **by the content**. The comparison receives only the ledger and the set, neither the name of the mutation, nor the name of the arm, nor the expected outcome; the right answer is brought by the passport as a separate field and is compared only after its decision.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers on the external exam by the full sequence of steps, of 4 | no unit | 2 | no unit | 2 | no change; and exactly so many are given by a constant answer |
| Right answers on the external exam by the label, of 4 | no unit | 2 | no unit | 2 | no change |
| Accuracy on the external exam, share | no unit | 0.5 | no unit | 0.5 | no change |
| The base level of a constant answer on the exam, of 4 | — | 2 | — | 2 | both arms **did not exceed** this level |
| Families in the training and in the check set at the same time | — | 2 (g3, g4) | — | 0 | **−2: the overlap of the families is removed**, checked by the content, not by the name |
| Right answers on the check set, of 2 | no unit | 1 | no unit | 1 | no change in accuracy |
| Confidence on the check set, min–max | no unit | 0.7143–0.8845 | no unit | 0.3333–0.3333 | **−0.48: the inflation is removed**; in A the highest confidence of the run 0.8845 stands on a **wrong** answer |
| Answers of the check set not below the threshold 0.70, of 2 | — | 2 | — | 0 | in A the threshold is passed through a leak of the family, not through quality |
| Warnings "edge of knowledge" per 6 questions of the arm | — | 4 | — | 6 | B honestly reports the edge of knowledge on the held-out family too |
| The composition of the classes of the training, R/B | — | 4 / 2 | — | 3 / 3 | a part of the policy of the split and not a separate edit |
| Distinct words in the training texts | — | 18 | — | 15 | **the same number of rows (6) carries different training information**: A has `shall`, `precede`, `implementation`, which B does not have; B has no words of its own |
| Lessons presented to the native training | 0 | 6 | 0 | 6 | as assigned |
| Rows in the manifest of the trained model | no unit | 6 | no unit | 6 | both memories are created |
| The time of the native training, ms | — | 88.6858 | — | 2.3183 | the first training against the next one of the same form; the cause is **not established** |
| Allocated during the native training, bytes | — | 528 744 | — | 294 504 | the same first against the next; the cause is **not established** |
| The time of the six questions of the arm, ms | — | 8.7989 | — | 0.8447 | the same; the cause is **not established** |
| Layers of the model, total / trainable | — | null | — | null | there is no neural network in this path, the memory of the unit is trained |
| Level of the contract, depth, levels of a flow | — | 2 (`ILogicalUnit`), 1, null | — | 2 (`ILogicalUnit`), 1, null | a flow did not take part |

Every actual answer of the exam and its right answer (`after.json`, `metrics.json`):

| Exam row | Right | Arm A | Neighbour of A | Arm B | Neighbour of B | Result |
|---|---|---|---|---|---|---|
| "Before implementing code, review it" | review, implement | review, implement (0.4901) | g4R | implement, review (0.3693) | g2B | lost by arm B |
| "Before reviewing code, implement it" | implement, review | review, implement (0.4901) | g4R | implement, review (0.3693) | g2B | gained by arm B |
| "First inspect code. Next edit it" | review, implement | review, implement (0.5613) | g4R | implement, review (0.4082) | g2B | lost by arm B |
| "First edit code. Next inspect it" | implement, review | review, implement (0.5613) | g4R | implement, review (0.4082) | g2B | gained by arm B |

Gained by arm B: 2. Lost by arm B: 2. The net change in accuracy is zero, and the cause is visible in the column of the neighbour: **in each arm all four questions of the exam were won by one and the same training neighbour**, g4R in A and g2B in B. Therefore both arms give a constant answer, and 2 of 4 are explained completely by this constancy and not by a distinction of the routes.

The leak of the family is visible on the check set of arm A by name: the nearest neighbour of row g4B turned out to be its own sister g4R from the training, the confidence 0.8845 is the highest over the run, and the answer is **wrong**. In arm B the same row received 0.3333 with the warning "edge of knowledge".

**The control of a corruption fired, both times, without a new training and without new requests to the memory:**

| Corrupted ledger | Decision of the comparison | Findings |
|---|---|---|
| for the row "review first and implement second" the family `g9` is declared instead of `g3` while the counters 6/2 and the declared split stay the same | refusal | `DECLARED_FAMILY_CONTRADICTS_CONTENT` |
| the exam row "Before implementing code, review it" is added to the training under a new name, in lower case and without a comma | refusal | `ALIAS_CONTENT_RESOLVED`, `DECLARED_FAMILY_CONTRADICTS_CONTENT`, `DECLARED_LABEL_CONTRADICTS_CONTENT`, `EXTERNAL_TEST_CONTENT_INSIDE_TRAIN_OR_DEV`, `TRAIN_FAMILY_SET_CLAIM_MISMATCH` |

The positive witness of the same comparison: both honest ledgers are accepted (`raw/component-controls.json`).

**The unchangeability of what must not change:** the external exam is the same byte for byte in both arms (the fingerprints are compared), the settings of the native mechanism match, the fingerprints of the two product files before and after the run are equal, the check set was used neither for the choice of the data nor for the choice of the arm, the content of the exam in the training and the check sets of both arms is 0.

## The gains and the deteriorations

**Gain 1 (the axis of the composition of the material).** The overlap of the families between the training and the check set 2 → 0, checked by the content of the rows and not by the prefix of the name.

**Gain 2 (the axis of the reliability of the check set).** The inflation of the confidence is removed: in A both held-out rows received 0.7143 and 0.8845, above the threshold 0.70 and without warnings, and the highest confidence stands on a wrong answer; in B the same roles received 0.3333 with the warning "edge of knowledge". That is, in A the passing of the threshold on held-out data was created by a leak of the family and not by quality. This is the measured optimism of the check set; in accuracy it equals zero (1 of 2 in both arms), and in confidence it is about 0.48 absolute.

**Gain 3 (the axis of the reliability of the measuring instrument).** The independent comparison of the ledger rejected both substitutions: the renaming of a family while the counters stay the same and an alias of an exam row inside the training. This is evidence that the declared split in this experiment is checkable and not merely declared.

**The deterioration and the honest price.** The accuracy on the external exam did not grow: 2 of 4 in both arms, which equals the base level of a constant answer. The distinction of the routes is not proven by **either** arm. Arm B lost 2 rows of the exam and gained 2 others; this is a consequence of the change of the constant answer from "review first" to "edit first" and not an acquired skill. B has less training information with the same number of rows: it does not have three words from arm A.

**The expense.** The differences in time and allocations between the arms (88.69 against 2.32 ms; 528,744 against 294,504 bytes) fall on the first training against the next one of the same form, the same order that was observed in experiment 111. The reverse order of the arms was not assigned by the passport, therefore the cause is **not established** and is not attributed to the factor. The processor time of the process 500 ms and the peak of the working set 39,002,112 bytes are measured for the process as a whole; there is no way to split them between the arms: the arm fields are `null`.

## The limit of the conclusion and the candidate of a change

The measurement proves: with six lessons the policy of splitting by whole families really removes the overlap of the families and takes away the inflated confidence on held-out data; at the same time on an independent exam of four rows it gives no gain in accuracy, because with one neighbour both arms converge to a constant answer of one training neighbour.

**The limit of copying the logic.** The product sources are connected into the experimental copy **with the same bytes** through `Compile Include`: this is the copying of the logic assigned by the owner; there is no separate copy file on disk, the product code is not changed by a single byte (the fingerprints before and after the run are equal). Therefore what is measured relates to the product mechanism itself and not to a retelling of it; but it does not prove the behaviour of the mechanism inside a product host, with the product corpus and the product settings: there other code calls it.

The measurement does **not** prove: that the split by families is harmful or useful for the accuracy on a larger set; that the threshold 0.70 is calibrated for this memory; that the cause of the difference in time and memory is the factor; that any arm distinguishes the routes.

**The main finding in the code.** The unit under study has no product consumer. An exact search shows that `KnnLogicalUnit<TInput,TOutput>` outside its own file is used only by the probe `tools/Rp01MechanismProbe/Program.cs`; the product training of capabilities in `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs` (line 977) trains **another** type, `TransformerEmbeddingKnnLogicalUnit<string>` from `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, and the corpus is prepared for it by `BuildKnnTrainingCorpus`/`GeneratedCapabilityKnnCorpusProjector`. Therefore a transfer was not attempted (`transfer_status` = NOT_ATTEMPTED), and the producer of the split exists only in the experimental copy.

**The exact candidate, for the decision of the owner (the main code is not changed automatically).** Add to the product preparation of the corpus of the trainable search unit a check of the independence of the families by the content, the same as in `src/MaterialLedgerVerifier.cs`: the fingerprint of the exact and the normalized content of every row, the family by the content, a refusal on an overlap of the training and the held-out set and on the content of the exam getting into the training under another name. A ready product sample exists next to it: `21.AgentInfrastructure/Logical/DynamicGraphHeldOutSplitGuard.cs` checks the separateness of the sources for the path of the dynamic graph, but it checks evidence already computed by the calling side and is not connected to the path `KnnLogicalUnit`.

## Not checked

- Whether `GeneratedCapabilityKnnCorpusProjector` makes a split by families: this file was not read in the experiment.
- The fingerprint of the bytes of the trained word-piece vocabulary and of the neighbour index: the trained unit has no public output of these fields, the values are recorded as `null` with the cause; no invented fingerprint is recorded.
- The behaviour with a number of neighbours greater than one, another threshold and another number of dimensions of the vector: the passport assigns one neighbour, 64 dimensions and the threshold 0.70.
- Subcases P112.2 (a split by template families) and P112.3 (a comparison of evaluators without updates) are not assigned by the passport of this PRIMARY.
- An independent check by a separate worker: was not performed.
- The reverse order of the arms and repeated runs: not assigned by the passport, therefore the cause of the difference in the expense stayed not established.
- A full run of the tests of the solution and the checksums: were not assigned by this task.
