# P36-PRIMARY-01: continued training with one lesson erases everything that was learned earlier

Subcase P36.1. The profile of the check is **D07 "The choice of an intention and a route"**; **the profile was assigned by the architect of the parent session and not by the card**: the passport lists five applicable profiles and assigns none of them, and the measured output here is the choice of a data bucket by the router and not the parse of source code in any language.

The date: 29 October 2026. The exit code is 0. The build 34.08 s, the run 4.25 s, 38.33 s in all with limits of 600 / 900 / 1800 s.

## What was checked and why

The router of data sets remembers lessons of the kind "such features → such a bucket". When it is trained further with a new lesson, the calling code may pass to it either **only the new lesson** or **the whole accumulated list entirely**. If the training replaces the memory and does not supplement it, the first way silently erases everything that was learned earlier, and no error arises from this: the router simply begins to answer with the single remaining label.

The experiment compares exactly these two ways of calling the training. **The mechanism of the training itself was not rewritten and not copied.** Both arms call one and the same product writer of the memory `Train` and one and the same product reader `Predict`; exactly one thing differs: the list of lessons passed into the second call of the training. A narrow copy of the product code was not brought into this experiment, and the directory `src/` was not created: the passport permits such a copy "when the contrast requires A/B differences", and here the contrast does not require it. This is a separate finding for the author of the card and not a reason to make a copy.

## A short answer

**Yes, it erases.** The arm to which only the new lesson was passed lost both earlier learned answers after the continued training and began to answer with one and the same label to all three requests: 1 right of 3, exactly the limit of a constant answer, that is, such an arm shows no distinction at all. The arm to which the full list was passed kept both old answers and acquired the new one: 3 right of 3.

The proof is not indirect but direct: **the raw snapshot of the memory** after the second training shows one row instead of three in arm A (`признаки [30] → метка 000001`, that is, features [30] → label 000001), and three rows in arm B. The cause in the product is seen line by line: `Train` (line 25) begins with `_train.Clear()` (line 27) and only then adds the passed rows (line 28).

## The executed mechanism and the assigned unit

| What | Value |
|---|---|
| Unit | the real product router `AgentAlgorithms.PredicateDatasetRouter` |
| File | `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, the fingerprint of the content `f9e1826ddc…` |
| Trainable state | the private list of pairs "features → labels" `_train` (line 15) |
| Writer of the memory | the product `Train` (line 25), the same in both arms |
| Reader | the product `Predict` (line 31), the same in both arms |
| Copied lines of the product | **0** |
| Given number of neighbours | 1, passed explicitly (the default of the constructor is 3); read from the private field of all three instances |
| Comparison with the snapshot of the design of the passport | 1 of 1 matched, 0 divergences (the snapshot `6e58d068db…`, the working HEAD `719d7ac6ef…`) |

## Where the position of each bucket in a label is taken from

From the **public product enumeration `PredicateDatasetRouter.DatasetNames`** (lines 12–13 of the same file), read by the program of the experiment during the run and not assigned by the executor. The order: `Generic, CSharp, TypeScript, BugFix, Orchestration, Tests`. Hence the positions: **CSharp = 1, BugFix = 3, Tests = 5**. Each label is a single true in the position of its bucket: CSharp = `010000`, BugFix = `000100`, Tests = `000001`.

## The lessons, the setup and the two arms

Three lessons of the passport: `([10], CSharp)`, `([20], BugFix)`, `([30], Tests)`. The memory before the training is empty, the features are ready `int[]`, there is no neural model.

The initial state of both arms is identical: a training on the **first two** lessons. Then exactly one differing step:

- **Arm A**: the second call of the training gets **only the new** lesson `([30], Tests)`: 1 row.
- **Arm B**: the second call of the training gets **the full list of three** lessons: 3 rows.

The states of the memory, taken by a raw reading of the private field:

| Arm | before the setup | after the setup | after the second training |
|---|---|---|---|
| A | 0 rows, fingerprint `e3b0c44298…` | 2 rows, `7bf62cc420…` | **1 row**, `59a501b53d…` |
| B | 0 rows, fingerprint `e3b0c44298…` | 2 rows, `7bf62cc420…` | **3 rows**, `6bd1bbf305…` |

The fingerprints after the setup match completely in the arms: before the intervention the arms cannot be distinguished.

## The panel of answers

The reference: `[10] → CSharp`, `[20] → BugFix`, `[30] → Tests`.

| Request | Reference | Cold | A before | B before | A after | B after |
|---|---|---|---|---|---|---|
| `[10]` | CSharp `010000` | `111111` ✗ | `010000` ✓ | `010000` ✓ | `000001` ✗ | `010000` ✓ |
| `[20]` | BugFix `000100` | `111111` ✗ | `000100` ✓ | `000100` ✓ | `000001` ✗ | `000100` ✓ |
| `[30]` | Tests `000001` | `111111` ✗ | `010000` ✗ | `010000` ✗ | `000001` ✓ | `000001` ✓ |
| **Right of 3** | | **0** | **2** | **2** | **1** | **3** |

The cold answer `111111` is the real branch of the empty memory of the product (lines 33–34): with an empty memory all six buckets are declared true. The product API admits a cold instance, therefore exactly its real answer is recorded and not an invented call.

## What is acquired and lost relative to the panel "before"

| Arm | acquired | lost | was | became |
|---|---|---|---|---|
| A: only the new lesson | **1** (`[30]`) | **2** (`[10]`, `[20]`) | 2 of 3 | **1 of 3** |
| B: the full list | **1** (`[30]`) | **0** | 2 of 3 | **3 of 3** |

The acquisition of both arms is identical: the new lesson is mastered in any case. The whole difference is in what is lost.

## The limit of a constant answer

**All 64 constant vectors of length six** are tried. Since the three references of the panel are different, any answer that does not look into the memory at all hits no more than one of them.

**The limit = 1 of 3.** The best constant vectors are `010000`, `000100`, `000001` (1 hit each). The named controls of contract 32: the constant most frequent training label (on a tie, by the order of `DatasetNames`, that is, CSharp) gives 1 of 3; the constant refusal `000000` 0 of 3; the constant answer of the branch of an empty memory `111111` 0 of 3.

- **Arm A: 1 of 3, exactly at the limit, no distinction is shown.** Moreover, its answer is **literally constant**: one and the same `000001` is obtained for all three requests. Different answers: 1.
- **Arm B: 3 of 3, above the limit by 2.** Different answers: 3.

## The obligatory controls

| Control | Result |
|---|---|
| The check of the retention right after the second training | **performed**: the panel of three requests is the very first action after the second call of the training in each arm; the old answers and the new one are checked in one and the same panel |
| The full list of lessons was not restored before the check | **was not restored**, and it **was not restored at all** in this attempt |
| The skill is confirmed before the intervention | **yes**: 2 of 3 in both arms (`[10]` and `[20]` were answered right). Contract 30, section 2: without this a comparison of the retention is not begun |
| The cold panel | 0 of 3 |
| The singleness of the factor | the "before" panels of the arms **matched completely**, the given number of neighbours and the size of the vector of labels are identical |
| `0 → 0` | **no**: cold 0 of 3, after the second training A 1 of 3, B 3 of 3 |
| The examination against the training rows | each request of the panel **literally matches** the features of one of the lessons: a right answer here is an exact return of what was learned and not a generalisation |

The snapshot of the memory after the second training is made **after** the retention panel and not before it: a reading of a private field is an observation and not an action, and the product reader does not change the memory, therefore the snapshot describes the same state in which the panel answered. Between the second training and the retention panel not a single other call to the router was performed.

## The budget

| Counter | Assigned | Actually |
|---|---|---|
| Presentations (training rows passed into `Train`) | 8 | **8** |
| Predictions (calls of `Predict`) | 15 | **15** |

The breakdown of the presentations: the setup of arm A 2, the setup of arm B 2, the second call of A 1, the second call of B 3. Calls of the training in all 4.
The breakdown of the predictions: 3 cold + 3 "before" and 3 "after" in arm A + 3 "before" and 3 "after" in arm B.

**Operations beyond the budget: 0.** The calls that are neither a lesson nor a prediction are listed as a separate group and not hidden inside the main counters:

| Operation | How many | Why |
|---|---|---|
| readings of the private field of the memory `_train` | 7 | the raw states before and after each training: a requirement of contract 30, section 2; the state does not change from this reading |
| readings of the private fields `_k` and `_datasetCount` | 6 | a proof of an identical configuration of both arms: contract 32, "One factor and causality" |
| a reading of the public enumeration `DatasetNames` | 1 | the position of each bucket in a label is taken from the product and not assigned by the experiment |
| calls to the mechanism for the sake of the limit of a constant answer | **0** | the limit is computed by an enumeration from the already saved answers and labelling; contract 32 explicitly permits such controls without new calls |

## The resources

| Reading | Arm A | Arm B |
|---|---|---|
| The initial setup | 1.6342 ms / 88 bytes | 0.0144 ms / 88 bytes |
| The second training | 0.0410 ms / 0 bytes | 0.0095 ms / 0 bytes |

In all the process took 242.31 ms, the peak of the working set is 35 405 824 bytes, neural updates 0, a memory of examples has no layers. **The order of the arms is pinned as COLD → A → B, therefore the difference in time must not be attributed to the factor**: almost the whole gap at the initial setup is the first just-in-time compilation. Zero bytes at the second training in both arms is explained by the fact that the list already has the needed capacity after the setup; a conclusion about the cost of passing the full list with a large memory must not be drawn from here.

## The limit of the conclusion: what this experiment does not prove

1. **It did not measure a generalisation at all.** Each of the three requests is literally equal to the features of one of the lessons, therefore a right answer is an exact return of what was learned. There is no independent examination on new features in the experiment.
2. The answer to `[30]` in the "before" panel is obtained at a **tie**: the features `[30]` do not overlap either with `[10]` or with `[20]`, the distance to both rows equals 1.0, and the product took the first saved row, because the sorting is stable. So "a wrong answer to `[30]` before the training" is a consequence of the order of storage and not a separately measured property.
3. Exactly one value of the given number of neighbours (1) and exactly three requests are checked.
4. All three lessons pairwise do not overlap in features; a memory with overlapping features was not checked.
5. The real callers of the router, the product data sets and the product tests were not touched and not checked.
6. More than two successive rounds of continued training were not checked; the cost of passing the full list with a large accumulated memory was not measured.

## Three independent fields of contract 30

- **`execution_status`: COMPLETED.** Both arms are executed, presentations 8 of 8, predictions 15 of 15, calls of the training 4, exit code 0, the build has 0 errors (10 warnings belong to the product project 12, built along the way, and have nothing to do with the host of the experiment).
- **`learning_validity`: VALID_FOR_NAMED_UNIT.** The unit is the trainable memory of the router `_train`; the writer `Train`, the reader `Predict`, both are product ones and without changes. The memory really changed: 0 → 2 rows at the setup in each arm, then 2 → 1 in arm A and 2 → 3 in arm B, the fingerprints are different. The skill is confirmed before the intervention (2 of 3 in both arms), the cold panel is 0 of 3, the best arm 3 of 3, above the limit of a constant answer of 1.
- **`hypothesis_status`: SUPPORTED_FOR_NAMED_METRIC** on the indicator "the share of requests of the panel where the answer equals the reference, after the second training": A gave 1 of 3, B 3 of 3; lost A 2, B 0; acquired 1 each.

A transfer into the product is a decision of the owner of the project; the experiment does not perform it.

## The exact source and the candidate change

The original: `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, the method `Train` (line 25).

```csharp
public void Train(IReadOnlyList<(int[] Predicates, bool[] Datasets)> examples)
{
    _train.Clear();          // line 27: the memory is erased entirely
    _train.AddRange(examples);
}
```

The defect is not that `Train` replaces the memory: a replacement is the lawful behaviour "train from zero on this corpus". The defect is that **the router has no second way of training**, and the calling code cannot express "add a lesson without touching the rest". Any caller that passes only a delta silently gets a full loss of the memory without an error and without a sign.

The candidate change is to **add** next to `Train` a method of supplementing, without changing the behaviour of the existing one:

```csharp
// Supplements the memory without erasing what is already learned.
public void TrainIncremental(IReadOnlyList<(int[] Predicates, bool[] Datasets)> examples)
{
    _train.AddRange(examples);
}
```

Do not touch the branch of an empty memory (lines 33–34) and the threshold of the voting (line 45): they have nothing to do with this experiment. Such a candidate is backward compatible, because it does not change a single existing call.

Not checked before the transfer are: all the callers of the router, the product tests, the behaviour with duplicate features in the memory being supplemented (whether a replacement of the row with the same features is needed instead of adding a second one), the growth of the memory with a long chain of continued trainings and the interaction with a given number of neighbours greater than 1.

## A defect of the setup: for the author of the card

The passport P36 permits "a narrow copy of the native method being changed in H, when the contrast requires A/B differences". For this subcase a copy is **not required and would be harmful**: both arms are obliged to execute one and the same product `Train`, otherwise the experiment will stop measuring the behaviour of the product. The wording should be clarified with an explicit reservation "if the contrast lies in the data of the call and not in the code of the method, a copy is forbidden": otherwise the executor may make a copy "just in case" and substitute the subject of the measurement.

The second, a smaller one: the budget line of the passport counts only presentations and predictions, and the obligatory controls of the contracts 30 and 32 may also require calls to the mechanism. Here zero calls beyond the budget were enough, but in the general case the card needs a separate budget line for the controls.

## The binding of the launch and waiting tools

Contract 31, `tool_wait_binding`: the provider is the PowerShell shell of the current session, a documented synchronous launch with a waiting limit of 600 000 ms; it was chosen before the command was issued, because its limit covers the assigned limits of the experiment with a margin (the build ≤ 600 s, the run ≤ 900 s, in all ≤ 1800 s). The command was issued exactly once: `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3601/Run-Experiment.ps1`. The call returned the terminal exit itself, therefore a separate resumption was not needed; no background observers, polling loops or a second start were created. The exclusive claim `execution.claim` was created before the first call to the mechanism.

## The raw data

| File | What is inside |
|---|---|
| [before.json](before.json) | the configuration, the positions of the labels from the product, the cold panel, both "before" panels, the confirmation of the skill before the intervention |
| [arms.json](arms.json) | both arms entirely: all 15 predictions row by row with the distances and the chosen neighbour, all 4 calls of the training, all 7 snapshots of the memory, the record about the check of the retention |
| [after.json](after.json) | the panels after the second training, what is acquired and lost, the position of the arms relative to the limit of a constant answer |
| [metrics.json](metrics.json) | the summary panel, the controls, the budget, the group beyond the budget, the resources, the limit of the conclusion |
| [status.json](status.json) | three independent fields of the contract, the budget, the time of the beginning and the end |
| [product-source-pins.json](product-source-pins.json) | 12 reference lines of the product source with an explanation of each |
| [source-snapshot-compare.json](source-snapshot-compare.json) | a comparison of the executed product file with the snapshot of the design of the passport |
| [source-hashes.json](source-hashes.json) | the fingerprints of the files of the host of the experiment; copied lines of the product 0 |
| [build.log](build.log), [timing.json](timing.json), [run-stdout.log](run-stdout.log), [run-stderr.log](run-stderr.log), [run-exitcode.txt](run-exitcode.txt), [host-console.log](host-console.log), [console-transcript.log](console-transcript.log) | the build, the time, the output stream, the stream of errors and the exit code of the run |

An independent check of this report was not performed.
