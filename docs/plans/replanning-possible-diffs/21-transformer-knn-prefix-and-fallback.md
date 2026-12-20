# 21. What exactly is lost after 64 tokens in Transformer+kNN

A research of 16.10.2026, READ_ONLY_RESEARCH. The read core HEAD: `259c61769c3c66c9353f70d3dd569da19682067b`. The addressed `git diff` from `0eccbdc3c4efb90adf1d699806cbfa9f5610998d` to HEAD, excluding docs/.kiro, is empty. This is a comparison of sources, not a launch of the model. Input: helper `23-TRANSFORMER-KNN-64TOKEN-PREFIX-ALIAS-2026-10-16.md` in planning `f5188973c9fa`.

## For a human

In one hybrid Unit the neural network sees only the beginning of the request. A condition at the end of a long text may not get into its neural vector. But the statement "identical first 64 tokens always give an identical final embedding" is too strong: there is a fallback branch that counts the tokens over the whole text. Besides, the final choice uses the full text in one more, lexical channel. These paths must be distinguished before an attempt to correct the quality.

This is not an established cause of the incoherent answers of RP01: its checked serving path gets the model and the tokenizer through `GetServingRuntime`, then calls TextGenerator, and not the `ExecuteAsync` described here. The separation of the consumers is analysed in [12](12-student-update-to-generation-path.md).

## Primary evidence and corrections

1. [LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs):98–115 creates the EmbeddingModel with `Math.Min(64, model.Config.ContextLen)`. [EmbeddingModel.cs](../../../05.Embeddings/EmbeddingModel.cs):77–83 encodes the text and keeps the first `_maxLen` IDs. In this branch there are no windows or a special keeping of the final subject condition.
2. In the same place, 31–44: `ForwardHidden → MeanPooling → Normalize → EnsureNonZeroUnitVector`. The last call must not be skipped at a conclusion about identical vectors.
3. In the same place, 49–73: if the norm is larger than `1e-6`, the neural vector is returned; otherwise **the full original text** is encoded, the token counts are added into the coordinates `tokenId % vector.Length`, then normalized. This is a deterministic fallback way of building features. It can distinguish a suffix that the neural network did not see, but does not keep the order of the tokens and admits coincidences of coordinates. For an empty encoded text there is a separate string-hash fallback.
4. Consequently, the conditional equality at identical first 64 IDs belongs to the neural branch at an identical state and computation mode. For the final embedding one must establish which branch really triggered. The frequency of the fallback and the presence of long meaningful suffixes in the real corpus are not measured yet.
5. [LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs):181–191 passes the query vector to HNSW, then the full `request.Input` to ScoreCandidates. In 217–294 the lexical and structural comparison use the whole text, but their own normalization. It loses some language/operator differences — [15](15-memory-growth-fusion-and-bpe.md).
6. A specification of the helper assumption about "the right neighbour did not get into a small top-k": in this caller `topK = _examples.Count` is requested. [HnswIndex.cs](../../../06.VectorSearch/HnswIndex.cs):99–110 sets `ef >= topK`; 190–222 walks the reachable neighbouring vertices. This is not an ordinary small shortlist. The completeness of the reachability of the graph is not proven here, therefore one can neither guarantee all records, nor attribute the loss of the right candidate to a small k without actual candidate IDs. Even at a full pool the truncated vector changes one member of the fused score and is able to change the ranking.

### The history of the change

`git show 04330ca05bd8d9894e3d837f2b9272ae845ca9a0 -- 05.Embeddings/EmbeddingModel.cs` shows the addition of the full `EnsureNonZeroUnitVector` on 6 May 2026. The commit is named wiring canonical experiment implementations. The previous version returned only the result of pooling/normalization. This is a concrete historical transition from an exclusively neural feature to a conditional mixture of two ways of representation, and not a proven degradation. The late read diff of this file belongs to the license.

A hypothesis for the architecture: the improvement in the historical kNN could be partly provided by the fallback token-count representation, and its result was then attributed only to the neural encoder. For this there is no related positive raw receipt with a recorded branch yet. This file does not declare found that very successful mechanism "from a matrix into a function".

## A small future experiment — only a design

First on the existing immutable checkpoint and memory check several pairs of texts of two domains: one meaningful contrast before the boundary and the same type of contrast after it. The real first 64 IDs must coincide for the suffix pair; a visually identical text beginning is not enough. Record the norm before the fallback, the used way of embedding, the token IDs, the candidate IDs, vector/lexical/pattern scores, the final answer and the subject correctness.

For a separate comparison of the length change only 64→128 and build all vectors of this branch anew, keeping memory/weights/tokenizer/fusion. Do not mix this contrast with disabling the fallback. If the fallback is active, its contribution is researched by a separate matched comparison, otherwise two changes will not give a cause.

Separate conclusions: the loss of the neural feature; its compensation by another channel; a change of the answer; a change of the correctness. An identical result at different vectors refutes an influence on the chosen panel, but does not prove a universal uselessness of the tail. An improvement on only one domain is not transferred automatically to another. None of these operations was started here.
