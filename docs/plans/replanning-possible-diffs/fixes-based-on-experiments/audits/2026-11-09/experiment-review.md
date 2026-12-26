# Independent check of the scientific evidence and of two borderline transfers

Date of the check: 9 November 2026. This is a working package of an independent reviewer for the common audit, not a new acceptance of the product and not a publication in the repository.

## 1. Pinned slice and the work actually done

Checked: core `lubochka/llm_mvp_core` at `f37a8faa338a705c340579a2ad225dfd27b42cf7`; planning `lubochka/xiigen-planning` at `b6fd49de851432389df834744a245d970ec57cf6`. All links below refer to these snapshots. Historical dates and figures are not replaced by current ones.

All 131 rows of the Q table are listed. Each has `RESULT_RECORDED`; all IDs are unique. This is a count of recorded results, not 131 positive scientific results, 131 passed QA or 131 transfers. The machine-readable inventory keeps the full text of the original status of each row and separately marks the depth of my check. 109 rows have no independent repeated subject check in this package; 19 rows were read selectively through reports/sources, 3 more were recomputed in detail from the saved JSON. There are 0 native QA runs here; the value `qa_accepted_count` is left `null`, because unequal historical acceptances cannot be counted honestly by a search for `ROOT_ACCEPTED`.

The reports P30–P50 and P52 were read in their relevant parts; most thoroughly P48/P49/P50, P36/P37 and the related sources. For P48/P49/P50 a new independent recomputation of the **saved** observations was performed: comparison of actual with gold, the TRAIN/EXAM overlap, the limit of the constant answer, the limit of a deterministic answer from the available input, the row-by-row match of the two derivatives, the raw journals of the consumer and the answers of the separate reader. This is Python arithmetic over the published JSON, without running C#, the model, new training, generation or a repeat of PRIMARY.

The 13 input blobs used by the recomputation script match the Git blob SHA. In addition, 60 local source files/reports were reconciled: 60 exact matches. When the local snapshot was restored, only transport artefacts were undone (an added final LF, CRLF changes), and the result was accepted only when it matched the original Git SHA. Old local SHA256 values were not used as proof.

Through the available way of fetching, the weight `.bin` files are represented by Git LFS pointers. I did not unpack the numerical payloads of these weights and did not run native Load. Therefore the NaN and finite numbers in P48/P49 below are either explicitly attributed to the saved JSON/report or checked only for internal arithmetic consistency. Claiming an independent repeated check of all weight coordinates would be wrong.

## 2. Main conclusion

The late corrections noticeably raised the honesty of the conclusions. In P48 the cause of the divergence was distinguished from an absence of training; in P49 the experiment's own hypothesis about NaN was refuted; in P50 an actual dependence of the result on the trained labels was shown. These clarifications are supported by saved observations. They must not be cancelled with the general phrase «everything was measured wrongly».

The remaining tasks have different natures: in P49 the numerical check is recorded but is not part of the machine admission; in P48/P49 the limits of the conclusion are bounded by the inputs and by the overlap with training; in P50 restoration works in the experimental reader but does not prove the native lifecycle of the unit; FIX-RET has an uncovered composition of a correction and the next paraphrase. They should be repaired in a targeted way, keeping the positive cases already proven.

## 3. Concrete remainders

### E-01. P49: the finiteness of the state is observed but does not govern the final verdict

**Status: a confirmed defect of the future instrument; a false PASS of this saved experiment is not established. Priority P1.**

In `P4901/attempt-0002/Program.cs` the list of 12 guards on lines 518–537 checks the doses, the hashes of the initial states, the change of state and the identity of the panel. It has no finiteness of the final weights/logits of A and B. `learningValidity` on lines 660–663 depends on `guardOk`, on the qualification of the initial state and on the presence of at least one acquisition. The count `weights_all_finite` is computed separately on line 1062, but is not part of this chain. Therefore the existence of at least one acquisition in one arm and several different answers do not exclude a partly corrupted second arm. The recorded numerical diagnostics are not yet a ban on a machine positive verdict.

Source: [Program.cs, pinned slice](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P4901/attempt-0002/Program.cs#L518). The report itself discloses the limitation in the section on the 12 checks, lines 124–138; it should be corrected as a known open remainder, without presenting it as a detected corruption of the already saved weights.

**Targeted strengthening of P49 and the neighbouring numerical cards:** set `execution_status`, `learning_validity`, `hypothesis_status` separately; the validity of the comparison requires finite values in every participating state and in every assigned numerical readout. The negative control must show that NaN/Inf in either of the two arms makes the comparison unusable even with correct answers of the other arm. A control over a saved copy of the data does not get a fictitious Train. A native mutation control of the future instrument stays UNRUN until an allowed technical acceptance; a repeat of PRIMARY is not needed.

### E-02. P48/P49: correct answers confirm a narrow result, but not generalisation and not a stable training speed

**Status: a confirmed limit of the conclusion; already disclosed in the late reports, it must reach the card and the transfer.**

The recomputation of P49 gave identical actual values in 64 of 64 matched observations of the old and the corrected backward. On the full set of 16 rows: initially 0/16, after the preliminary preparation 8/16, after the new dose 6/16 for the cold arm and 11/16 for the warm one. On the new material of project B together with its two EXAM rows: 6/8 and 7/8 respectively. This is a narrow positive result for this fixed material and dose. The old six trained rows worsened from 6/6 to 3/6; on the full panel the warm continuation acquired 7 correct answers and lost 4. One overall percentage would hide this price.

All 4 EXAM pairs `(input, gold)` are already present among TRAIN_CONTROL. A constant answer can give 6/16, the maximal deterministic answer from the passed input alone 12/16. Two conflicting inputs: `0→{1,3}` and `3→{2,0}`. The project exists in the description of the row, but is not an input of this network. Therefore 3/4 EXAM after the corrected warm start must not be turned into evidence of transfer to an unknown input; +1/8 after one dose does not define a sample-efficiency curve or a speed-up. The 600 preliminary updates remain part of the full price.

P48 confirms the same limit. After the backward correction both arms have 12/16, EXAM 3/4, differences of actual between A/B: 0/16. This is the ceiling of the available mapping from input to answer, and all 4 EXAM pairs repeat training ones. According to the saved JSON, the former arms had 1971/1974 NaN out of 2486 weights and the first non-numeric weights at steps 548/20; after the correction, 2486 finite values are recorded in each. I recomputed the consistency of the block sums, but not the LFS payloads themselves.

Sources: [P49 before](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P4901/results/attempt-0002/prestep/before.json), [P49 after](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P4901/results/attempt-0002/prestep/after.json), [P48 raw after](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P4801/results/attempt-0002/raw-after.json).

**Targeted strengthening:** the card names in advance the actually visible input, the collision classes after all normalisations, the constant and the reachable limits, the exact overlap TRAIN/EXAM, acquired/lost and the cost of preparation. For P48 the separate question of the benefit of weighting stays open beyond this set: at input 0 both conflicting sides are weighted equally, and at input 3 the direction of the weight coincides with the direction of the last presentation. The required new distinguishing scientific design must have a separate assignment and budget; renaming or repeating the old PRIMARY for the sake of a favourable answer is forbidden.

### E-03. P49 corrected an experimental copy; the current ProbeNeuralNetwork already has the correct order

**Status: the current source confirms the correction; not a new defect of TensorCore.**

In `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs::TrainStep` the hidden derivative is computed from the former `_w2` (117–123), the embedding derivative from the former `_w1` (133–139); the changes of `_w2` and `_w1` happen later (150 and 161). P48/P49 compare the former and the corrected copies of the probe class, and do not give a general check of the native Transformer/TensorCore backward. The corrected order in this small network does not close the separate defects of optimizer import, of a full native gradient verifier or of all trainable layers.

Source: [native ProbeNeuralNetwork](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs#L117).

A small discrepancy in the documentation: the P49 report, lines 287–289, dates the correction to 30 October; the current Q049 already corrects the origin to 2 November, commit `d3df5e2572375f0293b3a3f0ba12c386c775e0cc`. This is a remainder of source synchronisation, not a refutation of the derivative. During the edit, the date must be checked against the commit metadata and the exact correction carried over into the report, keeping the original historical text as an erratum.

### E-04. P50: the gain of the trained path is confirmed; the experimental reader is not equal to a product import

**Status: a valid narrow result; the transfer of the lifecycle is open.**

The saved journals of the regular consumer give cold 2/4, A 2/4, B 4/4. In A both measures coincide on each EXAM row, the output is constant; its 2/4 is exactly the limit of the constant answer. B has two different orders, and both match the independent gold. In the 8 TRAIN rows there are 8 correct labels; in the 4 EXAM rows, 4. Literally identical TRAIN/EXAM inputs: 0. The report additionally keeps the label permutation 0/4, the registration permutation 4/4 and the dose step 0 lessons of the second class→2/4, 1 such lesson→4/4. This supports the dependence of the result on memory, but not a general conclusion about complex graphs: here there are two nodes, two orders and close textual paraphrases.

The reader in another process has 16/16 correct routes, 16/16 matches of the neighbour ID with a separately recorded arithmetic oracle, `train_calls_in_this_process=0`. My recomputation confirms the consistency of these JSON rows. However, the exporter extracts the private `_tokenizer`, `_index`, `_examples`, and the experiment's reader restores them its own way; for the native `KnnLogicalUnit` the standard export/import, the restored `ExecuteAsync`, schema compatibility and later training are not proven here. The saved reader proof must not be devalued, but the native lifecycle must not be replaced by it either.

Sources: [P50 before](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P5001/results/attempt-0002/before.json), [arms](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P5001/results/attempt-0002/arms.json), [restore](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P5001/results/attempt-0002/restore.json), [report, restoration section](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P5001/results/attempt-0002/report.md#L79).

**Targeted strengthening of P50:** name the three saved parts of the state and the real standard API, separate the disk/new-process/consumer/continue-training proofs, keep all original and additional expenses. The future native acceptance must include the regular consumer, a refusal on a mixed state, on a changed schema/incomplete set of parts, and continuation from the loaded point. The 16/16 of the experimental reader remains a separate performed row; the future native checks are UNRUN.

### E-05. FIX-RET: an old corrected target permanently hinders accumulating the next compatible paraphrases

**Status: a confirmed static composition of the lifecycle; native reproduction was not performed. Priority P1.**

`PromptFlowGroundingModel.Train` first reads all historical pairs of the same `FlowRef`, then adds the new one. `CanAccumulateCompatibleInputFeatures` requires every old pair to have the same positive plan as the new one. `OrchestrationKnnStore.Add` deletes only a duplicate `PairId`; the corrected old targets remain in the history.

A sequence with different IDs: A1 teaches plan A; B1 corrects it to plan B, correctly getting a replacement; B2 is a compatible paraphrase of the already current B. At B2 the old A1 still enters the check and forbids the union. The weights are again replaced by B2 alone; the features of B1 are lost. The presence of one past conflict keeps this behaviour for B3/B4 too. Thus the correction of the narrow scenario A1/A2 of compatible paraphrases does not cover a correction followed by compatible continuations.

Sources: [Train, lines 25–38](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L25), [CanAccumulateCompatibleInputFeatures, 202–242](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L202), [KNN Add, 16–21](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/42.ProjectWikiDomain/OrchestrationKnnStore.cs#L16).

`Retention_ChangedPositivePlanKeepsReplacementSemantics` stops after B1; `Retention_ContinuationAfterRestoreKeepsAccumulating` uses only a history with one target. Therefore the existing 9/9 keep their narrow meaning; this conclusion does not declare them false.

**Targeted strengthening:** define the current target/training generation of the route and the set of lessons compatible with it, without mixing the saved history with the active area of the union. The proposal does not require silently merging conflicting plans. Add A1→B1→B2, A1→B1→Save/Load→B2 and a repeat of B2; check that the B1/B2 features are retained, A does not return, and an independent route does not change. For a real change, the source of the active target and the restoration of the generation must be part of an explicit state contract.

### E-06. Translation correction: the equality of rejected and source does not prove a substitution

**Status: a defect in the contract's distinction of provenance / risk of a false refusal; an observed E2E regression is not established.**

`TranslationCorrectionLearningAdapter.BuildLesson`, line 182, rejects `ActualRejectedAnswer == SourceText` with the code `REJECTED_ANSWER_SUBSTITUTED_BY_SOURCE`. The current test requires this refusal on purpose for a constructed substitution. However, the model can really return the untranslated source text; then its equality to the source is true, and the declared «substitution» is false. The fields contain the text and a non-empty string with the provenance of the check, but do not tie rejected to a concrete receipt of the actual output.

Source: [BuildLesson](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/27.TranslationDomain/TranslationCorrectionLearningAdapter.cs#L175). This should be considered together with the open absence of a regular product caller: one cannot claim that today a user correction is already lost precisely in this chain.

**Targeted strengthening:** distinguish a confirmed model output that coincided with the source from a substitution of the source for another actual output. Tie the correction to an output ID/receipt or to another accepted source of provenance. The positive control is an honest correction of an untranslated echo that was really issued; the negative one is another saved actual replaced by the source. Do not remove the protection without replacing it with a proof of provenance, and do not change the expected value of the test only for the sake of a green result.

## 4. What is already corrected and must not be assigned again by mistake

| Row/area | Checked fact of the current slice | Correct action |
|---|---|---|
| Q036/P36 | `PredicateDatasetRouter.Train` replaces the memory under an explicit full-retrain contract; `RouteClassifier.Train` also declares replacement. One lesson instead of the full history erases the previous content under this contract | Strengthen the caller/material of full retraining and its acceptance; do not turn every `Train` into append and do not mix this with FIX-RET of another model |
| Q037/P37 | `PredicateDatasetRouter.Predict` has an early refusal for an empty array (63–75) and a division of the votes by the actual number of neighbours (84–92) | Do not assign a repeat of the old correction; keep the empty/single-neighbor/ordinary-consumer/restore controls |
| Q033/P33 | The string and the numeric overloads of the classifier have different paths; the fact that one overload lacks trained memory does not prove its absence in all callers | The card must name the exact overload and the conversion path up to it |
| Q034/P34 | In the report, an improvement of the intermediate label did not improve the consumer's result | Keep the producer and ordinary-consumer figures in separate columns |
| Q030/P30 | The late verdict admits a degenerate panel: the same winner at alpha 0 and 1 with positive margins gives no distinguishing test of the mixture | Do not carry over the original broad negation of the hypothesis; keep the useful training of the corpus and OPEN for the indistinguishable factor |
| Q044/P44 | Two training templates cannot be told apart by their set; the report honestly explains why the JSON counter of the identical Stack gave 0, while the real `ForStack` adds GENERIC | Do not count this as a new contradiction of the report. For the library, check the actual candidate set, not the literal grouping Stack |
| Q045/P45 | The absence of an effect is limited to three structural locks of the described route | Do not declare the absence of an effect an absence of the ability of trainable memory in general |
| Q046–Q047 | It is clarified that the name of a class does not prove DPO, and that the absence of a public run does not prove that the class is unreachable from the code | Proof from the actual call, objective and changed state; do not copy a corrected old observation as current |
| Q052/P52 | The historical experiment improved the metadata 0/2→2/2 with the same final answers 4/4; exact memory hid the annotation error | Reconcile the current repair already made to the set, the three keys and the snapshot; do not present the historical defect as remaining without reading the current code |

A neighbouring, not yet certified limit of P37: a non-empty request with zero feature overlap is not equal to an empty array. `PredicateDatasetRouter` can choose the first neighbour at equal distances; `RouteClassifier` already has a separate zero-overlap refusal. This is a candidate for an explicit contract and a contrast control, not a sufficient ground to change the behaviour of the first class automatically: a minimal overlap requirement of its current contract is not independently established here.

## 5. Comparison with planning and navigation

The planning document `codex-2026-11-04-POSTQ011-TRANSFER-AND-EXPERIMENT-AUDIT.md` is honestly pinned to the old core `45bd4e3` and planning `9cd5351`. Its QA11/131 refers to 4 November. This is not an error of the historical record. Today's reader needs a separate dated delta, because the core index already contains later acceptances Q012…Q050. They must not be replaced by a general new number without reading the scope of each acceptance.

In the current core index, lines 3 and 10 still offer navigation with Q012 not assigned and QA11/131; fresher records exist below. Inside the index there is an explicit caveat that the dated NEXT/numbers are historical and that the current count is taken from the Q table. It lowers the risk, therefore this is an **ambiguous entry point and a reading cost**, not a proven unlawful new run. The repair is a single dated current summary and links to the rows, with explicitly historical captions on the old blocks; not deleting the history and not re-certifying all rows.

The check of P48/P49 in no way closes the defects listed in planning: native optimizer import NaN/completeness, broad native gradient, binding P127/P131 and the other transfers. The objects and surfaces of proof are different. The delta must keep these owners and the assigned controls until an independent acceptance of precisely their regular path.

Planning source: [pinned POSTQ011](https://github.com/lubochka/xiigen-planning/blob/b6fd49de851432389df834744a245d970ec57cf6/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/codex-2026-11-04-POSTQ011-TRANSFER-AND-EXPERIMENT-AUDIT.md). Queue source: [Q-index](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md).

## 6. Exact targeted strengthening of the cards and of the task handed over

The index correspondences were checked: Q036→P36-PRIMARY-01→`P36-incremental-router.md`; Q037→P37-PRIMARY-01→`P37-empty-router-query.md`; Q048→P48-PRIMARY-01→`P48-weighting-curriculum.md`; Q049→P49-PRIMARY-01→`P49-probe-warm-start.md`; Q050→P50-PRIMARY-01→`P50-graph-dependencies.md`. The transfer queue with its own Q stays separate.

Each edit of a card needs a concrete observed risk, a lawful case to be kept and a negative control. The general slogan «strengthen testing» is not enough:

| Card | Mandatory addition |
|---|---|
| P36 | Before Train, list the full set of lessons with which the caller must restore the memory; check the second and the third lesson, the old answer after each and after Load; do not mix replacement and increment |
| P37 | Tie the refusal to missing material and the confidence to the actual neighbours; assign a separate decision for a non-empty request without overlap; do not break the positive single-neighbor |
| P48 | Separate the diagnostics of the old NaN, the derivative check and the question of weighting; list the indistinguishability of inputs 0/3, the TRAIN/EXAM coincidence and the actual expenses of all branches |
| P49 | Include the finiteness of each arm in the computed verdict; leave +1/8 as a narrow result, state the old-skill loss and the price of 600 setup; do not claim a speed-up without a curve/repeats |
| P50 | Keep cold2/4,A2/4,B4/4; name the constant baseline and the k1 memory; separate the experimental reader16/16 from the future native API, the regular consumer and the continuation of training |
| FIX-RET / related storage cards | The composition correction→compatible paraphrase and the same composition after restore; a separate active target/generation; do not delete historical evidence |
| Corrective translation training | The exact source of actual rejected: a real untranslated echo is admissible as a model error; a fabricated substitution is rejected through receipt binding |
| All affected cards | A known source SHA, symbol and text anchor; the current admission status; the full expense primary+controls+reader; proven/UNRUN/not established kept separate |

The prompt handed to the executor includes the card's own addition, the exact queue ID, the allowed operation, the saved source and the required surface of the check. An example of a forbidden substitution: «there is 16/16 reader, so native restore is ready». The correct version: «16/16 reader is already recorded; native import+ExecuteAsync+continue-training were not executed and require their own acceptance». Historical completed PRIMARY runs are not repeated for the sake of repairing a wording.

## 7. Which skills were actually applied

This is the list of this independent part, not a claim of a full reading of all 195 skills. Applied skills from old attachments were used as an additional method; the settings of another product's Lite/Enterprise stack, universal scores and release rules were not carried over into the LLM core. User/task authorization stands above such old examples. The current skill files were not changed.

| Role | Exact source | Actual scope/use |
|---|---|---|
| Setup of experiments | core `docs/skills/experiment-design-SKILL.md` | Read in full; unit, factor, baseline, limit of the conclusion and budget |
| Trainable architecture | core `docs/skills/learning-path-audit-SKILL.md` | Read in full; learner/state/consumer, copy against product, load/continue |
| Interpretation | core `docs/skills/score-interpretation-SKILL.md` | Read in full; a measured figure separate from readiness/verdict |
| QA | core `docs/skills/qa-session-type-SKILL.md` | Read in full; QA scope, honest UNRUN, separating a saved review from execution |
| Code check | core `docs/skills/code-examination-SKILL.md` | Read in full; callers/consumers and the cause before the test; static findings separate from native execution |
| Test debugging | core `docs/skills/test-failure-triage-SKILL.md` | Read in full; an independent expected value; the failure stage does not prove the cause; a baseline failure is not automatically a regression |
| Prompt and cards | core `docs/skills/prompt-patch-authoring-SKILL.md` | Read in full; concrete WRONG/CORRECT and the conflict with a lawful positive; numeric score thresholds were not applied to this audit |
| Test integrity | core `docs/skills/test-integrity-SKILL.md` | The relevant parts were read, not the whole large file; raw/receipt/verdict are separate; gold must not be changed for the sake of PASS |
| Architectural classification | `source_instructions/01-all-skills/all-skills/architect-behavior-classifier-SKILL.md` | Read in full; the real state and the authority of the choice instead of the class name |
| Planning and plan checking | same root: `plan-review-SKILL.md`, `plan-self-validation-SKILL.md` | Read in full; the dependence of a correction on the actual path, a lawful positive and refutation |
| Prompt cycle | same root: `promptops-cycle-SKILL.md` | Read in full; a targeted edit of the task, keeping the feedback, not a new training cycle |
| Automation/integration | same root: `integration-testing-SKILL.md`, `e2e-test-matrix-SKILL.md`, `test-integrity-SKILL.md` | Read in full; the boundaries of reader/native/ordinary consumer and the composition of the future matrix |
| Evidence | same root: `audit-protocol-SKILL.md`, `experiment-data-integrity-SKILL.md`, `improvement-measurement-SKILL.md`, `claim-as-hypothesis-SKILL.md`, `self-verification-SKILL.md` | Read in full; frozen source, an explicit causal hypothesis, saved data and negative results |
| Human communication | same root: `human-language-gate-SKILL.md` | Read in full; the cause and the consequence for the user before service statuses |

The current `claim-verification-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `task-slice-golden-rule-SKILL.md` were obtained locally, but this independent part does not claim to have read them in full. The parent accounts for its own separately read stack.

## 8. Local results and further checking

All the listed files are in `/workspace/scratch/bfd06ef0dbe5/audit_work/`:

- `experiment_coverage_131.json`: all IDs, titles, source card path, recorded, the literal source status, the scope of the independent check.
- `experiment_coverage_131.csv`: the same inventory in compact form, without the long status text.
- `experiment_saved_recomputation.json`: the recomputations of P48/P49/P50 and 13 exact Git blob checks.
- `recompute_experiment_evidence.py`: a reproducible read-only recomputation of the JSON/table, without a model or training.
- `experiment_source_manifest.json`: 60 exact source files/reports, size, expected/actual Git blob SHA.

The sources are in `repositories/llm_mvp_core/` under the paths from the manifest; the planning file is in `repositories/xiigen-planning/llm mvp/design to code session/replanning/possibleDifs/codex-2026-11-04-POSTQ011-TRANSFER-AND-EXPERIMENT-AUDIT.md`.

My independent check of the future documentary patch must confirm: the narrow positive results are not cancelled; new findings are not called performed native tests; there is no repeated PRIMARY; Q/P and the two different Q registries are not mixed up; the baseline failures and the independent contract for their repair are kept; each strengthening has its own positive and failure witness. A full broader audit of all runtime-authority zones, all 131 payloads and all historical receipts was not performed by this package.
