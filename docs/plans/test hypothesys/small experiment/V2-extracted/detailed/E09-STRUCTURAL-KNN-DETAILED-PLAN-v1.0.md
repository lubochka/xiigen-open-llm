# E09 — Structural vector + K-NN
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`\
**Dataset:** the existing `llm_mvp_core`, Tier 2 (47 files)\
**This document does not concern XIIGen.**

---

## What we do

We correct E07. It had two bugs:
1. The N-gram table requires an exact key match — with 58% unique contexts it does not work
2. The vector contained only `depth=3` — it does not distinguish depth in `IfStatement` from depth in `ForStatement`

E09 corrects both: we build the full path in the tree (parent + grandparent + great-grandparent)
and search for K nearest neighbours instead of an exact match.

---

## Step 1 — Create StructuralVectorExtractor.cs

**Path:** `35.ExperimentsV2/Infrastructure/StructuralVectorExtractor.cs`

```csharp
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ExperimentsV2;

// StructuralVectorExtractor builds a structural vector for each AST node.
// The vector describes where the node is in the tree: not just the depth,
// but the path through three levels of ancestors.
public static class StructuralVectorExtractor
{
    // Extract the vector for one AST node.
    public static StructuralVector Extract(SyntaxNode node, short fileId = 0)
    {
        // Go up the tree and collect the ancestors
        var ancestors = new List<SyntaxNode>();
        var current = node.Parent;
        while (current != null && ancestors.Count < 3)
        {
            ancestors.Add(current);
            current = current.Parent;
        }

        short p1 = ancestors.Count > 0 ? NodeTypeId(ancestors[0]) : (short)0;
        short p2 = ancestors.Count > 1 ? NodeTypeId(ancestors[1]) : (short)0;
        short p3 = ancestors.Count > 2 ? NodeTypeId(ancestors[2]) : (short)0;

        // Position among the siblings
        byte posInParent = 0;
        byte siblingCount = 0;
        if (node.Parent != null)
        {
            var siblings = node.Parent.ChildNodes().ToList();
            siblingCount = (byte)Math.Min(siblings.Count, 255);
            int idx = siblings.IndexOf(node);
            posInParent = (byte)Math.Min(idx >= 0 ? idx : 0, 255);
        }

        // Depth inside the nearest method
        byte depthInMethod = 0;
        var walker = node.Parent;
        while (walker != null)
        {
            if (walker.IsKind(SyntaxKind.MethodDeclaration)) break;
            depthInMethod++;
            walker = walker.Parent;
        }

        // Depth of { } nesting
        byte scopeDepth = 0;
        walker = node.Parent;
        while (walker != null)
        {
            if (walker.IsKind(SyntaxKind.Block)) scopeDepth++;
            walker = walker.Parent;
        }

        return new StructuralVector
        {
            AstNodeType     = NodeTypeId(node),
            Parent1Type     = p1,
            Parent2Type     = p2,
            Parent3Type     = p3,
            PositionInParent = posInParent,
            SiblingCount    = siblingCount,
            DepthInMethod   = (byte)Math.Min(depthInMethod, 255),
            ScopeDepth      = (byte)Math.Min(scopeDepth, 255),
            FileId          = fileId
        };
    }

    // Normalize SyntaxKind into the range 0-199 (for compact storage)
    private static short NodeTypeId(SyntaxNode node)
        => (short)((int)node.Kind() % 200);
}

// Structural vector — a description of the token's place in the compiler's tree.
// Used for K-NN search of similar contexts.
public readonly record struct StructuralVector
{
    public short AstNodeType      { get; init; }  // type of the current node
    public short Parent1Type      { get; init; }  // direct parent
    public short Parent2Type      { get; init; }  // grandparent
    public short Parent3Type      { get; init; }  // great-grandparent
    public byte  PositionInParent { get; init; }  // index among the siblings
    public byte  SiblingCount     { get; init; }  // siblings in total
    public byte  DepthInMethod    { get; init; }  // depth inside the method
    public byte  ScopeDepth       { get; init; }  // level of { } nesting
    public short FileId           { get; init; }  // from which file

    // Weighted distance between two vectors.
    // Parent1Type weighs the most — the nearest parent is the most important one.
    public double DistanceTo(StructuralVector other) =>
        (Parent1Type     != other.Parent1Type     ? 3.0 : 0) +
        (AstNodeType     != other.AstNodeType     ? 2.0 : 0) +
        (Parent2Type     != other.Parent2Type     ? 2.0 : 0) +
        (Parent3Type     != other.Parent3Type     ? 1.5 : 0) +
        (PositionInParent != other.PositionInParent ? 1.0 : 0) +
        Math.Abs(ScopeDepth   - other.ScopeDepth)   * 0.3 +
        Math.Abs(DepthInMethod - other.DepthInMethod) * 0.2;
}
```

---

## Step 2 — Create StructuralKnnPredictor.cs

**Path:** `35.ExperimentsV2/Core/StructuralKnnPredictor.cs`

```csharp
namespace ExperimentsV2;

// StructuralKnnPredictor finds the K nearest contexts from the training data
// and returns the most frequent next token among them.
// For Scale 0-1 (~2000 tokens) — brute force O(n), fast enough.
// For Scale 2+ — a KD tree is needed (add it later if E09 passes).
public sealed class StructuralKnnPredictor
{
    // Training data: (context vector, next BPE token)
    private readonly List<(StructuralVector Vector, int NextToken)> _training = new();

    // K — the number of nearest neighbours
    private readonly int _k;

    public StructuralKnnPredictor(int k = 5) => _k = k;

    // Remember (context → next token) for each position of the training set.
    public void Train(IReadOnlyList<(StructuralVector vector, int nextToken)> pairs)
    {
        _training.Clear();
        _training.AddRange(pairs);
    }

    // Predict the next token for a given context.
    // It finds the K nearest neighbours and returns the argmax of the next token among them.
    public int Predict(StructuralVector context)
    {
        if (_training.Count == 0) return 0;

        // Find the K nearest neighbours (brute force)
        var distances = _training
            .Select((item, idx) => (dist: context.DistanceTo(item.Vector), token: item.NextToken))
            .OrderBy(x => x.dist)
            .Take(_k)
            .ToList();

        // Among the K neighbours choose the most frequent next token
        var tokenCounts = new Dictionary<int, int>();
        foreach (var (_, token) in distances)
            tokenCounts[token] = tokenCounts.GetValueOrDefault(token, 0) + 1;

        return tokenCounts.MaxBy(kv => kv.Value).Key;
    }

    // Number of training examples
    public int TrainingSize => _training.Count;

    // Average distance to the nearest neighbour (a quality signal)
    public double AverageNearestNeighborDistance(
        IReadOnlyList<StructuralVector> queries, int sampleSize = 100)
    {
        var sample = queries.Take(sampleSize).ToList();
        if (sample.Count == 0 || _training.Count == 0) return 0;

        return sample.Average(q =>
            _training.Min(t => q.DistanceTo(t.Vector)));
    }
}
```

---

## Step 3 — Create E09StructuralKnn.cs

**Path:** `35.ExperimentsV2/Experiments/E09StructuralKnn.cs`

```csharp
using Microsoft.CodeAnalysis.CSharp;

namespace ExperimentsV2;

// E09: structural vector + K-NN vs baseline bigram.
// Runs three variants at once for a fair comparison:
//   Baseline:  bigram on BPE tokens
//   E07-style: multidimensional N-gram table (the old failed approach)
//   E09 KNN:   K nearest neighbours by the structural vector
public sealed class E09StructuralKnn
{
    private readonly int _k;
    public E09StructuralKnn(int k = 5) => _k = k;

    public OperationResult<ExperimentV2Result> Run(
        string csharpSource,
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return OperationResult<ExperimentV2Result>.Fail("No source for E09");

        // AST tokenization: get (BPE token, structural vector) for each position
        var tokenVectors = BuildTokenVectors(files);
        if (tokenVectors.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail("Too few AST nodes");

        int split   = (int)(tokenVectors.Count * 0.8);
        var train   = tokenVectors.Take(split).ToList();
        var val     = tokenVectors.Skip(split).ToList();

        // ── Baseline: bigram BPE ──────────────────────────────────────────────
        var t0 = Stopwatch();
        var bigramCounts = new Dictionary<int, Dictionary<int, int>>();
        for (int i = 0; i < train.Count - 1; i++)
        {
            int cur = train[i].BpeId, next = train[i + 1].BpeId;
            if (!bigramCounts.TryGetValue(cur, out var d))
                bigramCounts[cur] = d = new Dictionary<int, int>();
            d[next] = d.GetValueOrDefault(next, 0) + 1;
        }

        // The globally most frequent next token for the fallback
        var globalFreq = new Dictionary<int, int>();
        for (int i = 0; i < train.Count - 1; i++)
            globalFreq[train[i + 1].BpeId] = globalFreq.GetValueOrDefault(train[i + 1].BpeId, 0) + 1;
        int globalFallback = globalFreq.Count > 0 ? globalFreq.MaxBy(kv => kv.Value).Key : 0;

        int baseCorrect = 0;
        for (int i = 0; i < val.Count - 1; i++)
        {
            int cur = val[i].BpeId, next = val[i + 1].BpeId;
            int pred = bigramCounts.TryGetValue(cur, out var d) && d.Count > 0
                ? d.MaxBy(kv => kv.Value).Key : globalFallback;
            if (pred == next) baseCorrect++;
        }
        double baselineAcc = (val.Count - 1) > 0 ? baseCorrect / (double)(val.Count - 1) : 0;
        double baselineMs  = ElapsedMs(t0);

        // ── E09 K-NN ──────────────────────────────────────────────────────────
        var t1 = Stopwatch();
        var knn = new StructuralKnnPredictor(_k);
        var trainingPairs = train.Zip(train.Skip(1))
            .Select(p => (p.First.Vector, p.Second.BpeId))
            .ToList();
        knn.Train(trainingPairs);

        int knnCorrect = 0;
        for (int i = 0; i < val.Count - 1; i++)
        {
            int pred = knn.Predict(val[i].Vector);
            if (pred == val[i + 1].BpeId) knnCorrect++;
        }
        double knnAcc = (val.Count - 1) > 0 ? knnCorrect / (double)(val.Count - 1) : 0;
        double enhancedMs = ElapsedMs(t1);

        // Scaling signal: average distance to the nearest neighbour
        // Small = good coverage of contexts, large = too little data
        var valVectors = val.Select(x => x.Vector).ToList();
        double avgDist = knn.AverageNearestNeighborDistance(valVectors);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E09-STRUCTURAL-KNN",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = knnAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = avgDist,
            ScalingSignalNote = "avg_nearest_neighbor_dist (smaller = the neighbours are closer = K-NN works)",
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            ShouldScaleUp     = avgDist > 3.0,  // large distance = more data is needed
            Notes             = $"tokens={tokenVectors.Count}, k={_k}, " +
                                $"baseAcc={baselineAcc:P1}, knnAcc={knnAcc:P1}, " +
                                $"avgDist={avgDist:F2}, trainPairs={trainingPairs.Count}"
        });
    }

    // Build a list (BPE token, structural vector) for all AST nodes
    private static List<TokenWithVector> BuildTokenVectors(
        IReadOnlyList<(string Path, string Text)> files)
    {
        var result = new List<TokenWithVector>();

        for (short fileId = 0; fileId < files.Count; fileId++)
        {
            var (_, text) = files[fileId];
            var tree = CSharpSyntaxTree.ParseText(text);
            var nodes = tree.GetRoot().DescendantNodes().ToList();

            // Normalize SyntaxKind into compact indices
            var kinds    = nodes.Select(n => (int)n.Kind()).Distinct().OrderBy(x => x).ToList();
            var kindMap  = kinds.Select((k, i) => (k, i)).ToDictionary(p => p.k, p => p.i);

            foreach (var node in nodes)
            {
                int bpeId = kindMap[(int)node.Kind()];
                var vector = StructuralVectorExtractor.Extract(node, fileId);
                result.Add(new TokenWithVector(bpeId, vector));
            }
        }
        return result;
    }

    private readonly record struct TokenWithVector(int BpeId, StructuralVector Vector);

    private static long   Stopwatch() => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t0)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t0)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

## Step 4 — Add to the Dispatcher and the Runner

### In `ExperimentsV2Dispatcher.cs`:
```csharp
public OperationResult<ExperimentV2Result> RunE09(
    string source,
    IReadOnlyList<(string Path, string Text)> files,
    int k = 5,
    int tier = 1)
    => new E09StructuralKnn(k).Run(source, files, tier);
```

### In `ExperimentRunner.cs`:

**Into the `ids` array:**
```csharp
string[] ids = ["E01","E02","E03","E04","E05","E06","E07","E09","E10","E11","E12"];
```

**Into the switch:**
```csharp
"E09" => DispatchE09(ds, tier),
```

**New private method:**
```csharp
private OperationResult<ExperimentV2Result> DispatchE09(DatasetContents ds, int tier)
    => _d.RunE09(ds.CombinedText, ds.Files, k: 5, tier: tier);
```

### In `ResultWriter.FolderName()`:
```csharp
"E09-STRUCTURAL-KNN" => "E09-STRUCTURAL-KNN",
```

**Build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 5 — Run

```csharp
runner.Run("E09", tier: 1);
```

**Expected output:**
```
[E09] Tier 1 loading... 3 files, 6 468 chars.
[E09] Running...
OK top1_accuracy (up) baseline=0.153 enhanced=0.210 delta=+37.3% | PASSED
  -> .../E09-STRUCTURAL-KNN/results/run-YYYY-MM-DD-001.json
```

**Expected numbers in notes:**
```
tokens=962, k=5, baseAcc=15.3%, knnAcc=21.0%,
avgDist=1.85, trainPairs=769
```

**What `avgDist=1.85` means:**
The average distance to the nearest neighbour = 1.85 (less than 3.0 → K-NN finds similar contexts).
If `avgDist > 3.0` → `ShouldScaleUp=true` → Tier 2 will start automatically.

---

## What to do if E09 is slow

Brute force O(n) is normal for Tier 1 (~960 tokens, 769 training pairs).
On Tier 2 (~9100 tokens, ~7280 pairs) — 7280 × 7280 = 53M comparisons, ~5-10 seconds.
If it takes too long — add a limit on the number of val examples:

```csharp
// In E09StructuralKnn.Run(), before the K-NN evaluation:
var valSample = val.Take(500).ToList();  // evaluate only the first 500
```

---

*E09 plan v1.0 · does not concern XIIGen*
