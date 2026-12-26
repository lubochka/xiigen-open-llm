# XIIGEN: addressed plan of repair of the transfers and of experimental acceptance

<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-PLAN:START -->
## Clarifications after the independent check of the plan's execution — clarification of 11 November 2026

The following concretisations take priority in the named items; the original plan is kept as published history. Product steps are not closed by them.

1. **§2.2, P49:** the example «Input1→5 at warm1→0» is not taken from the pinned panel; it was not marked synthetic. Use the actual e-t1=(input 0,gold 1), whereas new-only contains 0→3. This is a familiar input with a new target. e-t2=(2,3) is the only unseen input; e-t3/e-t4 exact pairs. New-only: 2+1+1, warm+new: 4+0+0. The withdrawn wording is not one more result of the experiment.
2. **§3.2, PairId/import:** before the weights/pairs/revision mutation, check the immutable PairId→canonical payload; an exact duplicate is idempotent, a changed duplicate is rejected. The import candidate checks not only the presence of MemberPairIds, but also the consistency of target/FlowRef/mode and the uniqueness of IDs; publication is atomic, and a failed import keeps the whole former state. Controls of a repeated ID A for B and of a conflicting duplicate checkpoint were added to cards 15/48.
3. **§3.3, authority:** the specific source of authenticity is the proposed server-owned immutable issued/verification registry of the existing owner. The caller presents opaque IDs; canonical records are read by the server. A new DTO with arbitrary caller fields does not replace the former provenance string.
4. **§3.3, concurrency:** between the authenticity/canonical-payload check and Train, an atomic in-flight claim of the key ReceiptId+LessonId is needed. An identical competitor does not train a second time; a conflicting payload is refused. The committed lookup stays before stale admission. CAS by itself protects the publication, but not the number of physical Train calls. Check two simultaneous requests with the Train counter. Crash-before-durable-save remains UNKNOWN_COMMIT_STATE; exactly-once beyond this boundary is not claimed.
5. **§1.2, finalizer:** with a missing TRX the existing summarizer takes the journal counts and may keep COMPLETED. For final acceptance this is only an incomplete diagnostic summary; the presence/parse of the raw, a consistent terminal and the required cases are mandatory. A bounded exit 0 does not close the completeness of the run.

[Fresh evidence check](followup/evidence-review.md), [recount](followup/product-recomputation.json), [review](followup/final-review.md). These clarifications deepen the chosen construction; they do not introduce a new learner, do not change gold/threshold and do not assign a repetition of all experiments.

**Addition to §3.3 about an unsuccessful delivery:** the in-flight claim ends not only with COMMITTED but also with REJECTED_BEFORE_TRAIN / FAILED_AFTER_TRAIN / UNKNOWN_COMMIT_STATE. An error or a CAS conflict after a spent Train does not clear the key for an automatic retry. A repeat returns the saved status without a second dose; failure-after-Train is part of the concurrency acceptance. A crash before the durable save keeps the former caveat about an unproven recovery.


**Clarification of the budget and of restore in §3.3:** failure-after-Train is first checked with a counting trainer (calls=1, real learner=0); a separate native failure path requires its own disclosed dose. Canonical issued/verification records for committed keys are saved and imported atomically with state/outcome/fingerprint from the owner's trusted save; otherwise the authenticity-first lookup after Load will not be able to return the former outcome. Missing/unconfirmed canonical receipt gives UNKNOWN_RECEIPT without Train; caller JSON does not create provenance authority.


### Reconciliation of the branch before publication: B01 is already partly implemented

At core 05caa77dc629d4801783f839f2011db06b1a92ac the parallel DRAFT 6a6628c4cd349805386552595374f0a2f51b658c is taken into account. It adds PlanAdmissible with the best suffix **for each exact number of spans**. The ordinary TranslationTrainedUnits still calls the former Plan. Therefore step §3.1 has the status IN_PROGRESS: the algorithmic helper exists, product wiring and acceptance are not closed. The old count in-progress=0 in the published body below refers to the state before this DRAFT; the current queue is done=0, in-progress=1, remaining=13 in the same 14 steps.

The three-category DP from §3.1 remains an analytically checked optimization variant for the current predicate, not a mandatory requirement to rewrite the already added exact-count helper. First complete the wiring through the existing admission owner and check its ordinary path. Keep the helper's restriction to a predicate monotone in coverage at a fixed number of spans; arbitrary conditions on specific keys/targets require a different proof of completeness.

The new resource receipt measures direct planner calls, including the 9-token string outside the product scope. The conclusion 3.3→4.4% uses the former 239 488 process bytes and is not a matched whole-product A/B. The budgets 10 400/14 300 guard the new helper against growth of roughly 5.43%/5.52% relative to itself; they do not prove <=5% relative to the former product. A dated correction was added to card 109; the logical ground of the repair is kept separately. [Delta review](followup/05-late-b01-delta.md).

<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-PLAN:END -->


The plan relies on the audit of core `009bf226174441fa0fbf0336e74ad2f2b7174d92` and planning `04ae31e9232d7c8763bd393a36fc163ac2fd0149`. The later reconciliation up to and including core `55cfd9d00bbebdeae04da7c505b84d0b1cb9b747` confirmed that the checked code, tests and cards did not change; intermediate materials and the board were added. The link of its B01–B12 with the final F01–F13 is given in §9 of the audit. The current document designs repairs; product code and native tests were not executed by it. The strengthening of the descriptions and the preservation of the audit are a separate completed documentary result.

## 1. Order of work and the criterion of completion

First remove the possibility of losing a proof/declaring a false completion. Then mend specific product and measurement errors, keeping the useful accepted parts. Last, measure the price of the new algorithms and the separate early-stop hypothesis. Numerical corrections from saved data do not require repeating the training.

| Phase | Meaning | Steps | Current status of product execution |
|---|---|---|---|
|1|Make the evidence immutable and the end observable|1.1 ownership;1.2terminal;1.3P50validity|remaining|
|2|Correct the names/formulas of the measurements|2.1P52ceiling;2.2P49overlap;2.3P58cost;2.4P54resource claim|remaining; independent calculations already saved|
|3|Correct the integration boundaries of the product|3.1P54admission;3.2active revision;3.3correction provenance;3.4loss|remaining|
|4|Close the addressed remainders of acceptance|4.1batch mapping;4.2Wiki resource guard;4.3 separate epoch experiment|remaining|

In total 4 phases, 14 steps. Product steps done=0,in-progress=0,remaining=14,review-block=0,blocked=0. The absence of a native environment in the current audit separately means **UNRUN**, not a proven failure of the product. The executor starts with 1.1; each next candidate gets its own source/build/test identity. This queue is a proposed order of repair, not a claim of full phase admission of the whole project.

The completion condition of each step: the named owner is implemented, the ordinary caller is reached, the positive and negative/retention cases are kept, the distinguishing mutation is detected, results and expense belong to the same build, the terminal is completed. A step is not closed by a document alone or by a green serializer test. An overall full-suite green is not claimed until the required composition has actually been executed in full.

## 2. Phase 1: ownership of evidence and an honest result

### 1.1. Exclusive ownership of an attempt — F03

**Current owners:** `Tests/ExperimentFixes/ExperimentEvidenceSink.cs`; its tests; all `WriteEvidence` callers; standalone experiment hosts and the runner that creates the TRX. Include `Tests/Learn07RollbackRunnerTests.cs`, which has hard-coded paths of published reports. The check of tracked publication already works and is kept.

**The chosen construction.** A new run gets an owner before data preparation/Train. The allocation uses an atomic marker with CreateNew; a check of Exists followed by an ordinary write does not replace exclusivity. The marker links run/source/dirty/build-intent/project/filter. A non-empty untracked root, a foreign owner and an interrupted attempt are not overwritten. A repeat chooses a new ID/directory; resume is a separate mode with a proven identity and completed stages.

Apply one owner to all output paths, including stdout/stderr/TRX. One-time files are created without overwrite; the owner-only intermediate status and the append journal have separate operations. The final artefact becomes visible as a whole after writing a temporary and an atomic rename. Cleanup does not delete primary evidence. Do not promise a guarantee of resilience to power loss with this repair.

**Acceptance:** two processes request one address; an existing tracked root; an existing untracked root; an interrupted root; a repeat after a refusal; traversal in ResolvePath. The old bytes/hashes are unchanged. The losing owner did not perform Train and did not write a file. Structural scenarios require 0 training calls. Remove CreateNew/the untracked check, and the corresponding controls are red.

### 1.2. Measurements separate from the terminal — F04

**Files:** P48/P49/P52/P58 tests, `ExperimentEvidenceSink`, the linked outer runner; in P58 specifically the main Fact and `DecideReceipt`/`ComposeStatusPayload`.

**Decision:** the test body keeps `measurement_outcome`, counters, partial raw, finite/identity/budget problems. The overall run remains IN_PROGRESS. After the terminal, the outer process owner forms `runner_outcome` from the actual exit, the full stdout/stderr, the TRX and the list of mandatory cases. Rename `verdict.ExitCode`/mark it as an internal code; delete the literal N/N/process exit in the test template.

In P58, remove the early throw on measured conditions that are already part of the receipt: no-gain, unequal-start, instrument failure are first turned into failure data and written. If continuing is unsafe, complete the stage and mark the later fields NOT_MEASURED, not 0. If wrongRow is absent, keep NO_CONTRAST with 0 corrective calls. Only then the outer failure/regular scientific outcome. P49 late asserts and neighbouring Facts must influence the outer terminal even after a saved measurement report.

```mermaid
stateDiagram-v2
    [*] --> Owned
    Owned --> InProgress
    InProgress --> MeasurementsSaved
    InProgress --> Interrupted
    MeasurementsSaved --> Passed: runner terminal and checks agree
    MeasurementsSaved --> Failed: assertion or guard failure
    Interrupted --> Incomplete: external reconciliation
    Passed --> [*]
    Failed --> [*]
    Incomplete --> [*]
```

**Distinguishing scenarios:** healthy negative scientific outcome; no-gain; unequal-start; broken instrument; no-error panel; late assertion; failed neighbouring Fact; absent/corrupt TRX; aborted testhost. Check the existence of the status file, stage/counters/reason and the outer exit through the same executor→sink path. Already saved measurement fixtures may be fed in at the measurement boundary: this is a lifecycle test with Train0, not a training claim. A separate assigned native scientific run after the repair keeps its own dose.

### 1.3. The guard controls the whole decision of P50 — F05

**Owner:** `experiments-v2/RP01-MICRO/P5001/attempt-0002/Program.cs`:759–786,953–967. Keep the historical attempt2 and its raw; execute the changed host under a new run ID.

Introduce one decision: first `measurementValid = stagesComplete && requiredGuardsClear`; only then compute the hypothesis on valid observations. Invalid gives INVALID/OPEN and a non-zero process exit. A usable experiment without an effect remains a normal completion with a negative scientific result. The list of problems cannot be only a warning next to SUPPORTED.

Extract decision→status serialization→exit into a common callable stage and add a proposed mode `validate-measurements` **of the same host** for saved measurement fixtures. This is a new mode, not an existing command. It checks identity/schema of the inputs, does not call the learner and uses the same outcome builder and writer as the training route. In the subprocess acceptance, healthy, invalid budget, unknown step and missing stage get separate output roots; the real exit and learner_calls=0 are recorded. This way, a check without new training really reaches the process boundary. The full scientific Train remains a separate stage.

**Controls without a new learner:** with the saved before2/4,after4/4,ceiling2/4, change only the counter main lessons8→9; separately an unknown step ID; separately a missing stage. Check the generated status **and the actual exit of the same host**. Cancel the dependence of validity on the guard, and the test is red. Do not rename the saved healthy2/4→4/4 invalid.

The field `sweepIsMonotoneRising` now compares endpoints. Choose an exact contract: for the current claim the endpoint gain is enough, so rename the field and the expression. If monotonicity is needed, check all neighbouring values and use the negative series 2,4,1,4. This is a new criterion, not a description of a property already checked by a single last>first.

## 3. Phase 2: metrics and historical corrections without retraining

### 2.1. P52 constant ceiling — F06

**Owner:** `Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs`:511–515; a new report template; a dated correction to attempt2 and recheck10.11.

Compute separately the cold observed score, the constant-answer maximum and the constant-tense maximum. For the current P52 use exactly `StringComparison.OrdinalIgnoreCase`, with which actual and gold are compared, without additional normalisation. The constant maximum is derived from the gold frequencies with the same comparison or by iterating over the fixed gold candidates and the empty answer. For another assigned scorer, compute the maximum with the same scorer and name the scope separately; do not attribute the present baseline to it. Record count,total,best candidate,comparison rule. On the current four rows answer ceiling2/4, cold0/4. The test cold0/ceiling>0 is mandatory; a reconciliation with another cold file is not an oracle. Do not change the raw; the correction links the original hash+JSON pointer. Train0.

### 2.2. P49 input novelty — F07

**Owner:** `P4901/src/FinitenessGovernedVerdict.cs::ComputeOverlap`, `P4901FinitenessGovernedWarmStartTests` and the generated report.

Three disjoint groups: exact-pair seen; input seen/target new; input unseen. The sum equals the size of the panel; an empty panel has an explicit NOT_MEASURED, not a vacuous «all replay». On the saved data cold2+1+1,warm4+0+0. Input1→5 at warm1→0 remains a negative control of a new target, not an unseen input. A change of gold alone does not change input-unseen. Clarify all-carriers and keep the former scores/dose. Train0.

### 2.3. P58: full expense of the measured main Fact — F13

**Owner:** writer metrics/report and the counters at the real `TrainOnExample`/`Tokenize`/`Execute` points. Keep 24setup/3corrective per arm and add **24+3×24+3×3=105 Unit lesson calls**. Separately **7×8=56 direct Unit Tokenizer→Executor chains**. Source rows, Unit calls, main Fact, other Facts, the whole selected runner and lifetime are different levels. Other training Facts exist: do not declare 105 the cost of the whole class. Restore the selected-case ledger before the overall sum. The current derived correction is made from the saved raw with Train0.

### 2.4. P54 resource conclusion — F02

Card 109 gets a dated cancellation of the conclusion «overall admission below 5%, margin 1.7 percentage points», keeping the useful session-result and all numbers. For a future overall A/B choose an **identical** window: one and the same loaded state, ordinary request path, panel, harness, configuration, number of repetitions and order of A/B alternation; only the planner may differ. Include only the branches that the product really admits. Publish the component and whole-path expenses separately, absolute values, delta/A, median and each repetition. Time/memory/quality are not glued into one share.

The existing 2×median guard remains the catastrophe guard of its scope. A 5% claim requires a comparable A/B and an error margin named in advance; this plan does not fit a new threshold to the observations. If the measurement cannot distinguish 5%, the honest outcome is «not measured with the needed precision», while the useful local effect is kept.

## 4. Phase 3: repair of the product boundaries

### 3.1. P54: keep the coverage/span-admissible alternative — F01

**Current files:** `TranslationPhraseCompositionPlanner.cs`, `TranslationTrainedUnits.cs::TryComposeFromPhraseMappings` (declaration:1013, call:402) and the current P54 tests. The scope is kept: EN_RU, ≤8 normalised words, no accepted single-word mappings. Connecting exact-source and word fallback must not hide the branch under test.

**The chosen algorithm:** instead of one suffix, keep at each position the best variants by categories of the actual number of spans **0,1,≥2**. For each category keep the maximal coverage; on a tie, the minimal actual spans and the former canonical key order. Skip and phrase transitions combine all reachable categories; the number of spans in `TranslationPhrasePlan` stays exact and is not replaced by bucket2. At the start, the caller applies its **same coverage/span predicate** to all obtained categories and chooses the best passing variant with the former comparator. If none passes, the former refusal. New internal APIs, for example `PlanCandidates`, are a proposal, not an existing method.

This is a bounded DP with ≤3 states per position, not the storage of all finished variants. The justification of sufficiency: the predicate distinguishes 0/1/≥2 spans; inside each category, a larger coverage does not worsen it. The later target compatibility remains a separate check by the caller; do not declare a search over all semantically suitable targets proven. On native fixtures the targets must be lawful and pass this separate check, so that the experiment isolates exactly the conflict found.

For two suffixes of one category, a common preceding path adds the same coverage and spans. When a phrase is added, the categories move 0→1, 1→≥2, ≥2→≥2. A larger coverage keeps its advantage; on a tie, the smaller exact span count and then the canonical key order keep the order under a common prefix. Therefore a discarded suffix will not become preferable to the kept one. When categories are merged, compare all transitions. The lemma applies only to the coverage/span predicate.

Bound≤3 describes the kept DP states; temporary candidates, the copying of keys/parts and the size of the learned phrase map are counted separately. A memory percentage does not follow from this bound. During implementation, change `AlgorithmIdentity`: the current value `phrase-coverage-canonical-v1`, the proposed new one `phrase-coverage-admissible-v2`; receipts and expectations must distinguish both semantics. The time and memory of the new implementation are measured by the comparable A/B of phase 2.4.

**Acceptance material:** the two counterexamples 8/6tokens from the audit; the original lawful`close user session`; absence of an admissible plan; foreign direction; 9tokens; accepted word mapping. Gold is set in the test fixture; the target runtime reads only the learned memory. Needed: pre/post route trace, coverage/spans/selectedkeys, target compatibility, final output, fresh-load without Train. The reverse mutation to a single winner must turn both addressed rows red. A counter of the number of records does not replace the answers.

**The proposed separate small dose:** use the form of the existing `BuildPhraseLesson/BuildLessonBatch` (`TranslationPhraseCoverageLearningTests`:692–752): three independent fixtures, 3 Executor rows per fixture. This is **3batches, 9 source rows and 9Executor.TrainOnExample calls** according to the actual loop `TranslationMachine`:542–561; BPE/Grammar/teacher Train=0. Prepare and save each state once on the original variant, then do not retrain it when the algorithm changes.

Five named readings of each fixture: the original algorithm on the prepared state; candidate after load; a separate fresh-load candidate; reverse mutant after load; restored candidate after load. One composite query per state — **15 ordinary readouts,3save,12load**, plus 3 one-time preparatory batches. Keep the source/assembly identity of each of the five variants. The states are imported through the genuine checkpoint API, without a hidden Train. This way the reverse mutation checks the same learned payload. Native tokenization of the literal a1…a8 is not assumed in advance: record the actual normalized tokens and, on a mismatch, do not change gold but prepare an equivalent named fixture of ordinary words with the same interval pattern before the first Train.

The existing retention and scope-negative tests (foreign direction,9tokens,word mapping,no-plan) remain a separate regression set with their own explicitly saved actual expense; the 9 calls above are not declared the cost of the whole class. If a new independent boundary fixture is required, its batch/readout manifest is a separate mandatory document before execution, not a hidden addition to the 15. A new study of Russian language quality is not assigned.

### 3.2. Active revision instead of an eternal veto of history — F08

**Owners:** `PromptFlowGroundingModel`, `OrchestrationKnnStore` and the existing checkpoint contracts/`OrchestrationPlanMachine`; tests `ExperimentBasedPromptFlowRetentionTests` and the route body from card 48.

The proposed typed `ActiveFlowTargetRevision`:FlowRef,RevisionId,ChosenFlowRef,ExpectedRouteMode,NormalizedPlanText,MemberPairIds. Compatibility is compared with the current accepted revision. B1 after A starts a new state; B2 with the same B combines the max-input-features of B only. The history remains, but does not choose the executable body and does not impose an eternal veto. `FindLearnedPair` is limited to FlowRef+MemberPairIds of the active revision. The filter does not turn into an input feature of the model.

The checkpoint carries revision/weights/pairs atomically and checks the links. An old unambiguous snapshot can be migrated by a single group of targets. An ambiguous A+B without a reliable order gives an explicit ambiguity; do not guess the latest by PairId/JSON/filemtime. If the caller goes into Mode2, the reason is kept; the semantic safety of the existing fallback is not proven. Empty/empty Jaccard1.0 and a zero-overlap neighbour are a separate contract store/caller; it must not be masked by lowering the grounding threshold.

**Exact dose of one order:** 5 single-element batches=A+C competitor+B1+B2+B3. Five states: after A/C, after B1, after B2, after Save/Load, after B3. 5 fixed queries B1/B2/B3/C/negative per state = 25 readings, 1save, 1load. The reverse order B1/B2 is a second separate run of the same kind: together 10batches/50readouts/2save/2load. A check of a genuine merge cannot have Train0. Structural ID/legacy checks and mutations have separately disclosed calls.

**Negative controls:** the current all-history guard and the unconditional unionA+B; oldPairId before new; renaming of IDs; missing active body; wrong revision after restore. Retention of B1/B2/B3, the correct body B and the competitor C are checked by the ordinary consumer. The former 9 tests of the narrow FIX-RET are kept separately.

### 3.3. Confirmed actual answer and conditional correction — F09

**Owners:** `TranslationMachine.InlineTranslationOrchestrator.RunAsync`, `TranslationCorrectionLearningAdapter`, `TrainStructuredBatchAsync`, typed checkpoint/publication state, `TranslationCorrectiveLearningTests`.

The new `TranslationIssuedAnswerReceipt` links ReceiptId/RequestId/source/direction/topic/receiver/state/actual. Create it after `flowResult.IsSuccess`, including LOW_CONFIDENCE/echo, from the captured request/result/version. Do not wait for Passed/TRANSLATED: low-confidence may be exactly the answer to be corrected. The new `TranslationVerificationReceipt` refers to the issued receipt and the actual check. The caller cannot certify an arbitrary actual with its own provenance string. The provenance journal is not a new translation memory.

**Order:** validate authenticity+immutablepayload→lookup committed outcome→for a new delivery validate captured StateId/version→existing conditional Train→atomic publish outcome+state. A repeat of ReceiptId+LessonId returns the former outcome without Train, even if the current version has already grown. A changed payload with the same key is rejected. A new stale delivery requires a new check.

Pass the existing `expectedStateVersion` into `TrainStructuredBatchAsync`:415–424. StateId is checked inside the same read-once admission:446–458 before staging, and CAS`TryPublishVersion`:219–239 remains the last protection; no automatic repeated doses. Committed key/outcome/fingerprint are exported and loaded with the trained checkpoint. The guarantee of a replay without a second Train applies to a live process and to a load of an **already jointly saved** state/outcome. In-memory CAS does not cover a crash before a separate SaveCheckpointAsync: for this window the result is UNKNOWN_COMMIT_STATE, and an automatic retrain is forbidden until a recovery from an accepted checkpoint/journal. A full exactly-once guarantee through crash-before-save requires a separate durable commit/recovery protocol and is not claimed by this step.

**Controls:** a true source-echo with a genuine receipt is accepted; source instead of a different actual is rejected; an arbitrary third text is rejected; foreign request/topic/direction/receiver/state are rejected before Train; rejected=verified is rejected; a duplicate after publish/load does not give a second dose; a CAS conflict keeps the previous state. The existing 10 lessons (8+2), 60flowcalls, 8 calls of the checker, 2save/3load keep their scientific scope. New structural rejects: Train0; crash/restart publication checks have a separate exact counter ledger. This is not a DPO learning effect of the current Executor.

### 3.4. Reconcile the loss with the gradient — F10

**Owner:** `35.ExperimentsV2/Core/ProbeNeuralNetwork.TrainStep`; `Tests/ExperimentFixes/ProbeNeuralNetworkGradientTests` and the writers that consume the loss.

Now `-log(max(p_target,1e-7))` stops changing, whereas backward uses the correct CE gradient p−y. For logits[0,−20] the scalar probe gives clipped16.11809565,CE20.00000000, derivatives 0 and ≈−1. Do not mend this by zeroing the gradient below clip.

Bring back a stable cross-entropy in the logit domain: `(maxLogit−targetLogit)+log(sum(exp(logits−maxLogit)))`. If a clipped diagnostic is needed, keep it as a separate field with clip/underflow counters and a different name. Check finite logits, large margins, the ordinary unsaturated case and an independent central-difference oracle far from ReLU/argmax boundaries. Separately check that all gradients are computed before the updates are applied — the former repair of this order is kept. The new reporting objective does not rewrite the old loss evidence; add a dated formula and version.

## 5. Phase 4: exact remainders of QA and resource benefit

### 4.1. 119 classes without a strong batch route — F12

**Owners:** `tools/test-batches/batches.tsv`, `Tests/TestSuiteBatchManifest.cs`, guard tests. For each of the 119 classes assign a meaningful family and a resource mode, then check the positive filter and the first-match ownership against the real discovery. Do not add all of them to the weak baseline and do not replace explicit classification with one excessively wide prefix.

Keep the pinning of the composition by the root solution. Distinguish a missing `.sln` in a synthetic fixture from an existing but unusable `.sln`: the fallback on `declaredProjects.Count==0` now mixes them. An unusable real solution gives a diagnostic refusal, not a recursive collection of copies. The test includes invalid paths/an unparsed format and a lawful synthetic fixture.

After the repair: a focused guard and a comparison of exact cases. Then the full suite in the scope assigned by the owner, with an independent discovery, immutable outputs and terminal. The 342 publication-coordinator failures from the historical list are to be analysed under a separate owner; a class count is not a root cause. Do not publish the old 501−21 arithmetic as a new baseline.

### 4.2. Wiki resource guard

Keep 4/4 of the internal behaviour, 4/4 after restoration and the public gate. Add a control of the actual calls of feature extraction/memory allocations for a genuine Train with identical inputs and windows: moving Featurize back inside the epochs must be distinguished by the resource check while parametric equivalence is kept. Sequential fits do not reuse the rows of other fits. Do not introduce an unstable condition on the exact time and do not call the bare count18×8 a proof of the skill. This is a separate remainder of the accepted tests, not a repetition of the whole FIX-WC history.

### 4.3. A separate experiment on stopping epochs — F11

The documentary correction is already justified by the replay: 4 active and 14 empty epochs. If a new experiment is executed, the factor is stopping after **a full epoch without updates** with the same corpus, order and features. Do not hard-code the number 4 or 7. For the current fixture the fifth epoch, the first empty one, must be performed. The native journal distinguishes presentations, errors, parameter changes, skips due to non-numerical values and epochs. Compare the parameters/answers separately from the metadata EpochCount. Measure time and memory allocations in a matching window. The percentages of the former feature reuse are not carried over to the savings of scoring. The new overall budget is assigned before the first Train as an independent candidate; the current audit is not called its execution.

## 6. How to run the acceptance and what to return

For the current C# test project, the initial commands are **planned, not executed here**:

```bash
dotnet build Tests/LlmFromScratch.Tests.csproj -c Release
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --list-tests
```

The filter of a specific repair is built after discovery from the names that really exist, and the results directory comes from the owner of step 1.1. New test names in a work order must be marked as proposed. --no-build must not be used with an old DLL after the source has changed, and the absence of the selected cases must not be declared a success. Powershell runner/standaloneP50 have their own commands/identity; they do not automatically become tests of the Tests project.

The returned package of one step: the source SHA and the dirty diff; the build command/exit; the DLL hash; discovery and the selected cases; the process handle and terminal; full logs/TRX; observations before/after; an independent expected value; positive, negative and retention cases; the mutation and the result after restoration; all physical calls; the remaining limit of the conclusion. Publish intermediate checkpoints and commits, as the owner separately instructed. Wait for a long process by the same handle; a new parallel run does not replace its result.

The texts of the addressed cards and the common acceptance-contract are part of the package. The plan does not require repeating all 131 experiments and does not assign an external teacher. It keeps the already accepted mechanisms and turns each current error into a checkable change of a specific owner.
