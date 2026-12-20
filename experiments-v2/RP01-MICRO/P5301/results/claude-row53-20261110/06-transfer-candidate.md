# Question 10. The transfer: the ground, the state in the product, the candidate

The rule of the owner: a transfer is allowed if (a) there is a significant improvement, more than 5 percent, in useful parameters without a significant deterioration of others (a growth of processor time is not considered an obstacle), OR (b) an obvious logical error of the diagnostics, the saving or the restoration of correct answers is corrected.

## Is the ground fulfilled

**Yes, by item (b)**, and this is the main thing: the experiment showed an obvious logical error in the **saving** of correct answers: a fallen batch saves half of a lesson in the live memory, while the version and the history do not reflect this. A repeated presentation of the same row would be silently skipped as already applied (the identifier is already in the set: `after.json` `плечо_A` (arm A), the container «набор идентификаторов учебных записей» (the set of identifiers of the training records) 1→2).
Evidence: `after.json` `плечо_A` (arm A); `arms.json` `A-ИСПОРЧЕННАЯ` (A corrupted) `ObservedRowsAppliedToLive=1`, `IdentityRowsAdded=1`; an independent repetition in the receipt of the transfer `01-before-fix/arm-B-receipt.json`.

**By item (a)** too: on the axis "integrity of the learned state at a refusal" 5 records -> 0 (an improvement of 100 percent), without losses on the sound path (the states are identical, 3 of 3 in both arms). The price is +53 872 bytes of temporary allocations on the sound batch in one run; this is not a deterioration of a useful quality parameter but an expense, and in the end a cheaper solution went into the product (below).

## Does the transfer ALREADY stand in the product: yes, in two layers

The report proposed two candidates (lines 144–147): (1) a pass that checks the whole batch before the first write, with a code "like `BATCH_ROW_UNREADABLE`"; (2) applying the batch in a prepared copy and carrying it over as a whole. **Both are already introduced**, the second in a stronger form than arm B.

### Layer 1: a readability pass before the first write (candidate 1 of the report)

- Commit `4d758bef9bac12a4c9195c3aeab34d42a29b8aa2`, 31 October 2026 13:04:31 +02:00, "A transfer: an unreadable row of a batch interrupted the training after the lesson of the previous row had already been written, and the memory remembered half of a rejected batch": `TranslationMachine.cs` +78 lines, a new test `Tests/ExperimentFixes/TranslationBatchJsonLearningTests.cs` (+872 lines), a record in `required-changes.md`, the document `docs/projects/27-translation-domain.md`, the logs `_runners/FIX-P53-BATCH-JSON-attempt-0001`.
- The live code: `ValidateStructuredBatchRowsReadable` (lines 770–805) goes over all the rows that are not held out and have a known recipient, reads `InputJson` and `ChosenOutputJson`, and when something is unreadable returns the refusal `BATCH_ROW_UNREADABLE` with the real identifier of the row (792, 800); the call is lines 457–462, **before** any write. The name of the code is taken exactly from the report of the experiment.
- The evidence of red→green: `01-new-tests-BEFORE-FIX-red.exitcode.txt` = 1 (`CandidateArm_UnreadableRowLeavesNoLesson_ThenValidPairTeachesAndSurvivesFreshLoad` fell, 3 tests in all); `03-new-tests-AFTER-FIX-green.exitcode.txt` = 0 (3 tests). The receipt after the edit `03-after-fix/arm-B-receipt.json`: the trace of the rejected batch: the fingerprint matched, the identifiers 1→1, the pairs of the memory 3→3, the exact source 1→1.
- The three tests of the layer: `BaselineArm_SetupThenValidPair_TeachesThreeAnswers`, `CandidateArm_UnreadableRowLeavesNoLesson_ThenValidPairTeachesAndSurvivesFreshLoad`, `StateComparison_DetectsOneAddedIdentity_OnCopyOfActualSnapshot`.

### Layer 2: a closed copy and a single publication (candidate 2 of the report, strengthened)

- Commit `a28bc355146`, 2 November 2026, "A training batch of the translation is applied as a whole: an agreed new version of the state is prepared and published", then `5bb764277d9` (an unfit kind of value is a refusal of the batch, not an exception), `9c2167fffe6` (a conditional publication by the base that was read), `985b6d3bb20` (cancelled work is not published), `0e7da16802c` (the losing candidate is saved), `85aa3c847b6`, `967c0e7afed` and others.
- The live code `TrainStructuredBatchAsync` (415–~700): the version is read once (`CurrentVersion()`, 446); a closed copy of the execution `StageRuntimeCopy` (495–512, the refusal `BATCH_STAGING_FAILED`); the training goes only on the copy (`stagedTrainers`, 545–575) with a catch of an exception of the trainer: `BATCH_ROW_TRAINING_FAILED` (549–563); the working list of identifiers is a copy (516); the candidate of the version is assembled as a separate value (609–618); the publication is one replacement of a reference by a compare-and-swap (`Interlocked.CompareExchange`, 232), conditional on the base that was read; a late cancellation before the publication (637–660) with the losing candidate saved.
- Unlike arm B of the experiment, what is copied is not the whole checkpoint through `ExportCheckpoint`/`ImportCheckpoint` but the mutable parts of the graph; and **any** exception of the trainer is caught, not only unreadable JSON: this closes the reservation of the report (line 152) about "other kinds of refusal" at the level of the code.
- The tests: `Tests/TranslationBatchAtomicVersionPublicationTests.cs` (6: `LateRowFailure_KeepsPreviousState_WithoutAnyExternalRestore`, `BatchOfFour_RefusesOnTheThirdRow_AndKeepsTheTwoEarlierRowsOutOfState`, `AfterPublication_PreviouslyIssuedAndNewOrchestrator_BothSeeTheNewVersion`, `OneRequest_ReportsExactlyOneStateVersion_AndItsAnswerAgreesWithThatVersion`, `AfterRefusedBatch_TheNextLawfulBatch_TrainsNormallyAndKeepsEarlierLessons`, `TrulyUnreadableRow_KeepsItsOwnPreviousRefusalCode`) and `Tests/ExperimentFixes/TranslationBatchTypeMismatchRollbackTests.cs` (6, among them `LegalRowPlusOutOfEnumRow_RejectsWholeBatch_AndLeavesMemoryEqualToBefore`, `BatchOfFour_RefusesOnTheThirdRow_WhichIsTheActuallyBadOne`, `SnapshotAndRollbackCost_IsMeasuredOnBatchOfEightRows`). These names cover exactly the boundaries that the card named in the blocks after the experiments 88/89/101 (a late refusal, a batch of four, an already issued orchestrator sees the new version).

Limitation: I **did not launch** these tests; I have not confirmed that layer 2 is green on the tip `3b9b6eb3…`, only the existence of the code and of the tests is confirmed. For layer 1 there are the saved return codes of 31 October.

### Remarks on the evidence of the transfer (for the parent, not defects of this row)

- The neighbouring existing sets of tests at the transfer of layer 1 were red **both before and after** the edit: `02-existing-suites-BEFORE-FIX` and `04-existing-suites-AFTER-FIX` both with code 1, both with the same two failures (`TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointUnsafeParentsFailBeforeTraining(caseName: "corrupt")`, `TranslationDpoTrainerBridgeApiBoundaryTests.TrainWithStepMany_HasNoUndocumentedPublicDirectTrainerMutationOverload`), 315 tests in all. The transfer brought in no new failures but was published with two red neighbours.
- The root receipts `FIX-P53-BATCH-JSON-attempt-0001/receipts/arm-A-receipt.json` and `arm-B-receipt.json` are **not equal** to the bytes of the commit `4d758bef9bac`: the tests rewrite the receipts in place (commits of 1–3 November). The bytes of 31 October are preserved in the subdirectories `01-before-fix/` and `03-after-fix/` (the sha256 equal the version of `4d758bef9bac`). The attempt `-0002` is a re-measurement of 9 November, a side effect of the work order of the fifty-second row, honestly described by a passport.
- There is a record of the candidate in `required-changes.md` (lines 1634–1636, a reference to the report; a mention of `BATCH_ROW_UNREADABLE` on line 80).

## A proposal of a candidate

**No new transfer is required for subcase P53.1**: it is done in two layers; I propose to the parent to fix this in the index row (commits `4d758bef9bac` and `a28bc355146`, 15 tests) instead of "does not re-attest the transfer".

The remaining candidates are **not from the measurements of this row** but from a reading of the live code (without a launch), for separate rows of the queue:
- (r1) **An unknown unit** (subcase P53.2): a row with an unknown `UnitId` is still silently skipped (`TranslationMachine.cs:547` `continue`; the readability pass skips it too, 785), while `RowsTrained` counts all the rows that are not held out (`:589`): the false report "trained" remains. It needs its own experiment and its own acceptance; it was not measured by this experiment.
- (r2) **Readiness after an empty action** (subcase P53.3): a batch in which all the rows are skipped still publishes a new version and a record of the history (`:614`, `:617`), although `HasStructuredTraining` is protected (`:615`). The card took P53.3 out of the training scope; this is only an observation from the code.

Limitation: both remaining items are a reading of the code and not an observation of the build; they are not part of the acceptance of row Q053.
