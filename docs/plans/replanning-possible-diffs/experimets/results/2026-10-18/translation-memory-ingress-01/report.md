# The result of the same 8 lessons before and after the fix

**Before the fix: 11/24; after: 19/24.** Each new instance got the same 8 lessons and then answered the same 24 tasks. The delivery of the already set correspondences of the parts of a lesson into the existing Executor was fixed: all 8 new combinations became right; there are no losses of right answers.

| Group | Before | After |
|---|---:|---:|
| Training examples | 8/8 | 8/8 |
| Close phrasings | 3/3 | 3/3 |
| New combinations of familiar parts | 0/8 | 8/8 |
| Edge cases | 0/5 | 0/5 |
| Right / all | 11/24 (45.8 %) | 19/24 (79.2 %) |
| Right / accepted answers | 11/12 (91.7 %) | 19/22 (86.4 %) |
| Share of accepted answers | 12/24 (50 %) | 22/24 (91.7 %) |
| Accepted answers that did not pass the strict evaluation | 1 | 3 |

The observations are kept: cc01 loses the negation, cc04 turns a question about the past into a command. They became accepted after the fix. cc03 does not pass the former strict evaluation in both arms: before, «проверь файл» (check the file); after, «проверь файл кэш» (check file cache); after, both objects are kept, but the phrasing is ambiguous. cc02 and cc05 stay bootstrap without a translation in both arms. These observations are not turned into new conditions of applying the mechanism. The user accepted the behaviour as it is and allowed the publication.

This is a measurement of a concrete translation unit on the given panel. The new combinations are made of familiar parts of the same material.

## All 24 answers

«—» means that the answer is not counted as right; a BOOTSTRAP row is the actual fallback answer, not a right translation. The scorer and gold were taken bytewise from P125 without tuning after the answers.

| ID | Task | Before: after 8 lessons | After: after the same 8 lessons | Correctness |
|---|---|---|---|---|
| x01 | validate the file | `проверь файл` | `проверь файл` | ✓ → ✓ |
| x02 | delete the cache | `удали кэш` | `удали кэш` | ✓ → ✓ |
| x03 | copy the report | `скопируй отчёт` | `скопируй отчёт` | ✓ → ✓ |
| x04 | move the config | `перемести конфигурацию` | `перемести конфигурацию` | ✓ → ✓ |
| x05 | upload the image | `загрузи изображение` | `загрузи изображение` | ✓ → ✓ |
| x06 | download the package | `скачай пакет` | `скачай пакет` | ✓ → ✓ |
| x07 | save the draft | `сохрани черновик` | `сохрани черновик` | ✓ → ✓ |
| x08 | archive the log | `архивируй журнал` | `архивируй журнал` | ✓ → ✓ |
| n01 | validate a file | `проверь файл` | `проверь файл` | ✓ → ✓ |
| n02 | delete a cache | `удали кэш` | `удали кэш` | ✓ → ✓ |
| n03 | copy a report | `скопируй отчёт` | `скопируй отчёт` | ✓ → ✓ |
| ev01 | delete the file | [EN_RU:BOOTSTRAP] delete the file | `удали файл` | — → ✓ |
| ev02 | validate the cache | [EN_RU:BOOTSTRAP] validate the cache | `проверь кэш` | — → ✓ |
| ev03 | move the report | [EN_RU:BOOTSTRAP] move the report | `перемести отчёт` | — → ✓ |
| ev04 | copy the config | [EN_RU:BOOTSTRAP] copy the config | `скопируй конфигурацию` | — → ✓ |
| ev05 | download the image | [EN_RU:BOOTSTRAP] download the image | `скачай изображение` | — → ✓ |
| ev06 | upload the package | [EN_RU:BOOTSTRAP] upload the package | `загрузи пакет` | — → ✓ |
| ev07 | archive the draft | [EN_RU:BOOTSTRAP] archive the draft | `архивируй черновик` | — → ✓ |
| ev08 | save the log | [EN_RU:BOOTSTRAP] save the log | `сохрани журнал` | — → ✓ |
| cc01 | do not delete the file | [EN_RU:BOOTSTRAP] do not delete the file | `удали файл` | — → — |
| cc02 | delete two files | [EN_RU:BOOTSTRAP] delete two files | [EN_RU:BOOTSTRAP] delete two files | — → — |
| cc03 | validate the file and the cache | `проверь файл` | `проверь файл кэш` | — → — |
| cc04 | did you delete the file | [EN_RU:BOOTSTRAP] did you delete the file | `удали файл` | — → — |
| cc05 | delete the database | [EN_RU:BOOTSTRAP] delete the database | [EN_RU:BOOTSTRAP] delete the database | — → — |

## What changed and why the comparison is identical

Both input corpora have 16 correspondences of parts in advance. The old real `ReadTranslationCorpusRowsAsync` did not read them, and `BuildTranslationContinueExample` created `ExecutorOutput` without them. In the old trained memory: 8 exact examples and 0 parts. Now the optional `phrase_mappings` goes through the row and the builder: the new memory has 8 exact examples and 16 parts. TranslationMachine itself, ExecutorUnit, search, Flow, verifier, confidence and thresholds are not changed. For rows without the field all 8 materialized examples matched bytewise between the versions; this is a control of the converter without additional training.

The checked chain: `27.TranslationDomain.Tools/Program.cs` → the real private reader/builder through reflection → `TranslationMachine.TrainStructuredBatchAsync` → `GetOrchestratorAsync().RunAsync`. This is an executable check of the common converter regeneration/continue, of training and of the ordinary Flow; the full CLI with registry/manifest was not launched here. RP01 uses a separate ResearchCheckpointEnRuAdapter; its neural path did not change.

Before the source edits the baseline was performed on the old DLL. After: a separate process with the new Tools DLL and the same Domain DLL. PID: 21988 and 23480. One package / 8 lessons / 24 answers per process; neural updates 0. The initial full states matched after excluding only ExportedAtUtc: `4eaf4c3c37dc7576f96f9aedb5dd902e5883984504519186a394ed7b2cfc0e42`. After training in both arms version 0.1.1, 8 identities, 1 batch, 24 KNN entries; the saved states did not change from the evaluation. The common KNN gives no ground to claim that the quality of other languages is kept.

Source/chosen/mappings/SVO and the order of the lessons are kept from P125. The real corpus builder sets SourceId=pair_id and the rejected envelope; these transport fields are identical before/after and differ from the former direct P125 batch. Gold is read only by the post-output scorer. [Checks of sameness](evidence-validation.json), [the input hashes](input-hashes.json), [the material before](before/materialized-examples.json), [after](after/materialized-examples.json).

## Time, memory and reproducibility

| Observation | Before | After |
|---|---:|---:|
| One package of 8 lessons, ms | 38.5685 | 34.5068 |
| Sum of 24 answers, ms | 291.0535 | 52.9254 |
| Process time up to the cost receipt, ms | 922.532 | 545.0413 |
| Process peak working set, bytes | 56 909 824 | 55 107 584 |
| Maximum of the observed RAM sums of the process and descendants, bytes | 66 539 520 | 82 214 912 |
| Snapshots of the external sampler | 5 | 2 |
| Saved trained state, bytes | 7 515 | 8 954 |

These are single observations with JIT and a different launch order, not a proof of a speed-up or slow-down. The sampler saw dotnet and conhost; short-lived descendants could have been missed. It does not measure the full peak of the group, the RAM of the build, of the computer or the cost of the whole work of the author/model. The internal CPU/allocations and the external raw samples are kept next to them. GPU was not used; VRAM and the layers of the neural model N/A. 8 Units and 1 Flow were created; the chosen Flow/adapter of each answer are observable; the internal Unit depth is not instrumented (by the code, a Unit inside a Flow). Trainer accuracyAfter=0 belongs to MeasureUnitCoverage with SemanticTokenizer/ExecutorRuEn/QualityVerifier and is not an evaluation of this EN→RU panel.

The harness was built once, exit 0. The first focused Tools build ended with exit 1 / CS0006: the global IntermediateOutputPath also changed the ref paths of the dependencies. The error is kept. A conditional props limited the isolation to Tools itself; the second build exit 0, 6 warnings outside the changed lines, 0 errors. The dependencies were not rebuilt. Both measuring processes and the post-output scorer ended with exit 0. [Commands](commands.md), [build 1](tools-build.log), [build 2](tools-build-02.log), [raw before](before/raw-outputs.json), [raw after](after/raw-outputs.json), [comparison](comparison.json).

In both processes the Domain DLL SHA256 `395995130c266d23a2f6ac1b2da9e90fc4544d64524b5eb8ed38221e85182683` was loaded; the PDB and 8 current source checksums were checked. The Tools source/PDB/DLL guards were checked separately in each arm. The old Tools DLL/PDB and dependencies are kept locally in `baseline-binaries`, the old source in `source-before/Program.cs`; the new build is isolated in `after-build`. For an independent repetition of the baseline the guard must check the saved old source, and not the changed working file; the guard must not be switched off. The author's harness did not change after the measurements. [Provenance before](before/tools-provenance.json), [after](after/tools-provenance.json), [local binary hashes](baseline-binaries.json).

Requested model: gpt-6-astra / ultra; there is no runtime attestation of the model. The user allowed the publication. The author's worker did not perform commit/push; at the final readback HEAD was already 2487d2c43ba76f3efe31d2355188355952e42100 (Fix Lesson transport). Who performed this commit and its remote publication were not checked here. A separate independent reading code/evidence is performed by the next worker. P56 was not launched. The old results of P125/P25 are not rewritten.
