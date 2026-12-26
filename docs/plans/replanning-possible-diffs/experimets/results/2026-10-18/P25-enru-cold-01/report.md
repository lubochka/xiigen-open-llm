# P25.2 / D04: the EN→RU memory was restored in a new process

**One native cold load restored the former state and all 24 observed answers without new lessons.** The canonical state matched P125; output/route/confidence/verdict matched 24/24. The strict accuracy stayed 19/24. This is a positive result for the restoration of a previously acquired capability; there is no new training or improvement of the meaning.

The author's status `RESTORED_IDENTICAL_OBSERVED_ABILITY`; the independent P25 review is ahead. Requested `gpt-6-astra/ultra`, executor `/root/p86_native_mask_experiment`; there is no runtime attestation. The user's direct permission and the limits: [preregistration](preregistration.md). Read: the whole card P25, the corresponding importer/cache/consumer contracts; skills/metrics/strategy were used from the already loaded context; a broad reindexing was not performed.

## What was compared

A is the **saved P125 B_after observations**, not a live old process. B is a new OS process PID4136, start `2026-10-18T15:24:39.9498726Z` (P125 was PID14620), native `TranslationMachine.LoadCheckpointAsync` from an isolated bytewise copy [B_trained.json](../P125-enru-memory-01/states/B_trained.json). Source8930bytes, SHA256 `125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c`. [Input provenance](input-provenance.json), [environment](environment.json).

HEAD `7be28a0d24937e3100af8ffa7701518e1022745c`; the same TranslationDomain DLL `395995130c266d23a2f6ac1b2da9e90fc4544d64524b5eb8ed38221e85182683`. The guard confirmed the loaded DLL, the DLL/PDB identity and 8 current source checksums, including the import paths. [Native provenance](native-provenance.json). The loaded dependencies matching by name have the former P125 hashes; this is not a PDB audit of all dependencies.

**New calls:** load1, ordinary Flow24, training0, lessons0, neural updates0. The memory was not trained anew. The harness does not read TRAIN/gold/retained answers. The post-output comparator uses the former gold and the unchanged block of normalization/assess from the P125 scorer. [Freeze](frozen-before-run.json), [harness](harness/Program.cs), [comparator](compare.cjs), [raw24](raw-outputs.json).

## The kept subject result

| Panel | Right retained → cold | Accepted cold |
|---|---:|---:|
| Exact TRAIN recall | 8/8 → 8/8 | 8/8 |
| Article-change near | 3/3 → 3/3 | 3/3 |
| Compositions of familiar action/object | 8/8 → 8/8 | 8/8 |
| Edges | 0/5 → 0/5 | 3/5 |
| All | **19/24 → 19/24 (79.17%)** | **22/24 (91.67%)** |

Correct/answered=19/22=86.36%, gains/losses=[]; all 19 former right and all 24 former output/route decisions are kept. cc01 `do not delete the file`→`удали файл` (delete the file) and cc04 `did you delete the file`→`удали файл` are the former explicit meaning errors. cc03→`проверь файл кэш` (check file cache) stays a strict failure and an ambiguous link of two kept objects; it is not called a proven loss of an object or a third critical inversion. cc02quantity and cc05unknown are the former abstentions, not a translation success. Action/object errors0, polarity1, question1 among the accepted; the absence of other error flags does not turn the strict edge failures into right answers.

The routes are kept: exact-source8, ordinary-source-knn3, phrase-map11, bootstrap2; all chose `translation-routing-flow`. Three strict edge failures are again accepted with confidence0.99. [The field comparison of all 24](output-comparison.json), [the summary](comparison-summary.json).

The output equality excludes only the technical arm/phase, elapsedMs and Summary.summaryId of the new RunId. The new allocatedBytes has no retained counterpart and serves as a cost measurement, and not as a field of the product answer. All the other former fields are compared exactly, including metrics/summary/warnings/evidence. This is the former frozen panel, not new source families and not a transfer to other languages.

## State and the real import

Source, post-load and post-inference have one canonical SHA256: `8b03a483d5d32385fb22efdd164f633efc2ae92ca88813ac1f50a88f0c573305`, matching P125 B_trained/B_after. **Only ExportedAtUtc** is excluded; arrays, values, version/readiness/history were not excluded. Exact8,phrases16,shared KNN triples24,word/surface0, historical identities8/history1,version0.1.1,readiness=true. The historical 8/1 do not count as new lessons/batch. [State receipts](state-receipts.json), [source canonical](source-canonical.json), [loaded canonical](loaded-canonical.json), [after canonical](after-canonical.json), [native saved snapshot](states/after.json).

`accuracyAfterLastBatch=0` is restored as it is: P125 in the absence of heldout used [MeasureUnitCoverage](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:674), where required=SemanticTokenizer,ExecutorRuEn,QualityVerifier; ExecutorEnRu is not in it. This is not an EN→RU accuracy19/24. Version/readiness/history and the memory are restored together. The shared KNN is common; keeping the private maps of the other Executors does not prove their language behaviour.

The path [LoadCheckpointAsync:611](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:611) reads the JSON, creates a fresh machine and calls [ImportCheckpoint:308](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:308). The KNN importer [TranslationUnitContracts.cs:345](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:345) clears the store and calls AddPair for the saved entries; this is a reconstruction, not TrainOnExample. Tokenizer/executor/verifier import [TranslationTrainedUnits.cs:208](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:208), [:515](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:515), [:1199](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:1199) restore the dictionaries; the word-map acceptance acts, but here the word maps are empty. The consumer is the same GetOrchestratorAsync→RunAsync→TranslationRoutingFlow.

[Tatoeba caller:184](C:/Projects/llm_mvp_core/27.TranslationDomain/TatoebaPilotLoopRunner.cs:184) distinguishes a cache hit and this disk-load API. Our process did not create TranslationCheckpointCache; the loop runner was not launched. The OS file cache was not flushed: cold here means a new process/owner, not a physically cold disk.

Schema1 checks machine/domain IDs, the structure and the directions, but [the checkpoint contract](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationCheckpointContracts.cs:23) and the importer have no tokenizer/corpus content-hash identity validation. Therefore the optional wrong-hash control was not performed; adding an ignored field would not be a check. The external SHA guard of this experiment is not attributed to the product. The P25.3/.4 cache mutations were not performed.

## Costs and limits

| Measurement | Result |
|---|---|
| Native load | **97.9842ms**,allocated1,021,096bytes |
| Export / save before the queries | 23.4252 / 10.8391ms |
| Export / save after the queries | 0.1673 / 2.8893ms |
| 24 ordinary calls | Sum 378.7758ms; the first x01 309.4026ms. Loop with raw serialization587.2449ms. Not an equalized speed benchmark |
| Allocations | Sum per-call712,896bytes; loop2,037,488bytes; process cumulative33,341,232bytes. Not a RAM peak; the save allocation receipt includes the preparation of the receipt after save |
| RAM | Process peak56,147,968bytes; five samples root4136+conhost20216, max observed group working set65,241,088bytes. Missed short processes are possible; the full group peak/build/sampler/whole-PC RAM was not measured |
| Disk | Source/loaded/after checkpoints of 8930bytes each. The three saved copies are evidence storage, not a growth of the trained memory |
| The whole launch | Harness944.5067ms,CPU625ms; launcher5800.2622ms with build/preflight/scorer. Preparation/the author's work/tokens/$ were not measured |
| Model / Unit / Flow | Neural instances0,updates0,layers total/trainable N/A,GPU0,VRAM N/A. By the code 8 Units/1Flow; trained 0. The actual selected Flow/adapter are kept; internal Unit depth NOT_INSTRUMENTED. Flow→Unit depth2 is a source inference |

[Load](load-receipt.json), [inference](inference-receipt.json), [cost](cost.json), [group samples](process-group-memory.json), [launcher](launcher-cost.json). The process preflight found no matches by the set filter; this is a limited snapshot.

One focused harness build, one new native process, one comparator: **exits0/0/0**, wall3728.3504/1418.8843/73.7861ms; build warnings/errors0. The exact absolute commands are kept in [command-receipts.json](command-receipts.json): `dotnet build …/P25Harness.csproj -c Release --nologo`, `dotnet …/P25Harness.dll <run>`, `node …/compare.cjs`. Production/dependency build and repeated native runs are absent. [The protected P125 files before](protected-before.json) / [after](protected-after.json), [readback](readback-validation.json), [manifest](artifact-manifest.json).

The narrow conclusion: **the former observed EN→RU behaviour on 24 cases and the saved state as a whole are restored without new training**. Not checked: the hash-rejection contract, other snapshots/languages, long-term retention, an OS restart, new source families, neural restore or the causes of RP01. The next stage is an independent check of this package; there are no additional runtime actions here.
