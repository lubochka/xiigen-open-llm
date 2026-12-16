# 05.Embeddings - vectors of text on top of the Transformer

## A human explanation

`05.Embeddings` turns a string of text or a list of strings into numeric vectors of a fixed length. First the text goes through `BpeTokenizer`, then the tokens are fed into `LlmModel.ForwardHidden`, after that `MeanPooling` averages the hidden states of the real tokens and normalizes the result to unit length. Such a vector is convenient to give to `06.VectorSearch` or another search layer, where the cosine similarity can be computed as a dot product.

Important: this project is embeddings infrastructure and not a proof of trained semantic reasoning. The vector exists because the code can tokenize, get hidden states and average them; this does not prove that the encoder is trained well, that the meaning of the text is understood rightly, or that retrieval will give a good answer on a real corpus.

The boundary of the data:

- Input: `string text` or `IList<string> texts`.
- Inside: `Tensor ids [B,T]`, `Tensor mask [B,T]`, the hidden states `Tensor [B,T,D]`.
- Output: `float[] [D]` for one text or `float[][] [B][D]` for a batch.
- Not an output: a metric of the model quality, a trained domain meaning, checkpoint evidence, ranking authority.

## 0. A UML class diagram

```mermaid
classDiagram
    class EmbeddingModel {
        +int Dimensions
        +EmbeddingModel(LlmModel encoder, BpeTokenizer tokenizer, int maxLen)
        +Embed(string text) float[]
        +EmbedBatch(IList~string~ texts) float[][]
        -Tokenize(IList~string~ texts) (Tensor ids, Tensor mask)
        -EnsureNonZeroUnitVector(float[] vector, string text) void
    }

    class BpeTokenizer {
        +Encode(string text) List~int~
    }

    class LlmModel {
        +ForwardHidden(Tensor ids) Tensor
        +Config.HiddenDim int
    }

    class MeanPooling {
        +Pool(Tensor tokenVectors, Tensor attentionMask) Tensor
        +Normalize(Tensor vectors) Tensor
    }

    class Tensor {
        +Data float[]
        +Shape TensorShape
    }

    class TensorOps {
        +L2Normalize(Tensor vectors, float eps) Tensor
    }

    class VectorSearch {
        +Search(float[] query, int topK) results
    }

    EmbeddingModel --> BpeTokenizer : text -> token ids
    EmbeddingModel --> Tensor : ids/mask tensors
    EmbeddingModel --> LlmModel : ids tensor -> hidden states
    EmbeddingModel --> MeanPooling : hidden states + mask
    MeanPooling --> TensorOps : L2 normalization
    EmbeddingModel ..> VectorSearch : normalized float[] can be indexed

    note for EmbeddingModel "FULLY IMPLEMENTED\nBuilds embeddings from tokenizer + transformer hidden states + pooling.\nDoes not prove the quality of the trained encoder."
    note for BpeTokenizer "EXTERNAL DEPENDENCY\nTurns text into token ids.\nTokenization is not semantic reasoning."
    note for LlmModel "EXTERNAL DEPENDENCY\nReturns the hidden states [B,T,D].\nThe quality of the hidden states depends on the model/training."
    note for MeanPooling "FULLY IMPLEMENTED\nAverages token vectors by the mask and normalizes the rows.\nIs not trained and does not choose a meaning."
    note for Tensor "EXTERNAL MATH STRUCTURE\nCarries Data and Shape between the layers."
    note for TensorOps "EXTERNAL MATH BASE\nDoes L2 normalization with eps."
    note for VectorSearch "NEIGHBOURING CONSUMER\nCan store and search vectors.\nTop-K does not prove the quality of embeddings without QA."
```

| Class | What it does | Status |
|---|---|---|
| `EmbeddingModel` | Assembles the pipeline text -> token ids -> hidden states -> pooled normalized vector. | Fully implemented embedding infrastructure |
| `BpeTokenizer` | Gives token ids for text. | External dependency from `01.Tokenizer` |
| `LlmModel` | Gives hidden states of the size `[B,T,D]`. | External dependency from `03.TransformerModel` |
| `MeanPooling` | Averages token vectors taking the mask into account and normalizes the rows. | Fully implemented math utility |
| `Tensor` | Passes ids, the mask, hidden states and pooled vectors. | External infrastructure from `00.TensorCore` |
| `TensorOps` | Performs L2 normalization. | External math utility |
| `VectorSearch` | Can use `float[]` embeddings for similarity search. | Neighbouring consumer, not a part of D05 |

### Simulations of the connections

| Connection | Example input | What happens | Expected result | What must not be accepted as a proof |
|---|---|---|---|---|
| `EmbeddingModel -> BpeTokenizer` | text=`"hello"`, `maxLen=8`. | `Tokenize` calls `Encode`, then cuts the list of tokens to `maxLen`. | A list of ids comes out, for example `[12, 34]`, not longer than 8. | Tokenization must not be considered an understanding of the meaning of the text. |
| `EmbeddingModel -> Tensor` | a batch of `["abc","def"]`, token lengths `2` and `1`. | `ids [2,2]` and `mask [2,2]` are created; padding receives the id `0`, mask `0`. | `ids` and `mask` have the same shape `[B,T]`. | The presence of tensors must not be considered a proof of model quality. |
| `EmbeddingModel -> LlmModel` | `ids Tensor [2,2]`. | The encoder receives ids and returns hidden states. | `hidden Tensor [2,2,D]`, where `D = Config.HiddenDim`. | ForwardHidden does not prove that the encoder is trained semantically. |
| `EmbeddingModel -> MeanPooling` | hidden `[2,2,D]`, mask `[2,2]`. | `Pool` ignores padding by the mask, `Normalize` makes the length of a row close to 1. | `Tensor [2,D]`, then `float[][]` with two vectors. | A unit norm does not prove the right semantics. |
| `MeanPooling -> TensorOps` | pooled vector `[3,4]`. | `Normalize` calls `TensorOps.L2Normalize` with `eps: 1e-9f`. | the vector becomes about `[0.6,0.8]`. | L2 normalization is not training evidence. |
| `EmbeddingModel ..> VectorSearch` | a vector for `"alpha"`. | The neighbouring index can save the vector and look for the nearest neighbour. | An exact same vector can return the same id as top-1. | An exact self-match does not prove the quality of search on new requests. |

## 1. A human scheme of the flow

```mermaid
flowchart TD
    A["The user or a neighbouring project passes a text / list of texts"]
    B["EmbeddingModel calls the tokenizer\nand builds ids + mask"]
    C{"Is the text longer than maxLen?"}
    D["Cut the token ids to maxLen"]
    E["Leave all token ids"]
    F["Create Tensor ids [B,T]\nand Tensor mask [B,T]"]
    G["LlmModel.ForwardHidden returns the hidden states [B,T,D]"]
    H["MeanPooling.Pool averages only the real tokens"]
    I["MeanPooling.Normalize makes the vectors of unit length"]
    J{"Is the vector zero after normalize?"}
    K["EnsureNonZeroUnitVector builds a fallback\nfrom the token ids or a hash of the text"]
    L["Return float[] or float[][]"]

    A --> B --> C
    C -->|"yes"| D --> F
    C -->|"no"| E --> F
    F --> G --> H --> I --> J
    J -->|"yes"| K --> L
    J -->|"no"| L
```

Simulations of the branches:

| Branch | Example input | Expected result | What must not be accepted |
|---|---|---|---|
| Cutting by `maxLen` | the tokenizer gave 20 ids, `maxLen=8`. | The first 8 ids will get into the tensor. | Cutting does not prove that the meaning of a long text is kept. |
| Without cutting | the tokenizer gave 3 ids, `maxLen=8`. | All 3 ids are kept, the rest in the batch can be padding. | A short input does not prove semantic coverage. |
| Padding ignored | token vectors `[4]` and `[99]`, mask `[1,0]`. | Pooling returns `4`, padding `99` is ignored. | Ignoring the padding does not prove the quality of the encoder. |
| Zero vector fallback | normalized vector all zero, text=`""`. | A hash or `vector[0]=1f` is used to return a non-zero vector. | The fallback is a safety path, not a trained semantic unit. |

## 2. Algorithms without code in plain language

### Algorithm A: build an embedding for one text

An analogy: this is like asking a librarian to give out a short card with a numeric fingerprint of a phrase. The card is always of one length, so that it can be compared with other cards, but the card itself does not guarantee that the librarian understood the meaning perfectly.

The passport of the implementation:

| Field | Value |
|---|---|
| Class | `EmbeddingModel` |
| Method | `Embed(string text)` |
| File and line | `05.Embeddings/EmbeddingModel.cs:24` |
| Input | `text`, for example `"hello"` |
| Output | `float[]`, the length `Dimensions = _encoder.Config.HiddenDim` |
| Status | Full infrastructure implementation |

The current steps:

1. The method receives one `string`.
2. It calls `EmbedBatch([text])`, that is, it wraps one text into a batch of one element.
3. It takes the first vector from the result of the batch.
4. Returns `float[]`.

Branches and limits:

- If the batch path returned a non-zero normalized vector, it is returned as it is.
- If hidden/pooling gave a zero vector, the fallback is inside `EnsureNonZeroUnitVector`.
- The method does not train the encoder, does not save a checkpoint and does not measure the quality of the meaning.

### Algorithm B: build embeddings for a batch

An analogy: instead of one card the librarian receives a stack of phrases and makes one card for each, keeping the same length of all cards.

The passport of the implementation:

| Field | Value |
|---|---|
| Class | `EmbeddingModel` |
| Method | `EmbedBatch(IList<string> texts)` |
| File and line | `05.Embeddings/EmbeddingModel.cs:26` |
| Input | `texts`, for example `["abc","def","ghi"]` |
| Output | `float[][]`, for example 3 vectors of `HiddenDim` numbers |
| Status | Full infrastructure implementation |

The current steps:

1. Calls `Tokenize(texts)` and receives `Tensor ids [B,T]` and `Tensor mask [B,T]`.
2. Passes `ids` into `_encoder.ForwardHidden(ids)`.
3. Receives the hidden states of the shape `[B,T,D]`.
4. Calls `MeanPooling.Pool(hidden, mask)` and receives `[B,D]`.
5. Calls `MeanPooling.Normalize(pooled)` and receives the normalized `[B,D]`.
6. For every text copies the row `[D]` from the tensor data into a separate `float[]`.
7. For every `float[]` calls `EnsureNonZeroUnitVector`.
8. Returns an array of vectors.

Branches and limits:

- The batch size equals `texts.Count`.
- The dimension is taken from `_encoder.Config.HiddenDim`.
- The method does not validate an empty list: with `texts.Count == 0` the current `Tokenize` will get to `encoded.Max(...)`, which is a gap for negative tests.
- The method does not prove that the vector is semantically good.

### Algorithm C: tokenization, padding and the mask

An analogy: before the phrases are put into one table, short rows are filled up with empty cells, and a separate mask says which cells are real.

The passport of the implementation:

| Field | Value |
|---|---|
| Class | `EmbeddingModel` |
| Method | `Tokenize(IList<string> texts)` |
| File and line | `05.Embeddings/EmbeddingModel.cs:72` |
| Input | `texts`, for example `["alpha","beta gamma"]` |
| Output | `(Tensor ids, Tensor mask)`, both of the shape `[B,T]` |
| Status | Private helper, full infrastructure implementation with a gap for an empty batch |

The current steps:

1. For every text calls `_tokenizer.Encode(t)`.
2. If the token count is greater than `_maxLen`, takes only the first `_maxLen` ids.
3. Finds `T` as the maximum length of an encoded sequence in the batch.
4. Creates `idData` and `maskData` of the length `texts.Count * T`.
5. For every batch index `b` and position `t` checks `real = t < encoded[b].Count`.
6. If the position is real, writes the token id and the mask `1`.
7. If the position is padding, writes the id `0` and the mask `0`.
8. Returns two tensors with the shape `[texts.Count, T]`.

Branches and limits:

- Long-text branch: the sequence is cut to `_maxLen`.
- Padding branch: padding is always the id `0`, mask `0`.
- The empty-list branch is not handled explicitly.
- The padding id `0` must not affect the pooling, because the mask is `0`.

### Algorithm D: a safe fallback for a zero vector

An analogy: if the card came out completely empty, the system puts a safe mark, so that the downstream search does not receive a fully zero vector.

The passport of the implementation:

| Field | Value |
|---|---|
| Class | `EmbeddingModel` |
| Method | `EnsureNonZeroUnitVector(float[] vector, string text)` |
| File and line | `05.Embeddings/EmbeddingModel.cs:44` |
| Input | `vector`, `text`, for example an all-zero vector and `""` |
| Output | `void`, side effect: the vector mutates in-place |
| Status | Full safety implementation, deterministic fallback |

The current steps:

1. Computes the L2 norm of the input vector.
2. If the norm is greater than `1e-6f`, changes nothing.
3. If the norm is small, tokenizes `text ?? string.Empty`.
4. For every token id increases the bucket `Math.Abs(tokenId) % vector.Length`.
5. If the token list is empty, takes an ordinal hash of the text and puts `1f` into the hash bucket.
6. Computes the norm again.
7. If the norm is still too small, sets `vector[0] = 1f`.
8. Otherwise divides all elements of the vector by the norm.

Branches and limits:

- A non-zero vector does not change.
- A zero vector with tokens receives a hashed-by-token fallback.
- A zero vector without tokens receives a hash fallback or `vector[0]`.
- This is a deterministic safety shortcut, not trained semantic behavior.

### Algorithm E: averaging token vectors by the mask

An analogy: if a phrase takes several real words and several empty padding cells, the average is computed only over the real words.

The passport of the implementation:

| Field | Value |
|---|---|
| Class | `MeanPooling` |
| Method | `Pool(Tensor tokenVectors, Tensor attentionMask)` |
| File and line | `05.Embeddings/MeanPooling.cs:14` |
| Input | `tokenVectors [batch, seq, hidden]`, `attentionMask [batch, seq]` |
| Output | `Tensor [batch, hidden]` |
| Status | Full math utility |

The current steps:

1. Reads `batch`, `seq`, `hidden` from the shape of the token vectors.
2. Creates the result array `[batch * hidden]`.
3. For every batch row computes `maskSum`.
4. For every token position reads the mask value.
5. If the mask equals `0`, the token is skipped.
6. If the mask is not `0`, the token vector is added to the result with the weight of the mask.
7. Divides the sum over every dimension by `Math.Max(maskSum, 1e-9f)`.
8. Returns the tensor `[batch, hidden]`.

Branches and limits:

- Padding branch: the mask `0` skips the token.
- All-zero mask branch: the denominator clamp does not let a division by zero happen, but the result stays zero.
- The method does not check a shape mismatch explicitly.

### Algorithm F: L2 normalization

An analogy: all cards are brought to the same length, so that they can be compared by the angle and not by the absolute size.

The passport of the implementation:

| Field | Value |
|---|---|
| Class | `MeanPooling` |
| Method | `Normalize(Tensor vectors)` |
| File and line | `05.Embeddings/MeanPooling.cs:48` |
| Input | `Tensor [batch, hidden]` |
| Output | `Tensor [batch, hidden]`, L2-normalized by rows |
| Status | Full delegation utility |

The current steps:

1. Receives the tensor of vectors.
2. Calls `TensorOps.L2Normalize(vectors, eps: 1e-9f)`.
3. Returns a tensor of the same shape.

Branches and limits:

- A normal non-zero vector receives a unit norm.
- A zero vector must not throw according to the existing test.
- Semantic quality is not checked.

## 3. Important code references

### The main batch loop of building embeddings

Reference: `05.Embeddings/EmbeddingModel.cs:26-41`.

> Why it matters: this is the central chain of D05. It shows that an embedding is built through the tokenizer, the transformer hidden states, the mask-aware pooling and the normalization.
> Input: `IList<string> texts`.
> Output: `float[][]`, where every row has the length `HiddenDim`.
> What it proves: the current data flow is implemented.
> What it does not prove: that the encoder is trained or the embeddings are good.

```csharp
var (ids, mask) = Tokenize(texts);
var hidden = _encoder.ForwardHidden(ids);
var pooled = MeanPooling.Pool(hidden, mask);
var normed = MeanPooling.Normalize(pooled);
```

### A safe fallback for a zero vector

Reference: `05.Embeddings/EmbeddingModel.cs:44-68`.

> Why it matters: without it the downstream vector search could receive a zero vector, especially if the hidden states/pooling gave zeros.
> Input: `float[] vector`, `string text`.
> Output: the vector changed in-place.
> What it proves: there is a deterministic safety path.
> What it does not prove: semantic understanding; the fallback is directly not a trainable unit.

```csharp
var norm = MathF.Sqrt(vector.Sum(value => value * value));
if (norm > 1e-6f)
    return;

var encoded = _tokenizer.Encode(text ?? string.Empty);
foreach (var tokenId in encoded)
    vector[Math.Abs(tokenId) % vector.Length] += 1f;
```

### Tokenize: ids and mask

Reference: `05.Embeddings/EmbeddingModel.cs:72-95`.

> Why it matters: this logic determines the shape `[B,T]`, the padding id and the mask on which the correctness of the pooling depends.
> Input: batch texts.
> Output: `Tensor ids`, `Tensor mask`.
> What it proves: padding is marked by the mask `0`.
> What it does not prove: the negative behavior for an empty batch.

```csharp
bool real = t < encoded[b].Count;
idData  [b * T + t] = real ? encoded[b][t] : 0f;
maskData[b * T + t] = real ? 1f : 0f;
```

### Averaging token vectors by the mask

Reference: `05.Embeddings/MeanPooling.cs:14-43`.

> Why it matters: padding token vectors must not spoil the sentence embedding.
> Input: `tokenVectors [batch, seq, hidden]`, `attentionMask [batch, seq]`.
> Output: `Tensor [batch, hidden]`.
> What it proves: the mask `0` skips the token; the denominator is protected against a zero division.
> What it does not prove: that mean pooling is better than another pooling for the product.

```csharp
float m = attentionMask.Data[b * seq + t];
if (m == 0f) continue;

maskSum += m;
result[b * hidden + d] += tokenVectors.Data[(b * seq + t) * hidden + d] * m;
```

### The boundary of L2 normalization

Reference: `05.Embeddings/MeanPooling.cs:48-50`.

> Why it matters: a normalized vector makes the cosine similarity compatible with the dot product in vector search.
> Input: `Tensor [batch, hidden]`.
> Output: a tensor of the same shape after L2 normalization.
> What it proves: D05 delegates normalization to `00.TensorCore`.
> What it does not prove: runtime search quality or semantic ranking.

```csharp
return TensorOps.L2Normalize(vectors, eps: 1e-9f);
```

### The boundary of project references

Reference: `05.Embeddings/Embeddings.csproj:9-16`.

> Why it matters: the project file shows the real neighbouring dependencies of D05.
> Input: build/project graph metadata.
> Output: references to `00.TensorCore`, `01.Tokenizer`, `03.TransformerModel`.
> What it proves: D05 is glue/infrastructure between the tokenizer, tensor math and the transformer model.
> What it does not prove: that any models are trained.

```xml
<ProjectReference Include="..\00.TensorCore\TensorCore.csproj" />
<ProjectReference Include="..\01.Tokenizer\Tokenizer.csproj" />
<ProjectReference Include="..\03.TransformerModel\TransformerModel.csproj" />
```

## 4. The link with tests, e2e and QA

D1G did not launch tests. Below is only source evidence found by reading the tests.

| Behaviour | Evidence | What it checks | Honest gap |
|---|---|---|---|
| `MeanPooling.Pool` single token | `Tests/MeanPoolingTests.cs:10-26` | Shape `[1,4]` and values `1f`. | Does not check the transformer encoder path. |
| Mean of two tokens | `Tests/MeanPoolingTests.cs:29-38` | `[2]` and `[4]` give the mean `3`. | Does not check multi-dim weighted masks. |
| Padding ignored | `Tests/MeanPoolingTests.cs:41-51` | The mask `[1,0]` ignores the padding value `99`. | Does not check all-zero mask semantic consequences. |
| L2 norm | `Tests/MeanPoolingTests.cs:54-65` | `[3,4]` receives the norm `1`. | Does not prove embedding quality. |
| Shape preserved by normalize | `Tests/MeanPoolingTests.cs:68-76` | `[4,8]` stays `[4,8]`. | Does not check values except shape. |
| Zero vector normalize no throw | `Tests/MeanPoolingTests.cs:79-84` | Normalize does not throw on zero vector. | Does not check `EmbeddingModel.EnsureNonZeroUnitVector` directly. |
| Pool batch shape | `Tests/MeanPoolingTests.cs:87-101` | `[3,5,16]` -> `[3,16]`. | Does not check wrong shape errors. |
| Embed dimension | `Tests/IntegrationTests2.cs:45-55` | `EmbeddingModel.Embed("hello")` returns `HiddenDim`. | Does not prove semantic quality. |
| Embed unit norm | `Tests/IntegrationTests2.cs:58-69` | Output norm is `1`. | Does not prove trained model readiness. |
| EmbedBatch dimensions | `Tests/IntegrationTests2.cs:72-84` | Three texts return three vectors of hidden dimension. | No direct assertion of token truncation branch. |
| VectorSearch consumer | `Tests/IntegrationTests2.cs:91-109` | Stored exact vector can be found top-1. | Exact self-match is not general retrieval quality. |
| Top-K consumer | `Tests/IntegrationTests2.cs:112-126` | Vector search returns requested count. | Tests neighboring D06 behavior, not D05 semantics. |

Honest QA gaps / future work:

- Add direct tests for `EmbeddingModel` empty list input and decide intended behavior.
- Add test for `maxLen` truncation branch.
- Add test that `EnsureNonZeroUnitVector` fallback returns a non-zero unit vector when encoder hidden states are all zero.
- Add shape mismatch negative tests for `MeanPooling.Pool`.
- Add real retrieval-quality evaluation before claiming semantic search quality.

## 5. The link with the neighbouring projects

| Neighbouring project | Link | Current boundary |
|---|---|---|
| `00.TensorCore` | `Tensor`, `TensorShape`, `TensorOps.L2Normalize`. | Math infrastructure only. |
| `01.Tokenizer` | `BpeTokenizer.Encode` creates token ids. | Deterministic text infrastructure, not reasoning. |
| `03.TransformerModel` | `LlmModel.ForwardHidden` creates hidden states. | Model quality depends on training evidence outside D05. |
| `06.VectorSearch` | Can consume normalized `float[]` vectors. | Search correctness/quality is separate D06 scope. |

## 6. Checks against false readiness

Must not be accepted as proof of trained semantic embeddings:

- `EmbeddingModel.Embed` returns `float[]`. This proves the shape path and not semantic quality.
- The vector norm equals `1`. This proves normalization and not training.
- The exact same stored vector returns itself in vector search. This is a deterministic self-match, not general retrieval.
- `EnsureNonZeroUnitVector` produced a non-zero vector. This is a safety fallback, not trained meaning.
- JSON/report/static grep says "passed". Model-quality claims need runtime metrics, corpus evaluation, checkpoint/load evidence where relevant.
- The presence of a transformer encoder class does not prove that the encoder is trained for embeddings.

A check for a hidden deterministic shortcut:

- `EnsureNonZeroUnitVector` is explicitly documented as deterministic safety fallback.
- It must not be presented as trainable semantic logic.
- If future docs claim trained embeddings, they must include training data, checkpoint/manifest, fresh-load probe and retrieval-quality evaluation.

## 7. The table of the implementation status

| Component | File | Status | What really works now |
|---|---|---|---|
| `EmbeddingModel` | `05.Embeddings/EmbeddingModel.cs` | Full infrastructure implementation | `Embed`, `EmbedBatch`, `Tokenize`, `EnsureNonZeroUnitVector`; returns normalized `float[]`/`float[][]`; no quality metrics or training. |
| `MeanPooling` | `05.Embeddings/MeanPooling.cs` | Full math utility | `Pool` averages `[B,T,D]` by mask into `[B,D]`; `Normalize` delegates to `TensorOps.L2Normalize`. |
| `Embeddings.csproj` | `05.Embeddings/Embeddings.csproj` | Project wiring | References `00.TensorCore`, `01.Tokenizer`, `03.TransformerModel`. |
| `BpeTokenizer` boundary | `01.Tokenizer` | External dependency documented | Provides token ids; deterministic text infrastructure. |
| `LlmModel` boundary | `03.TransformerModel` | External dependency documented | Provides hidden states; training/quality evidence lives outside D05. |
| `VectorSearch` boundary | `06.VectorSearch` | Neighbor consumer documented | Can store/search vectors; retrieval quality is separate evidence. |

## 8. The status of the ILearningMachine hierarchy

`05.Embeddings` does not implement `ILearningMachine`, `ILogicalOrchestrator`, `ILogicalFlow`, `ILogicalUnit` or `ILearningMachinePair` in the files read for D1G. Training does not live in this project boundary. D05 only supplies vector construction infrastructure; any future trainable embedding model must document its `ILearningMachine` boundary, checkpoint/manifest, import/export, fresh-load, continue-training and evaluation evidence separately.

Documentation status: draft/sub-agent D1G pass pending parent review
Last verified against source: 2026-06-08
Known gaps: no D1G test run by instruction; empty batch, maxLen truncation and fallback branches need direct tests; no semantic retrieval-quality evidence claimed.
