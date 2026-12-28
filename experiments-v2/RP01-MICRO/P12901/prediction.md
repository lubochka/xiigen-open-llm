# The prediction before the run: the experiment "the atomicity of the admission of the held-out set"

The requirement: `HELDOUT-ADMISSION-ATOMICITY-01`, queue row 129.
The node: `experiments-v2/RP01-MICRO/P12901`.
Recorded BEFORE the build and BEFORE the first run. The basis is the lines of the live
code that were read at the tip of the branch `codex/dpo-implementation` = `f8784df037b59cf878889eef4d0956f5d0c985e7`.

## The addresses of the live code that were read and on which the prediction stands

| Address | What is written there |
|---|---|
| `27.TranslationDomain/TranslationMachine.cs:415` | The published version is read EXACTLY ONCE per batch: `var current = CurrentVersion();` |
| `TranslationMachine.cs:428` | The readability barrier `ValidateStructuredBatchRowsReadable(current, batch)` is called before the first write into the memory |
| `TranslationMachine.cs:713-718` | Inside the barrier: `foreach (var example in batch.Examples)` and right after it `if (example.HeldOut) continue;`, so **a held-out row does not go through the barrier at all** |
| `TranslationMachine.cs:724-725` | The barrier also skips a row with an unknown recipient of the training |
| `TranslationMachine.cs:467` | `StageRuntimeCopy(current, current.Runtime)` is a private copy of the state |
| `TranslationMachine.cs:688-701` | The copy is built as an export of the snapshot → a fresh runtime → a check of the structure → `ApplyCheckpointToRuntime` |
| `TranslationMachine.cs:487` | The training loop goes over `batch.Examples.Where(example => !example.HeldOut)` and over the trainers of **the copy** |
| `TranslationMachine.cs:492-508` | `trainer.TrainOnExample(example)` is wrapped in `try/catch`; a failure of a row becomes the refusal `BATCH_ROW_TRAINING_FAILED` |
| `TranslationMachine.cs:521-526` | The measurement of the held-out ones: `MeasureHeldOutAccuracy(stagedTrainers, heldOut)` is **outside any `try/catch`** |
| `TranslationMachine.cs:610` | `TryPublishVersion(current, candidateVersion)` stands **after** the measurement |
| `TranslationMachine.cs:954-975` | `DescribeUnreadableJson` returns the message of the parser on an unfit text and `null` on a right one |
| `TranslationMachine.cs:1791-1802` | `MeasureHeldOutAccuracy` groups the held-out ones by the recipient and calls `trainer.MeasureAccuracy` |
| `27.TranslationDomain/TranslationTrainedUnits.cs:460` | `TrainOnExample` exits at once: `if (example.HeldOut) return;` |
| `TranslationTrainedUnits.cs:469-485` | One lesson writes 1 record of the exact memory and makes 3 calls of `AddPair`: the canonical key, the prefix one, the structural one |
| `TranslationTrainedUnits.cs:525` | `relevant = heldOut.Where(e => e.HeldOut && e.UnitId == UnitId)` |
| `TranslationTrainedUnits.cs:533-534` | `MeasureAccuracy` parses `ex.InputJson` and `ex.ChosenOutputJson` **without catching exceptions** |

## The predictions

1. **Arm A will not return a refusal as a value.** The unfit held-out row will slip past
   the barrier (address 713-718) and will fail in the measurement, which is not wrapped in a catch
   (521-526 + 533-534). Therefore `TrainStructuredBatchAsync` **will throw an exception**
   and will not return `OperationResult.Fail`. The method is not marked `async` and returns
   `Task.FromResult`, therefore the exception will come synchronously at the call itself.
2. **The kind of the exception** is `System.Text.Json.JsonException`, the source is the parsing of
   `ChosenOutputJson` of the row `hoa-eval`, which is equal to exactly `{`.
3. **The live state of A after the refusal will remain S0.** The execution does not get to `TryPublishVersion` (610)
   before the exception. Unlawfully published lessons in A: **0**.
4. **A will pay for the lesson all the same.** `hoa-new` will be trained in the private copy
   (487-498): the lessons actually processed in the failed batch are 1, in the discarded
   copy there are 1 record of the exact memory and 3 calls of `AddPair`.
5. **A will also pay for the preparation of the copy** (467, 688-701): a full export of the snapshot,
   a fresh runtime and the loading of the three records of S0 back, which is 3 more physical
   `AddPair` in the copy, not training ones.
6. **Arm B will refuse before the native call.** The barrier of the wrapper will read the held-out
   row and return `HELDOUT_ROW_UNREADABLE` with the identity `hoa-eval`. Native
   calls of the batch 0, preparations of the copy 0, calls of `TrainOnExample` 0.
7. **The live state of B after the refusal will remain S0** by construction: the native path
   was not called.
8. **The difference in integrity of A against B will be ZERO.** Both publish 0 lessons, both
   keep the answer `keep → сохрани` (the Russian for "keep"). The literal hypothesis of the card about a loss of
   atomicity in the live product **will not be confirmed**: the product is already protected by a private
   copy and by a publication after the measurement.
9. **There will be no identity `hoa-new` after the refusal either in A or in B.** In A the working list
   `stagedIdentities` (485, 514) goes away together with the unpublished candidate.
10. **The version and the history after the refusal are equal to S0** in both.
11. **`HasStructuredTraining` in both is already `true`** from the common base batch and does not
    change; it is not fit as a proof of the absence of a partial mutation.
12. **After the corrected batch both will have 6 neighbour records**: the base 3 + the new
    lesson 3 (address 469-485).
13. **After the corrected batch the panel of both will give 2 of 2**: `open file → открой файл` (the Russian for "open the file")
    will become answerable through the exact memory and the neighbour memory.
14. **`hoa-eval` will not once become a trained identity**: `TrainOnExample` exits
    on a held-out row at once (460), and the barrier does not read it (713-718).
15. **The measurable benefit of B is saved work and not integrity**: one
    native call not made, one preparation of the copy not made, one
    `TrainOnExample` not made. The admission time of B must include the new parsing,
    therefore the old field of the batch expense is not fit for B.
16. **The threshold of degeneration will be passed**: at the cold point `keep` is not answered yet, after the
    base batch `keep` is right, while `open file` is not yet. Otherwise it is `INVALID_START`.

## What the prediction does not promise

The actual numbers of the physical `AddPair` inside the product are not measured: the product
is not edited, there is no counter there. These numbers are derived from the source and are called
derived and not measured. Full atomicity at late write errors,
cancellations or a typed invalidity is not checked by this experiment.
