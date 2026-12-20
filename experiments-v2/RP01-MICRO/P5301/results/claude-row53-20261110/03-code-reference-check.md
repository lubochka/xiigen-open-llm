# Question 7. The references to the code: the report against the snapshot of the experiment and against the live code

The snapshot of the experiment: `2afbfd7d43c0c5048c0e1454ff26593cb7bdfd4f` (30 October 2026, 09:17:18 +02:00). The live code: the tip `3b9b6eb3ec37b016a94f0ce3e78de8d94fbfee50` (10 November 2026).

## The code snapshot is named and checked

The wrapper `Run-Experiment.ps1` lines 52–62 pins the tip of the first reading `cbf3b1d834cbf28baa2bb13baeb1bddc17e21019` and the sha256 of six product files; lines 185–203 stop the launch at a mismatch. The file `head-attempt-01.txt` records the tip at the run `2afbfd7d…`.

Evidence: for each of the six files `git show 2afbfd7d…:<file> | sha256sum` equals the pinned fingerprint, and `git show cbf3b1d8…:<file> | sha256sum` equals it too (the files did not change between the two tips):

| File | Snapshot `2afbfd7d` = pin | Live code = pin |
|---|---|---|
| `27.TranslationDomain/TranslationMachine.cs` | yes | **no** (changed) |
| `27.TranslationDomain/TranslationTrainedUnits.cs` | yes | **no** |
| `27.TranslationDomain/TranslationUnitContracts.cs` | yes | **no** |
| `27.TranslationDomain/TranslationSemanticTokenizer.cs` | yes | **no** |
| `27.TranslationDomain/TranslationRoutingFlow.cs` | yes | yes (did not change) |
| `27.TranslationDomain/TranslationCheckpointContracts.cs` | yes | **no** |

The evidence of the scale of the changes after the experiment: `git diff --stat 2afbfd7d HEAD -- 27.TranslationDomain/` -> 21 files, +4501/−300 lines; `TranslationMachine.cs` +1589 lines (the snapshot: `TrainStructuredBatchAsync` on line 89; the live code: on line 415; the file is 2189 lines).

A remark: `report.md` itself never once prints either the tip or the fingerprints; it refers to the directory of the logs (line 9). The snapshot is named indirectly but is checkable.

## The check of every reference

| No. | Reference in the report | On the snapshot `2afbfd7d` | In the live code | The reason of the difference |
|---:|---|---|---|---|
| 1 | `TranslationMachine.cs`, the method `TrainStructuredBatchAsync` (report 15, 17, 142) | it is there, lines 89–146 | it is there, lines 415–~700 (the body is rewritten) | the code changed after the experiment |
| 2 | the quotation of the loop (report 19–28): `foreach … Where(!HeldOut)`, `if (!_unitTrainers.TryGetValue(…)) continue;`, `trainer.TrainOnExample(example);`, `trainedUnits.Add(…)` | **matches word for word** lines 107–113 of the snapshot | does not match: the loop on lines 545–575 goes over `stagedTrainers` (a copy), the call is wrapped into `try/catch` -> the refusal `BATCH_ROW_TRAINING_FAILED` (lines 549–563) | the code changed after the experiment (commits `4d758bef9bac` 31.10, `a28bc355146` 02.11 and later) |
| 3 | "There is no check of the whole batch before the writing begins here, no catching of an error, no rollback" (report 30) | true: on the snapshot there is neither `JsonDocument.Parse`, nor `try`, nor the code `BATCH_ROW_UNREADABLE` (grep on `git show`: 0 matches) | not true for the live code: there is a readability pass `ValidateStructuredBatchRowsReadable` (lines 770–805, the call 457–462, the code `BATCH_ROW_UNREADABLE` on 792/800), a catch (549–563), a closed copy `StageRuntimeCopy` (495–512), a candidate of the version (609–618), a conditional publication by one replacement of a reference (`Interlocked.CompareExchange`, line 232) | the code changed after the experiment |
| 4 | `TranslationTrainedUnits.cs`, `ExecutorUnit.TrainOnExample` (report 15) | the class on line 232, the method 404; the parsing of `ChosenOutputJson` is `JsonSerializer.Deserialize<ExecutorOutput>` on 410 (the source of `JsonException` for `{`) | the class 338, the method 591, the parsing on 598 | the method exists in both; the file was changed after the experiment in other places |
| 5 | `GetOrchestratorAsync` is the ordinary consumer (report 15) | it is there | it is there, line 1887 | matches |
| 6 | `ExportCheckpoint` / `ImportCheckpoint` are the bricks of the transaction B (report 32) | they are there (used by `Program.cs` 740–779) | they are there, lines 1245 and 1305 | matches |
| 7 | `TranslationUnitIds.ExecutorFor`, `TranslationRoutingFlow.FlowId`/`ScenarioId` (used by the test bench, `Program.cs` 423–424, 842–843, 796) | they are there | `TranslationUnitContracts.cs:122`; `TranslationRoutingFlow.cs:26, :29` = `translation-routing-flow` | matches (`TranslationRoutingFlow.cs` is the former one byte for byte) |
| 8 | the refusal code `BATCH_ROW_UNREADABLE` proposed by the report as "a code like …" (report 144) | did not exist | exists: lines 792 and 800 | the transfer took the name from the report |
| 9 | "four dictionaries of the executor … and the shared associative memory" (report 15) | agrees with the fields of the snapshot of the state in `Program.cs` 881–885 (`WordMap`, `SurfaceWordMap`, `PhraseMap`, `ExactSourceMap`, `KnnStore`) | the same fields in `ExportCheckpoint` (1290–1295) | matches; I did not compare the internals of `ExecutorUnit` line by line |

## The three reasons of the differences, kept apart

- **The code changed after the experiment**: references 1, 2, 3, 4. This is the main and the only reason at work. Evidence: the pins match the snapshot; the live files differ; the list of commits on `TranslationMachine.cs` after `2afbfd7d`: `d3df5e25723`, `a28bc355146`, `1aaa3bcde57`, `5bb764277d9`, `945fe367c66`, `9c2167fffe6`, `3b4d2b831c7`, `0e7da16802c`, `985b6d3bb20`, `d08eda3d8c1`, `f84eedf2843`, `85aa3c847b6`, `0213a843012`, `a1b3fa16ab9`, `967c0e7afed` plus `4d758bef9bac`.
- **The report did not name the code snapshot**: applicable only partially: `report.md` does not print the tip/fingerprints, but the wrapper and the launch log name them exactly, and they are checked. A defect of low weight: the reader of the report has to open the directory of the logs.
- **The reference was wrong originally**: not one was found. The quotation of the loop matches the snapshot word for word; the names of the methods and files are right.

## What this changes for the acceptance

The report described the code of the snapshot correctly. All the statements of the report about the product ("there is no check, no catching, no rollback") are **outdated** today, because the named holes are closed in the product (in detail in the file `06-transfer-candidate.md`). This is not a defect of the report: it is dated and tied to the snapshot. This is a defect of the index row, which does not speak of the transfer.

Limitation: I read the live code but neither built nor launched it; I did not run the tests of the transfer.
