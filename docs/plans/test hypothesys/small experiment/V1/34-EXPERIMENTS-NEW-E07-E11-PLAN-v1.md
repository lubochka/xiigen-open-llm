# 34.Experiments — Five new experiments E07–E11
## We add them to the same subproject that already works

**Project:** llm-mvp-core — subproject 34.Experiments\
**This document does not concern XIIGen.**

---

## What already exists in 34.Experiments

E01–E06 passed the scales Scale 0–3, the results are written to `experiments/results/`.\
The infrastructure works: `DatasetLoader`, `ExperimentRunner`, `ResultWriter`.

New experiments are added to the same folders:
```
34.Experiments/
├── Experiments/
│   ├── E01–E06 (already exist)
│   ├── E07NaturalLanguageNgram.cs     ← new
│   ├── E08NaturalLanguageGrammar.cs   ← new
│   ├── E09ContextVectorKnn.cs         ← new
│   ├── E10SvdPmiEmbedding.cs          ← new
│   └── E11RegexDataPrep.cs            ← new
├── Infrastructure/
│   ├── AliceTextLoader.cs             ← new (dataset loading)
│   └── (the rest unchanged)
└── ExperimentsDispatcher.cs           ← add RunE07..RunE11
```

`ExperimentRunner` needs to be extended: add the new IDs to the switch and the text-loading logic for E07/E08.

---

## E07 — N-grams on natural language

**We check:** does a bigram on words work the same way as on code, or is the theory specific to code only?

### Dataset

**«Alice in Wonderland»** — Project Gutenberg, public domain.\
URL: `https://www.gutenberg.org/files/11/11-0.txt`\
Size: ~28 000 words.

Loading once, cached in `data/alice.txt`:
```csharp
// AliceTextLoader.cs
public string Load(string dataDir)
{
    string path = Path.Combine(dataDir, "alice.txt");
    if (!File.Exists(path))
    {
        using var client = new HttpClient();
        string text = client.GetStringAsync("https://www.gutenberg.org/files/11/11-0.txt")
                           .GetAwaiter().GetResult();
        File.WriteAllText(path, text);
    }
    return File.ReadAllText(path);
}
```

**Tiers for E07 and E08:**
```
Scale 0 — the first 2 000 words   (Alice: ~chapters 1–2)
Scale 1 — the first 8 000 words   (~a third of the book)
Scale 2 — the first 15 000 words  (~half of the book)
Scale 3 — all 28 000 words        (the full book)
```

**Tokenization:** words (space + lower case + remove punctuation).\
This is `WordLevelTokenize`, an analogue of `CharLevelTokenize` but with words rather than characters.

### Baseline

Unigram model: always predict the most frequent word in the corpus.\
On «Alice» this is the word "the" (~1600 occurrences out of 28K = 5.7% of all).\
`baseline top1_accuracy ≈ 5.7%`

### Enhanced

Bigram model on words: `P(next_word | prev_word)`.\
The same `BigramMarkov` from `Core/MarkovChain.cs`: no new code needs to be written.

### Metric

`top1_accuracy` — the share of positions where predicted_word == actual_next_word.

### Passing criterion

Scale 0: `improvement_pct >= 5%`.\
We expect: +150–250% (in language a bigram on words is much better than a unigram: each previous word strongly constrains the next one).

### Where in the code

```csharp
// E07NaturalLanguageNgram.cs
// Takes IReadOnlyList<int> wordTokens (words encoded as int)
// Logic: the same as E03 (BigramMarkov), only the tokens are words rather than characters

// ExperimentRunner: add to the switch:
"E07" => _dispatcher.RunE07(WordLevelTokenize(dataset.NaturalText)),

// Extend DatasetContents with a NaturalText field (loaded from alice.txt)
// or pass it separately through a Run() overload
```

---

## E08 — Grammar filter on natural language

**We check:** simple grammar rules improve word prediction in the same way as the Roslyn filter improves the prediction of code tokens (E06: +30–60%).

### Dataset

The same «Alice», the same tiers as E07.

### Baseline

Bigram model on words: the E07 Enhanced result (the very same data).

### Enhanced

Bigram model + a POS filter based on simple regex rules (without ML, without external libraries):

```csharp
// PosRulesFilter.cs
// 6 rules, compiled once
static readonly HashSet<string> Articles     = new() { "the", "a", "an" };
static readonly HashSet<string> Prepositions = new() { "in", "on", "at", "of", "to", "from", "with", "by", "for" };
static readonly Regex           Adjective    = new(@"(?:ful|less|ous|al|ive|able|ible|ing|ed)$", RegexOptions.Compiled);

// Rule 1: after "the/a/an" → only capitalised words (names) or Adjective
// Rule 2: after prepositions → no verbs, no articles
// Rule 3: after "said/asked/cried" → names or "the/a/an"
// ...
```

**Mask of allowed words:** for each current position, the list of words that are grammatically allowed next. The bigram predicts only from this list.

### Metric

`top1_accuracy` is the same as in E07.\
Secondary: `grammar_violations_pct`: what percentage of predictions break the rules.

### Passing criterion

Scale 0: `improvement_pct >= 5%` relative to E07 enhanced (bigram without the filter).

---

## E09 — 5-dimensional vector + K-NN

**We check:** adding the semantic position in the Roslyn tree + a K-NN search for similar contexts improves the prediction of the next code token.

### Dataset

**C# code**, the same as E01–E06, `DatasetLoader.Load(scale, projectRoot)`.\
**Starting tier: Scale 1** (~9 100 tokens). On Scale 0 (1 file) there are too few vectors for K-NN.

### Baseline

Bigram model on BPE tokens: the same as in the E01 baseline and the E03 baseline.\
The value is already known: Scale 1 ≈ 13–14% top1_accuracy.

### Enhanced

A vector of five components + HNSW K-NN from subproject 06:

```
For each token at position i:
  context_vec = [
    bpe_id        / vocab_size,       // which token (0..1)
    ast_type_id   / 200.0f,           // AST node type (0..1, ~200 unique)
    ast_depth     / 20.0f,            // depth in the tree (0..1)
    parent_type   / 200.0f,           // type of the parent node (0..1)
    syntactic_role / 5.0f             // role: 0=condition, 1=return, 2=argument, 3=assignment, 4=other
  ]

Build an HnswIndex (subproject 06) from all vectors of the training slice.
Prediction: find the K=5 nearest vectors → vote → predict the most frequent next token.
Fallback: if K-NN is empty → bigram.
```

### Metric

`top1_accuracy` on the 20% validation slice.

### Passing criterion

Scale 1: `improvement_pct >= 5%`.

### Where in the code

```csharp
// E09ContextVectorKnn.cs
// Uses: Roslyn (already in E06) + HnswIndex from subproject 06

// ExperimentRunner: add
"E09" => _dispatcher.RunE09(
    BpeTokenize(dataset.CombinedText, 500),
    dataset.CombinedText),  // the source code is needed for Roslyn
```

---

## E10 — SVD instead of a direct PMI matrix

**We check:** truncated SVD smooths the sparse PMI matrix and gives a better prediction than direct argmax.

### Dataset

**C# code**, the same `DatasetLoader`.\
**Starting tier: Scale 3** (~55K tokens). A 500×500 PMI matrix needs dense data.

### Baseline

Bigram model on BPE tokens.\
Scale 3 ≈ 35–45% top1_accuracy (from the E03 Scale 3 results).

### Enhanced

```
1. Build the co-occurrence matrix: cooccur[a][b] = count(a → b)
2. TruncatedSvd(cooccur, k=30) → U[vocab×30], S[30], Vt[30×vocab]
   Uses TruncatedSvdService from 33.MatrixAlgorithms (worktree → move to main)
3. embedding[token] = U[token] × sqrt(diag(S))  // 30-dimensional vector
4. Prediction: argmax_b( embedding[current] · embedding[b] ) for all b in vocab
```

### Metric

`top1_accuracy`.

### Passing criterion

Scale 3: `improvement_pct >= 5%` relative to the bigram baseline.

### Precondition

**33.MatrixAlgorithms must be in main**, not only in the worktree.\
If it has not been moved, E10 is deferred.

---

## E11 — Regex vs Roslyn: a preparation-time benchmark

**We check:** regex labelling of files is 10+ times faster than Roslyn with coverage of ≥ 80% of the structures.

### Dataset

**C# code**, Scale 1, 2, 3: all three (we check how the time scales).

### Baseline

Roslyn parse of each file: `CSharpSyntaxTree.ParseText(fileContent)`.\
Metric: `ms_per_file` = total parse time / number of files.

### Enhanced

8 compiled regex patterns:

```csharp
static readonly Regex MethodStart = new(@"\b(public|private|protected)\s+[\w<>\[\]]+\s+\w+\s*\(", RegexOptions.Compiled);
static readonly Regex IfBlock     = new(@"\bif\s*\(",          RegexOptions.Compiled);
static readonly Regex ForLoop     = new(@"\bfor(?:each)?\s*\(", RegexOptions.Compiled);
static readonly Regex WhileLoop   = new(@"\bwhile\s*\(",       RegexOptions.Compiled);
static readonly Regex ReturnStmt  = new(@"\breturn\b",         RegexOptions.Compiled);
static readonly Regex ClassDecl   = new(@"\bclass\s+\w+",      RegexOptions.Compiled);
static readonly Regex CallSite    = new(@"\b\w+\.\w+\s*\(",    RegexOptions.Compiled);
static readonly Regex Assignment  = new(@"\b\w+\s*=[^=]",      RegexOptions.Compiled);
```

Metric: `ms_per_file` for regex + `coverage_pct` = structures found by regex / structures found by Roslyn × 100.

### Metric (main)

`time_pct_saved` = (roslyn_ms - regex_ms) / roslyn_ms × 100.\
Secondary: `coverage_pct`.

### Passing criterion

`time_pct_saved >= 90%` (regex 10+ times faster)\
And `coverage_pct >= 80%`.

---

## Changes in existing files

| File | What to add |
|---|---|
| `Infrastructure/ExperimentRunner.cs` | New branches in the switch: `"E07"..  "E11"` + `WordLevelTokenize()` method |
| `ExperimentsDispatcher.cs` | `RunE07()..RunE11()` methods |
| `Infrastructure/DatasetLoader.cs` | Tiers for the text (Scale 0–3 by Alice words) — or a separate `AliceTextLoader` |

| New file | What it does |
|---|---|
| `Infrastructure/AliceTextLoader.cs` | Loading + cache of alice.txt |
| `Experiments/E07NaturalLanguageNgram.cs` | Bigram on words |
| `Experiments/E08NaturalLanguageGrammar.cs` | Bigram + POS filter |
| `Experiments/E09ContextVectorKnn.cs` | 5D vector + HNSW K-NN |
| `Experiments/E10SvdPmiEmbedding.cs` | TruncatedSVD embedding |
| `Experiments/E11RegexDataPrep.cs` | Regex vs Roslyn benchmark |

---

## The order

```
Step 1: AliceTextLoader + WordLevelTokenize + E07 (2 days)
        Gate B: E07 Scale 0 improvement > 50%

Step 2: E08 POS filter (1 day)
        Gate B: grammar_violations_pct falls from baseline to enhanced

Step 3: E09 vector + K-NN (3 days)
        Gate B: Scale 1 improvement > 5%

Step 4: Move 33.MatrixAlgorithms from the worktree to main → E10 (2 days)

Step 5: E11 regex benchmark (1 day)
        Gate B: regex 10× faster with 80%+ coverage
```

---

⛔ STOP — I am waiting for approval.

*34.Experiments New Experiments E07–E11 Plan v1.0 — does not concern XIIGen*
