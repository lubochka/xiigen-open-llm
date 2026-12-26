# Audit after P89: execution, real inputs and the limits of the transfer

## Late reconciliation before the publication — core630b2e7 / planning1384e815

During the preparation seven new commits were taken into account: a clarification of the report of P89, two refusals of RouteClassifier29, a check of the width of the HNSW construction and the results P90/P91/P92. The publication base is `630b2e797aedddd960d8b614386f57cc950a8526`; planning is `1384e8150f4b75e1d8eedee662b2ae29e3820150`. All the author's additions to required-changes and planning POST88 are preserved. RF02 and MethodKnn did not change; HNSW received the check of EfConstruction after the component probe. Therefore the former probe is pinned to the original source, and the late diff was checked separately by reading. The audit did not re-execute the scientific programs.

**Result of the publication: 45 corrected rows Q048–Q092; 59 evidence files; 92 rows with a recorded result and 34 assignments with the status DESIGNED out of 126 Q; the next one is Q093/P93-PRIMARY-01.** **20 cards** were strengthened by addressed edits: P37 and P90 were added to the original 18. The intermediate reconciliation at c4 gave 42/54 and 89/37; below it is called a historical stage, and the current navigation is brought into agreement with the result.

**P89.** The author's correction now directly acknowledges the fresh DPO optimizer from step 0, the limitation of the band of thresholds and the fact that the loss is computed before the update. This closes a part of the human report, but not the transfer of the unscaled loss into the product and not the absence of the training-forward/backward counters. Both arms had the same cold optimizer, therefore the local A/B stays meaningful. The clarification on 11 original JSON stays valid: these bytes did not change.

**P37 / RouteClassifier29.** The check of empty/null and the distance empty-empty=1 are really introduced. The author's oracle on a copy of the logic gave 16/16; new native tests are written, but the product build and their launch are not checked here. A product trained path exists: project 21 trains on seven lessons from the source, adapter23 calls the wrapper 12 and the canon 29. Adapter23 requires a non-empty profile and does not pass null/empty there, therefore the new refusal of the direct API by itself does not change this ordinary path.

Commit `657ce0bd` closed in the source the non-empty profile without common features: at min(distance) >= 1 NO_EVIDENCE_FOR_DECISION is returned, and adapter23 goes into the fallback. This is a refusal of KNN, not necessarily a refusal of the product to answer. The subcase is SOURCE_IMPLEMENTED; the ordinary native acceptance was not performed here. **The exact CODE_Q `[12,13,14]` still loses to a majority of distant neighbours with the unweighted k5**: among five votes there are two BUG against one CODE_Q. This is a conclusion from the exact source and the saved copy-oracle, without a new ordinary call. RF05a now refers to this remainder and to the acceptance. The original P37 PRIMARY over owner22 is not renamed into an experiment on owner29.

**P90.** By arms/gold A=6/12, B=9/12, C=8/12 are confirmed. On queries with a label all arms give 6/6. Without a label A gives 0 correct /0 wrong /6 refusals; B gives 3/3/0; C gives 2/2/2. In the transition B→C a refusal replaces one correct answer q2′ and one wrong q4′. The table and the differences in the published report are right; the phrase of the commit message about two eliminated wrong answers is erroneous. The metric wrong_confident does not use a confidence threshold, and correct_abstention counts refusals without an independent reference for a refusal on the main panel.

The three specialists have one class each: their direct constant baseline equals 100%, therefore it is not proven that these specialists distinguish intents by themselves. The card mixed the PRIMARY R-CODE and the historical D07/JWT/security-auth-v2, which is not in the assigned catalogue; the new upper requirement eliminates this mixing.

The full expense of the router, 42, with the initial plan of 24, gives 18 additional queries: 14 in arm C and 4 more negative controls of A/B. The value 14 in the budget describes only C. [The correcting record](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/effective-p90.json) is kept separately; the original raw are not changed. The author connects the additional arm with a separate order: the audit does not infer an absence of permission from the difference from the initial budget.

P90 also did not save selectedUnitId, the digest of the input on the side of the recipient and the identity of the trained tokenizer, which the card already required. The source confirms the passing of the query and the call of the native unit, but does not replace a receipt of this reading: the qualification here is EVIDENCE_INCOMPLETE. `comparison.json` is an LFS pointer; the recount uses the available arms/gold, not its payload.

The complete source/receipt hashes and [the late independent reconciliation](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/publication-late-review.md) are included in the package. The publication base630b2e7 is separated from the execution base of the probes c4d05a2. [The final source review](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/reviews/post-publication-delta-review.md) checks the new Route/HNSW changes; the previous review refers to 76c1276.

**The checked slice:** core `c4d05a27963fc3edb59f5f75bb097a1fc9936654`, branch `codex/dpo-implementation`; planning `66c3f370623cdc4a356f206717b21b6f1641ea55`, branch `llm_plan3`. Date: 1 November 2026. This is the next limited audit after [113](113-post88-transfer-and-experiment-audit-2026-11-01.md), not a repetition of its checks under a new name. On the original slice core coincided with the publication of 113–115; before the completion seven late commits up to 630b2e7 were taken into account. RF02, MethodKnn and the six listed translation transfers are not changed. The late HNSW diff closes EfConstruction, not the two checked links of the levels. In planning four reports about local slices and the addition POST88 at 1384e815 appeared.

## The main result

Real narrow transfers exist, but the description of the execution and a part of the acceptance boundaries remained unreliable. **In the published index 42 assignments that were already researched still stood as not executed; the common helper admits a change of additional and optional inputs before the real child process; a structurally damaged HNSW can preserve all the correct answers of the control panel.** For these cases checkable evidence and concrete repairs are saved. The main transfer of P83 is confirmed at the level of the unchanged component. P89 so far remains an experiment and a candidate of a product change: the ordinary monitor still receives the weighted Loss.

In the final package **documents and 45 rows of execution are corrected, 20 cards are strengthened, plan 114 is clarified and the local planning reports are annotated**. The product code, the existing scientific raw, the models and the saved starts were not changed. Training, scientific inference and optimizer updates were not launched. Small audit probes were really executed; their expense and limitations are given below.

## 1. What is new, what is confirmed again

| Conclusion | Novelty and proof | What it does not prove |
|---|---|---|
| E01: Q048–Q089 are NOT_RUN by mistake | A new check of the exact published index and of the 54status/completion/run-receipt files. 42 rows and three continuation entry points are corrected. |89recorded does not mean 89 successful trainings or transfers. |
| E02: `extra_sources` and the optional drift reach the child | A new executable check of the real Invoke-BoundRun at the entry of phase 6; three kinds of change were read by the Reader. The optional problem is already known to document 103 for a separate caller; the common remainder persists. | The fact of a substitution of a historical scientific run is not established; the full New-RunBinding/MSBuild was not executed by this probe. |
| E03: 12/12 does not certify the HNSW Load | Two known cross-node errors of RF09 are accepted again; now it is checked that every damaged version preserves 12/12 expected nearest IDs. | Add, crashes, their frequency or a deterioration of the quality outside the panel were not measured. |
| E04: the main P83 is implemented; the scoped target is separate |10 structural checks of the current MethodKnn pass; the source trace shows the ordinary caller and a separate Body-only scoped target. | The full product assembly, Train/Predict/Compile and the product qualification were not performed. The scoped extension is not declared a failure of the main transfer. |
| E05: the effective P89 is limited by the actual variant | A machine clarification with the hashes of the raw: 5 of 60 slots, Signal13/12, fresh DPOstep0, stop3/3. This is a development of the late addendum113 that was already noticed. | There is no 40% of measured saving, no new growth of quality or confirmation of the original PRIMARY as a whole. |
| E06: the local reports do not coincide with the published composition | For the four new planning files 16 of 22 unique exact targets are absent in the core of the slice; four of them are the local Q127–Q130. | The absence of a file in this branch does not mean that the author does not have it locally, and does not refute all data of the historical report. |

The complete addresses and hashes are in [the evidence package](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/README.md). The preservation of the Git blob was checked by the actual bytes, not by the file name or an old local copy. The local sample of the repository is incomplete: only pinned and checked sources count as exact. This audit does not claim a complete new review of all files, all cards or all scientific runs.

## 2. Execution of the experiments: correction of the queue

The original `00-execution-index.md`, blob `803bfb02872715c9bf65bf790b9492057298b75f`, contains 126Q without gaps: 47 rows of the RESULT_RECORDED family and 79DESIGNED. At the same time its introductory paragraph sends the reader to Q047, although Q047 itself is already recorded. `experimets/00-README.md` and the common continuation prompt send the reader to Q032. This is an error of navigation that is in force, not harmless history: these entry points instruct a future executor.

For Q048–Q089 the published results P4801–P8901 were found on the first slice; before the publication the results Q090–Q092/P9001–P9201 were added. [The reconciliation matrix](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json) in its final form contains 45 rows and 59 files by the pattern status/completion/run-receipt/exit, including the preserved former version of P48, the additional first-passP50, the scorer receiptP57, four attemptsP82 and both attemptsP86. This is an inventory of the stated set of evidence, not of all raw of these experiments.

After the final correction: **92 recorded-family, 34 DESIGNED, 126 Q; the next one is Q093/P93-PRIMARY-01**. The intermediate reconciliation before P90 gave 42/54 and 89/37; this is a completed stage, not a second NEXT in force. The first 47 statuses are inherited; no fresh scientific re-attestation was carried out for them. Q002 remains PARTIAL. Q125 means P25-LEARNED-RESTORE-02; Q126 means SAVED-STATE-PANEL-LEARNED-02. The historical aliasesP25/P125 do not turn into these new assignments. The scientific NEXT shows the direction of the program that is already ordered and does not launch it within the audit.

Essential differences are preserved in the statuses:

- P48: executed, but `INVALID_ZERO_TO_ZERO`, the hypothesis is OPEN. A change of the weights does not replace an acquired distinguishing.
- P52: the measurement finished with exit9, there is no contrast on the final answers. This is not a ground to count the work as "not launched" again.
- P57: the completion/run receipt are used; the missing status.json is not invented.
- P63/P64: the absence of a consumer contrast and the contamination are not hidden by the word recorded.
- P71/P79/P81: the negative result of the hypothesis is preserved; P80 has `NOT_EVALUATED` for learning.
- P82: the first attempt has self-check failures, the following three do not erase its expense. P86: the early refusal of the first attempt and the completed second one are reflected together.
- P85/P87: the correcting evidence of 113 for 5Train and 4 sensitive families is in force; the original machine JSON are not rewritten.
- P89: COMPLETE refers to the actual variant; the training validity and the conformity to the original passport have separate limits.

A part of the receipts does not contain an explicit stableID; the membership is reconciled by the published owner/results path and the Q→P mapping. Such a reconciliation establishes the presence of a result of the family, not an independent proof that every requirement of the PRIMARY is fulfilled. For P89 this discrepancy is recorded explicitly.


### Late P91/P92: the saved results and the limits of the conclusion

[The machine recount](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/late-publication-delta.json) links the new source files with Git blob/SHA256. This is a reading of the published results, not a repetition of the experiments.

**P91.** A is trained on 5 pairs, B on 6; only B coincides with the six pairs of the baseline. At k1 the accuracy is A0/2, B2/2; the two gold are the same, therefore the constant Guard also gives 2/2. With the published ablation k5 both sides are 0/2. Consequently, the equality of the training pairs is confirmed on this set, and 2/2 does not prove generalization or an effect with the product defaults. The report already separates these limits honestly. The passport edge case with one method is not measured; card P91 is supplemented by the requirement to show this edge case, k and the exact pair identities separately. The budget of 6 KNN fit/4 baseline fit/16 predictions/8 decisions is the published accounting of the author, not new calls of the auditor.

**P92.** By 12 saved rows of each side, the transition from the factory without the needed training domain to an explicit argument changes selectedUnitId from 0/12 to 12/12. The corrected arm has a retention of 5/8 and an exam of 3/4; the original two arms have 0/8 and 0/4. The margin over the best constant answer is one case in each group. The whole experiment contains 36 Flow executions instead of the original 24; the reason of the additional side is declared by the author. The value of 20 Embed **is derived from the source, not taken by a counter**. A frozen random encoder and one snapshot do not establish the repeatability of the percentages. The non-coincidence of the texts writer/reader is an established source hypothesis of the cause; by itself it does not prove that a coincidence of the vectors is impossible or that it caused the wrong choice. Neither a new causal probe nor a repetition of the training was performed here.

**HNSW.** `44169d87` added a refusal for missing/0/negative EfConstruction in Load and for a non-positive parameter of the constructor. This is SOURCE_IMPLEMENTED and is not assigned as a repeated repair. The new native test uses a frozen graph instead of a rebuild by random Add, but an authored test does not yet mean a performed acceptance. The cross-node target-level and the global max-depth from RF09 remain without a check.

## 3. RF02: the signed additional inputs are not checked before the process

**Owner:** [New-RunBinding.ps1](https://github.com/lubochka/llm_mvp_core/blob/c4d05a27963fc3edb59f5f75bb097a1fc9936654/experiments-v2/_runners/run-binding/New-RunBinding.ps1), `New-RunBinding` and `Invoke-BoundRun`. Helper SHA256: `fbc67b2faff30f4574046637021f19f8c278b7add7cd7feda6cb2d3276a4663a`.

During the preparation the helper accepts RequiredDataPaths, OptionalDataPaths and ExtraSourcePaths. All groups receive fingerprints; extra is also written into the state. Before the child the source closure, project/import identities, required inputs, assembly/runtime/deps and arguments are read again. **Optional inputs and extra_sources are not read again in this phase.** An unchanged path of an argument does not detect a changed content of the file.

The probe uses the real unchanged `Invoke-BoundRun` and its real launch of `dotnet`. The binding is formed by hand at the entry of phase 6, and a small Reader reads three text files; it does not use a model. This is a deliberately narrow counterexample to the prelaunch contract, not an imitation of the result of the Reader.

| Case | Observation of the successful version of the harness |
|---|---|
| All bytes are the former ones | Child exit0, BEFORE was read |
| The extra source is changed | Child exit0, EXTRA_AFTER was read: a defect |
| The existing optional is changed | Child exit0, OPTIONAL_AFTER was read: a defect |
| An optional that was absent earlier has appeared | Child exit0, OPTIONAL_APPEARED was read: a defect |
| The required input is changed | DATA_CHANGED_AFTER_BUILD before the child: a positive control of the refusal |
| The linked source fingerprint is changed | LINKED_SOURCE_CHANGED before the child: a positive control of the refusal |

The optional drift was already discussed in 103§6.b: for the specific P20caller the metrics were moved into required. This repair is preserved, but does not close the common API boundary. `extra_sources` is the remainder that is checked separately here; absolute novelty in the whole project is not claimed. The static Test-RunnerContract checks the form of the call, not these changes of the content.

**The minimal repair RF02d:** determine all really consumed inputs, recheck them before launch, and for a late reading provide an immutable snapshot/owned handle. The change, the disappearance and the appearance of an optional are different controls; missing→missing and unchanged are admissible positive controls. The full path New-RunBinding→Invoke on a supported platform is checked separately. The existing RF02 effective ProjectReference properties and legacy-terminal admission remain independent duties under 114.

The first version of our Reader had an erroneous deps manifest `{}`: four child finished with 134 before the reading of the files. These data are saved and do not count as a proof of consumer bytes. After a repair of the audit harness only, four child read the files and finished with 0. An independent reviewer checked both sets; the [validator](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/validate_binding_evidence.py) reads only the saved state/terminal/stdout/fingerprints, requires exact six cases and explicitly returns `product_pass=false`.

## 4. HNSW and P83: what the component check gives

### HNSW: two separate contracts

The unchanged `HnswIndex`/`IVectorIndex` and the saved eight-node S0P2101 were taken. On copies the following was changed: an edge of level 1 leads to an existing node without level 1; a non-entry node has a depth above MaxLevel. **Load accepts both, and Search in all three states gives 12/12 of the expected ID.**

Therefore the acceptance of RF09 requires two separate observations: a structural refusal before a damaged instance is issued and the preservation of the correct behaviour of a sound instance. P20/P21 are strengthened. A mandatory symmetry of directed edges is not added. This is a repetition of the known defect of 113 with a new check of the sensitivity of the panel, not two new independent errors.

### P83: the main path is corrected, the separate projection still requires a decision

In the current MethodExtractor the expression body is processed through `DescendantNodesAndSelf`; 10 structural checks pass. An arrow await contains Await/Call, a plain call contains Call, an object creation contains New, a conditional expression is not empty. A bodyless declaration stays empty. A block-body and an arrow-body do not have to have the same bag: the block has Return; on this example the distance 1/3 is admissible, and it is not a requirement of a zero distance.

The source trace of the ordinary facade: TrainMethodKnn→Extract→Train, PredictNextMethodType→Extract→Predict with the feature flag and a sufficient TrainingSize; Compile reads this result. **Train, Predict and Compile were not called in this audit.** The probe used the SDK Roslyn, whereas the production project declares 4.12.0; this is a component proof, not a permission to claim that the whole Tests.csproj passed.

`TrainMethodKnnWithTargetScope` uses a separate `ExtractOuterBodyKindBag` that is still limited to Body. This is a real separate path, consciously not included in the main transfer of P83. The local Q130 describes a new target-side question, but the card itself is absent in the checked remote core. The PackMethod text does not take part in the KNN features; its "Empty" is not a proof of an error of the predictor.

Besides, the ordinary Compile calls PredictNextKinds→EnsureGrammarMaskFilter→GrammarMaskFilter.Train. It must not be declared a pure reading only because there is no external Train. The new cards P25/P84/P85/P91 clarify the actual projection, the recipient and the nested expense. The runtime numbers 64Compile/Grammar from the local planning are not presented as new measurements of this audit.

## 5. P89: the precision of the conclusion and the right transfer

[effective-p89.json](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/effective-p89.json) links the conclusion with 11 original JSON through the SHA256/Git blob. This is a separate computed clarification, not a correction of the historical raw.

| Field | Original PRIMARY | Saved actual execution |
|---|---|---|
| Training vector |60 units, Signal2 |60 slots, 5 active, Signal1.0833334≈13/12 |
| Optimizer start |Import of moments/step400 |Fresh DPO, step0; the donor lineage runs through the weights |
| Stop threshold/window/max |.002/1/5 |.002/1/5 |
| Updates A/B |A limit of 5 per arm |3/3; monitor false,false,true in both |
| Answers |A check of the quality/retention |2/4 overall and 1/2EXAM before/after without a change |
| Expense |The limits of the future recipe |6updates,16generation,16scoring forwards; training forward/backward are not measured |

On the recorded decimal numbers the weighted deltas equal .00022650/.00022655, the unscaled ones .00020910/.00020916. With the actual threshold.002 both sequences give the same stop. A sufficient interval for a difference on the saved three-point prefix is `.00020916 < threshold <= .00022650`; this is an arithmetic condition on rounded records, **not an observation of a further execution up to step5 and not 40% of saving**. The number of actually saved updates here is 0.

The oracle `weighted = Signal * (weighted / Signal)` checks the consistency of the division, but not an independent computation of the unscaled loss. For a heterogeneous batch an accumulator that sums before the individual Signal is needed. For example, with α=(.5,.5), s=(1,2), loss=(.2,.8): weighted=.9, unscaled=.5, but `.9/mean(s)=.6`. This pure arithmetic counterexample is included in P89 and in the plan; it does not require training.

In the pinned current source `DpoTrainer` scales the contribution of VectorSignal, and `LogicalDpoTrainingUnit.ExecuteAsync` passes `lastMetrics.Loss` into ShouldStop. **The product transfer of the unscaled monitor is not done yet.** It must preserve the former weighted metric for compatibility, not change gradient/update, add an explicit unscaled value and check the real consumer, including different Signal in one batch. RF10 eliminates the unreachability of the observations; the right scale of the observed value is another duty.

## 6. Planning: the published local research and the missing targets

Four added files were reconciled: LATE-TRANSFER-AND-ADMISSION-AUDIT, P42-P52-TRANSFER-EVIDENCE, POST-P55-TRANSFER-STUDY, POST-P65-TRANSFER-STUDY. Their local origin is directly declared by the authors; in the last one the remote publication was not checked. [The matrix of links](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/cross-repository-references.json) contains 23 occurrences, 22 unique exact path, 16 missing targets in the complete checked docs subtree of core.

Among the missing targets are four cards Q127–Q130 and several documents 104–114/reviews whose full names differ from those of the published documents with the same numbers. A substitution of "any 113" is inadmissible. The published 110/111,102,03,74 and the index exist; useful local remarks are therefore matched with the current RF01/P83 and other owners, and not discarded entirely.

The current source already contains TranslationExactSourceKey, the checkpoint fields and a preliminary check of the version. The message about an incomplete local HEAD2004e81030c does not establish the same error in c4d05a2. A full build was not launched in this connection. P54planner is already introduced; the historical "still greedy" does not describe the present source. Visible limits of the publication and a canonical navigation are added to the reports. The four missing new passports were not restored from short retellings and were not added to the queue without their original content.

The addition planning1384e815 is preserved completely. It refers to two more local files: `116-post88-deep-transfer-audit-and-repair-plan-2026-11-01.md` and `reviews/2026-11-01-post88-rf02-rf09-deep-review.md`. These exact paths are also not published in core630b2e7; these are **two separate addresses beyond the matrix of the four reports, 23/22/16**. The coincidence of the number 116 with this document does not mean a coincidence of the content. Its new translation D1–D3 and checker RFD-04 remain local claims until an independent reconciliation; this audit does not appropriate them and does not declare them refuted.

## 7. State of the transfers and the plan of corrections

The six source transfers from 113 preserve their narrow results: P56whole-word verifier; P62source guard; P64fallback after an empty eligible tier; P65verified human contrast; P54bounded phrase planner; P52provenance of the chosen side. This pass does not present their former measurements as new native/Flow tests. The late delta does not change the sources of the six listed transfers; this preserves the established presence of the code, but does not raise the degree of proof of the ordinary consumer.

**The order is clarified in [114](114-post88-addressed-repair-plan-2026-11-01.md):** the documentary accounting D04 is already corrected; then RF02 complete inputs/instance/admission and the effective measuring tools; RF09 structural loading; RF01 late atomicity; the product P89unscaled and the remaining caller acceptance of P83/RF10. Next are RF06candidate eligibility before cap/dedup, RF07 old red gates, RF03 the measuring tool of P30, RF04E28, RF11revision. RF05 has an accepted architectural decision, but not a performed learned routing integration. P84/P85/P88 are separate scoped transfers.

In [115](115-post88-card-hardening-and-coverage-2026-11-01.md) and [coverage.json](../../../../experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/card-coverage.json) **20 really changed cards** are shown: P14,P18,P20,P21,P25,P37,P53,P83,P84,P85,P87,P89,P90,P91,P100,P101,P104,P105,P108,P109. The number 20 is not added to the former 53/89 because of overlaps. Each one has a checkID, WRONG, a duty of the owner, an observable acceptance and a limit of the conclusion. The removal of the new block restores the former bytes. The index is corrected separately, therefore no invariability of NEXT is claimed for it.

## 8. Actually performed checks and limitations

| Lane of the new work | Real execution |
|---|---|
| Source/evidence |Git blob verification, 45Q/59receipt reconciliation, 22 unique cross-repo targets, reading of the actual callers and of the skills |
| HNSW/Method components |Two executions of one packaging: 4direct-csc builds,4component processes; in total 6Load,72Search,32Extract. 10 unique structural checks of P83, two reproduced relational defects of HNSW |
| RF02 Reader |Two versions of the harness: 2compiles,12Invoke observations,8child starts: 4failed before the reading and 4 successful; 4 refusals before the child |
| Failures of the environment |3dotnet run refused before the application; one start of PowerShell refused before the script. They are not excluded from the history |
| Saved-result validators |They check hashes, exact cases, statuses, the cards and the arithmetic; they do not call a model |
| Independent review |One researcher: component/source review, then separate bounded reviews of RF02, of the registry and of the final package. This is not a series of independent scientific repetitions |
| Training operations |**0Train/Fit/Add,0optimizer updates,0 new scientific attempts** in this audit; MethodPredict/FacadeCompile were not called |

The project skills of architecture, intent/phase planning, plan-review, code-examination, experiment-design/test-integrity, prompt-patch-authoring and human communication were applied. The large skill/AGENTS were read by the applicable sections, a full reload of the whole text of many thousands of lines is not claimed. The pinned sources and the detailed reviews are in the evidence package. The new documents claim only what is checked: a full build of the product, Tests.csproj, the unavailable payloadLFS and new training results remain outside this audit.
