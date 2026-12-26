# XIIGEN: audit of the transfer of experiments into code and of the reliability of the experiments

**Date of the task:** 11 November 2026. **Conclusion:** a substantial part of the former repairs is really implemented. However, the acceptance still lets errors through at the boundaries of selection and admission, of the meaning of metrics, of the provenance of the answer and of the completion of a run. The general conclusion «the transfers are fully accepted» is not supported by the available evidence. This is an audit of the area named below, not a certification of the whole of XIIGEN.

Slices under check: core **`009bf226174441fa0fbf0336e74ad2f2b7174d92`**, planning **`04ae31e9232d7c8763bd393a36fc163ac2fd0149`**. A repeated reconciliation of core with **`96e043cc54b231336dac27e203b92a99e44f409f`** found four new commits only in the rule-reading journals; the code/tests/cards/skills under check did not change. Then, at the direct instruction of the owner, the intermediate commits **`0dd69c4a95ed97ac55afd47e24d5cbf012d94202`** in core and **`f7a05c7dc13a335006caa4cd8ef6695adce27bf0`** in planning were published. Before the final publication, the new core **`55cfd9d00bbebdeae04da7c505b84d0b1cb9b747`** was checked: a board and copies of the handed-over checkpoint packages were added, two reading journals were deleted; the code, tests and cards under check did not change. There are no overlaps with the 23 prepared documents. The final publication is recorded by a separate receipt, so as not to attribute it to a slice that did not yet exist.

## 1. What was checked and with what strength of evidence

The inventory of the current registry gave **124 unique work rows**, the current execution index **131 unique rows Q001–Q131**. These are the denominators of the catalogue, not the number of fully re-checked experiments. A separate author's queue of 53 executable work items uses a different selection basis; the difference 124/131/53 is not an error by itself.

The in-depth check covered P48/P49/P50/P52/P58; Wiki feature reuse; P54 phrase coverage; Method KNN through the facade; the lifecycle of the DPO reference cache; the active target of prompt-flow; the translation correction adapter; the loss of the neural probe; sink/runner and the batch inventory. In addition, the related planning setups and the transfer of the found errors into other cards were checked.

| Level of evidence | What was done | What does not follow from it |
|---|---|---|
| Pinned source | Reconciliation of Git blobs, reading of methods, callers, tests, contracts, late corrections | An independent execution of this code by the current DLL |
| Saved native result | Analysis of the available TRX/JSON/logs with a check of identity and numbers | A new native PASS on the moving HEAD |
| Fresh independent calculation | Gold histogram, overlap, expense sums, XML/console recount, exhaustive P54 oracle, WC01 replay, scalar loss counterexample | Execution of the tokenizer/facade/full runtime in C# |
| Fresh native acceptance | **Not performed:** dotnet and pwsh were not found in the current environment | Neither the build, nor discovery, nor new C# mutations are marked green |

The absence of the SDK was not used as a reason to stop the audit: the sources, saved data, independent recomputations, concrete repair descriptions and card changes were done. The product repairs below are not yet implemented. Historical raw data are not rewritten.

## 2. Summary of the current findings

The priority denotes the order of repair, not a proven frequency of the error among users. `Source` is confirmation by the current source; `replay` is a separately marked Python/mathematical calculation. The full native reachability of the new P54 case remains a mandatory check of the implementation.

| ID | Priority | Current problem | Ground and limit |
|---|---|---|---|
| F01 | P1 | P54 chooses an inadmissible coverage/span winner, having lost an admissible alternative | New source conflict + two independent exhaustive oracles; facade UNRUN |
| F02 | P1 | Card 109 concludes «below 5%, margin 1.7 p.p.» from an incomparable share of 3.3% | Current card and saved receipts; a general product A/B is absent |
| F03 | P0 | An unpublished/interrupted attempt has no exclusive owner; there are bypassing writers | Current remainder of the former A01; the sink already exists |
| F04 | P0 | The test writer certifies the whole runner prematurely; P58 invalid/no-contrast does not always reach the terminal file | Source control flow; the correct validator/serializer is not cancelled |
| F05 | P1 | P50 guardProblems does not forbid VALID/SUPPORTED and return0 | New source predicate counterexample; the healthy saved run is kept |
| F06 | P1 | P52 cold0/4 is called the constant ceiling again; the real ceiling2/4 | Gold histogram, writer, fresh author recheck |
| F07 | P2 | In P49 a new target with a familiar input is called an unfamiliar input | Current helper/test/report and row-level overlap |
| F08 | P1 | The old target permanently hinders the accumulation of the new one; the choice of the body is not limited by the active revision | Current remainder of A06; the narrow FIX-RET is already established |
| F09 | P1 | The inequality rejected/source is presented as the provenance of the actual answer | Current remainder of A05; the existing adapter delivers the lesson but does not certify actual |
| F10 | P2 | The reported clipped loss does not correspond to the CE derivative used at saturation | Current formula + independent scalar counterexample; the gradient p−y is kept |
| F11 | P2 | Seven Wiki updates were wrongly turned into seven active epochs | New exact replay: 4active/14empty, 3975 bit-exact parameters |
| F12 | P1 |119 classes of the guard remainder have no explicit positive route in the current batches.tsv | Raw historical errors + static comparison of the current table; discovery UNRUN |
| F13 | P2 | The summary price of P58 does not show the separate setup-probe and all Unit readouts |105 Unit lesson calls and 56 direct Unit chains of the main Fact; not whole-class/lifetime |

## 3. Corrections that were really made

These conclusions were checked against the current slice; old accusations of missing implementation were not carried over automatically.

**P48 and P49:** the former finite-verdict defect is closed in the implemented area. P48 ties validity to the finiteness of five blocks of the trained state and of the loss of each step; P49 to the finiteness of the state under check, the logits and the loss of the control panel. In P49 separate NaN controls embedding/output-bias are kept; in P48 negative checks were added. This is not a fresh native acceptance and not full coverage of all intermediate gradients/activations. The remainders F04 and F07 belong to other limits.

**P58:** the current source already computes the constant ceiling1/8, separately from cold0/8, and uses TRAIN-control0/8→8/8. `DecideReceipt`/`ComposeStatusPayload` compute the result. The old «literal success everywhere» is no longer true. The path of writing this result on an early failure is open.

**Wiki feature reuse:** `Featurize` is moved before the loop; the order and multiplicity of rows are kept. The archived tests show baseline4/4, after restoration 4/4, named regressions3/3. There is internal acquisition and a cold restore; the public gate stays closed lawfully. A mutation that returns the extraction into the epochs stays green 4/4: equivalence is guarded, the resource gain is not guarded by these tests. This limitation was already honestly declared by the author. [S3]

**Method KNN:** the regular `SemanticCompilerFacade.Compile` is really involved. Archive after the repair: 8/8; removing the distance tie-break gives 2/3 in the facade family and 2/5 in the predictor family. The positive case breaks, the majority control holds. This is targeted sensitivity. The top-k boundary at equal distances and the transfer of the conclusion to arbitrary normalised inputs are not closed by these numbers. [S14]

**DPO reference cache:** the public constructor creates cache0; the other checked families are also initialised. An accepted restore clears the cache after a successful import; a rejected precondition happens before mutation; failure-after-begin goes through rollback. The tests warm up the same owner, observe a hit, check the restoration of optimizer/RNG and the next miss. No new defect was established in the checked chain; there was no fresh native run. [S15]

**Batch guard:** the correction of foreign nested copies is confirmed by the exact composition of three historical TRX. This is a real mending of 21 outcomes, not an arithmetic interpretation of a commit title.

## 4. New and clarified transfer errors

### 4.1. P54: the algorithm matches its score but conflicts with the caller

`TranslationPhraseCompositionPlanner.Plan` keeps a single best suffix: the maximum of covered words, then the minimum of spans. `TranslationTrainedUnits` admits the obtained result if coverage≥0.85 **or** spans≥2 and coverage≥0.50. These criteria are not monotone with respect to each other. [S1]

| Normalised example | Admissible alternative / former greedy | New winner | Coverage/span predicate |
|---|---|---|---|
|8 words; keys`a1 a2`,`a5 a6`,`a2 a3 a4 a5 a6 a7`|4/8,2spans|6/8,1span|true→false|
|6 words; keys`a1 a2`,`a3 a4`,`a2 a3 a4 a5`|4/6,2spans|4/6,1span|true→false|

Each independent enumeration considers all 5 non-overlapping plans, including the empty one. EN_RU and the absence of accepted word mappings are explicit preconditions. Native normalization, target compatibility after this predicate and the final fallback were not checked. Therefore the exact finding is **the loss of an alternative admissible under coverage/span before the caller gate**, not an already measured error of the Russian translation.

Repair: keep sufficient alternatives and choose the best of the admissible ones. A concrete bounded DP form is described in the plan. The thresholds and the gold stay the same. The check must reach the real phrase reader and show the selected keys, spans, coverage, predicate, target compatibility and final route.

The proposed DP was additionally compared with a full enumeration on **33 866 graphs** of all subsets of contiguous intervals for lengths 1–5: 0 discrepancies. Coverage, the exact number of spans and the sequence of synthetic canonical keys were compared. The script and the receipt are saved as `check_proposed_phrase_dp.py` / `proposed_phrase_dp_receipt.json`; status: `PASS_ANALYTICAL_MODEL`. This finite check complements the proof that dominance is preserved; it does not check all key orders, C#, target compatibility, memory or time.

### 4.2. P54: 3.3% is a correct fraction with a wrong meaning for admission

The saved component was measured as 9248 against 1344 bytes (+588.10%); dense-case4656 against 224 (+1978.57%). The process window of six reads gave 239488 bytes. `(9248−1344)/239488=3,3003741%` is computed correctly. But the numerator and the denominator describe different windows; the denominator contains the harness, and the numerator includes a nine-word planner call that is excluded from the product area ≤8. This is not `(ProductB−ProductA)/ProductA`. [S2]

Card 109:101–110 first calls the number a lower estimate, then concludes an admission below 5% and a margin of 1.7 p.p. Such an upper bound cannot be obtained from a lower/mixed estimate. The current `claim-boundaries.md` already admits the absence of a full A/B; the card must be made consistent with it. The useful session result and the accepted restore remain; a general resource nonregression is not proven.

### 4.3. Wiki: the exact number of empty epochs

On the fixed WC01 fixture, a source-equivalent Python replay gave updates_by_epoch=`[2,2,2,1,0,…,0]`: 7 updates, 4 active epochs, 14 empty of 18. All 3975 parameters coincided with the archived snapshot by double bit patterns, including the signs of zeros. This is substantially stronger than a conclusion from the sum of updates alone, but it remains an analytical replay, not a C# timing run. [S3]

The hypothesis of useless passes holds. It is forbidden to hard-code 4 or 7 epochs: on this panel the online criterion of a full epoch without changes needs to pass the fifth epoch. After the current hoist, the empty epochs repeat scoring/prediction, and no longer repeat Featurize. A new savings percentage was not measured.

### 4.4. The active target and the provenance of the correction

In `PromptFlowGroundingModel.Train` the new lesson is compared with the whole history of the FlowRef. The sequence A→B1→B2 leaves B2 without the features of B1, because A is still incompatible with B. `FindLearnedPair` filters by FlowRef, but not by the revision of the body. The chosen repair is a typed active revision, separate from the history, and joint saving of the revision/weights/pairs. The «last» target must not be chosen by PairId. [S4]

In `TranslationCorrectionLearningAdapter` the equality rejected=source is rejected as a substitution. A real source echo will be rejected too, while inequalities alone will not expose an invented third text. The chosen fix is a producer receipt in `TranslationMachine.InlineTranslationOrchestrator.RunAsync`, which already captures one published version and returns the actual answer. The new receipts must tie request, actual, direction, topic, receiver and state; stale admission uses the existing expectedStateVersion/CAS. A repeat of an already accepted receipt returns the committed outcome before the stale check of a new delivery. This is a proposed repair, not a ready API that was found. [S5]

## 5. Accuracy and execution of the five experiments

| Experiment and attempt | Checked result | What to correct in the conclusion/execution |
|---|---|---|
| P48 /0003 | Equal-weight and repeated-row control 12/16 each; EXAM3/4; constant ceiling6/16; input-only ceiling12/16 | This is a different factor from the weighting A/B of attempt 2. In attempt3 the answers differ in 6/16, in attempt2 in 0/16. An equal score does not mean equal answers |
| P49 /0003 | Cold6/16,warm11/16; new material 6/8→7/8; former TRAIN6/6→3/6; price 60 against 600+60updates | Exact pair overlap cold2/4,warm4/4; input overlap cold3/4. The claim of two unfamiliar inputs is wrong. Do not call this an equal-dose speed-up |
| P50 /0002 | JournalsA2/4,B4/4,constant2/4; sweep2,4,4,4,4;8main+46extra=54lessons | A violation MainLessons8→9 changes only the execution label, leaving VALID/SUPPORTED/exit0. The saved guard list is empty: the healthy outcome is not zeroed |
| P52 /0002 | Cold0/4; answers A4/4,B4/4; tense address1/4→3/4; the real constant2/4 | The writer and the fresh recheck compare the ceiling with cold. All trained answers go exact-source; the improvement of the address is not a gain in translation quality |
| P58 /0002 | TRAIN0/8→8/8; A/B 1/8 each, states/answers identical; C-state differs; rejectedB=actualwrong e1 | Current ceiling1/8 corrected. No-gain/unequal-start/instrument failure asserts still block the terminal; no-errors must give NO_CONTRAST and 0 corrections |

The sources and JSON pointers are given in the separate `experiment_validity/findings.md`; the recomputation was done by `recompute_saved.py`. [S6–S9]

**P52 shows why one reconciliation script is not enough.** The check of 10.11 confirmed that the recorded ceiling matched cold from another file. Both carriers repeated the same error. The independent gold histogram gives two answers with frequency 2, so the ceiling is 2/4. The correction does not change the raw data and does not require a repeated Train.

**P49 shows an error of the negative oracle.** The sensitivity input1→5 is called unseen, although warm TRAIN already contains 1→0. The control must check a seen input with a new target. Input novelty and pair novelty are three disjoint groups, not one flag.

**P50 shows an incomplete dependence of the final decision.** From the conditions of the source and a separate source-equivalent function it follows that the observed quality can remain positive with a mandatory guard failure. One outcome builder must first decide fitness and only then the scientific outcome. Check the serialized status together with the real process exit.

**P58: the exact expense of the main Fact.** Setup-probe24 + three setups of 24 each + three corrective ones of 3 each = **105 Unit.TrainOnExample calls**. Seven eight-row reads give **56 direct Unit Tokenizer→Executor chains**. These are not 56 full TranslationMachine/Orchestrator/Verifier Flows and not the total expense of all Facts: other tests also train. For class/attempt/lifetime105 this is a lower bound until the actual selector/TRX is restored. The former 24/3 per arm are kept next to the derived total.

## 6. Preservation of evidence and reliability of acceptance

`ExperimentEvidenceSink` already protects a tracked published directory. Remainder: `git ls-files` with zero files gives false regardless of existing untracked bytes; two owners can get one root; the write uses overwrite. A publication check is not an acquisition of ownership. Separately, the runner TRX and the hard-coded test writers outside the common sink remain. [S10]

P48/P52 still print the literal «2из2,код0» (2 of 2, code 0) from the test body; P48 now contains 7Fact. In P49 `COMPLETED`/report are written before the trailing checks. In P58 the correct serializer is tested separately, but no-gain assert:665, unequal-start:708–709 and instrument:748 stand before status:901. An external test failure will be visible; the promised terminal artifact with the cause may be absent. This cannot be cured by a single change of the JSON label. [S6,S7,S8,S9]

Two result documents are needed: the measurement verdict and the external runner terminal. The directory gets an exclusive owner before preparation/Train, all writers are part of this scope, and errors and partial data are kept. After terminal, discovery, cases, exit, TRX and the completeness of the stages are reconciled. A normal negative scientific outcome is not equated with a crash, and an abort does not become «no effect».

### What the large historical run confirms

An independent console recount gave 501Failed and 94Skipped; all 501 names coincided with the author's JSON, 167 distinct methods. Total: 13751passed+501failed+94skipped=14346 recorded results. In the XML counter retelling `notExecuted=0`, while rows/console give 94; the author's `two_methods_agree=false` is kept. The log ends with **`Test Run Aborted.`**. The author has already withdrawn the thesis of full coverage: 501 is a lower bound of the failures found in the historical run. This is a limit corrected by the author, not a new finding. [S11]

The full 22MB main TRX could not be obtained; its own XML parse is not claimed. Two available raw projects 260/260 and 9/9 were analysed separately; they must not be added to the main number of unique tests because of the linked source overlap. 342 of the 501 recorded failures belong to one publication-coordinator class; this is a pointer for triage, not an established cause of 342 errors.

### What the guard repair confirms

| Raw run | Passed | Failed | Total |
|---|---:|---:|---:|
| Reverse mutation |24|36|60|
| Fix |45|15|60|
| Restore |45|15|60|

All 60 names coincided. 21Failed→Passed, 15Failed→Failed, 0Passed→Failed. The current manifest coincides with the fingerprint of the accepted mending. 119 classes of the remainder still get no explicit positive term in the current batches.tsv. 480=501−21 must not be declared the current number of errors: these are different slices/runs, and one of them was interrupted. [S12]

## 7. How the descriptions were strengthened so that the errors do not recur

Real insertions into **11 existing documents** were prepared: core15/33/106/109 and seven planning setups. In addition, five targeted core supplements P48/P49/P50/P52/P58, a common planning crosswalk, two product supplements and a common check contract were prepared. Large partly read cards are not presented as fully rewritten; the link to a supplement is stated explicitly in the strengthening map.

Key new requirements: independent definition of metrics; three kinds of overlap; preservation of an admissible alternative; active target revision; actual-response provenance; conditional training and idempotent repetition; source/assembly/attempt identity; full physical expense; exclusive evidence ownership; external terminal; negative executor path; sensitivity of a resource mutation. New types are marked as proposed; existing APIs are named exactly.

The independent review also corrected the prepared audit: the reverse order of merge could not be declared Train0; 8verifier calls is not equal to 8Facts; a P58 Unit chain is not equal to a full Flow; the duplicate lookup must precede the stale admission; the Mode2 fallback is not called provably safe. The corrections were made before the final publication. This is one substantive cross-check with a targeted readback, not fictitious 30/50 cycles.

## 8. The limit of sufficiency and the next work

The neighbouring pass checked the confidence/public gates, target/source leakage, restore/cache transitions, revision identity, the default facade and no-contrast. Outside the limit of the deep audit remained: the other cards not listed in the map of checked coverage; other predictors/top-k tie edges; the full matrix of translation directions; all publication-coordinator failures; a current full-suite native baseline; the whole corpus of documents. The presence of files in the local snapshot is not equated with reading them in full.

The next product order: first keep the immutability of the evidence and an honest terminal; then correct the admissible-plan choice, the mandatory validity guards and the meaning of baseline/overlap; next the active revision/provenance and the loss; then exact resource measurements and the separate hypothesis of stopping the epochs. The remainder of the batch inventory has its own triage. The detailed files, algorithms, budgets, negative cases and acceptance criteria are in the repair plan.

## 9. Link with the board that appeared after the intermediate save

In core `55cfd9d...` the board B01–B12 appeared, based on the checkpoint packages handed over earlier. The numbering of the board and F01–F13 describe different units: B07 keeps an already corrected historical caveat, and B09/B12 single out neighbouring conditional limits. The appearance of the board itself does not mean the execution of a repair or a new native result. [S16]

| Board row | Link with the final audit |
|---|---|
| B01 | F01 — choice of an admissible phrase plan |
| B02 | F11 — updates and epochs of Wiki |
| B03 | F06 — independent constant ceiling of P52 |
| B04 | F10 — consistency of loss and gradient |
| B05 | F03 — exclusive ownership of an attempt |
| B06 | F04 — measurement result and external terminal; the final audit supplements it with the early failures of P58 |
| B07 | Historical caveat about the interrupted full-suite, §6; there is no separate F row |
| B08 | F12 — 119 classes without an explicit route |
| B09 | Conditional neighbouring limit of F12: an existing but unfit solution; plan 4.1 |
| B10 | F09 — provenance of the actual answer |
| B11 | F08 — active revision of the target |
| B12 | Neighbouring limit of F08: empty/zero neighbour; plan 3.2 |

**F02, F05, F07 and F13 are not yet represented by separate board rows:** the resource denominator of P54, the mandatory guards of P50, the input novelty of P49 and the full expense of the main Fact of P58. In the final plan they correspond to steps 2.4, 1.3, 2.2 and 2.3. This work must not be lost when the queue is reconciled.

**Clarification of B03:** the board narrows the remainder down to prose, but the current writer of P52 on lines 511–515 does write the numeric field `предел_постоянного_ответа.верных_ответов` (the limit of a constant answer . correct answers) through `cold.Count`. The correct 2/4 in attempt1 do not correct the wrong field of attempt2. Therefore F06 requires a correction of the instrument and of its check, not only an editorial correction. [S8,S16]

## Primary sources

- **S1:** [planner](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/27.TranslationDomain/TranslationPhraseCompositionPlanner.cs#L108), [caller](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/27.TranslationDomain/TranslationTrainedUnits.cs#L1043).
- **S2:** [card 109](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/109-p53-p55-transfer-plan-2026-10-30.md#L101), [resource limits](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/artifacts/fbe/FIX-P54-PHRASE-COVERAGE/attempt-0001/claim-boundaries.md).
- **S3:** [Wiki Train](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L58), [FIX-WC archive](https://github.com/lubochka/llm_mvp_core/tree/009bf226174441fa0fbf0336e74ad2f2b7174d92/artifacts/fbe/FIX-WC/attempt-0001).
- **S4:** [PromptFlowGroundingModel](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L17).
- **S5:** [correction adapter](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/27.TranslationDomain/TranslationCorrectionLearningAdapter.cs#L160), [actual producer](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/27.TranslationDomain/TranslationMachine.cs#L2113).
- **S6:** [P48 test](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/Tests/ExperimentFixes/P4801WeightingCurriculumCeilingTests.cs), [P49 helper](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/experiments-v2/RP01-MICRO/P4901/src/FinitenessGovernedVerdict.cs#L239).
- **S7:** [P50 current host](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/experiments-v2/RP01-MICRO/P5001/attempt-0002/Program.cs#L759).
- **S8:** [P52 writer](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L494), [P52 recheck](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/experiments-v2/RP01-MICRO/P5201/results/claude-row52-20261110/02-numeric-recheck.md).
- **S9:** [P58 host](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L656).
- **S10:** [EvidenceSink](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/Tests/ExperimentFixes/ExperimentEvidenceSink.cs).
- **S11:** [full-suite evidence](https://github.com/lubochka/llm_mvp_core/tree/009bf226174441fa0fbf0336e74ad2f2b7174d92/artifacts/fbe/FULL-SUITE-20261110/attempt-0001).
- **S12:** [guard evidence](https://github.com/lubochka/llm_mvp_core/tree/009bf226174441fa0fbf0336e74ad2f2b7174d92/artifacts/fbe/FIX-BATCH-INVENTORY-GUARD/attempt-0001), [current batch table](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/tools/test-batches/batches.tsv).
- **S13:** [loss/gradient](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs#L100).
- **S14:** [KNN tie-break](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/12.SemanticCompiler/Prediction/MethodKnn.cs#L329), [facade tests](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/Tests/ExperimentFixes/MethodKnnTieReachedThroughFacadeTests.cs), [FIX-R21 evidence](https://github.com/lubochka/llm_mvp_core/tree/009bf226174441fa0fbf0336e74ad2f2b7174d92/artifacts/fbe/FIX-R21).
- **S15:** [DpoTrainer](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/11.DPO/DpoTrainer.cs#L493), [same-owner cache tests](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/Tests/DpoReferenceScoreCacheTests.cs), [constructor lifecycle tests](https://github.com/lubochka/llm_mvp_core/blob/009bf226174441fa0fbf0336e74ad2f2b7174d92/Tests/ExperimentFixes/DpoReferenceCacheConstructorLifecycleTests.cs).
- **S16:** [board B01–B12 at slice 55cfd9d](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md).

The full source manifests, the source values, the scripts and the review receipts are part of the final package. A link to a source is the ground of a concrete conclusion; no saved result is declared a new native run.
