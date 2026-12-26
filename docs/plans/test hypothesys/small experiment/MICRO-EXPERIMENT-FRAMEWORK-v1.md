# MICRO-EXPERIMENT-FRAMEWORK-v1
## Six micro-experiments with llm_mvp_core as the dataset

**Project:** llm-mvp-core — Micro-Experiment Framework\
**Dataset level 1 (micro):** 01.Tokenizer + 02.DatasetPipeline + 05.Embeddings + 07.GraphEngine + 09.Inference + 10.LoRA — the six smallest subprojects, ~9 100 tokens, 195 files\
**Goal:** each experiment runs in < 30 seconds, uses < 200 MB RAM, without training a neural network\
**This document does not concern XIIGen.**

---

## Why the project itself as the dataset

The llm_mvp_core project contains 195 .cs files, ~78K words, ~199K BPE tokens. This is real C# code with a known structure: we know the right answers (the compiler confirms the syntax), we can measure precisely, we can run it on any laptop.

```
Dataset levels — we expand gradually:

Tier 1 — micro    ~9 100 tokens     6 subprojects    < 5 seconds per experiment
Tier 2 — small    ~61 000 tokens   18 subprojects    < 30 seconds
Tier 3 — medium  ~141 000 tokens   all subprojects   < 2 minutes
Tier 4 — project  any external C# repository         < 10 minutes
Tier 5 — dataset  CodeSearchNet C# (~500K functions) hours (one-off)

Transition rule: an experiment passed Tier N (all metrics +5%) → it is automatically
run on Tier N+1. If it did not pass, we tune the parameters and repeat.
```

---

## Output format: JSON + MD

Each run produces two files in `experiments/results/`:

```
experiments/
  results/
    E01-AST-tokenizer/
      run-2026-04-30-001.json    ← machine-readable result
      run-2026-04-30-001.md      ← human-readable report
    E02-frequency-ranking/
      run-2026-04-30-001.json
      run-2026-04-30-001.md
    ...
  schema/
    experiment-result-v1.json    ← JSON Schema (already created)
  summaries/
    progress.json                ← summary of all experiments
    progress.md                  ← summary table for a human
```

### Template of the JSON result (filled in automatically on every run)

```json
{
  "meta": {
    "experiment_id": "E01-AST-TOKENIZER-v1",
    "experiment_name": "AST nodes instead of BPE tokens",
    "hypothesis": "Tokenization through the Roslyn AST will reduce the vocabulary 5 times and increase the accuracy of next-token prediction",
    "run_timestamp_utc": "2026-04-30T12:00:00Z",
    "machine": { "os": "Windows 11", "cpu": "...", "ram_total_mb": 16384, "dotnet_version": "9.0" }
  },
  "dataset": {
    "tier": 1,
    "tier_name": "micro — 01.Tokenizer + 02.DatasetPipeline",
    "files_count": 19,
    "tokens_approx": 3099,
    "size_bytes": 12516
  },
  "baseline": {
    "name": "BPE-flat",
    "description": "Standard BPE tokenization, vocabulary 256-1000",
    "metrics": { "...": "..." }
  },
  "improved": {
    "name": "AST-roslyn",
    "description": "Tokens = AST node types, vocabulary ~200 types",
    "change_applied": "CSharpSyntaxTree.ParseText → tree nodes instead of strings",
    "metrics": { "...": "..." }
  },
  "delta": {
    "prediction_error_pct": -18.4,
    "time_ms_pct": 12.3,
    "memory_peak_mb_pct": -22.1,
    "cpu_avg_pct_pct": -8.5,
    "disk_write_bytes_pct": -67.2,
    "goal_met": true
  },
  "verdict": {
    "passed": true,
    "summary": "AST tokenization reduced the prediction error by 18% and shrank the vocabulary 4.7 times. The time grew slightly because of Roslyn parsing (+12%), but all other metrics improved.",
    "metrics_that_improved": ["prediction_error", "memory_peak_mb", "cpu_avg_pct", "disk_write_bytes"],
    "metrics_that_regressed": ["time_ms"],
    "next_action": "PROMOTE_TO_NEXT_TIER",
    "notes": "Consider caching the AST to cut the time in the next run"
  }
}
```

### Template of the MD report (one file = one run)

```markdown
# E01 — AST nodes instead of BPE tokens
**Started:** 30 April 2026, 12:00 UTC
**Dataset:** Tier 1 — micro (~3 099 tokens, 19 files)
**Hypothesis:** Tokenization through the AST will reduce the vocabulary 5 times and increase the accuracy

## Result: ✅ PASSED → promote to Tier 2

| Metric | Baseline (BPE) | Improved (AST) | Change |
|---|---|---|---|
| Prediction error | 31.2% | 25.5% | **-18.4% ✅** |
| Time (ms) | 45 ms | 50 ms | +12.3% ⚠️ |
| Memory (MB) | 87 MB | 68 MB | **-22.1% ✅** |
| CPU (average) | 23% | 21% | **-8.5% ✅** |
| Disk (bytes) | 48 KB | 16 KB | **-67.2% ✅** |

## What happened
The Roslyn AST parses a C# file in ~8 ms. The vocabulary shrank from 347 BPE tokens
to 73 AST types. The model sees StructuredType instead of "class" + " " + name.

## What to do next
Run E01 on Tier 2. Add an AST cache to remove the +12% in time.
```

---

## Six experiments

### E01 — AST tokenization vs BPE (level 33)

**Hypothesis:** representing code as AST node types (200 types) instead of BPE tokens (1000+) reduces the prediction error and the storage size.

**What we measure:**
- Baseline: BPE tokenizer from subproject 01: vocabulary size, accuracy of next-token prediction by N-grams
- Improved: Roslyn CSharpSyntaxTree → node types as tokens, the same N-grams

**How we measure accuracy (without training a neural network):**
```
1. Take 100 random positions in the code
2. For each position: look at the 3 previous tokens
3. Find all occurrences of the same 3-gram in the rest of the code
4. Predict the next token as the most frequent one after this 3-gram
5. Absolute error = the share of positions where the prediction did not match

Baseline: 3-grams of BPE tokens (strings such as "public", " bool", " Validate")
Improved: 3-grams of AST types (nodes such as "MethodDecl", "ReturnType", "Identifier")
```

**Implementation (C#, < 50 lines of working code):**
```csharp
// Experiment01Runner.cs
// Runs E01: BPE vs AST, measures 5 metrics, writes JSON + MD

public sealed class Experiment01Runner
{
    private readonly string projectRoot;    // root of llm_mvp_core
    private readonly ILogger logger;

    public async Task<ExperimentResult> RunAsync(DatasetTier tier)
    {
        var files     = LoadFilesForTier(tier);
        var stopwatch = Stopwatch.StartNew();
        var memBefore = GC.GetTotalMemory(true);

        // Baseline: BPE tokenization
        var bpeTokens  = TokenizeAllFilesBpe(files);
        var bpeMetrics = MeasureNGramAccuracy(bpeTokens, ngram: 3, samples: 100);

        // Improved: AST nodes
        var astTokens  = TokenizeAllFilesAst(files);
        var astMetrics = MeasureNGramAccuracy(astTokens, ngram: 3, samples: 100);

        return BuildResult("E01", bpeMetrics, astMetrics, stopwatch, memBefore);
    }

    private IReadOnlyList<string> TokenizeAllFilesAst(IReadOnlyList<string> files)
    {
        var tokens = new List<string>();
        foreach (var file in files)
        {
            // Roslyn parses the file into a syntax tree
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file));

            // Traverse all nodes of the tree and take their type as a token
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                // SyntaxKind.MethodDeclaration → "MethodDecl" (short name)
                tokens.Add(node.Kind().ToString().Replace("Syntax", ""));
            }
        }
        return tokens;
    }
}
```

**Expected result on Tier 1:**
- Prediction error: -15 to -25% (a vocabulary 4–5 times smaller = fewer options)
- Time: +5 to +15% (Roslyn parsing adds ~8 ms per file)
- Memory: -20 to -35% (tokens as enum values, not strings)
- CPU: -5 to -10%
- Disk: -50 to -70% (AST serialisations are more compact)

**Minimal resources:**
- Run time: ~3–8 seconds on Tier 1
- RAM: ~40–60 MB
- CPU: a short peak during Roslyn parsing, then quiet
- Disk: ~2–5 KB JSON + ~1 KB MD

---

### E02 — Ranking by frequency (level 34)

**Hypothesis:** if we suggest the most frequently occurring next token for a given type, the accuracy of method prediction will increase compared with an alphabetical list.

**What we measure:**
- Baseline: for the expression `myList.`, a random or alphabetical order of methods
- Improved: order by call frequency in the project (from UsageFrequencyCollector statistics)

**How we measure without a neural network:**
```
1. Find all expressions of the form `type.method()` in the code
2. For 50 such expressions, hide the part after the dot
3. Baseline: suggest the first method alphabetically
4. Improved: suggest the method with the highest frequency for this type
5. Compare top-1 and top-5 accuracy
```

**Expected result:**
- Top-1 accuracy: +20 to +35% (frequency order vs alphabetical)
- Time: similar to baseline (dictionary lookup O(1))
- Memory: +5% (storing the frequency table)

---

### E03 — N-gram model (level 35)

**Hypothesis:** an N-gram model trained on the project itself predicts the next token more accurately than random guessing.

**What we measure:**
- Baseline: random prediction from the vocabulary (lower bound)
- Improved: a bigram model P(B|A) trained on this project
- Improved+: a trigram model P(C|A,B)

**Progressive measurement:**
```
Run 1: bigram on Tier 1 (6 files) → we expect +15 to +30%
Run 2: trigram on Tier 1 → we expect another +10 to +15%
Run 3: bigram on Tier 2 (18 files) → we expect +5 to +10% over Tier 1
```

**Key metric: perplexity (difficulty of prediction):**
```
Perplexity = 2^(-mean_log2_probability)
Lower = the model is more confident = it predicts better

Baseline (random, vocabulary of 500 tokens): perplexity ~500
Bigram: we expect perplexity ~50-100
Trigram: we expect ~20-50
Neural network (for comparison in the future): ~5-15
```

---

### E04 — BM25 search over the local context (level 36)

**Hypothesis:** BM25 search over the other files of the project finds relevant context that improves prediction in autocompletion.

**What we measure:**
- Baseline: prediction only from the local context (the current file)
- Improved: BM25 search over all files of the project + adding what was found to the context

**How we measure:**
```
1. Take 30 expressions where the method is defined in another file
   (for example: jwtService.Validate is not defined where it is called)
2. Baseline: predict only from the local file → often a miss
3. Improved: BM25 on the keyword "jwtService" finds the file with the definition
             → the first 3 methods from the found file go into the suggestions
4. Recall@3: how many times the correct method got into the top 3
```

**Uses:** subproject 12 (SearchEngine — InvertedIndex + BM25Scorer), already implemented!

**Expected result:**
- Recall@3 for cross-file methods: +30 to +50%
- Time: +50 to +200% (BM25 search over files), but in absolute numbers ~20-50 ms
- Memory: +20 to +40% (index of all files)

---

### E05 — Filter of syntactically allowed tokens (level 37)

**Hypothesis:** limiting the suggestions to only syntactically allowed tokens reduces the prediction error and guarantees correctness.

**What we measure:**
- Baseline: the N-gram model suggests any token from the vocabulary
- Improved: Roslyn analyses the context → mask of allowed tokens → the N-gram model only over the allowed ones

**Special metric: syntactic correctness:**
```
For 100 predictions:
  Baseline: how many suggestions are syntactically correct
  Improved: how many suggestions are syntactically correct

Expectation:
  Baseline: ~72% syntactically correct (errors: "public public", "return if")
  Improved: ~99% (the filter removes the ones that are not allowed)
```

---

### E06 — PageRank ranking (level 38)

**Hypothesis:** methods with a high PageRank in the call graph should be suggested first and occur more often in the dataset.

**What we measure:**
- Baseline: methods ranked by the frequency of mentions in the text
- Improved: methods ranked by PageRank (who calls them × the importance of the caller)

**How we measure:**
```
1. Build the call graph from subproject 23 (OssEquivalents/CallGraphBuilder)
2. Run PageRank from subproject 07 (GraphEngine/PageRankCalculator)
3. Compare the top 10 methods by frequency vs the top 10 by PageRank
4. For each random query: which approach more often suggests the correct method

Metric: MRR (Mean Reciprocal Rank)
  MRR = mean(1/position_of_correct_answer)
  MRR=1.0 — the correct one is always first
  MRR=0.5 — the correct one is on average in the second position
```

---

## Common experiment runner (ExperimentRunner)

```csharp
// ExperimentRunner.cs
// Runs all six experiments sequentially on the given tier.
// Saves JSON + MD for each run.
// Updates progress.json and progress.md.

public sealed class ExperimentRunner : BaseService
{
    private readonly string projectRoot;     // path to llm_mvp_core
    private readonly string outputDir;       // where to write the results

    // Run all experiments on the given tier
    // tier — dataset level (1=micro, 2=small, 3=medium, ...)
    public async Task<ProgressSummary> RunAllAsync(int tier)
    {
        var runners = new IExperimentRunner[]
        {
            new Experiment01Runner(projectRoot),  // AST vs BPE
            new Experiment02Runner(projectRoot),  // Frequency
            new Experiment03Runner(projectRoot),  // N-grams
            new Experiment04Runner(projectRoot),  // BM25
            new Experiment05Runner(projectRoot),  // Filter
            new Experiment06Runner(projectRoot),  // PageRank
        };

        var results = new List<ExperimentResult>();

        foreach (var runner in runners)
        {
            Logger.LogInformation("Running {Name} on Tier {Tier}...", runner.Name, tier);

            var result = await runner.RunAsync(tier);

            // Save JSON
            await SaveJsonAsync(result, outputDir);

            // Save MD
            await SaveMarkdownAsync(result, outputDir);

            results.Add(result);

            // If the experiment passed, offer to move to the next tier
            if (result.Verdict.Passed && result.Verdict.NextAction == "PROMOTE_TO_NEXT_TIER")
            {
                Logger.LogInformation("✅ {Name} passed! Ready for Tier {Next}",
                    runner.Name, tier + 1);
            }
        }

        // Update the progress summary
        var summary = BuildProgressSummary(results, tier);
        await SaveProgressAsync(summary, outputDir);

        return summary;
    }
}
```

---

## Resource measurement (ResourceMonitor)

```csharp
// ResourceMonitor.cs
// Measures time, memory, CPU and disk while an experiment runs.
// Does not need external tools: only System.Diagnostics.
public sealed class ResourceMonitor : IDisposable
{
    private readonly Stopwatch   stopwatch;
    private readonly Process     currentProcess;
    private readonly List<double> cpuSamples;
    private readonly string      tempCounterFile;
    private Timer?               sampleTimer;

    private long diskBytesWrittenAtStart;
    private long memoryAtStart;

    public ResourceMonitor()
    {
        stopwatch        = new Stopwatch();
        currentProcess   = Process.GetCurrentProcess();
        cpuSamples       = new List<double>();
        tempCounterFile  = Path.GetTempFileName();
    }

    // Start the measurement: call it before the experiment
    public void Start()
    {
        // Remember the start values
        memoryAtStart           = GC.GetTotalMemory(forceFullCollection: true);
        diskBytesWrittenAtStart = GetDiskWrittenBytes();

        // Start a timer for periodic CPU sampling (every 100 ms)
        sampleTimer = new Timer(SampleCpu, null, 0, 100);

        stopwatch.Start();
    }

    // Stop the measurement and return the result
    public ResourceMeasurement Stop()
    {
        stopwatch.Stop();
        sampleTimer?.Dispose();

        return new ResourceMeasurement
        {
            // Time in milliseconds
            TotalTimeMs        = stopwatch.ElapsedMilliseconds,

            // Memory: peak minus start = how much the algorithm took
            MemoryPeakMb       = GC.GetTotalMemory(false) / 1_048_576.0,
            MemoryBaselineMb   = memoryAtStart / 1_048_576.0,
            MemoryAlgorithmMb  = (GC.GetTotalMemory(false) - memoryAtStart) / 1_048_576.0,

            // CPU: average over the samples
            CpuAveragePct      = cpuSamples.Count > 0 ? cpuSamples.Average() : 0,
            CpuPeakPct         = cpuSamples.Count > 0 ? cpuSamples.Max() : 0,

            // Disk: what was written during the measurement
            DiskWrittenBytes   = GetDiskWrittenBytes() - diskBytesWrittenAtStart,
        };
    }

    // Periodically sample the CPU load
    private void SampleCpu(object? state)
    {
        try
        {
            currentProcess.Refresh();
            // Approximate CPU load through the TotalProcessorTime counter
            cpuSamples.Add(currentProcess.TotalProcessorTime.TotalMilliseconds);
        }
        catch { /* silently ignore it if the process has ended */ }
    }

    // Get the bytes written to disk through the IO counter
    private static long GetDiskWrittenBytes()
    {
        try
        {
            // On Linux: /proc/self/io gives write_bytes
            if (File.Exists("/proc/self/io"))
            {
                var lines = File.ReadAllLines("/proc/self/io");
                var writeLine = lines.FirstOrDefault(l => l.StartsWith("write_bytes:"));
                if (writeLine != null && long.TryParse(writeLine.Split(':')[1].Trim(), out long bytes))
                    return bytes;
            }
        }
        catch { /* on Windows this is not available */ }
        return 0;
    }

    public void Dispose() => sampleTimer?.Dispose();
}
```

---

## Progress tracking: progress.json + progress.md

### progress.json (updated after each run)

```json
{
  "last_updated": "2026-04-30T12:00:00Z",
  "current_tier": 1,
  "experiments": {
    "E01": {
      "name": "AST tokenization",
      "status": "PASSED",
      "current_tier": 1,
      "best_delta_pct": -18.4,
      "runs_count": 1,
      "last_run": "2026-04-30T12:00:00Z"
    },
    "E02": { "status": "NOT_STARTED" },
    "E03": { "status": "NOT_STARTED" },
    "E04": { "status": "NOT_STARTED" },
    "E05": { "status": "NOT_STARTED" },
    "E06": { "status": "NOT_STARTED" }
  },
  "overall_status": "IN_PROGRESS",
  "promoted_to_tier2": [],
  "notes": "First run of E01: success. Run E02."
}
```

### progress.md (for a human)

```markdown
# Progress of the micro-experiments
**Updated:** 30 April 2026, 12:00
**Current tier:** Tier 1 (micro, ~9 100 tokens)

## Status of the experiments

| Experiment | Subproject | Status | Best result | Tier |
|---|---|---|---|---|
| E01 AST tokenization | 33 | ✅ PASSED | error -18.4% | Tier 1 |
| E02 Call frequency | 34 | ⏳ Not run | — | — |
| E03 N-gram model | 35 | ⏳ Not run | — | — |
| E04 BM25 context | 36 | ⏳ Not run | — | — |
| E05 Filter of allowed tokens | 37 | ⏳ Not run | — | — |
| E06 PageRank ranking | 38 | ⏳ Not run | — | — |

## What to do next
1. Run E02 on Tier 1
2. After E01–E06 pass on Tier 1, promote to Tier 2
```

---

## File structure in the Solution

```
llm_mvp_core/
└── experiments/                              ← new folder
    ├── schema/
    │   └── experiment-result-v1.json         ← JSON Schema (already created)
    ├── framework/
    │   ├── ExperimentResult.cs               ← C# types for JSON
    │   ├── ResourceMonitor.cs                ← measurement of 5 metrics
    │   ├── ExperimentRunner.cs               ← common runner
    │   ├── DatasetLoader.cs                  ← loading by tiers
    │   └── ReportWriter.cs                   ← writing JSON + MD
    ├── runners/
    │   ├── Experiment01_AstTokenizer.cs
    │   ├── Experiment02_FrequencyRanking.cs
    │   ├── Experiment03_NGramModel.cs
    │   ├── Experiment04_Bm25Context.cs
    │   ├── Experiment05_SyntaxFilter.cs
    │   └── Experiment06_PageRankRanking.cs
    └── results/                              ← created automatically
        ├── E01-AST-tokenizer/
        │   └── run-YYYY-MM-DD-NNN.json / .md
        ├── ...
        ├── progress.json
        └── progress.md
```

---

## Rules for saving resources

Each experiment must keep to:

```
Tier 1 limits:
  Time:    < 30 seconds of total run time
  RAM:     < 200 MB (measured by ResourceMonitor)
  CPU:     no parallel threads on Tier 1 (one thread)
  Disk:    < 1 MB for all result files

Tier 2 limits:
  Time:    < 5 minutes
  RAM:     < 500 MB
  CPU:     2 threads are allowed
  Disk:    < 10 MB

General rules:
  MUST NOT: train a neural network (not even 1 step)
  MUST NOT: download external data
  MUST NOT: keep files open for longer than 1 second
  MAY:      use the already implemented subprojects 01–38 directly
  MAY:      cache the AST parse between experiments (one Roslyn run)
  MUST:     every run produces two files: .json + .md
```

---

## Plan check (Plan Review)

### Goal check: are all levels covered?

| Autocompletion level | Experiment | What we test | Benchmark metric |
|---|---|---|---|
| 33 Static analysis | E01 | AST vocab vs BPE vocab | N-gram accuracy |
| 34 Frequency | E02 | Frequency order vs alphabet | Top-1/Top-5 accuracy |
| 35 N-grams | E03 | Bigram + trigram | Perplexity |
| 36 BM25 | E04 | BM25 cross-file vs local | Recall@3 |
| 37 Filter | E05 | Roslyn mask vs no mask | Syntactic correctness |
| 38 PageRank | E06 | PageRank ranking vs frequency | MRR |

### Resource check: are we not breaking the limits?

Tier 1 — micro (~9 100 tokens):
- E01 AST: Roslyn parsing of 6 files × ~8 ms = ~50 ms. RAM: ~30 MB. ✅
- E02 Frequency: counting the vocabulary O(n). < 5 ms. RAM: < 5 MB. ✅
- E03 N-grams: building bigrams from 9K tokens. < 10 ms. RAM: < 10 MB. ✅
- E04 BM25: InvertedIndex from subproject 12 on 6 files. < 20 ms. RAM: < 20 MB. ✅
- E05 Filter: Roslyn for each position, cache the AST. < 50 ms. RAM: < 30 MB. ✅
- E06 PageRank: graph of 6 files × ~8 ms + PageRank 20 iterations. < 30 ms. ✅

Total E01–E06 on Tier 1: < 3 seconds, < 150 MB RAM, < 100 KB on disk. ✅

### Check of the DNA rules

| Rule | Check |
|---|---|
| Rule 3 (OperationResult everywhere) | ExperimentResult.Verdict.Passed + ErrorMessage ✓ |
| Rule 7 (idempotency) | run_timestamp in the file name → a repeated run creates a new file ✓ |
| Rule 8 (store before the event) | JSON is saved before the progress is displayed ✓ |

---

*Version 1.0 — MICRO-EXPERIMENT-FRAMEWORK · does not concern XIIGen*
