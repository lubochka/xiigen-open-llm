# Transfer audit: check of execution, strengthening of the plan and of the working cards

**11 November 2026. Result of the documentary work order: the checked conclusions are kept, the plan is clarified, the current cards are changed. Product repairs and a new native acceptance remain separate work.**

This is a continuation of the [audit F01–F13](../2026-11-11-experiment-transfer-audit.md) and the [14-step plan](../repair-plan.md), published by the previous session in core d9fc526b61a11312baefef5b1246064552bc4c85. The numbering of the findings is kept. New limits of existing findings and defects of the repair draft itself are listed separately; the number of errors does not grow by naming one mechanism again.

**Late reconciliation before publication:** the branch moved forward to 05caa77; the parallel DRAFT6a6628 added PlanAdmissible without product wiring. B01 is now IN_PROGRESS. The later 45cd22 changed only the board: B13–B16 were added, B03 was clarified and the denominator of the new solution was recognised as unfit; the product code of 05caa did not change. Its new resource justification repeated F02; card 109 was additionally clarified. A [separate delta with sources and limits](05-late-b01-delta.md) takes priority for this new state.

## 1. Sources and sufficiency of the check

The source code and the saved results are pinned at core **55cfd9d00bbebdeae04da7c505b84d0b1cb9b747**. Planning was originally read at f7a05c7dc13a335006caa4cd8ef6695adce27bf0; before the edits, the parallel publication **3fb0519e4a37e72bcf65b4dde85bab154d23511f** was taken into account. Core d9fc changed documents, not the checked code. This fact is checked by the composition of the commit; it does not replace a reconciliation of the new version before a future execution.

The list of 124 work rows of the registry and 131 Q rows of the index is an **inventory**, not 124/131 fully repeated experiments. The deep coverage of this continuation: P48/P49/P50/P52/P54/P58, Wiki feature reuse/epochs, PromptFlow active target/body, correction provenance, probe loss, evidence sink/finalizer, batch inventory and a limited text proof of ROW124. The other cards are not declared scientifically certified.

In the two main reproducible calculations, **58 unique input files** were checked: nine in product-recomputation, 50 in evidence-recomputation, with one common P52 source. For each, the Git blob SHA1 and SHA256 were checked; after reading, the inputs are unchanged. In the late delta two more new JSON receipts at pin05caa were recomputed separately: in total 60 unique inputs of three calculations. This is the number of calculation inputs, not the number of fully read documents. [Product receipts](product-recomputation.json), [evidence receipts](evidence-review-portable-recomputed.json).

| Level | What was done | What is not confirmed by it |
|---|---|---|
| Source review | Producer/caller/guard/consumer, writer/runner, concrete branches of the current classes | Native reachability of each case through the regular API |
| Saved raw | Independent analysis of three guard TRX; console full-suite; source fixtures/JSON | A new current test run |
| Derived receipts | ROW124 joins/counts/sizes and the author's full-suite JSON | A repeat of the binary conversion of all objects |
| Fresh analytical calculation | Exhaustive interval oracle; WC01 numerical replay; P49/P52; scalar loss | C# tokenizer/facade, speed, allocations, trained result of the new product |
| Documentary check | Insertions keeping the former bytes, source manifests, review and publication | Implementation of the described repair |

.NET SDK and PowerShell were not found in the working environment; new native build/test/mutation, production model calls and scientific experiments: **0**. The main full-suite TRX of 22 273 912 bytes was not obtained: two blob reads ended with Transport closed. The empty content of the response was not taken for an empty file. There is no independent XML parse of this main TRX.

## 2. Reconciliation of all 13 conclusions with the current carriers

| F | Link with B | Verdict of the continuation | Remaining action |
|---|---|---|---|
| F01 | B01 | The loss of the admissible phrase plan is confirmed by source/replay; the late DRAFT already has an exact-count helper without wiring | Finish the wiring of the existing helper and accept the ordinary reader/target/fallback/resources |
| F02 | B13 | The historical fraction 3.3% does not prove a product overhead<5%; the new mixed 4.4% repeats the error; a late correction to 109 was added | The historical/new descriptions are clarified; a matched product A/B is still absent |
| F03 | B05 | An untracked root has no exclusive owner; the lazy sink is created after the actions have begun | Claim before preparation/Train, owner-only writes and collision tests |
| F04 | B06 | The internal receipt does not certify the outer run; P58 has early branches before status | Keep partial/invalid/no-contrast and check the real executor→sink→terminal |
| F05 | B14 | In P50 guardProblems does not govern learning/hypothesis and return 0 | A single validity decision and subprocess checks with learner=0 |
| F06 | B03 | In P52 attempt2 the saved numeric field ceiling=0 is wrong; the real one is 2/4 | Correct the writer; an independent oracle and a dated correction, keeping the raw |
| F07 | B15 | New-only P49 has input overlap 3/4 and pair overlap 2/4 | Correct the names/groups of the writer; a native learning repeat is not needed |
| F08 | B11 | The history of A hinders the accumulation of B1/B2; the body is limited by FlowRef, but not by the active revision | Active revision, immutable PairId, a check of the whole checkpoint before publication |
| F09 | B10 | Inequalities of strings do not prove the actual response; a source echo can be lawful | Server-owned provenance and an atomic claim of delivery before Train |
| F10 | B04 | The clipped objective and p−y diverge at saturation | Stable CE in the logit domain, a separate name for the clipped diagnostic, gradient controls |
| F11 | B02 | 7 updates = 4 active/14 empty epochs; all 3 975 parameters coincided bit for bit | The numerical correction is already made; early-stop remains a separate hypothesis |
| F12 | B08 | 119 classes have no positive term in the pinned manifest; 21 guard outcomes are corrected | Explicit distribution of the classes, discovery and a first-match check |
| F13 | B16 | Healthy main P58: 105 Unit lessons and 56 two-Unit chains | Full stage/selected-case ledger; do not call a subtotal the cost of the class |

The table takes into account the [board at 45cd22](https://github.com/lubochka/llm_mvp_core/blob/45cd22eb4cd15ad75511ac8580d185775c965c06/docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md): all F01–F13 are matched without an artificial equality of the number of rows.

B07 is the already recognised limit of the interrupted historical full-suite. B09 is a separate condition of the scanner with an absent/unfit solution. B12 is a separate store/caller contract of empty and zero neighbours. They are kept in the plan, but are not presented as three new measured user failures.

### 2.1. The confirmed useful parts are not cancelled

The current P48/P49 finite-verdict is corrected in the described area. The current P58 computes the ceiling 1/8 separately from cold 0/8, uses TRAIN-control and ComposeStatusPayload from the validator. The earlier accusation that P58 has literals everywhere no longer applies to this source. F04 concerns the reachability of the write and of the external terminal, F13 the expense.

The Wiki hoist of Featurize is already done. Its green semantic reverse mutation shows equivalence, but does not protect the resource gain — that is a separate criterion. Card 32 FIX-WK does not get permission for a transfer from the accepted FIX-WC.

The regular Mode2 now reads the chosen body on a normalised exact prompt thanks to FIX-P118. The historical N28-B «does not read the body» is corrected by a dated insertion in planning. This does not extend to paraphrases. The claim «any zero-overlap neighbour outputs another flow's body» would also be wrong: the current composer has an additional exact guard. [Composer source](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/42.ProjectWikiDomain/TrainedRouteComposerUnit.cs).

The positive conclusions of the previous audit about the Method KNN facade and the DPO cache are kept as its bounded evidence; they were not re-certified by a new native run of this continuation.

## 3. What exactly was recomputed

### P54: consistency of selection and admission

For 8 tokens the current winner covers 6/8 with one span and is rejected, although 4/8 with two spans is admitted. The second case, with 6 tokens, has the same coverage 4/6, but the current tie-break chooses one span instead of the admissible two. Each pattern gives five non-overlapping plans, including the empty one. [Planner](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/27.TranslationDomain/TranslationPhraseCompositionPlanner.cs), [caller](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/27.TranslationDomain/TranslationTrainedUnits.cs).

The proposed DP keeps the best suffixes separately for count=0, count=1 and count≥2, with the exact count inside the tie-break. A full combinations oracle independently enumerates the admissible non-overlapping subsets. On all 33 866 interval graphs for lengths 1–5 there are no discrepancies. This is a finite check of the construction, not a proof for all Unicode key orders, lengths 6–8, target compatibility or expenses. The product acceptance of §3.1 remains necessary.

### Wiki: an update is not equal to an epoch

On the pinned ASCII fixture the ledger [2,2,2,1,0,…,0] was obtained, with a match of all 3 975 double bit patterns with the archived snapshot. The source-equivalent replay method of the former audit was used again; the independence here is the check of the source blobs, of the form and of the result, not a claim of a second independent C# implementation.

The first full epoch without changes is the fifth. It is forbidden to hard-code 4 or 7 as a general new limit. After the hoist that was done, the empty epochs repeat scoring, not the former Featurize inside the loop. The speed of early-stop was not measured. [Native source](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs).

### P49/P52: different axes must not be called one number

P49 relative to new-only: e-t1=(0,1) has a familiar input with a new target, e-t2=(2,3) is a new input, e-t3/e-t4 are familiar pairs. Three groups 2+1+1. Warm+new gives 4+0+0. The constant ceiling of the panel is 2/4; the ceiling of a function of the actual input alone is 3/4 because of contradictory gold at input=0. The example Input1→5 from the published plan is not a row of this corpus; it is now explicitly replaced by a dated clarification with the real e-t1. [P49 helper](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/experiments-v2/RP01-MICRO/P4901/src/FinitenessGovernedVerdict.cs).

P52 has two gold answers with two occurrences each. Answer ceiling=2/4, tense ceiling=2/4. The field of the saved attempt-0002 does equal 0, and the writer takes it from cold. A correct result of another attempt does not correct this JSON pointer. The address gain 1/4→3/4 is kept separately from the zero A/B translation gain 4/4→4/4. [P52 saved metrics](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/experiments-v2/RP01-MICRO/P5201/results/attempt-0002/metrics.json), [writer](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs).

### Loss: finite does not yet mean a consistent function

With logits [0,−20] the probability of the target≈2.061×10⁻⁹. The current clipped loss=16.11809565 has a central difference of 0. Stable CE=20.000000002 has a derivative≈−0.999999998, which coincides with the p−y used. The useful gradient must not be zeroed for the sake of agreement with the clipped diagnostic; the chosen repair is to the formula of the reported CE. This is a scalar calculation, not a gradient test of the neural network. [TrainStep](https://github.com/lubochka/llm_mvp_core/blob/55cfd9d00bbebdeae04da7c505b84d0b1cb9b747/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs).

## 4. Reliability of QA execution

[The independent evidence review](evidence-review.md) contains references to source lines and detailed limitations. Its main results:

| Historical guard run | Passed | Failed | Recorded |
|---|---:|---:|---:|
| Reverse mutation | 24 | 36 | 60 |
| Fix | 45 | 15 | 60 |
| Restore | 45 | 15 | 60 |

All 60 names matched; 21 Failed→Passed, 15 Failed→Failed, 24 Passed→Passed. This confirms the addressed repair; it is not the number of current full-suite failures. From the remaining raw messages, 119 classes were extracted that matched the saved list; in the 33 physical lines of the pinned batches.tsv no positive term was found for them. The native discovery/first-match scheduler was not run.

The full historical console gives 13 751 passed + 501 failed + 94 skipped = 14 346 recorded and Test Run Aborted. The names of all 501 failures matched the author JSON. These 501 are a lower bound of the failures detected in that run. The arithmetic 501−21 is not a new baseline.

An existing runner that passes through the real exit of the child was found; it is not declared missing. However, a bounded incomplete run may have exit 0. When the TRX is missing, the summarizer takes the journal counts, and COMPLETED_* stays readable/closed. This is a source-confirmed path, not a claim that a specific past run was substituted. The acceptance finalizer must distinguish an incomplete diagnostic summary from a confirmed native run.

B09: count=0 parsed projects mixes a synthetic no-solution case with a malformed or all-missing real solution. The healthy current solution is not declared broken. The repair checks the valid/foreign-copy, synthetic/no-solution, malformed, all-missing and mixed-target cases.

## 5. ROW124: what could be confirmed about the binary evidence

31 published text files were received in full and checked against their blobs. 6 201 unique paths, 2 027 object pairs, 622 840 stripped bytes, 16 batches and 255 buckets were recounted. The size joins and the totals agree; this is not a repetition of the transformation of the binary objects themselves.

The package belongs to the historical commits 68f0ce4949958b6d560b1630626fdfcc2af8f0dc → 187b54b8844a3cdce7d6c931afe0aa7dca67d9a0. It has no source executable transform script, and the per-path detail stores PROVEN and sizes without a computed output SHA256. Therefore the repeated check is limited to the composition/arithmetic of the receipts. The author's former proof is not refuted by this; the present restoration is not proven either.

A future separate operation needs the source/hash of the measuring tool and per-pair pre/expected/computed oid. The restoration is done from the verified original, not by mechanically adding CR before every LF. The new operation gets a separate final-state check. This audit did not execute it.

## 6. The plan itself was checked and corrected before hand-over

The independent review found specific gaps in the proposed construction. They were corrected by dated additions directly in the plan and the cards, preserving the published history.

| Error/insufficient definiteness | Solution introduced | Distinguishing control |
|---|---|---|
| Two duplicates simultaneously see the absence of a committed outcome | Atomic in-flight claim ReceiptId+LessonId before Train, canonical fingerprint, shared IN_PROGRESS/terminal | 2 deliveries / 1 accepted corrective dose; Train counter, not only one published state |
| The new typed receipt can still be wholly caller-supplied | A proposed server-owned immutable issued/verification registry, opaque IDs and canonical lookup | A forged third text/a foreign receipt is refused before Train; a genuine source-echo is admitted |
| A repeated PairId can link new weights to an old KNN pair | Immutable PairId→payload, conflict before mutation, candidate import checks target/mode/FlowRef | B uses the ID of A; conflicting checkpoint; the former state is unchanged |
| After a failed Train/CAS the claim can mistakenly be cleared and the dose repeated | Terminal FAILED_AFTER_TRAIN/UNKNOWN_COMMIT_STATE; there is no automatic retrain | A repeat after a spent Train returns the outcome without a second call |
| The P49 control is described by a pair that does not exist in the corpus | Explicit correction to e-t1=(0,1) versus new 0→3 | A change of target does not change input novelty |
| Python -O switches off assert, leaving the PASS fields | Fail-closed guard when assertions are disabled | An optimized invocation is rejected before calculation/output |

The server-owned registry, the active revision and the in-flight claim are **designed** here. Neither already existing APIs nor a proven exactly-once delivery through a crash before a durable checkpoint are claimed. An unknown commit state remains an explicitly limited outcome.

## 7. Repair queue and closing criterion

The 14 steps of the existing plan are kept. After the late DRAFT, step 3.1 is IN_PROGRESS; done=0, in-progress=1, remaining=13. No product step is moved to done on the strength of this documentation. The numerical corrections F02/F11 and the preparation of a reproducible calculation are done; comparable product measurements and algorithmic changes remain open.

| Queue | Owners / steps | What must appear for closing |
|---|---|---|
| 1 | EvidenceSink + runner/finalizer; §1.1–1.2 | Exclusive owner before actions; unchanged old bytes; terminal on late failure/abort/missing raw |
| 2 | P50 §1.3; P52/P49/P58 §2.1–2.3 | The guard controls verdict/exit; independent ceilings/overlap; a full actual ledger |
| 3 | Phrase planner/caller §3.1 and resources §2.4 | The best admissible plan; both witnesses through the ordinary reader; matched A/B, a sensitive mutation |
| 4 | PromptFlow §3.2; correction §3.3 | Active state/body identity; authenticated provenance; duplicate concurrency; atomic restore |
| 5 | Probe loss §3.4 | Stable CE and independent finite differences, the former backward-order fix kept |
| 6 | Inventory §4.1; Wiki §4.2–4.3 | Explicit routes of the 119 classes and discovery; resource-sensitive guard; a separate bounded early-stop experiment, if assigned |

Acceptance joins a specific owner, an ordinary consumer, an independent expected value, positive/negative/retention, a sensitive mutation, source/assembly identity, the full expense and a genuine terminal. A correction of a document, a helper-only PASS, a manual replacement of JSON, a weakening of threshold/gold or the subtraction of historical failures do not replace this.

## 8. Which cards were really strengthened

In this continuation, **14 current core cards/common contracts** were changed, separately the repair-plan itself, and **3 current planning setups**: 18 existing documents in total. The previous publication d9fc/3fb is kept; together with it the combined documentary coverage is 24 unique cards/contracts, plus the plan. This is not the number of scientifically re-checked experiments.

Core: 03, 04, 15, 20, 32, 48, 106, 109; P48, P49, P50, P52, P54, P58. Planning: N28 memory/correction identity, N29 rejected annotation, N60-01 measurement seams. [The map with exact paths, grounds and checks](03-card-acceptance-matrix.md) and [the manifest of insertions](document-change-manifest.json) show the real changes. Every insertion is dated; removing only the insertion restores the former bytes of the file.

Neighbouring cards got **their own** conditions: 20/48 — full body/revision/fallback; 32 — its own resource admission instead of another card's metric; N28 — the temporal boundary of the already corrected consumer; N29 — the address/translation axes and the availability of runtime features; N60 — a physical stage ledger and the failure branch. These are checkable contracts, not the same general slogan in all files.

## 9. Remaining limits

There is no new full-suite baseline, no full binary/LFS scan, no audit of all writers and of the shell runner as a whole, of all 131 cards, of all language directions or of all neural/state pathways. The large governance documents/cards were read by their applicable sections; a full reading of the whole corpus is not claimed. The named architecture, planning/review, prompt-authoring, code examination, experiment design, test integrity, failure triage and human-readable skills were used; [the review](final-review.md) distinguishes the scope of the root check from that of the independent check.

Useful next checks were chosen according to the specific unclosed risks above. Additional mass runs for the sake of a number of green tests were not performed. Historical raw, product code and tests were not changed by this documentary work order.
