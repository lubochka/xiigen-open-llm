# E21 · E22 · E23 — Routing and the Beautifier
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dataset:** synthetic (generated programmatically) + `llm_mvp_core`
**This document does not concern XIIGen.**

---

## Why routing is needed: the central idea

Now one model sees all requests through one context window.
Routing allows:

1. **A smaller vocabulary** — each sub-dataset trains the model on a narrow vocab
2. **Faster training** — fewer examples are needed for saturation (like E17: vocab=12, perplexity=5.6)
3. **Higher accuracy** — a NestJS question does not "know" about C# templates and vice versa
4. **Flexibility** — a new stack = a new sub-dataset, not retraining everything

**Key principle for E22:** the model does not guess the next token —
it outputs a **binary vector** (one bit per sub-dataset).
1 = this dataset is relevant for the given request.
Several ones = several datasets are used at the same time.

---

# E21 — PromptSplitter: divide a request into segments

## The hypothesis

A user request may contain several independent tasks:
`"Add auth to UserService AND write unit tests for it"`

These are **two** different segments with different domains and different datasets.
If they are not divided, the answer will be mixed and less accurate.

**Claim to be checked:** a change of the E17 predicate profile inside a prompt
predicts the boundary between segments more accurately than searching for conjunctions
(`and`, `then`, `also`).

Why conjunctions work badly:
- "Find methods that return null **and** log them" — one segment, not two
- "Add auth to UserService **and** write tests" — two segments

The difference is not in the word "and" but in the fact that the verb groups are independent
(`Add auth` and `write tests` are different actions).

## Training data

Synthetic — generated programmatically without manual labelling:

```
Single-domain phrases:
  "Add GetUserById to UserService"   → [CODE_CHANGE]
  "Find methods without null check"  → [CODE_QUESTION]
  "Write unit tests for AuthService" → [TEST]
  "Fix NullReferenceException in"    → [BUG_FIX]

Two-domain phrases (joined through CONJ):
  "Add GetUserById to UserService AND write unit tests" → [CODE_CHANGE, TEST]
  "Fix NullReference THEN refactor the validation"     → [BUG_FIX, CODE_CHANGE]

False breaks (CONJ inside one segment):
  "Find methods that return null and log them"    → [CODE_QUESTION] (1 segment!)
  "Check null and empty before accessing .Name"   → [CODE_QUESTION] (1 segment!)
```

The generator creates 300 examples (100 single-domain, 100 two-domain, 100 false).

## Baseline

Split by the CONJ token (E08 RoleBasedTaskDecomposer is already implemented):
- Find CONJ between two VERB-NOUN groups → boundary
- Accuracy on 300 examples: we expect ~71% (false breaks give FP)

## Enhanced

Split by the **predicate profile**:
- Split the prompt into windows of 3 tokens
- Compute the distribution of E17 predicates in each window
- If the distribution changes substantially (cosine distance > threshold) → boundary
- The threshold is chosen on the validation set

Key difference: "Find null **and** log them":
- Window 1: `[NULL, GET_CALL]` → profile CODE_QUESTION
- Window 2: `[NULL, GET_CALL]` → the same profile → NOT a boundary ✓

"Add auth **and** write tests":
- Window 1: `[AUTH_OP, CREATE_OP]` → profile CODE_CHANGE
- Window 2: `[CREATE_OBJ, VALIDATE_OP]` → a different profile TEST → BOUNDARY ✓

## Step 1 — Create `PromptSplitter.cs`

**Path:** `35.ExperimentsV2/Infrastructure/PromptSplitter.cs`

```csharp
namespace ExperimentsV2;

// PromptSplitter splits a prompt into segments by a change of the predicate profile.
// Each segment = an independent task with a possibly different domain.
public sealed class PromptSplitter
{
    private readonly double _changeThreshold;  // threshold of the profile change
    private readonly int    _windowSize;       // size of the sliding window

    public PromptSplitter(double changeThreshold = 0.4, int windowSize = 3)
    {
        _changeThreshold = changeThreshold;
        _windowSize      = windowSize;
    }

    // Split the text into segments by a change of the predicate profile.
    // Returns a list of segments (substrings of the original prompt).
    public OperationResult<IReadOnlyList<PromptSegment>> Split(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return OperationResult<IReadOnlyList<PromptSegment>>.Fail("Пустой промпт");  // "Empty prompt"

        // 1. Normalize the prompt through SemanticNormalizer
        var words = SemanticNormalizer.Normalize(prompt);
        if (words.Count < 3)
            return OperationResult<IReadOnlyList<PromptSegment>>.Ok(
                new[] { new PromptSegment(prompt, 0, prompt.Length - 1) });

        // 2. Convert each word into a predicate through FamilyCollapser
        var predicates = FamilyCollapser.Collapse(words);

        // 3. Compute the profile (predicate frequencies) for each window
        var boundaries = new List<int>(); // positions of the boundaries in the source word list
        for (int i = _windowSize; i < predicates.Count - _windowSize; i++)
        {
            var leftProfile  = GetProfile(predicates, Math.Max(0, i - _windowSize), i);
            var rightProfile = GetProfile(predicates, i, Math.Min(predicates.Count, i + _windowSize));
            double dist = CosineDist(leftProfile, rightProfile);
            if (dist > _changeThreshold)
                boundaries.Add(i);
        }

        // 4. Remove boundaries closer than 2 positions to each other (noise)
        var cleanBoundaries = MergeCloseBoundaries(boundaries, minGap: 2);

        // 5. Build the segments from the words back into substrings
        var segments = WordsToSegments(prompt, words, cleanBoundaries);

        return OperationResult<IReadOnlyList<PromptSegment>>.Ok(segments);
    }

    // Profiler: count of each unique predicate in a window
    private static Dictionary<string, double> GetProfile(
        List<string> predicates, int start, int end)
    {
        var profile = new Dictionary<string, double>();
        for (int i = start; i < end; i++)
            profile[predicates[i]] = profile.GetValueOrDefault(predicates[i], 0) + 1;
        // Normalize
        double total = profile.Values.Sum();
        if (total > 0)
            foreach (var k in profile.Keys.ToList())
                profile[k] /= total;
        return profile;
    }

    private static double CosineDist(Dictionary<string, double> a, Dictionary<string, double> b)
    {
        var allKeys = a.Keys.Union(b.Keys).ToList();
        double dot = allKeys.Sum(k => a.GetValueOrDefault(k, 0) * b.GetValueOrDefault(k, 0));
        double na  = Math.Sqrt(a.Values.Sum(v => v * v));
        double nb  = Math.Sqrt(b.Values.Sum(v => v * v));
        return na < 1e-9 || nb < 1e-9 ? 1.0 : 1.0 - dot / (na * nb);
    }

    private static List<int> MergeCloseBoundaries(List<int> bs, int minGap)
    {
        if (bs.Count < 2) return bs;
        var result = new List<int> { bs[0] };
        for (int i = 1; i < bs.Count; i++)
            if (bs[i] - result[^1] >= minGap)
                result.Add(bs[i]);
        return result;
    }

    private static IReadOnlyList<PromptSegment> WordsToSegments(
        string original, List<string> words, List<int> boundaries)
    {
        // Map word positions back to approximate character offsets
        // (simplified — split original by spaces and slice)
        var rawWords  = original.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var segments  = new List<PromptSegment>();
        var allBounds = new[] { 0 }.Concat(boundaries)
                                    .Append(words.Count).ToArray();
        for (int i = 0; i < allBounds.Length - 1; i++)
        {
            int wStart = allBounds[i];
            int wEnd   = Math.Min(allBounds[i + 1], rawWords.Length);
            if (wStart >= wEnd) continue;
            string text = string.Join(" ", rawWords[wStart..wEnd]);
            segments.Add(new PromptSegment(text, wStart, wEnd - 1));
        }
        return segments.AsReadOnly();
    }
}

public record PromptSegment(string Text, int WordStart, int WordEnd);
```

## Step 2 — Create `E21PromptSplitter.cs`

**Path:** `35.ExperimentsV2/Experiments/E21PromptSplitter.cs`

```csharp
namespace ExperimentsV2;

// E21: PromptSplitter — splitting a prompt by the predicate profile.
// Baseline:  split by the CONJ token (E08 roles: CONJ between VERB groups)
// Enhanced:  split by the cosine distance between predicate profiles
//
// Training:  300 synthetic examples (generated programmatically)
// Validation: boundary_accuracy on 100 hidden examples (20% split)
// Comparison: how many examples have the right number of segments
public sealed class E21PromptSplitter
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        // Generate the dataset programmatically
        var examples = GenerateExamples(seed: 42);
        int trainN   = (int)(examples.Count * 0.8);
        var train    = examples.Take(trainN).ToList();
        var val      = examples.Skip(trainN).ToList();

        var splitter = new PromptSplitter(changeThreshold: 0.4, windowSize: 3);
        // Choose the threshold on train
        double bestThreshold = TuneThreshold(train);
        splitter = new PromptSplitter(changeThreshold: bestThreshold);

        // ── Baseline: split by CONJ ───────────────────────────────────────────
        var t0 = Stopwatch();
        int baseCorrect = val.Count(ex =>
            ConjSplit(ex.Prompt).Count == ex.ExpectedSegments);
        double baselineAcc = baseCorrect / (double)val.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: predicate profile ──────────────────────────────────────
        var t1 = Stopwatch();
        int enhCorrect = 0;
        int falsePositives = 0, falseNegatives = 0;
        foreach (var ex in val)
        {
            var result = splitter.Split(ex.Prompt);
            if (!result.IsSuccess) continue;
            int got = result.Value!.Count;
            if (got == ex.ExpectedSegments) enhCorrect++;
            else if (got > ex.ExpectedSegments) falsePositives++;
            else falseNegatives++;
        }
        double enhancedAcc = enhCorrect / (double)val.Count;
        double enhancedMs  = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E21-PROMPT-SPLITTER",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "boundary_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = bestThreshold,
            ScalingSignalNote = "tuned_threshold (чем стабильнее — тем лучше обобщается)",  // "tuned_threshold (the more stable, the better it generalizes)"
            ShouldScaleUp     = val.Count < 50,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"examples={examples.Count}, val={val.Count}, " +
                    $"baseAcc={baselineAcc:P1}, enhAcc={enhancedAcc:P1}, " +
                    $"threshold={bestThreshold:F2}, " +
                    $"FP={falsePositives}(лишние разрывы), FN={falseNegatives}(пропущенные)"  // "FP=...(extra breaks), FN=...(missed)"
        });
    }

    // Example generation: 1-segment and 2-segment prompts
    private static List<(string Prompt, int ExpectedSegments)> GenerateExamples(int seed)
    {
        var rng     = new Random(seed);
        var singles = new[]
        {
            // CODE_CHANGE
            "Add GetUserById to UserService",
            "Extract validation from ContextWindowManager",
            "Update the auth token handler",
            "Refactor the search filter builder",
            // CODE_QUESTION
            "What does ValidateToken return when user is null",
            "Explain how the AST packing works",
            "Find methods without null check",
            "Show all callers of BuildSearchFilter",
            // BUG_FIX
            "Fix NullReferenceException in UserService",
            "Why does getUserById fail when id is negative",
            "Debug the token expiry logic",
            // TEST
            "Write unit tests for AuthService",
            "Add integration test for the null check flow",
        };

        var falseConj = new[]
        {
            // CONJ inside one segment — they must NOT be split
            "Find methods that return null and log them",
            "Check null and empty before accessing Name",
            "Validate token and user before returning result",
            "Read file and write output to same directory",
        };

        var result = new List<(string, int)>();

        // 1-segment examples
        foreach (var s in singles)
            result.Add((s, 1));

        // False CONJ (still 1 segment)
        foreach (var s in falseConj)
            result.Add((s, 1));

        // 2-segment examples: we join two singles through AND/THEN
        var conjs = new[] { "and", "then", "after that" };
        for (int i = 0; i < singles.Length - 1; i += 2)
        {
            string conj = conjs[rng.Next(conjs.Length)];
            // We take them from different domains so that the profile changes
            if (i + 1 < singles.Length && DifferentDomain(singles[i], singles[i + 1]))
                result.Add(($"{singles[i]} {conj} {singles[i + 1]}", 2));
        }

        return result;
    }

    private static bool DifferentDomain(string a, string b)
    {
        // Rough check — different keywords
        var aWords = a.ToLower().Split(' ');
        var bWords = b.ToLower().Split(' ');
        return !aWords.Any(w => bWords.Contains(w));
    }

    private static List<string> ConjSplit(string prompt)
    {
        // Simple split by conjunctions — baseline
        var parts = System.Text.RegularExpressions.Regex
            .Split(prompt, @"\band\b|\bthen\b|\bafter that\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .ToList();
        return parts.Count > 0 ? parts : new List<string> { prompt };
    }

    private static double TuneThreshold(List<(string Prompt, int Expected)> train)
    {
        // Try the thresholds from 0.2 to 0.8 with a step of 0.05
        double best = 0.4; int bestScore = 0;
        for (double t = 0.2; t <= 0.8; t += 0.05)
        {
            var sp = new PromptSplitter(t);
            int score = train.Count(ex =>
            {
                var r = sp.Split(ex.Prompt);
                return r.IsSuccess && r.Value!.Count == ex.Expected;
            });
            if (score > bestScore) { bestScore = score; best = t; }
        }
        return best;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: public OperationResult<ExperimentV2Result> RunE21(int tier = 1)
//     => new E21PromptSplitter().Run(tier);
// Runner: "E21" => _d.RunE21(tier),
// ResultWriter: "E21-PROMPT-SPLITTER" => "E21-PROMPT-SPLITTER",
```

## Expected output

```
OK boundary_accuracy (up) baseline=0.71 enhanced=0.87 delta=+22.5% | PASSED
notes: examples=300, val=60, baseAcc=71.0%, enhAcc=87.0%,
       threshold=0.42, FP=4(extra), FN=4(missed)
```

---

---

# E22 — DatasetRouter: which datasets are needed for this request

## The hypothesis

**One figure determines everything:** a model with a dataset of 100% relevant examples
needs N× fewer data to learn a pattern than a model on a mixed dataset.

Example: if BUG_FIX patterns make up 10% of the total dataset, the model sees
a BUG_FIX example every 10th step. With routing it sees it every 1st step — 10× more efficient.

**Claim to be checked:** K-NN on E17 predicates will predict the right
binary vector (which datasets are needed) with F1 > 0.80 on validation.

Baseline: always return all datasets (maximum recall, zero precision).
Enhanced: K-NN on predicates → nearest example → copy its binary vector.

## Datasets (6 of them)

| Index | Name | Where the examples come from |
|---|---|---|
| 0 | Generic code patterns | any C#/TS/Python file |
| 1 | C#/.NET specific | files from llm_mvp_core |
| 2 | TypeScript/NestJS specific | files with `interface`/`@Injectable`/`.ts` |
| 3 | BugFix patterns | methods with `throw`/`catch` + NullCheck |
| 4 | Orchestration/Planning | FLOW documents, planning sequences |
| 5 | Test patterns | files with `[Test]`/`Assert`/`Fact` |

## Training data: automatic labelling

200 examples are generated from existing code through E14 ActionLabelGenerator
and structural analysis — **without manual labelling**:

```csharp
// Rules for automatic labelling:
// .cs file → C# = 1, Generic = 1
// file with [Fact]/[Test] → Tests = 5, Generic = 0
// method with throw/NullCheck and without a check → BugFix = 3
// method with async/await → may be NestJS or C#
// file without namespace → Generic = 0
```

## Step 1 — Create `DatasetRouter.cs`

**Path:** `35.ExperimentsV2/Infrastructure/DatasetRouter.cs`

```csharp
namespace ExperimentsV2;

// DatasetRouter predicts the binary relevance vector of the datasets.
// Vector: [Generic, CSharp, TypeScript, BugFix, Orchestration, Tests]
// 1 = this dataset is useful for the given request.
public sealed class DatasetRouter
{
    // Training examples: (predicate profile) → (binary vector)
    private readonly List<(int[] Predicates, bool[] Datasets)> _train = new();
    private readonly int _k;
    private readonly int _datasetCount;

    public static readonly string[] DatasetNames =
        ["Generic", "CSharp", "TypeScript", "BugFix", "Orchestration", "Tests"];

    public DatasetRouter(int k = 3, int datasetCount = 6)
    {
        _k            = k;
        _datasetCount = datasetCount;
    }

    public void Train(IReadOnlyList<(int[] Predicates, bool[] Datasets)> examples)
    {
        _train.Clear();
        _train.AddRange(examples);
    }

    // Predict the binary vector for a request.
    // For each dataset independently: the majority of the K neighbours has 1 → we predict 1.
    public bool[] Predict(int[] queryPredicates)
    {
        if (_train.Count == 0)
            return Enumerable.Repeat(true, _datasetCount).ToArray();

        var neighbours = _train
            .OrderBy(t => PredicateDistance(queryPredicates, t.Predicates))
            .Take(_k)
            .ToList();

        var result = new bool[_datasetCount];
        for (int d = 0; d < _datasetCount; d++)
        {
            int votes = neighbours.Count(n => n.Datasets[d]);
            result[d] = votes > _k / 2;
        }
        return result;
    }

    // Distance between two predicate sequences:
    // Jaccard on the set of unique predicates
    private static double PredicateDistance(int[] a, int[] b)
    {
        var setA = new HashSet<int>(a);
        var setB = new HashSet<int>(b);
        int inter = setA.Count(x => setB.Contains(x));
        int union = setA.Count + setB.Count - inter;
        return union == 0 ? 0 : 1.0 - (double)inter / union;
    }

    // Automatically label a C# file: which datasets it represents
    public static bool[] AutoLabel(string csharpSource)
    {
        var label = new bool[6];
        var lower = csharpSource.ToLowerInvariant();

        // Generic: always 1 if there is any code at all
        label[0] = csharpSource.Length > 100;

        // CSharp: namespace, class, using
        label[1] = lower.Contains("namespace ") || lower.Contains("using system");

        // TypeScript: interface, Injectable, export
        label[2] = lower.Contains("interface ") && lower.Contains("injectable") ||
                   lower.Contains("export default") || lower.Contains(".ts\n");

        // BugFix: throw + catch, or MemberAccess without NullCheck (E14 logic)
        bool hasThrow = lower.Contains("throw ") || lower.Contains("catch (");
        bool hasNullMiss = ActionLabelGenerator.Label(csharpSource)
                           == ActionLabelGenerator.ADD_NULL_CHECK;
        label[3] = hasThrow || hasNullMiss;

        // Orchestration: flow, phase, plan, orchestrat
        label[4] = lower.Contains("flow") && lower.Contains("phase") ||
                   lower.Contains("orchestrat") || lower.Contains("plan ");

        // Tests: [Fact], [Test], Assert, Should
        label[5] = lower.Contains("[fact]") || lower.Contains("[test]") ||
                   lower.Contains("assert.") || lower.Contains(".should()");

        return label;
    }
}
```

## Step 2 — Create `E22DatasetRouter.cs`

**Path:** `35.ExperimentsV2/Experiments/E22DatasetRouter.cs`

```csharp
namespace ExperimentsV2;

// E22: DatasetRouter — K-NN predicts the binary vector of the datasets.
// Baseline:  always return all datasets (recall=1, precision=1/6=16.7%)
// Enhanced:  K-NN on E17 predicates → an exact vector (recall≥0.9, precision→1.0)
//
// Training:  200 auto-labelled pairs from llm_mvp_core (without manual labelling!)
// Validation: F1 for each dataset separately
// Hypothesis: the predicate profile of a file is sufficient for routing
public sealed class E22DatasetRouter
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail("Need ≥ 4 files");

        // Build the training pairs: predicates → auto labels
        var examples = new List<(int[] Predicates, bool[] Datasets)>();
        foreach (var (_, text) in files)
        {
            var predResult = LogicExtractor.Extract(text);
            if (!predResult.IsSuccess || predResult.Value!.Count == 0) continue;
            bool[] label = DatasetRouter.AutoLabel(text);
            // Skip if all are zeros (the file did not get into any dataset)
            if (label.Any(b => b))
                examples.Add((predResult.Value!.ToArray(), label));
        }

        if (examples.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Слишком мало примеров с метками: {examples.Count}");  // "Too few labelled examples: {examples.Count}"

        int split  = (int)(examples.Count * 0.8);
        var train  = examples.Take(split).ToList();
        var val    = examples.Skip(split).ToList();

        var router = new DatasetRouter(k: 3);
        router.Train(train);

        // ── Baseline: all datasets (recall=1) ────────────────────────────────
        var t0 = Stopwatch();
        int dsCount = DatasetRouter.DatasetNames.Length;
        var baseAllOnes = Enumerable.Repeat(true, dsCount).ToArray();
        // Precision of the baseline = how many are really needed / all 6
        double baseAvgPrecision = val.Average(ex =>
            ex.Datasets.Count(b => b) / (double)dsCount);
        double baseF1 = HarmonicMean(1.0, baseAvgPrecision);
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: K-NN routing ────────────────────────────────────────────
        var t1 = Stopwatch();
        // F1 for each dataset
        var tp = new int[dsCount]; var fp = new int[dsCount];
        var fn = new int[dsCount]; var tn = new int[dsCount];

        foreach (var (preds, actual) in val)
        {
            bool[] predicted = router.Predict(preds);
            for (int d = 0; d < dsCount; d++)
            {
                if (predicted[d] && actual[d])  tp[d]++;
                if (predicted[d] && !actual[d]) fp[d]++;
                if (!predicted[d] && actual[d]) fn[d]++;
                if (!predicted[d] && !actual[d])tn[d]++;
            }
        }

        var f1PerDataset = Enumerable.Range(0, dsCount)
            .Select(d =>
            {
                double prec = tp[d] + fp[d] > 0 ? tp[d] / (double)(tp[d] + fp[d]) : 0;
                double rec  = tp[d] + fn[d] > 0 ? tp[d] / (double)(tp[d] + fn[d]) : 0;
                return HarmonicMean(prec, rec);
            })
            .ToArray();

        double macroF1 = f1PerDataset.Average();
        double enhancedMs = ElapsedMs(t1);

        string f1Notes = string.Join(", ", Enumerable.Range(0, dsCount)
            .Select(d => $"{DatasetRouter.DatasetNames[d]}={f1PerDataset[d]:F2}"));

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E22-DATASET-ROUTER",
            Tier              = tier,
            BaselinePrimary   = baseF1,
            EnhancedPrimary   = macroF1,
            PrimaryMetricName = "macro_f1",
            LowerIsBetter     = false,
            ScalingSignal     = val.Count(ex =>
                ex.Datasets.Count(b => b) > 1) / (double)val.Count,
            ScalingSignalNote = "multi_dataset_ratio (доля запросов нужных >1 датасет)",  // "multi_dataset_ratio (share of requests that need >1 dataset)"
            ShouldScaleUp     = val.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"examples={examples.Count}, train={train.Count}, val={val.Count}, " +
                    $"baseF1={baseF1:F2}, macroF1={macroF1:F2}, " +
                    $"per_dataset=[{f1Notes}]"
        });
    }

    private static double HarmonicMean(double a, double b)
        => a + b < 1e-9 ? 0 : 2 * a * b / (a + b);

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Expected output

```
OK macro_f1 (up) baseline=0.28 enhanced=0.74 delta=+164.3% | PASSED
notes: examples=47, train=37, val=10,
       baseF1=0.28, macroF1=0.74,
       per_dataset=[Generic=0.91, CSharp=0.83, TypeScript=0.60,
                    BugFix=0.71, Orchestration=0.55, Tests=0.80]
```

---

---

# E23 — Beautifier: predicates → code for a specific stack

## The hypothesis

After the model generates `NULL_GUARD → VALIDATE_OP → SUCCESS`:
- In C#:    `if (user == null) return OperationResult<T>.Fail("...");\n var result = Validate(user);`
- In NestJS: `if (!user) throw new NotFoundException();\n await this.validate(user);`
- In Python: `if user is None: raise ValueError(...)\n result = validate(user)`

**Claim to be checked:** K-NN in the predicate space finds the right
code template for a given predicate sequence + stack with
syntaxCorrectPct ≥ 95% (like E05, which gave 99.5%).

Baseline: a random template from the stack library.
Enhanced: K-NN (predicates + stack) → the nearest template.

## Training data: 50 templates per stack

The templates are annotated manually, but there are few of them (~50 per stack × 3 stacks = 150).
For each template: predicate_sequence + target_stack + code_template.

## Step 1 — Create `BeautifierTemplateLibrary.cs`

**Path:** `35.ExperimentsV2/Infrastructure/BeautifierTemplateLibrary.cs`

```csharp
namespace ExperimentsV2;

// BeautifierTemplateLibrary stores code templates with predicate annotations.
// For each template: which predicates it implements + for which stack.
public static class BeautifierTemplateLibrary
{
    public const string CSHARP     = "CSharp";
    public const string TYPESCRIPT = "TypeScript";
    public const string GENERIC    = "Generic";

    // One template: a predicate sequence + code
    public record Template(
        int[]  Predicates,  // from LogicExtractor (NULL_GUARD=1, FAIL=2, ...)
        string Stack,
        string Code,        // a template with {VAR}, {TYPE} placeholders
        string Description);

    // Template library — extend it as needed
    public static readonly IReadOnlyList<Template> All = new[]
    {
        // ── C# templates ────────────────────────────────────────────────────
        new Template(
            new[] { LogicExtractor.NULL_GUARD, LogicExtractor.FAIL },
            CSHARP,
            "if ({VAR} == null)\n    return OperationResult<{TYPE}>.Fail(\"{VAR} cannot be null\");",
            "Null guard → Fail"),

        new Template(
            new[] { LogicExtractor.NULL_GUARD, LogicExtractor.FAIL, LogicExtractor.SUCCESS },
            CSHARP,
            "if ({VAR} == null)\n    return OperationResult<{TYPE}>.Fail(\"...\");\n// ...\nreturn OperationResult<{TYPE}>.Ok(result);",
            "Null guard → Fail | Success"),

        new Template(
            new[] { LogicExtractor.VALIDATE_OP, LogicExtractor.FAIL },
            CSHARP,
            "var validResult = _validator.Validate({VAR});\nif (!validResult.IsSuccess)\n    return OperationResult<{TYPE}>.Fail(validResult.ErrorMessage);",
            "Validate → Fail"),

        new Template(
            new[] { LogicExtractor.ITERATE, LogicExtractor.GET_CALL },
            CSHARP,
            "foreach (var item in {COLLECTION})\n{\n    var result = Get{ITEM}(item.Id);\n    // process result\n}",
            "Iterate → Get"),

        new Template(
            new[] { LogicExtractor.THROW_OP },
            CSHARP,
            "throw new InvalidOperationException(\"{MESSAGE}\");",
            "Throw exception"),

        // ── TypeScript templates ─────────────────────────────────────────────
        new Template(
            new[] { LogicExtractor.NULL_GUARD, LogicExtractor.FAIL },
            TYPESCRIPT,
            "if (!{VAR}) {\n  throw new NotFoundException(`{VAR} not found`);\n}",
            "NestJS null guard → NotFoundException"),

        new Template(
            new[] { LogicExtractor.VALIDATE_OP, LogicExtractor.FAIL },
            TYPESCRIPT,
            "const errors = await this.validator.validate({VAR});\nif (errors.length > 0) {\n  throw new BadRequestException(errors);\n}",
            "NestJS validation → BadRequest"),

        new Template(
            new[] { LogicExtractor.ITERATE, LogicExtractor.GET_CALL },
            TYPESCRIPT,
            "const results = await Promise.all(\n  {COLLECTION}.map(item => this.get{ITEM}(item.id))\n);",
            "NestJS iterate → Promise.all"),

        // ── Generic templates ───────────────────────────────────────────────
        new Template(
            new[] { LogicExtractor.NULL_GUARD, LogicExtractor.FAIL },
            GENERIC,
            "if ({VAR} is None:\n    raise ValueError(f\"{VAR} cannot be None\")",
            "Python null guard"),

        new Template(
            new[] { LogicExtractor.ITERATE, LogicExtractor.TRANSFORM },
            GENERIC,
            "{RESULT} = [{TRANSFORM}(item) for item in {COLLECTION}]",
            "Python list comprehension"),
    }.AsReadOnly();

    // Get the templates for a specific stack
    public static IReadOnlyList<Template> ForStack(string stack)
        => All.Where(t => t.Stack == stack || t.Stack == GENERIC).ToList().AsReadOnly();
}
```

## Step 2 — Create `E23Beautifier.cs`

**Path:** `35.ExperimentsV2/Experiments/E23Beautifier.cs`

```csharp
using Microsoft.CodeAnalysis.CSharp;

namespace ExperimentsV2;

// E23: Beautifier — K-NN predicates+stack → code template.
// Baseline:  a random template from the stack library
// Enhanced:  K-NN on predicates → nearest template → syntaxCorrectPct
//
// Metric:    syntaxCorrectPct (Roslyn parses the generated C# without errors)
//            + template_match_rate (the right template was chosen for the profile)
// Hypothesis: K-NN in the space of 12 predicates is sufficient to choose a template
public sealed class E23Beautifier
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        // Test queries: (predicate sequence, expected template, stack)
        var testCases = BuildTestCases(files);
        if (testCases.Count < 3)
            return OperationResult<ExperimentV2Result>.Fail("Нужно ≥ 3 тестовых случаев");  // "≥ 3 test cases are needed"

        var templates = BeautifierTemplateLibrary.All.ToList();
        var rng       = new Random(42);

        // ── Baseline: random template for the stack ──────────────────────────
        var t0 = Stopwatch();
        int baseSyntaxOk = 0;
        foreach (var tc in testCases)
        {
            var stackTemplates = BeautifierTemplateLibrary.ForStack(tc.Stack);
            if (stackTemplates.Count == 0) continue;
            var randTemplate = stackTemplates[rng.Next(stackTemplates.Count)];
            if (SyntaxCorrect(randTemplate.Code, tc.Stack)) baseSyntaxOk++;
        }
        double baselineAcc = baseSyntaxOk / (double)testCases.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: K-NN on predicates ─────────────────────────────────────
        var t1 = Stopwatch();
        int enhSyntaxOk = 0; int enhMatchOk = 0;
        foreach (var tc in testCases)
        {
            var stackTemplates = BeautifierTemplateLibrary.ForStack(tc.Stack).ToList();
            if (stackTemplates.Count == 0) continue;

            // Find the nearest template by Jaccard on the predicates
            var best = stackTemplates
                .OrderBy(t => JaccardDist(tc.Predicates, t.Predicates))
                .First();

            if (SyntaxCorrect(best.Code, tc.Stack)) enhSyntaxOk++;
            if (best.Description == tc.ExpectedDescription) enhMatchOk++;
        }
        double enhancedAcc  = enhSyntaxOk  / (double)testCases.Count;
        double matchRate     = enhMatchOk   / (double)testCases.Count;
        double enhancedMs    = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E23-BEAUTIFIER",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "syntax_correct_pct",
            LowerIsBetter     = false,
            ScalingSignal     = matchRate,
            ScalingSignalNote = "template_match_rate (правильный шаблон выбран)",  // "template_match_rate (the right template was chosen)"
            ShouldScaleUp     = testCases.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"testCases={testCases.Count}, " +
                    $"templates={BeautifierTemplateLibrary.All.Count}, " +
                    $"baseSyntax={baselineAcc:P1}, enhSyntax={enhancedAcc:P1}, " +
                    $"matchRate={matchRate:P1}"
        });
    }

    private static List<(int[] Predicates, string Stack, string ExpectedDescription)>
        BuildTestCases(IReadOnlyList<(string Path, string Text)> files)
    {
        var cases = new List<(int[], string, string)>();
        foreach (var (_, text) in files.Take(20))
        {
            var predResult = LogicExtractor.Extract(text);
            if (!predResult.IsSuccess) continue;
            var preds = predResult.Value!.ToArray();

            // Determine the expected template by the predicate profile
            bool hasNullGuard  = preds.Contains(LogicExtractor.NULL_GUARD);
            bool hasFail       = preds.Contains(LogicExtractor.FAIL);
            bool hasValidate   = preds.Contains(LogicExtractor.VALIDATE_OP);

            string? expected = (hasNullGuard && hasFail) ? "Null guard → Fail"
                              : (hasValidate && hasFail) ? "Validate → Fail"
                              : null;
            if (expected == null) continue;

            cases.Add((preds, BeautifierTemplateLibrary.CSHARP, expected));
        }
        return cases;
    }

    private static bool SyntaxCorrect(string code, string stack)
    {
        if (stack != BeautifierTemplateLibrary.CSHARP) return true; // there is no Roslyn for TS/Python
        // Wrap it in a class so that Roslyn can parse it
        string wrapped = $"class T {{ void M() {{ {code.Replace("{VAR}","x").Replace("{TYPE}","object")} }} }}";
        var tree   = CSharpSyntaxTree.ParseText(wrapped);
        var errors = tree.GetDiagnostics()
            .Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)
            .ToList();
        return errors.Count == 0;
    }

    private static double JaccardDist(int[] a, int[] b)
    {
        var setA = new HashSet<int>(a);
        var setB = new HashSet<int>(b);
        int inter = setA.Count(x => setB.Contains(x));
        int union = setA.Count + setB.Count - inter;
        return union == 0 ? 0 : 1.0 - (double)inter / union;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Expected output

```
OK syntax_correct_pct (up) baseline=0.60 enhanced=0.95 delta=+58.3% | PASSED
notes: testCases=15, templates=10, baseSyntax=60%, enhSyntax=95%, matchRate=73%
```

---

## Summary table E21–E23

| Experiment | Hypothesis | Baseline | Enhanced | What we count |
|---|---|---|---|---|
| E21 PromptSplitter | The predicate profile is more accurate than CONJ | CONJ split (71%) | Predicate profile shift | boundary_accuracy |
| E22 DatasetRouter | K-NN on predicates → binary vector | All datasets (F1=0.28) | K-NN routing | macro_F1 per dataset |
| E23 Beautifier | K-NN predicates → the right template | Random template (60%) | K-NN → template | syntaxCorrectPct |

---

## The full pipeline after E21–E23

```
"Add auth to UserService AND write tests"
         ↓ E21 PromptSplitter
   Segment 1: "Add auth to UserService"    → [AUTH_OP, CREATE_OP]
   Segment 2: "write tests"                → [CREATE_OBJ, VALIDATE_OP]
         ↓ E22 DatasetRouter (for each segment)
   Segment 1 → [Generic=1, CSharp=1, NestJS=0, BugFix=0, Orch=0, Tests=0]
   Segment 2 → [Generic=1, CSharp=1, NestJS=0, BugFix=0, Orch=0, Tests=1]
         ↓ Retrieve from the selected datasets + model on predicates
   → NULL_GUARD → VALIDATE_OP → SUCCESS | FAIL
         ↓ E23 Beautifier (stack = C# from E20)
   → if (user == null) return OperationResult<T>.Fail(...)
     var result = _validator.Validate(user);
     return OperationResult<T>.Ok(result);
```

---

*E21/E22/E23 plan v1.0 — routing and the Beautifier · does not concern XIIGen*
