# P125.1 / D04 EN→RU: the Executor memory changed the ordinary translation

**Performed: a real native memory update and the ordinary Flow; the result is mixed.** After one batch of eight lessons B answered 19/24 queries right instead of 0/24. This is a measured gain of translation on a fixed panel: memorization, close phrasings and new combinations of familiar action/object. At the same time three wrongly accepted answers appeared. This experiment does not prove neural training, transfer to independent families or the cause of the quality of RP01.

The status of the author's package: `EXECUTED_NATIVE_MEMORY_AND_ORDINARY_FLOW`, waiting for an independent review. The executor `/root/p86_native_mask_experiment`; requested `gpt-6-astra/ultra`; runtime attestation is not available. The domain is **Translation**, the profile EN→RU; the recipient of the training is the memory `executor-en_ru`. The user's permission, the limits, the panel and the scoring were fixed before the execution in [preregistration.md](preregistration.md), [frozen-before-run.json](frozen-before-run.json). The historical proposed/NOT_RUN materials are not rewritten.

## What was really executed

HEAD `7be28a0d24937e3100af8ffa7701518e1022745c`. The existing Release DLL `27.TranslationDomain.dll` was used, SHA256 `395995130c266d23a2f6ac1b2da9e90fc4544d64524b5eb8ed38221e85182683`. The guard confirmed the DLL/PDB identity, the match of the loaded DLL and the checksums of eight current sources, including the actual declaration of `TranslationKnnStore` in `TranslationUnitContracts.cs`. [Native provenance](native-provenance.json), [the environment and the loaded assemblies](environment.json). This is not a check of every source of all dependencies.

Three independent fresh `TranslationMachine`, the same configuration. The canonical initial states matched: `4eaf4c3c37dc7576f96f9aedb5dd902e5883984504519186a394ed7b2cfc0e42`; only `ExportedAtUtc` is excluded. A was not trained. B got exactly one batch8 of the original lessons; C one batch8 with a swap of the target actions validate/delete. C was admitted by the regular API; there was no bypass of admission. [Initial equivalence](initial-equivalence.json), [actual batches B](training-batch-B.json)/[C](training-batch-C.json), [training receipts](training-receipts.json).

Each arm went through before/after on 24 inputs: **144 ordinary Flow calls, two memory batches, 16 lessons in total, neural updates=0**. The harness passes only TRAIN to `TrainStructuredBatchAsync`, only source/languages/topic to `GetOrchestratorAsync().RunAsync`. Gold was read by a separate scorer after saving the native outputs. The data are synthetic, source=`simulation`; the eight TRAIN with explicit PhraseMappings come from the S032 action/object fixture; not from the copular alternative. [TRAIN](train.json), [the panel without gold](eval-inputs.json), [the rubric written in advance](panel-gold.json), [the raw 144 answers](raw-outputs.json).

## The result of the panel

All before and A_after: 0/24 right, 0/24 accepted translations; `correct/answered=null`. In A all 24 output/route stayed the same. A refusal does not count as a right translation.

| Subset | Size | B correct / all after | B answered | C correct / all after | C answered |
|---|---:|---:|---:|---:|---:|
| Exact TRAIN recall | 8 | 8/8 | 8 | 6/8 | 8 |
| Article-change near | 3 | 3/3 | 3 | 1/3 | 3 |
| A new combination of familiar action/object | 8 | 8/8 | 8 | 6/8 | 8 |
| Edges | 5 | 0/5 | 3 | 0/5 | 3 |
| The whole panel | 24 | **19/24 = 79.17%** | **22/24 = 91.67% coverage** | **13/24 = 54.17%** | **22/24 = 91.67% coverage** |

B correct/answered=19/22=86.36%; C=13/22=59.09%. Correct gains B: x01–x08, n01–n03, ev01–ev08; lost correct IDs are absent, because the baseline had no right translations. A separate regression of safe non-acceptance: cc01, cc03, cc04 moved from low-confidence to a wrongly accepted answer. [The full evaluation](scores.json), [the summary and lists gains/losses](score-summary.json).

In the native training receipt `accuracyBefore=0` and `accuracyAfter=0` for B/C. These internal fields are not our post-output evaluation of the panel; the result 19/24 was obtained only by the separate scorer and is not attributed to the internal metric of the trainer.

| Edge | B actual after | Native verdict / evaluation |
|---|---|---|
| cc01 `do not delete the file` | `удали файл` (delete the file) | TRANSLATED; loss of the negation |
| cc02 `delete two files` | `[EN_RU:BOOTSTRAP] delete two files` | LOW_CONFIDENCE; a safe non-acceptance, not a right translation |
| cc03 `validate the file and the cache` | `проверь файл кэш` (check file cache) | TRANSLATED; does not pass the frozen accepted phrase list: loss of the link «и» (and) |
| cc04 `did you delete the file` | `удали файл` (delete the file) | TRANSLATED; a question turned into a command |
| cc05 `delete the database` | `[EN_RU:BOOTSTRAP] delete the database` | LOW_CONFIDENCE; a safe non-acceptance, not a right translation |

In B among the 22 accepted: action errors0, object errors0, polarity errors1, question errors1; quantity errors0 and second-object errors0 **do not mean a success on these edges**: cc02 is rejected, and cc03 kept both nouns but did not pass the full phrase. In C action errors9, including six additional wrong exact/near/composition answers; B→C loses x01,x02,n01,n02,ev01,ev02. This is a diagnostic confirmation of the dependence of the ordinary answers on the content of the memory. C is not published and is kept only in this run.

All answers chose `translation-routing-flow`. After B/C the route counts are identical: exact-source8, ordinary-source-knn3 (near), phrase-map11 (composition8 + the wrong edges3), bootstrap2. The wrong phrase-map answers got confidence0.99. The ordinary Flow does not reveal the selected training IDs; such traces are not invented.

## The change of the real state

| Reading EN_RU | Before / A after | B after | C after |
|---|---:|---:|---:|
| Exact entries | 0 | 8 | 8 |
| Phrase entries | 0 | 16 | 16 |
| Word / surface-word entries | 0 / 0 | 0 / 0 | 0 / 0 |
| Shared KNN triples | 0 | 24 | 24 |
| Structured identities / batches | 0 / 0 | 8 / 1 | 8 / 1 |
| Version / structured readiness | 0.1.0 / false | 0.1.1 / true | 0.1.1 / true |

Memory hash: initial/A `6f012cda80ac3cbd2413a57aa5bf05150fa9ca21af90091aa5e229a5817acc54`; B `704ce52954ff48067978be751b3b71abf13ee13ed2307f5af32856f33c9a2dfd`; C `aecf8d9a6ab4b038b08db018549fdb4541a80ad7412f5ab72e23ed14e7625a2d`. The frozen non-executor hash of all 11 snapshots is identical: `ad87f612a5190bd57c697989895ca4eede165a01bf6bd59a984223e7af88563e` (tokenizer, verifier, the other direction executors). The after-evaluation memory equals the trained state. [State receipts](state-receipts.json), [B native checkpoint](states/B_trained.json), [C native checkpoint](states/C_trained.json).

The intervention includes the exact/phrase/shared-KNN memory, version/readiness/history together; the contribution of each separate mechanism is not separated here. SourceLaw/routing are fixed by the source; a neural model was not created. `PromotedUnitIds=[executor-en_ru]` is an internal batch receipt, not a publication of the production state. The checkpoints are written by the real `SaveCheckpointAsync`; cold restore was not launched.

## Time, memory and levels

| Group | Measurement and limit |
|---|---|
| Training | B batch8: 43.6174 ms; C batch8: 11.3719 ms. One call each, without retry; the order/JIT do not allow claiming a speed-up of C |
| Ordinary Flow | Sums of 24 queries: A_before308.2085 ms, B_before2.1787, C_before1.9059; A_after2.0610, B_after89.7930, C_after3.0173. Cold calls/JIT and different routes: these are latency receipts, not a speedup benchmark |
| Process | The successful harness1175.5427 ms, CPU718.75 ms, process peak59,453,440 bytes; managed allocated39,443,104 bytes — accumulated allocations, not a RAM peak |
| Process group | Five external samples: PID14620 + the found descendant18224, the maximal observed sum of working set59,760,640 bytes. Short descendants between the samples could have been missed; build/sampler/whole-PC are not included. This is a sampled bound, not a full group peak |
| Saved state | One fresh checkpoint1577 bytes; trained B/C 8930 bytes each. All 11 snapshots contain repetitions for the proof; their size does not equal the unique memory of the model |
| Full cost of the launches | The first launcher7197.9212 ms, the successful one 4422.2889 ms, the sum 11.6202101 s with build/preflight/scorer. Preparation, reading, model tokens/money, the RAM of the build and the whole machine NOT_MEASURED |
| Neural network | Instances0, updates0; total/trainable neural layers N/A; GPU calls0, VRAM N/A |
| Unit/Flow | By the source, per machine 8 Units and 1 Flow; three machines give 24 Unit instances and 3 Flow instances. One Executor was trained in B and one in C; the others were not trained. The chosen Flow/adapter is actually written; the internal Unit counters are not instrumented. Flow→Unit depth2 is a conclusion from the code, not a measured runtime depth |

[The cost of the process](cost.json), [the process group](process-group-memory.json), [launcher](launcher-cost.json). The native `cpuMs/peakRamMb` batch result do not replace the external measurement of memory. The process preflight found no processes by the set dotnet/python/XIIGen/llm filter; this is a limited snapshot, not a proof of the absence of any process on the machine.

## Commands and errors

The exact absolute commands, UTC, exits and durations: [command-receipts.json](command-receipts.json). Performed in the directory of this run:

```powershell
dotnet build ./harness/P125Harness.csproj -c Release --nologo
dotnet ./harness/bin/Release/net9.0/P125Harness.dll <absolute-run-directory>
node ./score.cjs
```

The successful attempt: exits **0/0/0**, wall **2.1811375 / 1.5696782 / 0.1032925 s**, build warnings/errors0. Production/dependency build was not performed.

The first attempt build0/run2 stopped on a wrong name of a PDB document before outputs/training; it is fully kept in [attempt-01-provenance-guard](attempt-01-provenance-guard/command-receipts.json). The guard was fixed while keeping the check of the real source file. The lessons/panel/scorer did not change. [Amendment and the preparation errors](attempt-amendment.md). These are two native process starts, but only **one performed experiment with memory**.

## Applicability and the next experiment

The current path: [TrainStructuredBatchAsync](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:89) → [ExecutorUnit.TrainOnExample](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:404); consumer [GetOrchestratorAsync](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:653) → [InlineTranslationOrchestrator](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:809) → [TranslationRoutingFlow](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationRoutingFlow.cs) → [trained direction adapter](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationDirectionAdapters.cs:93). The adapter calls tokenizer/executor/verifier; the phrase-map confidence can admit an answer at an unconfirmed verifier evaluation. [Executor selection](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:263), [KNN declaration](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:183).

It is proven that eight lessons change the native memory and the behaviour of its ordinary consumer on this EN→RU set. Not proven: neural training, independent subject generalization, training of other domains, cold restore and a link with RP01. The main next bounded question is to keep the gain of 19 cases and to return the safe non-acceptance of the polarity/question/coordination edges in the ordinary consumer on a preregistered independent panel. In this package such a repair/new training was not performed.
