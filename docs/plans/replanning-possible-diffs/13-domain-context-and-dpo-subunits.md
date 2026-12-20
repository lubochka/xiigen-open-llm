# The subject context and the transformation of DPO into translation sub-units

16.10.2026. A continuing research, `READ_ONLY_RESEARCH`. The sources are the current C# files read in the working core. The substantive operations below correspond to the snapshot `83590a462b2f8aedc9d3ab4cb775193eb9c25ce5`; the later local commit `0eccbdc3c4` added artifacts/documents, and not changes of these product classes. There are no new runs.

## The main point for the choice of the architecture by domain

The translation Units really can acquire knowledge: they record the chosen translations, vocabulary correspondences and rules, and the working adapter reads these structures. But the properties of such training depend substantially on the address of the record and the application of the rule. If the address loses the topic or the operator, two correct lessons can overwrite each other. If a rule lost its condition of applicability, the learned constraint can start rejecting correct answers in another context.

This differs from the current RP01, which changes LoRA and evaluates free generation. The presence of a problem in the structured Units does not make it the cause of 0/4 in a separate neural route. Here one of the requested axes is researched: what happens at the transfer of a lesson into sub-units and at the combination of a trainable memory with fixed rules.

## 1. The input contains the topic, but the address of the trainable memory does not contain it

The sources that were read:

- [TranslationTrainedUnits.cs](../../../27.TranslationDomain/TranslationTrainedUnits.cs):31: `ExecutorInput` contains SourceText, SourceLang, TopicDomain.
- [TranslationStructuredBatchBuilder.cs](../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs):117–126: the structured builder passes the topic `general` into ExecutorInput.
- [TranslationDirectionAdapters.cs](../../../27.TranslationDomain/TranslationDirectionAdapters.cs):124–126: the ordinary adapter passes the real `request.TopicDomain` into `ExecutorUnit.Execute`.
- `TranslationTrainedUnits.cs:264–330`: Execute accepts `topicDomain`, but does not use it when choosing exact, phrase, word, KNN and fallback. The comment to the method promises another order than the body: **in the body exact-source comes first**, then phrase and word, then KNN.
- `TranslationTrainedUnits.cs:403–422`: the lesson records `_exactSourceMap[NormalizeMapKey(input.SourceText)] = chosen.Text`; the topic does not take part in the key.

The consequence from the code: one and the same normalized source in different subject contexts gets one cell of the exact memory. A late record replaces the previous one. For a word that is legitimately translated differently in two topics, the system will not be able to keep both exact answers in this cell. This is not a measurement of the frequency of such conflicts on the existing corpus.

The reverse boundary: separate Executors are created for the directions of translation. Their exact dictionaries should not be mixed with the common KNN store; the latter difference is described in [11](11-new-helper-source-reconciliation.md). And the topic does not always have to separate the memory: many translations are admissible in several topics. A future scoped key must keep the possibility of such a transfer, and not introduce an unconditional isolation of all training.

Saving does not correct an already lost identity. `TranslationTrainedUnits.cs:486–535` exports/imports four maps with the existing keys. The checkpoint contains the direction of the Executor, but does not restore the topic that the key of the record dropped earlier. This is a loss of distinction **before restore**, and not a proven failure of reading the file.

The source of the pointer: [helper on topic loss](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-KNN-CORRECTION-VISIBILITY-AND-TOPIC-LOSS-2026-10-16.md>); the listed methods were read directly.

## 2. The normalization of the address of the memory is not admissible for all domains

`TranslationTrainedUnits.cs:1008–1022` in the ordinary, non-mojibake branch `NormalizeMapKey` keeps letters, digits, `_`, `$` and spaces. Therefore the operators in strings like `x != y` and `x == y` do not enter the key. This follows from the filter of characters; a native call of the function was not performed here.

For a natural language the removal of a part of the punctuation is sometimes useful. For an explanation of program code or SQL an operator can determine the whole meaning of the task. So the rule of normalization must be evaluated within the domain and the consumer. The whole tokenizer must not be automatically declared faulty: this is about **the address of the exact memory of a concrete translation Executor**, not about the segmented byte-BPE Student.

A clarification of the helper example: the equality of the keys for several operators does not prove that the ordinary translation Flow passes exactly such strings without other changes. A future experiment has to show SourceText → tokens → normalized key → the chosen answer, and then the result of the verifier. Otherwise only the auxiliary function will be checked, and not the loss of an ability for the user.

## 3. One pair creates three records, but these are three different training mechanisms

[TranslationStructuredBatchBuilder.BuildGeneralBatch](../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs):65–174 was read:

| Recipient | Where the chosen result comes from | What the current trainer keeps |
| --- | --- | --- |
| SemanticTokenizerUnit | Pattern/signature computes the existing `TranslationSemanticTokenizer.Tokenize(pair.ASide, sourceLanguage)`; rejected is set as UNKNOWN | Pattern/signature corrections by the chosen JSON |
| ExecutorUnit | The text is taken from `pair.Chosen`; word/phrase mappings are additionally built from the text and annotations | Exact/phrase/word maps and KNN pairs of the chosen answer |
| QualityVerifierUnit | The builder creates a refusal for the rejected candidate with the required term and a link to the chosen answer | The required terms and concept/context rules extracted from the chosen JSON issues |

For the tokenizer this is a concrete risk of self-confirmation: this builder uses its own parse as the target. If the error is in this parse, such a lesson by itself does not bring an independent corrected markup. At the same time `SemanticTokenizerUnit.TrainOnExample:123–140` is able to accept another external chosen result: the limitation refers to **this producer**, and not to an impossibility of correcting the Unit in general.

`BuildWordMappings:328–370` uses both explicit correspondences and `InferTargetWord`, the source marker and the correspondence of the first source token to the first target word. These are fixed ways of extracting knowledge from a pair; their correctness depends on the direction and the structure of the sentence. `BuildPhraseMappings:403–415` extracts correspondences from the annotation in rejected. The obtained vocabulary rows must not all be considered an independent markup of the teacher or a guaranteed alignment of words.

The read `TrainOnExample` of the tokenizer (`123–140`), executor (`403–456`) and verifier (`1095–1145`) use the chosen JSON. This is a real training of a discrete memory, but it does not equal the computation of a DPO loss over both sides. Rejected influences the producer: the type of error, the annotations and the building of the candidate; the presence of the field `RejectedOutputJson` in the record does not prove a contrastive update in the recipient. The builder adds a diagnostic `[WRONG: ...]` into the serialized rejected record (`164–174`); such JSON must not be transferred into the neural trainer as the text of an answer without a separate contract.

The conclusion for the comparison of successes: 500 source pairs, 1500 records for Units, the number of corrected vocabulary elements and 50 steps of LoRA are different quantities and different kinds of changed state. They must not be combined into one indicator of “training rows”. A historical successful memory answer can be real and at the same time say nothing about the learning of the generative weights.

## 4. The context is kept in the rule of the verifier, but is not checked when it is applied

An additional observation from the direct reading of [QualityVerifierUnit](../../../27.TranslationDomain/TranslationTrainedUnits.cs):

- `1042–1045`: the map is declared as `(source_concept, context_concept) → required word`.
- `1095–1118`: TrainOnExample parses the issue; with a known context it records `_conceptRules[(src, ctx)] = req`.
- `1071–1080`: Verify iterates over `(src, ctx)`, checks the presence of `src` in the source tokens and the absence of the required word in the candidate. **There is no check of the presence/link of `ctx` in this loop**; `ctx` is used in the text of the error message.

Thus the narrower condition that the memory keeps turns into a broader one when applied. If different admissible terms correspond to one source concept in two contexts, the verifier can require both at once. This is a logical consequence of this branch, not a measured share of false refusals. It is not established how many saved real lessons got exactly into `_conceptRules` instead of other maps of requirements.

This is especially essential for domain laws: not only the presence of a word/concept somewhere in the sentence matters, but also the applicability of the rule to the linked object. Even adding a check “ctx is present somewhere” would be only a partial correction if the needed contract requires a dependency or coreference. A future check must distinguish the absence of the context, its presence at another object and the correct link, keeping the same learned rules.

One more concrete boundary of the evaluation: `QualityVerifierUnit.MeasureAccuracy:1150–1167` tokenizes the source again with the hard-coded language `ru`. This is a method separate from the common RU→EN evaluator analyzed in 11. For another source language side the actual caller and the saved evaluation batch must be checked; the numerical result of this method must not be transferred to all directions of translation.

## 5. A negative decision of the verifier does not always forbid the output

In [TranslationDirectionAdapters.cs](../../../27.TranslationDomain/TranslationDirectionAdapters.cs):124–139 the adapter really calls the verifier. However, the condition of acceptance admits `verification.Pass || (phraseMapCandidate && candidate.Confidence >= 0.85)`. The current Executor outputs a phrase candidate with a fixed `0.86` (`TranslationTrainedUnits.cs:270–271`). Consequently, this branch can accept a phrase output even with a negative decision of the verifier.

This is not a proof that a concrete answer was dangerous or wrong. A possible explanation is a bypass of a too coarse verifier for a known trained phrase. But such an exception must not be described as an unconditional final authority of the arbiter, and `0.86` is not a measured probability of correctness here. To find out the architectural intention, the history of the change and the source of the requirement are needed; for the effect, separately correct and erroneous phrase candidates. A bad verifier must not be cured by a global bypass, and a useful fallback must not be removed without distinguishing these cases.

## 6. A positive old translation result was found, and the exact composition of its check

The history links the considered functions with the former training, and not only with the new helper hypotheses:

- `23c68ae118940ba9920e5fa653489afbb226e441` of 29 May creates trainable translation Units. The checked `git blame` attributes the loop of the application of `(src, ctx)` without a check of ctx to this original commit.
- `da3bada6e8b60d3aaee8f3b75eaecd16c895fd7d` adds the considered normalization of the key in the work on the product-marker gate. The historical guide explains the use: a vocabulary example with punctuation must fit a word inside a sentence. This is a reasonable motivation for a language, but not a proof of the fitness of the same key for the operators of a program.
- `27aee6b44ffbd32cc2f2b53549f12e7e933247ff` extends the translation product gate to several directions. Its patch directly changes the mandatory `verification.Pass` to the current exception for phrase confidence. That is, the exception appeared at the transfer of trained phrases into the working output; this is not a new change of RP01.

In the [historical training guide](../TRANSLATION-DOMAIN-TRAINING-GUIDE-v1.md) at `27aee6b44ff`, lines 534–567, a report is kept: 16 train rows, 48 Unit examples, 16 check requests, exact/product accuracy 1.0, Bootstrap rate 0, elapsed 422 ms. The same values are in [STATE-PARALLEL-DOMAIN-TRAINING.json](../STATE-PARALLEL-DOMAIN-TRAINING.json), `direction_1_translation.translation_phase14_multidirection_product_gate.live_result`. These are historical records that were read; the original process was not reproduced here, a separate raw stdout with a proven executable SHA has not been found so far. The text of the guide itself indicates the training of phrase mappings from JSONL.

### A check of the composition of the files, without a run of the model

Both JSONL were read and parsed from the same commit:

| Source | Number of rows | SHA256 of the read UTF-8 text from git |
| --- | ---: | --- |
| [product-prompt-b001-all-directions-train-ready.jsonl](../../../27.TranslationDomain/TrainingData/product-prompt-b001-all-directions-train-ready.jsonl) | 16 | `c6744c4ac473c9dd12c6a647143e78c33d789c387e0da8ac80b669c884447379` |
| [tr-ho-product-heldout-v2.jsonl](../../../27.TranslationDomain/TrainingData/tr-ho-product-heldout-v2.jsonl) | 16 | `e5b25149d04ceab244f1a8c767300aa6b93125be00f0ec49a0fe63e83cf10552` |

An exact comparison of the rows `(direction, a_side, chosen)` with `(direction, input_text, expected_translation)` showed **16 of 16 matches**. `TR-HO-01…16` correspond to `product-b001-001…016` in order. The composition of the directions: RU_EN 8, EN_RU 3, HE_EN 4, EN_HE 1. No normalization or assumption of semantic similarity was applied for this comparison.

The historical [TranslationProductHeldOutRunner](../../../27.TranslationDomain/TranslationProductHeldOutRunner.cs) at the same commit was read: lines 268–287 take usable training rows and call `TrainStructuredBatchAsync`; 295–324 send the cases into the real orchestrator with explicit languages and compare the answer. Between the loading of training and the creation of the batch there is no removal of matching check inputs in this path. Consequently, the file name `heldout` does not make these 16 requests previously unseen.

**What is kept as a useful result:** the report describes a working application of the recorded training memory through the real Flow for several directions, with subject texts from the data. This should not be zeroed as “nothing was trained”. **What it does not prove:** generalization to new inputs or an improvement of the generative LoRA weights. A comparison of such a 16/16 with the independent free generation of RP01 is a change of both the mechanism and the check conditions.

This is a concrete found positive donor of a functional memory, and not the established only donor of the memory “matrix → kNN function”. Next, a continuous chain from the corresponding train state to new requests has to be searched for, including former results with differing sources; the found match of one set is not transferred to the other historical experiments.

## Future small checks: design, no execution

1. **The context of the memory:** one direction, two admissible contexts of one surface source, two orders of lessons. Change only the address of the exact memory; separately the direct Unit and the ordinary adapter, then the same saved maps after the load. Count correct distinctions, false refusals and the transfer of common vocabulary.
2. **The area of application of the law:** one fixed pair of learned concept rules, inputs with the needed/foreign/absent context. Change only the condition of application; separately measure a false refusal of a correct answer and an acceptance of a wrong one. Without changing the DPO corpus or Student.
3. **The transformation into sub-units:** a small set prepared in advance with an independent semantic-unit markup and the existing builder markup. Keep all other inputs and the ordinary Flow; find out whether replacing only the erroneous target markup is able to correct new cases. Do not substitute the answer of the evaluator into the working consumer.
4. **Phrase/verifier:** with unchanged learned maps compare the current policy of acceptance with a policy that takes into account a concrete refusal of the verifier; distinguish an error of the verifier and an error of translation. A success on the counter `Pass` without a correct final answer is not counted.

These designs do not permit their run. The further research: find historical positive records of exactly these chains, the origin of the exceptions and the actual parameters of the saved corpora. The general search of RP01 continues.
