# Addressed remainders after POSTQ011: Q02, SFT restore and the meaning of the measurements

4 November 2026. Executor of the research: `/root/postq011_card_gaps`. Phase: **READ_ONLY_RESEARCH + the assigned Markdown**. This is an addition to [158](../codex-158-postq011-transfer-and-experiment-audit-2026-11-04.md), [159](../codex-159-postq011-addressed-repair-plan-2026-11-04.md) and [the coverage 160](../codex-160-postq011-card-coverage-2026-11-04.md), not a repeated audit of all 22 strengthened cards. No new FIX, no new PRIMARY and no new scientific result are assigned.

The work order named `a78e55c6617`; the actual reading of Git showed HEAD `8109a63aa2af9292746959751948ca7dc07c012c` and an empty `git status --short` **before this file was written**. Therefore the conclusions below are tied to the bytes and lines that were read; older source statuses of the cards are not declared current automatically. Q01 was accepted on the basis of the saved acceptance 29/29; this worker did not perform it again. The next transfer is Q02→Q03→Q06; Q04 is paused, Q05 depends on it. Scientific QA: 11/131; Q012 is not assigned.

## 1. Q02: a new normalized RULE and a preserved legacy RULE are different expectations

**Existing owner:** `135-R09-PAIR`, [135 §R09](../codex-135-post113-addressed-repair-plan-2026-11-02.md), [127 §M03](../codex-127-postmerge-addressed-repair-plan-2026-11-02.md). The already assigned canonical key, collision, reached-candidate and loaded-target checks are kept; they are not a new finding of this review.

**The present concrete gap.** In 135, line 208, `RULE:TENSE_PAST` is expected. In [TranslationPairTailSignatureLearningTests.cs](../../../../../Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs), lines 73–84, the fixture supplies `VerifiedRuleTags=["TENSE_PAST"]`; lines **158 and 593** require the same form even after the real builder. However:

- [TranslationVerifiedRuleTags.cs](../../../../../27.TranslationDomain/TranslationVerifiedRuleTags.cs), lines 27–30, 142–145, defines the single new form `TENSE=PAST/PRESENT`.
- [TranslationStructuredBatchBuilder.cs](../../../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs), lines 115–122 and 605–610, calls this normalizer and keeps the `=` sign when adding `RULE:`.
- [TranslationVerifiedRuleTagTests.cs](../../../../../Tests/ExperimentFixes/TranslationVerifiedRuleTagTests.cs), lines 84–104, 145–160, 207–220, independently pins the new result `RULE:TENSE=PAST`, the preservation of the verified annotation when rejected is changed, and the reduction of three input spellings to one.

This is a **statically established incompatible expectation**, not a fresh failed test. The product should not be repaired back to the old string, and the observed actual should not be substituted into gold without a contract. When the Q02 QA is assigned, correcting such an outdated assertion is part of the task under [46](../../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md); after that, a build, discovery and the actual results of the corresponding build are mandatory.

**Why one must not replace all underscores with `=`.** [TranslationSemanticKey.cs](../../../../../27.TranslationDomain/TranslationSemanticKey.cs), lines 53–76, removes only separate `PAIR:` segments and deliberately keeps the rest. Therefore the legacy helper cases in the PAIR tests, lines **165–170**, lawfully keep the original `RULE:TENSE_PAST`. Generated-new and legacy-preservation must have different independent expected values. The policy of normalizing a legacy RULE on a real import must be decided and checked with the Q02 owner; the existence of the new tag normalizer by itself does not prove the migration of all old maps.

**A ready short edit for 135/R09 and the addressed entry point of 127/M03:**

> A new verified annotation passes through TranslationVerifiedRuleTags and is written as `RULE:TENSE=PAST/PRESENT`; rejected is not the source of this annotation. Separately check the preservation of an admissible legacy RULE when PAIR is removed: a plain Canonicalize does not have to rewrite old tag bytes. In TranslationPairTailSignatureLearningTests, separate the expected value after the real builder (158/593) from the preservation of legacy segments (165–170). Do not weaken RULE to the absence of the tag or to any exception. After a justified adaptation of the fixture, run the whole assigned native gate on a fresh build.

**Positive/negative cases.** Positive: verified past and verified present keep their own different facts; canonicalized provenance does not lose the legacy RULE. Negative: a change of rejected does not change verified past; a past+present conflict gives `VERIFIED_RULE_TAG_TENSE_CONFLICT`; a missing annotation stays lawfully empty and is not restored from rejected. These are source cases already set in `TranslationVerifiedRuleTagTests`, lines 121–181 and 249–258. The former useful translation, the source floor and the sensitivity of the loaded map from 127/135 remain mandatory.

The saved [P106 report](../../../../../experiments-v2/RP01-MICRO/P10601/results/attempt-0001/report.md), lines 17–26 and 44–61: historically only the semantic tokenizer was trained; the exact strings became 2/2, the variants with a full stop stayed 0/2, after reload 2/2. This is not proof of the answer of the whole translation machine and not permission to silently train executor/verifier again. The historical [before-run-blocked](m03-pair-key-migration/before-run-blocked-2026-11-02.md) is kept as evidence of the prohibition in the former environment, not as a current prohibition on the assigned QA.

## 2. Q02 and TR07/M001: a separate subject panel, not a ready native DPO input

**Gap in the link:** [learning-sets 158](../codex-158-learning-sets-transfer-coverage-2026-11-04.md), lines 11, 48 and 63–77, links the sets to 13/17/20/48/49/62/74 but does not clarify the nearest Q02. The name `dpo.train.jsonl` does not choose the recipient of the training.

**Personally read data:** [accepted.jsonl](../../../../../learning-sets/TR07-OMISSION/ru-en/M001/accepted.jsonl) contains 10 TRAIN rows; the first is `TR07-OMISSION.ru-en.M001.F0000001.P01`: the full prompt sets a kitchen context and the restoration of one missing letter, `source_raw="Молко стоит в холодильнике."`, chosen=`The milk is in the fridge.`, rejected=`The juice is in the fridge.` (source_raw is Russian for "The milk is in the fridge" with one letter missing). `canonical_source` and `canonical_token` are metadata of the reference answer, not new learner input.

[accepted.acceptance.json](../../../../../learning-sets/TR07-OMISSION/ru-en/M001/accepted.acceptance.json), lines 3–5 and 16–18: `DATA_REVIEWED_NOT_NATIVE_TRAIN_READY`, `DATA_ONLY`, native admission `NOT_CHECKED`, training `NOT_RUN`. [export.json](../../../../../learning-sets/TR07-OMISSION/ru-en/M001/export/export.json), lines 2–9: `INTERCHANGE_FORMAT_ONLY`, native import false, 10 TRAIN. The files `dpo.dev.jsonl` and `dpo.exam.jsonl` are actually empty. [The preparation report](../../../../../learning-sets/TR07-OMISSION/ru-en/M001/report.md) separates the review 10/10 from the model result. No new review was performed in this session.

**The real Q02 recipient:** `TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch` → `TranslationMachine.TrainStructuredBatchAsync` → the assigned semantic/executor/verifier maps → `ExportCheckpoint` → a new `TranslationMachine.ImportCheckpoint` → `GetOrchestratorAsync`/the ordinary `RunAsync`. The already existing PAIR test, lines 625–682, reads exactly the target and checks `FinalHumanResult`, `TRANSLATED`, adapter identity and that the checkpoint is unchanged after reading. This is not the `DpoTrainer.StepVector` route, not AdamW and not LoRA.

**The concrete boundary of the format.** `TranslationTrainReadyPair`, builder lines 12–28, requires `id/source/direction/pair_family/a_side/validation_outcome/validation_errors` and optional verified rule tags. `BuildGeneralBatch`, lines 88–100, requires direction and `train_ready`, then tokenizes **ASide**. Lines 130–155 build three typed unit lessons. The exchange export contains only prompt/chosen/rejected, while accepted has a different schema and a different meaning of review-status. Neither of them may be declared a suitable native DTO by changing the file name. `Prompt` and the task context must not be silently lost: the direct native input in this branch is ASide.

**A ready short edit for learning-sets 158 and the reference entry point of Q02:**

> For `135-R09-PAIR`, TR07-OMISSION/ru-en/M001 is only a future additional subject panel. Before the launch, pin a separate projection with hashes of the source accepted bytes, pair/family IDs, the selected rows, direction, ASide, the context policy, review→native admission and an independent expected value of the full translation. Do not assign `train_ready` on the basis of the accepted filename alone. Do not feed canonical_source, rationale, error_tag or gold metadata into the input. If the projection keeps only source_raw and thereby removes the source context, name it a separate check of exact-source memory/readback; do not pass it off as performing the original contextual typo task. Keep the chosen/rejected whole-answer contrast milk/juice and `translation_only`. The new panel does not replace the mandatory RULE, legacy/import, source-floor and collision cases of Q02; 10 TRAIN without EXAM do not prove transfer to new cases.

Positive future control: the exact permitted material through the valid recipient, then a new loaded target outputs a whole correct answer and keeps the state. Negative ones: a wrong target `juice` with a preserved correct ID; a wrong/lost pair provenance; a damaged required imported map. The presence of the word `milk` with the rest of the translation wrong does not close the whole-answer contract. These checks were **not run** here; no data/projection was created. The suitability of this set for Q02 is not established until the named check of the input contract.

**Q03 /135-R02-EXECUTION** gets a separate instruction: its consumer is the lifecycle runner, and the training set is **N/A for this acceptance**. [P10801/Run-Experiment.ps1](../../../../../experiments-v2/RP01-MICRO/P10801/Run-Experiment.ps1), lines 68–93, uses a common terminal for build/run; this already known remainder is checked by the assigned dummy child without a model. TR07 must not become a hidden lesson in the build/run/timeout check. Its future subject use belongs to Q02/its own learner owner, not to Q03. No new Q03 implementation was done here.

## 3. SFT continuity: carry the already assigned contract 159 to its own consumer

**Existing owner:** Q04/FIX-MC, [21](../21-sft-optimizer-continuity.md), [E-SFT-MOMENT-CONTINUITY](../../experimets/cards/E-SFT-MOMENT-CONTINUITY.md). This is not a new numeric repair: the decision already exists in 159 §2. The remainder is the exact applicability to the SFT's own states and to the fixture text.

**The error of an under-specified input.** Card E-SFT-MOMENT-CONTINUITY, line 189, combines FromBytes, format/key/shape/finite validation and successful native import. [AdamW.TryImportPortableState](../../../../../04.TrainingLoop/Optimizers/AdamW.cs), lines 234–290, according to the current source checks format/keys/shapes, copies the arrays and swaps the state; finite m/v and v≥0 are not checked here. [The saved native-result-002](../../../../../experiments-v2/RP01-MICRO/P0601/results/codex-review-2026-11-04/native-result-002.json), lines 81–96, shows for empty/nan `NativeAccepted=true`, `FullStateAccepted=false` and a changed native digest. This is evidence of Q007, not a new run and not evidence of a corrupted MC01 input.

**MC's own lawful contrast must not be replaced by someone else's.** [MC01 report](../../../../../experiments-v2/RP01-MICRO/MC01/results/attempt-0001/report.md), lines 28–30 and 44–47: A before the second lesson Step0/0 entries, B Step1001/16 entries. The saved `pair-summary.json` and A/B `metrics.json` keep this factor, bytes and step. Q007 Step401/4 entries is not the MC contract. [AdamWOptimizerStateRecoveryTests](../../../../../Tests/AdamWOptimizerStateRecoveryTests.cs), lines 286–309, additionally keeps the common lawful fresh Step0 and a sparse state of one parameter with two bindings. A global prohibition of an empty state, or a requirement of moments for all bindings, would break the positive contracts.

**A ready short edit for the addressed top of card 21 and E-SFT-MOMENT-CONTINUITY:**

> Apply the already assigned 159 §2 separately to the intrinsic numerical validity and to the trusted completeness of its own continuation. For MC, keep A Step0/empty as the reset factor; B is admitted under the independent contract of its source Step1001/16-entry bundle. Do not copy Q007 Step401/4 and do not take expected keys from the presented mutant. Success of FromBytes/of an external guard does not equal a refusal of the actual AdamW/actual SFT restore. In the assigned narrow repair, confirm a native refusal of NaN/Infinity/v<0 and of missing-required-entry before the old moments/step/RNG are changed; keep the lawful fresh/sparse positives. Admission/readback controls use the saved states/portable DTO, without H512 preparation and without repeating the second lesson. The general FIX-MC stays paused.

The saved positive experiment stays positive in NLL/retention of preference-sign. The negative numerical controls are a future acceptance of the existing owner, not a result of MC01 and not a new queue. The update formulas, the lesson data and the original dose do not change.

## 4. FIX-MC: the phrase indicator of free generation wrongly took the form of full accuracy

**Exact address:** card 21, line 16, now says «Free generation 0/16 → 0/16». In the source MC01 report, line 76, the number refers to **the presence of the phrase `Returns the`**, and line 58 to teacher-forced target positions. These are different measurements. The presence of a phrase by itself is not a rubric of correctness of a full free answer.

The saved `generation-0000.json`…`generation-0003.json` and `evaluation-receipt.json` in all four folders under `experiments-v2/RP01-MICRO/MC01/results/attempt-0001/` were parsed personally:

| State | Actual RowIds | Generation files/completed | Contains `Returns the` | qualityVerdict |
|---|---|---:|---:|---|
| `A/evaluation/A0` | D1,D2,D3,D4 | 4/4 | 0/4 | NOT_GRADED_BY_CODE_EXECUTOR |
| `A/evaluation/A1` | D1,D2,D3,D4 | 4/4 | 0/4 | NOT_GRADED_BY_CODE_EXECUTOR |
| `B/evaluation/B0` | D1,D2,D3,D4 | 4/4 | 0/4 | NOT_GRADED_BY_CODE_EXECUTOR |
| `B/evaluation/B1` | D1,D2,D3,D4 | 4/4 | 0/4 | NOT_GRADED_BY_CODE_EXECUTOR |

This is a performed **read-only recount of 16 existing JSON files**, not a generation/evaluation of the model. In every raw file stopReason=`LENGTH_LIMIT`. The example [A1 generation-0000](../../../../../experiments-v2/RP01-MICRO/MC01/results/attempt-0001/A/evaluation/A1/generation-0000.json), lines 2–8, keeps the real D1 text, 64 tokens and the stop; [A1 receipt](../../../../../experiments-v2/RP01-MICRO/MC01/results/attempt-0001/A/evaluation/A1/evaluation-receipt.json) separates scores/margins from `qualityVerdict`. This recount does not create a full independent semantic rubric.

**A ready short replacement for card 21 and its current summary:**

> In the saved 16 generations in total (A0/A1/B0/B1, 4 each) the phrase `Returns the` is absent: 0/4 in each state. This is a phrase indicator, not a new measurement of whole-answer accuracy. Teacher-forced TRAIN33/33 and preference-sign EXAM A3/4→2/4, B3/4→3/4 are shown separately. No new correct free answer is proven by this metric; full-answer evaluation is not attributed to the phrase-occurrence counter.

## 5. Admission and the limits of what was done

The resource contract remains [69](../69-transfer-admission-and-priority-2026-10-27.md), lines 35, 46–55: priority for a useful gain strictly >5%, no deteriorations >5% outside the narrow CPU exception; wall time, RAM, allocations, disk/load/save do not become CPU. Corrections of explicit diagnostics/saving/restoring go on a separate addressed ground and do not grant permission for the whole paused transfer.

For MC01 the saved peak 838893568→1254211584 B (report75, +49.51% in the current card 21) does not disappear because of the new wording of the metric or because of a numeric guard. The Q04 pause and the Q05 dependency are kept. For Q02/03 the logical ground does not turn into a claim of a new gain in translation or speed; the future TR07 panel does not get RESOURCE_PASS because measurements are absent.

**The limit of reading.** local/canonical AGENTS, CLAUDE and the named skills were processed again by machine; the applicable first sections/fragments of architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, code-execution/examination, prompt-patch-authoring, human-readable-architecture-audit, output-readability, test-integrity, test-failure-triage were read personally. Experiment-design and human-communication-GLOSSARY were read in full. Large outputs were partly indexed/truncated; a full personal reload of all the huge files is **not claimed**. The cited sources/fragments and the saved reports were read personally; not all files of the family, not all 131 cards.

**Only this evidence Markdown was changed.** The ready edits above have not yet been applied by the worker in the live cards; their limited apply owner is root. Product, tests, runner, datasets, accepted/export/raw/binaries were not changed; no builds, tests, model calls, training or native Load were run. No Git mutations were made. Erroneous read-only `rg` calls to the non-existent `docs/plans/replanning-possible-diffs/learning-sets` and `TranslationLearningBatchBuilder.cs` gave exit2; then the real `learning-sets/` and `TranslationStructuredBatchBuilder.cs` were used. These are search errors, not results of scientific negative controls.

Control SHA-256 of the bytes that were read:

| Path | SHA-256 |
|---|---|
| `27.TranslationDomain/TranslationVerifiedRuleTags.cs` | `02e0c437a0e0c2bcea5eb303108017554535d347fbadfe4ffe46dea111e0232b` |
| `27.TranslationDomain/TranslationStructuredBatchBuilder.cs` | `b8a346a6f8641d50a535f20e1e0d834464ade071090175d3321a5e034c276d8d` |
| `Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs` | `1b6fe0c31b4e2d676198b3986e7705cc3d3735e6762eafef5f4595009435483a` |
| `04.TrainingLoop/Optimizers/AdamW.cs` | `d2df3110f6f88082fbea7b87fa55b4390f2ef1f6c63dcb84ed8f2ff5c03a2b38` |
| `learning-sets/TR07-OMISSION/ru-en/M001/accepted.jsonl` | `f4fd0393161f0f65e060b053f8af51d1bf85f84af20bb1cc65cd01be1e2399e2` |

Honesty check: claim_scope — addressed document/source findings and the saved JSON recount; evidence_scope — the listed bytes/lines; count_claimed — 4 subject sections, **not 4 passes/cycles**; independent_evidence_count — no number of independent reviews is claimed; subagent_id — `/root/postq011_card_gaps`, there were no nested workers; downgrade_needed — no new native/scientific PASS and no full audit of the family.

## 6. Application and check by root, 4 November 2026

The proposals above were applied by the parent session in the current cards and indexes; this is a separate fact after the original worker packet. Plan [161](../codex-161-postq011-executor-context-repair-2026-11-04.md) links each edit to the place of execution. A repeated addressed reading of `/root/postq011_card_gaps` found a wrong common namespace in the new table and an inaccurate description of D4 in the MS01 row. Root reconciled the namespace in the three source classes and the metric in MS01/report, then corrected both places. PAIR/RULE belong to `LlmFromScratch.Tests`, VALUE to `LlmFromScratch.Tests.ExperimentFixes`; a negative D4 means a wrong preference, not a measurement of full generation.

Static checks of the packet: 24 changed/new Markdown files in two repositories; 1 480 distinct local link targets exist, the checked anchors resolve. The old truncated anchor of chapter N44 in the planning README was corrected. The order and composition of the registry's 121 `work-*` anchors are preserved. All rows of the source Q table are preserved: 132 table rows contain 131 unique IDs; these are not 132 experiments. `git diff --check` finished with exit0 in both repositories. These are checks of documents and links, not a check of the execution of all the listed works.

No new builds, tests, training or inference were run. The saved results of Q01 and MC/MS were read as historical evidence; their numbers are not passed off as a new run. The history of scientific results was not changed.
