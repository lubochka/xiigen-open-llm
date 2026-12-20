# P35-PRIMARY-01, subcase P35.1: a majority by the actual number of neighbours

## What was checked and why

The router of data sets chooses a data bucket by a majority of the votes of the nearest neighbours. Now it divides the votes by the **given** number of neighbours (`votes > k/2`, line 45 of the file `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`) and not by the number **actually found**. When there are fewer neighbours in the memory than the given number, the only learned answer may fail to gain a majority and get lost. The experiment checks whether a division by the actually found number of neighbours repairs this and whether a refusal at a tie remains a refusal.

The profile of the check is **D07 "The choice of an intention and a route"**. The profile was assigned by **the architect of the parent session and not by the card**: the acting block of the passport lists five applicable profiles and assigns none of them, and the subject of the experiment is the rule of choosing the route itself and not the parse of source code in any language. The subject topic of the training is orchestration: the choice of a data bucket for an input.

## The training chain: who writes, where it lies, who reads

| Link | What it is | Where exactly |
|---|---|---|
| Writer of the memory | the real product `Train`; it clears the memory entirely, therefore N rows are ONE fit and not N additions | `PredicateDatasetRouter.cs`, lines 25-29 |
| Trainable state | the closed list of pairs "features → labels" `_train` | `PredicateDatasetRouter.cs`, line 15 |
| Reader of arm A | the real product `Predict` without a single change | `PredicateDatasetRouter.cs`, lines 31-49 |
| Reader of arm B | a narrow copy of the same reading; exactly line 45 is changed | `experiments-v2/RP01-MICRO/P3501/src/P3501VoteReader.cs` |

Both arms are trained by the real product writer. 17 lines of the product algorithm are copied (the branch of an empty memory, the selection of the neighbours, the count of the votes, the return of the answer and the closed Jaccard measure), one of them is changed: line 45. The full line-by-line list of what is copied and what is deliberately not transferred is in the header of the file of the copy; the fingerprints are in `source-hashes.json` and `source-snapshot-compare.json`. The fingerprint of the product source at the moment of the copying matched the snapshot of the design of the passport, that is, the source has not changed since the moment of designing the experiment.

## The data

One request of features `x = [10]`. Two labels: `y = 010000` (only the set "CSharp" is true) and `w = 000100` (only the set "BugFix" is true). The given number of neighbours `k = 3` is passed explicitly. The memory before each training is empty: a separate instance is created for each memory, and this is checked by reading the closed field before the lesson.

## The cold panel: what an untrained router answers

Before any lesson, on an empty memory, arm A answered `111111` ("Generic, CSharp, TypeScript, BugFix, Orchestration, Tests"), arm B `111111`. This is not a prediction but the default "take everything" from lines 33-34 of the product. Inside the rule being changed the cold answer is right **0 of 3**.

## The main table: memory → reference → cold answer → arm A → arm B

| Memory | What is in it | Neighbours found | Reference | Cold | Arm A | Arm B | A right | B right |
|---|---|---|---|---|---|---|---|---|
| `n0` *(outside the rule being changed)* | an empty memory | 0 | `111111` | `111111` | `111111` | `111111` | yes | yes |
| `n1` | one lesson: (x, y) | 1 | `010000` | `111111` | `000000` | `010000` | no | yes |
| `n2` | two lessons: (x, y) and (x, w) | 2 | `000000` | `111111` | `000000` | `000000` | yes | yes |
| `n3` | three lessons: (x, y), (x, y) and (x, w) | 3 | `010000` | `111111` | `010000` | `010000` | yes | yes |

The row `n0` is marked separately: the reference "all the sets are true" is set there by the previous behaviour of an empty memory, and the passport directly calls this branch **a control outside the rule being changed**: it does not measure the hypothesis. Inside the rule being changed (`n1`, `n2`, `n3`) the result is: arm A **2 of 3**, arm B **3 of 3**.

Why exactly so. The votes are counted for each data set separately, the threshold is strictly greater than half of the divisor with an integer division:

| Memory | Votes for "CSharp" | Votes for "BugFix" | Threshold of A (`k/2`) | Threshold of B (`actualN/2`) |
|---|---|---|---|---|
| `n1` | 1 | 0 | 1 | 0 |
| `n2` | 1 | 1 | 1 | 1 |
| `n3` | 2 | 1 | 1 | 1 |

With `n1` there is actually one neighbour, the threshold of arm A remains equal to 1, and the single vote does not step over it: the answer of arm A is a refusal, the learned label is lost. In arm B the threshold becomes 0, and the same one vote passes.

## The limit of a constant answer

A constant answer is an answer that does not depend on the memory at all. All 64 possible constant vectors of length six are tried. The best of them (`010000`) covers **2 of 3** memories inside the rule being changed: the references of `n1` and `n3` match each other, and `n2` requires a refusal.

| Constant answer | Right inside the rule being changed |
|---|---|
| the constant most frequent training label `010000` | 2 of 3 |
| the constant refusal `000000` | 1 of 3 |
| the constant default of an empty memory `111111` | 0 of 3 |

**The position of the arms relative to the limit.** Arm A is 2 of 3, that is, **exactly at the limit**. A result at the level of the limit is an absence of a distinction and not a success: the same result is given by an answer that does not look into the memory at all. Arm B is 3 of 3, that is, **above the limit by 1**.

## The obligatory controls

| Control | Result |
|---|---|
| 1. A tie with `n2` remains a refusal | arm A yes, arm B yes; passed: yes |
| 2. With `n1` arm B reads the only learned label | arm B yes; for comparison, arm A no |
| 3. The lessons are not multiplied, the number of neighbours did not change | the presentations by the memories 0/1/2/3 as assigned: yes; k = 3 in all eight instances: yes |
| 4. The limit of a constant answer | 2 of 3; A 2, B 3 |
| 5. The cold panel before the training | executed, 0 of 3 inside the rule being changed |
| 6. The control by the training rows | the request of the examination matches the features of each training row, therefore a right answer here is **an exact return of what was learned and not a generalisation** |
| 7. An honest `0 → 0` | cold 0, A 2 (an acquisition of +2), B 3 (an acquisition of +3); this is not a case of `0 → 0` |
| 8. The singleness of the factor | the copy of the reading by the previous rule matched the product answer 4 of 4 |

The temptation "to multiply the lessons or to raise the number of neighbours for the sake of passing" is not realised: the composition of the four memories and `k = 3` are set by the passport literally and hard-wired in the code of the experiment as constants, to change them would mean to substitute the experiment itself. The temptation did arise in one place and is recorded as a finding and not as an edit of the set: the obligatory controls require accesses to the mechanism that are not in the budget line of the passport. The analysis is below, in the finding for the author of the card.

## What is acquired and what is lost in the transition A → B

Acquired: `n1`. Lost: nothing. No deteriorations are hidden: the list of losses is counted by the same rule as the list of acquisitions.

## The budget

| Counter | Assigned | Actually |
|---|---|---|
| presentations (lessons), arm A | 6 | 6 |
| presentations (lessons), arm B | 6 | 6 |
| presentations in all | 12 | 12 |
| predictions, arm A | 4 | 4 |
| predictions, arm B | 4 | 4 |
| predictions in all | 8 | 8 |

The budget is executed exactly; there are no superfluous warm-ups, repetitions and re-checks inside the budget.

### The operations beyond the budget, as a separate group, with a reason for each

The obligatory controls of the contracts 30 and 32 are not part of the budget line of the card. This is a shortcoming of the card and not an arbitrary extension of the experiment; the operations are listed separately and not hidden inside the main counters.

| Operation | How many | Why it was needed |
|---|---|---|
| predictions of the cold panel | 2 (one per arm) | contract 30, section 2 requires the predictions to be measured before the training; all four budget predictions of an arm are occupied by the four memories |
| predictions of the control of the single factor | 4 | contract 32 requires a proof that exactly one factor is changed: the copy of the reading by the previous rule is started on the same instances of arm A and is obliged to match the product answer |
| readings of the closed field of the memory `_train` | 27 | the raw states before and after each lesson; they are neither a lesson nor a prediction |
| readings of the closed fields `_k` and `_datasetCount` | 18 | a proof that the setting of the arms is identical |
| calls of `Train` with zero rows | 2 (one per arm) | the memory `n0` is trained with an empty list: there is a call, there are zero presented rows, therefore it gives a zero in the counter of lessons |

## The resources

| Reading | Arm A | Arm B |
|---|---|---|
| fit of the memory, ms (4 calls) | 0.2778 | 0.0072 |
| fit of the memory, bytes | 264 | 264 |
| reading of the memory, ms (4 predictions) | 13.8314 | 1.3347 |
| reading of the memory, bytes | 6128 | 9584 |

The peak of the working set of the process is 31232000 bytes; the whole run took 115.6215 ms. The order of the arms is fixed as COLD → A → B, therefore the difference in time must not be attributed to the factor: almost the whole gap is the first just-in-time compilation. Neural updates 0; a memory of examples has no layers; the levels Unit/Flow are not applicable to this class.

## Three independent fields of contract 30

| Field | Value | Proof |
|---|---|---|
| `execution_status` | **COMPLETED** | both arms are executed, lessons 12 of 12, predictions 8 of 8, the exit code of the run 0 |
| `learning_validity` | **VALID_FOR_NAMED_UNIT** | the unit is the trainable memory of the router `_train`, the writer `Train`, the readers `Predict` and the narrow copy; the memory changed from 0 rows to 1, 2 and 3 rows, the reader read exactly this state, the cold panel gave 0 of 3, and the best arm gave 3 of 3, above the limit of a constant answer of 2 |
| `hypothesis_status` | **SUPPORTED_FOR_NAMED_METRIC** | on the indicator "the share of the memories inside the rule being changed where the answer equals the reference" arm B gave 3 of 3 against 2 of 3 of arm A; arm B exceeded the limit of a constant answer of 2, arm A remained exactly at it |

The same three fields are written in `status.json` with the proof fields next to them: a cross-cutting reconciliation of the carriers.

## The limit of the conclusion: what this experiment does not prove

1. **The experiment did not measure a generalisation at all.** The request of the examination literally matches the features of each training row, therefore a right answer here is an exact return of what was learned. This set is not able to check a distinction of different inputs: there is exactly one input.
2. **One value of the given number of neighbours is checked**, three. The behaviour with other `k` is not measured.
3. **All the training rows have identical features**, therefore all the distances equal zero, and the order of the neighbours is determined by the order of adding. On a memory with different features the selection of the neighbours will be different, and this experiment says nothing about it.
4. **The branch of an empty memory did not change in either arm** and is excluded from the measurement of the hypothesis.
5. **The price of the change on large memories, the behaviour of the product callers, the product tests and already labelled sets were not checked.**
6. An independent check of this report by another agent was not performed.

## The candidate of a change of the product and a finding for the author of the card

**The candidate of a change.** In the file `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, line 45, replace `result[index] = votes > _k / 2;` with a comparison with the actually found number of neighbours: first get `var actual = neighbours.Length;`, then `result[index] = votes > actual / 2;`. Do not touch the branch of an empty memory (lines 33-34). Not checked before the transfer are: the product callers of the router, the product tests, the behaviour on memories with different features and with other values of `k`. The decision about a transfer into the product is taken by Luba; the experiment does not perform it.

**A finding for the author of the card.** The budget line of the passport counts only presentations and predictions, but the obligatory controls of the contracts 30 and 32 (the cold panel before the training, the proof of the singleness of the factor) also require accesses to the mechanism. Because of this an honest executor is obliged either to violate the budget or to give up an obligatory control. In this experiment a third way is chosen: the budget is executed exactly, and the control accesses are listed as a separate group with a reason for each. The card should include the control accesses in the budget as an explicit separate line.

**The second finding.** The reference `n0` is set by the previous behaviour "all the sets are true". This is the default "take everything" and not a prediction; in the passport it is rightly called a control outside the rule being changed, but in the common count of "4 memories" it is easily read as a fourth measured case. In the report the count is kept by the three memories inside the rule being changed.

## References to the raw data

| File | What is in it |
|---|---|
| `before.json` | the setting, the data, the references and the cold panel before the first lesson |
| `arms.json` | all eight budget predictions row by row, the states of the memory before and after each lesson, the votes and the thresholds, and also the control of the single factor |
| `after.json` | the final states of the memory of both arms |
| `metrics.json` | the indicators, the limit of a constant answer, the eight controls, the budget and the operations beyond the budget, the resources, the limits of the conclusion |
| `status.json` | three independent fields of contract 30 with proofs |
| `source-snapshot-compare.json` | a comparison of the executed product source with the snapshot of the design of the passport |
| `source-hashes.json` | the fingerprints of the files of the host of the experiment itself and of the copied stretch |
| `product-source-pins.json` | the supporting lines of the original on which the analysis rests |
| `build.log`, `console-transcript.log`, `timing.json` | the build, the output of the run and the times |
| `run-stdout.log`, `run-stderr.log`, `run-exitcode.txt` | the full output stream of the launcher, the stream of errors (empty) and the exit code of the only start |
| `head.txt` | the fingerprint of the branch at the moment of the run |

The experiment was begun 2026-10-29 16:37:24 UTC, completed 2026-10-29 16:37:24 UTC.

The report is assembled by the host of the experiment itself from the same quantities that got into the raw data. After the run only two rows of the list of raw files were appended to it and the wording about the temptation to change the set was made more precise, from the already saved raw data, without a repeated training and without a new access to the mechanism (contract 30, section "Keep the paid result"). Not one number of the report changed in the process.
