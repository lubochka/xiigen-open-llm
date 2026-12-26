# 107. Audit of the execution of the transfers and of the accuracy of the experiments — 1 November 2026

## The result

In queue 102, **6 DONE / 2 PARTIAL / 1 OPEN / 1 CONDITIONAL** are accepted. The new commits really closed the default ownership of KNN, the memory ownership of RouteClassifier, the wrong backward of ProbeNN and several narrow transfers of the translator. Their repeated implementation is not assigned. However, "8 of 10 closed" in 103 considers the presence of an implementation sufficient: R6 keeps two gaps of the launch contract, R7 keeps the error of a constant tie. The presence of separate evaluators and of a launch claim is useful, but the original acceptance of these rows is not yet fully done. [S103], [S102], [S30], [SB], [SB-limit]

The current package contains the audit, [the addressed plan 108](108-addressed-repair-plan-2026-11-01.md), [the map of the card strengthening 109](109-card-hardening-and-coverage-2026-11-01.md), a recalculation of the saved observations and source probes. It does not declare the future product corrections already done. The scientific queue and its NEXT remain with the execution index.

**The checked slices:** core `790228c256168a336b01abae4387e28391048c0c`, branch `codex/dpo-implementation`; planning `1bec1b8907a87dc2f768bb950a488732ff925a00`, branch `llm_plan3`. Before the publication the remote heads are reconciled again. The audit takes into account the commits of 30–31 October listed by the owner, including P81; the old local head is not used as proof that a correction is absent.

## 1. How it was checked and what the status means

The sources of the owners and of the direct consumers, the changes of the commits, the assigned cards, the saved JSON/answers/logs and the limits of the positive controls were checked. The skills from `docs/skills` were applied: architectural classification, intent-to-plan/phase-planning, code-examination, plan-review/plan-self-validation, prompt-patch-authoring and human-readable-architecture-audit. First a deterministic defect of a conversion/check was separated from a hypothesis about the quality of training; then the path from the input to the consumer was traced.

One separate reviewer checked the product owners; root checked his findings, the runner and the experimental numbers. This is not a full independent re-implementation of all experiments. **.NET and PowerShell were not launched here; new training 0; restorations of binary checkpoints in a fresh process 0.** The saved foreign test receipts below are a readback, not results of a new test run.

[recompute_evidence.py][ER] performed 113 arithmetic/structural checks over 26 input files: a recalculation of P67/P68/P72/P74–P81 and explicitly designated analogues of P30/R6. [product_source_probes.py][EP] independently checks the logical consequences of five current C# owners. Both scripts use the Python standard library and do not call a learner. The SHA-256 and Git blob hashes of the files read are saved next to the results. The number 113 refers to the checks of this reader, not to 113 native tests and not to 113 scientific confirmations.

Terms: **DONE** — a specific requirement of the queue is accepted within the checked boundary; **PARTIAL** — a part of the mechanism works, a named counterexample remains; **OPEN** — the promised path is not closed; **CONDITIONAL** — a separate empirical assignment is still required. An executed negative/indistinguishable experiment keeps its execution status, it does not turn into "was not launched" or "everything is a failure".

## 2. Reconciliation of the current queue 102

| ID | Status | Ground and remainder |
|---|---|---|
| R1 | DONE | The normalized example ID guard was accepted by the former audit; there are no new grounds to reopen it. This is not a guard of duplicates of another TranslationKnnStore. |
| R2 | DONE | `e10c305b9b59`: the default of an unknown mutable answer requires an explicit snapshot policy; saved acceptance 41/41. A disk checkpoint does not follow from this. |
| R3 | DONE | The dataset router owns copies of the input features/labels. The neighbouring RouteClassifier is now also corrected by a separate commit. |
| R4 | DONE | A refusal of a new router batch does not clear the accepted memory; valid replacement is preserved. This is not a transaction of TranslationMachine. |
| R5 | DONE | The RNG comparison goes by fields/entries/cursors. The formerly accepted row is not reopened. |
| R6 | PARTIAL | `087ed2b9cea` added the claim, the caller binding and the dependency checks; 27/27 saved controls. Not covered are imports of reference projects only and a legacy terminal without a new claim at continue; A02 below. |
| R7 | PARTIAL | The evaluators P30/P40 are implemented. P30 still counts the absence of strict dominance as proof of a crossing; A03. The working P40 is not assigned again. |
| R8 | DONE | The hash-bound effective reader P31 already exists; the former correction 6/21/4/25 is read through it. |
| R9 | OPEN | `29.SemanticCompilerPipeline.Compile` calls the string keyword overload; the trained int overload remains outside this ordinary path; A05. |
| R10 | CONDITIONAL | Only the remaining distinguishable empirical question after the relevant repair. This audit does not give permission to repeat completed Train. |

R1/R3/R4/R5/R8 here keep the accepted acceptance 104; a repeat of the full former native set is not claimed. R2/R6/R7/R9 were reconciled with the current owners. Therefore this table is more honest than both the old 5/3/1/1 and the late 8/0/1/1. [S102], [S103], [S104], [SK], [SR], [SB], [S30]

## 3. What was really transferred

| Transfer | What is confirmed | Limit |
|---|---|---|
| Default mutable KNN | The policy resolver refuses before the memory is built; 41 saved PASS. | Explicit Shared remains an explicit choice; persistence is a separate contract. [SK] |
| RouteClassifier ownership | The full `ownedRows` row is built before `_train = ownedRows`; the arrays are copied. | Does not solve empty inference and the wiring of `Compile`. [SR] |
| ProbeNN backward | `dH` and `dEmb` are computed before the change of W2/W1; the saved finite-difference acceptance: max absolute error2.826×10⁻⁷. | The derivative of a small network is checked, the quality of the subject task is not promised. [SNN], [SNN-r] |
| Exact translation memory | The composite topic/source key, writer/reader/import; addressed acceptance 8/8, 3 addresses for 3 lessons, fresh-load4/4. | P51 is closed in the narrow scope of the key; the same-key revision P67 and fallback isolation are separate questions. [SE], [ST], [SE-r] |
| EN→RU `can't` | The source-side polarity guard of KNN; addressed 3/3, cold→trained→reload0/4→4/4→4/4. | The whole cascade, any languages, quotes and a compound negation are not proven. [SL], [ST], [SL-r] |
| A syntactically unreadable batch row | A preflight of all known trainable JSON before the live mutation; addressed 3/3, the rejected-state hashes match. | Syntax is not equal to typed validity and late atomicity; A01. [SM], [SM-r] |
| WikiTrace pair | `pair.A`, `Chosen`, `Rejected` really reached the metric conversion; 50 combined model vectors are saved instead of 5 templates. | Combined uniqueness does not prove prompt-only distinguishability or an improvement of the learned model. [SW] |
| DataLoader stride and tail | Default stride=sequence length; an explicit 1 keeps the old comparison; the tail-aligned window reaches the end of the shard. Saved: 135 PASS, 2 SKIP, 0 FAIL. | In P68 the coverage and a small loss gain were measured, a speed-up of the wall time is not proven. [SD], [SD-r] |
| Memory of formulas and the share of refusals | Unknown→`EXPRESSION_NOT_IN_MEMORY`; E13B distinguishes `exact_match`, `answered_not_matched`, `expression_not_seen`, `execution_failed`; abstention is counted directly. | The former defective metric does not make all nonmatches refusals. Saved addressed suites8/8, 7/7, 7/7; related 47/47 and 85/85. [SF], [SF-e], [SF-r] |
| E28 project key | `(Project,Current)` and the found flag really exist; the legal label 0 is separated from no entry. | The experimental owner is corrected, a ProductHost transfer is not proven; the current `Run` has A04. [S28] |
| E30 current action | The current predicate was added to the address, and not next/gold; 44 coordinates, saved 9/9. | The native experimental cache is corrected; the ordinary product consumer and its effect are not proven by this. [S30cache] |

## 4. The remaining errors and the concrete consequence

### A01 · P1 · Partial atomicity of TranslationMachine

`ValidateStructuredBatchRowsReadable` performs `JsonDocument.Parse(json)`. The typed `JsonSerializer.Deserialize<ExecutorInput>` is in the trainer, and `MeasureHeldOutAccuracy` comes after the write of the training rows. The valid JSON `42` passes the syntactic preflight, but is not an ExecutorInput. After the first lawful row a second row of this kind can refuse when the live memory has already changed. A separate late failure is an unreadable held-out after a successful train row: the preflight skips the held-out. [SM], [ST]

This is a source-confirmed boundary of the transaction that is not closed, **not a new natively reproduced run**. The syntactic guard P53 works and remains accepted. Correction 108/RF01: the typed staged runtime as a whole, the late check inside it, one publication. Extended to P53, state/restore and orchestration cards; check the state immediately after the refusal, before the repair-fit.

### A02 · P1 · R6: incomplete scope of build inputs and legacy continuation

`Get-RunBindingSourceClosure` traverses ProjectReference, but `Get-RunBindingRealImportGraph -ProjectPath $fullProject` is called once for the main project. `.props/.targets` that are connected only by a reference project are not part of this preprocess. The execution report C01 itself, point 6, directly admits the limitation. It is still possible to change only such an import without a change of the recorded root import graph. [SB], [SB-limit]

`Test-RunBindingArchivedStatusAdmits` checks the JSON parse and the equality of the SHA of the copy/live status; it does not read the content of the training stage. `ContinuationAuthorized` skips terminal markers. If a historical completed attempt does not have a **new** launch claim yet, the admission goes into `CreateNew`; the further path of P50/P52 provides for a full learner executable when the other gates are passed. On the checked SHA both full scripts are now stopped by an independent source-pin DRIFT before the build: this is saved separately in `runner-pin-readback.json`. Therefore a defect of the admission is proven, and a real repeat of the training through the whole current script is not claimed. The present `process_started=true` claim, the live/unknown owner and a foreign archive are protected correctly; the counterexample refers to a terminal without a new claim. The source path and a Python state analogue with positive guards were checked, not a real repeat of the training. [SB], [S50run], [S52run], [ER]

The acceptance 27/27 is kept within its limit. Correction 108/RF02: migrate/deny a legacy terminal for a training launch; finish the report reader-only; compute imports for all actually built projects and configurations. The ban on a repeated Train is not bypassed with a new child ID.

### A03 · P1 · P30 accepts a constant tie as an informative factor

In `AlphaPanelEvaluator`: `crossoverFree = sameWinner && positiveMargins`, then `withCrossover = rowVerdicts.Count - crossoverFree`. The candidates A=(1,1), B=(1,1) give a constant tie at any alpha and the same winner A by the ordinal tie-break. Margins0, therefore the present formula counts a "real crossing" and `INFORMATIVE_FACTOR_PANEL`. This is a logical error of the complement of a set: the absence of a proven strict dominance does not prove a crossing. [S30]

The source analogue reproduced the false positive and two controls: a strict dominance is really indistinguishable, a real crossing changes the winner. Correction 108/RF03 computes the actual change of the assigned observable on the assigned alpha and separately marks tie/unknown evidence. The existence of the evaluator no longer closes R7. The repair needs no new training. [ER]

### A04 · P1 · The key of E28 is corrected, but `E28.Run` does not measure the adaptation

The current `genericPairs` is built from `projectA.Concat(testFiles)`: the exam entered the training of the common model. `adaptedModel` is trained only on the keys of project A, and all testFiles got project B. Therefore on the whole exam enhanced is forced to read the same generic fallback. Besides, the predicates are first joined across files and only then `Zip`: false transitions across the file/project boundary arise. [S28]

A source-equivalent fixture, whose input is already extracted predicates, gives 0 adapted hits/5 exam pairs, 5/5 test pairs inside the generic training, 5 cross-file edges/11. This is a demonstrator of the algorithm, not a measurement of the native C# corpus. The historical planning finding N37 already described leakage and cross-file; the new project key did not remove them and made the zero treatment reachability explicitly checkable. [EP], [PN37]

Correction 108/RF04: a real ProjectId regardless of the split role; TRAIN/EXAM by source files inside the assignment; pairs separately by files; nonzero adapted hits; a negative control switches the improved lookup off and changes a row assigned in advance. **P72 3/4→4/4 remains a useful measurement of a key collision** on its own host, and not the corrected `E28.Run` as a whole and not a proof of a ProductHost gain.

### A05 · P1 · The neighbouring router and the ordinary consumer

`29.SemanticCompilerPipeline.Compile` calls `Classify(string[])`; the trained memory is read by `Classify(int[])`. The connection of the learned route R9 is still absent on the named path. Another `23.SemanticCompilerAdapter` is not declared broken or absent: this is a different consumer, and it needs its own trace. [SP], [SR]

The learned int-overload29 has no empty guard. For k1 and `[1]→PLAN`, `[2]→ARCH` an empty request is equally far from both; a permutation of the lessons changes the answer PLAN↔ARCH. The Python analogue confirms the order of the choice. The corrected `22.PredicateDatasetRouter` is not reopened here. The preserved ownership of the arrays of 29 is not cancelled either. [SR], [EP]

Correction 108/RF05: a typed no-evidence and an assigned downstream fallback; one public raw request before/after a controlled learned-label intervention, the real schema and instance identity. A check of one internal overload does not close `Compile`.

### A06 · P1 · Two different defects of TranslationKnnStore remain

1. `AddPair` does an append; one lesson is added under full/prefix/structure. When the signatures coincide, it takes several of the k places. The corrected normalized ID in another KNN does not correct this owner. P60 proved 12→8 memberships and 3→4 unique neighbours, but the ordinary exact source route masked the answer gain. [SKNN], [ST], [P60]
2. `if (full.Count > 0) return full;` ends the tier search before the executor target compatibility. A full tier with an English answer for EN→RU can be rejected as a whole later, while the admissible Russian prefix is no longer read. P64 shows a component gain; public panel2/2 in both arms goes through the exact path. The source polarity P55 is a different guard. [SKNN], [ST], [P64]

RF06 sets a stable lesson identity before the cap and the eligibility before the end of the tier. A coincidence of text does not replace identity: different lessons and a same-ID revision must have an explicit policy.

### A07 · P2 · Empty controls and a zero denominator must not be counted as a successful check

In P79 `positions_with_empty_mask_in_both_arms=0`, `identical_answers=0`, `violations=[]`, but `passed=true`. At the 50 assigned positions the control is not exercised; the correct status is **UNEXERCISED**, and the conclusion about identical masks/answers on the main panel remains valid. This is not a reason to change the panel automatically and to retrain the model. [P79-c], [ER]

In P80 the correct definition of retention uses `rawPresent ∩ normalized` in the numerator and raw-present in the denominator. On 45 rows 75/75=1; 0 lost. In the main set there are no raw-empty rows. `MarkerReportArmB` prints n/a for rows, but for the aggregate with `denominator==0` it returns a numeric 0. A future wholly-empty input must get null+UNMEASURED, and not 0% quality. The definition of the numerator also changes: "only the denominator was corrected" is too narrow a wording, although on this panel the numerators are equal to 75. [P80-src], [P80-m], [ER]

The P77 runtime manifest has four `ФАЙЛ_НЕ_НАЙДЕН` (FILE_NOT_FOUND) for the local seam paths; the pre-build `source-pins.txt` contains their hashes. This is a divergence of two writers of provenance, and not proof that the sources are absent or that 3/3 and 0/3 are false. The repair of the reader must reconcile the old hashes/bytes and give one effective source map, without a new fit. [P77-pin], [P77-pre]

### A08 · P1 for the general admission · the broad acceptance of the translator remains red

| Saved runner | Before | After | Addressed new tests |
|---|---:|---:|---:|
| FIX-P53-BATCH-JSON |313 PASS,2 FAIL/315|313 PASS,2 FAIL/315|3/3|
| FIX-P55-SOURCE-POLARITY |313 PASS,2 FAIL/315|313 PASS,2 FAIL/315|3/3|
| FIX-P51-TOPIC |301 PASS,1 FAIL/302|301 PASS,1 FAIL/302|8/8|

The first failure: `TranslationDpoTrainerBridgeApiBoundaryTests.TrainWithStepMany_HasNoUndocumentedPublicDirectTrainerMutationOverload`, 2 overloads are expected, 3 are found. The second one: `TranslationDpoTrainEvaluateRunnerTests...UnsafeParentsFailBeforeTraining("corrupt")`, `CANDIDATE_INVALID` is expected, `MANIFEST_INVALID` is received. [SE-r], [SL-r], [SM-r]

Both were present before the transfers: this is **not a proven new regression** of topic/polarity/preflight. But they forbid declaring the whole affected gate green. RF07 requires deciding the API/admission contract and checking that the corrupt fixture reaches the declared gate, with no-mutation preserved; expected must not be changed for the sake of green.

### A09 · P1/P2 · The debts of saving the state and of HNSW remain separate

Plan 105/C05 required the actual typed state of P50/P52. The current C01 does not implement this automatically: a launch manifest and output hashes are not a serialization of the learner. For the binary files available through the GitHub connector LFS pointers are met; this audit did not materialise the payload and did not execute a fresh-process restore. This is **not a statement that the payload is lost**, and not a permission to replace it silently with a new model. [S105], [SB-limit]

The current `HnswIndex.Load` checks the collections and the sizes, then assigns `_entryPoint = data.EntryPoint` without checking the topology bounds. The old counterexample104 (one-node index, EntryPoint99) remains applicable to this source; a native repeat is not claimed here. The saved length/ownership guards remain useful. RF09 transfers the actual typed persistence and the load-topology admission separately. [SH], [S104]

## 5. What exactly the late experiments showed

Each row refers to its own appointed host/state/panel. A small useful axis is not reduced to zero because a full product gain is absent; a zero gain is not renamed into training either. Raw and historical reports are not rewritten.

| Experiment | Confirmed observation | Correct limit and next question |
|---|---|---|
| [P55][P55] | Polarity: primary3/4→4/4, wrongAccepted1→0. | A narrow law check; the late native `can't` transfer is accepted separately. |
| [P56][P56] | Whole-token verifier primary3/4→4/4, edge2/4→4/4. | Actual5 lessons/42 checks against 1/14; the native tokenizer signature and the controlled signature differ. Do not claim that the whole Flow is corrected. |
| [P57][P57] | The semantic scorer did not change the verdicts on the actual exact-copy answers. | There is no observed semantic gain; the scorer sensitivity on an artificial panel is a different axis. |
| [P58][P58] | After the feedback both memory states coincide, 1/8 against 1/8; cold0/8. | The feedback reached the lesson, but no difference of the acquired state arose. Supplemental fits do not substitute the original arms. |
| [P59][P59] | The new lesson is available after a reload, the old panel19/24 is preserved. | Actual80 Flow calls against 54; the exact metric does not prove that the politeness is preserved. |
| [P60][P60] | Membership12→8, unique top-k3→4. | A gain in the availability of neighbours; the exact bypass does not allow an answer gain to be claimed. |
| [P61][P61] | An unknown tail is lost in the address; adding the tail distinguishes the lessons. | The experimental writer is not equal to a corrected product writer; OOV/collision/ordinary path separately. |
| [P62][P62] | An extra signature tag lowers the admission threshold and admits a foreign answer. | Check the monotonicity on an unknown source and a real reader, not only a familiar exact answer. |
| [P63][P63] | A symmetric source measure closes one gate, but the cascade still lets a foreign reservation through. | A useful component check does not close an end-to-end law. |
| [P64][P64] | Eligibility inside the tier finds an admissible lower candidate; ordinary2/2 in both arms. | Distinguish a candidate gain and a masked public outcome; A06. |
| [P65][P65] | History similarity discards the opposite meaning; a manual passport allows the contrast. | This is an assigned oracle of the admission, not a learned semantic deduplicator. |
| [P66][P66] | Jaccard0.75 for the negation contrast; the filter removes the check of the meaning. | report/admission policies are compared on the same 6 predictions, not new training. |
| [P67][P67] | A2/2, B1/2; the reload preserves both outcomes; confidence0.9900 for the right and the wrong one. | The problem of the revision order under the same address is not removed by the topic key by itself. |
| [P68][P68] |4 updates/arm; input positions7→16; loss6.74650749→6.73708502 (B−A=−0.00942246). | Coverage gain2.286×; wall45.1→66.3ms does not prove a speed-up. The additional exam dataset build is disclosed. |
| [P69][P69] | Long sources with the same 64-token prefix collapse; the short controls are distinguishable. | The saved wrong retrieval proves the harm of this loss of context; a generalised new encoder is not chosen yet. |
| [P70][P70] | Owner-aware memory2/4→4/4. | The permutation of the fields restores the known mappings; this is not unseen generalization. The native conversion transfer is a delivery of fields, not a measured DPO gain. |
| [P71][P71] | Both alphabets 1/2, like the constant baseline; the causes of the indistinguishability are different. | In one arm there is an input alias, in the other the candidate words are not encoded. Rebuild readings are a reconstruction without Train, not a new independent attempt. |
| [P72][P72] | EXAM3/4→4/4, train controls9/12→12/12; 4 gained rows, 0 lost. | Exact-key disambiguation; the unknown-project gate is prescribed equally. Do not carry this over to A04. |
| [P73][P73] | Neural conditioning EXAM.75→1 and train.75→1, 2400 updates/arm. | An equal dimension does not mean that it is free; show timings/allocations separately. This is a probe learner, not ProductHost. |
| [P74][P74] | Coverage9/12=.75 unchanged; lawful answers4/4→3/4; confidence.7483 does not distinguish a wrong one. | A falsification of the proxy as a guarantee of retention; training after the corruption 0. |
| [P75][P75] | Historical support violations3/10, current0/10; one historical failure through TextGenerator. | In total 24 sampler calls with 4 greedy baseline. Support law ≠ sign accuracy; a new sampler fix is not required here. |
| [P76][P76] | Replacement chars5→2; 3 bytes removed; strict valid0/4→2/4. | The full label is 0/4 in both after the assigned truncation; 400 SFT updates. The interior damage remains visible. |
| [P77][P77] | Original3/3 without LOW; a separate rare LOW0/3. | It must not be subtracted as a −100pp drop of the model; the model is one, the denominators are different. Source map A07. |
| [P78][P78] | window1:3updates/3monitor calls; window5:5updates/1call; correct2→2 both. | A native cadence, not a moving-average window. The monitor calls are reconstructed from the losses; a live hook is not claimed. |
| [P79][P79] | The masks and the answers coincided: 46/50 both, blocked0, divergent0. | Structural leakage exists, its effect did not show on this panel. The empty-mask control is UNEXERCISED. |
| [P80][P80] |75 saved markers: 75/270=.27778 against 75/75=1; 0 lost. | A correction of the definedness of the metric, not training; the zero-aggregate edge A07. |
| [P81][P81] |d(T1)=1.89036894, d(T2)=+0.17209435, contrast1.71827459. Preference3/6; actual2/6. | The pair of both right signs was not obtained; 2 actual successes were there already before the 4 updates. The dependence on the prompt is measured, the acquisition of a two-sided skill is not proven. |

P78 source trace: `DefaultLogicalCapabilityTrainer.ConvergenceMonitor` delegates to `DpoConvergenceMonitor`; `_windowSteps` increases the counter there. `LogicalDpoTrainingUnit` itself calls the monitor only at `step % windowSteps == 0`. At max=window=5 there will be one comparable observation; this is not a check of the average over 5 steps. The P81 logits are recalculated by the reader, argmax is checked separately from the restricted +/- preference. [SCVG], [SCVG-call], [ER]

## 6. How the errors will stop being reproduced in the assignments

In the cards, next to the original recipe, concrete positive/negative controls are added: a late typed/held-out failure; an old terminal/no claim; a reference-only import; a constant tie; zero representation of a class; an unused improved shoulder; source/file boundaries; a prompt-only view separately from the targets; a refusal/a wrong answer/an execution error; a same-key revision; the difference between coverage and correctness; the sign of each preference pair. The full map and the hashes of the old/new body are in 109 and the accompanying JSON.

The acceptance of an experimental host remains proportionate to its task: seam/copy is admissible if the factor and the limit of the conclusion are honest. An ordinary product consumer is mandatory **for a claim of a transfer into the product**, not for every cheap experiment. An already measured raw is not "corrected" by a new fit; an empty control is marked as not exercised, and a new assignment is required only when the answer to the remaining question is really needed.

## 7. Limitations of the coverage

This is an addressed audit of the current transfers, of the series 55–81 and of the related future cards. It does not declare all 561 entries planning/possibleDifs or the whole solution deeply checked. The archive title/statuses are preserved with an explicit current addition. C05 persistence is not closed by the mere presence of an LFS pointer, and the absence of a local payload is not declared a loss on the server. The native acceptance of the new counterexamples remains in 108; the current audit code checks only its stated arithmetic and source logic.

## Sources of the pinned slice

[S102]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md
[S103]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/103-transfer-queue-commit-mapping-2026-10-30.md
[S104]: 104-transfer-and-experiment-audit-2026-10-30.md
[S105]: 105-addressed-repair-plan-2026-10-30.md
[S30]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P3001/verdict/AlphaPanelEvaluator.cs
[SB]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/run-binding/New-RunBinding.ps1
[SB-limit]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/C01-RUN-BINDING-attempt-0001/not-proven.md
[S50run]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P5001/Run-Experiment.ps1
[S52run]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P5201/Run-Experiment.ps1
[SK]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs
[SR]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/29.SemanticCompiler/Routing/RouteClassifier.cs
[SP]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs
[SNN]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs
[SNN-r]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/C04-PROBENN-BACKWARD-attempt-0001/gradient-receipt-attempt-02-AFTER-FIX-green.json
[SE]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/27.TranslationDomain/TranslationExactSourceKey.cs
[ST]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/27.TranslationDomain/TranslationTrainedUnits.cs
[SM]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/27.TranslationDomain/TranslationMachine.cs
[SKNN]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/27.TranslationDomain/TranslationUnitContracts.cs
[SL]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/27.TranslationDomain/TranslationMemorySourceLaw.cs
[SW]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/42.ProjectWikiDomain/WikiTraceAggregatorTrainingPipeline.cs
[SD]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/02.DatasetPipeline/DataLoader.cs
[SD-r]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/TRANSFER-DATALOADER-STRIDE-attempt-0001/step-07-final-state-all-affected-checks.log
[SF]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs
[SF-e]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/35.ExperimentsV2/Experiments/E13BHeldOutValidation.cs
[SF-r]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/FIX-ABSTAIN-REASON-IN-SUCCESS-ENVELOPE-attempt-0001
[SE-r]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/FIX-P51-TOPIC-attempt-0001
[SL-r]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/FIX-P55-SOURCE-POLARITY-attempt-0001
[SM-r]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0001
[STests]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/Tests
[S28]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/35.ExperimentsV2/Experiments/E28ProjectAdaptor.cs
[S30cache]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/35.ExperimentsV2/Experiments/E30PredicateCache.cs
[SH]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/06.VectorSearch/HnswIndex.cs
[SCVG]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/11.DPO/DpoConvergenceMonitor.cs
[SCVG-call]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/18.CapabilityTraining/LlmIngredientLogicalUnits.cs
[PN37]: https://github.com/lubochka/xiigen-planning/blob/1bec1b8907a87dc2f768bb950a488732ff925a00/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/37-NEW-E28-PROJECT-ADAPTOR-TEST-LEAKAGE-AND-CROSSFILE-2026-10-16.md
[ER]: ../../../../experiments-v2/_audits/2026-11-01-transfer-audit/recompute_evidence.py
[EP]: ../../../../experiments-v2/_audits/2026-11-01-transfer-audit/product_source_probes.py
[P55]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P5501/results/attempt-0001
[P56]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P5601/results/attempt-0001
[P57]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P5701/results/attempt-0001
[P58]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P5801/results/attempt-0001
[P59]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P5901/results/attempt-0001
[P60]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6001/results/attempt-0001
[P61]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6101/results/attempt-0001
[P62]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6201/results/attempt-0001
[P63]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6301/results/attempt-0001
[P64]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6401/results/attempt-0001
[P65]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6501/results/attempt-0001
[P66]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6601/results/attempt-0001
[P67]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6701/results/attempt-0001
[P68]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6801/results/attempt-0001
[P69]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P6901/results/attempt-0001
[P70]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7001/results/attempt-0001
[P71]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7101/results/attempt-0001
[P72]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7201/results/attempt-0001
[P73]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7301/results/attempt-0001
[P74]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7401/results/attempt-0001
[P75]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7501/results/attempt-0001
[P76]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7601/results/attempt-0001
[P77]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7701/results/attempt-0001
[P78]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7801/results/attempt-0001
[P79]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7901/results/attempt-0001
[P80]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P8001/results/attempt-0001
[P81]: https://github.com/lubochka/llm_mvp_core/tree/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P8101/results/attempt-0001
[P79-c]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7901/results/attempt-0001/controls.json
[P80-src]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P8001/Program.cs
[P80-m]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P8001/results/attempt-0001/metrics.json
[P77-pin]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7701/results/attempt-0001/source-pins-runtime.json
[P77-pre]: https://github.com/lubochka/llm_mvp_core/blob/790228c256168a336b01abae4387e28391048c0c/experiments-v2/RP01-MICRO/P7701/results/attempt-0001/source-pins.txt
