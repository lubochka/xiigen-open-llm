# Possible divergences of RP01 / research no. 12: the identity of corrections and the atomicity of the training of Units

Date: 2026-10-16. Status: **DRAFT; code-source audit; native probe NOT_RUN; quality NOT_MEASURED; independent CODEX/Astra review NOT_DONE**.

The snapshot of the code by which the claims were checked: `llm_mvp_core@0eccbdc3c4efb90adf1d699806cbfa9f5610998d` (`codex/dpo-implementation`). The neighbouring full work: [planning: N23 new hypotheses](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-NEW-UNIT-CASE-IDENTITY-AND-NONATOMIC-TRAINING-2026-10-16.md> "Historical ref llm_plan3; the local file may differ") and [micro-experiment](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-MICRO-UNIT-IDENTITY-AND-ATOMICITY-2026-10-16.md> "Historical ref llm_plan3; the local file may differ").

## Why this check is needed

The training of a separate Student RP01 by means of DPO/LoRA must not be equated with the former trainable translation through `SemanticTokenizerUnit` + `ExecutorUnit` (exact/phrase/word/KNN) + `QualityVerifierUnit`. The first route really changed LoRA; free generation in the saved RP01 exams did not improve (C# 0/3→0/3, ENRU 0/4→0/4). In the second route the trained memory could improve concrete answers independently of the gradient Student. For the historical E09/E14/E34 and cross-branch DPO evidence see [11 actual training results](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/11-CROSS-BRANCH-REAL-LEARNING-RESULTS.md> "Historical ref llm_plan3; the local file may differ") and [12 matrix→KNN](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/12-MATRIX-KNN-TRANSFER-PROVENANCE-AND-EVALUATION.md> "Historical ref llm_plan3; the local file may differ").

Here *two more*, lower-level mechanisms of the deterioration of the quality of a Unit are checked intentionally, and the already described missing SourceLang, vector active-count, first-hit kNN, BPE vocabulary drift, no-op-training, false-synthetic accuracy are not repeated.

## N23.01: the case of the source is lost in the learned correction identity

**Evidence from the code:**
- [`27.TranslationDomain/TranslationTrainedUnits.cs` L80–95](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:80> "Historical ref 0eccbdc3c4efb90adf1d699806cbfa9f5610998d, L80-L95; the local file may differ"): the store `_signatureCorrections` compares the keys `StringComparer.OrdinalIgnoreCase`.
- [ibid. L124–148](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:124> "Historical ref 0eccbdc3c4efb90adf1d699806cbfa9f5610998d, L124-L148; the local file may differ"): `TrainOnExample` assigns the correction by `Normalize(Input.RawText)` (whitespace-only), without keeping a separate case identity.
- [`TranslationCheckpointContracts.cs` L75–95](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationCheckpointContracts.cs:75> "Historical ref 0eccbdc3c4efb90adf1d699806cbfa9f5610998d, L75-L95; the local file may differ"): the export of only one normalized text key/correction.

Consequence: `"US"` and `"us"` cannot keep two different correcting `TokenizerOutput` in this dictionary; a new record replaces the previous one. This is a **collision verifiable by the code**. The usefulness of both corrections for a real task depends on the laws of the domain. **Separately from N16:** here SourceLang is fixed as identical; the divergence is caused by `OrdinalIgnoreCase`. **Separately from N21:** the generator itself must produce an oracle-corrected pattern, and not a bootstrap self-label, otherwise the difference cannot be evaluated.

Check: two rows and the order A→B / B→A, same-language, a controlled `SentencePattern`, compare `Tokenize(A/B)` and export corrections; then a shadow composite `(SourceLang, Ordinal normalized text)`. Show paired semantic gains on a fixed blind panel with two domain laws that are significant by case, otherwise do not declare an improvement of the real training.

## N23.02: a partially applied batch changes a Unit before the report of a successful training

**Evidence from the code:**
- [`TranslationMachine.TrainStructuredBatchAsync` L89–145](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:89> "Historical ref 0eccbdc3c4efb90adf1d699806cbfa9f5610998d, L89-L145; the local file may differ") calls `trainer.TrainOnExample` sequentially on the same runtime, but does not take a pre-batch snapshot and does not roll back the Unit state applied earlier at an exception.
- [`SemanticTokenizerUnit.TrainOnExample` L124–139](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:124> "Historical ref 0eccbdc3c4efb90adf1d699806cbfa9f5610998d, L124-L139; the local file may differ") can throw `JsonException` from the deserialization of `ChosenOutputJson` of the second row.
- [`TranslationMachine.ExportCheckpoint` L260–312](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:260> "Historical ref 0eccbdc3c4efb90adf1d699806cbfa9f5610998d, L260-L312; the local file may differ") exports the Unit state even after a former partial mutation; `TrainingHistory` and `HasStructuredTraining` are set after the completion of the full batch.
- A separate `ImportCheckpoint` [L314–345](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:314> "Historical ref 0eccbdc3c4efb90adf1d699806cbfa9f5610998d, L314-L345; the local file may differ") validates the checkpoint in advance; **do not transfer** the problem of the training transaction to the whole checkpoint code.

Two examples in a clean local machine: A is valid and changes the learned correction; B has malformed JSON. An exception is expected, but the state of A is already changed, although the batch is not published as successful. Observe `_hasStructuredTraining=false`, the absent successful batch history and the changed `SemanticTokenizer.SignatureCorrections`. Control: an invalid B as the first record must not mutate, two valid examples must train successfully. Shadow treatment: preflight of all examples + clone/copy-on-write apply + atomic adoption; reject leaves an identical state hash, but the successful arm does not degrade.

**Causal qualification:** the source proves the possibility of a sequential partial mutation; the true frequency of malformed batches, the reachability from the public API and the contribution to the bad quality of RP01 were NOT established. Its DPO StepVector is separately published transactionally and does not inherit this risk by default.

## The minimal executive program

| Step | Direct observation | Gate |
| --- | --- | --- |
| 1 | 2 valid same-language/case-different corrections; A/B order swap | The collision is reproduced by a real `SemanticTokenizerUnit` or `NOT_REPRODUCED` |
| 2 | `TranslationMachine` with valid A then malformed B | Exception + post-failure unit state diff vs no diff |
| 3 | Shadow guarded versions only, same fixtures and initial state | Different exact-case retention; no partial mutation; same successful-batch behavior |
| 4 | CODEX/Astra independent blind law review on source-disjoint examples | Separately `MECHANISM_REPRODUCED` and `HELDOUT_GAIN_OBSERVED / NO_GAIN_OBSERVED` |
| 5 | Discover real callers/adoption, replay on ordinary consumer | `PRODUCT_CAUSE_SUPPORTED` only if actual call chain and matched user-output delta |

**Time/resources:** targeted native tests (2–3 records), without 500-pair DPO, without Windows CI, without a mass rewriting of the Unit. Save the SHA of the source code, the exact serialized inputs, expected/actual outputs, fields changed, evaluation panel, counts of retained valid lessons, CPU/RAM and before/after evidence. There is no count-based threshold “how many tests are enough” in place of subject quality.

## The formal task of CODEX: human selector and independent judge

**The human role and both functions of selection/evaluation are performed by CODEX on Astra 6 UltraCode.** An external permitted **open Chinese model** produces both sides (`chosen` and `rejected`) **of new real DPO pairs** when they are really required; CODEX/Astra checks the correctness of the pair and separately judges the real Student outputs. Here a local test with synthetic control corrections, explicitly marked `SYNTHETIC_MECHANISM_ONLY`, is enough: do not declare synthetic pairs an output of the Chinese model, do not rename historical data.

Before the execution reread `docs/skills/human-readable-architecture-audit-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `learning-path-audit-SKILL.md`. The reviewer must get the source SHA and raw outputs, look at the logic of the substitution of the two rows itself, distinguish no-op/history, and reject any claim about an RP01 gain without an actual check of its Student route. **The next action: native MICRO-N23** by the linked planning document, after it an independent review, and only then a targeted edit of the code.

Result: **two new checkable source-level seams**, quality impact `NOT_MEASURED`, direct RP01 causal link `NOT_PROVED`, publication of this note `DRAFT`.
