# Accelerated training of a language model — Experimental plan
## Assembly from existing subprojects (Lego approach)
## Solution: LlmFromScratch.sln — Experimental Sub-Project X-01 v1.0

**Document type:** a research plan, not an implementation plan\
**Goal:** to test six ways to speed up and improve the training of a language model by combining subprojects that are already implemented\
**Dataset:** WikiText-103 (MIT license, 103 million words from Wikipedia, a standard for language model benchmarks)\
**Base model for the experiments:** GPT-2 small style — 6 transformer blocks, 512 dimensions, 8 attention heads, 50 million parameters\
**This document does not concern XIIGen.**

---

## The main hypothesis

A standard BPE tokenizer (subproject 01) produces tokens that carry statistical information about co-occurrence but carry no semantic structure. The model is forced to "discover" this structure anew through billions of training steps.

If flat BPE tokens are replaced with structured objects that already carry semantics, a graph of links and information about the role — the model starts with a richer representation of the data. Hypothesis: this should speed up training and reduce storage requirements without a loss of quality.

---

## Map of the subprojects involved in the experiments

```
┌─────────────────────────────────────────────────────────────────────┐
│                    TRAINING PIPELINE                                │
│                                                                      │
│  INPUT: WikiText-103 (103M words, open MIT dataset)                 │
│     │                                                                │
│     ▼                                                                │
│  ┌──────────────────────────────────────────────────────┐           │
│  │ STAGE 1: Tokenization / Conversion into objects      │           │
│  │  Subproject 01  — BPE tokenizer (baseline)           │           │
│  │  Subproject 28S — FrameNet semantic frames           │           │
│  │  Subproject 29S — SRL semantic roles                 │           │
│  │  Subproject 30S — WordNet synsets                    │           │
│  │  Subproject 31S — AMR graph of abstract meanings     │           │
│  └──────────────────────────────────────────────────────┘           │
│     │                                                                │
│     ▼                                                                │
│  ┌──────────────────────────────────────────────────────┐           │
│  │ STAGE 2: Strengthening links between tokens          │           │
│  │  Subproject 05  — Embeddings (vector links)          │           │
│  │  Subproject 06  — HNSW vector search                 │           │
│  │  Subproject 07  — Knowledge graph + PageRank         │           │
│  │  Subproject 14  — K-Means clustering                 │           │
│  │  Subproject 18  — Apriori association rules          │           │
│  └──────────────────────────────────────────────────────┘           │
│     │                                                                │
│     ▼                                                                │
│  ┌──────────────────────────────────────────────────────┐           │
│  │ STAGE 3: Data storage                                │           │
│  │  Subproject 02  — Flat uint16 shards (baseline)      │           │
│  │  Subproject 08  — Graph RAG (structural storage)     │           │
│  │  Subproject 24  — LZ4/Snappy shard compression              │           │
│  │  Subproject 25  — Huffman/rANS entropy compression            │           │
│  └──────────────────────────────────────────────────────┘           │
│     │                                                                │
│     ▼                                                                │
│  ┌──────────────────────────────────────────────────────┐           │
│  │ STAGE 4: Matrix operations of training               │           │
│  │  Subproject 03  — Standard Transformer (baseline)    │           │
│  │  Subproject 00  — TensorCore (our engine)            │           │
│  │  Subproject 28M — Truncated SVD for weights          │           │
│  │  Subproject 29M — CSR sparse attention matrices      │           │
│  │  Subproject 10  — LoRA adapters                      │           │
│  └──────────────────────────────────────────────────────┘           │
│     │                                                                │
│     ▼                                                                │
│  OUTPUT: trained model + metrics                                    │
└─────────────────────────────────────────────────────────────────────┘
```

**Note on the numbers:** 28S/29S/30S/31S are semantic NLP subprojects from the Semantic-NLP plan. 28M/29M are matrix subprojects from the Matrix-Algorithms plan. The suffix is added here for clarity.

---

## Description of the six experimental approaches ("Lego bricks")

### Brick A — Semantic objects instead of BPE tokens

**What it does:** instead of BPE tokens (which split words by the statistical co-occurrence of bytes), convert each token into a structured object with semantic annotations from subprojects 28S–31S.

**Structure of the semantic token object:**
```
BPE token:  [4821]  "attack"

Semantic object:
{
  bpe_id:          4821,
  original_text:   "attack",
  frame_family:    "Attack"            (FrameNet: an attack event)
  semantic_role:   "Action"            (SRL: this is the action, not the agent and not the patient)
  synset_id:       "attack.v.01"       (WordNet: a physical attack)
  amr_concept:     "attack-01"         (AMR: the concept of attack)
  ud_pos:          "VERB"              (Universal Dependencies: verb)
  cluster_id:      47                  (K-Means cluster: words of violence)
  pagerank_score:  0.0034              (importance of the node in the knowledge graph)
}
```

**Subprojects:** 01 (BPE), 28S (FrameNet), 29S (SRL), 30S (WordNet), 31S (AMR), 14 (K-Means), 07 (PageRank)

**How it is used in training:** the object is serialized into a fixed numeric vector of fixed dimensionality. The embedding layer accepts this vector instead of one integer. This gives the model a semantic structure from the first training step.

---

### Brick B — Graph RAG storage of the dataset instead of flat shards

**What it does:** instead of flat uint16 arrays (subproject 02), store the dataset as a knowledge graph (subproject 08) where each token is a node, edges carry linguistic links, and vector search makes it possible to find contextually similar examples for a batch.

**Advantage:** during training a batch is formed not at random but by semantic proximity: the model sees similar examples next to each other. This resembles curriculum learning (learning with a curriculum: first simple examples, then complex ones).

**How the dataset graph is built:**
```
Nodes:    every sentence from WikiText-103 → a node in the graph
Edges:
  - "same_topic":   sentences from one Wiki article
  - "same_frame":   sentences with identical FrameNet frames
  - "similar_vec":  HNSW search by the sentence embedding (top-5 neighbours)
  - "sequential":   the next/previous sentence in the article
```

**Subprojects:** 08 (Graph RAG), 05 (Embeddings), 06 (HNSW), 07 (Graph Engine)

---

### Brick C — Compression algorithms for storing tokens and weights

**What it does:** apply compression algorithms from subprojects 24–27 at two levels:
1. Dataset: token shards are compressed with LZ4 (fast, 3–5×) or with Zstandard with a trained dictionary (slower, 5–8×)
2. Checkpoints: the model weights are compressed after each epoch

**Integration with structural tokens (brick A):** structured token objects compress better than random BPE numbers: semantically close objects have a similar structure, which LZ77 and BWT compress very well.

**Subprojects:** 24 (LZ4/Snappy), 25 (Huffman/rANS), 26 (BWT+MTF+RLE), 27 (Zstandard)

---

### Brick D — Sparse attention matrices

**What it does:** the standard attention mechanism has complexity O(n²) in the number of tokens: each token looks at every other one. If it is known in advance which tokens are linked (from the link graph of brick B), a sparse attention matrix can be made: each token looks only at its K nearest neighbours plus a few random ones.

**How the sparse attention mask is built:**
```
For token T at position i:
  1. Neighbour graph: looks at all tokens with edges in the dataset graph (from brick B)
  2. Local window: looks at the 32 nearest tokens by position
  3. Random: 8 random tokens from the whole sequence

In total ~50 viewed tokens instead of 512 — 10 times fewer attention operations.
The 512×512 attention matrix → a sparse CSR matrix with 50×512 non-zero elements.
Computation saving: ~10× on attention, ~2–3× on the whole iteration.
```

**Subprojects:** 28M (Sparse CSR matrix), 07 (graph for the mask)

---

### Brick E — Truncated SVD for initialization and periodic compression of weights

**What it does:** two applications of matrix decomposition:
1. Initialization: instead of random weight initialization, initialize through a truncated SVD of a precomputed matrix of token co-occurrence statistics (PMI matrix — Pointwise Mutual Information)
2. Periodic compression: every 1000 steps apply truncated SVD to the weight matrices and replace them with a rank-K approximation. This simultaneously compresses the model and removes "noise" from the weights.

**Hypothesis for initialization:** the PMI matrix already encodes the statistical links of words (similar to GloVe embeddings). Starting from it instead of random initialization should speed up the first epochs of training.

**Subprojects:** 28M (Truncated SVD), 19 (PCA for the PMI matrix), 30M (Weight SVD Compressor)

---

### Brick F — Association rules and K-Means for forming token families

**What it does:** "compile" tokens into families using two approaches:
1. K-Means: group all 50,000 BPE tokens into 5,000 clusters by their embedding vector. Each cluster is one "family". In training the model first predicts the family (1 of 5,000), then the specific token inside the family (1 of ~10). This is a hierarchical softmax.
2. Apriori: find tokens that always occur together (for example "New York", "machine learning") and merge them into one meta-token. This reduces the length of sequences.

**Subprojects:** 14 (K-Means), 18 (Apriori), 05 (Embeddings for computing distances)

---

## Seven experiments: a baseline + 6 combinations

### Experiment 0 — Baseline (standard training)

**Configuration:**
- Tokenizer: BPE (subproject 01), vocabulary size 50,257 tokens
- Dataset storage: flat uint16 shards (subproject 02)
- Architecture: a standard GPT-2-style transformer (subproject 03)
- Matrix operations: TensorCore (subproject 00) — dense matrices
- Weight storage: raw float32 tensors

**Metrics (expected on WikiText-103):**

| Metric | Expected value | How to measure |
|---|---|---|
| Loss after 1 epoch | 4.2–4.5 (cross-entropy) | `loss` on the training set |
| Loss after 5 epochs | 3.4–3.7 | `loss` on the training set |
| Perplexity on the test (WikiText-103 test) | 80–120 | `exp(mean loss)` on the test set |
| Tokens per second during training | 50,000–80,000 | measured in the first 100 steps |
| Dataset size on disk | 450 MB (uint16 tokens) | `du -sh` |
| Size of the checkpoint | 200 MB | `du -sh` |
| Time of 1 epoch (1 GPU or CPU) | 4–6 hours | `time` |

**Base C# code for the measurement:**
```csharp
// ExperimentBaseline runs standard training and records all metrics.
// This is the control point: all experiments are compared with this result.
public class ExperimentBaseline : BaseService
{
    // Run full training and return the final metrics
    // datasetPath — path to WikiText-103 (downloaded, split into train/valid/test)
    // epochCount  — number of epochs (5 for a full comparison, 1 for a quick check)
    public async Task<OperationResult<ExperimentMetrics>> RunAsync(
        string datasetPath,
        int epochCount = 5)
    {
        var metrics = new ExperimentMetrics
        {
            ExperimentName = "Baseline — BPE + standard Transformer",
            // Metrics are recorded in the methods below
        };

        // Step 1: tokenize the dataset with the standard BPE tokenizer
        var tokenizeStart = DateTime.UtcNow;
        var tokenizeResult = await RunBpeTokenization(datasetPath);
        metrics.TokenizationTimeSeconds = (DateTime.UtcNow - tokenizeStart).TotalSeconds;
        metrics.DatasetSizeOnDiskMegabytes = GetDatasetSizeMb(tokenizeResult.ShardDirectory);
        metrics.VocabularySize = 50_257; // standard GPT-2 vocabulary size

        // Step 2: train the model and record the loss after each epoch
        var trainStart = DateTime.UtcNow;
        var lossHistory = await RunTrainingLoop(tokenizeResult, epochCount, metrics);
        metrics.TotalTrainingTimeSeconds = (DateTime.UtcNow - trainStart).TotalSeconds;
        metrics.LossAfterEachEpoch = lossHistory;

        // Step 3: evaluate on the test set
        metrics.TestPerplexity = await EvaluatePerplexity(tokenizeResult.TestShardPath);
        metrics.CheckpointSizeMegabytes = GetCheckpointSizeMb();

        return OperationResult<ExperimentMetrics>.Ok(metrics);
    }
}
```

---

### Experiment A — Semantic object tokens (brick A)

**What changes:** only the tokenization step. Everything else is the same as in the baseline.

**Configuration:**
- Tokenizer: BPE → + FrameNet frame + SRL role + K-Means cluster
- Size of the extended "token vector": 512 bits = [bpe_id: 17 bits] + [frame_id: 12 bits] + [role_id: 8 bits] + [cluster_id: 13 bits] + [ud_pos: 6 bits] = 56 bits → round up to 4 × float32 = 16 bytes per token
- Embedding layer: accepts a vector of dimension 4 instead of one number and projects it into the 512 dimensions of the model
- Storage: structural objects ~16 bytes × 103M tokens = 1.65 GB (vs 206 MB for BPE uint16)

**Expected results:**

| Metric | Baseline | Expected in experiment A | Justification |
|---|---|---|---|
| Loss after 1 epoch | 4.2–4.5 | 3.6–4.0 | semantics gives the first epochs a head start |
| Loss after 5 epochs | 3.4–3.7 | 3.2–3.5 | a better initial representation |
| Perplexity on the test | 80–120 | 65–95 | semantic links help |
| Tokenization time | 10 min | 3–4 hours | it has to be run through FrameNet/SRL |
| Dataset size | 450 MB | 1.6–1.8 GB | 16 bytes per token instead of 2 bytes |
| Time of 1 epoch | 4–6 hours | 4.5–7 hours | the embedding layer is slightly more complex |
| Size of the checkpoint | 200 MB | 210 MB | a small increase of the embedding layer |

**Key question:** does the improvement of quality justify a 4× increase of the dataset?

**Correctness test:** the trained model of experiment A must give more meaningful answers to questions that require an understanding of semantic roles (who does what to whom), measured on the WinoGrad Schema Challenge.

---

### Experiment B — Graph RAG storage of the dataset (brick B)

**What changes:** the way batches are formed.

**Configuration:**
- The dataset is stored in Graph RAG (subproject 08): each sentence is a node
- Batches are formed not at random but by semantic proximity: when a batch is requested, Graph RAG returns K semantically similar sentences
- Model: a standard transformer (as in the baseline)

**Expected results:**

| Metric | Baseline | Expected in experiment B | Justification |
|---|---|---|---|
| Loss after 1 epoch | 4.2–4.5 | 3.8–4.2 | similar examples next to each other speed things up |
| Loss after 5 epochs | 3.4–3.7 | 3.3–3.6 | a moderate improvement |
| Time to build the graph index | — | 45–90 min | indexing of 103M tokens |
| Size of the dataset graph | 450 MB | 2–3 GB | graph + vector indexes |
| Time of 1 epoch | 4–6 hours | 5–7 hours | overhead for the search in the graph |
| Few-shot accuracy (GPT-3 style) | 45% | 55–62% | the graph improves few-shot |

**Key question:** does Graph RAG batching help in small-scale training, or only at inference?

---

### Experiment C — Compression of tokens and weights (brick C)

**What changes:** storage. Training is the same.

**Configuration:**
- Token shards: compressed with Zstandard with a trained dictionary (subproject 24/27)
- The Zstandard dictionary is trained on 1000 random shards from WikiText-103
- Checkpoints: the weights are compressed after each epoch and loaded back in decompressed form
- Training: identical to the baseline

**Expected results:**

| Metric | Baseline | Expected in experiment C | Justification |
|---|---|---|---|
| Loss after 5 epochs | 3.4–3.7 | 3.4–3.7 | compression does not change training |
| Perplexity on the test | 80–120 | 80–120 | identical to the baseline |
| Dataset size on disk | 450 MB | 90–130 MB | Zstandard 3.5–5× on text |
| Size of the checkpoint | 200 MB | 55–80 MB | float32 weights compress 2.5–3.5× |
| Batch load time | 0.8 ms | 1.4 ms | decompression is needed |
| Peak RAM use | 12 GB | 12 GB | compression only on disk |

**Key question:** does compression justify the additional CPU overhead for decompression? Most often yes: reading from disk is slower than decompression.

---

### Experiment D — Sparse attention matrices (brick D)

**What changes:** the architecture of the attention mechanism.

**Configuration:**
- Attention matrix: CSR sparse (subproject 29M) instead of dense
- Attention mask: each token sees 32 local + 8 random + its neighbours in the graph
- Computation: instead of `Q @ K.T` (n²), multiplication of a sparse matrix by a vector (n × k)
- The rest: the baseline

**Expected results:**

| Metric | Baseline | Expected in experiment D | Justification |
|---|---|---|---|
| Loss after 1 epoch | 4.2–4.5 | 4.4–4.7 | sparsity lowers accuracy |
| Loss after 5 epochs | 3.4–3.7 | 3.5–3.9 | slightly worse in quality |
| Tokens per second | 50,000–80,000 | 120,000–200,000 | ~2.5× speed-up |
| Time of 1 epoch | 4–6 hours | 1.5–2.5 hours | the main gain in speed |
| Memory use | 12 GB | 4–6 GB | a sparse matrix = less memory |
| Loss in a long context | good | worse | the model does not see distant tokens |

**Key question:** a loss of ~0.1–0.2 in quality: is it worth a 2.5× speed-up? For most tasks, yes.

---

### Experiment E — SVD initialization + periodic SVD compression of weights (brick E)

**What changes:** weight initialization and periodic compression.

**Configuration:**
- Initialization: the weights of the embedding layer are initialized through a truncated SVD of the PMI matrix (Pointwise Mutual Information, a measure of the strength of association between tokens)
- Periodic compression: every 1000 steps, a truncated SVD of rank 128 on all Q, K, V matrices in attention (subproject 28M, 30M)
- After compression: the weights are replaced by the approximation, and training continues

**Expected results:**

| Metric | Baseline | Expected in experiment E | Justification |
|---|---|---|---|
| Loss after 1 epoch | 4.2–4.5 | 3.7–4.0 | a good initialization gives a head start |
| Loss after 5 epochs | 3.4–3.7 | 3.3–3.6 | better or comparable |
| Time to compute the PMI matrix | — | 20–40 min | once, on the dataset |
| SVD overhead every 1000 steps | — | +3–5% of time | the operation is fast, the weights are small |
| Model size after compression | 200 MB | 60–80 MB | SVD compresses the Q/K/V matrices 3–4× |
| Inference quality after compression | baseline | -1.5% perplexity | a small loss at 3× compression |

**Key question:** SVD initialization through PMI is essentially GloVe/Word2Vec style. Does it speed up the first epochs significantly?

---

### Experiment F — Hierarchical token families (brick F)

**What changes:** the vocabulary size and the structure of prediction.

**Configuration:**
- K-Means clusters 50,257 BPE tokens into 5,000 families (subproject 14)
- Apriori finds ~2,000 frequent meta-tokens (subproject 18): "New_York", "machine_learning", "in_the"
- Final vocabulary: 5,000 families × 10 tokens per family = hierarchical prediction
- Prediction: first a softmax over 5,000 (family), then a softmax over ~10 (token inside the family)
- Sequence length: Apriori meta-tokens shorten the length by 15–25%

**Expected results:**

| Metric | Baseline | Expected in experiment F | Justification |
|---|---|---|---|
| Loss after 5 epochs | 3.4–3.7 | 3.5–3.8 | the hierarchy is slightly worse than flat |
| Tokens per second | 50,000–80,000 | 90,000–130,000 | shorter sequences |
| Time of 1 epoch | 4–6 hours | 2.5–4 hours | ~1.5× speed-up |
| Clustering time (K-Means) | — | 30–60 min | once |
| Sequence length | 512 tokens | 380–440 tokens | meta-tokens shorten it |
| Softmax layer size | 200 MB | 40 MB | 5000 classes instead of 50257 |

---

### Experiment G — Combination of all bricks (A+B+D+E+F)

**What changes:** everything at once.

**Configuration:**
- Tokens: semantic objects (A) + hierarchical families (F)
- Storage: Graph RAG (B) + Zstandard compression (C)
- Architecture: sparse attention (D) + SVD compression of weights (E)

**Expected results:**

| Metric | Baseline | Expected in experiment G | Risk |
|---|---|---|---|
| Loss after 5 epochs | 3.4–3.7 | 3.2–3.5 | may be worse because of F |
| Tokens per second | 50,000–80,000 | 180,000–280,000 | difficult debugging |
| Time of 1 epoch | 4–6 hours | 0.8–1.5 hours | **3–5× speed-up** |
| Dataset size | 450 MB | 400–600 MB | A increases it, C decreases it |
| Model size | 200 MB | 50–70 MB | E+F compress strongly |
| Peak RAM use | 12 GB | 3–5 GB | sparsity frees memory |

---

## Dataset: WikiText-103

**Where to download it:** `https://blog.salesforceairesearch.com/the-wikitext-long-term-dependency-language-modeling-dataset/`\
Or through HuggingFace Datasets (Apache 2.0): `datasets.load_dataset("wikitext", "wikitext-103-v1")`

**Composition:**

| Split | Articles | Tokens | Size |
|---|---|---|---|
| Train | 28,475 | 103,227,021 | ~500 MB of text |
| Validation | 60 | 217,646 | ~1 MB |
| Test | 60 | 245,569 | ~1 MB |

**Standard benchmark metrics on WikiText-103:**
- LSTM baseline: perplexity ~48 (trained for 10 epochs)
- GPT-2 small (117M parameters): perplexity ~29
- Our base model (50M parameters): we expect a perplexity of ~80–120

---

## Code structure of the experimental system

```
LlmFromScratch.sln
└── ExperimentRunner/              ← a new project for the experiments
    ├── Fabric/
    │   ├── IExperimentConfig.cs   — configuration of one experiment
    │   ├── IMetricsRecorder.cs    — writing metrics to a file
    │   └── IDatasetProvider.cs    — access to WikiText-103
    ├── Experiments/
    │   ├── BaselineExperiment.cs  — experiment 0
    │   ├── SemanticTokenExperiment.cs   — experiment A
    │   ├── GraphRagDatasetExperiment.cs — experiment B
    │   ├── CompressionExperiment.cs     — experiment C
    │   ├── SparseAttentionExperiment.cs — experiment D
    │   ├── SvdCompressionExperiment.cs  — experiment E
    │   ├── HierarchicalTokenExperiment.cs — experiment F
    │   └── CombinedExperiment.cs        — experiment G
    ├── Metrics/
    │   ├── ExperimentMetrics.cs   — all metrics of one run
    │   ├── MetricsComparer.cs     — comparison of two runs
    │   └── MetricsReporter.cs     — output of the summary table
    ├── Pipeline/
    │   ├── ExperimentPipeline.cs  — launching a series of experiments
    │   └── ExperimentRunner.cs    — orchestrator
    └── Tests/
        ├── PerplexityTests.cs
        ├── SpeedBenchmarkTests.cs
        └── StorageBenchmarkTests.cs
```

### Structure of ExperimentMetrics

```csharp
// ExperimentMetrics contains all measurements of one experiment.
// Written during and after training, not post-hoc.
public record ExperimentMetrics
{
    // Name of the experiment for reports
    public required string ExperimentName { get; init; }

    // When the experiment started and ended (UTC)
    public DateTime StartedAt { get; init; }
    public DateTime FinishedAt { get; init; }

    // --- MODEL QUALITY ---

    // Loss on the training set after each epoch
    // lossHistory[0] = loss after 1 epoch, lossHistory[4] = after 5 epochs
    public List<double> LossAfterEachEpoch { get; init; } = new();

    // Perplexity on the WikiText-103 test set after the final training
    // Lower perplexity = better (the model predicts the next token better)
    public double TestPerplexity { get; init; }

    // --- SPEED ---

    // Average number of tokens processed per second during training
    // (measured on steps 100–200 to exclude the warm-up of the JIT compiler)
    public double AverageTokensPerSecond { get; init; }

    // Full tokenization time of the dataset in seconds (a one-time operation)
    public double TokenizationTimeSeconds { get; init; }

    // Full training time of all epochs in seconds
    public double TotalTrainingTimeSeconds { get; init; }

    // --- STORAGE ---

    // Size of the whole dataset on disk after tokenization (megabytes)
    public double DatasetSizeOnDiskMegabytes { get; init; }

    // Size of the final model checkpoint (megabytes)
    public double CheckpointSizeMegabytes { get; init; }

    // Peak main memory use during training (gigabytes)
    public double PeakMemoryUsageGigabytes { get; init; }

    // --- ADDITIONAL CHARACTERISTICS ---

    // Size of the token vocabulary
    public int VocabularySize { get; init; }

    // Average sequence length in tokens after tokenization
    public double AverageSequenceLength { get; init; }

    // Dataset compression ratio (1.0 = no compression, 4.0 = 4 times smaller)
    public double DatasetCompressionRatio { get; init; }

    // Model compression ratio relative to the baseline (1.0 = the same as the baseline)
    public double ModelCompressionRatio { get; init; }
}
```

---

## Summary table of the expected results of all experiments

| Experiment | What changes | Perplexity (↓ better) | Tokens/s (↑ better) | Dataset MB | Model MB | RAM GB |
|---|---|---|---|---|---|---|
| 0 — Baseline | nothing | 80–120 | 50–80K | 450 | 200 | 12 |
| A — Semantic tokens | tokens → objects | **65–95** | 40–70K | 1600 | 210 | 13 |
| B — Graph RAG | batching by the graph | 70–110 | 40–65K | 2500 | 200 | 15 |
| C — Compression | storage is compressed | 80–120 | 48–75K | **90–130** | **55–80** | 12 |
| D — Sparse attention | sparse attention | 85–130 | **120–200K** | 450 | 200 | **4–6** |
| E — SVD compression | SVD initialization+compression | 70–105 | 50–82K | 450 | **60–80** | 12 |
| F — Token families | hierarchical families | 85–130 | 90–130K | 450 | **40** | 8 |
| G — All combined | everything together | **65–100** | **180–280K** | 400–600 | **50–70** | **3–5** |

**Key to the bold:** the best result in each column.

---

## Order of running the experiments and recommendations

### Recommended order (from simple to complex)

1. **First run C (Compression)** — zero risk of quality degradation, and we immediately get a 3–5× compression of the storage. A good starting point.

2. **Then D (Sparse Attention)** — gives a 2.5× speed-up with a small loss of quality. It allows the other experiments to be iterated faster.

3. **Then F (Token Families)** — K-Means clustering is a simple operation. A 1.5× speed-up without a complex pipeline.

4. **Then A (Semantic Tokens)** — harder to implement, requires FrameNet/SRL annotation, but gives the best quality gain.

5. **Then E (SVD)** — requires precomputing the PMI matrix.

6. **Then B (Graph RAG)** — the hardest to debug, requires the full pipeline.

7. **Finally G (Combined)** — only after all the separate experiments have given stable results.

---

## Additional tests for checking the hypotheses

### Test 1 — Semantic understanding vs perplexity

**Problem:** perplexity measures the prediction of the next token, not the understanding of meaning. Experiments A and B may improve understanding without improving perplexity.

**Additional metrics:**
- Winograd Schema Challenge (WinoGrad, a test of resolving pronoun references that requires common sense): we expect +5–10% for experiment A vs the baseline
- Simple Question Answering on WikiText: we expect +3–8% for experiment B
- Cloze test (restoring missing words): standard

### Test 2 — Training stability with a small amount of data

WikiText-103 is large. A test on small data (10,000 articles instead of 103M tokens):
- We expect: experiment A (semantics) should work significantly better with small data
- Experiment B (Graph RAG) should help with few-shot thanks to smart batching

### Test 3 — Time to reach the target perplexity

Instead of a fixed number of epochs, measure how much time each experiment needs to reach a perplexity of 100:

| Experiment | Expected time to perplexity = 100 |
|---|---|
| 0 Baseline | 2.5–3 hours |
| A Semantic | 1.2–1.8 hours |
| D Sparse | 1.0–1.5 hours |
| G Combined | 0.4–0.8 hours |

---

## Plan Review Checks

**Goal delivery check:** all 6 approaches from the task statement are covered:
1. Conversion of the dataset into object form → experiment A (subprojects 28S–31S) ✓
2. Using objects as tokens → experiment A + F ✓
3. Efficient matrix algorithms → experiment D + E (subprojects 28M, 29M, 30M) ✓
4. Graph RAG storage with compression → experiment B + C (subprojects 08, 24–27) ✓
5. Strengthening links with algorithms → experiment A+B (subprojects 07, 18, 14) ✓
6. Compiling tokens into families → experiment F (subprojects 14, 18) ✓

**Count accuracy check:** 7 experiments (0 + A through G), a full comparison table. ✓

**Dataset:** WikiText-103, open license, a standard benchmark. ✓

---

*Experimental plan v1.0 — describes the assembly from subprojects 00–31S to speed up LLM training. Does not concern XIIGen.*
