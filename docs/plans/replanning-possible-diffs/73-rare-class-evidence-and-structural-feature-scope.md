# 73. Rare classes and SiblingCount: two different limitations, without cancelling the successful E40V2

16 October 2026. READ_ONLY_RESEARCH. Core793d7b7. Only reading of the helper, the sources, local Git refs and 15 saved JSON of E40/E44; no new computations of models and experiments were executed. The two [N35 helper](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/35-NEW-RARE-CLASS-VALIDATION-BLINDNESS-IN-STRATIFIED-SPLIT-2026-10-16.md>) / [SiblingCount](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/35-NEW-E09-SIBLING-FEATURE-INVISIBLE-IN-STRUCTURAL-KNN-2026-10-16.md>) are read fully.

**Both original conditions exist, but the archived successful training of E40V2 cannot be explained by the absence of a check of a rare class: all three classes are present in its receipts.** For E09 an unused field is found, however the usefulness of this field still requires meaningful C# examples and an enabled consumer.

## 1. The split cannot give an independent control of a single example

[StratifiedSplit:23–35](C:/Projects/llm_mvp_core/35.ExperimentsV2/Infrastructure/StratifiedSplit.cs:23) groups by label and leaves a minimum of 1 in train. At ratio0.8 a singleton remains only in train; two examples give 1/1. This is a source property. One cannot "fix" it by copying the single example into validation: then there will be no independence. It is required to explicitly limit the conclusion for an unchecked class or to prepare a separate example for a future experiment.

But a class in this splitter is what the caller sets. [E40V2:33–40](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs:33) groups by LOW/MEDIUM/HIGH; [E44V2:40–41](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:40) by the ID of the predicate. This is not automatically "an independent domain law". A stratification by label by itself does not ensure a separation of the original files, families or semantic rules.

E40V2 really admits only the common check val.Count≥3; the notes output N/A for a missing category ([69–98](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs:69)). At the same time the scaling signal contains the share of LOW, and ShouldScaleUp depends on the common val.Count. The statement of the comment "all classes in both splits" is broader than the common contract of the function.

## 2. The historical positive E40V2 against the hypothesis of a skipped LOW

The fields of 15 available separate E40/E44 JSON in `35.ExperimentsV2/results` are analysed fully. At the first reading JSON.parse failed on a UTF-8 BOM; after removing only the leading BOM in the read string all 15 were parsed, and the files were not rewritten. Repeating results of different dates are not declared independent confirmations.

| Saved experiment | Baseline → enhanced | What was in validation |
|---|---|---|
| [E40V2, 1 May, tier1](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E40V2-TRUST-SCORER/results/run-2026-05-01-001.json) | 0.6364 → 0.8182; PASS | LOW2/2, MEDIUM3/4, HIGH4/5. Total 11. |
| [E40V2, 1 May, tier2](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E40V2-TRUST-SCORER/results/run-2026-05-01-002.json) | 0.6667 → 1; PASS | LOW4/4, MEDIUM8/8, HIGH9/9. Total 21. |
| [The former E40, 1 May, tier2](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E40-TRUST-SCORER/results/run-2026-05-01-002.json) | 0 → 0; FAIL | LOW0/20, MEDIUM/HIGH=N/A. |

On 30 April the same per-level results are recorded for V2; the late archive of 7 May contains the former E40 with 0/20, and not a new refutation of V2. [Dispatcher](C:/Projects/llm_mvp_core/35.ExperimentsV2/ExperimentsV2Dispatcher.cs:174) and [the separate V2 entry:213](C:/Projects/llm_mvp_core/35.ExperimentsV2/ExperimentsV2Dispatcher.cs:213) keep both variants. The version suffix is essential.

The success of V2 confirms the usefulness of kNN over the training feature→trust examples **on the saved panel**. [GenerateExamples:118–141](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs:118) chooses with replacement from 14 fixed templates; these are not 100 independent real sources. The old [E40:31–36](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E40TrustScorer.cs:31) uses a common shuffle, the new one a stratified one. The comparison of 0% of the old one and 100% of the new one is not a matched A/B on an identical heldout. But this limitation **does not cancel** the separate gain of V2 over its baseline on one and the same panel. The exact train IDs and the loaded binary SHA are not restored here.

## 3. E44: the substitution of the domain metric is real, but does not explain the read failure

[E44V2:52–54](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:52) and [70–85](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:70) at secVal.Count≤1 substitute the general accuracy instead of the security one. Then the scaling signal, named the security gain, also actually becomes the general gain. ShouldScaleUp=true at secVal<3 signals the smallness, but does not cancel the numeric substitution. The name weighted_f1 does not make this an F1: here is a weighted sum of two accuracies, which is already analysed in the former materials.

In [the read V2 receipt](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E44V2-DATASET-WEIGHTER/results/run-2026-05-01-001.json) general=0%, security23.8%→0.6%, secPreds875, should_scale_up=false. These values **do not correspond** to the substitution branch security=general of the considered code. Therefore the new hypothesis cannot be declared the cause of the saved −97.67%. The former mixing of training targets/order/number of updates remains a separate question [57](57-e44-e45-target-confound-and-future-controls.md).

The "security" domain itself is defined here by [IsSecurityFile:94–98](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:94) through ActionLabelGenerator.ADD_NULL_CHECK. This is a narrower heuristic category, not all laws of security. When carrying the result over to SQL or EN→RU a new meaning contract is needed.

## 4. SiblingCount is kept, but is not used in the distance of E09

[StructuralVector:13–35](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:13) contains SiblingCount and FileId, but DistanceTo does not read them. [Extractor:54–59](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:54) counts **all child SyntaxNodes of the parent, including the considered node**, with saturation at 255; this is not the number of all neighbouring punctuation tokens and not a dependency link of the language. The name of the field must not replace the real semantics of the extraction.

[Predict:145–161](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:145) chooses by this distance, then by the votes and a numeric tie-break. If two vectors differ only by SiblingCount, the distance is equal; at k1/equality the order of the material may decide the choice. For real C# contexts one must first find such a difference at really identical other features and different correct targets. The helper criterion "not found in a small panel — FEATURE_NOT_DISCRIMINATIVE" should be limited to **this panel**, and not declare the field useless at all.

Ignoring FileId may be a useful invariance for a transfer between files. Adding its penalty together with SiblingCount would mean changing two different properties. Both fields in the old refs `DesignToCode`/`language_translate` belong to one blob `f5132ce4800082797ca7d0197373cbdbd82fdcae`; the old splitter there is also one blob `259663c8c9575aa604a4b51e281e6e96ac73c8f8`. These inherited limitations are not declared a new regression of RP01.

The real source consumer of StructuralKnnPredictor is SemanticCompilerFacade; [38](38-e09-transfer-labels-and-opt-in-consumer.md) already traced the training, the opt-in UseStructuralKnn=false by default and the absence of a found ordinary reader of PredictedNextTokens. A new exact-name search confirms the facade/E09 callers; it does not add a proof of enabling the function in RP01. Trace 38 is not passed off as a new audit. For EN→RU the Roslyn SiblingCount does not replace the own features of role/negation.

## Future checks, without execution

For rare classes first show the per-label and per-source-family support of the already saved panel. New independent rare-law cases will give a new assessment of the same model; a difference of scores on different sets cannot be called a change of the model. Only a subsequent addition of a lesson at a fixed exam will check the training. For E44 the case secVal≤1 must output UNMEASURED in the research report instead of a borrowed general score; this is a fix of the interpretation, not an improvement of the learner.

For SiblingCount separately compare the current metric and a weak sibling term set in advance on the same C# train/query/targets, holding k, the tie-break, FileId and the order. Check the transfer to new source families and the preservation of ordinary cases. First a source-proven discriminating panel and a really enabled consumer are needed. Neither these fixtures nor runtime checks were created here.
