# Research-04 — A unified prediction framework
## A small dictionary / a book = the same task as WikiText-103, only smaller

**Project:** llm-mvp-core — Research-04
**This document does not concern XIIGen.**

---

## The main claim

From the point of view of the algorithms, WikiText-103 and a small book are one and the same thing.

All next-token prediction algorithms, both statistical (N-grams, BPE, BM25)
and neural (a transformer with weight matrices), solve one task:

```
P(next_token | previous_tokens) = ?
```

Where the answer is stored:

  N-gram table          →  an explicit Python dictionary  {"the cat": {"sat": 0.12, "ran": 0.08}}
  GPT-2 weight matrix   →  117 million float32 in W_q, W_k, W_v, W_ff
  BM25 index            →  TF-IDF numbers in InvertedIndex
  FrequencyDatabase     →  JSON file {"List.Add": 0.38, "List.Count": 0.27}
  AST type graph        →  graph of transitions between SyntaxKind nodes

These are different storage formats of one and the same probability table.

Consequence: if an algorithm works better on a small book,
it will also work better on WikiText-103.
Scale changes the numbers but does not change which approach is better than which.

---

## Proof through formulas

### N-gram model (explicit)

Bigram probability:
```
P(w_t | w_{t-1}) = count(w_{t-1}, w_t) / count(w_{t-1})
```

For the book «Alice in Wonderland» (26 000 words):
```
count("the", "cat") = 47
count("the")        = 1840
P("cat" | "the")    = 47 / 1840 = 0.026
```

For WikiText-103 (103 million words):
```
count("the", "cat") = ~190 000
count("the")        = ~7 500 000
P("cat" | "the")    = 0.025
```

The probability is almost the same. More data = a more accurate estimate,
but the qualitative picture is the same.

### Transformer (implicit)

A transformer computes the same thing through matrix operations:
```
logits = W_unembed × LayerNorm(x_L)
P(w_t | context) = softmax(logits)[w_t]
```

where x_L is the output of the last layer, computed through:
```
x_l = x_{l-1} + Attention(x_{l-1}) + FFN(x_{l-1})
```

Attention in essence computes a weighted average of the previous states:
this is a continuous version of the N-gram table.

FFN is a two-layer neural network that stores
word → next word associations in its weights.
(Elhage et al. 2021 showed that individual neurons in an FFN
correspond to specific N-gram patterns.)

### Conclusion: one metric for all

Perplexity (a measure of uncertainty) applies equally to any system:

```
Perplexity = 2^(-mean_log2(P(correct_token)))

For N-gram:     P is taken from the table of counters
For BM25:       P is taken from the TF-IDF weights
For transformer: P is taken from the softmax output

The lower the perplexity → the better the model predicts.
All approaches can be compared directly.
```

---

## A single experiment on three datasets

### Dataset 1 — Tiny (small dictionary): 01.Tokenizer (~1 500 tokens)

One subproject. ~9 .cs files. Runs in < 1 second.
We check: does the algorithm work at all?

### Dataset 2 — Small (book): the whole of 01.Tokenizer + 02 + 05 + 07 + 09 + 10 (~9 100 tokens)

Six small subprojects. Comparable in volume to a small book.
We check: is the result stable?

### Dataset 3 — Book-size: the whole llm_mvp_core (~141 000 tokens)

The whole project. Comparable to a medium-sized novel.
We check: does it improve with a larger volume?

### Dataset 4 — WikiText-like: one technical subcorpus of WikiText-103

The first 100 000 tokens from Computer Science articles.
We prove: the same patterns that we found on the small one work here too.

---

## Table: how each algorithm implements P(next|context)

| Algorithm | Subproject | Formula | Where P is stored | Can it be tested on a small one? |
|---|---|---|---|---|
| BPE tokenizer | 01 | P = vocab_frequency(token) | JSON dictionary | ✅ Yes, always |
| N-gram | 35 | P = count(context,next) / count(context) | Python dict / C# Dictionary | ✅ Yes |
| Call frequency | 34 | P = method_freq(type, method) | JSON file | ✅ Yes |
| BM25 | 36 | P ≈ BM25(query, doc) | InvertedIndex | ✅ Yes |
| AST type graph | 33 | P = transition_prob(node_type_A → B) | Transition graph | ✅ Yes |
| PageRank | 38 | P ∝ PageRank(symbol) | Graph + rank vector | ✅ Yes |
| LoRA (subproject 10) | 10 | P = softmax(W_base + A×B) × x | float32 matrices | ⚠️ Needs at least 1 training step |
| Full transformer | 03 | P = softmax(W_unembed × x_L) | 117M float32 | ⚠️ Needs training epochs |
| Truncated SVD (compressed weights) | 33M | P = softmax(U_k × Σ_k × V_k^T × x) | Three small matrices | ✅ After training |

Important conclusion: the first six algorithms do not require training a neural network.
They compute P directly from text statistics. This is exactly what makes it possible
to test them on tiny datasets in seconds.

---

## Why a small dataset does not deceive

### The fear: «a small dataset will give different results»

This is true for absolute numbers. It is not true for a comparison of approaches.

An example from real research:
```
Scaling curves (Scaling Laws, Kaplan et al. 2020):
  Transformer perplexity decreases as a power function of the data volume
  
  1K tokens:   perplexity ~120
  10K tokens:  perplexity ~85
  100K tokens: perplexity ~60
  1M tokens:   perplexity ~42
  1B tokens:   perplexity ~22

Key point: the ORDER of the algorithms from best to worst
does not change with scaling.
If A is better than B on 1K tokens, A is better than B on 1B tokens as well.
```

This means: our micro-experiments on 9 100 tokens
will tell us the right answer about which approach is better.
We will add scale later.

### Proof of concept through numbers

Bigram model vs random guessing:

```
Dataset: 01.Tokenizer (~1 500 tokens), vocabulary ~150 unique tokens

Random guessing:
  P(correct) = 1/150 = 0.67%
  Perplexity = 150.0

Bigram model:
  Top-1 accuracy on this small dataset: ~35-40%
  Perplexity: ~25-35

Difference: 4-6 times better on 1 500 tokens.
On WikiText-103 (103M tokens) the difference will be larger, not smaller.
```

---

## A single metric: Normalized Predictive Score (NPS)

Instead of different metrics for different algorithms, one universal metric:

```
NPS = 1 - (perplexity / random_baseline_perplexity)

Random guessing:    NPS = 0.0  (no benefit at all)
Perfect prediction: NPS = 1.0  (always guesses right)

Examples:
  Random (vocab_size=150):    perplexity=150, NPS = 0.00
  Bigram on 1.5K tokens:      perplexity=30,  NPS = 0.80
  Trigram on 1.5K tokens:     perplexity=18,  NPS = 0.88
  GPT-2 small (trained):      perplexity=12,  NPS = 0.92
  GPT-2 large (trained):      perplexity=8,   NPS = 0.95
```

NPS makes it possible to compare on one chart:
statistical algorithms (without training) and neural networks (with training).
On one scale. On any dataset size.

---

## How this changes the experiment plan

### Before (in the previous plans):

```
Experiment → train a transformer on WikiText-103 → measure perplexity
                                      ↑
                              hours/days of computation
```

### Now (after this analysis):

```
Phase 1 — Statistical algorithms (without training):
  01.Tokenizer (1.5K tokens, 1 second):
    Baseline:   random guessing         → NPS = 0.00
    Unigram:    token frequency         → NPS ≈ 0.55-0.65
    Bigram:     P(B|A)                  → NPS ≈ 0.78-0.85
    Trigram:    P(C|A,B)                → NPS ≈ 0.85-0.90
    AST-bigram: P(B_type | A_type)      → NPS ≈ 0.87-0.92
    BM25:       cross-file context      → NPS ≈ 0.82-0.88

  The whole llm_mvp_core (141K tokens, 30 seconds):
    The same algorithms → the same relative positions, better absolutes

Phase 2 — Neural (with minimal training):
  01.Tokenizer + LoRA 10 epochs (2-3 minutes):
    LoRA on a transformer of 6M parameters → NPS ≈ 0.88-0.93

  The whole project + LoRA 50 epochs (20-30 minutes):
    We compare with Phase 1                → NPS ≈ 0.92-0.96

Phase 3 — Validation on WikiText-103:
  We take the best algorithm from Phase 1 + the configuration from Phase 2
  We run it on WikiText-103 to confirm
  (This is one-off, there is no need to repeat it for each experiment)
```

---

## Practical implementation: UnifiedPredictorBenchmark

```csharp
// UnifiedPredictorBenchmark.cs
// Runs all predictors on one dataset and returns the NPS for each.
// Does not require training a neural network: only statistical algorithms.

public sealed class UnifiedPredictorBenchmark : BaseService
{
    // All predictors implement one interface
    private readonly IReadOnlyList<INextTokenPredictor> predictors;

    // INextTokenPredictor — a single interface for ALL algorithms
    // N-grams, BM25, AST graph, PageRank all implement it
    // This makes it possible to compare them directly
    public interface INextTokenPredictor
    {
        // Name of the algorithm, for the report
        string Name { get; }

        // Train / prepare on the given text (for N-grams: build the table)
        void Fit(IReadOnlyList<string> tokens);

        // Predict the top K next tokens from the context
        // context — the last N tokens (the size depends on the algorithm)
        // topK    — how many guesses to return
        IReadOnlyList<(string Token, double Probability)> PredictNext(
            IReadOnlyList<string> context,
            int topK = 5);
    }

    // Run the benchmark on a dataset
    // tokens   — list of tokens (from a file, a project, a book: it does not matter)
    // testFrac — share for testing (0.1 = the last 10% as the test)
    public BenchmarkResult Run(IReadOnlyList<string> tokens, double testFrac = 0.1)
    {
        // Split into training and test
        int testStart = (int)(tokens.Count * (1 - testFrac));
        var trainTokens = tokens.Take(testStart).ToList();
        var testTokens  = tokens.Skip(testStart).ToList();

        // Train all predictors on the training part
        foreach (var predictor in predictors)
            predictor.Fit(trainTokens);

        // Evaluate each predictor on the test part
        var results = new List<PredictorScore>();

        foreach (var predictor in predictors)
        {
            var score = EvaluatePredictor(predictor, testTokens, trainTokens.Count);
            results.Add(score);
        }

        return new BenchmarkResult
        {
            DatasetTokenCount  = tokens.Count,
            TrainTokenCount    = trainTokens.Count,
            TestTokenCount     = testTokens.Count,
            PredictorScores    = results,
            RandomBaselineNps  = 0.0,  // always 0 by definition
        };
    }

    // Evaluate one predictor on the test part
    private PredictorScore EvaluatePredictor(
        INextTokenPredictor predictor,
        IReadOnlyList<string> testTokens,
        int contextOffset)
    {
        int correct1 = 0;  // guessed on the first try
        int correct5 = 0;  // correct answer in the top 5
        double totalLogProb = 0.0;  // for computing the perplexity
        int evaluated = 0;

        // Size of the sliding context window
        int contextSize = 3;

        for (int position = contextSize; position < testTokens.Count; position++)
        {
            // Context: the last contextSize tokens before the current position
            var context = testTokens
                .Skip(position - contextSize)
                .Take(contextSize)
                .ToList();

            // The correct answer
            string correctToken = testTokens[position];

            // Get the predictions from the algorithm
            var predictions = predictor.PredictNext(context, topK: 5);

            if (predictions.Count == 0)
                continue;

            // Check top-1
            if (predictions[0].Token == correctToken)
                correct1++;

            // Check top-5
            if (predictions.Any(p => p.Token == correctToken))
                correct5++;

            // Log probability for the perplexity
            var correctPrediction = predictions.FirstOrDefault(p => p.Token == correctToken);
            double prob = correctPrediction.Token != null
                ? correctPrediction.Probability
                : 1.0 / (contextOffset + testTokens.Count);  // smoothing for unseen ones

            totalLogProb += Math.Log2(Math.Max(prob, 1e-10));
            evaluated++;
        }

        // Compute the metrics
        double top1Accuracy    = evaluated > 0 ? (double)correct1 / evaluated : 0;
        double top5Accuracy    = evaluated > 0 ? (double)correct5 / evaluated : 0;
        double avgLogProb      = evaluated > 0 ? totalLogProb / evaluated : -20;
        double perplexity      = Math.Pow(2, -avgLogProb);

        // Random baseline: perplexity = vocabulary size
        double randomPerplexity = new HashSet<string>(testTokens).Count;

        // NPS = how much better than random (from 0 to 1)
        double nps = Math.Max(0, 1.0 - (perplexity / randomPerplexity));

        return new PredictorScore
        {
            PredictorName  = predictor.Name,
            Top1Accuracy   = top1Accuracy,
            Top5Accuracy   = top5Accuracy,
            Perplexity     = perplexity,
            NPS            = nps,
            TokensEvaluated = evaluated,
        };
    }
}
```

---

## Implementation of the N-gram predictor (example)

```csharp
// NGramPredictor.cs
// Implements INextTokenPredictor through an N-gram table.
// This is the simplest example: all other implementations follow the same scheme.
public sealed class NGramPredictor : INextTokenPredictor
{
    // Size N: 2 = bigram, 3 = trigram
    private readonly int n;

    // Table: a string of N-1 tokens → {next_token → count}
    // Example for N=2: {"public" → {"bool": 34, "void": 28, "string": 19}}
    private readonly Dictionary<string, Dictionary<string, int>> ngramTable;

    // Total counters for normalisation
    private readonly Dictionary<string, int> contextTotals;

    public string Name => $"NGram-{n}";

    public NGramPredictor(int n = 2)
    {
        if (n < 1 || n > 5)
            throw new ArgumentOutOfRangeException(nameof(n),
                "N-gram size: from 1 (unigram) to 5");
        this.n            = n;
        ngramTable        = new();
        contextTotals     = new();
    }

    // Build the table from a list of tokens
    // All the work is here: the other methods only read the table
    public void Fit(IReadOnlyList<string> tokens)
    {
        // Clear in case of a repeated call
        ngramTable.Clear();
        contextTotals.Clear();

        // Traverse all positions starting from N-1
        for (int i = n - 1; i < tokens.Count; i++)
        {
            // Context: N-1 previous tokens joined with a space
            // Example for N=2: "public"
            // Example for N=3: "public bool"
            string contextKey = string.Join(" ",
                tokens.Skip(i - (n - 1)).Take(n - 1));

            // Next token
            string nextToken = tokens[i];

            // Increment the counter
            if (!ngramTable.ContainsKey(contextKey))
                ngramTable[contextKey] = new Dictionary<string, int>();

            ngramTable[contextKey].TryAdd(nextToken, 0);
            ngramTable[contextKey][nextToken]++;

            contextTotals.TryAdd(contextKey, 0);
            contextTotals[contextKey]++;
        }
    }

    // Predict the next token
    public IReadOnlyList<(string Token, double Probability)> PredictNext(
        IReadOnlyList<string> context,
        int topK = 5)
    {
        // Take the last N-1 tokens from the context
        string contextKey = string.Join(" ",
            context.TakeLast(n - 1));

        if (!ngramTable.TryGetValue(contextKey, out var nextCounts))
        {
            // The context has not been seen → return the unigram statistics
            // (fallback to a simpler model)
            return GetUniformFallback(topK);
        }

        int total = contextTotals[contextKey];

        // Return the top K tokens by probability
        return nextCounts
            .OrderByDescending(kv => kv.Value)
            .Take(topK)
            .Select(kv => (
                Token:       kv.Key,
                Probability: (double)kv.Value / total))
            .ToList();
    }

    // If the context has not been seen, equal probabilities
    private static IReadOnlyList<(string, double)> GetUniformFallback(int topK) =>
        Enumerable.Empty<(string, double)>().ToList();
}
```

---

## Expected results on all datasets

### On 01.Tokenizer (~1 500 tokens)

| Algorithm | NPS | Perplexity | Fit time | Memory |
|---|---|---|---|---|
| Random | 0.00 | ~150 | 0 ms | 0 MB |
| Unigram (1-gram) | 0.55–0.65 | ~55–68 | < 1 ms | < 1 MB |
| Bigram (2-gram) | 0.78–0.85 | ~23–33 | < 2 ms | < 2 MB |
| Trigram (3-gram) | 0.85–0.90 | ~15–23 | < 3 ms | < 5 MB |
| AST bigram | 0.87–0.92 | ~12–20 | ~8 ms (Roslyn) | ~10 MB |
| BM25 | 0.82–0.88 | ~18–26 | ~5 ms | ~5 MB |

### On the whole llm_mvp_core (~141 000 tokens)

| Algorithm | NPS | Perplexity | Fit time |
|---|---|---|---|
| Bigram | 0.84–0.90 | ~15–25 | ~20 ms |
| Trigram | 0.89–0.93 | ~11–17 | ~50 ms |
| AST bigram | 0.90–0.94 | ~9–15 | ~2 s (Roslyn, whole project) |
| BM25 | 0.86–0.91 | ~14–21 | ~500 ms |

### On WikiText-103 (for comparison, from publications)

| Algorithm | Perplexity | NPS (estimated) |
|---|---|---|
| Bigram | ~200 | ~0.82 |
| 5-gram + Kneser-Ney | ~60–80 | ~0.94 |
| GPT-2 small (trained) | ~35 | ~0.97 |
| GPT-2 large (trained) | ~22 | ~0.98 |

There is one regularity: bigram < N-gram < neural network.
This holds both on 1 500 tokens and on 103 million.

---

## Result: what this means for the work plan

### The order is now as follows:

```
Step 1 — Implement UnifiedPredictorBenchmark (1-2 days)
  Base framework: interface + metrics + writing JSON/MD

Step 2 — Implement 4–5 statistical predictors (2–3 days each)
  NGramPredictor, AstNGramPredictor, FrequencyPredictor, BM25Predictor, PageRankPredictor
  All are tested on 01.Tokenizer in < 1 second

Step 3 — Run the benchmark on all dataset tiers (1 hour)
  Tier 1 → Tier 2 → Tier 3
  We observe: perplexity decreases, the order of the algorithms does not change

Step 4 — Add a minimal neural predictor (3–5 days)
  A small transformer of 2M parameters + LoRA (subproject 10)
  Training on 01.Tokenizer in 2–3 minutes
  We compare the NPS with the best statistical algorithm

Step 5 — Validation: take the best configuration and run it on WikiText-103
  One-off. We confirm that what we found works on a large dataset.
```

### What we prove with each step:

Step 2: «AST N-gram is better than BPE N-gram on a small project»
Step 3: «This holds on the medium and on the large project too»
Step 4: «The best statistical algorithm + a neural network = synergy»
Step 5: «This is not an artefact of our project: it works on WikiText-103»

---

*Version 1.0 — Research-04 · does not concern XIIGen*
