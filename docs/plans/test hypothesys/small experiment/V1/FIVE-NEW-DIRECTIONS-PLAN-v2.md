# Five new experiments — concrete specifications v2
## What exactly to do, on which dataset, what to measure

**Project:** llm-mvp-core — 35.ExperimentsV2\
**This document does not concern XIIGen.**

---

## How to read this document

Every experiment has the same structure:
- **Dataset** — where we take the data from, how we load it
- **Baseline** — what we run as the original approach
- **Enhanced** — what we change (one change!)
- **Metric** — one number that we compare
- **Criterion** — at which value we consider it passed
- **Starting tier** — which data size we start with

---

## E08 — Time per step (a patch of all existing experiments)

*This is not a new experiment but a correction of the metric in E01–E07.*

**Problem:** `baseline_time_ms = 261ms` is a mix of three phases: data loading + model training + predictions. It is unclear whether the prediction became faster.

**What to add to every existing experiment:**

```
Time breakdown (three separate fields):
  data_prep_time_ms   — time of loading the files and tokenization (the same for baseline and enhanced)
  fit_time_ms         — model training time (K-Means fit, N-gram build, BM25 index)
  inference_time_ms   — time of the predictions themselves on the validation slice
  
  time_per_prediction_us — inference_time_ms / number_of_predictions × 1000
```

**Dataset:** the same as in E01–E07, no new data.

**Baseline vs Enhanced:** `time_per_prediction_us` for baseline vs enhanced.\
If enhanced is slower, we must see this number and not have it hidden in the overall total.

**Criterion:** not pass/fail, this is a diagnostic metric.\
It is mandatory in every result from this moment on.

**Files:** `Core/ResultTypes.cs` (+3 fields), a patch in each of E01–E07 (~5 lines in each).

---

## E08-NL — E03 on natural language (N-grams)

*We check: does the N-gram theory hold on words the same way as on code.*

### Dataset

**"Alice in Wonderland"** — Lewis Carroll, Project Gutenberg.\
The only file needed: `https://www.gutenberg.org/files/11/11-0.txt`\
Size: 165 KB, ~28 000 words.

Download on the first launch (once):
```csharp
// NaturalLanguageLoader.cs
string url  = "https://www.gutenberg.org/files/11/11-0.txt";
string path = Path.Combine(dataDir, "alice.txt");
if (!File.Exists(path))
    using var client = new HttpClient();
    File.WriteAllText(path, await client.GetStringAsync(url));
```

Cache: `data/alice.txt` — do not download again.

**Tiers:**
```
Tier 1: first 3 000 words     (~chapters 1–2)
Tier 2: first 15 000 words    (~half of the book)
Tier 3: all 28 000 words      (the full book)
```

### What changes

**Tokenization:** words instead of characters.

```csharp
// WordLevelTokenize: split on spaces, remove punctuation marks, lowercase
// "Hello, World!" → ["hello", "world"]
// Then word → int through a dictionary (word → unique index)
```

### Baseline

Unigram model: predict the most frequent word of the whole corpus.\
This is the lower bound — we know nothing about the context.

```
On Alice (28K words): the most frequent word is "the" (~1600 times = 5.7%)
baseline top-1 accuracy ≈ 5.7%
```

### Enhanced

Bigram model on words: P(next_word | prev_word).

```
"the" → is most often followed by "little" (Alice), "Queen", "Mock"
baseline: guesses 5.7% (always "the")
enhanced: we expect 15–25% (the bigram knows that nouns come after "the")
```

### Metric

`top1_accuracy` — the share of predictions where the first word in the list matched the real one.

### Passing criterion

Tier 1: `improvement_pct >= 5%`\
We expect: +100–200% (on natural language the bigram is many times better than the unigram).

### Comparison with E03 on code

| | E03 (C# code) | E08-NL (Alice) |
|---|---|---|
| Token unit | ASCII character | Word |
| Baseline | Unigram | Unigram |
| Enhanced | Bigram | Bigram |
| Scale 2 result | +44.1% | we expect +150%+ |

If both pass, the theory is universal for any sequences.

---

## E09-NL — E05 on natural language (grammatical filter)

*We check: does the grammar of a language constrain it the same way as Roslyn constrains code.*

### Dataset

The same "Alice", the same tiers as in E08-NL.

### Baseline

Bigram model on words without a filter (the result of E08-NL enhanced = E09-NL baseline).

### Enhanced

Bigram model + a simple POS filter based on regex rules:

```csharp
// PosRulesFilter.cs — without external libraries, regex only
// Rule 1: after "the", "a", "an" → only nouns and adjectives are allowed
// Rule 2: after a verb ("is", "was", "are") → nouns and adjectives are allowed
// Rule 3: after "very", "so", "quite" → only adjectives and adverbs are allowed

// Regex rules for determining the part of speech (rough, without ML):
// Nouns: a capital letter (Alice, Queen) or words from noun_list (the 100 most frequent)
// Adjectives: end in -ful, -less, -ous, -al, -ive, -ing, -ed
// Verbs: is, was, had, said, went, came, went + words ending in -ed, -ing
```

**Important:** the filter is not accurate — this is intentional. We check that even a rough grammar helps.

### Metric

`syntactically_correct_pct` — the share of predictions where the predicted word is grammatically allowed after the current word.

`top1_accuracy` is a secondary metric.

### Passing criterion

`syntactically_correct_pct >= 85%` (baseline ≈ 30–40% random violation of the grammar).

---

## E10 — E07v2: 5-dimensional vector + K-NN

*Correction of E07: the right vector of the semantic position + K-NN instead of a direct lookup.*

### Dataset

**C# code** — the same as 35.ExperimentsV2, tiers 1–3.\
(First we check on code, then, if desired, on Alice.)

**Starting tier: Tier 2** (~17K tokens, 9 subprojects).\
Tier 1 is too small for K-NN: at least 1000 vectors are needed in the index to find 5 neighbours.

### Baseline

Bigram model on BPE tokens (the same as the E03 baseline).\
`top1_accuracy` on Tier 2 = ~36–40%.

### Enhanced

5-dimensional vector + HNSW K-NN from subproject 06 (VectorSearch).

**Vector** — for each token at position i we build:
```
[bpe_id, ast_type_id, ast_depth, parent_ast_type_id, syntactic_role_id]

bpe_id            — token (0..vocab_size)
ast_type_id       — SyntaxKind as int (normalized 0..N)
ast_depth         — depth in the AST tree (0 = root, usually 3–12)
parent_ast_type_id — SyntaxKind of the parent node
syntactic_role_id — 0=condition, 1=return_value, 2=argument, 3=assignment_rhs, 4=other
```

**Prediction through K-NN:**
```
1. For the current position i we build the vector context_vec = [bpe_id_i, ast_type_i, ...]
2. We search for the K=5 nearest vectors in HnswIndex (subproject 06)
3. We look at the next token after each of the 5 neighbours
4. We predict the token that occurs most often among the 5 answers
5. If K-NN found no neighbours (empty index) → fallback to the bigram
```

**Normalization of the vectors for HNSW:** all components must be in [0,1].
```csharp
float[] Normalize(int bpeId, int astType, int depth, int parentType, int role)
{
    return new float[]
    {
        bpeId      / (float)vocabSize,      // 0..1
        astType    / (float)maxAstTypes,    // 0..1 (maxAstTypes ≈ 200)
        depth      / 20.0f,                 // 0..1 (depth is rarely > 20)
        parentType / (float)maxAstTypes,    // 0..1
        role       / 5.0f,                  // 0..1 (5 roles)
    };
}
```

### Metric

`top1_accuracy` — the share of predictions where K-NN guessed the next token.

### Passing criterion

Tier 2: `improvement_pct >= 5%` relative to the bigram baseline.\
We expect: +5–15% (K-NN uses the structural context that the bigram ignores).

---

## E11 — SVD instead of direct PMI (correction of E04)

*E04 failed because of the sparse matrix. SVD smooths out the sparsity.*

### Dataset

**C# code**, Tier 3 (~55K tokens, all subprojects 00–14).\
Anything smaller than Tier 3 makes no sense: SVD on a 128×128 matrix is trivial.

### Baseline

Direct PMI predictor (the current E04 Enhanced):\
`argmax(PMI[current_token, :])` — predict the token with the maximum PMI.\
Result of E04 Scale 3: baseline_accuracy ≈ 15.3%, enhanced (direct PMI) = 11.8% → **worse**.

### Enhanced

SVD-based prediction:

```
1. Build the co-occurrence matrix co_occurrence[a][b] = count(a then b)
2. Apply TruncatedSvdService(co_occurrence, k=30) → U[vocab×30], S[30], Vt[30×vocab]
3. embedding[token] = U[token] × sqrt(S)    // 30-dimensional vector for each token
4. Prediction: find the token with the maximum dot product embedding[current] · embedding[*]
5. This is equivalent to searching for the most "semantically expected" next token
```

**Uses:** `TruncatedSvdService` from 33.MatrixAlgorithms (worktree → move to main).

### Metric

`top1_accuracy` on the 20% validation slice.

### Passing criterion

`improvement_pct >= 5%` relative to the **bigram baseline** (not the PMI baseline).\
Bigram = 15.3% → > 16.1% is needed.

---

## E12 — Regex data preparation vs Roslyn (speed benchmark)

*This is not a prediction experiment — it is a benchmark of the preparation time.*

### Dataset

**C# code**, all three tiers (1, 2, 3).\
We measure the preparation time on each tier.

### Baseline

**Roslyn** — parse of each file through `CSharpSyntaxTree.ParseText()`.\
Time: we measure how many ms the parse of one file and of the whole tier takes.

### Enhanced

**Regex** — labelling without a full AST parse:

```csharp
// RegexDataPreparer.cs
// A set of 8 patterns of C# structures — compiled once at startup
static readonly Regex MethodStart = new(@"\b(?:public|private|protected)\s+\w[\w<>]*\s+(\w+)\s*\(", RegexOptions.Compiled);
static readonly Regex IfBlock     = new(@"\bif\s*\(",   RegexOptions.Compiled);
static readonly Regex ForLoop     = new(@"\bfor(?:each)?\s*\(", RegexOptions.Compiled);
static readonly Regex ReturnStmt  = new(@"\breturn\b",  RegexOptions.Compiled);
static readonly Regex ClassStart  = new(@"\bclass\s+(\w+)", RegexOptions.Compiled);
static readonly Regex Assignment  = new(@"\b(\w+)\s*=[^=]", RegexOptions.Compiled);
static readonly Regex CallSite    = new(@"(\w+)\.(\w+)\s*\(", RegexOptions.Compiled);
static readonly Regex StringLit   = new(@"""[^""]*""",   RegexOptions.Compiled);
```

Each file gets a list `(position, structure_tag)` — without a full AST tree.

### Metric

**Not prediction accuracy** — here we compare only:

```json
"data_prep_time_ms_per_file": {
  "roslyn": 312,
  "regex":  0.8
},
"coverage": {
  "roslyn_structures_found": 1847,
  "regex_structures_found":  1621,
  "regex_coverage_pct":     87.8
}
```

`coverage` — what percentage of the structures regex finds compared with Roslyn.

### Passing criterion

`regex_time_per_file < roslyn_time_per_file × 0.1` (10 times faster)\
And `coverage >= 80%` (regex finds no less than 80% of the structures that Roslyn finds).

---

## Summary table of all five directions

| Exp. | Dataset | Baseline | Enhanced | Metric | Starting tier |
|---|---|---|---|---|---|
| Time patch | The same E01–E07 | — | — | time_per_prediction_us | — |
| E08-NL (N-grams on language) | Alice 28K words | Word unigram | Word bigram | top1_accuracy | Tier 1 |
| E09-NL (gramm. filter) | Alice 28K words | Word bigram | Bigram + POS filter | syntactically_correct_pct | Tier 1 |
| E10 (vector + K-NN) | C# code 00–14 | BPE bigram | 5D vector + HNSW K-NN | top1_accuracy | Tier 2 |
| E11 (SVD instead of PMI) | C# code 00–14 | BPE bigram | TruncatedSVD embeddings | top1_accuracy | Tier 3 |
| E12 (regex vs Roslyn) | C# code tiers 1–3 | Roslyn time | Regex time | time_per_file_ms | Tier 1 |

---

## Order of implementation

```
Step 1: Time patch in E01–E07 (1 day)
        → After this all future results contain time_per_prediction_us

Step 2: E08-NL + E09-NL — natural language (2 days)
        → Needed only: WordLevelTokenize + Alice loading + PosRulesFilter
        → Gate B: E08-NL Tier 1 shows improvement > 50%

Step 3: E12 — regex benchmark (1.5 days)
        → Gate B: regex 10+ times faster, covers > 80% of the structures

Step 4: E10 — 5D vector + K-NN (3 days)
        → Depends on Step 1 (time_per_prediction_us is needed)
        → Gate B: Tier 2 improvement > 5%

Step 5: E11 — SVD PMI (2 days)
        → Needs 33.MatrixAlgorithms moved from the worktree to main
        → Gate B: Tier 3 improvement > 5% vs the bigram
```

---

⛔ STOP — I am waiting for approval.

*Five New Directions v2 — concrete specifications · does not concern XIIGen*
