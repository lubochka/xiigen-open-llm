# Growth of memory: why a new lesson is able to change an old answer

16 October 2026. READ_ONLY_RESEARCH. The sources were read in `0eccbdc3c4efb90adf1d699806cbfa9f5610998d`; the new materials of the helpers are planning `a3bf8209f132`. The scripts of the helpers and native code were not run. This is a continuation of the search, and not the final cause of the failure of RP01.

## What matters for the architecture

The system has at least two different kNN recipients. `TransformerEmbeddingKnnLogicalUnit` chooses a saved answer by the transformer vector, the vocabulary and the structural label. `KnnLogicalUnit` builds BPE and a hashed vector anew from the training corpus. The growth of memory changes their decisions for different reasons. For the first the scale of ranking changes; for the second the features of the old examples themselves can change. This is not a change of LoRA and not a proof that the separate RP01 `TextGenerator` used these mechanisms.

Input materials: [fusion helper](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/20-LESSON-ADDITION-RERANKER-NONLOCAL-QUALITY-GAPS-2026-10-16.md>), [BPE helper](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/21-INDEPENDENT-BPE-RETRAIN-VOCAB-DRIFT-2026-10-16.md>). Their own proxy results are not counted as our run or a check of the product runtime.

## M-01. The scale of the evaluation of an old answer depends on the other candidates

The direct source: [LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs), lines 169–294. `ExecuteAsync` gets the ANN candidates, then calls `ScoreCandidates`. The lexical score of each candidate is divided by **the maximal lexical score in the current pool**. Result: `0.45 × vector + 0.35 × normalizedLexical + 0.20 × pattern`. The saved `example.Output` is returned.

Therefore an added candidate can decrease the lexical contribution of all former candidates even if it does not win itself. This is a concrete dependence of the formula, and not an assumption about vanished weights. However, the change of the formula does not yet prove a flip of the answer on the real corpus: the actual candidates and their original scores are needed. The numbers from the helper proxy are not measurements of XIIGEN.

Separately, `ComputeBm25LikeScore:256–270` uses the lengths and the document frequency of **the whole** `_examples`. A new lesson is able to change the original lexical score of old examples even without getting into the ANN pool. The two influences must not be mixed: a change of the BM25 corpus and a change of the denominator of fusion.

The history by `git blame`: the normalization appeared in `d8322d1f5ea` on 5 May; the current three weights in `c8dde8d038e` on 7 May. This is an inherited mechanism, and not a found new error of the October RP01. The comparison with the original successful E34 is described separately in [09](09-domain-functions-and-sibling-branches.md).

**A future short check, not run.** First save one real request, its old candidates and the decomposition of the scores. Add one example chosen in advance that is unrelated by subject; keep the encoder and the old vectors as before. For localization, compare separately the score with unchanged old lexical scores and with their recomputation. The main result: whether the lawfully correct old answer changed, which term of the formula caused the change, whether it can be removed by a fixed scale without losing the useful new lesson. A negative result: the scale changes, but the answers and the subject correctness do not get worse. All three components must not be corrected at the same time.

## M-02. An unknown structure gets a match bonus

`ClassifyPattern:288–293` returns `UNKNOWN` when `NormalizeRoots` gave no tokens. In `ScoreCandidates:227–229` the equality of two such strings gives the same bonus `0.20` as an established structural match.

The cause of the subject dependence is visible in [TrainingVectorBuilder.cs](../../../23.SemanticCompilerAdapter/TrainingVectorBuilder.cs):104–134: the normalizer extracts only `[a-z]`, drops short roots and a number of words, including `after` and `before`. For purely Russian/Hebrew text this lexical channel is empty. Numbers and the operators of C#/SQL are also not represented in it. The transformer vector remains a separate channel at the same time: the conclusion “the whole system lost Unicode/operators” is wrong.

If all candidates have `UNKNOWN`, the bonus is common and **does not change the order**. But `ExecuteAsync:195–204` turns the fused score into the returned confidence, therefore the number can look more confident without additional knowledge of the structure. If a part of the candidates has a known label, the bonus can already change the order. The further decision of the consumer by confidence was not traced in this part of the research.

**A future check.** One fixed pool with known and unknown structures; separately a fully unknown pool. The only factor is whether to give the structural bonus at `UNKNOWN`. Save the chosen answer, the confidence and the subject correctness. Separate the results for EN/C#/RU/HE. Do not replace the absence of a parse with a universal ban on the answer.

## M-03. The lexical processing traverses the whole memory repeatedly

For each ANN candidate `ComputeBm25LikeScore` tokenizes the whole corpus anew for the average length; for each matched query token it again traverses the corpus when counting the document frequency. The upper structure of the costs depends on `candidates × memory size × matched words`, and not only on the number of returned neighbours. `ExecuteAsync:185` requests `topK = _examples.Count`; the real number of obtained ANN candidates is unknown.

This is an established repeated work in the code, **not a measured time**. It does not automatically explain the former 5 hours 43 minutes of another RP01 lifecycle. A future check: compare caching of only the corpus statistics with the current computation with bitwise/numerically equivalent scores and the same answer; measure tokenization/scoring separately. No new encoder or training is required for this hypothesis.

## M-04. A new corpus determines the BPE features of old lessons anew

Direct sources: [KnnLogicalUnit.cs](../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs):125–153,265–299; [BpeTokenizer.cs](../../../01.Tokenizer/BpeTokenizer.cs):42–68,526–538,568–573; [RegexSplitter.cs](../../../01.Tokenizer/RegexSplitter.cs):16–21.

`KnnLogicalUnit.Train` concatenates all inputs through `Environment.NewLine`, trains a new BPE with vocab 320, then builds the whole index. `BpeTokenizer` chooses the most frequent pair through `MaxBy(Value)` without an explicitly given secondary order; the IDs are assigned sequentially from 256. `Vectorize` adds up the counters by `tokenId % tokenTierWidth`. Therefore the order of the rows, equal frequencies and new text can change the correspondence between a fragment of text and a coordinate.

**An essential clarification to the helper.** Different IDs by themselves do not prove a change of the distances. If only a consistent one-to-one renaming of the coordinates happened, cosine stays the same. Here the risk is also linked to a change of the segmentation, the frequencies and modulo collisions. Real vectors and ranks are needed; the fact `ID changed` alone is not enough for the conclusion “the knowledge is lost”.

`Environment.NewLine` adds the CRLF/LF difference into the training bytes. The regex admits whitespace chunks. This is a ground to check the reproducibility of the vocabulary, but not a proof of a Windows error or of a difference of quality on this corpus.

**A future check.** On one small subject set separately change the order of the rows and add one new lesson; compare with the same addition with the former BPE frozen. Start with exact cosine on the obtained native vectors, so that the random HNSW does not become a second factor. Save the segmentation, the merge table, collisions, neighbours and the correctness of the answer on the same new requests. If only the IDs change while the distances/answers stay the same, this is reproducibility of the artifact, not a detected loss of ability.

## The binding to the real consumer and the remaining search

`git grep HEAD` found the building of the transformer kNN in `DefaultLogicalCapabilityTrainer:963`, the restoration through `TeachingRegistryPersistence:1709` and the obtaining of the serving runtime in `CapabilityServingCompositionRoot:666–667`. For RP01 the last path is already traced to `TextGenerator`, see [12](12-student-update-to-generation-path.md); the mere presence of a Unit in the registry does not mean a call of its fusion.

It remains to establish on the saved historical successful experiments which consumer really used these two forms of memory, with which tokenizer and fusion policy. The new helper work orders do not permit a run. All the described checks remain designs of a future stage.
