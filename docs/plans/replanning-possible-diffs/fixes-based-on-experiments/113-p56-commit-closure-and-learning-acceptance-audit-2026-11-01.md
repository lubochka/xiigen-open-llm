# 113. The transfer of P56: the dependencies of the commit and the unclosed training acceptance

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION/RUN:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold. Bind source/config/inputs to the actually consumed child bytes and the effective MSBuild instances; late mutation versus unchanged: these are different controls. The parent terminal/exit is not replaced by a child Passed. Such a structural guard does not require an invented model Train.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


The reconciliation of 1 November 2026, after the local HEAD `2004e81030c`; the previous `7199ca1dcd3` refers to P66. The phase is research and Markdown. In this session the product, the tests, the runner and the data were not changed; builds, tests, training and inference were not launched. The remote publication of the commits was not checked. This document supplements [111](111-post-p55-transfer-plan-2026-11-01.md) and does not assign a repetition of P5601.

## What was found in the actual transfer

Whole words in the signature branch of the verifier are already implemented: `ContainsRequiredTermAsWholeWords` looks for adjacent maximal sequences of `char.IsLetterOrDigit` with `OrdinalIgnoreCase`. The Marker/concept branches keep the former Contains. The ground for this narrow edit stays the original positive P56: main3/4→4/4, edges2/4→4/4 after the training of the memory. The native transfer and the ordinary flow do not inherit these numbers automatically.

### Priority 1: the commit contains references to an absent dependency

`git show --name-only 2004e81030c` contains `TranslationTrainedUnits.cs`, a new learning test, a Python oracle and its output, `docs/ARCHITECTURE.md`. However, besides the verifier the same diff turned out to contain the changes of P51: `_exactSourceMap` is replaced with `_exactTopicSourceMap`, the key `TranslationExactSourceKey`, a new checkpoint entry and the fields topic/version. This is another mechanism, whose owner is [105](105-late-learning-transfer-plan-2026-10-30.md) and [101](101-persistent-state-bundle-contract-2026-10-30.md).

The read-only `git grep -n TranslationExactSourceKey HEAD -- '*.cs'` found only five uses in `TranslationTrainedUnits.cs` (:255,:273,:428,:537,:567), without a definition. `git ls-tree -r --name-only HEAD -- 27.TranslationDomain/TranslationExactSourceKey.cs` did not return the file. In the working tree `git status --short` shows this file as `??`, and `TranslationCheckpointContracts.cs` as modified. Consequently, HEAD and the local working build have different available dependencies. This is an established gap in the composition of the sources, **not the result of a performed build**.

In `HEAD:27.TranslationDomain/TranslationCheckpointContracts.cs` the constructor `ExecutorUnitCheckpoint` ends with the old `ExactSourceMap`; the new `ExactSourceKeyVersion`/`TopicSourceMap` and the record entry are not there. The new exporter from the same HEAD already calls these named parameters. The current `TranslationMachine.cs` contains `ValidateExecutorExactSourceMemory` (:626) and a call before the import (:554), but `git show HEAD:...TranslationMachine.cs` does not contain this version/context guard. Thus, adding only the absent key file is insufficient: a coordinated chain key→checkpoint→validation→import is needed.

### Priority 1a: the chosen addressed repair of the completeness of P51/P56

Keep the already implemented whole-word rule of P56. The dependency P51 is drawn up explicitly by 105 and is not rewritten a second time under the name of P56. The future correcting set includes exactly the coordinated changes of the following owners:

| Path | What the executor must coordinate |
|---|---|
| `27.TranslationDomain/TranslationExactSourceKey.cs` | The real type, the canonicalization of the pair topic/source and of the version; include it in the composition of the sources, not a stub |
| `27.TranslationDomain/TranslationCheckpointContracts.cs` | The record of the pair and the two trailing fields of the nested version according to 105 |
| `27.TranslationDomain/TranslationTrainedUnits.cs` | Writer/reader/export/import use one address; keep the signature-only P56 helper |
| `27.TranslationDomain/TranslationMachine.cs` | Check version/schema/duplicates/context **before** the live maps are cleared; the importer must not be transferred separately from the validation |
| `Tests/ExperimentFixes/TranslationExactTopicMemoryTests.cs` | The existing training set of 105 and the checks of version1/version2; do not design the corpus anew |
| `Tests/ExperimentFixes/TranslationRequiredWholeTermLearningTests.cs` | The missing acceptance below; the presence of this file does not close the tests of 105 |
| `docs/projects/27-translation-domain.md`, `docs/ARCHITECTURE.md` | Name the two dependencies, the current policy for old snapshots and the limit of P56 |

This is the composition of the future coordinated change, not a command to include the whole working tree now. Do not delete foreign changes and do not attach unrelated files. Do not rewrite the history of the existing commit; prepare a separate correction of the dependency. Before its acceptance the status of P56 is `SOURCE_IMPLEMENTED_ACCEPTANCE_OPEN`, and of commit2004 it is `DEPENDENCY_CLOSURE_INCOMPLETE` by a static check. If the result of 105 is not accepted yet, the dependency stays open; it must not be bypassed by adding types without an agreement about the state.

The policy version1 is already assigned by 105: an empty legacy map may become an empty contextual one, a non-empty source-only map is rejected with `CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED` **before the mutation**, the original file is kept. Do not guess the topic and do not replay the lessons. This is an intentional incompatibility without a loss of the accepted runtime and not a promise to migrate an old trained checkpoint. A new import that silently reads only `TopicSourceMap ?? []` would lose the legacy exact memory without the machine guard; what is described here is the risk of an incomplete transfer, not a loss measured in the current launch.

### Priority 2: a proof of the algorithm is not equal to a performed training acceptance

The saved [output of the oracle](../../../../Tests/ExperimentFixes/oracle-whole-term-111-p56-output.txt) says explicitly: the behaviour of the algorithm on the panel and the sensitivity to a mutation are proven; the compilation of C# and the run of the test are not proven. The oracle reads the rule and does not train the native `TranslationMachine`. Its positive rows are useful as diagnostics and are not one more performed training experiment.

The added [TranslationRequiredWholeTermLearningTests](../../../../Tests/ExperimentFixes/TranslationRequiredWholeTermLearningTests.cs) contains a real `QualityVerifierUnit.TrainOnExample` (:501). The two main tests set 2 lessons and 52 Verify together with the sensitivity; this is prepared code and not a performed dose. The file has no TrainStructuredBatchAsync/GetOrchestratorAsync/RunAsync and no launch of a child process. The restoration (:259–267) is directly designated as `new QualityVerifierUnit` + ImportCheckpoint in the same process. It would be wrong to call it a cold-process restore. The profile 111 assigned 10 lessons, 52 Verify, 10 flow and 2 fresh-process readers; the ordinary bridge and the independent processes are still absent in this test.

The canonical directory `experiments-v2/_runners/FIX-P56-WHOLE-TERM-attempt-0001` was absent at the moment of the check. This is not a proof of the absence of any launch in another place; in the presented commit/oracle there is no terminal receipt of a C# acceptance. The neighbouring `P56-WHOLE-TOKEN-REQUIRED-attempt-0001` launches the former P5601 and does not replace the native test of the new transfer.

### Priority 2a: complete the assigned profile 111, do not invent a new experiment

Keep exactly the corpus and the oracle of 111-P56. The direct part: A 1 lesson/16 Verify, B 1 lesson/24 Verify +12 sensitivity. Replace the eight B readback with readings in a separate child and do not add 8 more. The current code test stays the owner of the direct assertions; the new process loads the serialized learned checkpoint without Train. For the machine bridge use exactly `null готов→null already` and `ReadyFlag готов→ReadyFlag ready` («готов» means "ready"), four unit lessons on A and on B, 10 ordinary flow including the fresh B. The phrases are not added to the phrase map; the trace confirms the passage through the verifier. The common dose is still 10 unit lessons/4 training entries/52 Verify/10 flow, not 12 lessons from an accidental repeated launch of the class.

The harness is the `tools/translation-transfer-readback/Program.cs`, `tools/translation-transfer-readback/TranslationTransferReadback.csproj`, `tools/translation-transfer-readback/Run-TransferAcceptance.ps1` already assigned by 111; do not create one more competing launcher. The profile P56 and the commands Baseline/Candidate stay as before. If xUnit is launched as the operational host, use only BaselineArm in the baseline stage and CandidateArm in the candidate stage; launching both sides before and after the edit requires another budget and is not performed automatically. The third `OldSubstringLogic_...` is an additional algorithmic oracle, not a third Train; count its calls explicitly, if it is assigned separately. A full suite does not replace the binding of the actual source/assembly to the phase.

A pure historical A is not restored by a rollback of the working tree. The whole-word factor is already in HEAD; for a comparison either a previously saved native baseline with a sufficient receipt is needed, or a specially assigned isolated historical-A copy with the same learner and the single replacement of this check. Before a separate assignment of such a copy it is forbidden to declare the post-fix BaselineArm a real pre-fix A. Do not create a worktree/clone automatically in this research session. If A is not presented, a permitted future green run may confirm the current invariants, but not a new native A/B acceleration.

### Priority 3: the receipts are now able to overwrite the previous phase

In the test there is the constant `AttemptId="attempt-0001"` (:80), `ReceiptDirectory` (:623–645) chooses one directory without a stage, `WriteReceipt` (:649–660) calls `File.WriteAllText`. A repetition of baseline/candidate overwrites the former `arm-A/arm-B` receipt. This is the same class of error that was already found at P53/P55 in 110, now with a new concrete writer. Even before a new launch change the writer so that it accepts explicit attempt/stage/outputRoot from the assigned harness, rejects an unknown phase before Train and creates files without overwriting. The order of `baseline/` and `candidate/` belongs to 111; a fixed attempt must not turn into a search for the latest or into a hidden autosuffix retry.

The phases have a separate source identity, assembly identity, corpus, cold/after/readback, actual doses and terminal outcome. The names of the tests A/B by themselves do not define the phase. The old files are kept. A failure of the writing after the training does not cancel an already performed lesson; do not retrain the model only for the sake of a receipt. This repair of the writer relates to the reliability of the training result and is not a separate non-training experiment.

## The scope of the new and the already known materials

The materials P66–P81 are already listed in another [audit 107](107-transfer-and-experiment-audit-2026-11-01.md), with the owners of the repairs in [108](108-addressed-repair-plan-2026-11-01.md) and [109](109-card-hardening-and-coverage-2026-11-01.md). The new reconciliation does not pass them off as transfers found for the first time. A separate [112](112-convergence-two-diseases-second-consumer-2026-11-01.md) already describes the diagnostics of an unreachable convergence window and of a zero threshold. The new primary clarifications are gathered in the [review after P65](reviews/2026-11-01-post-p65-evidence-review.md).

### What exactly is strengthened in the other cards

In the current tree six addressed top blocks P65/P66/P68/P69/P70/P74 are written. They keep the old bodies/results, forbid a repetition of an old experiment for the sake of documentation and link the new status with the current owner. In 109 four false pointers are corrected: P65→111-P65, P66 and P74 do not get a non-existent work order from RF08, P69 does not get a GraphRAG encoder from RF04/E28. This is a check of six cards and four links, not a new audit of all 89 cards mentioned by the former 109 on another slice.

- P68: 24 evaluation Forward +8 training Forward =32 public model Forward; the old `total24` had a narrower scope. The useful gain of coverage and the small loss gain stay, the expenses and the absence of a new T2 skill are next to them.
- P69: for head32+tail32, F<32 and a full length>64 the share F/64 of the tail fact does not grow only from the replacement of prefix287 with 72. This analytical fact does not predict that the whole vector or the quality is unchanged, but it excludes the proposed explanation by a "several-fold" strengthening of the fact.
- P70: confidence is a rounded/clamped score; 1.0000 does not prove the identity of the vectors. The success 2/4→4/4 itself is preserved; the present delivery of the fields is not assigned again.
- P66/P74: diagnostic visibility and marker coverage do not turn into a proven right answer. A new native continuation requires its own exact caller, set and training budget; the common name RF08 does not provide this.

The check of a possible new bypass of the learned verifier through the phrase map found 131 matches in the plans/the library; a separate new card for an already known question was not created. This is the result of a concrete search, not an exhaustive map of all the hypotheses discussed before.

The current boundaries of AGENTS/CLAUDE and the addressed sections of the skills architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, prompt-patch-authoring, output-readability-gate were used; human-communication-GLOSSARY was read in full. A full reload of the skill files of many thousands of lines is not claimed. One researcher `/root/late_positive_evidence_review` reconciles the primary new packages; the parent owns this audit. The large common output of git status in Context Mode exceeded the buffer; its incomplete count is not used. The conclusion about the dependency is based on separate successful git grep/ls-tree/status of the named path.
