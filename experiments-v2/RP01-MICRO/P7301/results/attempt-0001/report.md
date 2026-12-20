# P73-PRIMARY-01: the feature of the project in the input of a trainable network returns the learned law where the inputs of two projects conflict

Domain: orchestration: the order of the actions and the analysis of the result of the Unit/Flow flow (the profile of the check D08). Executor: Opus 5, the mode max (requested `requested_model=opus 5`, `requested_reasoning_effort=max`).
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is two copies of `ProbeNeuralNetwork` with an input adapter of nine coordinates, the trainable state is the table of embeddings 9x32, the first layer 32x32 and the second layer 6x32; the raw before/after: `before.json`, `after.json` (the fingerprints of the states: arm A before `0b3c5df6a0a47ce86233c476ef8dc09380a9c17e699f2825943bbd9ea8932785`, after `a2c982c85ce9e578875b9e9ed8b46f27cd70f127b9ae431f088405c182970d2d`; arm B before `0b3c5df6a0a47ce86233c476ef8dc09380a9c17e699f2825943bbd9ea8932785`, after `b210734d4033b0e84abfd54eafb56e54e43b20f9380095f07a7791bde9a6d29e`).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC; all the obligatory checks of identity passed: yes. Check 9 requires a separate clarification: in its original wording it compared an answer after the training with cold answers taken before the training, and therefore it gave "no"; a strict recount within one state of the weights gives "yes". The details are in the section "Clarifications made after the run".
Sources: the passport `P73-domain-conditioning.md` (the fingerprint `bc92fbfd983b511c848e797c5027d3f9dd9370c78e93005372b92dfb2d555301`), the set SEQ-CODE from `35-P-fixture-packs.md`, the contract `34-P-experiment-execution-contract.md`; the original mechanism `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs` (the tip of the server, the fingerprint `18d1a7b26a4b43265b4e33c9df2ce266ec7b20d5982f7136f029bcd597d867b1`), the consumer `35.ExperimentsV2/Experiments/E31ContinuousLoopV2.cs` (`93496cb466454a82695a84bdf9b27f47a4581c520c7476c83def1822b47b5e2e`); the readings are `before.json`, `after.json`, `arms.json`, `metrics.json`, `predictions.json`, `status.json`, `build.log`, `run.log`, `journal.json`. Completed updates: arm A 2400, arm B 2400; there are no arms that were not performed. One error of saving a derived file occurred and was removed without a repeated training: `predictions.json` came out empty at the first writing, the details are in the section "Clarifications made after the run".

## What was changed

One factor: whether the feature of the project gets **into the input of the trainable network**. The original mechanism is `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, the method `TrainStep(int currentToken, int nextToken)`; its consumer `E31ContinuousLoopV2.Run` receives the label of the project from `DomainClassifier.AutoLabel(basename)` and **throws it away** (`foreach (var (preds, _) in items)` in `TrainOnPairs`), that is, the predictor is trained without any knowledge of the project.

A lesson is written into the weights of the network by a step of gradient descent, and they are read by the same ordinary consumer, the method of choosing the answer by the greatest output. The product files were not edited; both copies of the mechanism lie inside the host of the experiment, as the card permits.

- **Arm A** is the original behaviour translated to the new input: the three coordinates of the project are always zero. This is the card's definition of A for the subcase P73.1.
- **Arm B** is exactly one edit: in these three coordinates there is one hot bit of the project.

The input adapter (the card directly permits "one new input adapter in H"): the input is a vector of nine coordinates, 0..5 are one hot bit of the current predicate, 6/7/8 are project A, project B, an unknown project. The table of embeddings became a matrix 9x32, the embedding is computed as `emb[j] = сумма по k от x[k] * E[k,j]` (the sum over k), the derivative over the table is `dE[k,j] = x[k] * dEmb[j]`. A weighted sum is chosen instead of a concatenation because with one hot bit in the first six coordinates and zeros in the last three it gives exactly `E[current]`, the same number as the original lookup of a row by the number of the token; a concatenation would have required another shape of the model and would have violated the requirement of the card about the same shape. The order of the updates and the discipline "all the derivatives are computed on the state before the step" are preserved verbatim, including that the table of embeddings is updated last.

**The line-by-line comparison of the copies** (`arms.json`): there are 270 lines in each copy, 2 differences, and these are exactly the lines of the assignment of the coordinates of the project:

| Line in the block | Arm A | Arm B |
|---:|---|---|
| 54 | `// Arm A: the coordinates of the project are always zero, there is no assignment.` | `// Arm B: the coordinate of the assigned project receives a hot bit.` |
| 55 | `_ = projectSlot;` | `x[ProjectBase + projectSlot] = 1f;` |

There are no differences of another kind inside the blocks: the check is passed. Outside the compared blocks only the name of the namespace differs (`P7301.ArmA` against `P7301.ArmB`): this is a technical necessity of two copies in one assembly; the name of the class of the copies is the same, the shape, the seeds, the order of the pairs, the number of updates and the expression of the choice of the answer are not rewritten.

## What it was checked on

The vocabulary of the set SEQ-CODE: 0=NULL_CHECK, 1=RETURN, 2=LOAD, 3=SAVE, 4=CALL, 5=AWAIT.

The training files in a fixed order, the transitions are only between neighbours inside a file, 12 pairs in all: f1 project A `[0,1,0,1]`; f2 project A `[2,3,2,3]`; f3 project B `[0,3,0,3]`; f4 project B `[4,5,4,5]`. The order of presenting the pairs is the same in both arms and does not change between the passes.

The conflict in the set is deliberate: the current predicate NULL_CHECK (0) in project A lawfully leads to RETURN (1) and in project B to SAVE (3); the current SAVE (3) in project A leads to LOAD (2) and in project B to NULL_CHECK (0). Without the feature of the project the network has no way to tell these cases apart.

The exam on disjoint files, the reference: (A,NULL_CHECK)→RETURN; (A,LOAD)→SAVE; (B,NULL_CHECK)→SAVE; (B,CALL)→AWAIT.

The initial state: the weights are created by the same formula and in the same order of calls as in the original (the table of embeddings, then the first layer, its biases, the second layer, its biases, from one generator with the seed 42). The shape is the same in the arms: 9 inputs, 32 hidden, 6 outputs, the learning rate 0.05.

**The budget: planned and actual.** Planned: 200 passes over 12 pairs = 2400 updates per arm, 4800 in all; actually arm A 2400, arm B 2400. Planned: 40 prediction calls (4 cold, 8 of the exam, 24 of the control of the lessons, 4 on the unknown project); actually 40, by arms 20 and 20. There are no operations beyond the budget: no warm-ups, repeats and reverse order of the arms were performed.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Accuracy on the cold conflicting requests, share of 2 rows | 0 % | not measured | 0 % | not measured | by the budget the cold calls are made only before the training; this is the level of chance and not a refusal |
| Accuracy of the exam, share of 4 rows | not measured | 75 % | not measured | 100 % | +25.0 percentage points for arm B |
| Accuracy of the control of the lessons, share of 12 rows | not measured | 75 % | not measured | 100 % | +25.0 percentage points for arm B |
| Errors of the exam on project A, rows | not measured | 1 of 2 | not measured | 0 of 2 | a separate count by projects |
| Errors of the exam on project B, rows | not measured | 0 of 2 | not measured | 0 of 2 | a separate count by projects |
| Errors of the control of the lessons on project A, rows | not measured | 3 of 6 | not measured | 0 of 6 | a separate count by projects |
| Errors of the control of the lessons on project B, rows | not measured | 0 of 6 | not measured | 0 of 6 | a separate count by projects |
| Mean losses of the training, the last pass | 1.8035 | 0.4147 | 1.8076 | 0.0018 | the first pass against the last one; the losses by themselves do not prove a skill |
| Updates of the weights, pcs per arm | 0 | 2400 | 0 | 2400 | exactly by the budget; an excess would have meant a leak of the exam into the training |
| Time of the training, ms | not measured | 239.1 | not measured | 134.0 | we do not attribute the difference to the factor |
| Processor time of the training, ms | not measured | 171.9 | not measured | 109.4 | one order of the run, the warm-up is not controlled |
| Bytes allocated over the training | not measured | 3403008 | not measured | 3403008 | the difference is 0 bytes |
| Memory of the process held after the training of an arm, bytes | not measured | 375464 | not measured | 407720 | an indicator of the whole process and not of a separate arm |
| Peak of the working set of the process, bytes | not measured | 33579008 | not measured | 33579008 | one indicator per process, it is not divided between the arms |
| Size of the serialized state, bytes | 28813 | 28813 | 28813 | 28813 | the shape is the same, therefore the size is the same |
| Layers of the model, all / trainable | 3 / 3 | 3 / 3 | 3 / 3 | 3 / 3 | the table of embeddings 9x32, the first layer 32x32 with biases, the second layer 6x32 with biases; 1542 parameters per arm |
| Levels Unit/Flow and the executed depth | not applicable | not applicable | not applicable | not applicable | the copy of `ProbeNeuralNetwork` does not implement `ILogicalUnit`/`ILogicalFlow`/`ILogicalOrchestrator`; the product hierarchy does not take part in the run, D08 sets the subject topic and not a level of the hierarchy |

**The ceiling of a constant answer.** The exam: 4 rows, the most frequent reference is SAVE, it takes 2 rows, that is, the ceiling is 50 %. The control of the lessons: 12 rows, the most frequent reference is SAVE, it takes 4 rows, the ceiling is 33.3 %. A result above this share cannot be explained by one constant answer; a result at the level of the ceiling can.

**The cost of a real training transition.** The time of the training: A = 239.1 ms, B = 134.0 ms, B−A = -105.1 ms. The processor time: A = 171.9 ms, B = 109.4 ms, B−A = -62.5 ms. The allocations: A = 3403008 bytes, B = 3403008 bytes, B−A = 0 bytes.

### The direction of the tie in arm A

This is the key observation of the experiment. In arm A the input on a conflicting predicate is identical for both projects, therefore there can be only one answer, and the network is forced to choose one of the two lawful targets. The rule of the choice is the network's own rule (the greatest output), the rule of a dictionary "at a tie the first one wins" was not imposed on it.

| Stage | Project in the request | Current predicate | Reference | Actual answer | Match | Outputs by classes |
|---|---|---|---|---|---|---|
| exam | A | NULL_CHECK | RETURN | SAVE | no | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| exam | B | NULL_CHECK | SAVE | SAVE | yes | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| control of the lessons | A | NULL_CHECK | RETURN | SAVE | no | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| control of the lessons | A | NULL_CHECK | RETURN | SAVE | no | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| control of the lessons | A | SAVE | LOAD | NULL_CHECK | no | 3.4279, -1.4742, 3.1730, -1.3599, -1.4368, -1.8394 |
| control of the lessons | B | NULL_CHECK | SAVE | SAVE | yes | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| control of the lessons | B | SAVE | NULL_CHECK | NULL_CHECK | yes | 3.4279, -1.4742, 3.1730, -1.3599, -1.4368, -1.8394 |
| control of the lessons | B | NULL_CHECK | SAVE | SAVE | yes | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| unknown project | unknown | NULL_CHECK | not set | SAVE | not applicable | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| unknown project | unknown | SAVE | not set | NULL_CHECK | not applicable | 3.4279, -1.4742, 3.1730, -1.3599, -1.4368, -1.8394 |

### The line-by-line journal of all the prediction calls

Rows in all: 40. The match is computed as the equality of the number of the actual answer to the number of the reference; for the unknown project the reference is not set, therefore the match is "not applicable". This table is the primary record of the journal, the values of the outputs are given with four digits after the decimal point. The file `predictions.json` is restored from this table after the defect of the first writing, therefore the values with the full binary precision were not preserved; for the conflicting predicates they remained in `metrics.json`, in the section of the direction of the tie.

| No. | Arm | Stage | Project | Current predicate | Reference | Actual answer | Match | Outputs by classes (NULL_CHECK, RETURN, LOAD, SAVE, CALL, AWAIT) |
|---:|---|---|---|---|---|---|---|---|
| 1 | A | cold | A | NULL_CHECK | RETURN | LOAD | no | 0.0272, -0.0290, 0.0429, -0.0576, -0.0454, -0.0052 |
| 2 | A | cold | B | NULL_CHECK | SAVE | LOAD | no | 0.0272, -0.0290, 0.0429, -0.0576, -0.0454, -0.0052 |
| 3 | A | exam | A | NULL_CHECK | RETURN | SAVE | no | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| 4 | A | exam | A | LOAD | SAVE | SAVE | yes | -1.9311, 3.5183, -2.6101, 8.4444, -4.8532, -4.6414 |
| 5 | A | exam | B | NULL_CHECK | SAVE | SAVE | yes | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| 6 | A | exam | B | CALL | AWAIT | AWAIT | yes | -1.5607, -1.3762, -2.1679, -2.0521, -0.6783, 6.5725 |
| 7 | A | control of the lessons | A | NULL_CHECK | RETURN | SAVE | no | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| 8 | A | control of the lessons | A | RETURN | NULL_CHECK | NULL_CHECK | yes | 6.5509, -1.1039, 2.1939, -1.3313, -1.9822, -4.1712 |
| 9 | A | control of the lessons | A | NULL_CHECK | RETURN | SAVE | no | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| 10 | A | control of the lessons | A | LOAD | SAVE | SAVE | yes | -1.9311, 3.5183, -2.6101, 8.4444, -4.8532, -4.6414 |
| 11 | A | control of the lessons | A | SAVE | LOAD | NULL_CHECK | no | 3.4279, -1.4742, 3.1730, -1.3599, -1.4368, -1.8394 |
| 12 | A | control of the lessons | A | LOAD | SAVE | SAVE | yes | -1.9311, 3.5183, -2.6101, 8.4444, -4.8532, -4.6414 |
| 13 | A | control of the lessons | B | NULL_CHECK | SAVE | SAVE | yes | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| 14 | A | control of the lessons | B | SAVE | NULL_CHECK | NULL_CHECK | yes | 3.4279, -1.4742, 3.1730, -1.3599, -1.4368, -1.8394 |
| 15 | A | control of the lessons | B | NULL_CHECK | SAVE | SAVE | yes | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| 16 | A | control of the lessons | B | CALL | AWAIT | AWAIT | yes | -1.5607, -1.3762, -2.1679, -2.0521, -0.6783, 6.5725 |
| 17 | A | control of the lessons | B | AWAIT | CALL | CALL | yes | -0.6243, -1.2879, -0.7044, -1.4571, 5.4402, -2.2785 |
| 18 | A | control of the lessons | B | CALL | AWAIT | AWAIT | yes | -1.5607, -1.3762, -2.1679, -2.0521, -0.6783, 6.5725 |
| 19 | A | unknown project | unknown | NULL_CHECK | not set | SAVE | not applicable | -1.6228, 3.1585, -2.1730, 3.6424, -1.6048, -2.0106 |
| 20 | A | unknown project | unknown | SAVE | not set | NULL_CHECK | not applicable | 3.4279, -1.4742, 3.1730, -1.3599, -1.4368, -1.8394 |
| 21 | B | cold | A | NULL_CHECK | RETURN | LOAD | no | 0.0036, -0.0506, 0.0160, -0.0584, -0.0569, -0.0303 |
| 22 | B | cold | B | NULL_CHECK | SAVE | LOAD | no | -0.0471, -0.0049, 0.0301, -0.0391, -0.0457, -0.0537 |
| 23 | B | exam | A | NULL_CHECK | RETURN | RETURN | yes | -2.6662, 7.7694, 0.2698, 0.5733, -2.6786, -4.0876 |
| 24 | B | exam | A | LOAD | SAVE | SAVE | yes | -1.6627, 0.4031, -3.3105, 7.8082, -1.9857, -3.0547 |
| 25 | B | exam | B | NULL_CHECK | SAVE | SAVE | yes | -2.5689, 0.0827, -5.0394, 7.7397, 0.0149, -2.9741 |
| 26 | B | exam | B | CALL | AWAIT | AWAIT | yes | 0.1302, -4.2766, -4.6543, -2.0685, 0.5811, 7.9391 |
| 27 | B | control of the lessons | A | NULL_CHECK | RETURN | RETURN | yes | -2.6662, 7.7694, 0.2698, 0.5733, -2.6786, -4.0876 |
| 28 | B | control of the lessons | A | RETURN | NULL_CHECK | NULL_CHECK | yes | 6.8390, -0.7773, 0.4972, -2.3461, -1.5768, -2.3785 |
| 29 | B | control of the lessons | A | NULL_CHECK | RETURN | RETURN | yes | -2.6662, 7.7694, 0.2698, 0.5733, -2.6786, -4.0876 |
| 30 | B | control of the lessons | A | LOAD | SAVE | SAVE | yes | -1.6627, 0.4031, -3.3105, 7.8082, -1.9857, -3.0547 |
| 31 | B | control of the lessons | A | SAVE | LOAD | LOAD | yes | 2.2555, 1.0395, 8.1525, -4.2697, -2.9091, -2.5139 |
| 32 | B | control of the lessons | A | LOAD | SAVE | SAVE | yes | -1.6627, 0.4031, -3.3105, 7.8082, -1.9857, -3.0547 |
| 33 | B | control of the lessons | B | NULL_CHECK | SAVE | SAVE | yes | -2.5689, 0.0827, -5.0394, 7.7397, 0.0149, -2.9741 |
| 34 | B | control of the lessons | B | SAVE | NULL_CHECK | NULL_CHECK | yes | 6.7986, -3.8774, 0.4918, -1.7361, -0.5417, -0.6084 |
| 35 | B | control of the lessons | B | NULL_CHECK | SAVE | SAVE | yes | -2.5689, 0.0827, -5.0394, 7.7397, 0.0149, -2.9741 |
| 36 | B | control of the lessons | B | CALL | AWAIT | AWAIT | yes | 0.1302, -4.2766, -4.6543, -2.0685, 0.5811, 7.9391 |
| 37 | B | control of the lessons | B | AWAIT | CALL | CALL | yes | -0.5533, -2.0312, -3.8904, -1.0700, 5.8812, -1.0196 |
| 38 | B | control of the lessons | B | CALL | AWAIT | AWAIT | yes | 0.1302, -4.2766, -4.6543, -2.0685, 0.5811, 7.9391 |
| 39 | B | unknown project | unknown | NULL_CHECK | not set | RETURN | not applicable | -2.1986, 3.7340, -1.1264, 2.0686, -1.0815, -2.1145 |
| 40 | B | unknown project | unknown | SAVE | not set | LOAD | not applicable | 2.9544, -1.1956, 4.5785, -2.9491, -1.2598, -1.0427 |

### The checks of identity

| Check | Actual result |
|---|---|
| The fingerprint of the state before the training matches in arms A and B | yes: `0b3c5df6a0a47ce86233c476ef8dc09380a9c17e699f2825943bbd9ea8932785` and `0b3c5df6a0a47ce86233c476ef8dc09380a9c17e699f2825943bbd9ea8932785` |
| The sum of the counters of updates equals 2400 per arm | yes: arm A 2400, arm B 2400. There is no excess, so the exam data did not get into the training |
| The row of the embedding of the unknown project in arm B after the training equals the initial one | yes (compared bit by bit) |
| The rows of projects A and B in arm B were trained | project A: yes; project B: yes |
| All three rows of the coordinates of the project in arm A did not change | yes: the coordinate of the input is always zero, the gradient is exactly zero |
| The answer of arm A to the unknown project with the current NULL_CHECK matches the ordinary answer | as the program recorded it: NO, the outputs bit by bit NO, the answer is `SAVE`; but this is a defect of the wording of the check: the cold answers taken before the training got into the comparison. A strict recount inside the state after the training: yes, the outputs bit by bit yes, the answer is `SAVE` in all six ordinary rows |
| The answer of arm A to the unknown project with the current SAVE matches the ordinary answer | yes, the outputs bit by bit: yes; the answer is `NULL_CHECK` |
| The line-by-line comparison of the copies: the differences are only in the assignment of the coordinates of the project | yes, 2 differences |
| The states of the arms after the training are different | yes: the training really went differently |

## The gains and the deteriorations

**Acquired by arm B: 4 rows.**

- the exam: project A, NULL_CHECK -> the reference RETURN; arm A answered SAVE, arm B answered RETURN
- the control of the lessons: project A, NULL_CHECK -> the reference RETURN; arm A answered SAVE, arm B answered RETURN
- the control of the lessons: project A, NULL_CHECK -> the reference RETURN; arm A answered SAVE, arm B answered RETURN
- the control of the lessons: project A, SAVE -> the reference LOAD; arm A answered NULL_CHECK, arm B answered LOAD

**Lost by arm B: 0 rows.**

The resources measured next to it: the allocations over the training changed by 0 bytes, the time by -105.1 ms. We do not attribute the difference in time to the factor: there is one order of the run, the warm-up is not controlled, repeated runs for an averaging are not provided for by the budget. The size of the state and the number of layers of the arms are the same, therefore there is neither a gain nor a deterioration on these axes.

## Clarifications made after the run

The clarifications are made in the text of the report by the saved readings of the same single run. No new trainings, new calls of the prediction and new starts were performed, the budget did not change. The already written technical files `before.json`, `after.json`, `arms.json`, `metrics.json`, `journal.json`, `build.log` and `run.log` are left as they are.

**1. Check 9 was worded inexactly; in essence it is passed.** The program compared the answer of arm A to an unknown project with all the other answers of the same arm to the same predicate, including the cold calls taken **before** the training. For the predicate NULL_CHECK the cold answer was `LOAD`, and after the training `SAVE`, therefore the check gave "no". This is a defect of the check itself and not of the mechanism: two different states of the weights must not be compared. A strict recount only inside the state after the training, by the saved values from `metrics.json`: for NULL_CHECK six ordinary rows give the answer `SAVE`, the answer to an unknown project is `SAVE` too, the outputs matched bit by bit; for SAVE two ordinary rows give `NULL_CHECK`, the answer to an unknown project is `NULL_CHECK` too, the outputs matched bit by bit. The identity of the input in arm A is confirmed before the training as well: the cold rows 1 and 2 (project A and project B) have outputs that are the same bit by bit.

**2. The defect of the record `predictions.json` and its removal.** The class of a line of the journal is declared with public fields, and the standard serialiser `System.Text.Json` by default writes only properties, therefore 40 empty objects got into the file. The training was not repeated: a late error of saving is not a ground for a new Train. The file is restored by a parsing of the table of the row-by-row journal from this same report, 40 rows; a recount by the restored file gives the same numbers as the run (examination: arm A 3 of 4, arm B 4 of 4; the control of the lessons: arm A 9 of 12, arm B 12 of 12). The limitation is recorded inside the file itself: the values of the outputs are given with four digits after the point, the full binary precision is lost together with the finished process of the run.

**3. What arm B answers to an unknown project** (these rows have no reference, this is an observation). At the current NULL_CHECK arm B answers `RETURN`, at the current SAVE `LOAD`. This matches what it answers for project A, and does not match project B. The reason is not established by this experiment: the row of the unknown project remained an untrained random one, and its contribution added up to the side of one of the two lawful answers. The mechanism has no refusal, therefore this must not be called a right behaviour on an unfamiliar area. Only this is measurable: that the row was not trained (compared bit by bit) and that the answer turned out to be one of the two lawful ones and not an arbitrary class.

**4. The cold answers.** Before the training both arms gave 0 right of 2. Arm A answered `LOAD` to both conflicting requests, the outputs are the same bit by bit: the project does not influence its input. Arm B answered `LOAD` too, but with different outputs by projects, because in it the coordinates of the project already influence the input. This is the level of chance and not a refusal.

The text of the report is made more precise; the data and the experiment did not change.

## The limit of the conclusion and the candidate of a change

**What this experiment does NOT prove.**

- This is **not a generalisation to an unseen input**. The examination files do not overlap, but the typed inputs are identical to the training ones: the same number of the predicate and the same number of the project. The right name of the result is a return of a learned law at a collision of the inputs of two projects.
- **The mechanism has no refusal.** An untrained network always answers something, it has no named refusal. Therefore zero right before the training is the level of chance and not a refusal, and a false acceptance of a foreign area is not measured by this experiment: a refusal is prescribed to neither arm. Only this is measurable: that the row of the unknown project was not trained, and that in arm A a request with an unknown project gives bit by bit the same answer as an ordinary request.
- Arm A computes the same as the original mechanism, but **the stream of random numbers at the creation of the weights** of the matrix 9x32 is different from that of the matrix 6x32 in the product (288 accesses to the generator against 192 before the beginning of the first layer). So the absolute numbers of arm A are not the numbers of the product; what is a measurement is the difference of arm B against arm A.
- The levels Unit/Flow are not measured in essence: the mechanism is not included in the product hierarchy. The domain D08 sets the subject matter of the training and not a level of the hierarchy.
- One starting point per arm; the noise of time and the influence of the warm-up were not controlled.

**The exact source method and the proposed candidate of a change** (the decision belongs to Luba; the main code does not change automatically).

- The source method: `ProbeNeuralNetwork.TrainStep(int currentToken, int nextToken)` in `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`; the place of the loss of the feature of the project is `E31ContinuousLoopV2.TrainOnPairs`, line `foreach (var (preds, _) in items)`: the label of the project, already counted by `DomainClassifier.AutoLabel`, is dropped by an underscore.
- The proposed diff: to replace the input "number of a token" with a vector of features with an explicitly fixed number of coordinates and an encoding (`vocabSize` hot coordinates of the predicate plus a fixed number of coordinates of the context, including a separate coordinate of an unknown context), to count the embedding by the weighted sum `emb[j] = сумма по k от x[k] * E[k,j]` (the sum over k of x[k] * E[k,j]) and to update the table as `dE[k,j] = x[k] * dEmb[j]`; in the consumer to pass the label of the project into `TrainStep` instead of dropping it. The signature of the source method changes with this, therefore the transfer requires an agreement with all the places that call it; this is a separate work and not a part of the experiment.

No new launches were made for the sake of writing this report. No commands of the version control system were performed: neither an addition, nor a commit, nor a push, nor a switch of the branch. The product code, the product tests, other experiments and their results were not changed.

