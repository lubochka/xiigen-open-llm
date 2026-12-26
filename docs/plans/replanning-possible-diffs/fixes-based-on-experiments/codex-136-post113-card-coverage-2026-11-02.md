# After P113: where the cards were strengthened and how to check the correction

**The late publication base is 3499063:** the author of the next commit already reports a product exclusion of zero-weight pairs; three new native checks remain UNRUN. This code is kept, but its implementation was not re-attested by this audit. R08 now sets the acceptance of the transfer that appeared; the defects of the experimental copy P114 remain separate. The scientific slice and the checked M03 pin are not extended. Details are in the publication reconciliation.

## The last reconciliation of the source before publication — 1aaa3bc

On top of b8c76da a commit `1aaa3bcde570b393e012c6f63dd3c31940a9e7ae` appeared with an implementation of M03. The canonical main builder, a separate PairId, a number of readers/imports, the refusal of collisions and the removal of the PAIR bypass of the floor are already in the source. They must not be assigned again as absent. The author left all six native checks UNRUN; version/default, the reaching of the candidate N16, RULE and the behavioural acceptance remain open. For N15 the main builder case is corrected, for N17 the former cause of the early PAIR refusal; this is SOURCE_IMPLEMENTED / NATIVE_UNRUN.

In the same narrow reconciliation **N18** was found: the new collision-preflight calls TryGetProperty on `[]`/`null` and throws an InvalidOperationException instead of the former managed typed contract. The repair is included in R09. In total the package contains 18 findings on three pinned slices, with a separate current status for each. The scientific part is still limited to 21007e25/b8c; Q129 and the forecast of 39 AddPair did not change. Details and six source hashes are in the [publication reconciliation](../../../../experiments-v2/_audits/2026-11-02-post113-audit/publication-reconciliation.md).

**Checked slices:** main — core `21007e25ec3f6f6634dd8733fc8631ae267e518c`, planning `5fc34f3c19a12d46b7e48707aea89c28b6ec32a0`; additional — core `b8c76da72257d07fd13c11353de78f9cae355415`, planning `ef93337f29f763ace9e97f09ec701575a0b47a23`. Date: 2 November 2026. Ground: [audit 134](codex-134-post113-transfer-and-experiment-audit-2026-11-02.md); chosen decisions: [plan 135](codex-135-post113-addressed-repair-plan-2026-11-02.md).

25 experiment cards, 12 transfer documents (including the new owners 130–133), the current plan 127, README/registry/index and two common contracts were changed. In planning, two deltas, four historical subject cards and the navigation were reconciled. The marker of the new current blocks: `POST113-CURRENT-2026-11-02`. These are substantive requirements, not executed new tests.

## 1. From a finding to the owner of the repair

| Error | Plan | Criterion that excludes a repeat |
|---|---|---|
| N01, two writers from one base | R01 | A real transaction gate of all writers; both updates/numbers are kept, removing the gate turns the test red |
| N02, an evaluation of the old state attached to the new one | R01 | Measured identity is recorded; a stale result does not change the quality of the new state |
| N03/N04, build or the presence of exit instead of a result | R02 | Stage/attempt schema, failure/malformed do not give 0, the callback exactly the assigned number of times |
| N09, a surviving grandchild hidden by the timeout | R02 | The creation of the PID/start identity was observed, the descendant really terminated; missing/alive is not a PASS |
| N05, a NaN comparison passes | R03 | Finite inputs/tolerance/computed errors before the comparison; a lawful zero is kept |
| N06, Content substituted with an old hash | R04 | The hash is recomputed from the consumed bytes, then the frozen source/family is checked; the materializer reads the same immutable payload |
| N07, a third owner with counts 2/2 | R05 | Exact sets/keys/payload owner_id; a lawful unknown-owner refusal remains a permitted refusal without an update |
| N08, a wrong finite coordinate/fraction | R06 | Element-wise equality to the independent expected, energy from the verified coordinates, boundaries of a missing state |
| N10–N14, P114: NaN, all-zero optimizer, finalizer, budget, deadline | R08 | Finite guard; the verifier affects the result; all 16 additional Forward are counted; the timeout is executed; all-zero is checked at the real optimizer boundary |
| N15–N17, partial migration of M03 | R09 | The version corresponds to the payload; the real candidate reaches the floor; schema and restored reader are checked separately; a lawful RULE is kept |
| N18, collision preflight exception on non-object JSON | R09 | ValueKind before TryGetProperty; object keeps the useful Pattern, [] gives a managed refusal, null keeps the former typed skip/bookkeeping |
| The old Q129 oracle requires the corrected bug | The body of Q129 and R01/R07 | After malformed on the present staged A/B the live state is S0; after corrected6/6; the processed lesson and the published one differ |

## 2. Twenty-five concrete experiment cards

Each row below corresponds to an added addressed block in the named file. The former gold, data and order are kept; no additional model calls are assigned. The negative deliberate corruption is applied to a copy of the receipt/array, unless the row directly concerns a future separately permitted native gate.

| Card | Honest positive case | Corruption that the same checker must detect | Boundary |
|---|---|---|---|
| [P104](../experimets/cards/P104-law-eligibility.md) | The original E1–E5 with the former rank1 | A substitution of the full lesson/payload or of the winner with the former number of rows |9 repaired pairs do not close the 16 old conditions; ordinary consumer separately |
| [P107](../experimets/cards/P107-lawful-neighbor-aggregation.md) | Lawful A=B and valid required controls | The same pool/count, a different winner/payload/required verdict | S02 done; budget51/50 kept |
| [P108](../experimets/cards/P108-metadata-carrier.md) | Lawful carrier/null-refusal; dummy build→run1callback | A failed terminal after build; a live or unobserved grandchild | Missing consumed IDs remain NOT_OBSERVED; 2 Train/64 observations kept |
| [P109](../experimets/cards/P109-gold-validity.md) | A full answer according to the former rubric | A wrong number/tail, failure/malformed exit.json | Probabilities separately from 0/3; reencoded IDs are not generated |
| [P110](../experimets/cards/P110-numeric-matrix-cost.md) | A full finite output within the former tolerance | NaN/Infinity/tolerance/finite coordinate | Speed OPEN; the adapter is not the ordinary Predict; no full saved weights |
| [P111](../experimets/cards/P111-reward-credit.md) | The chosen U2 is corrected, U1 kept | AfterU3 with counts 2/2, a foreign payload | Product mapping/restore OPEN, 1/2→2/2 confirmed locally |
| [P112](../experimets/cards/P112-family-disjoint-evaluation.md) | The original ledger hashes and the frozen split | TEST Content with an old or a new hash in TRAIN | The historical hashes are correct; 2/4 and the changed label balance are disclosed |
| [P113](../experimets/cards/P113-feature-energy.md) | Correct finite components/energy | Fraction0.5→0.9 and a finite permutation |4/4 in both; raw halves/tokenizer are not restored from signatures |
| [P114](../experimets/cards/P114-zero-weight-pair.md) | The saved weights and optimizer of B coincide with P-only C according to the receipts and the Git blob identity | Q returned into the denominator; NaN; a mandatory false/missing control cannot give a PASS | The result is already recorded; 3 updates, 4 processed/5 raw, 24 generation + 24 scoring; 16 more Forward outside the main budget; R08 does not assign a repeat |
| [P115](../experimets/cards/P115-bm25-statistics-cache.md) | A statistics cache of the same actual corpus | A new document with an old hash; one wrong count | Preparation/reader windows are separate, no additional Fit |
| [P116](../experimets/cards/P116-e43-file-boundary.md) | Lawful file-local transitions | A transition across the F1/F2 boundary with the former counts | File identity→token stream→counts |
| [P117](../experimets/cards/P117-translation-direction-memory.md) | Its own direction/topic/state_version | A foreign version/direction or an extra owner | R01 concurrency separately from the scientific A/B |
| [P118](../experimets/cards/P118-projectwiki-content.md) | The learned body reaches the assigned plan | Correct ID/hash, but a foreign body | style_source does not replace the content |
| [P119](../experimets/cards/P119-learning-dynamics.md) | Its own single axis from the same S0 | NaN or the metric of a foreign checkpoint | B/A and B/own start are separate; no extra seeds/restarts |
| [P120](../experimets/cards/P120-semantic-compression-laws.md) | not/no and save/load through BigramModelV2 | A foreign next-word or a cross-file pair |2 count-fit×4 files/20 Predict; vector normalisation not added |
| [P121](../experimets/cards/P121-project-adapter-selection.md) | The permitted adapter of the needed project | An extra adapter with the former count/project mismatch | Selected/attempted/updated separate |
| [P122](../experimets/cards/P122-root-channel-unicode-digits-operators.md) | The real Signal of the original ASCII T1/E1 | Finite component/root lineage substitution |2 updates/8 Generate; NO_CONTRAST is admissible, the Unicode corpus is not added |
| [P123](../experimets/cards/P123-design-conversion-critic-evidence.md) | Geometry of the actual prototype according to the frozen rubric | A coordinate or NaN with the former summary/hash | Critic and QA aggregate separate |
| [P124](../experimets/cards/P124-p3-fixed-discriminator-contract.md) | The new law is read, the old one kept | A changed payload/output map with an old hash | Discriminator/gold are not tuned after the result |
| [Q125/P25](../experimets/cards/P25-cold-restore.md) | Ordinary reader of the new loaded target | The source instance instead of the target, or a substituted map |8 lessons/72 Flow; the historical 0 Train does not close it |
| [Q126, saved panel](../experimets/cards/SAVED-STATE-PANEL-0407-01.md) | The same S0 and frozen panel | State payload/a foreign metric with the former count |14DPOupdates under the full contract 38 |
| [Q127, order](../experimets/cards/KNN-ORDER-PERMUTATION-01.md) | Input order→predicates→vector→steps | Finite permutation/steps swap with the former norm |3 fit/30 lessons/36 Execute, the new L2 is not a second factor |
| [Q128, phrase cap](../experimets/cards/PHRASE-COVERAGE-CAP-01.md) | Real spans and eligible-before-cap | A foreign candidate/payload with the same counts |1batch/29 lessons/64 flow+17composer; 843/7 forecast |
| [Q129, held-out](../experimets/cards/HELDOUT-ADMISSION-ATOMICITY-01.md) | After malformed the live state is S0; corrected and reload2/2 | Partial live publication/substitution of retained keep |4batch/4 processed lessons/20 flow+2internal; oldA9/B6 oracle corrected |
| [Q130, target scope](../experimets/cards/METHOD-KNN-SCOPED-EXPRESSION-TARGET-01.md) | The extracted body exactly target→nativePredict | A nested lambda/local expression or a stale content hash |4 Train/32 pairs/32 Predict,k1/k5; a forecast is not a measurement |

### Special correction of Q129

One new warning at the top was not enough: the main body of the card still required `hoa-new` in A after the failure and the final A9/B6. These expectations are replaced by the current staged contract, including the sequence of actions, the identity oracle and the ban on returning the historical A without a separate assignment. On the present code malformedA pays for the processing of a lesson in the private copy, but does not publish it. Equal integrity of A/B is a lawful zero result; an early refusal of B may separately save staging, if this is measured.

The physical work of restoring the index is counted separately from the training calls. The conditional source-derived forecast for the regular sequence: 12 training AddPair +9staging-copy +18 for four Load =39. This is not a new lesson and not a measured runtime counter; the actual number before the launch is unknown. The composition of the lessons and the number of calls of the program are not increased.

## 3. Transfer documents and common entry points

| File | Corrected contract |
|---|---|
| [02 learning state](02-learning-state-and-fixtures.md) | Full payload/actual owner/version and the loaded target; writer and measured identity |
| [03 execution/test](03-test-and-execution-contract.md) | Immutable oracle, a real deliberate corruption, lawful positive, finalizer and a truthful terminal |
| [04 evidence](04-evidence-and-novelty.md) | The axis of benefit separately from accuracy; kinds of proof and missing data |
| [19 translation](19-translation-memory-coverage.md) | The main M04 is already implemented; R01 and the canonical migration are open |
| [20 E2E](20-prompt-domain-e2e.md) | Real prompt→learner→state→consumer, owner mapping without an invented API |
| [29 numerical](29-matmul-right-gradient-locality.md) | Finite errors/tolerance, independent oracle, the P110 forward is not a general backward |
| [52 identity](52-translation-training-identity-index.md) | PairId separately from the semantic key, actual bytes and an atomic migration |
| [126 P108 transfer](126-p108-predicate-carrier-transfer-2026-11-02.md) | A limited signal, M06 already corrected, the old trace incomplete, R02 open |
| [130 P110](codex-130-p110-numeric-projection-disposition-2026-11-02.md) | 44 pure comparisons; an exact synthetic fixture; the absent historical per-coordinate tolerance is not invented; common replacement HOLD |
| [131 P111](codex-131-p111-addressed-feedback-transfer-2026-11-02.md) | Exact sets of owners; U3 as a new deliberate corruption; a lawful unknown-owner refusal; 5 pure comparisons with the former 4 Train/10 Execute |
| [132 P112](codex-132-p112-material-lineage-transfer-2026-11-02.md) | A verified immutable payload goes into training; guard before DPO; 12 pure calls and legacy NOT_EVALUATED |
| [133 P113](codex-133-p113-channel-balance-disposition-2026-11-02.md) | 39 comparisons of saved receipts separately from the native stage; finite corruptions; missing raw/tokenizer; opt-in and HOLD |
| [127 current plan](codex-127-postmerge-addressed-repair-plan-2026-11-02.md) | The assignment of the already done M02a/M03c/M04/S02 is removed; the remainders are named exactly |
| [39 evidence contract](../experimets/39-transfer-evidence-contract-2026-10-30.md) | Actual bytes/sets/components/versions/stages; the corrected checker is connected to the finalizer |
| [40 executor context](../experimets/40-effective-executor-context-2026-11-02.md) | The prompt to hand over contains its own counterexample and the budget limit |
| [01 registry](01-registry.md), [README](README.md), [Q index](../experimets/cards/00-execution-index.md) | Current slice: 114 recorded results, including the partial Q002; 16 not launched, the next is Q115; the owners 130–133 are kept, their creation does not mean a ready implementation |

## 4. What is not changed and why

P101–P103, P105–P106 and the former scientific results were not re-run and did not get a new full attestation. Their current subject open tasks remain with 118/124/127; the common evidence contract is applied at the next directly assigned repair. None of the other historical cards is declared individually checked merely because the common entry has changed.

The product `.cs`, the existing runners, the training data and the saved results are not edited by this package. The three new `.py` are audit checks, not product implementations. An automatic repeat of training after the correction of acceptance is not assigned. The project skills and AGENTS are not rewritten.

## 5. Independent check and publication

An independent researcher of P109–P113 checked the main audit, the plan and the cards, then separately analysed P114 and the partial migration of M03 on the new slice. What the researcher found was corrected: the owner address LessonsFor/tolerance, the unconditional membership for a lawful unknown-owner refusal, the requirement of a real writer gate in the interleaving controls, the absent historical tokenizer/raw state, the Q129 oracle and the source-derived cost of the restoration. The final commands, hashes and limitations are in the [package](../../../../experiments-v2/_audits/2026-11-02-post113-audit/README.md). The record of the review document means a check of this limited scope, not of all historical plans and not native acceptance.
