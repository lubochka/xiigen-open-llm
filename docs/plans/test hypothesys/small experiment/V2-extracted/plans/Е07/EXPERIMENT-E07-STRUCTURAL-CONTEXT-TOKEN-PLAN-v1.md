# E07 — Structural context token: a token + its place in the world of code
## Separate experiment plan · LlmFromScratch.sln

**ID:** E07-STRUCTURAL-CONTEXT-TOKEN\
**Type:** a new approach, a synthesis of E01–E06 + Graph RAG + X-03 (astrocytic layer)\
**Related subprojects:** 07.GraphEngine, 08.GraphRag, 13.CodeOptimizer, 33.CodeCompletion

---

## Main idea

A token is not just the number 4821. A token is a node in several intersecting structures at the same time:

```
In the byte sequence:          position 1847 in the file
In the syntax tree:            a leaf at depth 3, a child of ClassDeclaration
In the file graph:             belongs to file 7 of 195
In the call graph:             receives data from the tokens [3421, 8912]
In the space of meanings:      cluster 12 (K-Means), frame 142 (FrameNet)
```

If the matrix is trained knowing all these dimensions at once — the model does not spend iterations on "discovering" a structure that is already known.

---

## Structure of the enriched token

```csharp
// StructuralToken — a token with the full structural context.
// Each field is responsible for one dimension of the space in which the token lives.
public readonly record struct StructuralToken
{
    // The original BPE identifier — as before
    public int BpeId { get; init; }

    // Type of the AST node (from E01): MethodDeclaration, IfStatement, ReturnStatement...
    // This is "what this token is" in the syntactic sense
    public short AstNodeType { get; init; }

    // Type of the PARENT AST node: in which node we are right now
    // "IfStatement.Condition" differs from "MethodBody" — a different context
    public short AstParentType { get; init; }

    // Depth in the syntax tree: 0 = root, 8 = deeply nested
    // Shallow nodes (classes, methods) vs nested ones (expressions, conditions)
    public byte AstDepth { get; init; }

    // File identifier: from which file this token is
    // Lets the model know "this is from the same file as the previous token"
    public short FileId { get; init; }

    // Nesting depth of scopes: the number of { } around it
    public byte ScopeDepth { get; init; }

    // PageRank score of this token/method in the call graph (from E06)
    // Importance in the architecture: high = many places depend on this
    public float PageRankScore { get; init; }

    // Incoming data flow: which tokens pass data INTO THIS token
    // At most 4 incoming ones, packed into one long for compactness
    public long DataFlowInPacked { get; init; }

    // Semantic cluster (from K-Means, E05 idea): which family of meaning it belongs to
    public short SemanticClusterId { get; init; }
}
```

**How it is stored:** not as an object in memory during inference, but as a set of parallel arrays (SoA — Structure of Arrays). One array for bpe_id, one for ast_type, one for depth, etc. When a batch is loaded — concatenate the needed dimensions.

---

## How to train the matrix with these connections

### Option A — Additive embedding (the simplest, start with this one)

Each dimension has its own separate embedding table:

```csharp
// CompositeEmbedding computes the embedding of a token as the sum of the components.
// Each dimension has its own table — they can be trained jointly or separately.
public class CompositeEmbedding
{
    // Main table for BPE tokens: vocab_size × hidden_dim
    private readonly Embedding BpeEmbedding;

    // Table for AST node types: ~200 types × hidden_dim
    // Much smaller than BPE — but it encodes the structure
    private readonly Embedding AstTypeEmbedding;

    // Table for parent nodes: ~200 types × hidden_dim
    private readonly Embedding ParentTypeEmbedding;

    // Table for the tree depth: 0–20 × hidden_dim
    // "The deeper, the more concrete" — this is structural semantics
    private readonly Embedding DepthEmbedding;

    // Table for files: num_files × hidden_dim
    // Tokens from one file should gravitate towards each other
    private readonly Embedding FileEmbedding;

    // Scalar projection layer for continuous values (pagerank, data_flow)
    private readonly Linear ContinuousProjection;

    // Compute the embedding of a token as the sum of all components
    // A sum because each dimension adds information independently
    // (similar to how BERT sums token + position + segment embeddings)
    public Tensor Compute(StructuralToken token)
    {
        var embedding =
            BpeEmbedding.Forward(token.BpeId)
            + AstTypeEmbedding.Forward(token.AstNodeType)
            + ParentTypeEmbedding.Forward(token.AstParentType)
            + DepthEmbedding.Forward(token.AstDepth)
            + FileEmbedding.Forward(token.FileId);

        // Add the continuous signals (PageRank, data_flow) through a projection
        var continuous = new float[] { token.PageRankScore, token.ScopeDepth };
        embedding = embedding + ContinuousProjection.Forward(continuous);

        return embedding;
    }
}
```

**Why the sum works:** each component adds an independent dimension of information. The model learns what weight to give each component through backpropagation of the error. The BPE component will get a large weight for semantic content, the AstType component for the syntactic structure.

### Option B — Graph attention on structural connections

Instead of summing: build a graph where tokens are connected by structural edges, apply a Graph Attention Network.

Graph edges:
```
parent_of:     token → its parent in the AST tree
same_file:     tokens from one file
data_flows_to: token A → token B (data flows from A to B)
same_scope:    tokens at the same nesting depth
```

Attention in the transformer then works not only by position, but also by structural connections — like the sparse mask from E03, but derived from the structure of the code, not from the position.

### Option C — Structure-directed batching ("put next to each other")

The most interesting and the newest option. We do not change the architecture — we change how batches are composed.

**Standard batching:** we take consecutive tokens from a file.
```
Context window: [t1, t2, t3, t4, t5, t6, t7, t8]
A linear sequence — the model sees only the nearest neighbours.
```

**Structural batching:**
```
For each target token t_target:
  1. Find its structural neighbours: tokens with the same parent, the same data_flow, the same file
  2. Compose the context window from THESE tokens, even if they are far away in the linear text
  3. t_target sees: [t_parent, t_sibling_3, t_sibling_7, t_data_flow_source, t_same_scope_5]

Graph RAG during training, not during inference.
```

This means that the model learns on the "right" dependencies at once, and does not discover them gradually over many iterations.

---

## Markov check (without a neural network, from RESEARCH-04)

Before training starts — a quick check through a multidimensional N-gram model:

**Baseline (E03):** `P(next_token | prev_bpe_id)` — bigram on BPE tokens

**Enhanced E07:** `P(next_token | prev_bpe_id, prev_ast_type, prev_parent_type, prev_depth, prev_file_id)`

```csharp
// MultidimensionalNGram — a Markov chain on several dimensions at once.
// If this improves accuracy → it will also improve the neural network (RESEARCH-04).
public class MultidimensionalNGram
{
    // Transition table: (bpe, ast_type, depth) → {next_bpe → count}
    // Key = a tuple of several dimensions of the current state
    private readonly Dictionary<(int bpe, short ast, byte depth), Dictionary<int, int>> transitions;

    // Predict the next token knowing the current BPE + AST type + depth
    public int Predict(int currentBpe, short currentAst, byte currentDepth)
    {
        var key = (currentBpe, currentAst, currentDepth);

        if (!transitions.TryGetValue(key, out var nextTokenCounts))
        {
            // If there are no statistics for this combination — fall back to a simple bigram
            return BigramFallback(currentBpe);
        }

        // Return the most frequently occurring next token
        return nextTokenCounts.OrderByDescending(kv => kv.Value).First().Key;
    }
}
```

**Expectation:** adding ast_type and depth to the context should reduce the perplexity by 15–30% compared with a pure BPE bigram — because "MethodDecl at depth 3" predicts the next token better than just "4821".

---

## Unique scaling axis: the information value of each dimension

Each tier adds ONE new dimension and measures how much it improves the perplexity:

### Tier 1 — +ast_type (< 5 seconds)

**Dataset:** `01.Tokenizer`\
**New dimension:** ast_node_type\
**Question:** how much does knowing the node type improve the bigram?\
**Expectation:** -15–25% perplexity (vocabulary 300 BPE → 73 AST types, from the E01 sample)

---

### Tier 2 — +ast_parent (< 20 seconds)

**Dataset:** 6 subprojects\
**New dimension:** add ast_parent_type to the context\
**Question:** does knowing the parent node help more than just the type of the current one?\
**Expectation:** another -5–15% perplexity (the parent context carries additional information)

---

### Tier 3 — +depth + file_id (< 2 minutes)

**Dataset:** all subprojects\
**New dimensions:** ast_depth + file_id\
**Question:** knowing which file a token is from and how deep it is — does this improve the prediction?\
**Expectation:** the file improves it for cross-file patterns; the depth helps for nested structures\
**Important test:** the information gain of each dimension separately

---

### Tier 4 — +data_flow + pagerank (< 10 minutes)

**Dataset:** all subprojects + the call graph\
**New dimensions:** data_flow_in + pagerank_score\
**Question:** these are the most expensive dimensions (the Roslyn graph is needed) — do they pay off?\
**Expectation:** data_flow gives a good improvement for method calls; pagerank helps less

---

### Tier 5 — structural batching (< 30 minutes)

**Dataset:** all subprojects\
**Change:** apply option C (structure-directed batches)\
**Question:** does putting structurally close tokens next to each other speed up training?\
**Expectation:** yes — the perplexity after 100 steps must be lower than with linear batching

---

## Information contribution of each dimension (table to fill in)

| Dimension | Where we take it from | Table size | Expected perplexity gain |
|---|---|---|---|
| bpe_id (baseline) | `01.Tokenizer` | vocab × hidden | — (the baseline) |
| + ast_type | Roslyn SyntaxKind | 200 × hidden | -15–25% |
| + ast_parent | Roslyn parent node | 200 × hidden | -5–15% |
| + depth | Roslyn depth | 20 × hidden | -3–8% |
| + file_id | numbering of the files | num_files × hidden | -5–12% |
| + scope_depth | Roslyn {-braces} | 15 × hidden | -2–5% |
| + data_flow_in | Roslyn call graph | through a projection | -5–15% |
| + pagerank | `07.GraphEngine` | scalar | -2–8% |
| **Total** | | | **-35–80% from the baseline** |

---

## Connection with other experiments and plans

**E01 (AST)** — supplies ast_type and ast_parent\
**E06 (PageRank)** — supplies pagerank_score\
**E04 (BM25)** — an analogue: find a similar context vs put a similar context next to it during training\
**X-03 (astrocytic layer)** — a slow layer observes which dimensions are the most active → updates the topology\
**X-01 Brick D (sparse attention)** — the attention mask can be built from data_flow edges

**Key difference from E01–E06:** those experiments improve the prediction with one method. E07 combines all improvements into a single enriched token and tests their total effect.

---

## JSON result (template)

```json
{
  "meta": {
    "experiment_id": "E07-STRUCTURAL-CONTEXT-TOKEN-v1",
    "hypothesis": "Token embedding enriched with ast_type, parent, depth, file_id, data_flow reduces perplexity by 35-80% vs flat BPE",
    "variant": "A_additive_embedding",
    "run_timestamp_utc": null,
    "tier": 1,
    "dimension_added_this_tier": "ast_type"
  },
  "dataset": {
    "tier": 1,
    "files_count": null,
    "tokens_count": null
  },
  "dimensions_tested": {
    "baseline": { "fields": ["bpe_id"], "perplexity": null },
    "plus_ast_type": { "fields": ["bpe_id", "ast_type"], "perplexity": null, "delta_pct": null },
    "plus_parent": { "fields": ["bpe_id", "ast_type", "ast_parent"], "perplexity": null, "delta_pct": null },
    "plus_depth": { "fields": ["bpe_id", "ast_type", "ast_parent", "depth"], "perplexity": null, "delta_pct": null },
    "plus_file": { "fields": ["bpe_id", "ast_type", "ast_parent", "depth", "file_id"], "perplexity": null, "delta_pct": null }
  },
  "resources": {
    "time_ms": null,
    "memory_peak_mb": null,
    "cpu_avg_pct": null,
    "disk_write_bytes": null
  },
  "scaling_signal": {
    "most_valuable_dimension": null,
    "diminishing_returns_after": null,
    "note": "which dimension gives the most perplexity reduction for its embedding table cost?"
  },
  "verdict": {
    "passed": null,
    "next_action": null,
    "notes": ""
  }
}
```

---

## MD result (template)

```markdown
# E07 — Structural context token · Tier [N] · option [A/B/C]
Run: [date] · [N] files · dimension of this tier: [dimension]

## Information contribution of each dimension

| Dimension | Perplexity | Δ from the baseline | Table (rows) | Worth it? |
|---|---|---|---|---|
| Baseline BPE | — | — | vocab | — |
| + ast_type | — | —% | 200 | ✅/❌ |
| + ast_parent | — | —% | 200 | ✅/❌ |
| + depth | — | —% | 20 | ✅/❌ |
| + file_id | — | —% | N files | ✅/❌ |
| + data_flow | — | —% | projection | ✅/❌ |

## The most valuable dimension of this tier: [dimension]
Justification: [why exactly this one]

## Option C (structural batching): [run / not run]
Result: [perplexity after 100 steps with linear / structural batching]

## Next step: [add the next dimension / PROMOTE / TUNE]
```

---

*E07 plan v1.0 — enriched structural context token · does not concern XIIGen*
