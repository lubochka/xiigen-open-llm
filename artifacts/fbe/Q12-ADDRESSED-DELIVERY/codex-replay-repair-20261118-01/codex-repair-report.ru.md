# Q12/74: replay after completed training — 18 November 2026

After a temporary refusal of the repeated owner reconciliation, the completed training is now saved as a separate unapplied outcome. An exact replay by a new coordinator does not call training again: one stub call and zero publications remain in the check. Applied receipt is absent. The fresh addressed series is **5/5**, the preliminary distinguishing test on the former product **1 failed**, native Train **0**. This is the result of a bounded repair; final acceptance and publication belong to root.

## Changed behaviour and implementation

Ordinary path: KnnAnsweredDeliveryLedger.ApplyConfirmedCorrectionAsync takes the saved output → creates AddressedCorrection with the owner and the material → KnnAddressedCorrectionCoordinator.ApplyAsync reconciles the binding and reads applied/attempt → IAddressedCorrectionWriter.TrainCorrectedOwner → repeated Resolve → Publish only on a successful reconciliation. On a temporary refusal of Resolve, a new call of the existing RecordTrainedAttempt saves train-completed, publication-not-started, unit-registration-not-started, owner-lessons-not-started. PublicationErrorCode is absent: Publish was not called. The first response keeps OwnerMovedBeforePublicationErrorCode and the diagnostic reason of Resolve; replay returns ADDRESSED_CORRECTION_TRAINED_NOT_APPLIED_PUBLICATION_NOT_STARTED.

The existing .attempt file differs from .delivery, so MarkTrainedAttempt does not replace MarkApplied. The helper gets OwnerLessonsStage explicitly; the existing Publish refusal/foreign-owner branches keep unknown. The journal formats did not change. The real version/order change, the training/query features and the trainable algorithms are not changed. This is a deterministic record of the observed effect, without a semantic shortcut or a new dispatcher.

Product: [KnnAddressedCorrectionCoordinator.cs](C:/Projects/llm_mvp_core/18.CapabilityTraining/KnnAddressedCorrectionCoordinator.cs). Tests/fixture: [KnnAddressedCorrectionTests.cs](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/KnnAddressedCorrectionTests.cs). Deltas: [coordinator-repair.patch](coordinator-repair.patch), [test-preparation-final.patch](test-preparation-final.patch). The comments of the new sections are in English and name the reasons/limits. No skills/rules edits.

## Results and expense

The full prefix of the five methods: LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.

| Method | Observation of the final run | Stub Train/Publish |
|---|---|---:|
| CompletedDeliveryDoesNotTrainAgain | An exact replay after live v1→v2 returns the former receipt; another answer under the former feedback conflicts, and the receipt bytes stay the former ones; new feedback is admissible | 2/2 |
| FailedApplicationLeavesLessonApplicableWithoutDedupMark | An exact publicationRequest after a Publish refusal keeps TrainCalls=1 and applied=false; another key with a Train refusal stays applicable | 3/2 |
| PublicationOfAnotherOwnerIsRefused | Named refusal, honest unknown attempt, applied=false, exact retry without a second Train | 1/1 |
| TransientOwnerRecheckFailureDoesNotTrainAgain | The first Train succeeds, the second Resolve temporarily refuses; a new coordinator over the same journal and the available former owner neither trains nor publishes | 1/0 |
| LegacyReceiptWithoutMaterialBindingRefusesReplay | A real v1 without the materialBinding field passes the old reader; replay gets binding-missing before Train; the historical application and the bytes are preserved | 0/0 |

Total green: **7 stub Train calls / 5 Publish calls**. These are boundary calls, not gradient steps or seven real trainings. Native Train=0, optimizer/gradient N/A. The common panel still contains two native Train for the two former native tests, but now runs them lazily, only when Unit is read. The five selected methods do not read this property. Constructor/static/class fixture and helpers were reviewed; a global search over Tests found no ModuleInitializer/AssemblyFixture/AssemblyInitialize/any other new AddressedCorrectionNativePanel.

Preliminary red: only TransientOwnerRecheckFailureDoesNotTrainAgain. After the second Apply, the assertion TrainCalls on line 1076 gave Expected1 Actual2. The first refusal and the first PublishCalls=0 had already been checked. The saved .delivery of the repeated request and the only Publish path confirm one stub Publish; the test did not reach a separate final assertion of PublishCalls. Therefore the red expense is **2/1**, the total red+green **9/6**. Native stays 0. This is a behavioural red of the original product, not a compile/setup failure and not a new mutation. Other tests, the whole class, the suite, native panels and scientific experiments were not run.

Red TRX [red-test/red-test.trx](red-test/red-test.trx): run067bb0eb-a4bf-4b14-b5c4-22183a69a739, total/executed1, failed1, passed0. Green TRX [green-test/green-test.trx](green-test/green-test.trx): run076faf7c-450c-4aec-92ec-bb5769f29d67, total/executed/passed5, failed/notExecuted/aborted0. The [XML summary](trx-summary.json) counts UnitTestResult and Counters, not the word outcome across the whole file. Exact discovery gave 1 and 5 names. Both builds exit0, with 260 warnings/0 errors each. All processes were awaited until terminal through their original handles: red build51155, discovery70267; green build78339, discovery66992; the tests finished immediately inside their own exec.

Raw read/write journals are saved under red-test and green-test in llm-addressed-correction-journal. Final files: three .attempt and four .delivery, including the real v1. The variable XIIGEN_ADDRESSED_CORRECTION_EVIDENCE_ROOT enables saving only for the designated evidence run. The legacy literal follows Render/digest of the historical c012121e27a188cc8eb18fe34a92ae573e1c879c, without training for preparation.

## Connection with the sources and limits of the common delta

Base HEAD **3d694d6c6107ed8cd51c1f229692c864012b13f4**, blob of the two files — [base-identity.json](base-identity.json). HEAD was moved by foreign allowed commits: db315fb58fe7ee943d96eadbaa8cc3be9d849c7e, then dbfb8e7bb2dbb92f73b075839801686099dd3b37 and **36b996d68f9fc1aa851adab33faf582af8116873** (snapshot 02:01:44Z). Both of the worker's own files still differ from the last HEAD; the worker neither changed nor published anything in Git.

The standard ProjectReference map contains 53 projects/1846 compiler inputs; the sources of the new tests are part of the ordinary glob of the existing project. The [Green compiler binding](green-compiler-binding.json) points to the real csc lines 624/2228 in the build log for coordinator/tests. SourceSHA of the coordinator **2a9521d1734cffd903f01dbbe03abc7872800bf7604d69d34df694cf433b5d02** and of the tests **7cf185a8efc011490f4a77637349788b7c98818191276a6c550ef8925b967cfa** matched before the build and after the test. Six DLL/PDB, including the loaded test one and the copy of CapabilityTraining in its directory, are unchanged. Green --no-build refers to the DLLs just built, not to an old result; the source was written with a new mtime.

The overall stability of the working tree is separately limited by foreign changes. During red four inputs21 changed (full paths/SHA/time in [red-build-stability.json](red-build-stability.json)); they are not attributed to this red as new bytes. Green included their next snapshot. After terminal green build01:56:15Z, at 01:56:23Z four inputs22 changed: Context/PredicateDatasetRouter.cs, Skills/LearnedSkillRouteConsumer.cs, Skills/LearnedSkillRouteSignal.cs, Skills/SkillRetriever.cs. [Green stability](green-test-stability.json) keeps the exact before/after/time; the current revision of these files was not checked by green. This is a limit of late external bytes, separate from the exit0 of the five tests. The tests were not repeated for the sake of foreign comments; root checks the common delta before publication.

## Acceptance and remaining work

The outdated Directory.Exists=false in PublicationOfAnotherOwnerIsRefused was replaced by the card's independent contract: applied is absent, a completed-training attempt exists and the replay does not train. The assertions were not weakened to accept any refusal; specific error codes and stages are checked. The positive controls are a successful exact replay, new feedback and recovery after a refusal of Train itself; the negative ones are changed material, transient recheck, Publish refusal, a foreign published owner and v1 binding-missing.

Not verified: the crash window of the write, parallel writers, filesystem-write failure, a real change of owner, store-array ownership, actual predicate_ids, continuation of the original learner and training quality. The whole 15/74 is not closed. No new source edits were made after green. The known documents 15/74, the index, product18 and the handoff were updated; old results are marked historical where they were misleading.

Personal fresh rereading: local/canonical AGENTS, CLAUDE, contract120, executor prompt, main12, QA7+debug,45/46 and the full 74; coordinator/tests with fixtures to EOF. Applied: qa-session-type/test-integrity for the dose and the stale assertion, systematic-debugging/bug-to-tests for the transient red, test-failure-triage for its classification, generated-code-review and verification-before-completion for source→DLL→TRX. Documents 15/index and product18 were read through the current entries/sections that were being changed, not in full. There were compactions and restoration of truncations; simultaneous raw storage is not claimed. The parent's reading was not counted as the worker's own. The author's self-check is not an independent review.

For the independent checker: read the small coordinator diff; match the lazy path of the fixture with the five FQN; check the real v1 literal/the saved file; read red/green UnitTestResult, the run receipts and the three final attempts; match the two sourceSHA with the compiler binding and the DLL snapshots. This is enough for this delta; a run of the whole native panel is not assigned. Root has already received the raw files for its own reading; independent acceptance of the current 74 is not claimed by this report.

## Actual commands

Cwd of all commands C:/Projects/llm_mvp_core. The full stdout/stderr is saved without overwriting. For test stages the evidence root equals the directory of the corresponding run.

### red-build

```powershell
dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -p:UseSharedCompilation=false -m:1 -nr:false -v:normal --no-incremental
```

Exit 0; UTC 2026-11-18T01:44:11.4974192Z → 2026-11-18T01:49:23.2711472Z. Raw: [red-build-stdout.log](red-build-stdout.log), [red-build-stderr.log](red-build-stderr.log), [red-build-receipt.json](red-build-receipt.json).

### red-discovery

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --list-tests --filter FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.TransientOwnerRecheckFailureDoesNotTrainAgain
```

Exit 0; UTC 2026-11-18T01:49:45.3872734Z → 2026-11-18T01:49:55.9209898Z. Raw: [red-discovery-stdout.log](red-discovery-stdout.log), [red-discovery-stderr.log](red-discovery-stderr.log), [red-discovery-receipt.json](red-discovery-receipt.json).

### red-test

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.TransientOwnerRecheckFailureDoesNotTrainAgain --results-directory C:\Projects\llm_mvp_core\artifacts\fbe\Q12-ADDRESSED-DELIVERY\codex-replay-repair-20261118-01\red-test --logger 'trx;LogFileName=red-test.trx' --logger 'console;verbosity=detailed'
```

Exit 1; UTC 2026-11-18T01:50:13.3766193Z → 2026-11-18T01:50:19.0090221Z. Raw: [red-test-stdout.log](red-test-stdout.log), [red-test-stderr.log](red-test-stderr.log), [red-test-receipt.json](red-test-receipt.json).

### green-build

```powershell
dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -p:UseSharedCompilation=false -m:1 -nr:false -v:normal
```

Exit 0; UTC 2026-11-18T01:51:17.8318915Z → 2026-11-18T01:56:15.0725964Z. Raw: [green-build-stdout.log](green-build-stdout.log), [green-build-stderr.log](green-build-stderr.log), [green-build-receipt.json](green-build-receipt.json).

### green-discovery

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --list-tests --filter 'FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.CompletedDeliveryDoesNotTrainAgain|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.FailedApplicationLeavesLessonApplicableWithoutDedupMark|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.PublicationOfAnotherOwnerIsRefused|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.TransientOwnerRecheckFailureDoesNotTrainAgain|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.LegacyReceiptWithoutMaterialBindingRefusesReplay'
```

Exit 0; UTC 2026-11-18T01:56:34.2479465Z → 2026-11-18T01:56:45.3372069Z. Raw: [green-discovery-stdout.log](green-discovery-stdout.log), [green-discovery-stderr.log](green-discovery-stderr.log), [green-discovery-receipt.json](green-discovery-receipt.json).

### green-test

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.CompletedDeliveryDoesNotTrainAgain|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.FailedApplicationLeavesLessonApplicableWithoutDedupMark|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.PublicationOfAnotherOwnerIsRefused|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.TransientOwnerRecheckFailureDoesNotTrainAgain|FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.LegacyReceiptWithoutMaterialBindingRefusesReplay' --results-directory C:\Projects\llm_mvp_core\artifacts\fbe\Q12-ADDRESSED-DELIVERY\codex-replay-repair-20261118-01\green-test --logger 'trx;LogFileName=green-test.trx' --logger 'console;verbosity=detailed'
```

Exit 0; UTC 2026-11-18T01:56:54.4774815Z → 2026-11-18T01:56:59.3056513Z. Raw: [green-test-stdout.log](green-test-stdout.log), [green-test-stderr.log](green-test-stderr.log), [green-test-receipt.json](green-test-receipt.json).
