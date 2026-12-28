# Q129: what happens with a damaged held-out row

**Both live models kept `keep → сохрани` (the Russian for "keep") right after the refusal, without a rollback. The corrected batch then trained both of them on `open file → открой файл` (the Russian for "open the file"). A separate process loaded both final saves and gave 2/2 right answers for each, without training.**

The state of the experiment: RESULT_RECORDED, the only PRIMARY `results-01`, 3 November 2026. This experiment's own consumer of the saved evidence accepted the full packet. The parent `/root` checked the code and the raw data and accepted Q129 as RESULT_RECORDED with an exact mastering of the presented phrases; this is a check by the parent, not an independent sub-agent audit, not a product transfer and not a proof of generalization. The list of the checked evidence is [parent-review.md](parent-review.md). The hypothesis about a violation of the live atomicity at a late JSON refusal was not confirmed: the current product already trains a private copy. The early refusal of B saved one native call and one completed training iteration. The fitness of a transfer into the product is HOLD: this narrow experiment does not replace the product acceptance of a general preflight.

## The answers and the training

| Point | keep | open file | Right |
|---|---|---|---:|
| Cold machine | `[EN_RU:BOOTSTRAP] keep` | `[EN_RU:BOOTSTRAP] open file` | 0/2 |
| The common trained S0 | «сохрани» ("keep") | `[EN_RU:BOOTSTRAP] open file` | 1/2 |
| A before the batch and right after the refusal | «сохрани» ("keep") | `[EN_RU:BOOTSTRAP] open file` | 1/2 |
| B before the batch and right after the refusal | «сохрани» ("keep") | `[EN_RU:BOOTSTRAP] open file` | 1/2 |
| A after corrected | «сохрани» ("keep") | «открой файл» ("open the file") | 2/2 |
| B after corrected | «сохрани» ("keep") | «открой файл» ("open the file") | 2/2 |
| A new process, the load of A | «сохрани» ("keep") | «открой файл» ("open the file") | 2/2 |
| A new process, the load of B | «сохрани» ("keep") | «открой файл» ("open the file") | 2/2 |

The base acquired one answer, each arm after corrected acquired one new answer; the lost answers are 0. The successful answers came through `executor-en_ru-exact-source`, verdict `TRANSLATED`, confidence 0.99. The cold/unlearned answers are bootstrap, verdict `TRANSLATION_LOW_CONFIDENCE`, confidence 0.5. In every panel there are two different texts. The limit of one constant answer is 1/2: the two references are different; the final 2/2 exceed it. The final confidence is the same for both rows, and it is not passed off as a distinction that proves training.

This is **an exact mastering of two presented phrases** and not generalization. `hoa-eval` repeats the new training phrase; it serves as a check of the admission/measurement and not as an independent language exam. There are no neural layers, gradients, optimizer-state and DPO updates in this path: ExecutorUnit writes the exact memory and KNN. The field rejected is given by the former fixture, but the trainer of the executor does not use it.

## What happened inside

A received a real `System.Text.Json.JsonException` from `ExecutorUnit.MeasureAccuracy` after the processing of `hoa-new` in the private copy. The full stack is saved in `A-malformed.admission.json`; the execution did not reach the publication. B returned `HELDOUT_ROW_UNREADABLE`, offending row `hoa-eval`, before the native call. The correction changed only the chosen JSON of the held-out row; the IDs, the order, the unit and the batch remained the former ones.

After the refusal the full state of both A and B was saved immediately, then the panel was read. There is no Load/Import/restore between the refusal and the snapshot. This is checked by the order of the events in `events.ndjson`, by the full snapshot and by the same live holder/runtime/flow/KNN/trainer. The common normalized hash S0/pre/failure of both:

`605f0883d8de53ad1b70719cf80e3b28fd31dad3453d767cae3808859eff79df`.

The normalization excludes only the time ExportedAtUtc, while the trained contents, the history and its resource fields remain. The publication before/after the refusal is 2, the semantic version is 0.1.1, KNN is 3 records, the exact map is 1, the identity is only hoa-base. After corrected the publication is 3, the semantic version is 0.1.2, KNN is 6, the exact map is 2, the identities hoa-base/hoa-new are one each. hoa-eval is not trained. The Phrase/word/surface maps and the tokenizer/verifier corrections are empty. HasStructuredTraining is already true from S0 and proves nothing by itself. The history is one accepted batch in S0, two in final. The freshly loaded machine has a local publication 2, keeping the semantic version 0.1.2; the number of the publication is not a global number of the save.

The unpublished damaged A copy is not declared a saved candidate: this JSON-exception path discards it before candidateVersion. What is really saved is S0 and both corrected final ones through the native SaveCheckpointAsync. These are separate things.

## The dose and the observation

| Measured at the external/training boundary | Value |
|---|---:|
| Admissions / external rows | 5 / 9 |
| Native batches / rows | 4 / 7 |
| Successful / unsuccessful native batches | 3 / 1 |
| Completed-training-iteration | 4 |
| Of them published / the discarded staged one | 3 / 1 |
| Ordinary Flow | 20 = producer16 + child4 |
| Native Save / Load | 3 / 4 |
| Explicit ExportCheckpoint | 7 |
| Additional Train / Flow / Load for the report | 0 / 0 / 0 |

The counter of lessons does not put in `+1` on the mere fact of NativeCalled. In the raw `*.iterations.json` there are four `resumed` at the native foreach `TranslationMachine.cs:487`, **IL offset804**: hoa-base, A malformed hoa-new, A corrected hoa-new, B corrected hoa-new. B malformed is 0. This is a runtime **completed-training-iteration** and not a direct hook of TrainOnExample. The transparent collection keeps Count/indexer/values/order. For these data the known executor-en_ru is present in the live trainers, HeldOut=false, input/chosen are non-null and nonempty, therefore the source has no applicable skip/continue before the call. The native RowsTrained of every successful batch independently reported 1. Held-out rows are not included in the observed training events. The raw stack/file/line/IL allows a recount without training.

**Derived from the source and not measured by direct inner hooks:** 2 inner Execute in two successful heldout evaluations; 3 inner Export in Save; AddPair 12 training ones +9 at staging +18 at four loads =39 physical ones. The basis: TrainOnExample makes three AddPair, StageRuntimeCopy/Load call ImportCheckpoint, which restores every record through AddPair. The results of native accuracy 1 on each single corrected heldout agree with two Execute. The error of A arose before its Execute.

## The price and the useful effect

| Admission | Full time, ms | Process CPU, ms | Bytes allocated | Accumulated process peak, bytes |
|---|---:|---:|---:|---:|
| Base | 127.2648 | 93.75 | 528024 | 41750528 |
| A malformed | 26,7294 | 31,25 | 696344 | 49352704 |
| B malformed | 1,6911 | 0 | 118688 | 53911552 |
| A corrected | 31,3208 | 31,25 | 734432 | 53207040 |
| B corrected | 13,8104 | 0 | 775064 | 53911552 |

In this sequence B malformed: −25.0383 ms, −577656 allocated bytes, one native call and one processed staged lesson fewer. The change of integrity and quality after the refusal is **0**. On the corrected batch the allocated bytes grew from **734432 for A to 775064 for B: +40632 bytes (+5.53%)**. This is the observed price in this launch at N=1 and with the harness switched on, not a proven statistical regression; the transfer stays HOLD. The time of B corrected is 17.5104 ms less, but this is not an estimate of the causal price of the preflight.

**N=1, the order A→B is fixed, there is no warm-up and there are no repeats.** The collection of the observer's stacks is part of the price, the writing of the raw events to disk is performed after the measurement of the admission; the full external measurement includes the formatting of the refusal/stack. Therefore the difference is not a pure production-speedup and has no statistical assessment. CPU0 is a reading of a counter with a finite resolution and not an absence of CPU work; the observed nonzero steps are multiples of 15.625 ms. The peak is accumulated from the start of the process, B inherits the peak already reached by A; it must not be compared as an independent memory of the arms. AllocatedBytes is the growth of GC total allocated, not the retained heap. The external ProcessTools did not get the peak after the completion and saved null; the inner process peak is measured and given above.

Producer: 1964.7291 ms, CPU 1078.125 ms, allocation 12627328 bytes, peak 55721984 bytes. Child: 764.6105 ms, CPU 609.375 ms, allocation 3963472 bytes, peak 41697280 bytes. The full row-by-row expenses of the 20 Flow are in answers and metrics and are not hidden in the price of Train.

| Native I/O | Time, ms | CPU, ms | Allocation, bytes | Checkpoint size, bytes |
|---|---:|---:|---:|---:|
| Save S0 | 28,0902 | 31,25 | 386896 | 2921 |
| Load S0 for A | 12.4747 | 31.25 | 82680 | 2921 |
| Save A | 14,6100 | 0 | 24440 | 3899 |
| Load S0 for B | 3.1286 | 0 | 78104 | 2921 |
| Save B | 9,9425 | 0 | 24440 | 3899 |
| Child Load A | 95,9599 | 93,75 | 121360 | 3899 |
| Child Load B | 11,1002 | 15,625 | 86552 | 3899 |

Native store locators are full absolute paths in bundle/io. The names of the files in the folder results-01: `S0.checkpoint.json`, `A.checkpoint.json`, `B.checkpoint.json`. All three are UTF-8 without a BOM. The hash relates to the same physical bytes that the child checked before Load:

- S0: `d3e8cf59197de85e6cae11fc43667212f60bcdb5eef2b8d9222d29d7709cd6a7`.
- A: `6bd47bbda416710e05592fd2fe307e3cdeb1dfe654b25b3034580c6002b7ca07`.
- B: `48bad803eb00b9622d442f0611689533ebe4c95b49d23bbd343f1ee22e31552c`.

## The packet, the refusals and the external result

One and the same SavedEvidence.Validate accepted the honest packet and rejected 10 addressed corruptions: an absent immediate poststate; an absent final checkpoint; a changed target with the same counts; mandatory same_state=false; a nonzero producer; a nonzero child; an absent key of a counter; a substituted panel ID with the same count; confidence="NaN"; an added BOM with the former hash. This is a saved analysis and not additional scientific launches. The names of the predicates/consumers/influence on the common exit are listed in `consumer-contract.md`; the exact causes are in `validation.json`.

Separately, real small helper processes checked the common PowerShell Get-CombinedExit: 0/0→0,0/9→9,9/0→9,9/9→9. Their raw logs and terminal receipts are saved in `../checks-exit-01`; Train/Flow0. In the main attempt a nonzero producer/child/verifier also gives shell9. The honest full path returned producer0/child0/verifier0/shell0. The completeness of the packet is not only the number of rows: the contents, exact/keysets, finite confidence/cost, identities/history, actual checkpoint bytes, a separate PID and the immediate order of the snapshot are checked.

## The execution and the limits

The command: `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12901/Run-Experiment.ps1`. One Release build PID 20324 exit 0, 96.3588 s; producer PID 19904, child PID 2516. The external attempt 104.9970 s, the limits build 600 s / producer+child 180 s / total 900 s were kept. The build is by SDK 10.0.302 for net9.0, the actual execution by .NET 9.0.18. The raw commands/argv/times are in process-*.json. No external teacher/model API, no new worktree/clone and no Git mutations.

The build gave 50 warnings, 0 errors. One warning belongs to the host and is kept without a cosmetic edit of the source that was already measured:

`SavedEvidence.cs(29,21): warning CS8714: The type 'string?' cannot be used as type parameter 'TKey' in the generic type or method 'Enumerable.ToDictionary<TSource, TKey, TElement>(IEnumerable<TSource>, Func<TSource, TKey>, Func<TSource, TElement>)'. Nullability of type argument 'string?' doesn't match 'notnull' constraint.`

The other 49 are in unchanged dependencies; their former existence was not checked by a separate baseline build. The full lines are in `run-build-1.stdout.log`. The common solution/full test-suite was not launched. This is a limited native acceptance of this host and its frozen recipe; a late cancellation of Evaluate, conflicts of publication, store errors, typed-invalid JSON and a general language preflight are not checked and were not closed by product edits.

Source HEAD 739e510b4d41c0a4f419656a18c2ed5bb4323dc1; the old pin of the passport f8784df037b59cf878889eef4d0956f5d0c985e7 is kept. The new harness is dirty bytes inside P12901, their SHA are in build-identity. The real ProjectReference 27: TrainStructuredBatchAsync → StageRuntimeCopy → ExecutorUnit.TrainOnExample/MeasureAccuracy → TryPublishVersion; the ordinary path is GetOrchestratorAsync.RunAsync → TranslationRoutingFlow → TrainedTranslationAdapter → Execute. The only experimental copy is the pure DescribeUnreadableJson in the wrapper. OperationResult is actually from Core.dll, namespace AgentInfrastructure. The host DLL `d2532ff0744e9b2f86b742a616f0b116ace95f3ac3c750975806836f501f7960`; native27 `165a360e2bd7e9950cbe00fed04a5f31888b43296ef27d5b0d0095d9b6a40789`. The producer and the child used the same DLLs; after the measurement the executable sources listed in build-identity and the runner were not edited; Write-Report.ps1 was added separately for the analysis of the saved data.

When the old attempt was detected, PRE_MODEL was in force; no former terminal receipt was found, a historical Train0 was not claimed. The exact search boundaries and the personal full reading of the mandatory stack are in `../preflight.md`. No restoration/repeated Train was needed for the report: the final native saves are kept, the report is derived from them and from the raw data. The process of observation, the mastering of two phrases, the absence of a generalizing exam and the HOLD of the transfer are different conclusions.

claim_scope: one Q129 PRIMARY and its own check of the packet. evidence_scope: the producer, a separate child, 7 full snapshots, 3 checkpoints, 4 raw completed-iteration witnesses, the terminals and the addressed controls. count_claimed:1 scientific trajectory. independent_evidence_count:1 scientific trajectory; 20 answers are not declared 20 independent experiments. subagent_id_or_NONE:/root/experiment_129. requested_model:gpt-6-astra; requested_reasoning_effort:xhigh. downgrade_needed:false in this narrow wording. git_mutations:false. must_stop_after_report:true; Q130 was not launched.
