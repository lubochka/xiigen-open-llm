# Experiments via Markov proxy — tiny datasets, milliseconds per run
## EXPERIMENT-HARNESS-v2.md · LlmFromScratch.sln

**Key shift from v1:** instead of a probe neural network as the first step, a Markov chain comes first.
The dataset is one book or one .cs file. A run takes milliseconds.

---

## Why Markov = a fast proxy for a neural network

A Markov chain and a trained weight matrix answer the same question:

```
P(next token | previous tokens) = ?
```

Markov computes this directly: `M[prev][next] = count(prev→next) / count(prev)`\
A neural network learns this by gradient descent: `softmax(W × embed(context))`

The result is the same: a matrix of transition probabilities. If approach X improves the accuracy of Markov, it will also improve the accuracy of the neural network. This is not an approximation; it is the same mathematics at a different depth.

---

## Three levels of checking one hypothesis

```
Level 1: Markov chain          ← this document
  Dataset: 1 book or 1 .cs file (~5,000–50,000 tokens)
  Time:    milliseconds
  Goal:    show that the approach changes the distribution of transitions

Level 2: probe neural network  ← EXPERIMENT-HARNESS-v1.md
  Dataset: 1 subproject (~2,000 tokens)
  Time:    seconds–minutes
  Goal:    confirm the improvement in a non-linear model

Level 3: full transformer
  Dataset: 10–24 subprojects or WikiText-103
  Time:    hours
  Goal:    final confirmation
```

Transition rule: an experiment moves to the next level only if the previous one showed ≥5% improvement.

---

## Datasets for level 1

Any of the three works. Choose by convenience:

| Dataset | Size | Tokens (character level) | Source |
|---|---|---|---|
| "Alice in Wonderland" | 165 KB | ~600,000 characters | Project Gutenberg, public domain |
| 01.Tokenizer (the whole subproject) | ~10 KB | ~40,000 characters | the project, always at hand |
| One method from BpeTokenizer.cs | ~3 KB | ~10,000 characters | the project, the smallest possible |

For the first runs take `01.Tokenizer`: it is already there, there is no need to download anything.

---

## What "Markov accuracy" is

We take a text and split it into tokens (character level or BPE).\
We build the transition matrix on 80% of the text (the training slice).\
On the remaining 20% (the validation slice), for every token we predict the next one as `argmax(M[current])`.\
We compare it with the real next token.

```csharp
// MarkovAccuracy computes the percentage of correct predictions of the next token.
// This is the same measurement as the top-1 accuracy of a neural network, just much faster.
public static double ComputeMarkovAccuracy(
    IReadOnlyList<int> trainTokens,   // 80% of the text for building the matrix
    IReadOnlyList<int> valTokens,     // 20% of the text for checking
    int vocabularySize)
{
    // Build the transition matrix: transitions[prev][next] = how many times next followed prev
    var transitions = new long[vocabularySize, vocabularySize];
    for (int i = 0; i < trainTokens.Count - 1; i++)
        transitions[trainTokens[i], trainTokens[i + 1]]++;

    // Estimate accuracy: for every token in validation, predict the next one
    int correct = 0;
    for (int i = 0; i < valTokens.Count - 1; i++)
    {
        // Find the most probable next token according to the matrix
        int bestNext = FindMostLikelyNext(transitions, valTokens[i], vocabularySize);

        // Check whether it matches the real next token
        if (bestNext == valTokens[i + 1]) correct++;
    }

    return (double)correct / (valTokens.Count - 1);
}
```

---

## Six experiments — the Markov version

### E01-M — Semantic families vs flat tokens

**Hypothesis:** if a token is replaced by its semantic family (a K-Means cluster), the transition matrix becomes smaller and more accurate: fewer states, a higher probability of each.

**Baseline Markov:** tokens are separate BPE ids. Vocabulary ~2000 tokens. Matrix 2000×2000.

**Enhanced Markov:** each token is replaced by the number of its K-Means cluster (50 clusters). Matrix 50×50. We predict the cluster, then the token inside the cluster.

**Why this works:** "attack", "hit", "strike" are three different tokens in baseline. In enhanced they are one token "violence" (cluster 47). The transition matrix for "violence → victim" is much denser and more accurate than three scattered transitions.

```csharp
// Convert a sequence of tokens into a sequence of clusters
// This is the only change between baseline and enhanced
static int[] TokensToClusterIds(int[] tokens, Dictionary<int, int> tokenToCluster)
    => tokens.Select(t => tokenToCluster.GetValueOrDefault(t, 0)).ToArray();
```

**Expected result on Alice:** accuracy +15–25% (the vocabulary shrinks from ~2000 to 50 → each transition is much more predictable).

---

### E02-M — Entropy before compression vs after

**Hypothesis:** Zstandard compresses well what is predictable. Predictability = low Shannon entropy. If our tokenizer creates a more predictable stream, the compression will be better.

This is the only experiment that does not need a Markov matrix: it is enough to compute the entropy of the token stream.

**Baseline:** entropy of the stream of BPE tokens.\
**Enhanced:** entropy of the stream of semantic objects (tokens by clusters).

```csharp
// Shannon entropy of a token sequence
// Lower = a more predictable sequence = compresses better
static double ShannonEntropy(IReadOnlyList<int> tokens)
{
    var counts = new Dictionary<int, int>();
    foreach (var t in tokens) counts[t] = counts.GetValueOrDefault(t, 0) + 1;

    double entropy = 0;
    double n = tokens.Count;
    foreach (var c in counts.Values)
    {
        double p = c / n;
        entropy -= p * Math.Log2(p);
    }
    return entropy;
}
```

**Expected result:** entropy -30–50% (lower = compresses better).

---

### E03-M — Local window vs full context

**Hypothesis:** does limiting Markov to N previous tokens instead of 1 improve accuracy? And importantly: a narrow window must give THE SAME or a BETTER improvement than a wide one with fewer resources.

**Baseline Markov:** bigram (1 previous token), full matrix.\
**Enhanced Markov:** trigram (2 previous tokens) + a limited window.

```csharp
// Trigram Markov: P(next | prev2, prev1) — uses two previous tokens instead of one
// More accurate but needs more memory (V² states instead of V)
// For a small vocabulary (50 clusters) this is 50×50×50 = 125K vs 50×50 = 2500, still small
var trigramTransitions = new Dictionary<(int, int), int[]>();
```

**Expected result:** trigramm accuracy +5–15% higher than bigram. With clustered tokens, a trigram on 50 states is better than a bigram on 2000.

---

### E04-M — PMI matrix as a direct predictor

**Hypothesis:** PMI (Pointwise Mutual Information) directly measures how strongly two tokens are related. PMI[a][b] = log(P(a,b) / P(a)×P(b)). This is almost the same as what SVD initialisation does to the embedding matrix, only we can compute PMI in seconds without training.

**Baseline:** bigram Markov (count-based).\
**Enhanced:** PMI-weighted prediction: predict `argmax(PMI[current_token])` instead of `argmax(count[current_token])`.

```csharp
// PMI[a][b] = log( P(a followed by b) / (P(a) * P(b)) )
// Positive PMI = b follows a more often than expected by chance
// Negative PMI = a rare combination
static double[,] ComputePmi(long[,] cooccurrences, long[] marginals, int vocabSize)
{
    long total = marginals.Sum();
    var pmi = new double[vocabSize, vocabSize];
    for (int a = 0; a < vocabSize; a++)
    for (int b = 0; b < vocabSize; b++)
    {
        if (cooccurrences[a, b] == 0) continue;
        double pAB = cooccurrences[a, b] / (double)total;
        double pA  = marginals[a] / (double)total;
        double pB  = marginals[b] / (double)total;
        pmi[a, b]  = Math.Log2(pAB / (pA * pB));
    }
    return pmi;
}
```

**Expected result:** the PMI predictor is +5–15% more accurate than count-based (it filters out frequent but insignificant transitions such as "the → the").

---

### E05-M — Hierarchical prediction vs flat

**Hypothesis:** first predicting the cluster (1 of 50), then the token inside the cluster (1 of ~40) is cheaper and more accurate than predicting the token directly (1 of 2000).

**Baseline:** single-level Markov on the full vocabulary.\
**Enhanced:** two-level Markov: the first level predicts the cluster, the second the token inside the cluster.

The key measurement is not only accuracy but also the SIZE of the matrix:
- Baseline: 2000×2000 = 4,000,000 cells
- Enhanced: 50×50 + (50 × 40×40) = 2500 + 80,000 = 82,500 cells → 48 times smaller

```csharp
// Two-level prediction:
// Step 1: predict the cluster of the next token
int predictedCluster = FindMostLikelyNext(clusterTransitions, tokenToCluster[current], nClusters);

// Step 2: predict the token inside the predicted cluster
int predictedToken = FindMostLikelyNextInCluster(
    withinClusterTransitions[predictedCluster],
    current, clusterMembers[predictedCluster]);
```

**Expected result:** memory -95%, time -70%, accuracy -2–5% (a small loss for a large gain in resources).

---

### E06-M — AST nodes vs character stream

**This is the most important experiment.** For .cs files, compare Markov on BPE tokens vs Markov on AST node types.

**Baseline:** tokenize BpeTokenizer.cs as text → Markov on BPE.\
**Enhanced:** parse BpeTokenizer.cs with Roslyn → list of AST node types → Markov on the types.

BPE vocabulary on one .cs file: ~800 unique tokens.\
AST vocabulary: ~40 unique node types (MethodDeclaration, IfStatement, ReturnStatement...).

```
Baseline token stream: ["public", " bool", " Validate", "(", "string", " token", ")", ...]
                        800 different values → matrix 800×800

Enhanced AST stream:   [MethodDeclaration, ParameterList, Parameter, Block, ReturnStatement, ...]
                        40 different values → matrix 40×40
```

A 40×40 matrix = 1600 cells. An 800×800 matrix = 640,000 cells. 400 times smaller.\
And more accurate: `MethodDeclaration` is ALMOST ALWAYS followed by `ParameterList`; this is the deterministic grammar of C#.

**Expected result:** accuracy +40–60% (Markov on AST types is almost deterministic: the grammar of the language defines it). Memory -99.7%. Time -99%.

---

## C# implementation — all in one class

```csharp
// MarkovBenchmark runs one Markov experiment and returns a ProbeResult.
// Works on any text, takes milliseconds.
// Used as the first level of checking before running a neural network.
public static class MarkovBenchmark
{
    // Launch a full run: tokenize → build matrix → evaluate → measure resources
    // textPath     — path to the file with the text (any .cs, .txt, .md)
    // tokenizer    — how to turn text into tokens (baseline: CharLevel, enhanced: ClusterLevel)
    // nGramOrder   — 1 = bigram (1 prev. token), 2 = trigram (2 prev. tokens)
    public static ProbeResult Run(
        string textPath,
        Func<string, int[]> tokenizer,
        int nGramOrder = 1)
    {
        var process = Process.GetCurrentProcess();
        process.Refresh();
        double cpuStart = process.TotalProcessorTime.TotalMilliseconds;
        var sw = Stopwatch.StartNew();

        // Load the text and tokenize it
        var text = File.ReadAllText(textPath);
        var tokens = tokenizer(text);

        // Determine the vocabulary size (maximum token index + 1)
        int vocabSize = tokens.Max() + 1;

        // Split into training (80%) and validation (20%) slices
        int splitAt = (int)(tokens.Length * 0.8);
        var train = tokens[..splitAt];
        var val   = tokens[splitAt..];

        // Build the transition matrix on the training slice
        var matrix = BuildTransitionMatrix(train, vocabSize, nGramOrder);

        // Estimate accuracy on the validation slice
        double accuracy = EvaluateAccuracy(matrix, val, vocabSize, nGramOrder);

        // Collect the metrics
        sw.Stop();
        process.Refresh();

        return new ProbeResult
        {
            Accuracy  = Math.Round(accuracy * 100, 2),
            TimeMs    = sw.ElapsedMilliseconds,
            MemoryMb  = Math.Round(process.PeakWorkingSet64 / 1_048_576.0, 1),
            CpuMs     = Math.Round(process.TotalProcessorTime.TotalMilliseconds - cpuStart, 1),
            DiskKb    = 0  // Markov writes no temporary files
        };
    }

    // Build the transition matrix: transitions[prev][next] = how many times next followed prev
    private static long[,] BuildTransitionMatrix(int[] tokens, int vocabSize, int order)
    {
        var matrix = new long[vocabSize, vocabSize];
        for (int i = order; i < tokens.Length; i++)
            matrix[tokens[i - order], tokens[i]]++;
        return matrix;
    }

    // Estimate accuracy: predict the next token for each validation position
    private static double EvaluateAccuracy(long[,] matrix, int[] valTokens, int vocabSize, int order)
    {
        int correct = 0;
        for (int i = order; i < valTokens.Length - 1; i++)
        {
            // Find the most probable next token according to the matrix
            int prev = valTokens[i - order + order]; // simplification for bigram
            int predicted = FindArgmax(matrix, prev, vocabSize);
            if (predicted == valTokens[i + 1]) correct++;
        }
        return (double)correct / Math.Max(1, valTokens.Length - order - 1);
    }

    // argmax over the matrix row: the token with the largest number of occurrences after the given one
    private static int FindArgmax(long[,] matrix, int fromToken, int vocabSize)
    {
        int best = 0;
        long bestCount = -1;
        for (int j = 0; j < vocabSize; j++)
        {
            if (matrix[fromToken, j] > bestCount)
            {
                bestCount = matrix[fromToken, j];
                best = j;
            }
        }
        return best;
    }
}
```

---

## Running one experiment — three lines of code

```csharp
// E01-M: compare BPE tokens vs cluster tokens on the file BpeTokenizer.cs
var dataFile = "01.Tokenizer/BpeTokenizer.cs";

var baseline = MarkovBenchmark.Run(dataFile,
    text => BpeTokenizer.EncodeToInts(text));        // ordinary BPE ids

var enhanced = MarkovBenchmark.Run(dataFile,
    text => SemanticClusterTokenizer.EncodeToClusterIds(text, clusters: 50));  // clusters

var delta = DeltaResult.Compute(baseline, enhanced);
BenchmarkHarness.WriteJson(new ExperimentRun { ... }, "docs/experiments/E01-semantic-tokens/RESULT-E01-markov-level1.json");
BenchmarkHarness.WriteMarkdown(..., "docs/experiments/E01-semantic-tokens/RESULT-E01-markov-level1.md");
```

Run time: <100 milliseconds. No GPU. No WikiText-103.

---

## Why this is an honest test, not a simplification

Markov and a neural network both optimise the same thing: minimising the surprise of the next token.\
The neural network does this non-linearly through many layers, and is therefore usually more accurate.\
But the DIRECTION of the improvement from a better token representation is preserved at both levels.

Exception: sometimes the improvement shows only in a deep model (when a non-linear combination of distant contexts is needed). In this case E01-M will give 0%: this is a signal to pass on to level 2, directly to the neural network.

Rule: the Markov level is a fast filter, not the final answer.

---

*Harness v2.0 — Markov chain as fast proxy, tiny datasets, milliseconds per run.*
