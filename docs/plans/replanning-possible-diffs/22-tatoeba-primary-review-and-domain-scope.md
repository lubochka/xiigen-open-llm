# 22. The assessment of translations, dictionary links and the language scope: a repeated comparison of the primary code

16.10.2026. READ_ONLY_RESEARCH. Core `259c61769c3c66c9353f70d3dd569da19682067b`; the corresponding product diff from `0eccbdc3c4efb90adf1d699806cbfa9f5610998d` is empty. The sources of the helpers: planning `23-INDEPENDENT-TATOEBA-QUALITY-SCORER-LEXICON-CACHE.md` and new proxy/result files in `f5188973c9fa`. The existing separate [N12](12-new-tatoeba-quality-scoring-lexicon-and-cache-seams-2026-10-16.md) is kept. Neither its proxy nor the new helper scripts were started by this researcher. Below is an own reading of the primary methods and a specification of the conditions, not a second independent runtime experiment.

## How the evaluator can accept a loss of meaning

[TatoebaPilotLoopRunner.cs](../../../27.TranslationDomain/TatoebaPilotLoopRunner.cs):1439–1461 sets ProductMatch at a suitable alphabet, the absence of bootstrap/source-copy/an extra negation and an exact match or similarity ≥0.50. Similarity, 1481–1488, is the share of the different content words of the reference found in the answer. This is a one-sided match, not the completeness of the transfer of meaning and not the accuracy of all words of the answer.

WordRegex, 113, takes letters, therefore a number does not enter this comparison. StopWords, 115–134, include `not`, `не` (Russian "not"); `HasExtraNegationJunk`, 1491–1495, rejects an increase of the number of negations, but not a decrease. From the formula admissible counterexamples follow: a lost negation; a substitution of one of four content words; a kept word «доступ» ("access") at «разрешён» ("allowed") instead of «запрещён» ("forbidden"). These are logical examples by the code, not results of new calls.

The method has an acting internal consumer: 704–738 gets the real answer of the orchestrator, computes RuntimeProductAccuracy and uses it in PassesTarget; 403–424 updates the best observed accuracy and chooses the further branch. So this is not only an unused helper formula. However the targeted `git grep TatoebaPilotLoopRunner.RunAsync` found tracked calls in Tests, and among the other tracked files without Markdown/JSON/TXT an exact call is not found. An external launcher or a historical launch is not excluded by this. There is no binding to the present RP01 Student runner here.

### The domain limitation of the alphabet

In 1498–1507 for `ru` Cyrillic without Latin is required, for any other language — Latin without Cyrillic. In 1531–1538 the direction EN_HE explicitly returns `he`. Therefore a right answer in Hebrew letters only does not satisfy the check. A mixed correct translation with a name/code may also not pass the rigid rule for Russian. The frequency of such cases and an actual EN_HE call are not measured. A subject-correct translation and the purity of the alphabet require different criteria.

## Which part of the dictionary is really trained

In 1162–1247 the algorithm for each pair of sentences enumerates all source words × all target words, counts the joint occurrence, confidence and specificity, then chooses the best target. There are filters minimum support, .60 confidence, .45 specificity and .15 margin with an additional support condition. These are meaningful noise limits; one cannot claim that any coincidence is accepted automatically. But they do not establish a semantic correspondence of concrete words.

In 1249–1328 phrases are also chosen by the common rows of the corpus, coverage/specificity and the closeness of the length. The phrase path **does not contain the same runner-up margin rejection** as the dictionary path: after the filters the first candidate is chosen; equal scores are resolved by support, length and alphabetical order. Therefore the uncertainty of the dictionary and phrase induction cannot be considered equally handled.

The link with the training is traced: 747–768 forms these maps, `ToTrainReadyPair` 1127–1159 puts them into the annotations `[AGREEMENT]`/`[PHRASE]`, the builder creates Unit examples, then `TrainStructuredBatchAsync` is called. This is a direct path of transferring a statistical assumption into a trainable memory. Erroneous maps of the real corpus are not counted here.

### An additional conditional limit: one key without a direction

`InduceLexicon` returns `Dictionary<string,string>` with the key source word. The keys of the frequencies and candidates in 1164–1195 do not contain source/target language; the direction is used only for extracting ContentWords. `InducePhraseMappings` also groups by source phrase, without a direction. `ToTrainReadyPair` applies the common maps by the presence of a word/phrase, not by the target language.

If the input set contains, for example, one English source for different target languages, these statistics may compete in one record. If the corpus is strictly one-directional, this risk is not active. We did not establish that the saved valid pilot mixed directions. This is a new specification of the scope of applicability, and not a statement about a happened corruption of the checkpoint. The fresh runner in 150,273–277 takes the first TrainSetSize rows of the common collection and passes them together; there is no explicit split by direction in this call.

## Restore: a real conditional risk and the already existing protection

[TranslationCheckpointCache.cs](../../../27.TranslationDomain/TranslationCheckpointCache.cs):16–50 addresses the object by path/schema/mtime/length. At an external replacement of the bytes with the size and time kept the former cache hit is possible. This is a special condition; not evidence of an ordinary wrong loading.

The runner 184–210 really returns the cached Machine; 642–668 calls Invalidate and Store after a successful save. The regular saving does not forget to update the cache. At the same time Store keeps a reference to the live Machine, and the loop state is a separate saved description. A proof of a divergence after an uncompleted change would require a concrete caller/failure; such a runtime receipt is absent here. Do not transfer this cache to the DPO checkpoint owner with another contract.

## Distinguishing future checks, without execution

1. For the scorer: a small set of full and corrupted translations marked in advance; the real BuildRowResult is compared with a separate subject assessment. First this checks the correspondence of the formula, not an improvement of the training. To check the influence on the loop, later a separate matched contrast changes only the gate, keeping the stream of pairs, the order and the consumer; the chosen lessons and the correctness on an unchanged independent set are tracked.
2. For the lexicon: one direction, the same sentences; a comparison of the saved associations with an alignment set in advance. Then disable only the induced word maps, leaving phrases/exact/KNN constant. Research the phrase tie separately, do not change both mechanisms at the same time.
3. For the language scope: the same lawful sources in EN→RU and EN→HE, compare a separate and a merged induction at a fixed assessment of each direction. The mere presence of a wrong common record is not equal to a worsening: exact/phrase paths may hide it; an observed used map and the final answer are needed.
4. The cache has a lower priority: a reproduction of a specially created same-stamp replacement does not explain the real RP01 without evidence of such a writer. First search for an existing receipt/a valid call, and not start one more training.

The helper proxy percentages belong to intentionally chosen synthetic cases, not to the share of errors of the project and not to our experiment. The causal influence on the quality of each domain remains a future experimental check. No new runtime launches are made or allowed by this document.
