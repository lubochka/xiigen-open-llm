# Evidence for the corrected session handover

3 November 2026. Checked HEAD: `40552b512cb4fd758758bf7ceec703b9d9f50618`. This is a reading of saved results and sources, not a new run of a build, tests or training. The working tree was clean at entry. The current publication on the remote was not checked by this reconciliation.

## Which commits and documents are linked

- `e5a42713cee754de5b4245413b30cc91e80b14a0` added [the receipt of the full Debug run](2026-11-03-full-test-run-01-receipt.md). Its top correction in 40552b512cb separates the author's record from the independently checked raw data.
- `b4af9eef70f52020e3b10558fe86287dfb054023` changes the single product file — [TranslationLostCandidateArtifact.cs](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationLostCandidateArtifact.cs:143); there are no test files in this commit. The common Utf8BytesOf is used by the hash and by both writers, including the asynchronous one. This is proof of a source change.
- [The record of the Q01 acceptance](../01-registry.md#q01-byte-acceptance) in b4af contains the author's information about the commands, a successful Release build, the outcomes of the targeted runs and partial fingerprints of the builds. It does not close the whole Q01.

<a id="targeted-trx"></a>
## Two real targeted TRX files were read again

The files were parsed as XML. Times, Counters, TestDefinitions and every UnitTestResult were reconciled; SHA256 was computed from the existing bytes. These are local result files: a link and a hash do not guarantee their presence in another checkout.

| Field | Before the correction | After the correction |
|---|---|---|
| File | [targeted-before.trx](C:/Projects/llm_mvp_core/Tests/TestResults/qa-20261103T083609733Z-/targeted-before.trx) | [targeted-after.trx](C:/Projects/llm_mvp_core/Tests/TestResults/qa-after-20261103T083804246Z-e351c91fd6f54315b31036a7683e9f16/targeted-after.trx) |
| Bytes | 47983 | 52856 |
| TestRun ID | `ad3317ea-0f35-41f2-a2a5-59b955f7292a` | `8dad988c-4b2b-4209-b73b-91f1fc8396b8` |
| Start UTC from XML | 08:36:11.3109215 | 08:43:00.8735215 |
| End UTC from XML | 08:36:14.6493294 | 08:43:12.6921995 |
| Total / Executed | 29 /29 | 36 /36 |
| Passed / Failed / NotExecuted | 26 /3 /0 | 36 /0 /0 |
| TestDefinitions storage | `Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll` | the same Release path |
| SHA256 TRX | `0fa05359c3cd7f3c1dcb381a206e81acd6faa298e7d0a4a6c0383779c973ad15` | `e803e51c859b4726e5a0dca57dc0a6b7c94de9c3d6fa06b78e5e396e24af4883` |

In the source XML the time is written with `+02:00`; above it is converted to UTC. This is the time of the test run from the TRX, not the duration of the build or of an external process. The identity of the **DLL bytes at the moment of the run** and the exit of the external command do not follow from one TRX. The values build exit0 and the different DLL hashes remain information from the author of the receipt; no new build was performed here, and the full chain of its provenance was not attested again.

The matching was done by the full name of the class and method, without losing records: 29 unique names before, 36 after; all 29 are kept after and pass. The seven added ones are three cases of TranslationMachineContractSignatureTests and four of TranslationStateVersionLostUpdateTests. 26/29 and 36/36 must not be compared as one unchanged set or as a growth of training accuracy.

It was exactly the following three tests that had Failed before and Passed after:

1. `TranslationLostCandidateArtifactTests.Losing_candidate_is_persisted_and_restorable_while_prior_code_only_promised_it`.
2. `TranslationWriterConflictAcceptanceTests.Late_cancellation_publishes_nothing_and_still_keeps_the_paid_candidate`.
3. `TranslationWriterConflictAcceptanceTests.Late_conflict_applies_each_lesson_exactly_once_and_the_loser_never_touches_the_winner`.

<a id="remaining-four"></a>
## Seven failures and three are different scopes; four are not closed by this evidence

In the full Debug receipt, the seven failures belong to 24 session files. Three of them are in two classes from the table of 14 added classes; the other 12 classes of the table are green according to the receipt. Thus 7=3+4; the number 14 counts classes, not failures. The targeted Release TRX files that were read confirm the correction of the three named cases, and the following four methods are **not present in them at all**:

| Case not closed by these TRX files | Test source | Expected → got in the Debug receipt | What remains |
|---|---|---|---|
| ForeignProvenanceInTheKey_DoesNotLiftTheOrdinaryEnRuSourceFloor | [TranslationPairTailSignatureLearningTests.cs:255](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs:255) | «другой выученный ответ» (another learned answer) → `alpha beta` | Establish the cause and perform the assigned addressed acceptance; the current PASS/FAIL is unknown |
| VerifiedRuleTags_SurviveWhileTheProvenanceSegmentIsGone | [the same file:152](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs:152) | `RULE:TENSE_PAST` → there is no line with the label | Reconcile the chosen-side rule contract and the test fixture; do not replace the expectation with actual without a ground |
| ImportedCheckpoint_StoresTheLessonUnderACanonicalKeyWithoutProvenance | [the same file:567](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs:567) | `RULE:TENSE_PAST` → there is no line with the label | Reconcile the origin of the key/label at import and the assigned contract; acceptance is not confirmed |
| ExamContentAppearingInTrainUnderANewName_IsRejectedBeforeLearning | [CapabilityMaterialLineageTests.cs:154](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/CapabilityMaterialLineageTests.cs:154) | `CAPABILITY_MATERIAL_FORBIDDEN_CONTENT_OVERLAP` → `CAPABILITY_MATERIAL_LINEAGE_CONTRADICTS_CONTENT` | Both values are a refusal. The difference of the code does not prove that the exam is admitted to training; check the priority of the guards and the result contract |

The correspondence of the four descriptions to the methods was established from the sources and the expected/actual of the receipt. The full Debug TRX was not read again: `scratchpad/trx/full-run-01.trx` and `scratchpad/test-run-01.txt` are absent at the core-relative addresses given in it. A search for `.trx` in Tests/TestResults (37 files) and TestResults (207 files) found only the two November targeted results above. This is a limited search, not proof that the Debug artifact is absent from the whole system. The 628 full failures were not recounted. Subtracting three and declaring «now 625 remain» is forbidden: the configurations, the builds and the composition of the runs differ.

## Why Q01 remains open

- [TranslationMachine.cs:193](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:193): TryPublishVersion returns bool; observed from the CAS operation is not passed to the caller. The message and the artifact read CurrentVersion later — this is not necessarily the same version on which the conflict happened.
- [TranslationMachine.cs:1063](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:1063): after BeforeMeasuredAccuracyPublishBarrier comes the publication of the measurement. A control of a late cancellation of **Evaluate** is needed; the passed test of a cancellation of Train does not replace it.
- [TranslationMachine.cs:170](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:170): UseLostCandidateStore exists. A limited search over 27.TranslationDomain, 18.CapabilityTraining and Tests/ExperimentFixes found the declaration and test calls. The assignment of the store by an ordinary product caller is **not established by this reconciliation**. This is not proof that such a path is absent from the whole product.

## Check of the edit itself

The historical part of the handover was compared with the full text from 40552b512cb: the content is preserved (comparison with CRLF/LF normalisation). In the three changed Markdown files, 680 local file targets of links were checked, 0 missing; this is not a check of all automatically created anchors. Explicit anchors were set for the new internal jumps to the TRX and to the four cases. An independent readback by the worker confirmed the removal of all four original ambiguities; its remark about the first step of P126 was taken into account. The commit SHAs were checked as local Git objects; the presence of these objects on GitHub is not replaced by a link or a branch name.

The parent read the original handover in full and parsed both TRX files. `/root/handover_evidence_review` independently read the handover, reconciled Git/source and matched the four remaining cases; its check is not a repeated run. The new handover separates the current entry point from the historical record, keeps the former text and gives links to this evidence. A full fresh reading of the whole large canonical AGENTS/CLAUDE and of the skill stack was not performed in this work; the target norms were checked in a targeted way. The local AGENTS, prompt-patch-authoring, human-communication-GLOSSARY and test-failure-triage were reread in full. A full rereading of the stack is not claimed.
