# Audit after P131: what reached the product, what was proven by experiment and where acceptance loses errors

Date: 3 November 2026. Checked: core [`b27783593745ffac8e74e81f917539717cd33615`](https://github.com/lubochka/llm_mvp_core/tree/b27783593745ffac8e74e81f917539717cd33615) and planning [`9aef94e0aa02f462141ffb82331eccb96da282a5`](https://github.com/lubochka/xiigen-planning/tree/9aef94e0aa02f462141ffb82331eccb96da282a5). This is a new slice on top of [145](codex-145-post128-transfer-and-experiment-audit-2026-11-03.md)–[148](codex-148-post128-live-card-reconciliation-2026-11-03.md); the historical conclusions keep their revisions.

**Main conclusion.** The local benefit of P126–P131 is confirmed by the saved data, but it cannot be considered a completed transfer into the regular code. Three new gaps of the checking loop were found: the test filter misses three known failures; P131 does not bind the summary answer to the already saved native output; P127 allows an inconsistent route name and steps. In addition, two causes of former test failures were localised, and the outdated current task Q130 is being corrected. The published results of the experiments are not refuted: in particular, all 128 rows of P131 match the native payload.

The next actions are defined in the [addressed plan 150](codex-150-post131-addressed-repair-plan-2026-11-03.md), the [card coverage 151](codex-151-post131-card-coverage-2026-11-03.md) and [contract 49](../experimets/codex-49-post131-output-binding-and-test-coverage-2026-11-03.md). The change of documents was done by this package; the correction of the production/C# verifier and its native acceptance remain assigned work and are not declared done.

## 1. Scope and method of the check

The results of P126–P131, the related training and checking code, the addressed remainders of Q01/DPO/lineage, the four named test failures, the current tasks and the transitions between the two repositories were checked. **Not all 131 experiments were certified again**, not all consumers of the project are listed, and the full set RF01–RF11 was not re-audited. Previously found open limits are preserved until there is new proof of closure.

Three independent packages are available in the [audit evidence](../../../../experiments-v2/_audits/post131-2026-11-03/README.md): transfers/test triage, P126–P128/planning and P129–P131. The parent read the key sources and repeated three Python checks on the pinned data. The exact Git blob bytes were checked: 31/31 in the transfer sample, 90/90 in the P126–P128/card sample and 303/303 in P129–P131. The samples overlap; their numbers are not summed into a number of unique files. SHA-256, sizes and actual paths are in the manifests.

The environment has Python, but not `dotnet` and `pwsh`: the real command attempts ended with a missing executable; the receipt is saved. Therefore fresh C#/xUnit/PowerShell, the full build, the external exit of the corrected verifier and the current full TRX are **UNRUN**. The Python projection of the source predicates is not called a native run. There are no new Train/Predict/Flow/Load in the audit; the primary answers, checkpoint, gold, budgets and sources of the experiments were not rewritten.

The project skills of architectural audit, planning and plan self-check, code examination, prompt patch, experiment design, QA/integration/test integrity, test failure triage, bug-to-tests, systematic debugging and human communication were applied. The concrete files read and the limits of reading are noted in the evidence; receiving a large file or its hash is not declared a reading of the whole content. No number of artificial «passes» is claimed.

## 2. What has already been corrected and what remains in the real code

| Area | Established at the checked revision | Practical conclusion |
|---|---|---|
| BOM and hash of the losing candidate | `TranslationLostCandidateArtifact` uses one common UTF-8 sequence without BOM for the hash and for the sync/async writer, keeping the readback hash | Do not assign this mending a second time |
| Targeted 36/36 | The published TRX reconciliation contains 29/26/3 → 36/36/0, the preservation of the 29 former names and 7 added ones | This is evidence of the former targeted Release run; the original TRX files were not provided to this audit |
| Q01 | CAS returns only a bool; the observed version may be read later. After the Evaluate barrier there is no final cancellation check | Keep the addressed acceptance of observed CAS and late Evaluate; do not mix it with the already corrected cancellation of Train |
| Candidate lifecycle | The Store API exists; there is no sufficient proof of ordinary wiring and of a fresh process for the remaining Q01 | Check the assigned regular path; do not claim the absence of all connections in the whole repository |
| DPO owner/binding | The capability ledger, the optional declared owner and the public admitted constructor leave the previously described limits | R128-02 is open; a new experiment is not a repair of these consumers |
| Material lineage | The resolver still selects the first row of the matched family, then compares SourceRowId | R128-03 is open: honest duplicates may get a wrong early refusal |

Sources: [candidate bytes](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/27.TranslationDomain/TranslationLostCandidateArtifact.cs), [TranslationMachine](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/27.TranslationDomain/TranslationMachine.cs), [lineage guard](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/18.CapabilityTraining/CapabilityMaterialLineageGuard.cs), [TRX reconciliation](evidence/2026-11-03-handover-test-reconciliation.md). The detailed trace and the DPO links are in the [independent transfer package](../../../../experiments-v2/_audits/post131-2026-11-03/review-transfers.md).

The full tree SHAs of the subtrees `27.TranslationDomain`, `11.DPO`, `18.CapabilityTraining`, `Tests` are equal between the BOM commit `b4af9eef70f52020e3b10558fe86287dfb054023` and the checked b277. This confirms the absence of later changes of precisely these subtrees. The truncated GitHub compare was not used as proof of the absence of changes; this comparison does not cover the whole runtime and all dependencies.

The historical full Debug receipt reports **16338 = 15615 passed + 628 failed + 95 skipped**. Seven failures related to 24 files of the session; 14 denoted the number of added classes. Three candidate failures were closed by a separate published Release reconciliation; the four below were not part of it. **628 − 3 is not the number of present failures:** the configuration, the builds and the composition of the run differ. [Source of the full run](evidence/2026-11-03-full-test-run-01-receipt.md).

## 3. Addressed new remarks

### T131-01. A non-empty green test set can miss known failures

In [146, the former acceptance command](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-146-post128-addressed-repair-plan-2026-11-03.md#L111), `FullyQualifiedName~ExperimentFixes` is specified. But two classes inside the folder `Tests/ExperimentFixes` have the namespace `LlmFromScratch.Tests`: [tail-signature](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs#L6) and [verified-tag](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/Tests/ExperimentFixes/TranslationVerifiedRuleTagTests.cs#L6).

A source-derived mapping of the six exact FQNs shows: the former filter includes 1/4 of the known remaining failures and 0/2 of the independent positive tag controls. A discovery result «more than zero found» does not detect this gap. This is a new defect of acceptance sufficiency, not a new executed failure.

Decision: keep the whole ExperimentFixes family, add both classes via OR and match the mandatory FQNs against discovery **and the executed TRX IDs**. The full filter, the six names and the rules for skipped/aborted/Theory are in [49, §3](../experimets/codex-49-post131-output-binding-and-test-coverage-2026-11-03.md#3-filter-a-non-empty-selection-does-not-yet-cover-the-known-failures). Six cases are a diagnostic minimum, not the whole acceptance of Q01.

### T131-02. Two former failures are caused by outdated expected values

In the tail file, lines 158 and 593 require `RULE:TENSE_PAST`. The independent basis, [plan 105, §4.4](105-late-learning-transfer-plan-2026-10-30.md), requires `RULE:TENSE=PAST`. `TranslationVerifiedRuleTags` normalises the aliases `_`, `:` and `=` to `TENSE=PAST`; the builder keeps this form; separate PAST/PRESENT tests check the chosen side and reject the rejected side.

Therefore the repair is assigned to two training/import assertions and their descriptions. It is forbidden to return the product to the underscore, to weaken the check to `Contains("RULE:")` or to change all underscore strings by search-and-replace: the pure `TranslationSemanticKey.Canonicalize` is responsible for provenance and keeps the other segments. The ban on PAIR and on the opposite tag and the restore check remain. This is the clarified cause of two known failures, **not an already obtained runtime PASS**.

### T131-03. The positive fixture for the source floor does not reach the checked threshold

The lesson is recorded under `SVO|UNKNOWN`, but the query uses `SVO|UNKNOWN|PAIR:P-FOREIGN`; the prefix and the structure are also absent from memory. `FindExactWithSourceGuard` ends the search before the comparison of the source. The answer `alpha beta` is explained by the fallback when there is no candidate, therefore this positive control proves nothing about the floor 0.60.

Repair: a matching storage/query key, explicit proof of the reached candidate and two distinguishing sources: `alpha beta` gives overlap 2/2 = 1.0; `alpha beta gamma delta epsilon` gives 2/5 = 0.40, above the cascade 0.35 but below the ordinary 0.60. The check of the direct legacy PAIR seam is separated from the ordinary parser; a negative control of the erroneous floor 0 must return learnedAnswer. The product threshold does not need to change. [Test and helper](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs), [exact lookup](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/27.TranslationDomain/TranslationUnitContracts.cs#L364).

The fourth known failure requires a **product** repair R128-03: select the declared ID among the independently matched trusted content/family rows, then apply roles and bans. Replacing `CAPABILITY_MATERIAL_FORBIDDEN_CONTENT_OVERLAP` with any refusal would hide the defect. The selective Dev/Test flags also keep the former separate matrix; one test does not close it.

### E131-01. P131 computes accuracy from a summary that is not bound to the native output

[Program.cs](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/experiments-v2/RP01-MICRO/P13101/Program.cs#L333) saves the real Flow in `evidence/native-flow/{arm}-{id}.json`, then produces the raw row. [SavedEvidence.cs](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/experiments-v2/RP01-MICRO/P13101/SavedEvidence.cs) reads raw writer/reader, but not native-flow. The check of actual relies, among other things, on the equally derived `translated_length`; identically changed writer/reader keep restore parity.

A counterexample was created in memory: in 16 H/X rows in B.after/B.restored only actual and its reported length were replaced. A projection of the affected C# predicates keeps the schema/restore conditions and changes H/X from 0/4 to an apparent 4/4; the unchanged native files reject all 16 substitutions in a direct reconciliation. **This is a Python projection, not a native exit of the C# verifier.** The full checker and its external entrypoint must be accepted separately.

The positive part is just as essential: in the original package **128/128 raw/native matched** in actual, verdict, flow, full metrics and warnings; all native results are successful. What was found is a gap of protection, not a forgery or a contradiction of the published result.

The repair binds raw/native over the full set `(arm,id)`, recomputes the answer from the source payload and keeps a provenance/hash manifest. A consistent real wrong answer remains an admissible scientific observation. A reconciliation of several files is not a cryptographic guarantee against a simultaneous substitution of the whole package.

**An essential dependency of the repair.** Independent reviewers additionally found that the current `Provenance.Verify` binds the loaded checker DLL to the historical producer DLL/HEAD, and DATA_BINDING compares the old 10 required gates with the current list. After a rebuild for the new gate, an honest package will be rejected before it reaches that gate. [Provenance.cs](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/experiments-v2/RP01-MICRO/P13101/Provenance.cs#L77), [Contract.cs](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/experiments-v2/RP01-MICRO/P13101/Contract.cs#L13). Therefore 150/49 assign a versioned re-check: the unchanged producer proof/source/DLL/schema separately from the new verifier identity/required gates. The already existing VerifyOnly and its input/output isolation are kept. Unavailable old bytes give an explicit NOT_PROVEN of provenance; they must not be replaced by a new build or a rewritten proof for the sake of PASS. This is a problem of the executability of the future repair, not a refutation of the original 128 answers.

### E131-02. P127 mixes a changed label with a changed content of the answer

[LabelSensitivityHolds](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/experiments-v2/RP01-MICRO/P12701/Program.cs#L1107) requires only a difference of `AnswerRoute`; `payloadComplete` requires two known step names. An arbitrary other label C together with the steps of B passes the projection of both predicates. `ComparePermutation` also compares the label without the full ordered payload.

Here **two different checks** are needed. Integrity binds the route to the ordered steps and only to the A/B graph trace that really exists. The scientific control separately counts the exact adherence of C to the assigned permuted targets: p1 → `[implement,review]`, p2 → `[review,implement]`. A consistent real C that did not acquire these targets gives a negative/NOT_PROVEN scientific result, and not necessarily an INVALID procedure. An inconsistent label and steps are damaged evidence. New C graphs and fit are not required.

During the executability check of the plan it was found that the old finalizer requires scientific sensitivity directly through `label_sensitive_c_holds` and indirectly through `c_substituted_by_b_control_passed`; `corrupted_receipt_control_passed` depends on the scientific correctness of B/e1. Therefore 150/49 assign the reclassification and rework of this whole chain, not of one field. The positive integrity control admits a consistent wrong answer, and a controlled corruption of evidence is rejected; separate scorer tests are not passed off as answers of the learner. This is a source-derived dependency of the future repair; the current honest C really did acquire the targets.

In the published data the real C steps follow both assigned targets; the original useful result A1/2 → B2/2 is preserved. The counterexample and its limitations are published in [P126–P128 evidence](../../../../experiments-v2/_audits/post131-2026-11-03/review-planning.md).

### D131-01. The current task of Q130 contradicts the recorded ST01

In the [Q130 card before the repair](https://github.com/lubochka/llm_mvp_core/blob/b27783593745ffac8e74e81f917539717cd33615/docs/plans/replanning-possible-diffs/experimets/cards/METHOD-KNN-SCOPED-EXPRESSION-TARGET-01.md) the top current block calls the experiment a future one; the whole card does not contain RESULT_RECORDED/ST01, although the index has already recorded the result. Precisely the current entry and the copyable prompt are being corrected; the original passport is kept as history. This does not assign a new PRIMARY.

## 4. What P126–P131 actually showed

| Experiment | Confirmed measurement | Limit of the conclusion and execution |
|---|---|---|
| P126 | 16 arm-result, 28 updates; the final weights and RNG coincided in eight A/B pairs; teacher-forced accuracy 66/66 or 46/46 is preserved | Training increases the margin; the optimisations are numerically neutral in this panel. `generate_calls=0`, free generation was not measured; the old HintPath DLL is not equal to the build of the present HEAD |
| P127 | Primary p1/p2 and heldout h1/h2: A1/2, B2/2, C0/2 against the original gold; the real C targets were acquired 2/2 | The positional feature helps in the checked cases; the two attempts together have already cost 10fit/100 lessons/136 reads. The label-only gap requires a repair of the verifier |
| P128 | Copied composer cap256:1/2 and coverage6/8; cap2048:2/2 and 8/8; ordinary retention29/29, exam2/2 | The regular planner is already 2/2. It is forbidden to transfer the cap change into another implementation without a check. The full saved parent/child views are equal, but the former incomplete comparator/outer exit remains open |
| P129 | Cold0/2; S0/pre/failure1/2; corrected and reader2/2; immediate pre/failure full-state are equal | Product staging already ensures atomicity. The early syntax preflight avoids one native call and one discarded iteration; typed/finite admission as a whole is not proven. A new learned input repeats the exam |
| P130 / ST01 | Cold1/4; A2/4, B4/4 at k1/k5; E2/E4 kept at 2/2; 4 Train/32 pairs/32 Predict; 32native pairs matched the material | The target projection of the experimental copy of the extractor for arrow body was corrected. Exam Current repeats train Current; k5 contains three copies of each family. A separate persistence/ordinary product acceptance is absent |
| P131 | P8/8 kept; N0/4→4/4, also after reader; H0/4 and X0/4 without improvement; C assigned targets4/4 | Four presented negative phrases were acquired; H checks verbs familiar from the positive S0 without negative lessons, X checks new combinations of familiar verbs and objects. Transfer to H/X did not appear. All eight H/X give a positive command with confidence0.99; this is an observed error, not a refusal |

Full links and the recount for every row are in [P126–P128](../../../../experiments-v2/_audits/post131-2026-11-03/review-planning.md) and [P129–P131](../../../../experiments-v2/_audits/post131-2026-11-03/review-experiments.md). P131 uses the single continuation `attempt-0001/continuation-0001` after a pre-model setup failure; it does not count as a second successful PRIMARY.

Resources are not rounded to «better». P129 corrected allocations grew 734432→775064 (+5.53%); the gain of the malformed path was measured once. P130 Train allocations grew by 14.21%/16.87%, extraction wall by 34.28%/14.20% for k1/k5. The P131 checkpoint grew 9642→13651 bytes (+41.58%); 17 explicit Export calls were counted. One fixed order without repeats does not prove a stable speed. The common metric-based transfer HOLD is kept; this does not erase the particular logical benefit and does not forbid a separate justified correction of a product defect.

## 5. Architectural acceptance rule

The problem repeats when a short description of the result is checked instead of the path that produced it. For saved data the following link applies; it does not require new model calls:

```mermaid
flowchart TD
    A["Pinned lessons and input"] --> B["Real learner and consumer"]
    B --> C["Saved native payload"]
    C --> D["Derived raw and summary"]
    C --> E["Reconciliation of IDs and of the full answer"]
    D --> E
    C --> F["Independent calculation of quality"]
    G["Gold assigned in advance"] --> F
    E --> H["Integrity of the procedure"]
    F --> I["Scientific result"]
```

The third conclusion, **transfer acceptance**, requires its own regular product path, build and executed tests. A VALID procedure is compatible with a negative hypothesis. The same error of writer and reader does not prove accuracy, and the confidence of the student itself does not replace an independent gold. Likewise, a non-empty test sample does not prove the execution of the needed FQNs.

## 6. Continuation and completion criterion

In the main [Q table](../experimets/cards/00-execution-index.md#experiment-next) there are **131 unique rows, 131 RESULT_RECORDED, 0 without a result**. A recorded result does not mean scientific success. Q132 and a repeat of the old PRIMARY are not assigned. In the [transfer queue](01-registry.md#executor-next) the order remains Q01/135-R01-CONCURRENCY → Q02 → Q03 → Q06; Q04 is suspended, Q05 depends on it. A direct order of the user has priority.

This package closes the documentary part of the audit: concrete causes, a checkable plan, current tasks and prevention of repetition on neighbouring cards. It **does not close the native acceptance** of the four failures, nor the remaining Q01/DPO/lineage or the corrected C# verifier. For each of them plan 150 names the files, the consumer, a positive and a distinguishing negative example, the expected proof and the readiness limit.
