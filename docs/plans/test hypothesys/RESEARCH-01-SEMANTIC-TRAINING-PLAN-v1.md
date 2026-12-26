# Accelerating language-model training through semantic objects
## Research plan: a Lego assembly from existing subprojects

**Project:** llm-mvp-core — research subproject Research-01
**Language:** C# / .NET 9
**Dataset:** WikiText-103 (open, MIT, 103M tokens, annotated English text)
**This document does not concern XIIGen.**

---

## The main hypothesis

Standard language-model training works with **flat sequences of byte tokens**. Each token is a number without meaning. The model itself must learn that «attacked», «struck», «assaulted» mean something similar.

We test: what if the tokens already carry a semantic structure? If instead of «attacked» the model sees the object `{family: Assault, role: Action, links: [agent, victim]}`, will it learn the semantic relations faster? And if the weight matrices are stored in sparse/low-rank form from the first step, will training need less memory?

---

## Experiment architecture: what we assemble it from

```
Subproject 01 — BPE Tokenizer          → base tokenizer (control group)
Subproject 28 — FrameNet               → semantic frames for tokens
Subproject 29 — SRL                    → roles of tokens in events
Subproject 30 — WordNet                → synonym groups
Subproject 31 — AMR                    → abstract meaning graph
Subproject 32 — Universal Dependencies → syntactic dependencies
Subproject 28 (matrices) — Decomposition → efficient matrix operations
Subproject 29 (matrices) — Sparse      → compact storage
Subproject 30 (matrices) — Low-rank    → compression of neural-network weights
Subproject 08 — GraphRAG               → storing the relations between tokens
Subproject 06 — VectorSearch           → search for semantically close tokens
Subproject 24-27 — Compression         → compression of training data
```

---

## Six experiments

### Experiment 0 — Control group (Baseline)

**What we do:** the standard pipeline without changes.
- Tokenization: BPE, vocabulary of 50000 tokens
- Storage: flat .npy files with uint16 tokens
- Matrices: dense float32
- Training: AdamW, cosine learning-rate schedule
- Architecture: GPT-2 small (12 layers, 117M parameters)
- Dataset: WikiText-103 train split (103M tokens)

**Expected figures (from publications):**
- Time of one training step: ~120 ms on CPU
- Memory during training: ~4 GB RAM
- Dataset storage: ~200 MB (.npy, uint16)
- Model weight storage: ~460 MB (float32)
- Perplexity (a quality measure: the lower, the better) after 10000 steps: ~35
- Perplexity after 100000 steps: ~22

---

### Experiment 1 — Semantic objects instead of BPE tokens

**Hypothesis:** if every token is already labelled with a semantic family, the model will learn the structure of meaning faster and with fewer steps.

**Pipeline:**

```
Step 1: WikiText-103 → BPE tokenization (subproject 01)
         Output: sequences of numbers [3421, 892, 11043, ...]

Step 2: Each token → SemanticAnnotator (subprojects 28-32)
         For each word:
           - FrameNet: which frame it belongs to (if any)
           - SRL: role in the nearest event (A0/A1/V/AM-LOC/...)
           - WordNet: ID of the synonym group
           - Universal Dependencies: syntactic function
         Output: SemanticToken {
           bpe_id: 3421,
           frame_id: 142,        // "Attack" = 142
           srl_role: 0,          // A0 = agent
           synset_id: 8821,      // "attack.v.01"
           dep_rel: 2,           // nsubj
         }

Step 3: SemanticToken → composite vector
         Instead of one number (3421): a vector of 5 numbers [3421, 142, 0, 8821, 2]
         Each field gets its own embedding (a representation table)
         Final embedding = sum or concat of these five vectors

Step 4: Training the same GPT-2 small architecture
         But the input embeddings now include semantics
```

**Expected figures:**

| Metric | Control (E0) | Expectation (E1) | Source of the expectation |
|---|---|---|---|
| Dataset annotation time | — | 45–90 minutes | SRL ~15 ms/sentence × 1M sentences |
| Size of the annotated dataset | 200 MB | 800 MB–1.2 GB | 5 fields instead of 1 |
| Time of one step | 120 ms | 130–140 ms | embedding lookup is slightly more complex |
| Training memory | 4 GB | 4.3–4.8 GB | additional embedding tables |
| Perplexity at 10000 steps | ~35 | **~28–31** | analogues: BERT-style token enrichment |
| Perplexity at 100000 steps | ~22 | **~17–20** | semantic tokens = a better initial approximation |

**Uncertainty:** how well FrameNet covers WikiText-103. We expect ~60-70% of tokens with a semantic annotation. The rest are ordinary BPE.

---

### Experiment 2 — Sparse attention matrices

**Hypothesis:** in the attention mechanism most weights are close to zero. If the attention matrices are stored in a sparse format (CSR) with a zeroing threshold, less memory will be needed without a substantial loss of quality.

**Pipeline:**

```
Standard attention matrix (Attention Matrix):
  Size: [batch=4, heads=12, seq=2048, seq=2048]
  float32: 4 × 12 × 2048 × 2048 × 4 bytes = 805 MB per step

CSR-sparse attention matrix:
  Step 1: Standard softmax → attention weights
  Step 2: Zero all weights < threshold (threshold = 0.01)
  Step 3: Convert to CSR format (subproject 29 matrices)
  Result: typically 5-15% non-zero elements
```

**How this works together with gradient backpropagation:**

```
Forward pass (Forward):
  scores = Q × K^T / sqrt(d)     → dense matrix
  weights = softmax(scores)       → dense matrix
  sparse_weights = threshold(weights, 0.01) → CSR matrix
  output = sparse_weights × V    → dense result

Backward pass (Backward):
  gradient through CSR multiplication (subproject 29 matrices)
  zeroed positions get no gradient
  → implicit regularisation (similar to Dropout)
```

**Expected figures:**

| Metric | Control (E0) | Expectation (E2) | Source |
|---|---|---|---|
| Attention matrix memory | 805 MB/step | **80–200 MB** | typically 5-15% non-zero |
| Attention multiplication time | 100% | 60–80% | CSR × dense is faster at <20% non-zero |
| Quality loss (perplexity) | ~22 | ~22–24 | <5% loss at threshold 0.01 |
| Total memory | 4 GB | **2.8–3.2 GB** | savings on the attention matrices |

---

### Experiment 3 — Low-rank weights from the first step

**Hypothesis:** the projection matrices in a transformer (Q, K, V, output, FFN) have rapidly decreasing singular values even at the start of training. If they are initialised in low-rank form (A×B instead of W), less memory is needed, and training can move through a «smoother» parameter space.

**Difference from LoRA (subproject 10):** LoRA adds a low-rank adapter on top of a finished model. We store all weights in low-rank form from the very start: there is no «base» and no «adapter» part.

**Pipeline:**

```
Standard Q projection:
  W_Q: [4096 × 4096] = 67M numbers = 268 MB

Low-rank Q projection (rank K=128):
  A_Q: [4096 × 128]   = 524K numbers
  B_Q: [128 × 4096]   = 524K numbers
  Total: 1.05M numbers = 4.2 MB (64 times smaller)

Forward pass:
  q = x × A_Q × B_Q  (two small multiplications instead of one big one)

Initialisation:
  A_Q: random normal (Kaiming standard)
  B_Q: zeros (so that at the start A_Q × B_Q = 0)

Gradients:
  dL/dA = (dL/d(AB)) × B^T
  dL/dB = A^T × (dL/d(AB))
  (the same formulas as in subproject 10 LoRA)
```

**Expected figures:**

| Metric | Control (E0) | K=64 (E3a) | K=128 (E3b) | K=256 (E3c) |
|---|---|---|---|---|
| Model parameters | 117M | 29M | 47M | 70M |
| Weight memory | 460 MB | 115 MB | 188 MB | 280 MB |
| Step time | 120 ms | 85 ms | 95 ms | 108 ms |
| Perplexity 100K steps | ~22 | ~27 | ~24 | ~23 |
| Quality crossover point | — | never | ~200K steps | ~120K steps |

---

### Experiment 4 — Compressed token graph in RAG

**Hypothesis:** store the training data not as a flat list of tokens but as a graph with semantic relations. When a batch is loaded, get not just tokens but tokens + their neighbourhood in the graph. The graph is compressed by the algorithms of subprojects 24-27.

**Pipeline:**

```
Standard storage (baseline):
  shard_0000.npy: [T1, T2, T3, T4, T5, ...] = a flat uint16 array

Graph storage (E4):
  Nodes = SemanticToken (from E1): {bpe_id, frame_id, synset_id}
  Edges = relations between tokens:
    - "close in the text" (up to 5 positions) → weight proportional to the frequency of co-occurrence
    - "same WordNet synset" → weight 0.9
    - "same FrameNet frame" → weight 0.8
    - "UD syntactic dependency" → weight by relation type
  Storage: GraphRAG (subproject 08) + LZ4 compression (subproject 24)

Batch loading:
  1. Random start position
  2. An ordinary sequence of length 2048
  3. For each token: its K nearest neighbours in the graph (K=8)
  4. The neighbours are added to the context through cross-attention or positional bias

Sizes:
  WikiText-103: ~1M unique sentences, ~15M unique token pairs
  Graph without compression: ~15M edges × 16 bytes = ~240 MB
  After LZ4: ~80-120 MB (text data compresses well)
```

**Expected figures:**

| Metric | Control (E0) | Expectation (E4) |
|---|---|---|
| Dataset storage | 200 MB | 280–350 MB (graph + LZ4) |
| Graph build time | — | 2–4 hours (once) |
| Batch load time | 1–3 ms | 5–15 ms (graph traversal) |
| Quality after 10K steps | ~35 | **~26–30** |
| Quality after 100K steps | ~22 | **~16–19** |
| Training memory | 4 GB | 4.5–5 GB |

---

### Experiment 5 — Full stack (all improvements together)

**Hypothesis:** the combination of all improvements gives a synergistic effect: semantic tokens + sparse attention matrices + low-rank weights + graph storage.

**Architecture:**

```
                    ┌─────────────────────────────────────────┐
                    │   TRAINING PIPELINE (Experiment 5)      │
                    └─────────────────────────────────────────┘

 WikiText-103        BPE (01)        Semantic (28-32)    GraphRAG (08)
 Raw text       →   Tokens      →   SemanticToken    →  Graph + LZ4(24)
                                                              │
                    ┌─────────────────────────────────────────┘
                    │   Batch loading + neighbours from the graph
                    ↓
              Semantic Embedding
              (bpe + frame + role + synset + dep)
                    │
                    ↓
              Transformer with low-rank weights (30)
              12 layers, each projection = A×B, K=128
                    │
                    ↓
              Attention mechanism with a threshold (29)
              CSR format, threshold 0.01
                    │
                    ↓
              AdamW on low-rank gradients
                    │
                    ↓
              Weights are saved as A,B pairs
              + LZ4 compression of checkpoints
```

**Expected figures:**

| Metric | Control (E0) | Full stack (E5) | Improvement |
|---|---|---|---|
| Training memory | 4.0 GB | **2.2–2.8 GB** | −35–45% |
| Time of one step | 120 ms | **90–105 ms** | −12–25% |
| Weight storage | 460 MB | **195–230 MB** | −50% |
| Dataset storage | 200 MB | 350 MB | +75% (graph) |
| Perplexity 10K steps | ~35 | **~24–27** | −23–31% |
| Perplexity 100K steps | ~22 | **~15–18** | −18–32% |
| Steps to perplexity 25 | ~15K | **~7–10K** | −33–53% |

---

## Datasets

### Main: WikiText-103

```
Source: https://huggingface.co/datasets/wikitext (licence CC BY-SA 4.0)
Size: 103M tokens, ~28K Wikipedia articles
Format: train.txt, valid.txt, test.txt
Why it fits:
  - Well annotated: FrameNet, SRL, WordNet cover English text
  - Standard benchmark (easy to compare with publications)
  - Reasonable size: a small model can be trained in a few hours
  - Structured text: Wiki articles have clear semantics
```

### Additional, for checking quality: Penn Treebank (WSJ section)

```
Source: https://catalog.ldc.upenn.edu/LDC99T42 (free for research)
Why it fits:
  - Already labelled with Universal Dependencies (subproject 32)
  - Already labelled with SRL through PropBank (subproject 29)
  - Allows comparing our annotations with the reference ones
```

### Code-specific: CodeSearchNet (for testing on code)

```
Source: https://github.com/github/CodeSearchNet (MIT)
Size: 2M functions in 6 languages (Python, Java, Go, PHP, Ruby, JavaScript)
Why it fits:
  - Our project generates code: it needs to be checked on code
  - Roslyn AST from subproject 23 gives structural annotations
  - Universal Dependencies works for code through tree-sitter
```

---

## File structure of the experiment

```
Research-01/
├── Baseline/
│   ├── BaselineTokenizer.cs          — BPE from subproject 01
│   ├── BaselineDataLoader.cs         — loading of .npy shards from subproject 02
│   ├── BaselineTransformer.cs        — standard transformer from subproject 03
│   └── BaselineBenchmark.cs          — run and measurement of all metrics
├── Experiment1_SemanticTokens/
│   ├── SemanticAnnotationPipeline.cs — calls subprojects 28-32 for the whole dataset
│   ├── SemanticEmbedding.cs          — five embedding tables + their combination
│   ├── SemanticDataLoader.cs         — loading of annotated tokens
│   └── Experiment1Benchmark.cs
├── Experiment2_SparseAttention/
│   ├── SparseAttentionLayer.cs       — CSR matrices from subproject 29 (matrices)
│   ├── AttentionThreshold.cs         — zeroing threshold for attention weights
│   └── Experiment2Benchmark.cs
├── Experiment3_LowRankWeights/
│   ├── LowRankLinear.cs              — replaces Linear with A×B from subproject 30
│   ├── LowRankTransformer.cs         — transformer with low-rank weights
│   └── Experiment3Benchmark.cs
├── Experiment4_GraphRAG/
│   ├── TokenGraphBuilder.cs          — builds the graph from SemanticToken
│   ├── GraphAwareDataLoader.cs       — loading with neighbours from subproject 08
│   ├── GraphCompressor.cs            — LZ4 compression of the graph from subproject 24
│   └── Experiment4Benchmark.cs
├── Experiment5_FullStack/
│   ├── FullStackPipeline.cs          — all improvements together
│   └── Experiment5Benchmark.cs
├── Benchmarks/
│   ├── IBenchmark.cs                 — interface: RunAsync() → BenchmarkResult
│   ├── BenchmarkResult.cs            — all metrics of one run
│   ├── BenchmarkRunner.cs            — sequential run of all experiments
│   └── BenchmarkReport.cs            — output of the comparison table
└── Data/
    ├── download_wikitext103.sh        — dataset download script
    └── preprocess.sh                  — preprocessing script
```

---

## Risks and questions without an answer

### Risk 1: FrameNet / SRL coverage may turn out to be low

If only 40% of the tokens get a semantic annotation, the improvement will be smaller than expected. Mitigation: add a fallback: for unfamiliar words use the nearest WordNet synset found by vector search (subproject 06).

### Risk 2: The neighbour graph increases the computational cost

Cross-attention to neighbours from the graph = additional matrix multiplications. It needs profiling, and K (the number of neighbours) must be tuned; we try K=4, K=8, K=16.

### Risk 3: Low-rank weights may not converge without warm-up

At K=64 the model may get stuck in a bad minimum in the initial steps. Mitigation: a warm start: the first 1000 steps with K=256, then a smooth reduction to K=64.

### Open question: Optimal combination of the five semantic vectors

Summation (sum) vs concatenation (concat) vs a learned weighted combination. All three variants need to be tested within E1.

---

## Order of implementation

| Priority | Experiment | Based on | Days |
|---|---|---|---|
| 1 | Baseline (E0) | Subprojects 01-04 (already done) | 3–4 |
| 2 | Semantic tokens (E1) | Subprojects 28-32 | 7–10 |
| 3 | Sparse attention (E2) | Subproject 29 matrices | 4–5 |
| 4 | Low-rank weights (E3) | Subproject 30 matrices | 5–6 |
| 5 | Graph storage (E4) | Subprojects 08, 06, 24 | 8–12 |
| 6 | Full stack (E5) | All previous ones | 3–4 |
| **Total** | | | **30–41 days** |

Each experiment is run against Baseline. The results are published in the BenchmarkReport table after each experiment: we do not wait for full completion.

---

## How to run

```bash
# Download WikiText-103
cd Research-01/Data && bash download_wikitext103.sh

# Run only Baseline (fast, ~2 hours on CPU)
dotnet run --project Research-01 -- --experiment 0 --steps 10000

# Run E1 with semantic tokens
dotnet run --project Research-01 -- --experiment 1 --steps 10000

# Run all experiments sequentially
dotnet run --project Research-01 -- --experiment all --steps 10000

# Generate the comparison report
dotnet run --project Research-01 -- --report
```

---

## Expected form of the final report

```
┌─────────────────────────────────────────────────────────────────────────────┐
│           LlmFromScratch Research-01 — Comparative report                   │
│           Dataset: WikiText-103, 10000 steps, batch_size=4, seq_len=512     │
├──────────┬──────────┬──────────┬──────────┬──────────┬──────────────────────┤
│ Metric   │ E0 Base  │ E1 Seman │ E2 Sparse│ E3 LowRk │ E5 Full Stack        │
├──────────┼──────────┼──────────┼──────────┼──────────┼──────────────────────┤
│ Perplex. │ 35.2     │ 28.8 ▼18%│ 35.1 ≈   │ 32.1 ▼9% │ 25.4 ▼28%            │
│ Mem.  GB │ 4.0      │ 4.4 ▲10% │ 2.9 ▼27% │ 2.5 ▼38% │ 2.3 ▼42%             │
│ ms/step  │ 120      │ 128 ▲7%  │ 95 ▼21%  │ 88 ▼27%  │ 98 ▼18%              │
│ Wts. MB  │ 460      │ 460 ≈    │ 460 ≈    │ 188 ▼59% │ 195 ▼58%             │
│ Dataset  │ 200 MB   │ 900 MB   │ 200 MB   │ 200 MB   │ 920 MB               │
└──────────┴──────────┴──────────┴──────────┴──────────┴──────────────────────┘
```

---

*Plan version 1.0 — Research subproject Research-01 · does not concern XIIGen*
