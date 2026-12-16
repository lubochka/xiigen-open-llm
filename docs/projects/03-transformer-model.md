# 03.TransformerModel - the infrastructure of the transformer model

RP01.03A, 15.10.2026: the streaming `ValidateFullCheckpointArtifact` has a separate
overload with `FullCheckpointLoraTopology`. It builds an exact additional schema of the
canonical attention A/B slots by rank, target modules and model config;
k/v use `NumKvHeads × headDim`, q/o use `HiddenDim`. The former checks of count, key,
shape, finite payload, bounds, fingerprint and exact EOF are kept.
The overload without a topology still requires only the base parameters and rejects a
full checkpoint with adapters. The schema does not create a model and does not give a permission
to train; alpha/dropout/seed and the sealed bytes are bound by the server-owned owner14/25.

The new overload with a topology returns the canonical `OperationResult<bool>` from
`00.Core`: a successful result contains only `true`, while a refusal keeps the exact
codec code for count/key/shape/payload. An explicit cancellation goes on being passed
by an exception. The former base-only public void signatures and their behaviour are kept.
The dependency `03 → 00.Core → 29.SemanticCompiler` does not introduce references to LoRA/training.

## A human explanation

`03.TransformerModel` is the part of the project that turns a tensor with token ids into the logits of the model. Simpler: `01.Tokenizer` and `02.DatasetPipeline` prepare numeric ids, this project runs them through a decoder-only transformer stack and returns a score for every possible next token.

This is important infrastructure but not product reasoning logic by itself. The class `LlmModel` can contain trainable parameters and at the same time know nothing useful until `04.TrainingLoop` trains these parameters or `LoadCheckpoint` loads a real checkpoint. A JSON report, a smoke check or a check of only the shape of a tensor do not prove that the model has learned language, project skills or domain reasoning.

The boundary of the data:

- The input from `01.Tokenizer` or `02.DatasetPipeline`: token ids as `Tensor [batch, seq]`.
- The internal mathematics from `00.TensorCore`: `Tensor`, `Module`, `Parameter`, `Linear`, `Embedding`, `TensorOps`.
- The output for `04.TrainingLoop` or `09.Inference`: logits as `Tensor [batch, seq, vocabSize]`.
- The boundary of training: gradients and optimizer steps are in `04.TrainingLoop`; this project provides the parameters and the forward mathematics.

## 0. A UML class diagram

```mermaid
classDiagram
    class ModelConfig {
        +int VocabSize
        +int ContextLen
        +int HiddenDim
        +int NumLayers
        +int NumHeads
        +int NumKvHeads
        +int FfnHiddenDim
        +float RopeTheta
        +float RmsNormEps
        +int HeadDim
        +int KvGroupSize
        +Small
    }

    class LlmModel {
        +ModelConfig Config
        +IReadOnlyList~TransformerBlock~ Blocks
        +Forward(Tensor tokenIds) Tensor
        +ForwardHidden(Tensor tokenIds) Tensor
        +SaveCheckpoint(string path) void
        +LoadCheckpoint(string path) void
    }

    class TransformerBlock {
        +CausalSelfAttention Attention
        +Forward(Tensor x) Tensor
    }

    class CausalSelfAttention {
        +Forward(Tensor x) Tensor
    }

    class RotaryEmbedding {
        +GetFrequencies(int seqLen) (Tensor cos, Tensor sin)
        +Apply(Tensor x, Tensor cos, Tensor sin) Tensor
    }

    class RmsNorm {
        +Forward(Tensor x) Tensor
    }

    class SwiGLUFeedForward {
        +Forward(Tensor x) Tensor
    }

    class TensorCore {
        Tensor
        Module
        Linear
        Embedding
        TensorOps
    }

    class DataLoader {
        +NextBatch() (long[,] inputs, long[,] targets)
    }

    class Trainer {
        +TrainAsync(LlmModel model, AdamW optimizer, DataLoader loader)
    }

    class TextGenerator {
        +Generate(string prompt, int maxNewTokens, float temperature, int topK, float topP) string
    }

    LlmModel --> ModelConfig : reads the sizes of the model
    LlmModel --> TensorCore : embedding, final norm, lm head
    LlmModel --> TransformerBlock : owns N blocks
    TransformerBlock --> RmsNorm : normalizes the hidden state before a branch
    TransformerBlock --> CausalSelfAttention : the attention branch
    TransformerBlock --> SwiGLUFeedForward : the feed-forward branch
    CausalSelfAttention --> RotaryEmbedding : rotates Q and K
    CausalSelfAttention --> TensorCore : projection, reshape, mask, softmax
    SwiGLUFeedForward --> TensorCore : Linear and TensorOps
    RmsNorm --> TensorCore : Parameter and TensorOps
    DataLoader ..> LlmModel : token ids for training
    Trainer ..> LlmModel : trains through Forward and the parameters
    TextGenerator ..> LlmModel : logits for inference

    note for ModelConfig "FULLY IMPLEMENTED\nStores the architectural hyperparameters and computes HeadDim/KvGroupSize.\nDoes not check the quality of semantic behaviour."
    note for LlmModel "FULLY IMPLEMENTED INFRASTRUCTURE\nToken ids -> logits, hidden states, checkpoint save/load.\nDoes not train itself."
    note for TransformerBlock "FULLY IMPLEMENTED INFRASTRUCTURE\nPre-norm residual attention + feed-forward.\nKeeps the shape of the hidden tensor."
    note for CausalSelfAttention "FULLY IMPLEMENTED INFRASTRUCTURE\nQ/K/V projections, RoPE, GQA expansion, causal mask, softmax attention."
    note for RotaryEmbedding "FULLY IMPLEMENTED UTILITY\nComputes cos/sin frequencies and rotates Q/K vectors by the token position."
    note for RmsNorm "FULLY IMPLEMENTED LAYER\nRMS normalization with a trainable gamma."
    note for SwiGLUFeedForward "FULLY IMPLEMENTED LAYER\nGate/up/down projections with a SiLU gate."
    note for TensorCore "EXTERNAL BASE\nTensor storage, layers, parameters and math ops come from 00.TensorCore."
    note for DataLoader "EXTERNAL SUPPLIER OF INPUT\nGives shifted token batches from 02.DatasetPipeline."
    note for Trainer "EXTERNAL OWNER OF TRAINING\nLoss, backward, the optimizer and the checkpoint schedule are in 04.TrainingLoop."
    note for TextGenerator "EXTERNAL INFERENCE CONSUMER\nTokenizes the prompt, samples the next tokens from the logits."
```

| Class | What it does | Status |
|---|---|---|
| `ModelConfig` | Centrally stores the sizes of the model: vocab, context, hidden size, layer count, attention heads, KV heads, FFN size, RoPE theta, RMS epsilon. | Fully implemented config record |
| `LlmModel` | Assembles the embedding, the repeating transformer blocks, the final norm and the LM head; runs token ids to logits; saves/loads raw parameter weights. | Fully implemented model infrastructure |
| `TransformerBlock` | One decoder block: `x + attention(norm1(x))`, then `x + ffn(norm2(x))`. | Fully implemented composition of layers |
| `CausalSelfAttention` | Causal multi-head self-attention with GQA, RoPE, a causal mask and an output projection. | Fully implemented attention infrastructure |
| `RotaryEmbedding` | A position encoding helper for Q/K vectors. | Fully implemented utility |
| `RmsNorm` | An RMS normalization layer with a trainable gamma. | Fully implemented layer |
| `SwiGLUFeedForward` | The feed-forward transformer branch through gate/up/down projections. | Fully implemented layer |
| `TensorCore` | Provides tensor, module, parameters, initializers and operations. | External dependency from `00.TensorCore` |
| `DataLoader` | Gives batches of token ids and targets for training. | External supplier of input data |
| `Trainer` | Uses the model forward pass, loss, backward and optimizer updates. | External owner of training |
| `TextGenerator` | Uses the tokenizer and the model logits for autoregressive generation. | External inference consumer |

### Simulations of the connections

| Connection | Example input | What happens | Expected result | What must not be accepted as a proof |
|---|---|---|---|---|
| `LlmModel -> ModelConfig` | `new ModelConfig { VocabSize=64, HiddenDim=16, NumLayers=1, NumHeads=2, NumKvHeads=1 }` | The constructor reads the sizes and creates the embedding, one block, the final norm and the LM head. | The modules are compatible by shape for `Forward([1,4]) -> [1,4,64]`. | One config object does not prove trained behaviour. |
| `LlmModel -> TensorCore` | A token ids tensor `[1, 2, 3, 4]` with the shape `[1,4]`. | `Embedding`, `RmsNorm`, `Linear` and `TensorOps` carry the numeric tensor flow. | The output logits tensor has the shape `[1,4,VocabSize]`. | A successful shape check does not prove useful predictions. |
| `LlmModel -> TransformerBlock` | Hidden tensor `[B=1,T=4,H=16]`. | Every configured block transforms the hidden states and keeps the same hidden shape. | The final hidden stays `[1,4,16]` before the LM head. | The presence of a block does not prove learning. |
| `TransformerBlock -> RmsNorm` | Hidden vector `[1,2,3,4]` with `eps=1e-5`. | RMS norm scales the vector through the inverse root mean square and gamma. | The shape does not change; the RMS is about 1 when gamma is initialized as ones. | Normalization is math infrastructure, not semantic reasoning. |
| `TransformerBlock -> CausalSelfAttention` | Normalized hidden `[1,4,16]`. | Attention creates Q/K/V, applies RoPE and the causal mask, then returns the projected hidden. | The shape stays `[1,4,16]`; future tokens are masked. | A causal mask by itself does not prove language quality. |
| `TransformerBlock -> SwiGLUFeedForward` | Attention-updated hidden `[1,4,16]`. | The second norm feeds the tensor into the gate/up/down projection path. | The shape returns to `[1,4,16]` for the residual add. | Deterministic matrix math is not a trainable product unit by itself. |
| `CausalSelfAttention -> RotaryEmbedding` | Q/K tensors `[1,2,4,8]`, `seq=4`. | RoPE builds cos/sin `[4,4]` and rotates paired vector halves. | The norm of every vector is kept after the rotation. | A position rotation does not prove that the model understands positions after training. |
| `CausalSelfAttention -> TensorCore` | Q/K/V tensors after the projection. | Tensor ops transpose K, matmul scores, scale, mask, softmax, matmul V, reshape. | Attention output `[B,heads,T,headDim]`, then combined `[B,T,H]`. | A smoke run without a check of mask/shape does not replace layer tests. |
| `SwiGLUFeedForward -> TensorCore` | Hidden `[1,4,16]`. | `gate_proj` goes through SiLU, `up_proj` stays linear, both tensors are multiplied, then comes `down_proj`. | Output hidden `[1,4,16]`. | A feed-forward activation is not product reasoning. |
| `RmsNorm -> TensorCore` | Tensor `[..., dim]` and parameter `gamma[dim]`. | pow, mean, add epsilon, rsqrt, broadcast multiply are used. | A normalized tensor with the original shape. | A JSON report does not replace numeric checks for shape and RMS behavior. |
| `DataLoader -> LlmModel` | `DataLoader.NextBatch()` returns `long[,] inputs` and `long[,] targets`. | `Trainer` flattens the inputs and converts them into a float token-id tensor `[B,T]`. | The model receives the batch/seq shape that `Forward` expects. | Prepared data does not prove that the model learned. |
| `Trainer -> LlmModel` | `TrainAsync(model, optimizer, loader)`. | The trainer calls `model.Forward`, computes the cross entropy, backpropagates, clips gradients, makes an optimizer step. | The model parameters can be updated through `04.TrainingLoop`. | The existence of a model file without training evidence does not make the model trained. |
| `TextGenerator -> LlmModel` | Prompt `"hi"`, encoded ids `[104,105]`. | The generator calls `Forward([1,T])`, takes the last logits, samples the next token. | Text generation receives logits from the model and decoding from the tokenizer. | A string from random/untrained weights does not prove reasoning quality. |

## 1. A human scheme of the flow

```mermaid
flowchart TD
    A["The tokenizer or the dataset gives token ids\nExample: [1,2,3,4] with the shape [1,4]"]
    B["The embedding turns token ids into hidden vectors\nShape becomes [batch, seq, hidden]"]
    C{"Are there configured transformer blocks left?"}
    D["One decoder block is launched\nRMS norm, causal attention, residual, RMS norm, SwiGLU, residual"]
    E["The final RMS norm stabilizes the hidden states"]
    F["The LM head projects the hidden dimension into the vocabulary dimension"]
    G["Logits [batch, seq, vocab] are returned\nTraining uses them for the loss; inference samples from them"]

    A --> B --> C
    C -->|"yes: a block is left"| D --> C
    C -->|"no: all blocks are passed"| E --> F --> G
```

Simulations of the branches:

| Branch of the decision | Example input | Expected result | What must not be accepted |
|---|---|---|---|
| Blocks are still left | `NumLayers=1`, after embedding `[1,4,16]`. | One `TransformerBlock.Forward` is launched and returns `[1,4,16]`. | One forward pass must not be considered training evidence. |
| No more blocks | After the last configured block. | The final norm and the LM head create `[1,4,VocabSize]`. | The logits shape must not be considered a proof of useful language behavior. |

## 2. Algorithms without code in plain language

### Algorithm A: `ModelConfig`

An analogy: this is the drawing of the model. It does not build the house itself but says how many floors, rooms and utilities it has.

Where the logic is: `03.TransformerModel/Config/ModelConfig.cs:7`.

The signature and the data:

```csharp
public record ModelConfig

An example of the input DTO:
ModelConfig {
    VocabSize = 64,
    ContextLen = 8,
    HiddenDim = 16,
    NumLayers = 1,
    NumHeads = 2,
    NumKvHeads = 1,
    FfnHiddenDim = 32,
    RopeTheta = 10000f,
    RmsNormEps = 1e-5f
}

The output result:
HeadDim = HiddenDim / NumHeads = 8
KvGroupSize = NumHeads / NumKvHeads = 2
```

The current behaviour:

1. Stores the architecture hyperparameters with defaults.
2. Computes `HeadDim` from the hidden dimension and the query head count.
3. Computes `KvGroupSize` for grouped-query attention.
4. Gives the preset `Small` for a smaller model.

Branches and limits:

- If the caller sets incompatible dimensions, the record does not actively check divisibility; the consumers assume compatible values.
- It does not store trained weights, the tokenizer vocabulary or dataset pointers.

Status: a fully implemented config record.

### Algorithm B: `LlmModel.LlmModel(ModelConfig cfg)`

An analogy: this is the assembly stage. It puts the input table, the repeating processing stations, the final stabilizer and the output board in the right order.

Where the logic is: `03.TransformerModel/LlmModel.cs:23`.

The signature and the data:

```csharp
public LlmModel(ModelConfig cfg)

An example of the input DTO:
cfg = ModelConfig { VocabSize=64, HiddenDim=16, NumLayers=1, NumHeads=2, NumKvHeads=1 }

The output result:
new LlmModel with registered modules:
token_embedding, block_0, final_norm, lm_head
```

The current behaviour:

1. Saves the config in `_cfg`.
2. Creates the token embedding from `VocabSize` into `HiddenDim`.
3. Creates `NumLayers` transformer blocks.
4. Creates the final `RmsNorm`.
5. Creates `Linear(HiddenDim, VocabSize, useBias:false)` as the LM head.
6. Registers all modules, so that `Parameters()` finds them for save/load/training.

Branches and limits:

- More layers in the config mean more instances of `TransformerBlock`.
- The constructor initializes the architecture and the parameters; it does not train them and does not load a checkpoint automatically.

Status: fully implemented model construction infrastructure.

### Algorithm C: `LlmModel.Forward(Tensor tokenIds)`

An analogy: a sentence enters as ticket numbers; the model leads them through a row of machines and returns a board with scores of which token can be the next one in every position.

Where the logic is: `03.TransformerModel/LlmModel.cs:42`.

The signature and the data:

```csharp
public Tensor Forward(Tensor tokenIds)

Input:
tokenIds = Tensor(float[] { 1, 2, 3, 4 }, TensorShape(1, 4))

Output:
Tensor logits with shape [1, 4, VocabSize]
```

The current behaviour:

1. Turns token ids into hidden vectors through `_tokenEmbedding.Forward`.
2. Launches every configured `TransformerBlock` in order.
3. Applies `_finalNorm`.
4. Applies `_lmHead` to project the hidden dimension into the vocabulary size.
5. Returns the logits.

Branches and limits:

- If `NumLayers=1`, one block is launched; if `NumLayers=4`, four blocks are launched.
- The method assumes that `tokenIds` contains valid token ids; out-of-vocabulary behavior belongs to the tokenizer/data validation and not to this method.
- It does not compute the loss, does not sample text and does not update the weights.

Status: a fully implemented forward primitive for inference/training.

### Algorithm D: `LlmModel.ForwardHidden(Tensor tokenIds)`

An analogy: this path stops before the final board and returns the internal notes of the model after reading the tokens.

Where the logic is: `03.TransformerModel/LlmModel.cs:52`.

The signature and the data:

```csharp
public Tensor ForwardHidden(Tensor tokenIds)

Input:
tokenIds = Tensor(float[] { 5, 6 }, TensorShape(1, 2))

Output:
Tensor hidden with shape [1, 2, HiddenDim]
```

The current behaviour:

1. Launches the token embedding.
2. Launches all transformer blocks.
3. Applies the final norm.
4. Returns the hidden states without the LM head projection.

Branches and limits:

- Useful for embedding-like consumers.
- Does not return token probabilities and does not perform pooling by itself.

Status: a fully implemented hidden-state primitive.

### Algorithm E: `TransformerBlock.Forward(Tensor x)`

An analogy: one transformer block is like a two-stage editor. First it checks which past tokens may be looked at, then it rewrites the internal features of every token.

Where the logic is: `03.TransformerModel/TransformerBlock.cs:35`.

The signature and the data:

```csharp
public Tensor Forward(Tensor x)

Input:
x = Tensor shape [batch, seq, HiddenDim], example [1,4,16]

Output:
Tensor shape [batch, seq, HiddenDim], same shape as input
```

The current behaviour:

1. Applies `_norm1`.
2. Launches `_attn.Forward` on the normalized hidden states.
3. Adds the attention output back to the original `x` as a residual.
4. Applies `_norm2`.
5. Launches `_ffn.Forward`.
6. Adds the feed-forward output back as the second residual.

Branches and limits:

- There is no semantic branch selection here; this is fixed transformer math.
- It keeps the shape but changes the values.
- It exposes `Attention` for `LoraApplicator`; this does not mean that LoRA is applied by default.

Status: fully implemented transformer block infrastructure.

### Algorithm F: `CausalSelfAttention.Forward(Tensor x)`

An analogy: every token asks questions of the previous tokens, but a curtain does not let it see the future.

Where the logic is: `03.TransformerModel/Layers/CausalSelfAttention.cs:38`.

The signature and the data:

```csharp
public Tensor Forward(Tensor x)

Input:
x = Tensor shape [batch, seq, HiddenDim], example [1,4,16]

Output:
Tensor shape [batch, seq, HiddenDim]
```

The current behaviour:

1. Reads batch, sequence length, number of query heads, number of KV heads and head dimension.
2. Projects `x` into Q, K, V through bias-free linear layers.
3. Reshapes Q into `[B, NumHeads, T, HeadDim]`.
4. Reshapes K/V into `[B, NumKvHeads, T, HeadDim]`.
5. Computes RoPE cos/sin frequencies for sequence length.
6. Applies RoPE to Q and K.
7. If `NumKvHeads < NumHeads`, repeats the K/V heads by `KvGroupSize`.
8. Computes scaled dot-product attention with causal mask.
9. Reshapes attention output back to `[B,T,H]`.
10. Applies output projection.

Branches and limits:

- The GQA branch: when `NumKvHeads < NumHeads`, K/V are repeated; when equal, no repeat is needed.
- The causal mask branch: future positions receive `NegativeInfinity` before softmax.
- There is no KV cache here; generation currently calls full forward for supplied ids.

Status: fully implemented attention layer infrastructure.

### Algorithm G: `CausalSelfAttention.ScaledDotProduct(Tensor q, Tensor k, Tensor v, int seq)`

An analogy: this is a table of scores: every token receives a score of how much it should listen to every permitted token.

Where the logic is: `03.TransformerModel/Layers/CausalSelfAttention.cs:75`.

The signature and the data:

```csharp
private static Tensor ScaledDotProduct(Tensor q, Tensor k, Tensor v, int seq)

Input:
q/k/v = Tensor shape [B, heads, T, HeadDim], seq = T

Output:
Tensor shape [B, heads, T, HeadDim]
```

The current behaviour:

1. Computes the scale as `sqrt(HeadDim)`.
2. Transposes K on the last two axes.
3. Computes `scores = Q @ K^T / sqrt(HeadDim)`.
4. Creates the lower-triangle mask.
5. Replaces future scores with negative infinity.
6. Applies softmax over key positions.
7. Multiplies weights by V.

Branches and limits:

- All future-token positions are blocked before softmax.
- The attention weights are not returned outside.

Status: fully implemented private attention math.

### Algorithm H: `RotaryEmbedding.GetFrequencies(int seqLen)` and `RotaryEmbedding.Apply(...)`

An analogy: RoPE is like clock hands on token vectors: the position changes the angle and not the length of the vector.

Where the logic is: `03.TransformerModel/Layers/RotaryEmbedding.cs:21` and `03.TransformerModel/Layers/RotaryEmbedding.cs:43`.

The signature and the data:

```csharp
public (Tensor cos, Tensor sin) GetFrequencies(int seqLen)
public static Tensor Apply(Tensor x, Tensor cos, Tensor sin)

Input:
seqLen = 4, dim = 8
x = Tensor shape [batch, heads, seq, dim]

Output:
cos/sin shape [seqLen, dim/2]
rotated tensor with the same shape as x
```

The current behaviour:

1. Builds the frequencies `1 / theta^(2i/dim)` for every dimension pair.
2. Builds the positions `0..seqLen-1`.
3. Computes outer product positions by frequencies.
4. Returns the cos and sin tables.
5. `Apply` splits each vector into two halves and rotates each pair with `(x1*c - x2*s, x1*s + x2*c)`.

Branches and limits:

- Assumes even head dimension.
- It preserves the vector norm but does not learn position embeddings.

Status: a fully implemented position utility.

### Algorithm I: `RmsNorm.Forward(Tensor x)`

An analogy: RMS norm brings every hidden vector to a comparable loudness before the next layer listens to it.

Where the logic is: `03.TransformerModel/Layers/RmsNorm.cs:23`.

The signature and the data:

```csharp
public Tensor Forward(Tensor x)

Input:
x = Tensor shape [..., dim], example [1,1,4] with values [1,2,3,4]

Output:
Tensor with same shape, scaled by 1/sqrt(mean(x^2)+eps) and gamma
```

The current behaviour:

1. Squares `x`.
2. Computes mean over the last axis.
3. Adds epsilon.
4. Computes reciprocal square root.
5. Broadcast-multiplies original `x` by RMS scale.
6. Broadcast-multiplies by learnable `gamma`.

Branches and limits:

- A zero input does not throw, because epsilon prevents division by zero.
- It does not subtract the mean, unlike the classic LayerNorm.

Status: a fully implemented normalization layer.

### Algorithm J: `SwiGLUFeedForward.Forward(Tensor x)`

An analogy: this is a controlled expansion: one projection offers information, another projection smoothly opens or closes the gate.

Where the logic is: `03.TransformerModel/Layers/SwiGLUFeedForward.cs:32`.

The signature and the data:

```csharp
public Tensor Forward(Tensor x)

Input:
x = Tensor shape [batch, seq, HiddenDim], example [1,4,16]

Output:
Tensor shape [batch, seq, HiddenDim]
```

The current behaviour:

1. Sends `x` through `_gateProj`.
2. Applies SiLU to the gate path.
3. Sends `x` through `_upProj`.
4. Elementwise-multiplies gate and up tensors.
5. Sends the result through `_downProj` back to hidden dimension.

Branches and limits:

- Fixed feed-forward math; there is no routing or skill selection here.
- Trainable weights exist in the linear layers, but this method does not train them.

Status: a fully implemented feed-forward layer.

### Algorithm K: `LlmModel.SaveCheckpoint(string path)` and `LoadCheckpoint(string path)`

An analogy: a checkpoint save is a snapshot of all tuning knobs in the machine. Loading puts these knobs back but does not prove that they were trained well.

Where the logic is: `03.TransformerModel/LlmModel.cs:61` and `03.TransformerModel/LlmModel.cs:68`.

The signature and the data:

```csharp
public void SaveCheckpoint(string path)
public void LoadCheckpoint(string path)

Input:
path = "checkpoints/ckpt_000100.bin"

Output:
SaveCheckpoint writes binary float weights.
LoadCheckpoint mutates current Parameters() from that file.
```

The current behaviour:

1. Save writes to `path + ".tmp"`.
2. Save serializes parameter count, each parameter rank, dimensions, and float data.
3. Save atomically moves `.tmp` to final path.
4. Load reads parameters in the same order.
5. Load writes read float values into current parameter tensors.

Branches and limits:

- Load reads up to `Math.Min(fileCount, currentParameterCount)`; it does not reject mismatched architectures explicitly.
- Checkpoint presence is only persistence evidence, not training quality evidence.

Status: checkpoint persistence is implemented; the limit on an architecture mismatch is stated honestly.

## 3. Important code references

### Assembling the model and registering the modules

Reference: `03.TransformerModel/LlmModel.cs:23-38`.

> Why it matters: `Parameters()` and the checkpoint save/load depend on the registration of modules. Without the registration training or serialization could silently skip weights.
> Input: `ModelConfig`.
> Output: the graph of the model with the embedding, N blocks, the final norm and the LM head.
> Which branch is proven: `NumLayers` controls the number of registered blocks.
> What this does not prove: that the weights are trained or useful.

```csharp
_tokenEmbedding = new Embedding(cfg.VocabSize, cfg.HiddenDim);
_blocks = Enumerable.Range(0, cfg.NumLayers)
    .Select(_ => new TransformerBlock(cfg))
    .ToList();
_finalNorm = new RmsNorm(cfg.HiddenDim, cfg.RmsNormEps);
_lmHead    = new Linear(cfg.HiddenDim, cfg.VocabSize, useBias: false);
```

### The `Forward` path from ids to logits

Reference: `03.TransformerModel/LlmModel.cs:41-49`.

> Why it matters: this is the central contract for training and inference. Both `Trainer` and `TextGenerator` can look at the model as `tokenIds -> logits`.
> Input: `Tensor [B,T]`, for example `[1,4]`.
> Output: `Tensor [B,T,VocabSize]`.
> Which branch is proven: all configured blocks are launched one after another.
> What this does not prove: loss reduction, model quality or domain capability.

```csharp
var x = _tokenEmbedding.Forward(tokenIds);
foreach (var block in _blocks)
    x = block.Forward(x);
x = _finalNorm.Forward(x);
return _lmHead.Forward(x);
```

### The residual block of the transformer

Reference: `03.TransformerModel/TransformerBlock.cs:35-40`.

> Why it matters: the residual shape-preserving contract makes it safe to stack many blocks.
> Input: the hidden state `[B,T,H]`.
> Output: the hidden state `[B,T,H]`.
> Which branch is proven: the attention branch is launched before the feed-forward branch.
> What this does not prove: semantic reasoning; this is deterministic tensor math until trained weights carry a signal.

```csharp
x = TensorOps.Add(x, _attn.Forward(_norm1.Forward(x)));
x = TensorOps.Add(x, _ffn.Forward(_norm2.Forward(x)));
return x;
```

### Causal attention with GQA and RoPE

Reference: `03.TransformerModel/Layers/CausalSelfAttention.cs:46-70`.

> Why it matters: this is the main token-to-token information path. It proves that the Q/K/V projections, RoPE, the optional GQA expansion and the output projection are connected in the current code.
> Input: the hidden state `[B,T,H]`.
> Output: the hidden state `[B,T,H]`.
> Which branch is proven: if `NumKvHeads < NumHeads`, the K/V heads are repeated.
> What this does not prove: KV caching or high-quality generation; a cache path is not documented here.

```csharp
var q = Reshape4D(_qProj.Forward(x), batch, seq, h,  hd);
var k = Reshape4D(_kProj.Forward(x), batch, seq, kv, hd);
var v = Reshape4D(_vProj.Forward(x), batch, seq, kv, hd);

var (cos, sin) = _rope.GetFrequencies(seq);
q = RotaryEmbedding.Apply(q, cos, sin);
k = RotaryEmbedding.Apply(k, cos, sin);

if (kv < h)
{
    int g = _cfg.KvGroupSize;
    k = TensorOps.RepeatInterleave(k, g, dim: 1);
    v = TensorOps.RepeatInterleave(v, g, dim: 1);
}
```

### The causal mask blocks access to future tokens

Reference: `03.TransformerModel/Layers/CausalSelfAttention.cs:84-90` and `03.TransformerModel/Layers/CausalSelfAttention.cs:100-112`.

> Why it matters: decoder-only language modeling must not let position `i` see token `j > i` during training/inference. The code sets the future scores to negative infinity before softmax.
> Input: the scores `[B,heads,T,T]` and the lower-triangle mask `[T,T]`.
> Output: the attention weights, where future positions have zero probability after softmax.
> Which branch is proven: `tril == 0` blocks a future position.
> What this does not prove: a runtime e2e no-leakage test across all model consumers.

```csharp
var tril = TensorOps.Tril(seq);
scores = ApplyCausalMask(scores, tril, seq);
var weights = TensorOps.Softmax(scores, dim: -1);
return TensorOps.MatMul(weights, v);
```

### Rotation of vectors through RoPE

Reference: `03.TransformerModel/Layers/RotaryEmbedding.cs:59-68`.

> Why it matters: position information enters Q/K through the rotation of vector halves and not through a separate learned position table.
> Input: one vector pair `(x1, x2)` with the cos/sin for the token position.
> Output: a rotated pair with the same tensor shape.
> Which branch is proven: every position `t` uses `cos[t]` and `sin[t]`.
> What this does not prove: trained positional understanding; this is only an encoding mechanism.

```csharp
float x1 = x.Data[baseOff + i];
float x2 = x.Data[baseOff + half + i];
float c  = cos.Data[t * half + i];
float s  = sin.Data[t * half + i];
data[baseOff + i]        = x1 * c - x2 * s;
data[baseOff + half + i] = x1 * s + x2 * c;
```

### The RMS normalization layer

Reference: `03.TransformerModel/Layers/RmsNorm.cs:23-33`.

> Why it matters: normalization stabilizes the hidden states before attention and feed-forward operations. The epsilon branch prevents division by zero.
> Input: the tensor `[..., dim]`.
> Output: the same shape, scaled by RMS and gamma.
> Which branch is proven: gamma is applied after the RMS scaling.
> What this does not prove: a learned capability; gamma starts as ones and changes only through training.

```csharp
var sq   = TensorOps.Pow(x, 2f);
var mean = TensorOps.Mean(sq, axis: -1, keepDims: true);
var rms  = TensorOps.RSqrt(TensorOps.AddScalar(mean, _eps));
var normalized = MultiplyBroadcast(x, rms);
return MultiplyGamma(normalized, _gamma.Value);
```

### The boundary of the training consumer

Reference: `04.TrainingLoop/Trainer.cs:44-57`.

> Why it matters: this proves that the ownership of training is outside `03.TransformerModel`. The model provides logits and parameters; `Trainer` owns the batch conversion, the loss, the backward scaling and the optimizer loop.
> Input: `(long[,] inputs, long[,] targets)` from `DataLoader`.
> Output: gradients on model parameters after `BackwardLoss`.
> Which branch is proven: training uses `model.Forward(inputTensor)`.
> What this does not prove: that a successful training run was executed for D1E.

```csharp
var (inputIds2d, targetIds2d) = loader.NextBatch();
var inputTensor  = ToTensor(flatInput, _cfg.BatchSize, _cfg.SeqLen);
var logits = model.Forward(inputTensor);
float loss = CrossEntropyLoss(logits, flatTarget) / _cfg.GradAccumSteps;
BackwardLoss(logits, flatTarget, 1f / (_cfg.GradAccumSteps * _cfg.BatchSize * _cfg.SeqLen));
```

### The boundary of the inference consumer

Reference: `09.Inference/TextGenerator.cs:28-55`.

> Why it matters: this proves that text generation is a consumer of the model logits and not a part of the model itself. Tokenization and sampling live outside `03.TransformerModel`.
> Input: a prompt string.
> Output: a decoded generated string.
> Which branch is proven: prefill uses the full prompt; decode feeds one sampled token at a time.
> What this does not prove: the quality of generated text, because it depends on trained weights and sampler behavior.

```csharp
var inputIds  = _tokenizer.Encode(prompt);
var prefillTensor = IdsToTensor(inputIds);
var prefillLogits = _model.Forward(prefillTensor);
int nextToken  = Sampler.Sample(lastLogits, temperature, topK, topP);
```

## 4. The link with test, e2e and QA

The source of tests was read for this document: `Tests/TransformerModelTests.cs`.

| Evidence | Lines | What it checks | Honest gap |
|---|---:|---|---|
| `RmsNorm_OutputShape_Unchanged` | `Tests/TransformerModelTests.cs:28-39` | `RmsNorm` keeps the shape. | Does not prove gradient correctness. |
| `RmsNorm_ZeroInput_DoesNotThrow` | `Tests/TransformerModelTests.cs:41-49` | A zero input is safe because of epsilon. | Does not check the exact all-zero output value. |
| `RmsNorm_NormalisesEachVector_ApproximatelyToUnitRms` | `Tests/TransformerModelTests.cs:51-63` | RMS is about 1 when gamma is ones. | Does not cover trained gamma changes. |
| `RotaryEmbedding_GetFrequencies_OutputShape` | `Tests/TransformerModelTests.cs:69-78` | cos/sin shape `[seqLen, dim/2]`. | Does not check all frequency values. |
| `RotaryEmbedding_Apply_PreservesNorm` | `Tests/TransformerModelTests.cs:80-97` | RoPE rotation preserves norm. | Does not test many dimensions/sequences. |
| `LlmModel_Forward_OutputShape_IsBatchSeqVocab` | `Tests/TransformerModelTests.cs:103-112` | `Forward` returns `[B,T,Vocab]`. | Shape only; not prediction quality. |
| `LlmModel_ForwardHidden_OutputShape_IsBatchSeqHidden` | `Tests/TransformerModelTests.cs:114-123` | Hidden states return `[B,T,H]`. | Shape only. |
| `LlmModel_Forward_NaNFree` | `Tests/TransformerModelTests.cs:125-134` | Forward logits contain no NaN for a tiny input. | Does not prove numerical stability on large configs. |
| `LlmModel_SaveAndLoad_RoundTrip` | `Tests/TransformerModelTests.cs:136-158` | Checkpoint round-trip restores output values. | Does not reject a mismatched architecture checkpoint. |
| `LlmModel_SaveCheckpoint_NoTmpFileLeftBehind` | `Tests/TransformerModelTests.cs:160-170` | Atomic temp file cleanup after save. | Does not test a crash during move. |
| `TransformerBlock_Forward_OutputShape_Unchanged` | `Tests/TransformerModelTests.cs:177-187` | Block preserves hidden shape. | Does not isolate causal mask correctness. |
| `ModelConfig_HeadDim_IsHiddenOverHeads` | `Tests/TransformerModelTests.cs:193-198` | Derived head dimension. | Does not validate invalid divisibility. |
| `ModelConfig_KvGroupSize_IsHeadsOverKvHeads` | `Tests/TransformerModelTests.cs:200-205` | GQA group size. | Does not validate invalid head ratios. |

Future QA work order gaps:

- Add direct unit coverage for the `CausalSelfAttention` future-token masking behavior and not only for the shape.
- Add direct unit coverage for the GQA repeat branch (`NumKvHeads < NumHeads`) and the no-repeat branch (`NumKvHeads == NumHeads`).
- Add checkpoint compatibility validation for a mismatched config/shape.
- Add training-run evidence in the documents of `04.TrainingLoop`; D1E intentionally does not launch training.
- Add inference quality/e2e prompt evidence in the documents of `09.Inference`; D1E documents only the model boundary.

## 5. The link with the neighbouring projects

| Neighbouring project | Link | Current boundary |
|---|---|---|
| `00.TensorCore` | `03.TransformerModel` depends on tensor storage, layers, parameters and operations. | Only the math/autograd/layer substrate. |
| `01.Tokenizer` | `TextGenerator` encodes prompt strings into integer token ids before calling `LlmModel`. | Tokenization is deterministic text infrastructure, not model reasoning. |
| `02.DatasetPipeline` | `DataLoader.NextBatch()` gives `inputs` and `targets`; `Trainer` converts inputs to `Tensor [B,T]`. | Prepared batches are not evidence of learning. |
| `04.TrainingLoop` | Owns the loss, backward, gradient clipping, the optimizer step and the checkpoint schedule. | Training lives outside `03.TransformerModel`. |
| `09.Inference` | Calls `LlmModel.Forward`, extracts last logits, samples tokens and decodes text. | Generation quality requires trained weights and runtime evidence. |

## 6. Checks against false readiness

The following must not be accepted as evidence of D1E completeness or product completion:

- The class `LlmModel` exists, so the product can reason. Wrong: a class is architecture infrastructure.
- `Forward` returns `[B,T,Vocab]`, so the model learned. Wrong: the shape is necessary but not sufficient.
- A JSON report, static grep, smoke test or generated documentation says "passed". Wrong: runtime/training evidence must correspond to the claim.
- The tokenizer or the dataset produced ids. Wrong: prepared data is not model learning.
- A checkpoint file exists. Wrong: a checkpoint can contain random or poor weights if there is no training evidence.
- Deterministic tensor primitives hidden as trainable product units. Wrong: math layers become trained only through parameters and optimizer updates, while product behavior has to be checked at the product boundary.
- Generated text appears. Wrong: random/untrained weights can also generate strings; quality requires a trained checkpoint plus e2e evaluation.

What is needed for stronger claims:

- Training claim: evidence of an actual `04.TrainingLoop` run with loss/step/checkpoint and a reload probe.
- Inference claim: `09.Inference` runtime prompt evidence with a loaded checkpoint.
- Product reasoning claim: domain task evidence and not only logits or sampler output.

## 7. The table of the implementation status

| Component | File | Status | What really works now |
|---|---|---|---|
| `ModelConfig` | `03.TransformerModel/Config/ModelConfig.cs` | Fully implemented config | Defaults, `Small`, `HeadDim`, `KvGroupSize`; there is no active validation for incompatible dimensions. |
| `LlmModel` | `03.TransformerModel/LlmModel.cs` | Fully implemented model infrastructure | Constructs embedding/blocks/final norm/lm head, `Forward`, `ForwardHidden`, binary checkpoint save/load. Does not train itself. |
| `TransformerBlock` | `03.TransformerModel/TransformerBlock.cs` | Fully implemented layer composition | Pre-norm attention residual plus pre-norm SwiGLU residual; exposes `Attention` for LoRA consumers. |
| `CausalSelfAttention` | `03.TransformerModel/Layers/CausalSelfAttention.cs` | Fully implemented attention infrastructure | Q/K/V projection, RoPE, GQA repeat branch, causal mask, softmax, output projection; a KV cache is not documented here. |
| `RotaryEmbedding` | `03.TransformerModel/Layers/RotaryEmbedding.cs` | Fully implemented utility | Frequency tables and vector rotation for Q/K; assumes even head dimension. |
| `RmsNorm` | `03.TransformerModel/Layers/RmsNorm.cs` | Fully implemented layer | RMS normalization with learnable gamma and epsilon. |
| `SwiGLUFeedForward` | `03.TransformerModel/Layers/SwiGLUFeedForward.cs` | Fully implemented layer | Gate/up/down projection path with SiLU and elementwise multiply. |
| `Trainer` consumer boundary | `04.TrainingLoop/Trainer.cs` | External consumer documented | Calls `model.Forward`, computes loss/backward/optimizer. Training evidence belongs to D04, not D1E. |
| `TextGenerator` consumer boundary | `09.Inference/TextGenerator.cs` | External consumer documented | Encodes prompt, calls `model.Forward`, samples logits, decodes output. Inference evidence belongs to D09, not D1E. |
