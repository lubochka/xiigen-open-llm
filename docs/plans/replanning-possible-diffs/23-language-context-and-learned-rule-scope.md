# 23. Which features are lost between the language input, the word memory and the arbiter

## Addition: the addresses after the training and the kept RuleTags

A fresh comparison of helper26 language-key/RuleTag on core `d5c2409b24292d361593b8262b0c54997b15f539` confirms the mismatch of the addresses. [The base tokenizer](../../../27.TranslationDomain/TranslationSemanticTokenizer.cs:118) adds RuleTags into the full, prefix and structural signatures (124–150). [SemanticTokenizerUnit](../../../27.TranslationDomain/TranslationTrainedUnits.cs:94) after an exact correction or a change of Pattern rebuilds PrefixSignature/StructureSignature by the methods 150–160, which do not add RuleTags. [Executor training](../../../27.TranslationDomain/TranslationTrainedUnits.cs:417) writes prefix/structure from the new base tokenizer; inference uses the obtained Unit sequence (333–345). This is a real train/infer seam of addresses.

**A specification of the fresh reading:** `seq with { ... }` does not delete the RuleTags property itself; only the named signatures and Pattern change. The full Signature may keep the tags in chosen or in an unchanged suffix of the original signature. Even [the wordmap consumer](../../../27.TranslationDomain/TranslationTrainedUnits.cs:273) continues to see `tokens.RuleTags.Count`. Therefore "after the training the grammatical features disappear fully" is an excessive conclusion. The loss in two retrieval keys is confirmed, the loss of all features is not.

Exact corrections are indexed only by Normalize(rawText) with OrdinalIgnoreCase (85–86,94,140); SourceLang does not enter the key. One semanticTokenizer is passed to all six [directions](../../../27.TranslationDomain/TranslationMachine.cs:730). The executor dictionaries are separate at the same time. [Checkpoint export](../../../27.TranslationDomain/TranslationTrainedUnits.cs:196) keeps the raw key, Pattern and Signature, without the language. An already lost language cannot be reliably restored by a simple new field at loading.

The causal limitation remains: exact-source/phrase/word maps may answer before kNN (264–277); an ordinary self-label pair may not change the Pattern of an unseen text. A direct difference of the addresses is not equal to an observed worsening of the translation. A future distinguishing experiment must record the caller, the active branch and at the same time compare all three signatures, RuleTags as a separate field, the found memory and the final answer. The execution was not performed; this is an addition to the design of the experiment, not a new runner.

16.10.2026. READ_ONLY_RESEARCH. The code of core `259c61769c3c66c9353f70d3dd569da19682067b` is checked. The sources of the new hypotheses are helper23 language/POS, E26 and the verifier; planning `f5188973c9fa`. Neither the helper pilots nor tokenizer/Unit were executed here. The historical positive E25/E26 and another production29 classifier are analysed separately in [17](17-positive-pos-knn-versus-production-rules.md).

## 1. One and the same language can get different features

[TranslationRoutingFlow.cs](../../../27.TranslationDomain/TranslationRoutingFlow.cs):133–153 normalizes the language code for the choice of the direction. But 65–78 passes the original request to the adapter. [TranslationDirectionAdapters.cs](../../../27.TranslationDomain/TranslationDirectionAdapters.cs):124 passes the original SourceLanguage to the tokenizer.

[TranslationSemanticTokenizer.cs](../../../27.TranslationDomain/TranslationSemanticTokenizer.cs):272,306 checks the exact `lang == "ru"`. Therefore `ru`, `RU` and `ru ` choose one Flow direction, but not necessarily the same POS/concepts. The builder, [536–545](../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs), sets for the training RU_EN the lowercase `ru`. A difference of the train/query representation is possible without a change of the learned weights or of the memory.

**A correction of the helper conclusion:** BuildRuleTags in tokenizer153–157 uses OrdinalIgnoreCase. The statement that this check itself rejects `RU` is wrong; it does not remove the space. But the tags also depend on the already obtained tokens, where ClassifyPos/ResolveConcept is case-sensitive. These three checks must not be merged into one. An exact-source lookup or a saved tokenizer correction may hide the effect on a familiar request — this is not a proof that the other signatures are identical.

For EN/HE/ES an ordinary word not recognized as a code identifier/special term becomes NOUN in this tokenizer, and the concept — UNKNOWN (260–323). ClassifyPattern in 352–361 returns SVO even without a verb. POS bigrams exist in 143–150, but if the original tags are excessively general, their mere presence does not make the representation distinguishing. This is an insufficient language specialization of this path, and not a statement about all tokenizers of XIIGEN.

## 2. The historical E26 chose by neighbours, the present word memory chooses by another key

The historical ContextualDictionary uses ContextBefore/After and a priority. The current [ExecutorUnit](../../../27.TranslationDomain/TranslationTrainedUnits.cs):744–753 keeps `(normalized word, concept) → target` and a fallback `normalized surface → target`; 860–899 applies these keys. POS on the left/right do not take part there. A write of the same key by assignment replaces the former word. The filter ShouldAcceptStandaloneWordMapping exists; it does not restore the missing context of the key.

In the present tokenizer15–29 there is a static E26Mappings, but this is `(stem, previous known concept) → concept`, and not the same old POS-neighbor search. For example, two records for «поток» ("stream") both give THREAD_REF; the future POS does not take part in the lookup. The variable prevConcept in 98–114 is updated only at a known concept and is not reset at a full stop. Consequently, this is **the last known concept**, and not necessarily the nearest word or the same clause. An explicit establishment of a link with a concrete object is not seen here. A reset at every full stop is not declared a universal correction: it may delete a useful cross-sentence link; a domain contrast is needed.

The current TranslationPos enum ([contracts](../../../27.TranslationDomain/TranslationUnitContracts.cs):42–55) differs from the historical numeric tags of E26. Transferring the number of an old tag into the new enum automatically would be wrong. An actual such cast is not found; this is a limitation of a future transfer, not an existing proven cast error.

The real consumer does not choose this word map first: Executor264–293 first exact-source, then phrase composition, then word composition, then separate kNN paths. Therefore the absence of POS in the word key does not prove a wrong final answer for any ambiguous word. An early exact/phrase success is able to hide the problem. The text of the comment "KNN lookup → exact" in 263 does not correspond to the read queue; the body of the method must be assessed.

## 3. An accumulation of requirements can reject an earlier right answer

QualityVerifier in [TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs):1045–1088 keeps rules of several kinds. They are **not identical**:

- For Signature it enumerates all required terms and requires each: AND.
- For SourceMarker it accepts any of the saved admissible words: OR.
- For `(src,ctx)` it actually checks only the presence of the src-concept; ctx is printed into the issue, but is not checked as a condition of application.

In 1095–1144 FAIL examples may add requirements to the common Signature. At an identical Signature of different legal cases the old and the new target are able to become simultaneous obligations. In another branch a generic required term is written into the signature only at SignatureHasSpecificConcept and if this is not a quality-marker issue. These limits must be kept: not every FAIL lesson contaminates the common signature list.

In [TranslationMachine.cs](../../../27.TranslationDomain/TranslationMachine.cs):717–737 one verifier is created, and the executors are separate by directions. In the shown Verify keys and parameters there is no target language. Therefore the common signature/concept rules may require a word of another target language if such lessons came into the common verifier. This is a conditional architectural link; the frequency of conflicts of the saved memory is not counted.

The path to the answer is traced: adapter124–139 calls the verifier and at an ordinary FAIL gives the fallback. A phrase-map with confidence≥.85 has an exception able to hide a refusal of the verifier. Therefore in a future experiment the final path and the verification result itself are needed; one right phrase does not refute a conflict of the internal rules.

## Small future distinguishing checks — not a launch

**Language code.** One saved model and one Russian input, `ru/RU/ru `; compare POS/concepts/signatures, the chosen tier and the subject answer. Separately a familiar exact input and a new combination of the same known words. A positive result only on the exact path does not check the kNN generalization.

**The context of a word.** Two admissible meanings of one word, a contrast only in the neighbouring POS/referent; two memory records and new phrases. Compare the current key with a separate key variant including the needed context. Do not change the training answers, the order of the rules and the tokenizer at the same time. Observe the actually used map. A separate panel with a cross-sentence referent is needed before an automatic reset of the context.

**The arbiter after a new lesson.** Keep the right old answer; add one legal lesson, different by meaning, with the same computed Signature. On the same answers check before/after the list of issues, Pass and the final tier. Then separately the language directions. If the signature differs or the rule gets only into marker-OR, the signature-AND hypothesis did not activate for this example. If the internal refusal does not change the consumer answer because of the phrase exception, a loss of user quality must not be declared.

For all three: an own check of the sources establishes the conditions, and not the size of the damage. Neither quality measurements nor training/inference were started. The differences belong to the structured translation consumer; a link with the RP01 neural free generation is not established.
