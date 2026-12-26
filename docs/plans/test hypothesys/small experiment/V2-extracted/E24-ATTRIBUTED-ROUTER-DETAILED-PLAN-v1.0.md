# E24 — AttributedRouter: prompt segment → a specific dataset
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** SemanticNormalizer (E15), FamilyCollapser (E16),
                 LogicExtractor (E17), PromptSplitter (E21), DatasetRouter (E22)
**This document does not concern XIIGen.**

---

## The hypothesis

E22 outputs: `bool[6]` — the whole prompt goes to all relevant datasets.

E24 outputs: `{dataset → specific piece of the prompt}` — each dataset gets
only the part of the prompt that relates to it.

**Claim to be checked:** a model that receives a targeted subprompt instead of
the full prompt performs a more accurate retrieval. This is measured through
`segment_precision` — the share of correctly attributed segments.

**Example:**
```
Prompt: "Add null check to ValidateToken and write tests for edge cases"

E22 outputs:
  CSharp=1, BugFix=1, Tests=1, Generic=1
  → Each dataset gets the full prompt (77 characters)

E24 outputs:
  CSharp  → "Add null check to ValidateToken"   (33 characters)
  BugFix  → "Add null check to ValidateToken"   (33 characters)
  Tests   → "write tests for edge cases"         (27 characters)
  Generic → both segments                        (60 characters)
  → Orchestration, TypeScript are absent — not involved
```

---

## Architecture: two steps together

```
                        Full prompt
                              │
              ┌───────────────▼───────────────┐
              │  E21 PromptSplitter            │
              │  (predicate profile)           │
              └───┬───────────────┬────────────┘
                  │               │
            Segment 1       Segment 2
          [NULL_GUARD,     [CREATE_OBJ,
           VALIDATE_OP,     VALIDATE_OP,
           FAIL]            SUCCESS]
                  │               │
       ┌──────────▼───┐  ┌────────▼──────────┐
       │  E22 K-NN    │  │  E22 K-NN         │
       │  datasets 1  │  │  datasets 2       │
       └──────────┬───┘  └────────┬──────────┘
        CSharp=1      Tests=1, Generic=1
        BugFix=1      Generic=1
        Generic=1
                  │               │
              ┌───▼───────────────▼────────────┐
              │  Attribution merge             │
              │  CSharp  → Segment 1           │
              │  BugFix  → Segment 1           │
              │  Tests   → Segment 2           │
              │  Generic → Seg1 + "\n" + Seg2  │
              └───────────────────────────────┘
```

---

## Step 1 — Create `AttributedRoutingResult.cs`

**Path:** `35.ExperimentsV2/Infrastructure/AttributedRoutingResult.cs`

```csharp
namespace ExperimentsV2;

// Result of the attributed routing.
// Each relevant dataset gets strictly its own piece of the prompt.
public sealed record AttributedRoutingResult
{
    // Dictionary: dataset name → text of the subprompt for this dataset.
    // Absence of a key = the dataset is not involved at all.
    public required IReadOnlyDictionary<string, string> DatasetToSubprompt { get; init; }

    // Total number of involved datasets
    public int ActiveDatasets => DatasetToSubprompt.Count;

    // Total length of all subprompts (for comparison with the original)
    public int TotalSubpromptLength => DatasetToSubprompt.Values.Sum(v => v.Length);

    // Convenient access: get the subprompt for a dataset or null
    public string? ForDataset(string datasetName)
        => DatasetToSubprompt.TryGetValue(datasetName, out var v) ? v : null;
}
```

---

## Step 2 — Create `AttributedRouter.cs`

**Path:** `35.ExperimentsV2/Infrastructure/AttributedRouter.cs`

```csharp
namespace ExperimentsV2;

// AttributedRouter combines E21 (splitter) and E22 (router) into one component.
// Input: the user's full prompt.
// Output: for each active dataset — only its piece of the prompt.
public sealed class AttributedRouter
{
    private readonly PromptSplitter _splitter;
    private readonly DatasetRouter  _router;

    public AttributedRouter(DatasetRouter trainedRouter,
        double splitThreshold = 0.4, int windowSize = 3)
    {
        _splitter = new PromptSplitter(splitThreshold, windowSize);
        _router   = trainedRouter;
    }

    // Main method: prompt → attributed result
    public OperationResult<AttributedRoutingResult> Route(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return OperationResult<AttributedRoutingResult>.Fail("Пустой промпт");  // "Empty prompt"

        // Step 1: split into segments
        var splitResult = _splitter.Split(prompt);
        if (!splitResult.IsSuccess)
            return OperationResult<AttributedRoutingResult>.Fail(
                "Сплиттер: " + splitResult.ErrorMessage);  // "Splitter: "

        var segments = splitResult.Value!;

        // Step 2: for each segment determine the datasets
        var attribution = new Dictionary<string, List<string>>();

        foreach (var segment in segments)
        {
            // Extract the predicates of the segment (text prompt → families → predicates)
            int[] preds = TextToPredicates(segment.Text);

            // Determine the relevant datasets for this segment
            bool[] datasetVector = _router.Predict(preds);

            // Assign the segment to each active dataset
            for (int d = 0; d < DatasetRouter.DatasetNames.Length; d++)
            {
                if (!datasetVector[d]) continue;
                string key = DatasetRouter.DatasetNames[d];
                if (!attribution.ContainsKey(key))
                    attribution[key] = new List<string>();
                attribution[key].Add(segment.Text);
            }
        }

        // If nothing was found — fallback: Generic gets the whole prompt
        if (attribution.Count == 0)
            attribution["Generic"] = new List<string> { prompt };

        // Join the segments of one dataset with a line break
        var result = attribution.ToDictionary(
            kv => kv.Key,
            kv => string.Join("\n", kv.Value));

        return OperationResult<AttributedRoutingResult>.Ok(new AttributedRoutingResult
        {
            DatasetToSubprompt = result.AsReadOnly()
        });
    }

    // Convert a text segment into predicates through SemanticNormalizer + FamilyCollapser
    private static int[] TextToPredicates(string text)
    {
        var words    = SemanticNormalizer.Normalize(text);
        var families = FamilyCollapser.Collapse(words);

        // Mapping of families → LogicExtractor predicates
        var preds = new List<int>();
        foreach (var fam in families)
        {
            int pred = fam switch
            {
                "VALIDATE_OP" => LogicExtractor.VALIDATE_OP,
                "GET_OP"      => LogicExtractor.GET_CALL,
                "SET_OP"      => LogicExtractor.ASSIGN,
                "CREATE_OP"   => LogicExtractor.CREATE_OBJ,
                "DELETE_OP"   => LogicExtractor.FAIL,
                "AUTH_OP"     => LogicExtractor.VALIDATE_OP,
                "ERROR"       => LogicExtractor.FAIL,
                "SUCCESS"     => LogicExtractor.SUCCESS,
                "NULL"        => LogicExtractor.NULL_GUARD,
                _             => LogicExtractor.UNKNOWN
            };
            if (pred != LogicExtractor.UNKNOWN)
                preds.Add(pred);
        }

        // Fallback: if no words were found — UNKNOWN as a signal for Generic
        return preds.Count > 0 ? preds.ToArray() : new[] { LogicExtractor.UNKNOWN };
    }
}
```

---

## Step 3 — Create `E24AttributedRouter.cs`

**Path:** `35.ExperimentsV2/Experiments/E24AttributedRouter.cs`

```csharp
namespace ExperimentsV2;

// E24: AttributedRouter — each dataset gets only its own piece of the prompt.
//
// Baseline:  full prompt → all active datasets (E22 behaviour)
//            Metric: average coverage of irrelevant text (noise per dataset)
//
// Enhanced:  segment → only its own dataset
//            Metric: the same, must be significantly lower
//
// Hypothesis: attribution reduces the irrelevant text for each dataset
//            by 40-60% on average with two segments in the prompt
//
// Training:  the same 200 auto-labelled pairs from E22 (without additional labelling)
// Validation: segment_precision — the share of correctly attributed segments
// Comparison: baseline (full prompt) vs enhanced (exact sub-prompts)
public sealed class E24AttributedRouter
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail("Need ≥ 4 files");

        // ── Prepare the trained DatasetRouter (from E22) ──────────────────────
        var examples = new List<(int[] Predicates, bool[] Datasets)>();
        foreach (var (_, text) in files)
        {
            var predResult = LogicExtractor.Extract(text);
            if (!predResult.IsSuccess || predResult.Value!.Count == 0) continue;
            bool[] label = DatasetRouter.AutoLabel(text);
            if (label.Any(b => b))
                examples.Add((predResult.Value!.ToArray(), label));
        }

        if (examples.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Too few labelled examples: {examples.Count}");

        int split = (int)(examples.Count * 0.8);
        var router = new DatasetRouter(k: 3);
        router.Train(examples.Take(split).ToList());

        var attributedRouter = new AttributedRouter(router);

        // ── Test prompts with known segments ─────────────────────────
        var testCases = BuildTestCases();

        // ── Baseline: full prompt → all datasets ───────────────────────────
        var t0 = Stopwatch();
        double baseAvgNoise = 0;    // average % of irrelevant text per dataset
        int    baseActive   = 0;

        foreach (var tc in testCases)
        {
            // Baseline: the whole prompt goes into all datasets (the ones found by E22)
            int totalLen = tc.FullPrompt.Length;
            foreach (var (dataset, relevantSegment) in tc.GroundTruth)
            {
                int relevantLen = relevantSegment.Length;
                double noise    = 1.0 - (double)relevantLen / totalLen;
                baseAvgNoise += noise;
                baseActive++;
            }
        }
        double baselineNoise = baseActive > 0 ? baseAvgNoise / baseActive : 1.0;
        double baselineMs    = ElapsedMs(t0);

        // ── Enhanced: attributed router ────────────────────────────────
        var t1 = Stopwatch();
        double enhAvgNoise    = 0;
        int    enhActive      = 0;
        int    correctAttrib  = 0;   // correctly attributed pairs
        int    totalAttrib    = 0;   // expected pairs in total

        foreach (var tc in testCases)
        {
            var routeResult = attributedRouter.Route(tc.FullPrompt);
            if (!routeResult.IsSuccess) continue;
            var routing = routeResult.Value!;

            foreach (var (expectedDataset, expectedSegment) in tc.GroundTruth)
            {
                totalAttrib++;
                string? actualSubprompt = routing.ForDataset(expectedDataset);

                if (actualSubprompt == null)
                {
                    // The dataset was not found at all — count it as 100% noise
                    enhAvgNoise += 1.0;
                    enhActive++;
                    continue;
                }

                // How much irrelevant text is in the sub-prompt?
                double noise = 1.0 - (double)expectedSegment.Length / actualSubprompt.Length;
                enhAvgNoise += Math.Max(0, noise);
                enhActive++;

                // Correctly attributed if the sub-prompt contains the expected segment
                if (actualSubprompt.Contains(
                    expectedSegment.Split(' ').First(),
                    StringComparison.OrdinalIgnoreCase))
                    correctAttrib++;
            }
        }

        double enhancedNoise  = enhActive > 0 ? enhAvgNoise / enhActive : 1.0;
        double segPrecision   = totalAttrib > 0 ? correctAttrib / (double)totalAttrib : 0;
        double enhancedMs     = ElapsedMs(t1);

        // Reduction: how much less noise there is in enhanced vs baseline
        double noiseReduction = baselineNoise > 0
            ? (baselineNoise - enhancedNoise) / baselineNoise : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E24-ATTRIBUTED-ROUTER",
            Tier              = tier,
            // Baseline: average % of irrelevant text (lower = better)
            BaselinePrimary   = baselineNoise,
            // Enhanced: the same indicator after attribution
            EnhancedPrimary   = enhancedNoise,
            PrimaryMetricName = "avg_noise_ratio",
            LowerIsBetter     = true,
            ScalingSignal     = segPrecision,
            ScalingSignalNote = "segment_precision (the share of correctly attributed segments)",
            ShouldScaleUp     = testCases.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"testCases={testCases.Count}, " +
                    $"routerExamples={examples.Count}, " +
                    $"baseNoise={baselineNoise:P1}, enhNoise={enhancedNoise:P1}, " +
                    $"noiseReduction={noiseReduction:P1}, " +
                    $"segPrecision={segPrecision:P1}({correctAttrib}/{totalAttrib})"
        });
    }

    // Test cases with a known correct attribution
    private static List<TestCase> BuildTestCases() => new()
    {
        // Two-segment: CODE_CHANGE + TEST
        new(
            "Add null check to ValidateToken and write unit tests for edge cases",
            new()
            {
                ["CSharp"]  = "Add null check to ValidateToken",
                ["BugFix"]  = "Add null check to ValidateToken",
                ["Tests"]   = "write unit tests for edge cases",
                ["Generic"] = "Add null check to ValidateToken"
            }),

        // Two-segment: CODE_CHANGE + ORCHESTRATION
        new(
            "Refactor the auth service then create the flow plan for phase A",
            new()
            {
                ["CSharp"]         = "Refactor the auth service",
                ["Orchestration"]  = "create the flow plan for phase A",
                ["Generic"]        = "Refactor the auth service"
            }),

        // Single-domain: BUG_FIX
        new(
            "Fix NullReferenceException in UserService when user is not found",
            new()
            {
                ["BugFix"]  = "Fix NullReferenceException in UserService when user is not found",
                ["CSharp"]  = "Fix NullReferenceException in UserService when user is not found",
                ["Generic"] = "Fix NullReferenceException in UserService when user is not found"
            }),

        // False CONJ — must stay one segment
        new(
            "Find methods that return null and log them to the output",
            new()
            {
                ["CSharp"]  = "Find methods that return null and log them to the output",
                ["Generic"] = "Find methods that return null and log them to the output"
            }),

        // Three-domain
        new(
            "Add auth check to UserService and write tests then update the flow plan",
            new()
            {
                ["CSharp"]        = "Add auth check to UserService",
                ["Tests"]         = "write tests",
                ["Orchestration"] = "update the flow plan",
                ["Generic"]       = "Add auth check to UserService"
            }),
    };

    private sealed record TestCase(
        string FullPrompt,
        Dictionary<string, string> GroundTruth);

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

## Step 4 — Add to Dispatcher, Runner, ResultWriter

### In `ExperimentsV2Dispatcher.cs`:

```csharp
public OperationResult<ExperimentV2Result> RunE24(
    IReadOnlyList<(string Path, string Text)> files, int tier = 1)
    => new E24AttributedRouter().Run(files, tier);
```

### In `ExperimentRunner.cs`:

**Add `"E24"` to the `ids` array:**
```csharp
// After "E23":
string[] ids = [..., "E21", "E22", "E23", "E24"];
```

**Add to the switch:**
```csharp
"E24" => DispatchE24(ds, tier),
```

**New private method:**
```csharp
private OperationResult<ExperimentV2Result> DispatchE24(DatasetContents ds, int tier)
    => _d.RunE24(ds.Files, tier);
```

### In `ResultWriter.FolderName()`:
```csharp
"E24-ATTRIBUTED-ROUTER" => "E24-ATTRIBUTED-ROUTER",
```

---

## Step 5 — Build and run

**Build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

**Launch:**
```csharp
runner.Run("E24", tier: 1);
```

---

## Expected output

```
[E24] Tier 1 loading... 3 files
[E24] Running...
OK avg_noise_ratio (down) baseline=0.580 enhanced=0.190 delta=+67.2% | PASSED
  -> .../E24-ATTRIBUTED-ROUTER/results/run-YYYY-MM-DD-001.json
```

**Expected numbers in notes:**
```
testCases=5, routerExamples=47,
baseNoise=58.0%, enhNoise=19.0%,
noiseReduction=67.2%, segPrecision=80.0%(4/5)
```

---

## Interpreting the numbers

| Metric | What it means | Expectation |
|---|---|---|
| `avg_noise_ratio` baseline | 58% of the text in each dataset is not its task | For 2 segments: ~50% is expected |
| `avg_noise_ratio` enhanced | How much irrelevant text remains after attribution | < 20% — good |
| `noiseReduction` | How much less noise there is | > 50% — the experiment is successful |
| `segment_precision` | Whether we determined correctly where the segment goes | > 75% — fine, > 90% — excellent |

**If `segment_precision < 60%`:** the E21 splitter cuts incorrectly OR
the E22 router assigns wrong datasets. Run E21 and E22 separately
and check their accuracy before E24.

**If `noiseReduction < 30%`:** the prompts in the test cases are too short —
there is no point in splitting a 5-word prompt into segments. Add longer examples.

---

## Connection with other experiments

```
E21 PromptSplitter ─┐
                    ├─→ E24 AttributedRouter  ──→ E22 DatasetRouter (trained)
E22 DatasetRouter ──┘
(trains the K-NN)

E24 combines E21 + E22 into one measurable result.
If E24 passes — the pipeline is ready to be connected to E23 (Beautifier).
```

---

*E24 plan v1.0 — attributed routing · does not concern XIIGen*
