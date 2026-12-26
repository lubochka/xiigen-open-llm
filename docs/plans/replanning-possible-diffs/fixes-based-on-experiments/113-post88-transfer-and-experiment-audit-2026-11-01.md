# The audit after experiment 88: transfers, accuracy and execution

<!-- POST89-EXECUTION-AUDIT-2026-11-01:START -->
## The next check of this same slice

[The audit 116](116-post89-execution-boundary-audit-2026-11-01.md) has priority for the current accounting of the execution, the RF02 input drift, the component P83 and the P89 effective setup. The numbers of checks and the 53 cards given below relate to the original package 113 and not to the new work. It did not correct the old Q statuses: this omission is explicitly corrected in 116; the former requirement not to change NEXT does not preserve a knowingly false NOT_RUN. The other conclusions of 113 keep their own evidence and limits.
<!-- POST89-EXECUTION-AUDIT-2026-11-01:END -->


## A late addition on b4b09bb5 — has priority for P83/P89

During the publication P83 was transferred into the product source by the commit `2df183ae`. What remains is a check by a new native test, a panel with an expression body on the side of the training target and a confirmation of the ordinary training call. The new P89 performed 3 updates each in A/B without a change of the quality, but used Signal=13/12 instead of the assigned 2 and a fresh optimizer from step 0 instead of the restored step 400. This is a clarification of the actual execution, not a permission to repeat the experiments. The details are in the [late reconciliation](../../../../experiments-v2/_audits/2026-11-01-post88-transfer-audit/publication-late-addendum.md).


**Date: 1 November 2026. The checked core: `dbf4c99c519b76485f618f4a2043d7df024db88e`; planning: `ce88e4fd86ab66644a0caf3558cd98ab81d9635b`.** This is an addition to 107–112. Their original observations are preserved, but the current status is read from this document and from [the plan 114](114-post88-addressed-repair-plan-2026-11-01.md). The old summary count of the queue 102 is not an assessment of all the new transfers.

## What is established

Six new edits of the translator are really present in the live sources. The extension of the build signature, the HNSW checks and the diagnostics of two consumers of convergence are also introduced. They close the named narrow errors. **There is no full execution of all the obligations RF01–RF11:** what remains is the atomicity of a batch, the signature of the actual instance of the build, the repetition of an old attempt, the consistency of the graph levels, the ordinary trained routing, the admission of candidates before topK and other concrete remainders below.

The last seven experiments P82–P88 are checked independently by the saved rows and the executable sources. Their main numbers are reproduced. The new essential divergences: P85 reports 1 Train with 5 actual calls; P82 did not save the required EXAM vectors; P88 did not save the identity of the trained tokenizer. P87 is already corrected in the human report, but its machine result still counts 5 sensitive families instead of 4. These cases require corrective evidence and a repair of the future meter, not new training.

**The movement of the branch before the publication:** the commit `6d67e2ae` clarified only the number of packages in the report of P88; the reducer already confirmed 10/10/10. Then `2df183ae` transferred P83 into the product source, and `b4b09bb5` published P89. These late changes were checked separately and kept at the publication. The only intersection is `required-changes.md`: the new author's file was taken with our marked addition at the top. The details and the exact SHA are in `publication-base-review.json` and in the late addition of the evidence package.

## 1. The method, the sources and the limits

The project skills of architecture and of human-readable audit, intent-to-plan, plan-review/self-validation, code-examination, experiment-design, test-integrity, prompt-patch-authoring and human-communication were used. The subject of the task, the trainable unit, the type of memory, the path of consumption and the product effect are considered separately. The presence of a commit does not replace a measured effect; a check of a copy does not replace an ordinary call of the product.

25 commits after the morning audit and their 276 changed paths are reconciled; the deep reading is limited to the affected owners/callers/tests, the original experiments P21/P52/P54/P56/P62/P64/P65, the last P82–P88 and the related plans. This is not a new deep check of every file of the repository or of all 561 entries of planning. For P82–P88, 214 files, 173 different Git blobs, 2 323 015 bytes are reconciled byte by byte; the SHA is checked by the Git framing and not by the file name or by an old local copy.

The fresh check of this audit:

| Lane | What was really performed | Limit |
|---|---|---|
| Python reducer | A recalculation of the saved rows of P82–P88 and a check of 214 blob identities | Not a repetition of the C# experiments |
| Python oracles | 7 published oracles finished with exit0 in a separate copy | Copies of the algorithms are executed; the phrases of their old output about the closed dotnet lane relate to the original author's session |
| Native .NET9 | The unchanged HnswIndex/IVectorIndex, DpoConvergenceMonitor and TranslationPhraseCompositionPlanner are connected as sources: 27 checks, 0 failures; additionally 2 defect observations of the topology | This is a separate component host, not a build of all production projects and not the full Tests.csproj |
| PowerShell7.6.9 + SDK9.0.320 | The real run-binding functions on two small projects and a fictitious legacy terminal | Not a single scientific child launch; on Linux the full import graph is fail-closed, which is stated separately |
| Training | **0 Train, 0 Add, 0 optimizer updates, 0 new scientific attempts** | The final host makes 12 Search/11 Load; with the check of the final packaging in total 24 Search/22 Load in 2 executions. The whole audit should not be called "0 native calls" |

The native 27 checks: 12 matches of the nearest ID with the saved B P2101, 8 refusals at the already foreseen corruptions of Load, 3 checks of the monitor, 4 checks of the planner. The two relational-topology cases are counted separately as DEFECT_REPRODUCED, they are not hidden in the green number. Two successful executions of one panel do not turn 27 cases into 54 independent ones: the first revealed the counterexamples, the second checked the final packaging after the freshness guard. The full expense is in audit-operation-ledger.json. The full platform suites were not launched. The old broad receipts313/315 are not declared green or fresh. The executable probes, the runtime versions, the hashes of the inputs and the detailed conclusions are in the [evidence package](../../../../experiments-v2/_audits/2026-11-01-post88-transfer-audit/README.md).

## 2. Which transfers are really performed

| Address / commit | The real change | Admissible proof and remainder |
|---|---|---|
| P56 / `e4fe2da8e520` | QualityVerifierUnit looks for a whole required word | Saved main3/4→4/4, edge2/4→4/4; Python oracle 0 divergences. The full native verifier/Flow was not executed in this audit. |
| P62 / `98191a110851` | The full-signature search applies the source floor .35 | Component1/3→3/3; the ordinary Flow stays at 2 right+1 refusal, two rows bypass KNN. A gain must not be ascribed to the Flow. |
| P64 / `a55c8629ef95` | A tier that is empty after the check of the target allows moving lower | Component1/2→2/2, a new reader of the same process 2/2. The predicate after the cap and the aliases inside k stay RF06. The ordinary Flow again does not prove a KNN hit. |
| P65 / `e992769a5499` | A verified human contrast can pass the near-duplicate filter | Known-memory2/3→3/3; IDs/hashes/direction are checked. The trust in the receipt comes from the caller; the SHA format is not a cryptographic signature of a human. |
| P54 / `b46d1af4c900` | The greedy composition is replaced with a bounded DP planner in the permitted branch of the Executor | The native Plan preserves the session and a valid long phrase, does not depend on the enumeration order. The price of the old exhaustive B is not the price of the new DP implementation; the roles of the words are not proven by the coverage. |
| P52 / `1c6eb412af3d` | The right tag is formed from the verified chosen annotation | Tags0/2→2/2 with text4/4→4/4. This is a correction of the origin of the lesson, not a growth of the accuracy of the answer and not a new parser for unseen input. |
| RF02 / `9412c931df55` | The imports are traversed for all projects of the closure, not only for the root | The former reference-only path omission is closed. The ProjectReference properties are not taken into account; the new counterexample A01 is below. The legacy completed admission also remains. |
| RF09 / `dc4f725a45be` | Load checks the entry point, the local levels, the numbers of the neighbours and the agreement of the entry depth with MaxLevel | 8 former refusal cases and 12 saved queries pass natively. The two cross-node inconsistencies of A02 are still accepted. |
| RF10 / `2c3c1ca92725`, `679280e7008a`, `6424c13cee0b` | Two callers diagnose an unreachable/switched-off convergence; a coverage of invalid settings is added | The source and the test cases are present; the native helper confirms the third observation. The caller suites were not performed here; a gain of the training/the speed is not established. |
| P53 / the former transfer of 31.10 | A syntax-invalid batch is rejected before the first write | The narrow result is preserved. A typed-invalid JSON, a late train/eval/cancel/publication failure are not closed by the syntax pass. This is RF01, not a refutation of the transfer that was made. |

In RF05 an architectural decision is taken: owned dictionary predicate IDs, an explicit unknown and its share, a noticeable cold fallback; the bypass of the injected router in the facade is a separate work. The old "the decision is not chosen yet" is outdated. **The decision requires a measurement passport before a product edit; the introduction and the measurement are not performed.** The source is `required-changes.md#architect-decision-trained-routing-to-semantic-compiler` at the named SHA.

## 3. The new errors and the exact limit of the reproduction

### A01 — the signature sees the path of the project but loses its actual properties

**Owner:** `experiments-v2/_runners/run-binding/New-RunBinding.ps1::Get-RunBindingSourceClosure`, `Get-RunBindingProjectEvaluation`, `Get-RunBindingImportClosure`.

A synthetic Parent refers to a Child with `AdditionalProperties="AuditSwitch=enabled"`. In the Child the import `enabled.targets` connects `Conditional.cs` only with this value. The real build of the Parent is successful, its answer is 42; an explicit MSBuild evaluation of the Child with this property returns Anchor.cs and Conditional.cs. The real SourceClosure returns only Program.cs and Anchor.cs, failures are empty. The queue and visited store the path without the set of global properties; the metadata of the reference are not passed on.

**Consequence:** the closure does not correspond to the really built instance of the child project. A repair of all import paths by itself does not close this. **Not proven:** a successful full Invoke-BoundRun with an unsigned substitution. On the Linux in use the current preprocess parser does not recognize Unix paths and gives IMPORT_GRAPH_EMPTY; it closes the launch and does not silently let it through. Portability and the completeness of the build instance are different questions.

**Closing it:** RF02 by 114 means identity=(path, effective global properties, target framework/runtime), a transfer of the metadata of the reference, all the actual instances; a negative change of the conditional file/import must change the signature or refuse before the child. Do not impose a home-made imitation of MSBuild where an evaluated graph is needed.

### A02 — the numbers of the neighbours are checked, the membership in the level is not

**Owner:** `06.VectorSearch/HnswIndex.cs::Load`.

On a copy of the real eight-node S0 P2101 Load accepts: (1) an edge of the entry point at level 1 to an existing node that has only level 0; (2) a non-entry node whose depth is above the declared MaxLevel. All the numbers are within the admissible limits, and the entry point agrees with its MaxLevel, therefore the new local checks pass.

**Consequence:** a usable instance is issued with a contradictory navigation. The audit did not add new nodes to it and does not claim a measured crash of Add or a frequency of a wrong answer. The proven violation of the admission contract is enough. The acceptance of RF09 must check the cross-node level existence and the maximum over the whole graph. A symmetry of every edge is not required: pruning admits directed links.

### A03 — P85: the common training budget is recorded as the budget of the main panel

`P8501/Program.cs` makes 2 Train in CheckFaithful(k1/k5), 1 main Train and 2 Train in the production panels(k1/k5). Their saved outputs confirm the execution; `budget.actual.trainCalls` and its writer all the same contain 1. The checked total 5=1+2+2 is reconstructed from the control flow and the receipts and not from a new instrumented run. The main subject numbers stay right. In the [effective corrections](../../../../experiments-v2/_audits/2026-11-01-post88-transfer-audit/effective-corrections.json) a correction with the hashes of the original files is recorded.

### A04 — P82: the promised independence after the codec cannot be checked from the raw

In each arm there are 54 exam rows without a current vector; the TRAIN95/70 vectors are saved. The card already required these data. The value of overlap is NOT_RECORDED. A dissimilarity of files and other names of the methods do not remove matches at the level of the features, as P83 directly showed. A possible pure reconstruction will have a separate origin and will not stand in for the missing observation of the original process.

### A05 — P88: a class name instead of the identity of the trained tokenizer

after.json contains `01.Tokenizer:BpeTokenizer`, but not the bytes/hash/actual vocab size. Only a part of the Manifest is serialized; UnitId/UnitRole/DomainTag are not saved in it. The requirement of the card is not met. This is a gap in the identity of the state; a cold restore was not required in PRIMARY and its absence is not considered a violation. The result of the prototype 3/6→6/6 stays reproducible from the rows.

### The already known remainders and the lifted restrictions

- **P87:** metrics have 5 sensitive families against 4 in the already corrected report. The RNG envelope includes the step; a change of it is not equal to a shift of the randomness. The correction must be a machine one and linked with the original digest. `ModelForwardCalls=-1` stays unknown, not 0.
- **RF02 legacy terminal:** the actual Request-RunBindingLaunchAdmission rejects the fixture without the flag and admits the same completed fixture with ContinuationAuthorized when a claim is absent. This is a confirmation of an old remainder; the child was not launched. A match of the archive bytes does not prove the right to execute the training anew.
- **P64 denominator:** the value correctOverAnswered=2 is already analysed in 111. Correct are 4/4 outcomes, 2/2 answers, 2/2 refusals; a new finding is not ascribed to it.
- **P88 unpublished sources:** the old blocker is lifted: all 6 original SHA256 preflight match the published dbf4c99, including KnnLogicalUnit and IKnnAnswerSnapshot. Do not require a repeated publication of already available bytes.
- **The normalization incident:** the cause and the restoration of the starts are already described by the authors. This audit did not edit start/binary/raw. A reconciliation of a Git LFS pointer does not confirm the availability of its payload; the full size of the historical damage is not re-attested here.

## 4. The last seven experiments: what they really prove

| Experiment | Independent recalculation | The transfer and the limit of the conclusion |
|---|---|---|
|82 | A42/54, B38/54; Q1/Q2 at 15/16 each, Q3/Q4 at 6/11 each against 4/11 | The tail of the second file carries a useful exposure. A gain of the whole-file split is absent. 4 attempts: 8 fits, 432 native EXAM Predict+16 probe. |
|83 | k1:3/4→4/4; k5 with 4 pairs:2/4→2/4; k5 with 24 records:3/4→4/4 | 4/4 EXAM are feature-equivalent to TRAIN. In total 120 Predict. On dbf4c99 MethodKnn was Body-only; after the main audit the source was corrected by 2df183ae, see the late addition. |
|84 | Twin distance.4→0, arity distance0→0; leave-own-form-out1/4→2/4, constant2/4 | Normalization and arity are different candidates. 58 Predict. There is no proven gain over the constant baseline; the product is not changed yet. |
|85 | Exact obligations2/4→4/4, missing Async2→0; k5 scalar0/4 and conflict4/4 | A contract between the label and the obligations plus a consumer is needed. 5 Train, not 1. The production admission is≥4 pairs and k5; k1/toy2 do not replace it. |
|86 | Finite differences6/12→12/12; for the weight.25 the old/new multiplier is 4, for 1 it is 1; full answers0/4 | The current formula is confirmed, this is not a new transfer. A zero-mask private helper does not prove a defect of the guarded exact entry; legacy/evaluation require a separate address. |
|87 | A400→401, B400→400; B permits/reservations/gate0, profile mismatch; 4 sensitive families; answers2/4 | An early refusal of a concrete entry was performed. The late rollback and a new skill are not checked. |
|88 | A3/6→B6/6; EXAM1/2→2/2; unsupported sources3→0; guards4/4 before the learner | The prototype consumes the actual context. The ordinary integration of T34 is not performed; the historical diagnostics compiles a snapshot of the product. |

The additional calls of P82–P84 are named in the reports. In the published tree no recipe changed in advance and linked with them was found. This is a lack of a checkable link between the permission and the budget; the absence of an external order from the user does not follow from it. The numbers of the model and the correctness of the execution are assessed separately. The full analysis and the line addresses are in the [independent note](../../../../experiments-v2/_audits/2026-11-01-post88-transfer-audit/experiment-audit.md).

## 5. What now has to be done

[The plan 114](114-post88-addressed-repair-plan-2026-11-01.md) keeps the RF-ID and separates the documentary closing already now, the repair of the meter/the protection and the future product transfers. [The matrix 115](115-post88-card-hardening-and-coverage-2026-11-01.md) shows 53 cards strengthened in an addressed way and the common rules checked for their applicability. All 37 cards of the range P89–P125 are covered, but P125 stays an already performed alias. This is not a new queue of 37 launches.

The current work publishes the audit, the correction receipts, the concrete criteria of the repair and the additions to the cards. **It does not declare as performed the product corrections from 114, the full native suites, the loading of an unavailable LFS payload or repeated training.**
