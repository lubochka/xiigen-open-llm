# After P131: link the saved answer with the native payload and prove the composition of the test run

Date: 3 November 2026. A valid addressed addition after the audit P131.

Basis: core `b27783593745ffac8e74e81f917539717cd33615`, planning `9aef94e0aa02f462141ffb82331eccb96da282a5`; [audit 149](../fixes-based-on-experiments/codex-149-post131-transfer-and-experiment-audit-2026-11-03.md) and [plan 150](../fixes-based-on-experiments/codex-150-post131-addressed-repair-plan-2026-11-03.md). This is an addition to [QA46](46-qa-execution-test-repair-and-fresh-results-2026-11-03.md), [executor48](codex-48-post128-executor-verification-2026-11-03.md) and [plan 146](../fixes-based-on-experiments/codex-146-post128-addressed-repair-plan-2026-11-03.md). It refines the assignments and the acceptance. During its preparation the source, tests, passports, PRIMARY and historical results did not change; a new native run was not performed.

## 1. The live context and the limit of this work order

By the [live index](cards/00-execution-index.md#experiment-next) the results of **131 of 131** assigned experiments are recorded. This is a counter of recorded results, not 131 proven transfers or 131 successful hypotheses. Q132 is not assigned. Do not launch P127–P131 again because of historical wordings `DESIGNED_NOT_RUN` or the outdated counter in executor48.

In the [queue of transfers](../fixes-based-on-experiments/01-registry.md#executor-next) the next one remains **Q01 / 135-R01-CONCURRENCY**, then the valid order of the live queue. The correction of the filter and of the six test cases below does not close Q01: the observed CAS version, the late cancellation of Evaluate, the regular connection of the store and the restoration by another process have their own acceptance. Keep the already performed byte-writer mending b4 and R17.

Do not mix two different kinds of work:

- An assigned repair of the product/tests: a fresh build, discovery, the required tests and addressed negative controls. Regular calls inside isolated test fixtures are permitted by the boundaries of this repair.
- A repeated check of **saved** P127/P131: only reading the old data and computing new receipts; **Train = Predict = Flow = Load = 0**. No launch of PRIMARY, new training or new experiment is needed for such a check.

## 2. Three independent results

Assign `check_type` to each check in advance. The result stores three separate fields; a common green colour does not replace them.

| Field / type | What it means | Example of an admissible negative result |
|---|---|---|
| `procedure_integrity` | The needed data are present, belong to the assigned run and do not contradict each other; the verifier checked the mandatory boundaries | A damage of raw with an unchanged native payload is INVALID. An honest wrong translation with a matching raw/native is VALID |
| `scientific_result` | Measured accuracy, the difference of the arms, transfer, retention and causal control | The target answer C is not obtained, B is not better than A, H/X stayed 0/4: a negative result or NOT_PROVEN at a VALID procedure |
| `transfer_acceptance` | The assigned ordinary product path withstood its contract and the required regression | The experimental copy improved, but the test of the regular path is not executed: the acceptance stays open |

**WRONG:** require a victory of B or an exact answer C for the verifier to return exit0; after an honest miss declare the procedure spoiled. **CORRECT:** exit0 for a full consistent procedure is compatible with a negative `scientific_result` and an open `transfer_acceptance`. Scientific misses are not rewritten into right answers. Contradictory fields, skipped mandatory data and an unexecuted check do not turn into VALID.

## 3. Filter: a non-empty selection does not yet cover the known failures

In plan 146 `FullyQualifiedName~ExperimentFixes` was used. However, the file path and the namespace differ: `TranslationPairTailSignatureLearningTests` and `TranslationVerifiedRuleTagTests` lie in the folder `Tests/ExperimentFixes`, but their namespace is `LlmFromScratch.Tests`. So the former filter includes the lineage test and other classes of this family while skipping the three remaining tail tests and two positive tag controls. A run may contain tests and not check these causes of failures.

**Keep the existing family and add two classes**; a narrow replacement with only three classes reduces the earlier assigned coverage:

```text
FullyQualifiedName~ExperimentFixes|FullyQualifiedName~LlmFromScratch.Tests.TranslationPairTailSignatureLearningTests|FullyQualifiedName~LlmFromScratch.Tests.TranslationVerifiedRuleTagTests
```

The machine-readable [required-test-cases.json](../../../../experiments-v2/_audits/post131-2026-11-03/required-test-cases.json) is published next to the evidence of audit 149; the table below contains the same minimal list. These are four named historically remaining failures and two positive controls, **not a claim on their outcome on the present build**.

| ID | Full `FullyQualifiedName` | Role |
|---|---|---|
| F01 | `LlmFromScratch.Tests.TranslationPairTailSignatureLearningTests.ForeignProvenanceInTheKey_DoesNotLiftTheOrdinaryEnRuSourceFloor` | The fixture must bring the candidate to the source floor |
| F02 | `LlmFromScratch.Tests.TranslationPairTailSignatureLearningTests.VerifiedRuleTags_SurviveWhileTheProvenanceSegmentIsGone` | An outdated expected rule tag |
| F03 | `LlmFromScratch.Tests.TranslationPairTailSignatureLearningTests.ImportedCheckpoint_StoresTheLessonUnderACanonicalKeyWithoutProvenance` | An outdated expected rule tag after import |
| F04 | `LlmFromScratch.Tests.ExperimentFixes.CapabilityMaterialLineageTests.ExamContentAppearingInTrainUnderANewName_IsRejectedBeforeLearning` | A known defect of resolving the truthful source-row identity |
| C01 | `LlmFromScratch.Tests.TranslationVerifiedRuleTagTests.VerifiedPastTag_IsStoredWithTheLesson_NotThePresentTagOfTheRejectedVariant` | Positive PAST and negative rejected-side PRESENT |
| C02 | `LlmFromScratch.Tests.TranslationVerifiedRuleTagTests.VerifiedPresentTag_IsStoredWithTheLesson_NotThePastTagOfTheRejectedVariant` | Positive PRESENT and negative rejected-side PAST |

### Build, discovery and the result are linked by names

An example of PowerShell commands for **the assigned future QA** from the core root. The new folder must be absent before the start. The commands were not executed when this document was composed.

```powershell
$qaOutput = Join-Path (Get-Location) ('qa-results/post131-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $qaOutput | Out-Null
$testFilter = 'FullyQualifiedName~ExperimentFixes|FullyQualifiedName~LlmFromScratch.Tests.TranslationPairTailSignatureLearningTests|FullyQualifiedName~LlmFromScratch.Tests.TranslationVerifiedRuleTagTests'
dotnet build Tests/LlmFromScratch.Tests.csproj --configuration Release 2>&1 | Tee-Object (Join-Path $qaOutput 'build.log')
if ($LASTEXITCODE -ne 0) { throw 'BUILD_FAILED' }
dotnet test Tests/LlmFromScratch.Tests.csproj --no-build --configuration Release --list-tests --filter $testFilter 2>&1 | Tee-Object (Join-Path $qaOutput 'discovery.log')
if ($LASTEXITCODE -ne 0) { throw 'DISCOVERY_FAILED' }
```

After discovery match **all six FQN** with the really discovered names. At an omission, ambiguity or an error of discovery stop the acceptance and correct the selection; a count above zero is not a replacement of this check. After a match perform the same filter on the same build:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj --no-build --configuration Release --filter $testFilter --logger 'trx;LogFileName=post131-targeted.trx' --results-directory $qaOutput 2>&1 | Tee-Object (Join-Path $qaOutput 'test.log')
$targetedTestExit = $LASTEXITCODE
```

Keep exit, terminal and the available raw TRX regardless of the success. In the receipt for each mandatory FQN record the discovered name, `TestDefinitions/UnitTest` and `TestMethod`, the corresponding `testId`, `executionId` and the final `UnitTestResult`. Use a namespace-aware reading of XML. For these six `[Fact]` an unambiguous correspondence is required; for neighbouring parameterised tests list the real rows/IDs; do not count one method as one executed case. `Missing`, `Skipped/NotExecuted`, `Aborted` and ambiguous duplicates are not equal to `Passed`.

The receipt contains the source commit and the dirty manifest, the configuration, the command, SDK/runtime, the hashes of test/product DLL, the time, exit and the SHA256/location of the TRX. After a change of the source a new corresponding build is needed. Do not use an old DLL with a new expected. Keep all other failures of the chosen family separately; do not hide them behind the six mandatory rows.

**WRONG:** «found N > 0, errors 0, so all four causes are closed». **CORRECT:** the six expected names are linked with discovery and TRX; for each cause there is a positive path, a distinguishing negative control and an explained outcome.

## 4. Four causes require different edits

### F02/F03: correct two expected by the independent contract

In the pinned tail file lines 158 and 593 require `RULE:TENSE_PAST`. The basis of the expected value is [plan 105, §4.4](../fixes-based-on-experiments/105-late-learning-transfer-plan-2026-10-30.md), where `RULE:TENSE=PAST` is stated. `TranslationVerifiedRuleTags` normalises the body into `TENSE=PAST`; the structural builder keeps `=`. The positive C01/C02 independently require the canonical PAST/PRESENT and reject the label of the rejected variant.

**WRONG:** change the expected to the seen actual without a basis, weaken the check to `Contains("RULE:")` or return the product to underscore for the sake of a green test. **CORRECT:** in the two training/import checks bring the expected and the description to the exact `RULE:TENSE=PAST`, refer to §4.4; keep the prohibition of the opposite/rejected-side tag, the absence of `PAIR` and the restore check. Do not change automatically the pure string tests `TranslationSemanticKey.Canonicalize` that keep arbitrary tag segments byte by byte: their contract is the removal of provenance, not the normalisation of rule tags.

### F01: first prove the reaching of the candidate

The pinned fixture puts the lesson under `SVO|UNKNOWN`, but asks for `SVO|UNKNOWN|PAIR:P-FOREIGN`. The fallback keys are `SVO|PREFIX-NOT-STORED` and `SVO|STRUCTURE-NOT-STORED`. The store does an exact lookup by each key; the candidate is not found already before the threshold. The comment «the candidate is reachable» does not prove this path.

**WRONG:** remove the positive assertion, accept the fallback as evidence of the work of 0.60 or change the product threshold. **CORRECT:** the ordinary canonical positive case stores and asks for a matching key and returns `learnedAnswer`. If a direct legacy seam with `PAIR` is checked separately, put and ask for **the same raw PAIR key**, explicitly naming this seam. Do not pass off a direct construction of legacy tokens as the regular parser.

For the lesson `alpha beta omega` the query `alpha beta` gives a source overlap 2/2 = 1.0; the query `alpha beta gamma delta epsilon` 2/5 = 0.40. The second passes the cascade floor 0.35 and must be rejected by the ordinary EN_RU floor 0.60. In both cases record the found candidate and the reached stage; the wrong branch floor = 0 must differ on the second case. An early miss is not counted as a refusal of the source floor.

### F04: R128-03 stays a repair of the product

In `CapabilityMaterialLineageGuard` `rows[0]` is chosen from the matched family, then the declared `SourceRowId` is compared only with it. Truthful `s5train` and `s5test` with an identical content of one family therefore receive an early `CAPABILITY_MATERIAL_LINEAGE_CONTRADICTS_CONTENT` instead of the assigned `CAPABILITY_MATERIAL_FORBIDDEN_CONTENT_OVERLAP`. This is the already known R128-03 confirmed by the current source, not a newly measured regression.

**WRONG:** replace the expected with any refusal or delete the lawful duplicate. **CORRECT:** first match the digest/content independently, require a single family, then choose the declared ID **among the really matched rows** and take the role from the trusted chosen row. Check lawful identical Train rows with different IDs, a permutation of the trusted list, an unknown ID, a foreign content and an ambiguity of different families. A real forbidden Train/Test intersection must reach its prohibition before learning. The separate Train/Dev and Train/Test flags have a separate matrix from plan 146; this one test does not replace it.

The historical `16338 = 15615 + 628 + 95` and the targeted `36/36` belong to different published launches. The latter is confirmed by a published reconciliation of the saved TRX; the original TRX themselves are not presented to this audit in the pinned tree. It is forbidden to subtract three corrected cases from 628 and declare 625 present failures. Keep the performed BOM mending, but obtain new addressed results on the assigned build.

## 5. P131: the raw summary must be linked with the saved native output

The pinned `Program.cs:333–346` first saves `evidence/native-flow/{arm}-{id}.json`, then produces `RawRow`. `SavedEvidence.cs:131–163` checks the raw rows and computes the score from them, but does not read these native-flow files. This is **a gap of the verifier confirmed by the sources**. In the available published package all 128 raw/native rows matched at an independent repeated processing; the conclusion «4/4 on the presented negatives, without a transfer to H/X» is not refuted by this. The native execution of the strengthened verifier is still **UNRUN**.

**Before changing the gate: the compatibility of the saved package.** The old `Provenance.Verify` requires HEAD/loaded Program DLL producer; the historical HEAD is `ca2deeedea88fe909935694ff50dec49ab3de04b`; the proof includes 619 absolute input/assembly paths. The new verifier has other source/DLL. Besides, the old configuration contains 10 required gates, and the old DATA_BINDING requires SequenceEqual to the current list. So a simple rebuild with an 11th gate would reject even an honest baseline. Do not weaken the check and do not re-seal the history.

Use a versioned saved reanalysis by [150, §5.1](../fixes-based-on-experiments/codex-150-post131-addressed-repair-plan-2026-11-03.md#51-first-separate-the-provenance-of-the-producer-from-that-of-the-new-verifier): an unchanged historical producer proof/source/DLL/PDB/schema and separate current verifier source/DLL/schema/gates. The old absolute paths are mapped unambiguously onto the actual archive and are checked by the original hashes; an unknown schema, missing bytes or an ambiguous mapping are not accepted. For unavailable producer artifacts keep a concrete NOT_PROVEN of the full provenance; the available output binding/score do not become a general ACCEPTED. The Historical10 gates are validated by the old contract; the new mandatory list is set by the verifier and controls Terminal/exit. The existing `VerifyOnly` already separates InputRoot/VerificationOutputRoot and does not require a new HEAD before entering the mode; do not change the PRIMARY HEAD guard and do not create a second runner without a reason.

The positive upgrade control requires a real full archive of the old producer and a new checker build; the negative ones: a changed producer hash, an ambiguous mapping/unknown schema and the absence of the new required gate. The new checker hash is not substituted for the old host hash. The original configuration/proof/receipts are kept.

In the next assigned repair add the mandatory `procedure_integrity` gate `NATIVE_OUTPUT_BINDING`, included into the mandatory list, the receipt and the external exit. For the saved `attempt-0001/continuation-0001` 128 unique `(arm,id)` are expected: cold 8 and six full arms of 20 each. The set is derived from the passport and the data, not accepted from an arbitrary number of raw rows. Require a one-to-one match of the keys raw-writer/raw-reader and the native files; an absence, a duplicate or an extra row are not concealed.

On each key compare at least:

- native `isSuccess`, the absence of error, the full mandatory value/flowResult form and `flowResult.summary.summaryId = translation-routing-flow-P131-{arm}-{id}`; `Actual` with `value.finalHumanResult`, verdict with `value.overallVerdict`, selected flow with `value.selectedFlowId`;
- the whole dictionary `NativeMetrics` with `value.flowResult.metrics` and the warnings with `value.flowResult.warnings`;
- adapter, confidence, refusal and state version with the same native fields and by the same transformation rules by which the producer created `RawRow`;
- the success and the mandatory completeness of the native result, the belonging of the row to the panel and the already assigned binding to the state. Derived per-row files, when included into the package, also must not contradict raw/native.

Expected stays the gold set in advance; the actual answer for scoring is extracted from the linked native payload. Such a comparison checks the inner evidential link of the files and does not make the whole package unforgeable: the original run/source, hashes and provenance are still mandatory.

**Distinguishing control:** on a copy of the full honest package replace `Actual` and `NativeMetrics.translated_length` in 16 rows B.after H/X and B.restored H/X with the gold and its length; do not touch native files, state, ledger and Train. The existing source-derived raw/restore predicates admit such a consistent substitution of the summaries, creating an imaginary H/X 0/4 → 4/4. The new binding must refuse on these 16 keys. This is a result of an analysis/repeated processing of the saved data; the passage of the mutant through the real C# verifier and the external entrypoint is still required.

**WRONG:** check only the length, the set `correct`, the final table or the equality of two identically corrected raw copies. **CORRECT:** present the full positive package and its addressed damaged copy to one real verifier; keep the reached gate/reason and the external non-zero exit of the damaged package. Separately present an honest raw/native-coherent wrong answer: the procedure stays VALID; the scientific error is counted in the accuracy. Do not replace Actual with gold for the sake of passing the check.

### 5.1. A separate build and tests of the P131 checker

**`P131-CHECKER-BUILD` is part of the assigned repair, without PRIMARY.** `VerifyOnly` uses `bin/Release/net9.0/NegationExperiment.dll` and does not build it itself. The common `Tests/LlmFromScratch.Tests.csproj` from §3 does not contain the separate `P13101/Checks/Checks.csproj`. Its 14 existing checks and `Checks/Probe/.../FinalizerProbe.dll` cannot be replaced by six product FQN. The old PRIMARY requires exactly 14: do not transfer this historical limit into the new QA and do not launch PRIMARY/ResumePreparation for the sake of a build.

**Before Rebuild:** confirm the preservation of the original producer source/DLL/PDB in a separate checked archive, including the recorded dirty bytes. The current `bin` may contain the only instance of the old DLL: it is forbidden to overwrite it with a build first and find out the provenance afterwards. If the needed original bytes are missing, record an exact NOT_PROVEN; do not pass off a new build as the producer. The commands below are only for the future assigned repair, after the implementation of compatibility and binding; in this documentary session they were not executed.

From `C:/Projects/llm_mvp_core`:

```powershell
$hostP131 = Join-Path (Get-Location) 'experiments-v2/RP01-MICRO/P13101'
$qaP131 = Join-Path (Get-Location) ('qa-results/post131-checker-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $qaP131 -ErrorAction Stop | Out-Null
$checksInputsP131 = Join-Path $qaP131 'checks-build-inputs'
$hostInputsP131 = Join-Path $qaP131 'host-build-inputs'
New-Item -ItemType Directory -Path $checksInputsP131,$hostInputsP131 -ErrorAction Stop | Out-Null
$buildEvidenceP131 = Join-Path $hostP131 'BuildEvidence.targets'
dotnet build "$hostP131/Checks/Checks.csproj" -c Release -t:Rebuild --nologo -v:minimal --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false "-p:CustomAfterMicrosoftCommonTargets=$buildEvidenceP131" "-p:P131EvidenceRoot=$checksInputsP131" 2>&1 | Tee-Object "$qaP131/checks-build.log"
if ($LASTEXITCODE -ne 0) { throw 'P131_CHECKS_BUILD_FAILED' }
dotnet build "$hostP131/Experiment.csproj" -c Release -t:Rebuild --nologo -v:minimal --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false "-p:CustomAfterMicrosoftCommonTargets=$buildEvidenceP131" "-p:P131EvidenceRoot=$hostInputsP131" 2>&1 | Tee-Object "$qaP131/host-build.log"
if ($LASTEXITCODE -ne 0) { throw 'P131_HOST_BUILD_FAILED' }
dotnet test "$hostP131/Checks/Checks.csproj" -c Release --no-build --no-restore --list-tests 2>&1 | Tee-Object "$qaP131/checks-discovery.log"
if ($LASTEXITCODE -ne 0) { throw 'P131_CHECKS_DISCOVERY_FAILED' }
```

Before the next block match discovery with each name below and all cases added in this repair. The prefix of each name is **`P131Checks.MeasurementChecks.`**. This is a list of the existing `[Fact]` by the source, not a discovery performed now:

```text
GoldIndependentOfActual
RequiredIdsExact
RefusalIsNotCorrectTranslation
NegationPolarityWholeToken
ConfidenceMustBeFinite
StateAndAssemblyIdentityRequired
MissingReaderReceiptFailsTerminal
SuccessfulBuildDoesNotMeanSuccessfulRun
FullCheckpointHonestFixtureAccepted
TopicOnlyMutationRejected
KnnPayloadWithRehashedIdentityRejected
ProvenanceMultiplicityMutationRejected
MissingExpectedCheckpointRejected
ControlFailureReachesTerminal
```

Do not set a filter that excludes new classes: here the whole small `Checks.csproj` is executed. 14 is the kept minimum, not the required exact number after the repair. Missing/Skipped/Aborted/duplicate is not PASS. At a mismatch correct discovery/the inclusion of the sources before acceptance. New mandatory binding/migration checks require their own distinguishing cases; the presence of the old 14 by itself does not cover them.

```powershell
$previousCheckRootP131 = $env:P131_CHECK_OUTPUT_ROOT
$previousDeadlineP131 = $env:P131_DEADLINE_UTC
try {
    $env:P131_CHECK_OUTPUT_ROOT = Join-Path $qaP131 'checks-artifacts'
    $env:P131_DEADLINE_UTC = [DateTimeOffset]::UtcNow.AddMinutes(2).ToString('O')
    dotnet test "$hostP131/Checks/Checks.csproj" -c Release --no-build --no-restore --logger 'trx;LogFileName=p131-checks.trx' --results-directory $qaP131 2>&1 | Tee-Object "$qaP131/checks-test.log"
    $checksExitP131 = $LASTEXITCODE
} finally {
    $env:P131_CHECK_OUTPUT_ROOT = $previousCheckRootP131
    $env:P131_DEADLINE_UTC = $previousDeadlineP131
}
```

Keep the real `$checksExitP131`, the full log and TRX even at a refusal. Two minutes are the existing limit of the artificial child checks of the finalizer, not a new training budget. Compare the required FQN with TestDefinitions/UnitTestResult by §3; record source/dirty/compiler inputs and the hashes of Checks/Probe/NegationExperiment DLL/PDB. A build or discovery failure does not turn into a test red and does not permit a launch of the old DLL.

### Exact absolute paths before the saved-only call

Launch the preparation from the actual root of the checkout. The native child changes WorkingDirectory to hostRoot, so both arguments must be absolute before Invoke-Bounded. The named output below refers only to the first honest check and must be absent; do not overwrite an existing result.

```powershell
$repoRootP131 = (Get-Location).ProviderPath
$runnerP131 = (Resolve-Path -LiteralPath (Join-Path $repoRootP131 'experiments-v2/RP01-MICRO/P13101/Run-Experiment.ps1')).ProviderPath
$inputRootP131 = (Resolve-Path -LiteralPath (Join-Path $repoRootP131 'experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/evidence')).ProviderPath
$verificationParentP131 = [IO.Path]::GetFullPath((Join-Path $repoRootP131 'experiments-v2/_verifications/P131'))
[void][IO.Directory]::CreateDirectory($verificationParentP131)
$verificationOutputRootP131 = Join-Path $verificationParentP131 'postq003-honest-before'
if ((Test-Path -LiteralPath $verificationOutputRootP131) -or (Test-Path -LiteralPath ($verificationOutputRootP131 + '.process'))) { throw 'Verification output or process receipt already exists; preserve it.' }
```

After implementing and checking these layers use the existing `pwsh -NoProfile -File $runnerP131 -Mode VerifyOnly -InputRoot $inputRootP131 -VerificationOutputRoot $verificationOutputRootP131` for honest/mutant/honest from §5, with separate output and terminal. This is the form of the existing interface after the preparation of the absolute paths above. InputRoot is exactly evidence, not the parent attempt. producer_archive_root is assigned separately by the authentic original bytes; the output does not lie inside input/archive. The mutant and the second honest need their own absolute inputs/new outputs. Parent continuation without /evidence is a mandatory layout-negative with a nonzero exit without the model. Each actual input and the addressed corruption are assigned by §5; the additional arguments of the archive mapping are determined by the implemented `VerifySavedProducer`, which does not exist yet. Do not publish a command to a non-existent API as already executable. Old14 check the meter/Terminal; a full-fledged outer process additionally proves the new binding, the transition of the schemas and the exit. These are different levels of acceptance.

## 6. P127: the consistency of the answer and the accuracy of the changed assignment are different checks

The pinned `LabelSensitivityHolds` (`Program.cs:1111–1125`) checks only `B.AnswerRoute != C.AnswerRoute` on p1/p2. `BuildFinalizer` checks the presence of two known steps and the total size of the graph trace, but does not link each label with its ordered payload. `TrainArm` (`570–578`) sets the changed targets explicitly. So the words «the answer changed» are insufficient for a check of the assigned change of the lesson. This is a source-derived gap; the native check of the future correction is **UNRUN**.

The check of **integrity** links the fields of one answer: `AnswerRoute` ↔ `AnswerSteps` ↔ the edges and the journal of the really executed graph. In this experiment the dictionary is exact: `review-first` → `[review, implement]`, `build-first` → `[implement, review]`; the card's `implement-first` corresponds to the DTO `build-first`. Do not turn an unknown label into `build-first` by the default branch; keep the unknownness/error explicitly. For the saved A/B graphs link the record by `(Arm, CaseId)` with that very answer; check the order, edges, journal and the consistency of the recorded derived fields. There is no graph C in the passport: do not attribute an A/B trace to it and do not call a new graph for the sake of a saved-data check.

The check of **the scientific causal control** separately compares the result of C with the assigned target:

| Changed row | Assigned C target | Required ordered payload for an exact match |
|---|---|---|
| p1 | `build-first` | `[implement, review]` |
| p2 | `review-first` | `[review, implement]` |

This reference is taken from the assignment of C before the comparison with the actual. It is not equal to the original `GoldSteps` of B; it is forbidden to rewrite unnoticed the historical `StepsCorrect` that measured the accuracy relative to the original assignment. A new field, for example `assigned_target_match`, is distinctly separated from the original accuracy. A match of C with B or another **internally consistent** wrong answer means a negative/NOT_PROVEN causal control at a VALID procedure, not INVALID evidence and not a mandatory non-zero exit.

**A concrete reclassification of the old gate:** in `BuildFinalizer` remove the scientific `mandatory["label_sensitive_c_holds"] = LabelSensitivityHolds(...)` from the procedural all-pass and record it/the exact `assigned_target_match` as a scientific observation. One cannot simply replace the label inequality with the exact C-target inside the same mandatory: this would again make an honest scientific minus INVALID. Integrity contains the consistency of the DTO itself and the link with the really saved producer/trace. Do not overwrite the historical status with nine checks; the new receipt names its schema and a new list of procedural checks. A control with a consistent real C=B must keep integrity VALID at scientific false; a separate addressed corruption of evidence must give a non-zero exit.

**Also remove the indirect dependencies from the procedural all-pass.** `CSubstitutedByBControl` computes `control_passed = honestHolds && !substitutedHolds`, and `BuildFinalizer` includes it as `c_substituted_by_b_control_passed`. Therefore removing one `label_sensitive_c_holds` is not enough: a real C=B would still be rejected indirectly. `CorruptedReceiptControl` similarly requires `honestVerdict.OrderCorrect` for the real B/e1, that is a win of the learner relative to the gold, through `corrupted_receipt_control_passed`.

Rework both control paths together with the finalizer: the positive integrity control accepts any full consistent actual, including a scientifically wrong one; the negative one changes route/steps or the recorded producer/trace at unchanged other premises. For an answer of two different nodes check the exact set and order by the DTO contract; the same name twice is not a full payload. Keep the former C→B label-sensitivity observation in the scientific diagnostics, do not use its truth directly or through a helper as an obligation of the success of the learner. If a unit control of the gold scoring function is needed, use a separately marked synthetic positive/negative fixture of the scorer itself; its success is not a scientific result of B/C and is not mixed into the historical raw.

In the files of the repair indicate explicitly also `CSubstitutedByBControl` and `CorruptedReceiptControl`. The check after the edit must pass **the whole** new finalizer, and not only the new predicate: a consistent real C=B and a consistent scientifically wrong B/e1 keep procedure VALID; a break of route/steps/producer/trace gives INVALID/a non-zero outer exit. There are no new fit/Predict/graph-node calls for these saved/validator controls; the historical results and the nine checks are not overwritten.

**Distinguishing controls:** (1) keep `C.AnswerRoute` but substitute `C.AnswerSteps` with the order of B: the separate fields have an admissible form, their combination is impossible by the given DTO; integrity refuses; (2) change only the journal of the saved A/B graph with an unchanged answer: the binding must refuse; (3) present a full explicitly synthetic consistent package with C=B and a wrong B/e1: validator integrity VALID, scientific false. Do not call a change of the historical raw «an honest wrong answer». Check the whole finalizer and the external exit, keeping stage/reason. Do not require a scientific victory of B/C for exit0.

**The completeness of P127 (`P127-SAVED-KEYS`).** For each chosen historical attempt separately require 68 unique `(Arm, CaseId)` in `metrics.reads`: `{A,B,A-perm,B-perm} × {u1…u8,p1,p2,e1…e4,h1,h2}` (64) and `C × {p1,p2,h1,h2}` (4). Do not merge two attempts into one set. Graphs: exactly `{A,B} × {e1…e4,h1,h2}` — 12 keys. Cold observations and control receipts are counted separately. Check the exact sets, the multiplicity and the mandatory fields before `All()` and scoring: empty, missing, extra, duplicate and a damaged payload `A-perm/B-perm` are different negative cases. The counters 36+32 and 12 do not prove the presence of the rows. `BuildFinalizer` must also accept permutation records; the former `armA.Concat(armB).Concat(armC)` skipped them.

**The limit of the primary source of P127.** `ReadOutcome` is formed from the native answer in `Program.cs:697–724`, then saved in `metrics.reads` (`459–482`). There is no separate P131-like `native-flow` for each row. The check of the unchangedness of the published bytes, the DTO and the available A/B graph trace establishes the internal consistency of the available evidence; it does not create a second independent record of the answer and does not prove the full historical runtime. Mark the missing native payload `NOT_RECORDED`; do not call the model and do not manufacture an "original" from the summary. Report the result and the limit of the provenance separately.

**The mandatory external authority after Q003 (`P127-HISTORICAL-OUTPUT-AUTHORITY`).** The concrete set is the [15-file manifest](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-p127-trusted-historical-output-manifest.json), source commit `7ce6b14ca7bb353ed5f57179f0561053496d36ae`. Pinned: `manifest_commit=f3b64f87159193c2897092d6e571b2b65e3b75c4`, SHA256 manifest `f9bdd1692c8504695a57ec7eab269f22f77732dee67fbc795370cbb5714cacc4`; `results_commit=7ce6b14ca7bb353ed5f57179f0561053496d36ae`. Read the manifest from this commit outside the changeable input_root; do not take its authority from the checked copy. Check the exact result files of the chosen attempt by Git blob/SHA256/bytes; `build-identity` and the inventory before/after do not prove the historical origin of the outputs. A consistent substitution of route+steps+graph+summary+local hashes under the former attempt must give nonzero by the external authority. A full synthetic fixture has a separate identity/test mode and does not become a historical launch. The truth of the conclusions of the old report does not follow from authentic bytes; the corrections 153 are kept. The implementation and the native outer acceptance stay UNRUN until the execution of 155§5.

**Three different controls (`SYNTHETIC-IS-NOT-HISTORICAL`).** (1) The unchanged real package is checked with its actual answers, including those wrong by the gold. (2) A copy of the historical package with changed route+steps under the former identity/proof is damaged evidence, even if the DTO is internally consistent; such a copy does not become a VALID historical launch. (3) For the scenario "a real C=B or a wrong B/e1", in the absence of such a saved launch, the author of the repair creates an explicitly synthetic **full** fixture validator/finalizer with its own synthetic identity, all assigned records and consistent A/B traces; it does not add a C trace. It passes the same finalizer and outer exit, but only in an explicitly separated mode of testing the validator, and does not get, at any time, into the scientific metrics or accepted historical runs. This is a check of the logic of the checker without Train/Predict/graph, not a new learning experiment. A unit test of one scorer does not replace this control; if a full fixture cannot be obtained, leave the acceptance open, do not fake a producer proof.

## 7. The output of the repeated check and the mandatory evidence

Name `input_root` of the old package and the new, previously absent `verification_output_root`. The historical raw/native/metrics/status/validation/terminal are read without writing. Keep the inventory and the SHA256 of all input files before and after; output new reports only into a new folder, with a reference to the original run and source. Do not overwrite even the former receipt of the repeated check.

Until a safe read-only mode appears, the PRIMARY runner or a command that writes validation into the old root must not be called. Do not pass off a pseudo-command of the future verifier as an existing one. The real acceptance requires: positive package → real verifier process → external consumer of exit; one addressed corruption → the same path → the needed refusal. The summary contains `Train/Predict/Flow/Load = 0`, the real commands and the native execution status. Python/source-derived model is useful for localising the gap, but does not become a proof of an executed C# control flow.

Before a new assigned repair apply the [main stack 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) and the skills from executor48. In `skill_load_status` state honestly the canonical agent ID, the read sources/versions and the application: code examination, the path to the consumer; QA/integration, the reaching of the boundary; test triage/bug-to-tests, the cause and the distinguishing control; prompt patch, the own WRONG/CORRECT; human communication, the effect and the limit of the proof in Russian. The full stack is not replaced by this short table and is not considered read by a hash.

## 8. A short prompt for the assigned executor

> Take one assigned remainder from the live queue: now 131/131 results are recorded, the next transfer is Q01; Q132 and a repeat of PRIMARY are not assigned. Read the main stack 120 and executor49, record skill_load_status. Keep b4/R17 and the historical results. For QA use the OR filter from §3, keeping ExperimentFixes; link the four FQN failures and two positive controls from the manifest with discovery and the raw TRX of the same fresh build. A non-empty list and Failed=0 without these names are not an acceptance. Separate F02/F03 wrong expected by plan 105, F01 unreachable fixture and F04 known lineage defect; do not fit the expected to the actual and do not weaken the refusal. For saved P131 first keep the original archive, implement the separation of the historical producer identity/schema/10 gates and the current verifier identity/gates and the new binding; after the last source edit perform §5.1 (Checks/Probe+host, 14requiredFQN+new cases, discovery/TRX), then VerifyOnly. Any further source edit requires a corresponding new build/check; keep archive bytes/proof and the existing VerifyOnly; leave the absence of originals NOT_PROVEN. Then compare raw with the native payload; for P127 require 68 reads and 12graph keys per attempt, including the permutation arms; link route/steps/the available trace and count separately the exact assigned C targets. There is no second native payload of P127. Do not count the historical mutant as an honest negative answer; a full synthetic fixture of the whole finalizer has a separate identity and does not become a scientific result. An honest wrong answer is scientific data; contradictory records are an integrity failure. Do not require a victory of B/C for exit0. The full baseline and one addressed corruption go through the same real verifier and external exit. Saved reanalysis: Train/Predict/Flow/Load=0, a separate new output, the old input hash before/after is identical. In the report separately procedure_integrity, scientific_result, transfer_acceptance, the really executed native checks and UNRUN. Limit the changes to the assigned repair; the parent checks and publishes the result.

