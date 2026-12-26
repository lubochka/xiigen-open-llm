# Research-03 — T9 for machine learning
## How code-completion algorithms (33–38) accelerate language-model training

**Project:** llm-mvp-core — Research-03: conceptual analysis
**Goal:** To understand how each of the six completion levels helps in the training stages: tokenization, storage, translation of datasets
**This document does not concern XIIGen.**

---

## The main shift: from inference to training

Subprojects 33–38 are written as **real-time** algorithms: they answer the question «what to suggest right now while the developer is typing». But exactly the same algorithms solve another task: **how to prepare training data** so that the model finds patterns faster.

Your analogy with T9 is accurate and deep. Let us analyse it.

```
T9 on a phone:
  Pressing the keys 4-3-5-5-6 → suggestions: ["hello", "hello", "hello"]
  T9 does not understand language. It stores a table:
    "4355" → {hello: 847, gfllo: 0, ...}
  And it suggests what occurred more often.

Language model (GPT):
  Tokens [1234, 567, 890] → prediction of the next token
  The model does not understand code. It stores weight matrices:
    W_attention, W_ff, W_embed → probability of each next token
  And it predicts what was nearby during training.

The link:
  T9 = a hand-made frequency table (N-gram model, level 35)
  GPT = a trained neural network (level 37)
  Both do the same: P(next_token | context)
  The difference is only in how they store these probabilities
```

The question of Research-03: **what if we «prompt» the model with the T9 statistics of levels 33–38 even before training starts?** Then it searches for complex patterns and does not spend half of the training learning the obvious.

---

## Level 1 (Subproject 33) → Tokenization: AST instead of BPE

### The problem it solves

The standard BPE tokenizer sees:
```
"if (user == null) return;"
→ [310, 357, 1102, 574, 6109, 29, 1234, 59]
```
Eight numbers without structure. The model itself must understand that `if`, `(`, `)`, `{` are a bracket structure, that `user == null` is a null check, that `return` is an exit from the method.

The AST tokenizer (subproject 33) sees:
```
IfStatement
  └── BinaryExpression (==)
        ├── IdentifierName (user)
        └── NullLiteral
  └── ReturnStatement
```
The structure is known in advance. It does not need to be learned: it is built into the representation.

### How to apply it in training

**Step 1 — Translating the dataset:** once, before any training:
```
Input .cs file → Roslyn parse → serialised AST tree → compressed binary file

Standard dataset:     100 GB of text → 100 GB of BPE tokens (uint16)
AST dataset:          100 GB of text → 12–18 GB of AST nodes (LZ4, subproject 24)
Storage saving:       ~6–8×
```

**Step 2 — Training vocabulary:** instead of 50 000 BPE tokens:
```
200 AST node types (MethodDeclaration, IfStatement, BinaryExpression...)
+ 10 000 identifier names (methods, variables from the project)
= 10 200 tokens in total
```
Smaller vocabulary → smaller embedding matrix → faster training. Embedding table: 50K × 768 = 38M parameters against 10K × 768 = 7.7M parameters. A 5× saving on the embedding alone.

**Step 3 — Attention masks are built into the data:**
```
Standard training:    the model learns BY ITSELF where to look (causal mask, a triangular mask)
AST training:         the mask is defined by the tree edges
  - MethodDeclaration looks at its descendants
  - ReturnStatement looks at its parent (the method) and siblings (the previous statements)
  - The structure does not need to be learned: it is already in the data
```

### Expected effect on training

```
Steps to perplexity 15 (code):
  BPE dataset:   ~150 000 steps
  AST dataset:   ~30 000–50 000 steps (3–5× faster)

Reason:
  The model does not spend the first 50 000 steps learning
  that { and } are the brackets of one block.
  This is already encoded in the structure of the tokens.
```

---

## Level 2A (Subproject 34) → Weighting the losses by frequency

### The problem it solves

In standard training every token contributes equally to the loss function:
```
Loss = (1/N) × Σ CrossEntropy(prediction_i, correct_token_i)
```

But the token `{` occurs 10 million times in the dataset. The token `ArgumentNullException` occurs 3000 times. The model quickly learns `{` and ignores `ArgumentNullException`: it is too rare to move the gradients.

### How to apply it in training

**Weighted loss function (Frequency-Weighted Loss):**
```
Token weight = 1 / sqrt(frequency_rank)

Token "{"             → frequency 0.85 → weight 1.09
Token "return"        → frequency 0.34 → weight 1.71
Token "await"         → frequency 0.12 → weight 2.89
Token "ArgumentNullException" → frequency 0.001 → weight 31.6

Loss = (1/N) × Σ weight_i × CrossEntropy(prediction_i, token_i)
```
Rare tokens get a larger weight → the model does not ignore them.

**Curriculum learning (learning on a schedule):**
```
Epoch 1–5:    only high-frequency patterns
              (if/else, return, method calls — 80% of the dataset)
Epoch 6–15:   we add the medium-frequency ones
              (try/catch, async/await, LINQ — another 15%)
Epoch 16+:    the whole dataset including rare patterns
              (reflection, unsafe, generics with constraints)
```

T9 analogy: T9 first learns «hello», «bye», «ok», the frequent words. Only later does it add «existentialism». If T9 learned everything evenly, the frequent words would get worse.

### Storing the dataset in frequency buckets

```
data/
  tier1_high_frequency/   — 40 GB (80% of examples, the most frequent patterns)
  tier2_medium/           — 12 GB (15% of examples)
  tier3_rare/             — 3 GB  (5% of examples, rare constructs)

DataLoader reads from the buckets in a set proportion:
  Epoch 1:  100% from tier1
  Epoch 10: 60% tier1 + 30% tier2 + 10% tier3
  Epoch 20: 50% tier1 + 30% tier2 + 20% tier3
```

---

## Level 2B (Subproject 35) → N-gram initialisation of the attention weights

### The problem it solves

At the start of training the attention weights are random. The model spends the first 10 000 steps learning simple statistical patterns: `return` is often followed by `null` or `new`. `if (` is often followed by `string.IsNullOrEmpty`.

The N-gram model (subproject 35) already knows these patterns exactly, from statistics. Why not start with this knowledge?

### How to apply it in training

**Initialising the embedding through N-gram statistics:**
```
Standard initialisation:
  Embedding("return") = random vector [0.12, -0.45, 0.78, ...]

N-gram initialisation:
  Vector "return" = weighted sum of the vectors of the words that follow "return":
  Embedding("return") ≈ 0.35 × Embedding("null") +
                         0.28 × Embedding("new") +
                         0.15 × Embedding("true") +
                         0.12 × Embedding("false") +
                         ...

This means: words that often follow "return" will initially be
closer to "return" in the vector space.
The first 10 000 training steps are already "skipped".
```

**Initialising the attention bias through N-grams:**
```
attention_bias[i][j] = log(P(token_j follows token_i))

Instead of zeros at the start:
  bias["return"]["null"]    = log(0.28) = -1.27
  bias["return"]["new"]     = log(0.23) = -1.47
  bias["if"]["string"]      = log(0.15) = -1.90
  bias["{"]["MethodDecl"]   = log(0.45) = -0.80

These numbers are a starting point. Training corrects them.
But the starting point is already meaningful, not random.
```

### Translating the dataset through N-gram compression

The N-gram model also helps to compress the dataset:
```
Standard storage: each token as uint16 = 2 bytes
  "public bool Validate" → [1842, 291, 9341] → 6 bytes

N-gram predictive coding:
  If P(next token | context) > 0.8 → store a "predictable" flag
  Store only the unpredictable tokens in full

  "public bool" → almost always followed by a method name → flag + short ID
  Storage saving: 15–25% for typical C# code
```

---

## Level 3 (Subproject 36) → BM25 as a mechanism for augmenting the dataset

### The problem it solves

A standard training example:
```
Context:   "var token = jwtService."
Target:    predict "Validate"
```

The model sees only the local context of 2048 tokens. But `jwtService.Validate()` is defined in another file. The model never sees the link between «use» and «definition».

### How to apply it in training

**Augmenting the example through BM25 search:**
```
Ordinary training example:
  [2048 tokens of the current file] → predict the next one

BM25-augmented example:
  [1024 tokens of the current file]
  + [512 tokens from a BM25-relevant file where jwtService is defined]
  + [512 tokens from a BM25-relevant file where jwtService is tested]
  → predict the next one

The model sees the definition and the use in one context.
The link between them is learned explicitly, not guessed.
```

**Building a dataset «in the BM25 style»:**
```
For each training example (file + position):
  1. BM25 search: find the top 3 files with the largest token overlap
  2. Extract the relevant fragment (a method or a class)
  3. Add it as additional context to the example
  4. Save the triple: (main_file, position, [(extra_file, fragment), ...])

Storage:
  Not a flat list of tokens
  But a graph: file → list of linked fragments (like GraphRAG, subproject 08)
  LZ4 compression (subproject 24): duplicated fragments compress well
```

**T9 analogy:** T9 sees only the current word. If T9 saw the previous sentence, it would understand the context better. BM25 augmentation gives the model this «previous sentence» from another file.

---

## Level 4 (Subproject 37) → The transformer filter as a hard constraint on the output

### The problem it solves

A standard language model sometimes suggests syntactically wrong code:
```
The model predicts: "public public" (two modifiers)
                       "return if"    (return without a value, then if)
                       "void void"    (two types)
```
This is because the model does not know the grammar, only statistics.

### How to apply it in training

**Constrained decoding (decoding with constraints) during training:**
```
Standard loss function:
  Loss = CrossEntropy(prediction, correct_token)
  The model gets a gradient for ALL 50K tokens

Constrained loss function (through the filter from subproject 37):
  Allowed_tokens = RoslynFilter(context)  // 10–200 of 50K
  Loss = CrossEntropy(prediction[allowed], correct_token)
  The model gets a gradient only for the allowed tokens

  Tokens that are not allowed get an infinite penalty:
    if a token is not allowed: penalty = +10.0 to the loss
```

**Filtering the dataset before training:**
```
Each training example is checked:
  The correct token must be syntactically allowed in this position
  If not → the example is removed from the dataset

This removes "noisy" examples: unfinished code, code with errors
A clean dataset = the model does not learn from garbage
```

**How this changes the storage of the dataset:**
```
Standard dataset: a flat list of all examples
Filtered dataset:
  Each example has an additional field:
    allowed_token_mask: a bit array of 50K bits = 6.25 KB per example
    (shows which tokens are allowed in this position)

  During training: the mask is applied to the logits before the loss is computed
  Storage: LZ4 compresses bit arrays well (many zeros) → ~200 bytes per example
```

---

## Level 5 (Subproject 38) → PageRank as a mechanism for choosing important examples

### The problem it solves

The dataset has 10 GB of code. Not all examples are equally useful:
- Test `TestValidation_WhenEmailIsNull_ReturnsFailure`: a simple, repetitive pattern
- `AuthService.LoginAsync`: complex, called from 20 places, architecturally important

Standard training learns from both with equal frequency. PageRank makes it possible to say: **learn from important code more often**.

### How to apply it in training

**Sampling of examples proportional to PageRank:**
```
PageRank(method) → probability of getting into a batch

Method AuthService.LoginAsync: PageRank = 0.89  → in 5% of batches
Method Utils.FormatDate:       PageRank = 0.12  → in 0.7% of batches
Test TestLogin:                PageRank = 0.03  → in 0.2% of batches

Instead of uniform sampling:
  DataLoader chooses examples with a probability proportional to PageRank
  Important code occurs more often → the model learns it better
```

**Curriculum learning by PageRank:**
```
Phase 1 (steps 1–20K):   only the top 10% by PageRank
  The model learns architecturally important patterns first
  This is the "skeleton" of the system

Phase 2 (steps 20K–60K): top 50% by PageRank
  Auxiliary components are added

Phase 3 (steps 60K+):    the whole dataset
  Including utilities, tests, rare files

An analogy: learning a foreign language with the 1000 most frequent words first,
  then 10 000, then the full dictionary.
  PageRank is a "frequency dictionary" for code.
```

**Storing the dataset with PageRank annotations:**
```
Standard shard: [token_id_1, token_id_2, ...]  ← flat list

PageRank-annotated shard:
{
  "tokens":    [token_id_1, token_id_2, ...],
  "file_rank": 0.89,           ← PageRank of the file
  "method_ranks": {            ← PageRank of each method in the file
    "LoginAsync":  0.89,
    "ValidateToken": 0.72,
    ...
  },
  "curriculum_tier": 1         ← which training phase it belongs to
}

DataLoader reads the metadata and chooses examples by curriculum_tier
```

---

## Synthesis: the full picture — T9 as a training architecture

### How the six levels work together

```
                    ┌──────────────────────────────────────────────┐
                    │  DATASET PREPARATION (once)                  │
                    └──────────────────────────────────────────────┘
                                        │
              ┌─────────────────────────┼─────────────────────────┐
              │                         │                         │
    ┌─────────▼──────────┐   ┌──────────▼──────────┐  ┌──────────▼──────────┐
    │  Level 1 (33)       │   │  Level 2A (34)      │  │  Level 5 (38)      │
    │  AST tokenization   │   │  Frequency buckets  │  │  PageRank ranking  │
    │  10K tokens         │   │  tier1/tier2/tier3  │  │  curriculum tiers  │
    │  instead of 50K BPE │   │  weighted loss      │  │ key code more often│
    └────────────────────┘   └─────────────────────┘  └────────────────────┘
                                        │
              ┌─────────────────────────┼─────────────────────────┐
              │                         │                         │
    ┌─────────▼──────────┐   ┌──────────▼──────────┐  ┌──────────▼──────────┐
    │  Level 2B (35)      │   │  Level 3 (36)       │  │  Level 4 (37)      │
    │  N-gram init.       │   │  BM25 augmentation  │  │  Filter of allowed │
    │  attention bias     │   │  of the context     │  │  tokens in loss    │
    │  from statistics    │   │  from other files   │  │  mask per batch    │
    └────────────────────┘   └─────────────────────┘  └────────────────────┘
                                        │
                    ┌──────────────────────────────────────────────┐
                    │  TRAINING                                    │
                    │  Small vocabulary + smart data +             │
                    │  correct initialisation + curriculum         │
                    └──────────────────────────────────────────────┘
```

### What changes at each stage of training

**Before training (dataset):**

| What the level does | How it changes storage |
|---|---|
| 33 (AST) | Text → serialised AST nodes. 100 GB → 12–18 GB (LZ4) |
| 34 (Frequency) | Examples are split into three tiers. Each example is labelled with a weight |
| 35 (N-gram) | Each example is labelled with «predictability»: how many tokens are obvious |
| 36 (BM25) | Each example is augmented with links to related files (graph, ~200 bytes/example) |
| 37 (Filter) | Each example has a bit mask of allowed tokens (~200 bytes after LZ4) |
| 38 (PageRank) | Each file is labelled with an importance rank. Examples are sorted by curriculum |

**During model initialisation:**

| What the level does | How it changes initialisation |
|---|---|
| 33 (AST) | Embedding table 5× smaller. Attention masks from the tree |
| 35 (N-gram) | Attention bias initialised from N-gram probabilities |

**During a training step:**

| What the level does | How it changes the training step |
|---|---|
| 34 (Frequency) | Each token is multiplied by weight_i in the loss |
| 36 (BM25) | BM25-found fragments are added to the context |
| 37 (Filter) | The loss is computed only over the allowed tokens |
| 38 (PageRank) | DataLoader chooses examples with a probability proportional to the rank |

### Expected acceleration

| Component | Saving |
|---|---|
| AST vocabulary (33) | Steps to quality: 3–5× fewer |
| Weighted loss (34) | Accuracy on rare patterns: +15–25% |
| N-gram initialisation (35) | The first 10K steps are shortened: 2× |
| BM25 context (36) | Understanding of cross-file dependencies: 3× better |
| Filter of allowed tokens (37) | Syntactically correct output: from 72% to ~95% |
| PageRank curriculum (38) | Important patterns are learned first: 2–3× faster |
| **All together** | **Steps to working quality: roughly 5–8× fewer** |

---

## Why this is T9 and not something else

T9 on a phone is the simplest language model that exists in nature:

```
T9 = table {key_press_sequence → list_of_words_by_frequency}
```

Each of our six levels is an improvement of T9 in one dimension:

```
Basic T9 (level 34):
  Knows that "public" is often followed by "bool", "string", "void"
  Suggests the most frequent first

T9 + structure (level 33):
  Does not just know "public is followed by bool"
  Knows that ReturnType = one of {bool, string, void, Task, ...}
  The list of allowed ones is limited by node type

T9 + context (level 35):
  Not just a pair of words but a triple or a quadruple
  "public async Task<" → most likely "AuthResult" or "bool"
  Context of three tokens back = T9 with memory

T9 + local dictionary (level 36):
  T9 knows that you often type the word "holidays"
  Analogue: in this project jwtService.Validate is often used
  BM25 finds this pattern in neighbouring files

T9 + grammar (level 37):
  T9 will not suggest a number where a word must be
  Filter of allowed tokens = the grammar of the code

T9 + importance (level 38):
  Words that you type more often → T9 suggests them first
  Methods with a high PageRank → the model learns them better
```

The difference from T9: T9 stores the table explicitly. A language model stores the same knowledge implicitly, in weight matrices. Our approach: **pass the T9 knowledge explicitly at the start of training**, so that the model does not spend computation on rediscovering the obvious.

---

## Next step: Research-04

On the basis of this analysis I propose Research-04: a practical implementation of the «T9 acceleration» of training:

**Experiment A:** Train GPT-2 small the standard way (baseline)
**Experiment B:** The same with AST tokens (level 33)
**Experiment C:** The same with frequency buckets and the PageRank curriculum (34 + 38)
**Experiment D:** The same with BM25-augmented context (36)
**Experiment E:** Full stack (33 + 34 + 35 + 36 + 37 + 38)

Expected main result: **Experiment E reaches perplexity 15 in 30–50K steps instead of 200K steps in baseline.** The model size in this case is 12–25M parameters instead of 117M.

---

*Version 1.0 — Research-03 · conceptual analysis · does not concern XIIGen*
