# Where a translation lesson gets lost before training or at the assembly of the answer

16 October 2026. A continuation of READ_ONLY_RESEARCH on the new materials of planning `a3bf8209f132`. The current core `0eccbdc3c4efb90adf1d699806cbfa9f5610998d` was read. No helper proxies, native checks, training or inference were run here.

## The main difference

The translation Units train dictionaries, exact answers, phrases and a semantic memory. One must not demand that their successes be reproduced by a separate randomly initialized Student by a mere change of the DPO volume. But even inside the real Unit memory there are places where a useful exception is dropped or a part of the meaning does not get into the answer. Below are the exact operations and conditions, without declaring them the cause of the concrete 0/3 and 0/4 of RP01.

Input helper materials: [structured gaps](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-INDEPENDENT-STRUCTURED-LEARNING-GAPS-2026-10-16.md>), [clause/whitespace/scaffold](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-INDEPENDENT-CLAUSE-DROPOUT-WHITESPACE-AND-LEGACY-SCAFFOLD-2026-10-16.md>), [admission/direction](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-NEW-GAPS-SYMBOL-BLIND-LESSON-ADMISSION-AND-DIRECTION-MISROUTING-2026-10-16.md>). The primary sections below were read directly.

## P-01. The novelty filter does not distinguish a new subject rule from a similar phrase

[TranslationStructuredBatchBuilder.cs](../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs):191–250 builds a set of alphanumeric words and drops a new A-side at Jaccard ≥ 0.70 with any past A-side. Chosen, rejected and the law of the task do not take part in the decision. Operators are removed; the order and the multiplicity of words are lost. Two instructions with the same words but with a swapped subject/object can have an identical set. The same refers to `==` versus `!=` with the rest of the text identical.

This is not only an uncalled function. [TranslationBatch029Runner.cs](../../../27.TranslationDomain/TranslationBatch029Runner.cs):92–159 loads the historical corpus, applies the filter to the new rows, and passes the remaining ones into the structural batch. The old corpus is built in `ExactPair` at the same time; the supplemental repair bypasses this concrete novelty filter, but takes part in the later overlap checks. Consequently, one must not say that **any** correcting lesson is inevitably dropped.

By `git blame` the call of the filter appeared in `a5e74154c2b` on 29 May. The comment explains it as protection against memorization and an inflated evaluation. The goal is reasonable; what is unproven is the conclusion of the comment that a similar source row never carries a new signal. For the training of exceptions it can be the most important example.

**A future small experiment.** First check on pairs chosen in advance that contradict each other by law the fact of admission by the real builder. Then a separate contrast: the former filter versus admission of only confirmed differences of operator/polarity/referent. Keep one and the same source corpus, Unit, order and independent paraphrases. Count separately the skipped useful lessons, the accepted duplicates and the correct answers. One must not simply switch off the protection against the exam getting into training. A call of this filter from RP01 Main500 was not found and is not assumed.

## P-02. Known phrases can push out an unknown but decisive part of the meaning

[TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs):798–857 assembles the answer from the phrase map and the known word mappings. An unknown token is not added to `parts`. If at least two phrase spans are found and half of the source is covered by them, a result is admitted even without the usual 85% coverage. In `Execute` the phrase branch precedes kNN and has confidence 0.86; the known exception in the direction adapter can accept it even with a negative verifier, see [13](13-domain-context-and-dpo-subunits.md).

A conditional example from the helper: “the service never opens the port” with a memory of only two positive phrases can lose `never`. This is a conclusion about an admissible branch with the given content of the memory, **not a saved result of the actual Executor**. If there is a suitable exact memory or mapping for the negation, the behavior is different. The order of the branches and the content of the map must enter the proof.

The word-map path `366–400` also does not copy unknown words: the comment prevents mixing languages. With two known words and coverage ≥0.50 it can return an answer. Copying all unknown words is not automatically a good correction; the preservation of the subject meaning or a refusal of an unreliable composition is needed.

History: the ordinary phrase coverage comes from `556fc533f13` of 29 May; the exception with two phrases/50% and the check of the compatibility of the direction from `a0805371d0d` of 30 May. These are inherited rules. They need to be compared with the historical positive effect, and not any deterministic composition considered undesirable.

**An additional conditional lead of the parent.** `sourceTokens:804–807` removes empty values after `NormalizeMapKey`, but in the word fallback `837` `tokens.Tokens[i]` from the original list is used. If a separate punctuation mark turned into an empty string, these indices can stop denoting one word. The phrase match uses the filtered list, the word fallback the original one. The frequency of such inputs and their final answer are not established yet; this is a separate small question about the preservation of the correspondence of tokens, and not an already observed regression.

**A future small experiment.** The same learned phrases, requests with an unknown negation/modality and a neutral insertion. Save the trace of the coverage and the final answer. Change only the policy of handling the uncovered meaning; separately check the index correspondence with standalone punctuation. Metrics: loss/preservation of the law, false refusal, accepted erroneous answer. Do not increase k and do not retrain LoRA in the same contrast.

## P-03. Whitespace changes the semantic addressing, although the exact memory hides the difference

[TranslationSemanticTokenizer.cs](../../../27.TranslationDomain/TranslationSemanticTokenizer.cs):98–115 splits the text only by the ordinary space. `NormalizeMapKey` in the Unit splits by all whitespace. Therefore a tab, a line break or NBSP can keep the address of the exact answer, but change POS/concepts/signature. These are different contracts of normalization in one path.

A future check must include a new source not covered by the exact memory, and one and the same meaning with different whitespace. Record both addressings, the chosen branch and the final correctness. For code, indents/line breaks must not be normalized automatically if they are significant for the subject; the translation of ordinary prose is a separate domain.

## P-04. The builder can assign a negative role to a correct text

[TranslationStructuredBatchBuilder.cs](../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs):269–326 first tries to extract a literal rejected. If the row starts with the annotation `[...`, the literal is absent. For non-omission errors, including agreement/case/tense/gender, the fallback returns `chosen`. Even omission returns `chosen` if nothing remained after the removal of the required term.

This does not mean that the current C#500/ENRU500 have identical sides: they go another route. This is a condition of the typed-Unit builder. A change of rejected will help only a recipient that really uses this difference; the current Executor trains chosen maps. For the verifier an identical good candidate assigned `Pass=false` has another meaning and requires a separate check of the parsing of the issue.

**A future check.** Pass three inputs, literal wrong translation, annotated agreement error, omission, through the real builder. Reconcile the source law, the texts of both sides and the address of the recipient. Only after the consumer of the negative signal is established does a training contrast make sense. An improvement must not be declared from a cosmetic change of an unused field.

## P-05. The Frequency/quote builder fixes RU→EN independently of the input language

[TranslationFrequencyQuoteMap.cs](../../../27.TranslationDomain/TranslationFrequencyQuoteMap.cs):33–96 passes `entry.SourceLang` to the tokenizer and the input, but the executor lesson always gets `TranslationUnitIds.ExecutorRuEn:67`. `FrequencyQuoteEntry` has SourceLang, but no TargetLang. Therefore an extension to other directions requires an explicit definition of the addressee, and not guessing by the source alphabet.

`git grep` over the current tracked `*.cs` found the name of the real class `FrequencyQuoteMapBatchBuilder` only in the definition and one test `TranslationDomainTests:1491–1493`. A live EN→RU caller was not found in this sample; dynamic/external calls are not excluded by this. This is a conditional inconsistency of the interface, not a proven failure of RP01 ENRU500.

The future first step: determine the supported directions and the actual caller. If the contract is RU→EN-only, an explicit refusal of an unsupported input is needed. If multilingual, a separate correct Unit for each pair of languages. Do not perform training before this choice.

## P-06. The old flat method returns +0.01 without training the Units

[TranslationMachine.cs](../../../27.TranslationDomain/TranslationMachine.cs):51–86 really computes `AccuracyAfter = min(before + .01, 1)`, records the history and raises the version. In the body there is no Unit training, kNN insertion or optimizer. The comment directly calls the path a legacy scaffold. This must not be read as a measurement of an ability.

The search `TrainBatchAsync(` over tracked C# found direct calls for TranslationMachine in `Tests/TranslationDomainTests`; in the examined product paths `27.TranslationDomain`, `21.AgentInfrastructure`, `50.ProductHost` only the definition. Other implementations of the interface have their own bodies and must not get this accusation by the name of the method. `TrainStructuredBatchAsync` is a separate real path, see [11](11-new-helper-source-reconciliation.md).

Therefore the nearest research action is to trace the origin of the concrete historical `AccuracyAfter`, and not to correct an unused method for the sake of a new test. A binding of the report to the actual caller is needed; without it the scaffold must not be attributed to an old successful experiment or the current failure.

## What else to reconcile

The self-label tokenizer, the mismatch of the address of a correction and the application of `(src,ctx)` by one `src` are already included in [13](13-domain-context-and-dpo-subunits.md) and are not counted again as new independent causes. The new points above extend the map of possible losses to before admission and after memory. For each a future causal check on its domain and the real consumer remains; in the current phase the search for primary results and historical changes continues.
