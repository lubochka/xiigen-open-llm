# Sensitivity probes, limits and a narrow band of neighbouring families

Note on the origin of the file: the executor added it AFTER the area of the attempt had been
closed by the product evidence sink. Therefore the file count in the attempt's completion mark
does not include this file: the mark honestly describes what the sink itself counted.

## Corrected defect: the pending lesson set was not tied to the candidate

found by: the independent check, verdict REVIEW_NEEDS_FIX; confirmed by the architect
what the gap was: a trained but unpublished lesson set lay under the OWNER IDENTITY
consequence: with two confirmations of one owner in flight, the second training overwrote the pending set of the first; the first publication registered memory trained on the FIRST set but pinned the SECOND as current, and the published memory silently diverged from the current set
how it was corrected: pending sets are keyed by the candidate OBJECT ITSELF, and keys are compared by reference
where: 18.CapabilityTraining/KnnAnsweredDeliveryCorrectionApplication.cs, declaration on line 322, write on 427, read on 452, removal on 499
which component does the comparison by reference: System.Collections.Generic.ReferenceEqualityComparer, cast to the typed comparison boundary

### Proof of the benefit of the new check case

run on the FORMER design (key by owner identity): red
failed case: `Две_публикации_одного_владельца_закрепляют_каждая_свой_обученный_набор` (two publications of one owner each pin their own trained set)
failure location: Tests/ExperimentFixes/Q12ApplicationDeliveryWiringTests.cs, line 417 in the final file (in the revision at the time of the probe the same assertion was on line 413)
exact message: Assert.Equal() Failure: Strings differ / Expected: "review then sign" / Actual: "review then archive"
counters: total 2, executed 2, passed 1, failed 1
results directory: Tests/TestResults/q12-app-20261115e-olddesign/q12-olddesign.trx

run on the CORRECTED design: green, both cases
counters: total 2, executed 2, passed 2, failed 0
results directory: Tests/TestResults/q12-app-20261115g-final-new/q12-app.trx

### The limit of this proof

the new case proves KEYING BY CANDIDATE, but it does NOT distinguish comparison by reference from comparison by value: the two candidates of this case differ anyway by the reference to their trained unit, so with comparison by value they would also remain different keys. Comparison by reference was chosen defensively, for the case of two candidates whose fields coincide, and this case does not measure it

## Sensitivity probes performed for this transfer

probe 1, the writer publishes the neighbour: red, refusal to pin the neighbour's lessons, before the answers are compared
probe 2, the confirmation is given a second instance of the ledger: red, refusal ANSWERED_DELIVERY_UNKNOWN_DELIVERY
probe 3, the corrected lesson is not added to the set: red on the guard against an empty lesson set, before training; a negative result with respect to the answer assertion
probe 4, the former raw answer of the unit is substituted in the lesson: red EXACTLY on the assertion of the answer of the first output's owner, Expected "review then sign" / Actual "review", line 236
probe of the former design of pending sets: red on the consistency of the pair "memory and lesson set", line 417 in the final file (in the revision at the time of the probe - line 413)
all probes removed; the restore of the product file was confirmed by reading it back from disk

## Limits named directly

the application point has NO product caller YET: no product assembly place passes the output ledger, so in the live path no output is remembered; what is proven is only that the path works when the ledger is passed from the application point
next piece of work: pass the ledger where the capability trainer and the training handoff are assembled
the pair "publication of the version and pinning of the set" is NOT atomic: on a refusal of the pinning the version stays published and the set unpinned, there is no durable mark, and the next attempt will die on the reconciliation of the outdated version
retraining goes through an overload of the native training with the DEFAULT answer-ownership policy: for a mutable answer kind there is no such policy, so retraining refuses by design; passing a policy of its own through the store is not exposed
the claim "the corrected lesson is assembled FROM THE OUTPUT'S QUESTION" is not observed by this check: the recipient has exactly one lesson, so the answer is defined by this lesson regardless of the question; it is proven only by the neighbouring set Q12AnsweredDeliveryCorrectionTests
the comparison of ledger objects proves only the stability of the property; the functional proof that the ledger is the only one is probe 2
training quality, durability of the ledger and the store between process launches, native save and load of the nearest-neighbour block, and a sealed carrier of the trained capability are not proven by this transfer

## Mergeability

mergeability: clean into codex/dpo-implementation AND main (git merge-tree, 0 conflicts)
common ancestor with the main branch: the main branch itself, f84c67418de; the merge is fast-forward; conflict markers 0
source of the values: the merge probe was performed by the architect at the publication boundary; the executor did not call a single git command, including reading the state

## The narrow band of neighbouring families on the final source

filter FullyQualifiedName~KnnAddressedCorrection: 11 of 11 passed, 0 red; directory Tests/TestResults/q12-app-20261115g-band-knnaddressedcorrection/band.trx
filter FullyQualifiedName~DpoConvergence: 59 passed, 1 red; directory Tests/TestResults/q12-app-20261115g-band-dpoconvergence/band.trx
filter FullyQualifiedName~TeachingRegistryPersistence: 105 passed, 1 red; directory Tests/TestResults/q12-app-20261115g-band-teachingregistrypersistence/band.trx
filter FullyQualifiedName~DesignConversion: 4548 passed, 22 red, 43 skipped, total 4613, duration 12 minutes 36 seconds; directory Tests/TestResults/q12-app-20261115g-band-designconversion/band.trx
the full set of project checks was NOT run by this transfer

### Two reds not related to this transfer

red 1: DpoConvergenceGuardReadsUnscaledLossTests.NoProductionCallSiteFeedsTheGuardAnyReceiptFieldNamedLoss
cause: System.UnauthorizedAccessException, path C:\Projects\llm_mvp_core\TestResults\executor-pre-fix-temp-4d184b44393c4402b224f753e8787fc7\1b1d16f3613f4498adc6c7dcceee9e01\a4-1-preflight-default-step\candidate-payload-custody - access denied
why this is not my transfer: the check enumerates the repository tree and fails on an unreadable test-results directory from 2 September; this same red is already recorded historically in the documentation of project 18

red 2: TeachingRegistryPersistenceTests.ExecutableRestore_PublicDummyVerifierCannotMintOrEnter, Tests/TeachingRegistryPersistenceTests.cs line 609
cause: the check enumerates two public overloads of TeachingRegistryPersistence.LoadIntoRegistries and expects each to have LogicalCapabilityReplayVerificationCapability as its last parameter, while one of them has the last parameter IAnsweredDeliveryLedger<string>
why this is not my transfer: both overloads are declared in 18.CapabilityTraining/TeachingRegistryPersistence.cs on lines 685 and 704; I did not edit a single line of this file, the output-ledger parameter was published by former accepted work, and my two files mention neither TeachingRegistryPersistence nor LoadIntoRegistries (0 matches by search)
what was done: not mended, because editing existing product files and neighbouring checks is forbidden by this work order; the red is named exactly

### Twenty-two reds of the DesignConversion band and their honest connection with this transfer

total reds: 22 of 4613; 20 of them mention neither any of my new types nor my check file
two reds mention my new check class: TestSuiteBatchInventoryGuardTests.ActualRepositoryDesignConversionLiveLocalServerMethodDiagnosticBatchHasExactOneClassAndMethodMode and TestSuiteBatchInventoryGuardTests.ActualRepositoryDesignConversionDpoStorageBatchUsesClassMethodPackOverride
failure location of both: Tests/TestSuiteBatchInventoryGuardTests.cs, line 2843, method AssertNoProblems
kind of problem: new_test_class_without_strong_batch_signal - the check class got only into the remainder by the wildcard rule and has no explicit prefix FullyQualifiedName~ in tools/test-batches/batches.tsv

HONEST CONNECTION, counted from the failure message itself: the guard check lists 136 such classes. Of them 135 are FOREIGN, former classes that I did not touch; among them, in particular, the neighbouring Q12AnsweredDeliveryCorrectionTests from former accepted work, and also AdamWOptimizerStateRecoveryTests, AttentionTransposeStrideTests, VisualCriticSeesSceneGeometryTests and 131 more classes. My new class Q12ApplicationDeliveryWiringTests is the 136th row of the same list.
what this means: the guard check was red BEFORE this slice, on 135 former classes; my slice adds one row to the same list, that is, it does not create this red, but it does not leave it in its former composition either
why not corrected here: the guard check's own hint requires adding an explicit family prefix in tools/test-batches/batches.tsv, and this file is not among those allowed by this work order; this is bounded next work for the architect
what I did NOT prove: that these 22 reds existed before the slice - for that git is needed, and it is forbidden to me entirely. Something else is proven, by directly reading the failure message: 135 of the 136 rows of the list belong to classes that I did not touch, and 20 of the 22 reds mention neither any of my types nor my file

### Registration of the check class in the list of check sets

list file: tools/test-batches/batches.tsv
chosen row: order 15, set identity teaching-translation-dpo, human name "Training, translation and DPO chains outside the already taken groups"
why exactly this one: there is no row in the list that would already gather the addressed-correction family - the neighbouring KnnAddressedCorrectionTests and Q12AnsweredDeliveryCorrectionTests themselves get only into the remainder by the wildcard rule; the closest live row by subject is the common training leg, whose human description directly names "common chains"
why NOT the row "Recording of anonymised training pairs and corrections" (result-gap-training-pair-writer): it is pinned in the product by an exact list of classes, and an outside class would break its own guard check
exact added substring: |FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.Q12ApplicationDeliveryWiringTests
the neighbouring class Q12AnsweredDeliveryCorrectionTests was NOT added: it is the former debt of one hundred and thirty-five classes, and it goes as a separate work item
changed in the file: 1 line of 65; growth 90 bytes = the length of the added substring; the number of lines in the file did not change; the header, the order, the set identities and the foreign filters were not touched
fingerprint of the list file before the edit: 3112abcfb4b751bde773aa6459b7f466f6dc1938ab5873715dac0eff0d8d2f54
fingerprint of the list file after the edit: b064d09339727bc322826640a8ddb7ecbec57dfbc075191b67d89e2d1ef7c95a

### Outcome of the guard check of the set list after the edit

command: dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --results-directory Tests/TestResults/q12-app-20261115i-batchguard --logger "trx;LogFileName=batchguard.trx" --filter "FullyQualifiedName~TestSuiteBatchInventoryGuard"
results file: Tests/TestResults/q12-app-20261115i-batchguard/batchguard.trx
counters: total 60, executed 60, passed 45, failed 15
the guard check did NOT turn green
length of the list of classes without an explicit prefix: 135 (before the edit it was 136)
my class in the list: absent
the only kind of problem in all 15 failures: new_test_class_without_strong_batch_signal, 2025 rows = 135 classes x 15 failing checks
what this proves: all 135 remaining rows belong to classes that I did not touch, so these 15 reds rest on the former foreign debt, not on my slice
what this does NOT prove: that all 15 were red before the slice specifically according to the change history - such proof needs git, and git is forbidden to the executor entirely

### My own check stayed green after the edit of the list

command: dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --results-directory Tests/TestResults/q12-app-20261115i-after-registry --logger "trx;LogFileName=q12-app.trx" --filter "FullyQualifiedName~Q12ApplicationDeliveryWiring"
results file: Tests/TestResults/q12-app-20261115i-after-registry/q12-app.trx
counters: total 2, executed 2, passed 2, failed 0
Passed: `Подтверждение_первой_выдачи_через_точку_приложения_меняет_только_её_владельца` (confirmation of the first output through the application point changes only its owner)
Passed: `Две_публикации_одного_владельца_закрепляют_каждая_свой_обученный_набор` (two publications of one owner each pin their own trained set)
conclusion: the edit of the set list does not affect this check

### The limit of releasing pending lesson sets, named directly

where the candidate's record is removed: only on the fully successful path - after a successful registration of the version AND a successful pinning of the set
where it is NOT removed: refusal of the registration; refusal of the pinning; cancellation before publication; refusal of the chain between training and publication, when the writer was not called at all
why it is deliberately not removed: the candidate stays in the hands of the caller for a repeated publication; removing the record would take away this possibility and force a repeat of the native training already paid for
price of the decision: there are now not "no more records than owners", but one record for EACH unpublished candidate over the whole lifetime of the process; each holds a lesson set and, through the candidate field, the trained memory of the nearest-neighbour block
limit on the number of records: absent - no limit, no expiry, no eviction
status: an OPEN limit, not a solved task; this item changed no code, only two limit blocks were changed (the product file and the documentation section)

### Recounting the line number and the full stop in the list prefix

choice for the line number: a recount to the final file (rather than a revision note), because the number will be checked against the file in the tree
assertion about the current lesson set after the first publication: line 417 of the final check file
number at the moment of the probe itself: 413 - kept next to it as a revision note, not deleted
full stop in the list prefix: the term of my class now ends with a full stop, like the two neighbouring exact terms of the same cell; without the full stop the prefix would also capture a future class with the same beginning of its name
change in the list: 1 character, 1 line of 65, growth 1 byte, the number of lines did not change
fingerprint of the list after the full stop: f36ea74a9a144ed4ccdad7fd643a2aa9c00643ecb9495a574b65832dec3b391f

### Final runs after the limit, the full stop and the recounted number

my own check: Tests/TestResults/q12-app-20261115j-final-new/q12-app.trx; total 2, executed 2, passed 2, failed 0
Passed: `Подтверждение_первой_выдачи_через_точку_приложения_меняет_только_её_владельца` (confirmation of the first output through the application point changes only its owner)
Passed: `Две_публикации_одного_владельца_закрепляют_каждая_свой_обученный_набор` (two publications of one owner each pin their own trained set)
guard check of the list: Tests/TestResults/q12-app-20261115j-batchguard/batchguard.trx; total 60, executed 60, passed 45, failed 15
the guard check counters matched the previous run (were 60 / 45 / 15) - the full stop in the prefix changed nothing
length of the list of classes without an explicit prefix: 135, as before the full stop; my class is absent from the list
the only kind of problem: new_test_class_without_strong_batch_signal, 2025 rows = 135 classes x 15 failing checks
