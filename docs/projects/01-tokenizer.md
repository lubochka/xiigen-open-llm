# 01.Tokenizer - deterministic BPE text infrastructure

The status of the document: D1C documented - parent review pending.

This document describes only the current code of `01.Tokenizer`. It does not change the
production code, does not launch training of the model and does not prove semantic
reasoning. The tokenizer turns text into integer token ids and ids back into
text. This is deterministic text infrastructure: it cuts a string, applies the
learned BPE merges and saves/loads the vocab/merges tables.

## 1. What this is in simple words

`01.Tokenizer` is a translator between human text and numbers for the
other parts of the LLM (Large Language Model) pipeline. A string such as
`"hello world"` comes to the input, `BpeTokenizer.Encode` returns a list of numbers, and
`BpeTokenizer.Decode` assembles the UTF-8 text back from the numbers.

It does not understand the meaning of a text, does not choose skills and does not make semantic
decisions. Its "training" is not reasoning training but a deterministic construction of a
table of frequent pairs of bytes: first there are 256 byte tokens, then the most frequent
neighbouring pairs are joined into new token ids.

## 2. UML for draw.io

Import: diagrams.net/draw.io -> Arrange -> Insert -> Advanced -> PlantUML.

```plantuml
@startuml
title 01.Tokenizer - BPE tokenizer infrastructure

class BpeTokenizer {
  -Dictionary<int, byte[]> _vocab
  -Dictionary<(int,int), int> _merges
  +int VocabSize
  +int EosToken
  +Train(string text, int vocabSize) : void
  +Encode(string text) : List<int>
  +Decode(List<int> tokens) : string
  +Save(string path) : void
  +Load(string path) : BpeTokenizer
}

class RegexSplitter {
  +Split(string text) : IEnumerable<string>
}

class VocabEntry {
  +int Id
  +byte[] Bytes
  +AsString() : string
}

class DatasetBuilder {
  +BuildAsync(string sourceDir, string outputDir, string[] extensions, CancellationToken ct) : Task
}

class TextGenerator {
  +Generate(string prompt, int maxNewTokens, float temperature, int topK, float topP) : string
}

BpeTokenizer ..> RegexSplitter : pre-tokenizes text chunks
BpeTokenizer --> VocabEntry : same vocab concept, record helper
DatasetBuilder --> BpeTokenizer : file text -> token ids
TextGenerator --> BpeTokenizer : prompt ids and generated text decode

note right of BpeTokenizer
STATUS: FULL UTILITY
Builds a byte-level BPE vocab/merges,
encodes text into ids and decodes ids into text.
end note

note right of RegexSplitter
STATUS: FULL UTILITY
The regex divides a string into word-like chunks:
words, numbers, spaces, marks, contractions.
end note

note right of VocabEntry
STATUS: PARTIAL/HELPER
A record for id+bytes; it is not used directly in BpeTokenizer
as the main storage.
end note

note right of DatasetBuilder
STATUS: NEIGHBOURING CONSUMER
Uses the tokenizer for dataset shards;
not a part of 01.Tokenizer.
end note

note right of TextGenerator
STATUS: NEIGHBOURING CONSUMER
Uses the tokenizer for prompt ids and decode;
not a part of 01.Tokenizer.
end note
@enduml
```

Legend:

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `BpeTokenizer` | Trains a byte-level BPE vocab/merges, encodes and decodes text | Full utility implementation | `01.Tokenizer/BpeTokenizer.cs` |
| `RegexSplitter` | Divides text into chunks before the BPE merge loop | Full utility implementation | `01.Tokenizer/RegexSplitter.cs` |
| `VocabEntry` | A simple record `Id + Bytes` with a UTF-8 representation | Partial helper, not the main BPE storage | `01.Tokenizer/VocabEntry.cs` |
| `DatasetBuilder` | A neighbouring consumer: writes token ids into dataset shards | Not a part of project 01 | `02.DatasetPipeline/DatasetBuilder.cs` |
| `TextGenerator` | A neighbouring consumer: encodes the prompt and decodes the generated ids | Not a part of project 01 | `09.Inference/TextGenerator.cs` |

### 2.1 Simulations for every UML connection

| Connection | Example input | Simulation of the branch | Expected result | What must not be taken for the result |
|---|---|---|---|---|
| `BpeTokenizer -> RegexSplitter` | `text="hello, world"` | `Train` and `Encode` call `RegexSplitter.Split(text)` | The chunks include word-like/space/punctuation pieces, which are then converted into UTF-8 bytes | The regex must not be considered a semantic classifier |
| `BpeTokenizer -> VocabEntry` | `Id=104`, `Bytes=[104]` | `VocabEntry.AsString()` decodes the bytes | `"h"` as a human-readable byte token | `VocabEntry` must not be considered the real vocab storage inside `BpeTokenizer`; `Dictionary<int, byte[]>` is used there |
| `DatasetBuilder -> BpeTokenizer` | The file contains `"hello world"` | `DatasetBuilder.BuildAsync` reads the file and calls `_tokenizer.Encode(text)` | The token ids are added to a `ushort` buffer and written into a `.npy` shard | JSON/report does not replace the real encode path |
| `TextGenerator -> BpeTokenizer` | Prompt `"Hello"` | `TextGenerator.Generate` calls `Encode(prompt)`, the model generates ids, then `Decode(new ids)` | The user receives the decoded generated suffix | The tokenizer must not be considered a generator of meaning or a sampler |

## 3. Algorithms without code, in plain language

### 3.1 Regex pre-tokenization

An analogy: before counting frequent pairs of letters, the librarian first cuts
the text into convenient cards: words, numbers, spaces and punctuation marks. The librarian does not
read the meaning, only neatly separates the pieces.

The passport of the current implementation:

| Field | Value |
|---|---|
| Class | `RegexSplitter` |
| Method/function | `Split(string text)` |
| File and line | `01.Tokenizer/RegexSplitter.cs:15` |
| Input parameters/DTO | `text`, example: `"I'm here 42!"` |
| Output DTO/result | `IEnumerable<string>`, example chunks such as `["I", "'m", " here", " 42", "!"]` by regex matches |
| Status | Full deterministic utility |

The steps of the current algorithm:

1. The string `text` comes in.
2. The compiled regex pattern looks for contractions, optional-space letters, optional-space numbers, punctuation and whitespace.
3. The method returns `Pattern.Matches(text).Select(m => m.Value)`.
4. An empty string gives an empty sequence of matches.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| Letters | `"hello"` | ` ?\p{L}+` | chunk `"hello"` | indirectly through round-trip tests |
| Numbers | `" 42"` | ` ?\p{N}+` | chunk `" 42"` | gap: there is no direct unit test for RegexSplitter |
| Punctuation | `"!"` | ` ?[^\s\p{L}\p{N}]+` | chunk `"!"` | gap: there is no direct unit test for RegexSplitter |
| Empty | `""` | no matches | empty sequence | `Tests/TokenizerTests.cs:30` through `Encode("")` |

What the algorithm does NOT do:

- does not understand meaning;
- does not choose a skill or a route;
- is not a trainable semantic authority;
- does not replace the BPE merge loop.

### 3.2 BPE training: vocab and merge table

An analogy: first we have 256 cards, one per byte. Then we
look at the text many times and glue the most frequent neighbouring pair of cards into
a new card until the vocabulary reaches the needed size.

The passport of the current implementation:

| Field | Value |
|---|---|
| Class | `BpeTokenizer` |
| Method/function | `Train(string text, int vocabSize)` |
| File and line | `01.Tokenizer/BpeTokenizer.cs:22` |
| Input parameters/DTO | `text`, example `"hello hello"`; `vocabSize`, example `270` |
| Output DTO/result | `void`; mutates `_vocab`, `_merges`, `VocabSize` |
| Status | Full deterministic BPE training utility |

The steps of the current algorithm:

1. If `vocabSize < 256`, the method throws `ArgumentOutOfRangeException`.
2. `_vocab` is initialized with the byte tokens `0..255`, where every id contains one byte.
3. `_merges` is cleared.
4. `RegexSplitter.Split(text)` divides the corpus into chunks.
5. Every chunk turns into UTF-8 bytes, and the bytes become the initial token ids.
6. While `_vocab.Count < vocabSize`, `CountPairs(chunks)` counts the neighbouring pairs of ids.
7. If there are no more pairs, the loop stops.
8. The most frequent pair receives `nextToken`.
9. The new vocab entry becomes the concatenation of the bytes of the two old tokens.
10. `MergeAll` replaces all occurrences of the pair in the chunks by the new token id.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| Invalid vocab | `vocabSize=100` | less than 256 | `ArgumentOutOfRangeException` | `Tests/TokenizerEdgeCaseTests.cs:20` |
| Minimal vocab | `vocabSize=256` | the loop is not entered, the vocab is already 256 | only the byte-level vocab, no merges | `Tests/TokenizerEdgeCaseTests.cs:11` |
| Merge loop | corpus `"hello hello"`, `vocabSize=270` | there are frequent neighbouring pairs | vocab grows above 256 up to target or until pairs end | `Tests/TokenizerTests.cs:7` |
| No pairs left | corpus/chunks are too short | `pairCounts.Count == 0` | loop stops before target | covered by code path, no direct named test |

What the algorithm does NOT do:

- does not train a semantic model;
- does not use labels, reward, DPO or skill outcomes;
- does not guarantee optimal tokenizer quality beyond frequency merges;
- does not add an explicit unknown token.

### 3.3 Encoding: text to ids

An analogy: when the vocabulary has already been assembled, a new text is first cut into the same
cards, then every chunk turns into bytes, and the familiar gluings are
applied in the order in which they were learned.

The passport of the current implementation:

| Field | Value |
|---|---|
| Class | `BpeTokenizer` |
| Method/function | `Encode(string text)` |
| File and line | `01.Tokenizer/BpeTokenizer.cs:53` |
| Input parameters/DTO | `text`, example `"hello world"` |
| Output DTO/result | `List<int>`, example token ids within `0..VocabSize-1` |
| Status | Full deterministic utility |

The steps of the current algorithm:

1. An empty `List<int> result` is created.
2. The text is cut through `RegexSplitter.Split`.
3. Every chunk turns into UTF-8 bytes.
4. Every byte becomes a token id `0..255`.
5. `ApplyMerges` applies the learned `_merges` one after another.
6. The final ids are added to `result`.
7. The method returns `List<int>`.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| Empty text | `""` | `RegexSplitter` returns no chunks | empty token list | `Tests/TokenizerTests.cs:30` |
| Byte fallback | `"a"` | any UTF-8 byte is in the base vocab | one or more ids decode back to `"a"` | `Tests/TokenizerEdgeCaseTests.cs:27` |
| Learned merge | `"hello hello"` after repetitive training | pair exists in `_merges` | token count can be lower than byte count | `Tests/TokenizerEdgeCaseTests.cs:84` |
| Unknown token | any valid UTF-8 text | no explicit unknown token needed for bytes | unseen text still encodes as bytes/known merges | direct unknown-token test gap; behavior inferred from byte base vocab |

What the algorithm does NOT do:

- does not classify intent;
- does not map text to skills;
- does not use regex as hidden reasoning;
- does not append EOS automatically.

### 3.4 Decoding: ids to text

An analogy: the decoder takes cards with numbers, opens each into bytes and
glues the bytes back into a UTF-8 string. If a number is unknown, the current code
skips it silently.

The passport of the current implementation:

| Field | Value |
|---|---|
| Class | `BpeTokenizer` |
| Method/function | `Decode(List<int> tokens)` |
| File and line | `01.Tokenizer/BpeTokenizer.cs:67` |
| Input parameters/DTO | `tokens`, example `[104, 101, 108, 108, 111]` |
| Output DTO/result | `string`, example `"hello"` |
| Status | Full deterministic utility, with silent unknown-id skip |

The steps of the current algorithm:

1. For every token id the method looks up the bytes in `_vocab`.
2. If the id is found, the bytes are added to the common byte stream.
3. If the id is not found, `Array.Empty<byte>()` is added, that is, the token disappears from the output.
4. The common byte stream is decoded through `Encoding.UTF8.GetString`.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| Known ids | ids from `Encode("hello")` | all ids are in the vocab | `"hello"` | `Tests/TokenizerTests.cs:16` |
| Empty token list | `[]` | no bytes | `""` | `Tests/TokenizerEdgeCaseTests.cs:52` |
| Unknown id | `[999999]` | `_vocab.TryGetValue` false | empty contribution, no exception | honest gap: no direct test found |

What the algorithm does NOT do:

- does not restore semantic intent;
- does not report an unknown-id error;
- does not insert a replacement token for missing ids.

### 3.5 Save and Load

An analogy: the tokenizer model can be put into a box: the list of merges and the vocab bytes
are written into JSON, the bytes are stored as Base64 strings. Later the box can be
opened to get a tokenizer with the same merges.

The passport of the current implementation:

| Field | Value |
|---|---|
| Class | `BpeTokenizer` |
| Method/function | `Save(string path)`, `Load(string path)` |
| File and line | `01.Tokenizer/BpeTokenizer.cs:76`, `01.Tokenizer/BpeTokenizer.cs:91` |
| Input parameters/DTO | `path`, example `C:\temp\tokenizer.json` |
| Output DTO/result | `Save` writes JSON; `Load` returns `BpeTokenizer` |
| Status | Full deterministic persistence utility |

The steps of the current algorithm:

1. `Save` maps `_merges` into `MergeEntry { A, B, Result }`.
2. `Save` maps `_vocab` into dictionary token id -> Base64 bytes.
3. `Save` writes serialized JSON to `path`.
4. `Load` reads file text and deserializes `SavedModel`.
5. If deserialization returns null, `Load` throws `InvalidOperationException`.
6. `Load` rebuilds `_vocab` from Base64 and `_merges` from merge entries.

Branches and simulations:

| Branch | Example input | Why it is chosen | Expected result | Check/QA |
|---|---|---|---|---|
| Save/load normal | train on `"hello world"`, save, load | valid JSON model | loaded tokenizer encodes `"hello"` same as before | `Tests/TokenizerTests.cs:37`, `Tests/TokenizerEdgeCaseTests.cs:99` |
| Bad JSON/null model | malformed file | deserialize fails/null | throws `InvalidOperationException` only for null model; malformed JSON exception not wrapped | gap: no direct negative persistence test |

What the algorithm does NOT do:

- does not validate the model schema deeply;
- does not store a semantic model checkpoint;
- does not prove downstream model quality.

## 4. Where the logic sits in the code

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| BPE train loop | `01.Tokenizer/BpeTokenizer.cs:22` | `_vocab` and `_merges` are created here | Real byte-pair frequency merge algorithm exists | Does not prove semantic training |
| Encode | `01.Tokenizer/BpeTokenizer.cs:53` | The main entrance text -> ids | The text passes the regex split, UTF-8 bytes, learned merges | Does not prove intent classification |
| Decode | `01.Tokenizer/BpeTokenizer.cs:67` | The main exit ids -> text | Known ids become bytes then UTF-8 string | Does not prove unknown-id validation |
| Save/load | `01.Tokenizer/BpeTokenizer.cs:76`, `01.Tokenizer/BpeTokenizer.cs:91` | Makes the tokenizer reusable | Vocab/merges persist to JSON | JSON presence alone is not model quality |
| Regex split | `01.Tokenizer/RegexSplitter.cs:11` | Determines chunk boundaries | Regex pre-tokenization exists | Regex is not semantic reasoning |
| Neighbor consumers | `02.DatasetPipeline/DatasetBuilder.cs:41`, `09.Inference/TextGenerator.cs:28` | Shows the real downstream boundaries | Dataset/inference consume token ids | Does not make the tokenizer responsible for dataset/model behavior |

## 5. Short important code quotes

> **Why it matters:** this is a hard boundary: a vocab smaller than 256 is impossible, because
> the tokenizer rests on the basic byte vocabulary.
> **HOW:** if the size is smaller than the byte set, training is stopped by an exception before
> the state is created.
> **WHAT:** the minimal tokenizer is 256 byte tokens, not semantic classes.

```csharp
// 01.Tokenizer/BpeTokenizer.cs:24
if (vocabSize < 256)
    throw new ArgumentOutOfRangeException(nameof(vocabSize), "Must be ≥ 256");
```

> **Why it matters:** these lines prove a real BPE bootstrap: all bytes
> exist as token ids before any merges.
> **HOW:** `Enumerable.Range(0, 256)` creates an id for every byte.
> **WHAT:** unseen text can still encode byte-by-byte; explicit unknown token is not used here.

```csharp
// 01.Tokenizer/BpeTokenizer.cs:27
_vocab = Enumerable.Range(0, 256)
    .ToDictionary(i => i, i => new byte[] { (byte)i });
```

> **Why it matters:** this is the BPE merge loop itself and not a declaration.
> **HOW:** it counts all neighbouring pairs, chooses the most frequent one, adds a new
> token and rewrites the chunks through `MergeAll`.
> **WHAT:** the vocabulary grows from corpus statistics, but this is a deterministic frequency rule.

```csharp
// 01.Tokenizer/BpeTokenizer.cs:40
var pairCounts = CountPairs(chunks);
var best = pairCounts.MaxBy(kv => kv.Value).Key;
_merges[best] = nextToken;
```

> **Why it matters:** encode uses the same pre-tokenization as train.
> **HOW:** chunk -> UTF-8 bytes -> integer ids -> learned merges.  
> **WHAT:** the output is numeric ids for the dataset/model layers.

```csharp
// 01.Tokenizer/BpeTokenizer.cs:56
foreach (var chunk in RegexSplitter.Split(text))
{
    var ids = Encoding.UTF8.GetBytes(chunk).Select(b => (int)b).ToList();
```

> **Why it matters:** an unknown id at decode does not cause an exception.
> **HOW:** `TryGetValue` false turns into empty bytes.
> **WHAT:** this is a silent skip behavior, it must not be passed off as robust unknown-token handling.

```csharp
// 01.Tokenizer/BpeTokenizer.cs:69
var bytes = tokens.SelectMany(t =>
    _vocab.TryGetValue(t, out var b) ? b : Array.Empty<byte>()).ToArray();
```

> **Why it matters:** the regex splitter is deterministic preprocessing and not semantic
> classifier.  
> **HOW:** the compiled regex looks for contractions, letters, numbers, punctuation and whitespace.
> **WHAT:** this sets the chunk boundaries before BPE.

```csharp
// 01.Tokenizer/RegexSplitter.cs:11
private static readonly Regex Pattern = new(
    @"'s|'t|'re|'ve|'m|'ll|'d| ?\p{L}+| ?\p{N}+| ?[^\s\p{L}\p{N}]+|\s+(?!\S)|\s+",
```

## 6. Test, e2e and QA mapping

D1C did not launch tests/build. This is only a mapping by the test files that were read.

| Behaviour | Level of the check | Current evidence | Status | Next work order if there is a gap |
|---|---|---|---|---|
| Train builds vocab within requested range | unit | `Tests/TokenizerTests.cs:7` | covered by existing test source, not run in D1C | none for docs |
| Encode/decode round-trip | unit | `Tests/TokenizerTests.cs:16` | covered by existing test source, not run in D1C | none for docs |
| Empty string encodes to empty list | unit | `Tests/TokenizerTests.cs:29` | covered by existing test source, not run in D1C | none for docs |
| Save/load preserves encoding | unit | `Tests/TokenizerTests.cs:37`, `Tests/TokenizerEdgeCaseTests.cs:99` | covered by existing test source, not run in D1C | none for docs |
| Vocab size below 256 throws | negative | `Tests/TokenizerEdgeCaseTests.cs:20` | covered by existing test source, not run in D1C | none for docs |
| Minimal vocab 256 | boundary | `Tests/TokenizerEdgeCaseTests.cs:11` | covered by existing test source, not run in D1C | none for docs |
| Merges reduce token count on repetitive text | unit | `Tests/TokenizerEdgeCaseTests.cs:84` | covered by existing test source, not run in D1C | none for docs |
| Tokenizer -> DatasetPipeline `.npy` boundary | integration | `Tests/IntegrationTests.cs:22`, `Tests/IntegrationTests.cs:46` | covered by existing test source, not run in D1C | none for docs |
| RegexSplitter direct branch tests | unit | no direct `RegexSplitter.Split` test found | gap | future test work order if needed |
| Decode unknown id silently skips | negative | behavior visible in source, no direct test found | gap | future test work order if this behavior should be locked |
| Malformed tokenizer JSON | negative | no direct test found | gap | future test work order if persistence hardening is needed |

## 7. Anti-false-done checks

- Tokenizer determinism must not be hidden as trained reasoning, skill
  selection, route choice, semantic ranking or product intelligence.
- `RegexSplitter` is regex infrastructure. It is not semantic classifier,
  not BM25/KNN (K-Nearest Neighbours), not DPO (Direct Preference Optimization),
  and not a learned authority.
- JSON produced by `Save` is tokenizer persistence evidence only. JSON/report/
  smoke/static validation does not replace actual tokenizer code or tests.
- BPE training here means deterministic frequency merges over bytes, not LLM
  model training and not proof that downstream generated text is good.
- Silent unknown-id skip in `Decode` must be described honestly; do not claim a
  robust unknown token unless code/tests add one.

## 8. Status table

| Component | File | Status | What really works now |
|---|---|---|---|
| `BpeTokenizer` | `01.Tokenizer/BpeTokenizer.cs` | Full utility | `Train`, `Encode`, `Decode`, `Save`, `Load`, `VocabSize`, `EosToken`; deterministic BPE over UTF-8 bytes |
| `RegexSplitter` | `01.Tokenizer/RegexSplitter.cs` | Full utility | `Split(string text)` returns regex matches for contractions/letters/numbers/punctuation/whitespace |
| `VocabEntry` | `01.Tokenizer/VocabEntry.cs` | Partial helper | Record stores `Id` and `Bytes`, `AsString()` decodes UTF-8; not used as main `BpeTokenizer` storage |
| `Tokenizer.csproj` | `01.Tokenizer/Tokenizer.csproj` | Full project config | .NET 9 library with nullable and implicit usings |
| Dataset consumer boundary | `02.DatasetPipeline/DatasetBuilder.cs` | Neighbor usage | `_tokenizer.Encode(text)` feeds dataset shard buffer |
| Inference consumer boundary | `09.Inference/TextGenerator.cs` | Neighbor usage | `Encode(prompt)` and `Decode(generated ids)` bridge text and model ids |

## 9. Hierarchy note

`01.Tokenizer` does not implement `ILearningMachine`, `ILogicalOrchestrator`,
`ILogicalFlow`, `ILogicalUnit` or `ILearningMachinePair`. It sits below those
contracts as deterministic text infrastructure. Training of logical/product
units must be described at the higher-level machine boundary, not inside
`BpeTokenizer`.

Documentation status: draft/pass-for-D1C-review.
Last verified against source: 2026-06-08.
Known gaps: no direct `RegexSplitter` tests found; no direct unknown-id decode
test found; no malformed JSON load test found.

## 10. A record of 2026-11-02 — training the vocabulary reports whether the requested size was reached

**What changed for the product.** Training the vocabulary of word pieces no longer
ends silently. The training method returns a result: the requested size, the one
actually reached, the number of merges learned and the **reason of the exit**: either the
requested size was reached or the neighbouring pairs were exhausted. Next to it are two
derived signs: whether the request was reached and what the shortfall is.

**What was wrong.** The training loop exited for two different reasons, and from outside
both looked the same, because the method returned `void`. A caller
that had computed the size of the embedding matrix from the requested size received a
smaller vocabulary and found out only if it itself thought of reading the
actual size. Experiment ninety-eight measured this directly: the requests 629 and 2048
on a corpus of 21 distinct pieces (158 bytes) gave **byte for byte one and the same**
trained state, 336 tokens, 80 merges. The capacity of the vocabulary is limited by
the composition of the training text and not by the request: the ceiling equals 256 plus the difference between
the number of bytes in the distinct pieces and the number of the pieces themselves.

**Why this is not a theoretical harm but one already paid for.** The circle of readers was measured:
five production callers, and **two of them go around the silent unreachability
in opposite ways**, while the knowledge lives in comments and not in the
contract.

| Caller | Requested size | Does it set the form of the model by it | Does it check the one reached | What it does |
|---|---|---|---|---|
| `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:4074` | the literal 512 | **yes**: the setting next to it sets the vocabulary size by the literal 512 (line 4092) | **no** | **mixes 512 synthetic words into the corpus**, so that the request is guaranteed to be reached |
| `tools/Rp01StudentControls/Program.cs:89` | from the setting of the small model | **yes** | **no** | **consciously does NOT mix any in** and accepts the shortfall; this is said directly in the comment of the line |
| `tools/ContinuousLearningBaseBootstrap/Program.cs:1102` | from the operator's setting | **yes**: the same setting builds the model (1099) and the budget of elements of the embedding matrix (2118) | **yes**, on line 1157 | fails, but **after** the model is built and the checkpoint is saved, and blames the artifact and not the corpus |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:252` | the literal 320 | no: the dimension of the vector is 64 and does not depend on the vocabulary | no | nothing |
| `34.Experiments/Infrastructure/ExperimentRunner.cs:205` | a parameter | no | no | nothing |

**What was chosen and what was declined, with the reasons.**

- **Accepted: training returns a record of the result.** The answer lies right at the place of the
  call. The return value can be discarded, therefore not one of the five production
  callers and not one of the hundred checks breaks; this was measured: in the whole
  tree there is not a single use of training as a delegate, all calls are
  statements.
- **Declined: a refusal on an unreachable request.** A small corpus is lawful, and
  training on it is right: experiment ninety-eight says this directly. A refusal
  would break both callers that accept the shortfall today and would turn a
  property of the data into an error.
- **Declined: a public property "the request was reached".** The caller would still
  have to think of reading it: the same trap with a better name. And the main thing: a
  **loaded** vocabulary would have no truthful value for such a property, since
  it was trained in another place and possibly with another request. The returned result
  exists exactly where the question has an answer.
- **Declined: the canonical result envelope of the project.** Rule 1 of the project
  requires it for every public method, and `void` here is a gap in this
  rule. But the form is unreachable: the vocabulary project is a **leaf without a single reference to
  other projects**, and it has no result envelope at all. Adding one would
  mean changing the dependency graph of a leaf project that is read by almost everything
  that works with text. This is a separate and much larger factor; the gap of Rule 1 is
  recorded but not closed here.
- **Left as it was: the check of an argument below 256 stays an exception.**
  A size smaller than the byte threshold is a programmer's error and not a property of the data.
  Replacing it by a refusal would be a separate factor.

**The saved vocabulary artifact is not changed, and this is proven by execution.** The
instance still has exactly two state fields, and the canonical serialization
covers exactly them; the result is not stored but returned, therefore not a single
saved vocabulary changes.

The proof is stronger than usual: the real product code was built **in the memory of the
process in two versions**, the former one from the published tip and the present one, and
run on the same corpora. The trained state matched **byte for byte in all six
cases**, including both unreachable ones and the one exactly at the threshold. Three historical
fingerprints taken from the tokenizer **before the former transfer** and fixed by an
existing check matched: `a5e6c4f4…`, `41448a79…`, `3278531f…`.

**Numbers reproduced by execution.** A corpus of eight distinct words with a
request of 300 gives 286 tokens, 30 merges, the reason "the neighbouring pairs are exhausted" and a
shortfall of 14; and this number 286 had been fixed by an existing check **in advance**,
with the explanation "training stops earlier when there is nothing left to glue".
The same corpus with a request of 2048 gives the same 286 and **the same state fingerprint**, a
shortfall of 1762: the finding of the experiment is reproduced on another corpus.

**What this is NOT proven by.** The native acceptance of the platform was **not executed**:
`NOT_EXECUTED` and not `PASS`: the lane of building the project and running the checks is closed by the
rights of the session; a build in the memory of the process executes the real code but is not a run of the
checking platform and does not replace it. The quality of splitting
**unfamiliar** words was neither improved nor measured: experiment ninety-eight directly
called this the main limiter of its conclusion and showed that on a really
unfamiliar word the gain of training turned out to be zero. Not a single trained vocabulary was
changed, an improvement of training is not claimed. Exactly one thing is claimed: **the unreachability of the
requested vocabulary size is no longer silent.**

## 11. A record of 2026-11-02 — the ordinary branch of generation no longer invents an end-of-answer mark

**What changed for the product.** The ordinary branch of generation takes the end-of-answer
mark **only from the caller**, while the vocabulary of word pieces says directly that it does
**not declare** an end mark. Before, the ordinary branch took it from the vocabulary, where
it was computed as the last entry of the trained vocabulary, that is, as an ordinary piece
of a word.

**What was wrong and the exact boundary of the harm.** On the measured corpus the last
entry turned out to be the piece ` close` with the number 335, therefore every time the model
gave this piece, the ordinary branch broke the answer off. Which piece becomes the mark
depends on the corpus and changes with every retraining, and not a single check
fixed on an old vocabulary would have caught this.

**An amendment to the wording published earlier, and it narrows the harm.** It was
said that the caller is "told that the model has finished". The measurement showed otherwise:
all three ordinary overloads return **only the text** and
**throw the reason of the stop away**. So an ordinary caller received a shorter string and
**no reason at all**: this is a silent break and not a false explanation. A false
explanation would be worse, but it is not on this path: the reason "end of the answer" is given
only by the detailed overloads, where the mark is set by the caller and checked, that is,
there it is truthful. The harm does not disappear because of this (the answer is confidently wrong and indistinguishable
from a full one), but the class is another one: a loss without a sign and not an invented fact.

**What was chosen and what was declined.**

- **Accepted (C):** the ordinary branch uses the mark set by the caller or
  none, by the same mechanism that the product already uses in the detailed branch.
- **Accepted together with it (D):** the vocabulary reports the **absence** of a mark while
  there is no service token, instead of passing off the number of the last entry.
- **Declined (A):** a service token with the next consecutive number does not break the
  format, but the artifact would still not say which number is the service one:
  the ambiguity would be moved and not removed.
- **Stays with the owner (B):** declaring the mark explicitly in the artifact is the most honest
  of all, but the format accepts exactly two top-level properties and rejects
  any unknown one, it has no version sign, and the numbers must be
  consecutive. A third property would break the compatibility of **3210** saved
  vocabularies, and such a price is paid by the owner.

**An amendment to a number, and it is mine.** The number of saved vocabularies was measured by the **form of the
artifact** and not by the name of the file. There are **3383** files with the name `tokenizer.json` in the tree,
but **173** of them are not a vocabulary at all but a descriptor of the fields of the code walker of
147 bytes (`{"tokenizer_kind": "code-trace-source-fields", …}`). There are **3210** vocabularies of the
canonical form. The executor's former record named 3383, and this
was an overstatement. The conclusion does not change because of the amendment: 3210 is greater than zero, therefore
the compatibility still breaks and the price stays with the owner. The composition of the price
is clarified: **3201** vocabularies lie in the frozen hosts of the experiments, **8** under
`.kiro`, and **exactly one** in `config` of the product tree.

**The detailed branch stopped being a second defect, and this is proven and not decided.**
It takes the mark from the caller and checks it, while the product passes an absence,
therefore there never was an early end there. After the edit the ordinary branch behaves
**exactly like the detailed one without a mark**; this was measured: both versions on one stream
go up to the length limit and name the length limit as the reason. The two branches converge
on the honest one and do not diverge. "No mark, no early end" is a price and
not a lie.

**The price is named in advance.** Until the caller sets a mark, the answers go up to the
length limit, that is, they spend more processor time. The edit does not take away the possibility of
an early end: the former end fired on an
arbitrary piece of a word and only looked like a possibility.

**The saved vocabularies are not touched, and this is measured by fingerprints.** The end mark does not enter the
serialization at all: only the merge table and the vocabulary are saved.
The trained state of the former and the present version matched byte for byte on an unreachable
request and on one exactly at the threshold.

**The acceptance is behavioural, and the distinction is direct.** The source of tokens is substituted
through the internal constructor of the generator. On a stream where the number of the last entry
stands third, the former version gives three tokens and loses the tail, the present one gives
five and gets to the end; the beginning of the answer does not change at that. The lawful case is
kept: a mark set by the caller and checked still stops, and the
reason is truthful.

**What this is NOT proven by.** The frequency of the break in a working trained product was not
measured: experiment ninety-nine proved **reachability** and not frequency, and said
directly that the model in its generator arm is not trained and is not reproducible between
runs. An improvement of the quality of answers is not claimed. The native acceptance of the platform was not
executed: `NOT_EXECUTED` and not `PASS`; the real
product code was executed in the memory of the process by six builds, but this is not a run of the checking platform.
