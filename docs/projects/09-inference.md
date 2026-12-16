# 09.Inference - implementation documentation

RP01.01C adds `TextGenerator.GenerateDetailed` on top of the same `GenerateCore`, prefill/decode, sampler and disposable request-local KV cache. The receipt contains the actual counts from the IDs, the stop and the measured kernel time; the counts are not restored from the decoded text. The detailed path receives a request-local tokenizer through the existing `BpeTokenizer.ValidateAndLoadCanonicalArtifact` before encode/forward/decode: the canonical contiguous vocabulary and the merge history are checked with fixed byte/vocabulary budgets and cancellation. Then the prompt/generated IDs are checked against the model/tokenizer vocabulary before decode. The nullable verified EOS is switched off for the current CodeDocumentation manifest, therefore the stop is `LENGTH_LIMIT`. The old `Generate` signatures and their heuristic EOS are kept. This is engineering wiring, the scientific quality is `NOT_MEASURED`.

Status: D1H documented - sub-agent pass pending parent review; in plain words: the document D1H is written and waits for the parent's check.

`09.Inference` is the runtime infrastructure of text generation. It takes a prompt, turns it into token ids through `BpeTokenizer`, runs the ids through `LlmModel`, chooses the next token through `Sampler` and decodes the new ids back into a string. This is not a proof of the model quality, not a trained domain skill and not semantic reasoning by itself: the quality of the answer depends on the weights `LlmModel`, the tokenizer vocab and real runtime/training evidence.

It is important not to miss the boundary: `TextGenerator.Generate` creates one request-local `KvCache` after the preflight and passes it into `LlmModel.ForwardWithCache` for the prefill and every decode step. This is runtime wiring of the cache and not by itself a proof of benchmark quality or product readiness.

## 1. A simple UML scheme

```mermaid
classDiagram
    class TextGenerator {
        -LlmModel _model
        -BpeTokenizer _tokenizer
        +Generate(string prompt, int maxNewTokens, float temperature, int topK, float topP) string
        +Generate(string prompt, int maxNewTokens, float temperature, int topK, float topP, CancellationToken cancellationToken) string
        +Generate(string prompt, int maxNewTokens, float temperature, int topK, float topP, int seed, CancellationToken cancellationToken) string
        -IdsToTensor(IEnumerable~int~ ids) Tensor
        -ExtractLastLogits(Tensor logits, int seqLen, int vocabSize) Tensor
    }

    class Sampler {
        +Sample(Tensor logits, float temperature, int topK, float topP) int
        -TopKFilter(Tensor logits, int k) Tensor
        -TopPFilter(Tensor logits, float p) Tensor
        -MultinomialSample(Tensor probs) int
    }

    class KvCache {
        +SeqLen int
        +Update(int layer, Tensor newK, Tensor newV) Tuple~Tensor,Tensor~
        +Clear() void
        +Dispose() void
    }

    class BpeTokenizer {
        +Encode(string text) List~int~
        +Decode(List~int~ ids) string
        +EosToken int
    }

    class LlmModel {
        +ForwardWithCache(Tensor inputIds, ITransformerKvCache cache, CancellationToken cancellationToken) Tensor
    }

    class Tensor
    class TensorOps {
        +Argmax(Tensor logits) int
        +Scale(Tensor x, float factor) Tensor
        +Softmax(Tensor x, int dim) Tensor
        +SortDescending(Tensor x) Tuple~Tensor,Tensor~
        +CumSum(Tensor x, int dim) Tensor
        +Concat(Tensor a, Tensor b, int axis) Tensor
    }

    TextGenerator --> BpeTokenizer : encodes the prompt and decodes the new ids
    TextGenerator --> LlmModel : calls ForwardWithCache for logits
    TextGenerator --> Sampler : chooses the next token from the last logits
    TextGenerator --> Tensor : builds Tensor [1, seqLen]
    Sampler --> TensorOps : argmax/scale/softmax/sort/cumsum
    KvCache --> TensorOps : concat K/V along the seq axis
    LlmModel --> Tensor : returns logits [1, T, vocab]
```

The links of the project are confirmed by `09.Inference/Inference.csproj:9-16`: the project depends on `00.TensorCore`, `01.Tokenizer` and `03.TransformerModel`. So `09.Inference` is on the runtime boundary on top of the mathematical infrastructure, the tokenizer and the transformer model.

## 2. Simulations of the connections and the expected results

| Connection | Example input | What happens now | Expected result | What must not be accepted as a proof |
|---|---|---|---|---|
| `TextGenerator` -> `BpeTokenizer.Encode` | `prompt = "hello"` | `Generate` calls `_tokenizer.Encode(prompt)` for the prefill; `generated` contains only sampled output ids. | The prompt ids become the input of the prefill. | It must not be claimed that the tokenizer understood the meaning of the prompt; this is deterministic text-to-id infrastructure. |
| `TextGenerator` -> `LlmModel.ForwardWithCache` at the prefill | `inputIds = [10, 20, 30]` | `IdsToTensor` builds `Tensor [1, 3]`, the request-local cache and the model return the logits `[1, 3, vocab]`. | The last position of the logits becomes the input of the sampler. | The fact of `ForwardWithCache` by itself does not prove the quality of the model or that it is trained. |
| `TextGenerator` -> sampler | `lastLogits = Tensor [vocab]`, `temperature = 0` | The sampler takes the greedy branch and returns `Argmax` without consuming the RNG. | A token id in the range of the vocab is returned. | A greedy token is not semantic reasoning and is not trainable product evidence. |
| `TextGenerator` decode loop | `maxNewTokens = 3`, the first token is not EOS | Every following step runs only the last token through `_model.ForwardWithCache` with the same request-local `KvCache`. | Up to 3 new ids are added to the list, or fewer on EOS. | Cache wiring does not prove benchmark performance or the quality of generation. |
| `Sampler` -> `TensorOps` top-k | `topK = 1`, logits with the maximum on id 2 | `TopKFilter` leaves only the best token and softmax. | `MultinomialSample` practically/deterministically returns id 2. | A top-k filter must not be passed off as a trainable unit or model quality. |
| `Sampler` -> `TensorOps` top-p | `topP = 0.01`, one logit is much higher than the others | `TopPFilter` sorts the logits, computes the cumulative probability and leaves the nucleus. | The most probable token stays; the result in the test is id 4. | This must not be considered evidence of understanding text; this is a filter of probabilities. |
| `KvCache.Update` -> `TensorOps.Concat` | two K/V with the shape `[1, 2, 1, 8]` | The first slice is copied, the second is concatenated along axis 2. | the shape of the cached keys receives the seq dimension 2, `SeqLen = 2` for layer 0. | This does not prove the benchmark performance of TextGenerator or the absence of a production memory leak. |
| `KvCache.Clear` / `Dispose` | the cache after several updates | All layer slots are cleared, `SeqLen` becomes 0. | A new generation run can start without the old cache state. | Clearing the cache does not prove the absence of a memory leak in a production runtime. |

## 3. Algorithms without code in plain language

### Algorithm A: `TextGenerator.Generate`

Where it is: the public overloads `TextGenerator.Generate` and the private `GenerateCore` in `09.Inference/TextGenerator.cs`.

The signatures of the public API:

- `public string Generate(string prompt, int maxNewTokens = 200, float temperature = 0.8f, int topK = 50, float topP = 0.95f)`.
- `public string Generate(string prompt, int maxNewTokens, float temperature, int topK, float topP, CancellationToken cancellationToken)`.
- `public string Generate(string prompt, int maxNewTokens, float temperature, int topK, float topP, int seed, CancellationToken cancellationToken)` — stochastic-sampling replay for this one request when the .NET/runtime implementation, model/checkpoint, tokenizer, prompt and sampling parameters are unchanged.

Replay scope: this is not durable replay across .NET major versions, and it does not persist provenance or model state.

Inputs:
- `prompt`: the original text of the user.
- `maxNewTokens`: the upper limit of new tokens; `maxNewTokens = 0` returns an empty string before the cache is created and before the model forward.
- `temperature`: `<= 0` switches on the greedy branch in `Sampler`.
- `topK`: if `> 0`, has priority over `topP`.
- `topP`: applied only when `topK <= 0` and `topP < 1.0f`.

Output: `string`, the decoded string of only the new tokens, the prompt is not included in the return.

The current behaviour:
1. Checks cancellation, the prompt, `maxNewTokens`, the prompt context length and the context budget before the cache is created; with `maxNewTokens = 0` returns an empty string.
2. Encodes `prompt` through `_tokenizer.Encode(prompt)` and creates one request-local `KvCache`.
3. Builds the prefill tensor `[1, inputIds.Count]` and calls `_model.ForwardWithCache`.
4. Creates one `new Random(seed)` only for the seeded overload; the existing overloads use `Random.Shared`.
5. Cuts out the logits of the last position through `ExtractLastLogits` and chooses the next token through the sampler.
6. Adds the token to `generated`, which contains only new ids, and stops at EOS or `maxNewTokens`.
7. For every new step builds a tensor of only the last token `[1, 1]`, calls `_model.ForwardWithCache` with the same cache and the same random stream.
8. Decodes `generated` and returns the string.

Branches and limits:
- EOS is checked right after every sampled token is added; the EOS token is decoded but is not passed into the next model forward.
- `KvCache` and the seeded `Random` are not created on a preflight failure or with `maxNewTokens = 0`.
- An empty `inputIds` is rejected with `TEXT_GENERATOR_PROMPT_EMPTY` before the cache creation.
- The returned string can be empty, for example if the tokens are decoded into EOS/service symbols.

### Algorithm B: `TextGenerator.IdsToTensor`

Where it is: the private `TextGenerator.IdsToTensor` in `09.Inference/TextGenerator.cs`.

Signature: `private static Tensor IdsToTensor(IEnumerable<int> ids)`.

Input: token ids as `IEnumerable<int>`.

Output: a `Tensor` of the shape `[1, arr.Length]`, where the token ids are stored as `float`.

Current behaviour: materializes the ids into the array `float[]` and creates `new Tensor(arr, new TensorShape(1, arr.Length))`. This is a bridge between the integer ids of the tokenizer and `LlmModel.Forward`, which expects a `Tensor`.

### Algorithm C: `TextGenerator.ExtractLastLogits`

Where it is: the private `TextGenerator.ExtractLastLogits` in `09.Inference/TextGenerator.cs`.

Signature: `private static Tensor ExtractLastLogits(Tensor logits, int seqLen, int vocabSize)`.

Inputs:
- `logits`: a flattened tensor, the expected logical shape is `[1, T, vocab]`.
- `seqLen`: the length of the sequence `T`.
- `vocabSize`: the size of the vocabulary.

Output: `Tensor [vocabSize]` with the logits of the last position.

Current behaviour: computes `offset = (seqLen - 1) * vocabSize`, copies `vocabSize` elements from `logits.Data` into a new array and returns a one-dimensional tensor. The method does not check the bounds itself; the correctness depends on the shape of the logits and on a positive `seqLen`.

### Algorithm D: `Sampler.Sample`

Where it is: `Sampler.Sample` in `09.Inference/Sampler.cs`.

Signature: `public static int Sample(Tensor logits, float temperature = 1.0f, int topK = 0, float topP = 1.0f)`.

Inputs:
- `logits`: `Tensor [vocabSize]`.
- `temperature`: the sampling temperature; `<= 0` means greedy.
- `topK`: the number of the best tokens for the top-k branch.
- `topP`: the nucleus threshold for the top-p branch.

Output: an `int` token id.

The current behaviour:
1. If `temperature <= 0f`, returns `TensorOps.Argmax(logits)` at once.
2. Otherwise scales the logits through `TensorOps.Scale(logits, 1f / temperature)`.
3. If `topK > 0`, calls `TopKFilter`.
4. Otherwise, if `topP < 1.0f`, calls `TopPFilter`.
5. Otherwise does an ordinary `TensorOps.Softmax`.
6. Chooses the token through `MultinomialSample`.

An important branch: `topK` has priority over `topP`. If `topK = 50` and `topP = 0.95` are passed, the top-k branch will be used and the top-p branch will not be executed.

### Algorithm E: `Sampler.TopKFilter`

Where it is: `Sampler.TopKFilter` in `09.Inference/Sampler.cs`.

Signature: `private static Tensor TopKFilter(Tensor logits, int k)`.

Inputs: `Tensor [vocabSize]`, `k`.

Output: a probability tensor of the same shape after softmax, where the tokens below the threshold receive `-Infinity` before softmax.

Current behaviour: limits `k` by the size of the vocab, finds the k best values through a descending sort/take, takes the last of the top-k as the threshold, leaves all logits `>= threshold`, replaces the others by `float.NegativeInfinity`, then returns the softmax. With equal logits more than `k` tokens can stay because of the condition `>= threshold`.

### Algorithm F: `Sampler.TopPFilter`

Where it is: `Sampler.TopPFilter` in `09.Inference/Sampler.cs`.

Signature: `private static Tensor TopPFilter(Tensor logits, float p)`.

Inputs: `Tensor [vocabSize]`, `p`.

Output: a probability tensor after nucleus filtering and softmax.

The current behaviour:
1. Sorts the logits in descending order through `TensorOps.SortDescending`.
2. Does softmax over the sorted values.
3. Computes the cumulative probabilities.
4. For every sorted token looks at the cumulative probability of the previous token.
5. If the previous cumulative is `< p`, the token stays; otherwise it receives `-Infinity`.
6. Additionally guarantees that the most probable token stays even with a very small `p`.
7. Returns the softmax over the filtered logits in the original order of ids.

### Algorithm G: `Sampler.MultinomialSample`

Where it is: `Sampler.MultinomialSample` in `09.Inference/Sampler.cs`.

Signature: `private static int MultinomialSample(Tensor probs, Random random)`.

Input: `Tensor [vocabSize]` with probabilities.

Output: an `int` token id.

Current behaviour: takes `random.NextDouble()`, goes along the cumulative sum of probabilities and returns the first index where the random value got into the accumulated mass. If because of rounding it did not get into any index, returns the last token. The public `Sampler.Sample` passes `Random.Shared`; the seeded `TextGenerator.Generate` passes one request-local `new Random(seed)` for the whole decode request. Such a replay is limited by the same .NET/runtime implementation, model/checkpoint, tokenizer, prompt and sampling parameters and is not a durable cross-major-version guarantee.

### Algorithm H: `KvCache.Update`

Where it is: `09.Inference/KvCache.cs:24-42`.

Signature: `public (Tensor keys, Tensor values) Update(int layer, Tensor newK, Tensor newV)`.

Inputs:
- `layer`: the index of the transformer layer.
- `newK`: a key slice, the expected shape is `[batch, heads, 1, headDim]`.
- `newV`: a value slice, the expected shape is `[batch, heads, 1, headDim]`.

Output: the tuple `(Tensor keys, Tensor values)` with the accumulated K/V for this layer, the shape is `[batch, heads, seqLen, headDim]`.

The current behaviour:
1. If the layer is still empty, copies `newK` and `newV` into new tensors.
2. If the layer already contains a cache, concatenates the old tensor and the new slice along axis 2.
3. If `layer == 0`, updates `SeqLen` from dimension 2 of the cached keys of the first layer.
4. Returns the cached tensors for the given layer.

Limits: the method does not check the range of `layer`, the compatibility of shapes and the disposed state. `SeqLen` is tracked only by layer 0.

### Algorithm I: `KvCache.Clear` and `KvCache.Dispose`

Where it is: `09.Inference/KvCache.cs:46-61`.

Signatures: `public void Clear()`, `public void Dispose()`.

Inputs: none.

Output: none; the state of the object changes.

Current behaviour: `Clear` goes over all slots of `_keys/_values`, sets `null` and resets `SeqLen = 0`. `Dispose` is idempotent: if already disposed, it exits; otherwise it calls `Clear` and sets `_disposed = true`.

## 4. Short code quotes and why they matter

`TextGenerator.GenerateCore` shows the real boundary prompt -> ids -> model logits -> sampler:

```csharp
var inputIds  = _tokenizer.Encode(prompt);
using var cache = _cacheFactory(_model.Config.NumLayers);
var generated = new List<int>(maxNewTokens);
...
var prefillLogits = _model.ForwardWithCache(prefillTensor, cache);  // [1, T, vocab]
...
int nextToken  = _sampler(lastLogits, random, temperature, topK, topP);
```

Why it matters: this proves the actual runtime chain through the tokenizer, the model and the sampler. What it does not prove: the quality of the generated text, that the model is trained, or semantic reasoning.

`TextGenerator.GenerateCore` shows the decode loop with the same request-local KV cache:

```csharp
while (generated.Count < maxNewTokens)
{
    var lastLogits = ExtractLastLogits(logits);
    int nextToken = _sampler(lastLogits, random, temperature, topK, topP);
    generated.Add(nextToken);
    if (nextToken == eosToken || generated.Count == maxNewTokens) break;
    logits = _model.ForwardWithCache(IdsToTensor([nextToken]), cache, cancellationToken);
```

Why it matters: every decode step calls the model forward only on the last token and passes the same cache. What it does not prove: benchmark performance, the quality of the generated text or product readiness.

`Sampler.Sample` in `09.Inference/Sampler.cs` fixes the real branches of sampling:

```csharp
if (temperature <= 0f)
    return TensorOps.Argmax(logits);
...
if (topK > 0)
    probs = TopKFilter(scaled, topK);
else if (topP < 1.0f)
    probs = TopPFilter(scaled, topP);
```

Why it matters: it is visible that the greedy branch is early and `topK` has priority over `topP`. What it does not prove: that the chosen token is right from the point of view of meaning.

`Sampler.TopKFilter` in `09.Inference/Sampler.cs` shows the top-k threshold:

```csharp
for (int i = 0; i < n; i++)
    filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;
return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1);
```

Why it matters: top-k is implemented as filtering of logits before softmax. What it does not prove: that exactly `k` tokens stay with equal threshold values.

`Sampler.TopPFilter` in `09.Inference/Sampler.cs` shows the nucleus filtering:

```csharp
float cumPrev = i == 0 ? 0f : cumProbs.Data[i - 1];
int   origIdx = (int)sortedIdx.Data[i];
filtered[origIdx] = cumPrev < p ? logits.Data[origIdx] : float.NegativeInfinity;
...
return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1);
```

Why it matters: the threshold is applied by the cumulative probability of sorted tokens. What it does not prove: deterministic quality; the stochastic output depends on the probabilities and the RNG.

`09.Inference/KvCache.cs:26-42` shows the copy-first and concat-next behavior:

```csharp
if (_keys[layer] is null)
{
    _keys[layer]   = new Tensor(newK.Data.ToArray(), newK.Shape);
...
    _keys[layer]   = TensorOps.Concat(_keys[layer]!,   newK, axis: 2);
...
if (layer == 0) SeqLen = _keys[0]!.Shape.Dimensions[2];
```

Why it matters: `SeqLen` grows along the sequence axis 2 of layer 0. What it does not prove: benchmark performance or the quality of the current generation.

`09.Inference/Inference.csproj:9-16` shows the boundary dependencies:

```xml
<ProjectReference Include="..\00.TensorCore\TensorCore.csproj" />
<ProjectReference Include="..\01.Tokenizer\Tokenizer.csproj" />
<ProjectReference Include="..\03.TransformerModel\TransformerModel.csproj" />
```

Why it matters: inference depends on tensor math, tokenizer and transformer. What it does not prove: integration with the training loop, the model checkpoint lifecycle or a product serving API.

## 5. Links with the neighbouring projects

| Neighbouring project | How it is used | Honest boundary |
|---|---|---|
| `00.TensorCore` | `Tensor`, `TensorShape`, `TensorOps.Argmax`, `Scale`, `Softmax`, `SortDescending`, `CumSum`, `Concat`. | This is math/autograd infrastructure. Sampling/cache operations are not a trained domain behaviour. |
| `01.Tokenizer` | `BpeTokenizer.Encode`, `Decode`, `EosToken`. | Token ids are deterministic by the tokenizer state; the tokenizer does not choose the meaning of the answer. |
| `03.TransformerModel` | `LlmModel.ForwardWithCache` returns logits and updates the request-local cache. | This is model infrastructure; without checkpoint/training evidence the quality of the generated text must not be claimed. |
| `04.TrainingLoop` | Indirect upstream: training can create weights which the model then uses. | `09.Inference` itself does not train and does not validate a checkpoint. |
| Future `10.LoRA` / `11.DPO` | Can change the behaviour of the model before inference if adapters/weights are connected. | There is no separate LoRA/DPO path in the current `09.Inference`. |

## 6. QA, tests and honest gaps

| Evidence from the code/tests | What it covers | What stays a gap |
|---|---|---|
| `Tests/SamplerTests.cs` | Checks the greedy branch, the supplied-RNG multi-draw sequence and the isolation from interleaved unseeded sampling. | Is not a statistical proof of distribution quality. |
| `Tests/TextGeneratorSeededSamplingTests.cs` | Checks the seeded replay with the same runtime/model/checkpoint/tokenizer/prompt/sampling inputs, one Random instance per decode request, legacy overloads, parallel isolation and preflight/cancellation. | Does not prove a durable replay across .NET major versions, the quality of the checkpoint or the generated text. |
| `Tests/SamplerTests.cs:31-40` | `topK: 1` leaves the argmax. | Does not check the tie behavior with the same threshold values. |
| `Tests/SamplerTests.cs:42-52` | High temperature sampling stays in the range. | Does not check the distribution of probabilities statistically. |
| `Tests/SamplerTests.cs:54-73` | `topP: 1.0f` range and a very small `topP` returns the most probable token. | Does not check all nucleus edge cases and p outside the normal range. |
| `Tests/KvCacheTests.cs:20-46` | The first and the second update increase `SeqLen` to 1/2. | Does not check an invalid layer index and a shape mismatch. |
| `Tests/KvCacheTests.cs:48-66` | The returned keys receive the seq dimension 2 after two updates. | Does not check the content of values as thoroughly as the shape of keys. |
| `Tests/KvCacheTests.cs:68-79` | `Clear` resets `SeqLen`. | Does not check the internal null slots directly. |
| `Tests/KvCacheTests.cs:81-96` | Several layers can be updated, `SeqLen` tracks layer 0. | Does not prove a synchronized cache for all transformer layers in a real model. |
| `Tests/IntegrationTests2.cs:133-149` | `LlmModel.Forward` -> last logits -> `Sampler.Sample` produces a valid token id. | This is a single-step contract, not generation of quality text. |
| `Tests/IntegrationTests2.cs:152-164` | `KvCache.Update` grows over three decode-like steps. | The cache is checked separately, not in `TextGenerator.Generate`. |
| `Tests/TextGeneratorKvCacheIntegrationTests.cs` | Checks the request-local cache, the context preflight, `maxNewTokens = 0` and cancellation in `TextGenerator.Generate`. | Is not a benchmark measurement of production inference. |
| `Tests/IntegrationTests2.cs:235-247` | `TextGenerator.Generate("hello", maxNewTokens: 3, temperature: 0f)` returns a non-null string. | This is only smoke evidence: it does not check semantic quality, the EOS branch, an empty prompt, `maxNewTokens = 0`, cache usage, checkpoint quality. |

No tests were launched in D1H because of an explicit limit of the work order. This is a documentation-only slice; runtime confidence stays at the level of the found source/test references and not of a fresh test run.

## 7. Checks against false readiness

- `TextGenerator.Generate` must not be considered a proof of trained reasoning: the method only connects the tokenizer, model forward, sampler and decode.
- JSON/report/static grep/smoke must not be accepted as a proof of product-quality inference. Such claims need runtime prompts, a chosen checkpoint, a metrics/qualitative review and replayable evidence.
- `Sampler.Sample` must not be considered a trainable unit. Greedy/top-k/top-p/multinomial are deterministic/stochastic math branches on top of logits.
- A deterministic greedy output must not be hidden as a trained semantic choice.
- KV-cache wiring must not be accepted as a proof of benchmark performance, of the correctness of the generated text or of product readiness.
- `Inference.csproj` dependencies must not be considered a proof of an end-to-end serving product. This is only a compile-time project boundary.
- A returned non-null string must not be considered a proof of a right answer, of safety, of factual accuracy or of the model quality.

## 8. The table of the implementation status

| Component | Status | Why so |
|---|---|---|
| `TextGenerator.Generate` | The runtime path of generation with a request-local KV cache and an optional seeded replay is implemented. | There is a prompt -> ids -> `ForwardWithCache` -> sampler -> decode flow, preflight guards and a seeded overload; a replay requires the same runtime/model/checkpoint/tokenizer/prompt/sampling inputs and is not durable across .NET major versions. |
| `Sampler.Sample` | Implemented as a utility component. | There are greedy, temperature, top-k, top-p and multinomial branches; the public path uses `Random.Shared`, the internal path accepts a request-local RNG. |
| `KvCache.Update/Clear/Dispose` | Implemented as a utility component used by TextGenerator. | There are per-layer K/V arrays, concat by seq axis, clear/dispose and request-local generation wiring. |
| The project boundary `09.Inference` | The compile-time boundary of dependencies is implemented. | `.csproj` refers to TensorCore, Tokenizer, TransformerModel. There is no separate server/API lifecycle. |
| Runtime/product inference quality | A gap: not proven by this project alone. | A checkpoint, a prompt suite, metrics, a replay report and a human/product review are needed. |

## 9. Summary for Luba

`09.Inference` can now be described as a working frame of runtime generation: it can take a text, get logits from the model through a request-local KV cache, choose the next token and return a decoded string. The seeded overload reproduces stochastic sampling for one request only with the same .NET/runtime implementation, model/checkpoint, tokenizer, prompt and sampling parameters; this is not a durable cross-major-version replay, not provenance persistence, not training itself, not a guarantee of a smart answer and not proof of product readiness.

## 10. A record of 2026-11-02 — the end-of-answer mark is taken only from the caller

**What changed.** The line that chose the end-of-answer mark no longer takes it
from the vocabulary on the ordinary branch: the mark comes **only from the caller**, and this is
the same rule by which the detailed branch has always worked.

**What was wrong.** Before, the ordinary branch took the mark from the vocabulary of word
pieces, where it was computed as the **last entry of the trained vocabulary**, that is,
as an ordinary piece of a word. On the measured corpus the last entry turned out to be the piece
` close` with the number 335, therefore every time the model gave this piece,
the generation broke off. Which piece becomes the mark depends on the corpus and
changes with every retraining.

**The exact boundary of the harm, clarified by a measurement against the first wording.** All three
ordinary overloads return **only the text** and
**throw the reason of the stop away**. So an ordinary caller received a shorter string and
no reason at all: this is a silent break and not a false explanation. The reason
"end of the answer" is given only by the detailed overloads, where the mark is set by the caller
and checked, that is, there it is truthful.

**The two branches now converge and do not diverge.** Before the edit the ordinary branch
invented a mark, while the detailed one, when no mark was set, **never** ended an
answer early. Measured: after the edit the ordinary branch behaves exactly like the
detailed one without a mark: both go up to the length limit and name the length limit as the
reason. Therefore "the detailed one is wrong in the other direction" stops being a second
defect: the absence of a mark is a price and not a lie.

**The price is named in advance.** Until the caller sets a mark, the answers go up to the
length limit and spend more processor time. The edit does not take away the possibility of an early
end: the former end fired on an arbitrary
piece of a word and only looked like a possibility. The lawful case is kept and measured:
a mark set by the caller and checked still stops the generation, and the
reason of the stop is truthful.

**What this is proven by.** The real product code was built in the memory of the process by
**six builds in the order of dependencies** (the measured closure of the generator is
61 files and about 12,647 lines, and the chain closes), in two versions: the former one is
taken from the published tip, the present one from disk. On a stream of numbers where the number
of the last entry of the vocabulary stands third, the former version gives three tokens and loses the
tail, the present one gives five and gets to the end; the beginning of the answer does not change.
An introduced corruption returns the former behaviour and is caught by the comparison. On a stream without
this number both versions match, so the difference is caused exactly by the number of the
mark and not by a difference of the builds.

**What this is NOT proven by.** The frequency of the break in a working trained product was not
measured: reachability is proven and not frequency. The model in the checkable program is not
trained: the source of token numbers is substituted exactly, because what is measured is the
decision about the stop and not the quality of the model. An improvement of the quality of answers is not
claimed. The native acceptance of the platform was not executed: `NOT_EXECUTED` and not `PASS`.
