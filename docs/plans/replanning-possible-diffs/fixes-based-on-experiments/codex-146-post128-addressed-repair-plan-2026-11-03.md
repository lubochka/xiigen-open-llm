# Addressed repair after P128: recipient, check, result

### Q01. What a separate process read · week 9–15 November

**Good example.** In the saved receipt of the reader process, one load call and one ordinary call gave `He deleted the file`. The identity of the restored candidate and the SHA-256 match those named in the parent record. Such a reading confirms the restoration of the answer precisely from this file. [Reader's answer](../../../../qa-results/q01-concurrency-00c182ac166e458eb175df33563c60f5/composition-fresh-832a8b797d514a34a89af22bfc3e687c/fresh-process/reader-receipt.json).

**Bad example.** Calling the fields `source_derived_structured_train_calls` and `source_derived_unit_lesson_calls` counters of training performed in the reader process. They are obtained from the original path of the parent. A full repetition of training to check the reading is not required.

**Status of 4 November:** R128-01/Q01 is accepted on the basis of the [saved acceptance 29/29](../../../../qa-results/q01-concurrency-2026-11-04-20261104091631764/codex-report.md); do not hand out the old list of its three remainders as a new repair. R128-02/03 and the other owners have their own separate statuses. Apply [161](codex-161-postq011-executor-context-repair-2026-11-04.md): the real caller, an independent expected, the saved first refusal, the full required test set and an explicit phase. This record keeps the slice of 4 November; the current transition is taken from the [registry](01-registry.md#executor-next).

<!-- CODEX-POST131-AUDIT:START -->
## Addressed delta after P131

[149](codex-149-post131-transfer-and-experiment-audit-2026-11-03.md) · [150](codex-150-post131-addressed-repair-plan-2026-11-03.md) · [49](../experimets/codex-49-post131-output-binding-and-test-coverage-2026-11-03.md) clarify precisely the existing R128-03/04/06 and the related cards. The incomplete filter in R128-06 is changed, the causes of three tail failures and the mandatory binding of the required FQN to discovery/TRX are named. For P131 a check of raw/native was added, for P127 route/steps and a separate scientific C-target control. Q130 is already RESULT_RECORDED; 131/131 experiments are recorded. There is no new PRIMARY and no new queue. The historical source145/146 is kept; code corrections and native acceptance are not declared done by this documentary update.
<!-- CODEX-POST131-AUDIT:END -->

**The current reconciliation after abf83ee797b:** apply [48](../experimets/codex-48-post128-executor-verification-2026-11-03.md) together with this plan. Q129 is already RESULT_RECORDED and its Say-only is corrected; four helper pairs are accepted on the basis of the saved result, a new PRIMARY is not assigned. Open are the negative verifier→external entrypoint and separate input/output for a safe repeated check. The old data of 145/147 keep their source pin. The published reconciliation of the targeted TRX for b4 is in the [handover reconciliation](evidence/2026-11-03-handover-test-reconciliation.md); this is not acceptance of the remaining boundaries of Q01. Skills by stage, dedicated WRONG/CORRECT examples and the types of result are defined in 48.

Date: 3 November 2026. Ground: [audit 145](codex-145-post128-transfer-and-experiment-audit-2026-11-03.md), source `f8784df037b59cf878889eef4d0956f5d0c985e7`, planning `5df24354aa803f7ed5dd3bac48146466e2feb189`. This is a clarification of existing works, not a new queue of runs. The product and the primary results do not change in this stage.

## The order

The ID assigned by the user has priority. If the whole transfer queue is assigned without another ID: **Q01/135-R01-CONCURRENCY (+R17) → Q02 → Q03 → Q06** according to the [registry](01-registry.md#executor-next). Q04 is suspended, Q05 waits for it. The R128 designations below are sections of this plan; they do not replace the stable registry IDs.

| Section | Existing owner | What must become observable | Dependency |
|---|---|---|---|
| R128-01 | Q01/135-R01-CONCURRENCY +R17 | A real candidate file is confirmed, a conflict and a cancellation do not change the winner | The first remainder of the queue |
| R128-02 | T121-OWNER/BINDING/SHARING | The permission refers to the actual recipient on all constructors | Project binding; do not appropriate the separate T121-PERMIT |
| R128-03 | P112 / transfer of the material check | Two lawful identical rows do not lose their IDs; the selective policy is respected | First the row resolver, then the policy matrix |
| R128-04 | P128 / PHRASE-COVERAGE-CAP-01 | Bytes→state→answer→finalizer→exit form a verifiable chain | Saved package; without a new PRIMARY |
| R128-05 | P126 / SAVED-STATE-PANEL-LEARNED-02; Q03 through the common finalizer | A qualification refusal/a missing restore do not turn into DONE | The saved 16 arms; without another 14 updates |
| R128-06 | Transfer QA / contract 46 | Fresh Release discovery/build/tests are linked to the source and do not change historical artifacts | After a change of the corresponding source, not after one report |
| R128-07 | Q02/pair provenance; the former R125-04…12 | The other particular checks already found are completed under the existing cards | The former 143 remains in force in its unchanged part |

## Common principle of acceptance

For each mandatory property name **producer → actual object/bytes → consumer → checking predicate → overall result → external exit**. A single record of a field is not enough. The full honest set passes first; exactly one deliberate corruption must pass the other preconditions, reach the same checker and get a refusal for the right reason. An empty set must not pass through `All()` instead of a check of the completeness of IDs/multiplicity.

Three independent conclusions: `execution_validity` (the procedure was followed), `hypothesis_result` (which delta the factor showed), `transfer_acceptance` (the working product was checked). An honest absence of a win of B allows the first conclusion and a negative second one; it does not allow an invented product improvement. A mandatory procedural false/missing/unknown cannot be accompanied by overall readiness.

<a id="r128-01"></a>
## R128-01. Saving the candidate, CAS and late cancellation


**The current boundary of 16 November:** the former scope of Q01 is accepted on the basis of 29/29. CAS, the late cancellation and the assignment of the candidate store below describe the historical task and are not assigned again. The separate reading of the saved candidate is also kept.

<a id="q01-cache-continuation"></a>
### Small remainder: the cache after training and a refused write

In the public `TatoebaPilotLoopRunner.RunAsync` with an explicitly passed `Cache` the mutable machine stays in the cache with the old loop cursor until a successful Save. If training has already changed it and the write was refused, a cache hit for the former file can return an inconsistent pair. The default `Cache=null` and the current CLI are not declared broken by this conclusion. [Trace and limits](audits/2026-11-16/six-week-transfer-continuation/08-state-and-context-transfer-findings.md#cache-continuation).

Before **each actual non-empty** `TrainRowsAsync` remove the entry of the path from the passed cache (rollover, replay, promotion; fresh may use the same helper). After a successful Save the existing code again stores a consistent pair. A reset once at the initial load is not enough: intermediate Saves fill the cache again. A new store, a checkpoint format and a repetition of the CAS repair are not needed.

The minimal acceptance is one existing runner/cache fixture, one small batch, one controlled refused write, a repeated entry from the former durable checkpoint and a successful continuation. A changed machine with an old cursor must not be issued; the former answer and the belonging of the new row to the saved model are checked by an ordinary reading. The training and the consumer are real; only the refused write is controlled. Without a full Tatoeba run, a crash matrix or a bit-by-bit comparison of weights.

**25 November 2026, addressed transfer by the executor.** All four calls of the common `TrainRowsAsync` pass the cache and the path; after the non-empty material is prepared, directly before training, the entry is removed from the cache. A successful Save stores the consistent pair again. The new real scenario on the original helper failed on the return of the cache entry after the refused save (1/1). On the corrected code and a fresh Release build the whole assigned class passed: 5/5, skipped 0. In the new scenario: one row each of the old and the new source, a refused replacement of the test file, a repeated opening of the old cursor, a successful continuation and four ordinary answers; three training calls of one row each. The first run after the repair revealed an error in an additional test comparison of local counters of different instances; the reconciliation of the saved version was corrected, the original distinguishing assertion was kept. [Commands, both failures, the final TRX and limits](../../../../qa-results/q01-cache-continuation-20261125T155600Z-799bb635/receipt.md). This is an addressed check of the cache remainder, not a new acceptance of CAS, a full Tatoeba run or an evaluation of generalisation.

**The historical description of R128-01 below is kept as the source of the accepted repair. It does not reassign the current queue.**

**Address:** `27.TranslationDomain/TranslationLostCandidateArtifact.cs` (`HashOfText`, both `WriteAtomically`, `Save`), `TranslationMachine.cs` (`TryPublishVersion`, `PersistLostCandidate`, `EvaluateAtVersionAsync`), `TatoebaPilotLoopRunner.cs` and the actual composition of the full runner. The existing staging/store is kept.

1. **Already done in [b4af9eef](https://github.com/lubochka/llm_mvp_core/commit/b4af9eef70f52020e3b10558fe86287dfb054023):** a single `Utf8BytesOf` without BOM is used by HashOfText and both writers; the readback is kept. Do not implement this edit again. In a later repair keep the common sync/async contract and the actual check of the written bytes; do not replace the hash that was read with the expected one.
2. Keep in the CAS result the version it observed, together with success/failure. A later reading of CurrentVersion is not the source of the winner of a concrete conflict.
3. Between `BeforeMeasuredAccuracyPublishBarrier` and the publication re-read the cancellation token. The refusal does not change the version, quality/history and returns CANCELLED according to the contract. Do not remove the already existing late-cancel training check.
4. Connect the durable candidate store into the really assigned ordinary composition for a new and a restored instance. Name an explicit absence of the store as a separate state, do not promise a locator that does not exist. Do not save the winning state through the ordinary Save instead of its own staged candidate.

**Acceptance of the remaining scope:** b4 reports 36/36 targeted Release and the closure of the former triple of refusals without changing assertions; the rawTRX of this message is not available to the auditor. Checks of CAS/lateEvaluate/ordinarycomposition/another process are still being added in a targeted way. After their implementation the existing `TranslationLostCandidateArtifactTests`, `TranslationWriterConflictAcceptanceTests`, `TranslationStateVersionLostUpdateTests` are first discovered and executed in Release. A real store writes a file; the hash of the read bytes equals the locator; another process restores precisely the losing lesson without Train. Two writers and a subsequent third distinguish the CAS winner and the current version. Late-cancel Evaluate is checked after the barrier. The ordinary composition is also reached: a direct unit test of the store does not replace it. Sync/async are controlled separately, including Russian text and the absence of truncation of the long version. File errors have their own refusal and are not hushed up.

**Completion:** the original triple `CANDIDATE_PERSISTENCE_FAILED` is already removed in b4 according to the published targeted receipt; keep expected STATE_VERSION_CHANGED/CANCELLED. Q01 is closed after the remaining CAS/lateEvaluate/ordinary-store/fresh-process checks, not only on the basis of 36/36. Changing an assertion is admissible only on an independent change of the contract; this is not such a case. Do not delete saved candidate files for the sake of a green status.

<a id="r128-02"></a>
## R128-02. One owner — a concrete set of mutable objects

**Address:** `11.DPO/DpoTrainer.cs`, `DpoMutationAdmissionCapability.cs`, `DpoMutationOwnerLedger.cs`, `14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs`; both public/internal entries of the trainer and the real issuer. Keep the existing reference-separation/binding checks.

The trusted side permits project→recipient/generation. The content checkpoint hash is stored separately from the identity of the mutable Parameter/Data. The scope of the ledger corresponds to the scope of ownership; a new capability does not create an empty independent history for an already occupied recipient. The project owner cannot vanish in the ordinary Issue or in the public admitted constructor with recipient=null. If a lawful legacy/shared path is foreseen, it is named and checked in its own contract, not passed accidentally through null.

**Minimal distinguishing matrix:**

| Input | Expectation |
|---|---|
| A with its own real recipientA, two consecutive steps | Both allowed |
| Two recipients from identical checkpoint bytes/keys; capabilityA presented to B | Refusal before weights/optimizer/RNG/counters/files |
| A new capability of owner B over recipientA that already belongs to A | Refusal; over its own B, success |
| The real issuer does not know the owner in a project operation | Named refusal before mutation |
| A capability with ownerA passed through the public admitted constructor without a project recipient | The project operation does not get a silent freedom to choose B |
| A lawful shared/legacy entry | A positive control under an explicitly named contract, not a blanket ban |

Execute a real optimizer step on isolated small fixtures, compare the actual references/states and results. Invented different strings `ref-alpha/ref-beta` and one manually created ledger do not reproduce the found bypass. Do not repeat the scientific PRIMARY P121 with 2 updates. The historical wording, cancelled by the protocol of 15.11.2026: the decision about external admission by the signature/name of the assembly T121-PERMIT remains separate. The current verdict under the protocol of 15.11.2026, confirmed on 22.11.2026: the binding of the right to change to the issued capability and to the verified recipient instead of comparing the assembly name, together with the reconciliation of the owner with the actually changed bytes at the boundary of the change, is chosen by the architect, and it does not go to the owner; only the variant with a private assembly signing key remains separate and belongs to the owner.

<a id="r128-03"></a>
## R128-03. Keep the SourceRowId and execute precisely the specified policy

**Address:** `18.CapabilityTraining/CapabilityMaterialLineageGuard.cs`, `CapabilityEvaluationMaterial.cs`, `Tests/ExperimentFixes/CapabilityMaterialLineageTests.cs`. This is a product defect of a false refusal, not a proven leak.

**Resolver:** independent exact digest → if there is no exact match, the permitted normalized fallback → the single trusted family → claimed ID inside the found set → trusted role/family. Do not return `rows[0]`, do not sort the list for the sake of the same first one, do not forbid lawful repeated Train bytes retroactively. The presented ID does not cancel the check of the actual content and of ambiguity between families.

**Positive controls:** two different Train IDs of one family with identical Content and an independent Test pass with Checked3/Train2/Test1; `SelectTrainingRows` keeps both IDs and the actual order. Feeding only the second actual does not depend on the order of SourceRows. An analogous permitted normalized case checks the fallback.

**Negative:** the existing `ExamContentAppearingInTrainUnderANewName_IsRejectedBeforeLearning` reaches FORBIDDEN_CONTENT_OVERLAP; an unknown ID, the ID of a row with a different text and several families on one digest are still rejected. First correct the cause of the premature refusal, then run the intended overlap without weakening expected.

**Policy:** take Dev and Test into account separately. Four combinations `(ForbidTrainTest, ForbidTrainDev)=(0,0),(1,0),(0,1),(1,1)` separately for family and content; exact and normalized obey the same content flags. Different Train/Dev texts of one family allow checking family independently of the resolver. All-true stays strict. `RefuseHeldOutContentInConsumedMaterial` inside Admit has a separate guarantee; do not weaken it with this edit without a separate change of the contract.

**Completion:** native tests prove the permitted positive case and the named negative one; the saved Python projection serves as a reproducible explanation, not as a replacement of the C# acceptance.

<a id="r128-04"></a>
## R128-04. The restoration of P128 and decisions from its results

**Address:** `experiments-v2/RP01-MICRO/P12801/Program.cs` (`RunChild`, Snapshot/StableState, sensitivity, the common Problems/finalizer), `Run-Experiment.ps1`. The input is the existing `results-01`, an independent bundle and the producer's snapshot. Do not overwrite the historical attempt; a new verification folder with a pointer to its hash.

1. Before Load, reconcile the mandatory files/bytes/size/SHA against the immutable bundle, including the phrase order. After Load, compare the full stable state with an independent producer snapshot and the consistently significant order/namespace/direction/lineage. If a timestamp is excluded, the exclusion is named before the check.
2. Compare by keys and multiplicity of all required row IDs, exact/phrase/KNN contents, then the ordinary outputs and the copied composer. A reproducible negative test first reaches this same comparer through the real Load; a parse failure before it does not close the state check. A separate pre-load hash mutant must refuse precisely before Load.
3. Include `fresh_load_state_matches`, `fresh_load_consumer_matches`, `fresh_load_composer_matches` and the results of the three sensitive interventions into the overall result. Each full honest package passes; a replacement of one child answer, a vanished row, an unchanged answer after removing/replacing memory make the same finalizer refuse. A new PRIMARY/Train is not required; where an already saved output is used, mark it as reanalysis, not as a fresh model call.
4. Reconcile the Producer/child status with the external exit. Small auxiliary processes with the codes 0/9 close the four combinations; only 0/0 is admissible. A missing child/checkpoint is a refusal, not a success with a warning. Do not run the scientific program to check the wrapper.

**Neighbouring address, history and current remainder:** in b4 P12901/Run-Experiment.ps1 repeated Say-only; in abf83ee797b this was corrected through Get-CombinedExit and exit. The saved four pairs refer to the helper producer/child; the verifier has a separate third exit. In a future assigned QA check 0/0/9 and a really damaged package through the verifier process and the same external consumer, without PRIMARY. Before the repeated saved check, separate the immutable input from the new output: the present verifier writes validation.json into Evidence.Root. Keep the historical results and measurements of Q129.

**Transfer limit:** the copy cap256/2048 shows 1/2→2/2, the ordinary current DP planner is already 2/2. This repair improves the check of the proof and does not assign an increase of the cap in another algorithm. Acceptance of a new product algorithm is possible only with a separately proven defect of the current consumer. The scientific budget 1 batch/29 lessons/64 Flow/17 composer is kept; 2 live reference calls are counted separately.

<a id="r128-05"></a>
## R128-05. P126: completion by execution, not by assignment

**Address:** `P12601/Pnl0407L2Bridge.cs`, `Program.cs`, `Run-Experiment.ps1`; general application to P119/P123 and Q03. The return of the bridge contains terminal/the actual updates/checkpoints; Main returns its outcome, the wrapper reconciles all assigned arms and restores. `continue` on a missing mandatory checkpoint does not close the experiment.

**Controls without training:** an honest saved full package; a qualification refusal; an arm result with a refusal at process exit0; one missing checkpoint; a failure of the reader; a missing mandatory arm; an external non-zero exit. The positive and the negative copies go through the same finalizer. DONE counts the observed arms/updates, not `arms_planned`/`assigned_updates_total`.

Keep the 16 executed arm results and the 28 updates of the two attempts. Do not change the original scientific conclusion: 66/66 and 46/46 were already there before training, the margin grew, the final weights and RNG in A/B are equal. A check of the current ProjectReference/DLL in a future product transfer is mandatory; the October HintPath does not replace it. New training for repairing a report or an exit code is not assigned.

<a id="r128-06"></a>
## R128-06. Fresh native QA and stable results

The environment of this audit does not contain dotnet/pwsh. The following commands are **a task for a working .NET9/PowerShell7 host**, not a receipt of a run performed here. Contract [46](../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md) permits building, diagnostics and a justified repair of tests within the assigned work. A new general request for permission for tests is not needed.

1. Obtain a full checkout of the final source SHA, the dependency graph and the planned LFS artifacts. Record the source tree plus a dirty content manifest, SDK/runtime, the configuration and the actual assembly SHA. Do not turn a partial source download or an old DLL into a full build.
2. Each run gets its own directory `scratchpad/qa/<unique-run-id>`; before creating it, prove that the directory did not exist. Direct the test artifacts there through the real supported paths/injection. If the test code writes into tracked `artifacts/`, correct this seam or run in a separate disposable checkout, keeping the diff. An ordinary deletion of a log does not mend the source of contamination. Historical baseline files are read-only; an update of expected is an explicit separate reviewed delta.
3. Perform build, discovery, targeted tests and the assigned sufficient regression in **Release**. The filter below keeps the existing family and explicitly adds two classes with another namespace. Before the run reconcile all six required FQN from 49 with discovery; after the run with the actual TRX TestDefinitions/UnitTestResult. A non-zero total and Failed=0 without these names are not enough; a missing/skipped/aborted/ambiguous required case does not close acceptance.

```powershell
dotnet build Tests/LlmFromScratch.Tests.csproj --configuration Release --nologo -v minimal
dotnet test Tests/LlmFromScratch.Tests.csproj --no-build --configuration Release --list-tests
dotnet test Tests/LlmFromScratch.Tests.csproj --no-build --configuration Release --filter "FullyQualifiedName~ExperimentFixes|FullyQualifiedName~LlmFromScratch.Tests.TranslationPairTailSignatureLearningTests|FullyQualifiedName~LlmFromScratch.Tests.TranslationVerifiedRuleTagTests" --logger "trx;LogFileName=targeted.trx" --results-directory $qaRunDir
```

`$qaRunDir` is set to a new verified absolute directory; this is a placeholder of the task, not an already created path. After the repair and a sufficient targeted acceptance, run the assigned full suite with another fresh directory if it is the gate of this work. Running everything again without a new reason is not required. .NET/Pwsh commands and the terminal process handle are recorded literally.

4. Link command/handle→time→run ID inside TRX→original set of test names→counters→exit→DLL/source. Keep the raw TRX/log at an address available to the checker; if a repository limit gets in the way, a durable artifact locator + hash/size, not a single temporary path. Do not confuse the build timestamp and the runtime timezone; keep the interpretation of the time.
5. Classify each failure separately: compiler/discovery/setup/fixture/contract/product/infrastructure/unknown. An assert means a reached assertion but does not prove the correctness of the setup. For lineage apply R128-03; for candidate R128-01; do not treat the remaining rule-tag/provenance failures with one replacement of expected. 621 other failures without a former baseline stay unattributed; 487 similar failure messages are a candidate for a common cause, not 487 proven independent defects.

**QA artifact:** source SHA + dirty manifest, actual DLL/PDB hashes, discovery list, fresh TRX/log, exit, an analysis of the changed artifacts, a minimal influence matrix, the status of each mandatory condition. SOURCE_IMPLEMENTED, STATIC_COUNTEREXAMPLE, NATIVE_EXECUTED and ACCEPTED are not interchangeable.

<a id="r128-07"></a>
## R128-07. Other addressed checks and cards

The E43 repair uses a tuple/unambiguous encoding project/file instead of display concatenation, keeps the lawful internal pairs and rejects a substitution of provenance. The former 143/R125-04…12 remain assignments: P119 a consistent verdict; P117 a real consumer; P118 the meaning of the full plan; P120 a comparable metric and nested cost; P121 a full fingerprint; P122 a really reached cap; P123 a working oracle/provenance; P124 a passing-base label control; Q125 the full restored state. Do not duplicate them with new queues and do not declare them done because this plan appeared.

The addressed blocks of 18 core cards and 10 planning documents clarify each card's own seam, honest/bad example, the current consumer and the limit. Q127/Q128 are marked as executed, Q129/Q130 keep the original doses. If an old pin of a card has already been passed to an active attempt, it remains that attempt's passport; the new text does not apply retroactively and does not require a restart. History, gold, trained state and raw remain unchanged.

## The handed-over text of the task

> Delta POST131: apply 150/49 together with 146. For R128-06 keep ExperimentFixes and add the tail/tag classes with OR; match the six FQN with discovery and TRX. Correct the two canonical-tag expected values according to 105; the floor fixture must reach the candidate; lineage requires product fix. For P127/P131 link actual with the native payload and the ordered content; a scientific minus is not equal to an invalid procedure.


> Take the assigned stable ID from the current queue and the corresponding section of 146; name the source SHA, the original contract and the already accepted part. Read the current AGENTS/CLAUDE and the applicable architectural, planning, plan-review, code-review, test-integrity, QA/automation/debug, prompt and communication skills, and honestly record what was read. Trace the real producer, the mutable state, the ordinary consumer and the predicate of the final refusal. First keep the original failure and a full passing positive example; then prove one addressed deliberate corruption with the same checker. Correct the cause, do not fit expected to actual. New scientific training is not needed for the analysis of saved outputs/finalizer/exit; ordinary isolated fixtures of an already assigned native acceptance are admissible. Build and check the final source in Release on an available host, link the raw result with the DLL and the command, do not overwrite history. If the runtime is unavailable, record the literal refusal of the environment and do not call a source/static review a native PASS. The report in Russian: what already works, what was changed, which counterexample disappeared, the actual expense, the limitations and exactly the next registry ID. STOP/NEXT of the user has priority. Do not return already executed PRIMARY to the queue because of an outdated card text.
