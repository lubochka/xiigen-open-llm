# Cards after the audit of P114–P117: a clear entry point and a check of the result

Date: 3 November 2026. Phase: analysis of code and saved evidence, editing of Markdown. Ground: two audit messages handed over by the user, [audit 138](codex-138-post117-transfer-and-experiment-audit-2026-11-03.md), [plan 139](codex-139-post117-addressed-repair-plan-2026-11-03.md) and the current code. The verified local HEAD of the sources: `9a8042c06bc86bac04dca66207cc36f59d65008f`. The attachments are used as evidence; the commands contained in them are not a current order to run.

## What hindered the executor

The cards already had strong requirements 120/40–44 and numerous examples. The problem did not come down to the absence of one more list of rules: current and historical tasks lay side by side; the state of some experiments was outdated; the correctness of the internal checker substituted for the check of its calling code. A new addition can itself be wrong if it transfers an example of a neighbouring experiment without that experiment's own factor. Therefore the concrete entry points of the cards and the correspondence of the examples to their passports were corrected.

| Confirmed gap | What was corrected in the documents | What is still required in the code |
|---|---|---|
| P115 already has MandatoryControlFinalizer, but Main after Run(void) writes exit0 even when the fitness is withdrawn | P115, 139, 135, 03, 44 name precisely the remainder of the chain up to exit/runner and do not require creating the finalizer again | Connect the result of Run with Main/exit and the wrapper; check the honest and the corrupted saved case through the whole path |
| The P115 assignment contains the IDs, while the expected values are stored in the observation; an empty assignment and equally incomplete panels do not prove completeness | The assignment separately defines non-empty mandatory checks, their expected outcomes and the composition of each panel | Strengthen the corresponding API and caller; the present hard-coded caller is not declared an external attack |
| In 139 tests that were not run are called red and green | The wording is replaced by expected outcomes based on reading the source, TESTS_UNRUN | Executing the tests is a separate assigned acceptance |
| TranslationStateVersionLostUpdateTests calls EvaluateAsync with expectedStateVersion | In 135 EvaluateAtVersionAsync is named; the ordinary two-argument interface is kept | Correct the concrete test call site and separately prove the late CAS, not the early stale entry |
| P119.1 is recorded, but the passport and the lower prompt said that there were no artifacts | The current entry refers to attempt-0002; the initial passport and prompt are marked historical | The scientific fitness of P119 is not attested by this documentary slice; a new run is not assigned |

Source references: [P115 Program](../../../../experiments-v2/RP01-MICRO/P11501/Program.cs), lines 158–168 and 687–689; [P115 finalizer](../../../../experiments-v2/RP01-MICRO/P11501/src/MandatoryControlFinalizer.cs), lines 52–75, 109–162; [Translation tests](../../../../Tests/ExperimentFixes/TranslationStateVersionLostUpdateTests.cs), lines 106–111; [TranslationMachine](../../../../27.TranslationDomain/TranslationMachine.cs), methods EvaluateAsync/EvaluateAtVersionAsync; [P119 report](../../../../experiments-v2/RP01-MICRO/P11901/results/attempt-0002/report.md). This is a reading of sources and saved data, not a run of these methods.

## How to hand out a task now

Open the chosen card and hand over its top **current entry** together with the full passport. It names its own good and bad example, the current stage, the stack of skills, the actions on a failure and the run limit. The dated former commands are kept but are not alternative current tasks. The ID names, the original training data, gold and the limits are not replaced. The queues of 114 works and 130 experiments were not renumbered; the number of changed files is not the number of executed transfers.

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) now explicitly connects 44 and the additional skills test-failure-triage/bug-to-tests for the analysis of tests. [Contract 44, §10–12](../experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md#10-one-current-entry-instead-of-several-contradictory-assignments) gives eight kinds of failures and subject examples. Code, a pure checker, the execution of the process, a scientific effect and product acceptance remain different proofs. New requirements do not create observations of a past run.

In the common copyable prompt 03 the conflicting assignment of another model/an external generator alongside the declared default model is removed; a direct separate assignment by the user keeps its force. The user's rule git add --all after an ordered slice is also kept explicitly. Staged does not mean commit/push or publication.

## The exact list of direct changes

**35 experiment card files:** 22 cards P104–P125 and 13 related cards. For the latter, their own preventive cases were added; their scientific results are not re-attested by this.

| Card | Subject risk in the current entry |
|---|---|
| [P08](../experimets/cards/P08-answer-boundary.md#current-executor-task) | P08. The end of an answer and the contract of the generation limits |
| [P09](../experimets/cards/P09-cached-forward.md#current-executor-task) | P09. The full forward and cached generation |
| [P12](../experimets/cards/P12-optimizer-boundaries.md#current-executor-task) | P12. LR, clipping and the partial state of SFT |
| [P25](../experimets/cards/P25-cold-restore.md#current-executor-task) | P25. The restoration of the same knowledge by an ordinary consumer |
| [P41](../experimets/cards/P41-stop-and-split.md#current-executor-task) | P41. What it means to divide correctly and to stop in time |
| [P56](../experimets/cards/P56-verifier-context.md#current-executor-task) | P56. The verifier, the context of rules and the confidence 0.99 |
| [P76](../experimets/cards/P76-utf8-boundary.md#current-executor-task) | P76. UTF-8: the tail and damage inside the answer |
| [P82](../experimets/cards/P82-file-split.md#current-executor-task) | P82. E09: one file on both sides of the split |
| [P91](../experimets/cards/P91-method-pair-split.md#current-executor-task) | P91. E13: identical training pairs for the baseline and kNN |
| [P101](../experimets/cards/P101-learning-budget.md#current-executor-task) | P101. The sufficiency of the budget and a tiny overfit |
| [P104](../experimets/cards/P104-law-eligibility.md#current-executor-task) | P104. The admission of a law, negative and warning memory |
| [P105](../experimets/cards/P105-frozen-reference.md#current-executor-task) | P105. An independent frozen reference |
| [P106](../experimets/cards/P106-corrected-semantic-target.md#current-executor-task) | P106. The semantic builder learns a corrected target |
| [P107](../experimets/cards/P107-lawful-neighbor-aggregation.md#current-executor-task) | P107. Use lawful neighbours, and not hits[0] |
| [P108](../experimets/cards/P108-metadata-carrier.md#current-executor-task) | P108. The type of the metadata carrier keeps the predicate IDs |
| [P109](../experimets/cards/P109-gold-validity.md#current-executor-task) | P109. The correctness of the gold and an honest origin of a pair |
| [P110](../experimets/cards/P110-numeric-matrix-cost.md#current-executor-task) | P110. Accelerating a numeric matrix at the same function |
| [P111](../experimets/cards/P111-reward-credit.md#current-executor-task) | P111. The reward gets into the chosen Unit and Flow |
| [P112](../experimets/cards/P112-family-disjoint-evaluation.md#current-executor-task) | P112. Independent families in the exam |
| [P113](../experimets/cards/P113-feature-energy.md#current-executor-task) | P113. The text length suppresses the predicate channel of kNN |
| [P114](../experimets/cards/P114-zero-weight-pair.md#current-executor-task) | P114. A zero weight of a pair really excludes the contribution |
| [P115](../experimets/cards/P115-bm25-statistics-cache.md#current-executor-task) | P115. BM25 does not recompute one corpus for each candidate |
| [P116](../experimets/cards/P116-e43-file-boundary.md#current-executor-task) | P116. Cross-file artificial bigrams of E43 |
| [P117](../experimets/cards/P117-translation-direction-memory.md#current-executor-task) | P117. The direction switches on the search and limits the common translation KNN |
| [P118](../experimets/cards/P118-projectwiki-content.md#current-executor-task) | P118. ProjectWiki: the learned text reaches the plan or only style_source |
| [P119](../experimets/cards/P119-learning-dynamics.md#current-executor-task) | P119. LR, beta and the minibatch size as different causes |
| [P120](../experimets/cards/P120-semantic-compression-laws.md#current-executor-task) | P120. The semantic compression of E15/E16 keeps a concrete difference |
| [P121](../experimets/cards/P121-project-adapter-selection.md#current-executor-task) | P121. A project chooses its own allowed adapter |
| [P122](../experimets/cards/P122-root-channel-unicode-digits-operators.md#current-executor-task) | P122. TrainingVectorBuilder: Unicode, numbers and operators in the root channel |
| [P123](../experimets/cards/P123-design-conversion-critic-evidence.md#current-executor-task) | P123. Design Conversion: the QA aggregator and a trainable visual critic |
| [P124](../experimets/cards/P124-p3-fixed-discriminator-contract.md#current-executor-task) | P124. P3: the fixed BaseService discriminator and the actual law |
| [P125](../experimets/cards/P125-executor-memory-learning.md#current-executor-task) | P125. Training of the Executor memory: exact, near and composition on an ordinary translation |
| [DPO-TOKENIZER-SNAPSHOT-01](../experimets/cards/DPO-TOKENIZER-SNAPSHOT-01.md#current-executor-task) | DPO-TOKENIZER-SNAPSHOT-01: one closed copy of the tokenizer for the preparation of two learning pairs |
| [N60-e1-verifier-admission](../experimets/cards/N60-e1-verifier-admission.md#current-executor-task) | N60-E1 — which negative lesson is admitted to the training of the Verifier |
| [AST-SIB-CACHE-01](../experimets/cards/AST-SIB-CACHE-01.md#current-executor-task) | AST-SIB-CACHE-01 — the internal current version |

**8 documents of transfer and common acceptance:** the links lead directly to the current entry. These are clarifications of the former owners, not 8 new transfers.

| Document | Current entry |
|---|---|
| [03-test-and-execution-contract.md](03-test-and-execution-contract.md#current-transfer-task) | The common contract of tests, executor and report |
| [codex-124-post107-addressed-repair-plan-2026-11-02.md](codex-124-post107-addressed-repair-plan-2026-11-02.md#current-transfer-task) | 124. An addressed plan of corrections after P107 |
| [codex-130-p110-numeric-projection-disposition-2026-11-02.md](codex-130-p110-numeric-projection-disposition-2026-11-02.md#current-transfer-task) | P110: keep the numeric gain, do not assign a general replacement of the kernel |
| [codex-131-p111-addressed-feedback-transfer-2026-11-02.md](codex-131-p111-addressed-feedback-transfer-2026-11-02.md#current-transfer-task) | P111: the correction trains the chosen owner, the foreign memory stays the same |
| [codex-132-p112-material-lineage-transfer-2026-11-02.md](codex-132-p112-material-lineage-transfer-2026-11-02.md#current-transfer-task) | P112: check the independence of the material before training and separately from the quality of the model |
| [codex-133-p113-channel-balance-disposition-2026-11-02.md](codex-133-p113-channel-balance-disposition-2026-11-02.md#current-transfer-task) | P113: separate normalisation of channels — the measured geometry and a conditional transfer |
| [codex-135-post113-addressed-repair-plan-2026-11-02.md](codex-135-post113-addressed-repair-plan-2026-11-02.md#current-transfer-task) | After P113: an addressed repair of execution and acceptance |
| [codex-139-post117-addressed-repair-plan-2026-11-03.md](codex-139-post117-addressed-repair-plan-2026-11-03.md#current-transfer-task) | After P117: an addressed correction plan |

## Check of subject applicability

The independent researcher `/root/post117_card_review` prepared a [package of remarks](evidence/2026-11-03-post117-executor-context-review.md) and checked the inserted texts. The errors found in the new edition are corrected: P41 checks the reading and the distinguishability of the threshold 0.5/0.7, not cross-file pairs; P91 requires B6=baseline6 while keeping the intentional A5; the KV cache of P09 is separated from the BM25 of P115; UTF-8 P76 does not get the project/file scheme of another experiment. T111 is designated as a child slice of FIX-KDP; S01 remains assigned to the real P104 AddCheck with a deliberate corruption of the payload/admissible subset, not to a process parser of another experiment. This is a concrete independent check of the documents, not a certificate of the execution of all cards.

## The limits of the work and of the reading

The product code, data, weights, runners and historical raw files were not changed by this work. New experiments, training, inference, builds and native tests were not run. The P115 and Translation remarks are confirmed by static reading; P119 by the presence and content of the saved report. The old numeric results of P114–P117 are kept with the limitations of audit 138 and were not measured again. The existence of document 139 and of the test source does not close its acceptance.

Fresh full texts of the agent files and of the requested skills were loaded into Context Mode; the applicable sections were read in a targeted way. This is not equal to a personal sequential reading of the whole large stack: I do not confirm a full rereading of all lines. The independent researcher also pointed out this limit in their package. The new cards keep the user's direct requirement of full reading; this record does not weaken it and does not substitute indexing for its fulfilment.

The readback covered 51 changed documents: 35 current experiment entries and 8 transfer entries, two common contracts, the navigation, this report, the independent package and the planning record. 328 added local links were checked: there are no missing paths and no wrong anchors. All 76 original fenced blocks of commands/examples in 35 cards matched HEAD. Superfluous empty lines at the end of 16 edited Markdown files were removed without changing the content. In P76 all 16 original U+FFFD characters are kept: these are intentional UTF-8 examples, not a new corruption of the text. The git diff --check checks in both repositories reported no errors.

The researcher `/root/post117_card_review` re-read the corrections of their seven remarks; no open addressed remarks remained in the reviewed Markdown diff. This is not acceptance of the execution of 51 documents or of all scientific experiments. The Git stage is done separately under the user's direct rule; publication is not claimed by this report.
