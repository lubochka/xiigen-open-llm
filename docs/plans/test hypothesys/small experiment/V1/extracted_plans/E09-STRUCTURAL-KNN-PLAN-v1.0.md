# E09 — Structural vector + K-NN instead of an N-gram table
## Experiment Plan v1.0 · LlmFromScratch.sln

**Question:** if we build the right structural vector of a token
(including the path in the compiler tree) and search for neighbours by the vector
and not by exact match — will the prediction be better than with N-grams?

**This document does not concern XIIGen.**

---

## Why E07 did not work and what we do differently

E07 failed at two tiers (-4.5% and -12.8%). Reason: we used
a multidimensional N-gram table with the key `(bpe, ast_type, depth)`.
With 58% unique contexts the table degraded into a bigram.

**Two mistakes of E07:**

1. **Wrong search.** An N-gram requires an exact key match.
   The contexts `(4821, MethodDecl, 3)` and `(4821, MethodDecl, 4)` —
   these are close situations, but the table considers them unrelated.

2. **Incomplete vector.** `depth=3` does not distinguish whether you are at depth 3
   inside `IfStatement` or inside `ForStatement` — these are different places.

**What we do in E09:**

1. The vector includes the path in the tree, not just the depth.
2. Search through K-NN by cosine distance — we find similar
   contexts even if they do not match exactly.

---

## Structure of the right token vector

Every token is described by a vector of several groups of features:

```csharp
// StructuralVector — description of a token through its place in the world of code.
// Used for K-NN search of similar contexts.
public readonly record struct StructuralVector
{
    // Group 1: the token itself (what it is)
    public int BpeId { get; init; }           // which subword
    public short AstNodeType { get; init; }   // AST node type (MethodDecl etc.)

    // Group 2: the path in the tree (where it is)
    // The path is encoded as a sequence of ancestor types:
    // CompilationUnit → ClassDecl → MethodDecl → Block → IfStatement
    // We compress it into a hash: not all ancestors are needed, the nearest 3 are enough
    public short Parent1Type { get; init; }   // immediate parent
    public short Parent2Type { get; init; }   // grandparent
    public short Parent3Type { get; init; }   // great-grandparent

    // Group 3: position inside its parent (semantic role)
    public byte PositionInParent { get; init; }  // first/second/third child
    public byte SiblingCount { get; init; }       // how many siblings
    public byte DepthInMethod { get; init; }      // depth inside the nearest method

    // Group 4: context signals
    public byte ScopeDepth { get; init; }         // level of { } nesting
    public bool IsFirstInStatement { get; init; } // start of a statement?
    public bool IsLastInStatement { get; init; }  // end of a statement?
}
```

**Why the path matters more than the depth:**
- `depth=3` in `IfStatement` → most likely a condition or the body of a condition
- `depth=3` in `ForStatement` → most likely the initialization of a loop
- These are different situations with different likely continuations
- `Parent1Type=IfStatement` vs `Parent1Type=ForStatement` distinguishes them

---

## How the K-NN prediction works

Instead of: "find the exact record `(4821, MethodDecl, 3)` in the table"

We do: "find the K most similar tokens from the training data,"
"look at what came after each of them, return the most frequent one"

```csharp
// StructuralKnnPredictor.cs
public sealed class StructuralKnnPredictor
{
    // Training: remember all (vector → next token) pairs
    public void Train(IReadOnlyList<(StructuralVector context, int nextToken)> pairs);

    // Prediction: find the K nearest neighbours, return the argmax of the next token
    // k=5 by default — a balance of accuracy and speed
    public int Predict(StructuralVector context, int k = 5);

    // Distance between vectors (cosine after normalization)
    // Or weighted Euclidean: the path weighs more than the depth
    private double Distance(StructuralVector a, StructuralVector b);
}
```

**Distance metric:**
Not all fields are equally important. Proposed weights:
```
Parent1Type:    weight 3.0  (the most important — the immediate parent)
Parent2Type:    weight 2.0
AstNodeType:    weight 2.0
Parent3Type:    weight 1.5
BpeId:          weight 1.0
PositionInParent: weight 1.0
the rest:       weight 0.5
```

Total distance = the weighted sum of matches/differences over each field.

---

## Scaling signal: K-NN coverage

```
KNN coverage = % of positions where K ≥ 3 neighbours are found with a distance < threshold

Tier 1 (2K tokens):  we expect ~30% coverage — little training data
Tier 2 (20K tokens): we expect ~65% coverage
Tier 3 (200K tokens): we expect ~90% coverage
```

Criterion `ShouldScaleUp = coverage < 0.5` — if fewer than half
of the positions find enough neighbours, there are too few data.

---

## Comparison of three approaches on the same data

E09 runs three variants at the same time:

| Approach | What it does | Expected result |
|---|---|---|
| Baseline | Bigram BPE (as always) | ~40% |
| E07-style | Multidimensional N-gram table (the old failed approach) | ~35% (worse than baseline) |
| E09 K-NN | K nearest neighbours by the structural vector | > 50%? |

If E09 K-NN is better than E07-style, the vector is right and the problem was in the search method.
If E09 K-NN ≈ E07-style, the problem is in the vector itself and a different distance is needed.

---

## Step-by-step implementation

```
1. Write the StructuralVector record (fields above)
2. Write RoslynVectorExtractor.cs — fill the vector from an AST node
   (Parent1/2/3 is taken by traversing Parent in Roslyn, PositionInParent = child index)
3. Write StructuralKnnPredictor.cs with a brute-force search
   (for Scale 0 with ~1500 tokens brute force is fine, O(n) search)
4. For Scale 2+ use a KD-tree or a ball-tree for speed-up
   (a ready implementation in 07.GraphEngine, or write it from scratch)
5. Write E09StructuralKnn.cs following the model of the other experiments
6. runner.Run("E09", scale: 0)
```

**"Passed" criterion:** E09 K-NN > baseline bigram by ≥ 5%.

---

## Connection with E07 and the neural network

If E09 passes at the Markov level, then:
- The right vector + K-NN is an intermediate step between an N-gram and a neural network
- A neural network in essence does K-NN through the embedding space
- E09 validates that the structural vector carries a useful signal
- The same vector can be fed to the neural network input as additional features

---

*E09 plan v1.0 — structural vector KNN experiment · does not concern XIIGen*
