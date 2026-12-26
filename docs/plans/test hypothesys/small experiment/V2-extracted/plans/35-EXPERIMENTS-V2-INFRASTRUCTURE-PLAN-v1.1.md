# 35.ExperimentsV2 — Infrastructure Plan v1.1
## Instructions for Claude Code: write, check, run, show the results

**Project:** llm-mvp-core — subproject 35.ExperimentsV2\
**Basis:** plan v1.0 (approved by Luba)\
**This document does not concern XIIGen.**

---

## Context: what already exists, what is broken

### What exists and must not be touched

| File | What it does |
|---|---|
| `Core/NgramModel.cs` | N-gram utilities, `TrigramModelV2`, `NgramUtils` |
| `Core/ResultTypes.cs` | `OperationResult<T>`, `ExperimentV2Result`, `NgramResultEntry` |
| `Experiments/E01AstTokenizer.cs` | Algorithm E01 |
| `Experiments/E02FrequencyRanking.cs` | Algorithm E02 |
| `Experiments/E03NgramModel.cs` | Algorithm E03 |
| `Experiments/E04Bm25Context.cs` | Algorithm E04 |
| `Experiments/E05SyntaxFilter.cs` | Algorithm E05 |
| `Experiments/E06PageRank.cs` | Algorithm E06 |
| `ExperimentsV2Dispatcher.cs` | Dispatcher |

### What is broken (4 problems)

1. **No file loading** — the experiments take ready data, but nobody prepares it
2. **Different input formats** — E01/E05 need a string, E02 a list of strings, E03 a list of int, E04 pairs (document+query), E06 the edges of a graph
3. **No output to files** — `ExperimentV2Result` stays in memory, not a single file is written
4. **`Tier = 1` is hard-coded in six files** — lines E01:88, E02:87, E03:116, E04:93, E05:99, E06:111

### What to add

```
35.ExperimentsV2/
├── Infrastructure/
│   ├── DatasetLoader.cs     <- Phase 1: reads .cs files by tiers
│   ├── InputAdapters.cs     <- Phase 2: prepares the needed format for each experiment
│   └── ResultWriter.cs      <- Phase 3: writes JSON + MD + progress
└── ExperimentRunner.cs      <- Phase 4: connects everything together
```

Plus a patch of 6 lines `Tier = 1` -> `Tier = tier` and an update of the Dispatcher.

---

## Phase 1 — DatasetLoader.cs

### Write the file `35.ExperimentsV2/Infrastructure/DatasetLoader.cs`

```csharp
using System.Text;

namespace ExperimentsV2;

// DatasetLoader reads .cs files from the llm_mvp_core project by tiers.
// Tier 1: only 01.Tokenizer (~3 files, ~2 000 tokens).
// Tier 2: six small subprojects (~47 files, ~9 100 tokens).
// Tier 3: all 24 subprojects (~195 files, ~141 000 tokens).
public static class DatasetLoader
{
    private static readonly string[] Tier1 =
        ["01.Tokenizer"];

    private static readonly string[] Tier2 =
        ["01.Tokenizer", "02.DatasetPipeline",
         "05.Embeddings", "07.GraphEngine", "09.Inference", "10.LoRA"];

    // projectRoot — the absolute path to the folder where 01.Tokenizer, 03.TransformerModel, etc. are located.
    public static OperationResult<DatasetContents> Load(int tier, string projectRoot)
    {
        if (!Directory.Exists(projectRoot))
            return OperationResult<DatasetContents>.Fail(
                $"Folder not found: {projectRoot}");

        var folders = ResolveFolders(tier, projectRoot);
        if (folders.Count == 0)
            return OperationResult<DatasetContents>.Fail(
                $"No folders for tier {tier} in {projectRoot}");

        var files = new List<(string Path, string Text)>();
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (var f in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                if (f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)) continue;
                if (f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)) continue;
                files.Add((f, File.ReadAllText(f, Encoding.UTF8)));
            }
        }

        if (files.Count == 0)
            return OperationResult<DatasetContents>.Fail(
                $"No .cs files for tier {tier} in {projectRoot}");

        string combined = string.Join("\n\n", files.Select(f => f.Text));

        return OperationResult<DatasetContents>.Ok(new DatasetContents
        {
            Tier         = tier,
            ProjectRoot  = projectRoot,
            Files        = files.AsReadOnly(),
            CombinedText = combined
        });
    }

    private static List<string> ResolveFolders(int tier, string root) => tier switch
    {
        1 => Tier1.Select(f => Path.Combine(root, f)).ToList(),
        2 => Tier2.Select(f => Path.Combine(root, f)).ToList(),
        _ => Directory.GetDirectories(root)
                 .Where(d =>
                 {
                     string name = Path.GetFileName(d);
                     return name.Length >= 2 && char.IsDigit(name[0]) && char.IsDigit(name[1]);
                 })
                 .OrderBy(d => d)
                 .ToList()
    };
}

public sealed record DatasetContents
{
    public required int    Tier         { get; init; }
    public required string ProjectRoot  { get; init; }
    public required IReadOnlyList<(string Path, string Text)> Files { get; init; }
    public required string CombinedText { get; init; }
    public int FileCount => Files.Count;
}
```

### Gate B — Phase 1: how to check

**Command:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```

**Expected output:**
```
Build succeeded.
0 Error(s)
0 Warning(s)
```

If there are errors — correct them before moving to Phase 2.

**Quick check of the logic:**
```csharp
// Substitute the real path to the root of llm_mvp_core:
string root = @"/absolute/path/to/llm_mvp_core";

var t1 = DatasetLoader.Load(1, root);
Console.WriteLine($"Tier 1: {t1.IsSuccess}, files={t1.Value?.FileCount}");
// We expect: Tier 1: True, files=3 (or more)

var t2 = DatasetLoader.Load(2, root);
Console.WriteLine($"Tier 2: {t2.IsSuccess}, files={t2.Value?.FileCount}");
// We expect: Tier 2: True, files=47 (or more)

var bad = DatasetLoader.Load(1, "/not/a/path");
Console.WriteLine($"Bad path: {bad.IsSuccess}, error='{bad.ErrorMessage}'");
// We expect: Bad path: False, error='Folder not found: /not/a/path'
```

---

## Phase 2 — InputAdapters.cs

### Write the file `35.ExperimentsV2/Infrastructure/InputAdapters.cs`

```csharp
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Tokenizer;

namespace ExperimentsV2;

// InputAdapters converts DatasetContents into the format that each experiment expects.
// Each method is one line on the caller's side:
//   var input = InputAdapters.ForE01(dataset);
public static class InputAdapters
{
    // E01 and E05 take the whole code of the project as one string.
    public static string ForE01(DatasetContents d) => d.CombinedText;
    public static string ForE05(DatasetContents d) => d.CombinedText;

    // E02 takes a list of strings — one per file.
    public static IReadOnlyList<string> ForE02(DatasetContents d)
        => d.Files.Select(f => f.Text).ToList().AsReadOnly();

    // E03 takes the BPE tokens of the whole corpus.
    public static OperationResult<IReadOnlyList<int>> ForE03(DatasetContents d)
    {
        if (string.IsNullOrWhiteSpace(d.CombinedText))
            return OperationResult<IReadOnlyList<int>>.Fail("Empty text for E03");

        var tok = new BpeTokenizer();
        tok.Train(d.CombinedText, vocabSize: 512);
        var tokens = tok.Encode(d.CombinedText);

        return tokens.Count < 10
            ? OperationResult<IReadOnlyList<int>>.Fail("Too few tokens for E03")
            : OperationResult<IReadOnlyList<int>>.Ok(tokens.AsReadOnly());
    }

    // E04 takes documents + cross-file queries.
    // On Tier 1 (<20 files) it returns Fail with an explanation — this is the expected behaviour.
    public static OperationResult<(
        IReadOnlyList<(string Id, string Source)> Documents,
        IReadOnlyList<(string Query, string ExpectedId)> Queries)>
        ForE04(DatasetContents d)
    {
        if (d.FileCount < 20)
            return OperationResult<(IReadOnlyList<(string, string)>,
                                    IReadOnlyList<(string, string)>)>
                .Fail($"E04 requires Tier 2+ (>= 20 files). Now Tier {d.Tier} = {d.FileCount} files. " +
                      $"Run again with tier: 2.");

        var documents = d.Files
            .Select(f => (Path.GetFileNameWithoutExtension(f.Path), f.Text))
            .ToList();

        var queries = BuildCrossFileQueries(d.Files);

        if (queries.Count == 0)
            return OperationResult<(IReadOnlyList<(string, string)>,
                                    IReadOnlyList<(string, string)>)>
                .Fail("No cross-file calls found. E04 needs dependencies between files.");

        return OperationResult<(IReadOnlyList<(string, string)>,
                                IReadOnlyList<(string, string)>)>
            .Ok((documents.AsReadOnly(), queries.AsReadOnly()));
    }

    // E06 takes the edges of the call graph (caller, callee).
    public static OperationResult<IReadOnlyList<(string Caller, string Callee)>>
        ForE06(DatasetContents d)
    {
        var pairs = new List<(string, string)>();

        foreach (var (_, source) in d.Files)
        {
            var root = CSharpSyntaxTree.ParseText(source).GetRoot();
            foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                string caller = method.Identifier.Text;
                foreach (var inv in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    string callee = inv.Expression switch
                    {
                        MemberAccessExpressionSyntax ma => ma.Name.Identifier.Text,
                        IdentifierNameSyntax id         => id.Identifier.Text,
                        _                               => string.Empty
                    };
                    if (!string.IsNullOrEmpty(callee) && callee != caller)
                        pairs.Add((caller, callee));
                }
            }
        }

        return pairs.Count == 0
            ? OperationResult<IReadOnlyList<(string, string)>>.Fail("The call graph is empty")
            : OperationResult<IReadOnlyList<(string, string)>>.Ok(pairs.AsReadOnly());
    }

    private static List<(string Query, string ExpectedId)> BuildCrossFileQueries(
        IReadOnlyList<(string Path, string Text)> files)
    {
        var defs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, src) in files)
        {
            string fileId = Path.GetFileNameWithoutExtension(path);
            var root = CSharpSyntaxTree.ParseText(src).GetRoot();
            foreach (var m in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                if (m.Modifiers.Any(mod => mod.IsKind(SyntaxKind.PublicKeyword)))
                    defs.TryAdd(m.Identifier.Text, fileId);
        }

        var queries = new List<(string, string)>();
        foreach (var (path, src) in files)
        {
            string currentId = Path.GetFileNameWithoutExtension(path);
            var root = CSharpSyntaxTree.ParseText(src).GetRoot();
            foreach (var inv in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                string callee = inv.Expression switch
                {
                    MemberAccessExpressionSyntax ma => ma.Name.Identifier.Text,
                    IdentifierNameSyntax id         => id.Identifier.Text,
                    _                               => string.Empty
                };
                if (defs.TryGetValue(callee, out string? defFile) && defFile != currentId)
                {
                    var entry = (callee, defFile);
                    if (!queries.Contains(entry)) queries.Add(entry);
                }
            }
        }
        return queries;
    }
}
```

### Gate B — Phase 2: how to check

**Command:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
**Expected output:** `Build succeeded. 0 Error(s)`

**Check E04 Tier 1 -> Fail (mandatory!):**
```csharp
string root = @"/absolute/path/to/llm_mvp_core";
var ds1 = DatasetLoader.Load(1, root).Value!;

var e04fail = InputAdapters.ForE04(ds1);
Console.WriteLine($"E04 Tier1: IsSuccess={e04fail.IsSuccess}");
Console.WriteLine($"Message: {e04fail.ErrorMessage}");
// We expect:
// E04 Tier1: IsSuccess=False
// Message: E04 requires Tier 2+ (>=20 files). Now Tier 1 = 3 files. Run again with tier: 2.

var ds2 = DatasetLoader.Load(2, root).Value!;
var e04ok = InputAdapters.ForE04(ds2);
Console.WriteLine($"E04 Tier2: IsSuccess={e04ok.IsSuccess}, docs={e04ok.Value?.Documents.Count}");
// We expect: E04 Tier2: IsSuccess=True, docs=47 (or more)
```

---

## Phase 3 — ResultWriter.cs

### Write the file `35.ExperimentsV2/Infrastructure/ResultWriter.cs`

```csharp
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExperimentsV2;

// ResultWriter writes the result of each run into two files:
//   experiments/E01-AST-TOKENIZER/results/run-YYYY-MM-DD-001.json
//   experiments/E01-AST-TOKENIZER/results/run-YYYY-MM-DD-001.md
// And updates the summary in experiments/progress/progress.json + progress.md.
//
// RULE: JSON is written BEFORE MD, MD is written BEFORE progress (rule 8 — store before the event).
public static class ResultWriter
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        WriteIndented          = true,
        PropertyNamingPolicy   = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // outputRoot — the experiments/ folder (it will be created if it does not exist).
    // Returns the path to the written JSON file.
    public static OperationResult<string> Write(ExperimentV2Result r, string outputRoot)
    {
        try
        {
            string dir  = Path.Combine(outputRoot, FolderName(r.ExperimentId), "results");
            Directory.CreateDirectory(dir);

            string date    = DateTime.UtcNow.ToString("yyyy-MM-dd");
            int    seq     = NextSeq(dir, date);
            string baseName = $"run-{date}-{seq:D3}";
            string jsonPath = Path.Combine(dir, baseName + ".json");
            string mdPath   = Path.Combine(dir, baseName + ".md");

            // Rule 8: first JSON, then MD, then progress.
            File.WriteAllText(jsonPath, ToJson(r),              Encoding.UTF8);
            File.WriteAllText(mdPath,  ToMarkdown(r, baseName), Encoding.UTF8);
            WriteProgress(r, outputRoot);

            return OperationResult<string>.Ok(jsonPath);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.Fail($"ResultWriter: {ex.Message}");
        }
    }

    private static string ToJson(ExperimentV2Result r)
    {
        var obj = new
        {
            experiment_id       = r.ExperimentId,
            tier                = r.Tier,
            run_at              = DateTime.UtcNow.ToString("O"),
            primary_metric      = r.PrimaryMetricName,
            lower_is_better     = r.LowerIsBetter,
            baseline_value      = Math.Round(r.BaselinePrimary, 4),
            enhanced_value      = Math.Round(r.EnhancedPrimary, 4),
            improvement_pct     = Math.Round(r.ImprovementPct,  2),
            passed              = r.Passed,
            next_action         = r.NextAction,
            scaling_signal      = Math.Round(r.ScalingSignal,   4),
            scaling_signal_note = r.ScalingSignalNote,
            baseline_time_ms    = Math.Round(r.BaselineTimeMs,  1),
            enhanced_time_ms    = Math.Round(r.EnhancedTimeMs,  1),
            notes               = r.Notes
        };
        return JsonSerializer.Serialize(obj, Opts);
    }

    private static string ToMarkdown(ExperimentV2Result r, string runName)
    {
        string arrow = r.LowerIsBetter ? "down" : "up";
        string delta = r.ImprovementPct >= 5.0
            ? $"**+{r.ImprovementPct:F1}% OK**"
            : r.ImprovementPct >= 0 ? $"+{r.ImprovementPct:F1}% low"
                                    : $"{r.ImprovementPct:F1}% worse";

        return new StringBuilder()
            .AppendLine($"# {r.ExperimentId} - Tier {r.Tier} - {runName}")
            .AppendLine($"Run at: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC")
            .AppendLine()
            .AppendLine($"## Result: {(r.Passed ? "PASSED" : "NOT PASSED")}")
            .AppendLine()
            .AppendLine($"| Metric | Baseline | Enhanced | Delta | >= 5%? |")
            .AppendLine($"|--------|----------|----------|-------|--------|")
            .AppendLine($"| {r.PrimaryMetricName} ({arrow}) | {r.BaselinePrimary:F4} | {r.EnhancedPrimary:F4} | {delta} | {(r.Passed ? "YES" : "NO")} |")
            .AppendLine($"| Baseline time | {r.BaselineTimeMs:F0} ms | - | - | - |")
            .AppendLine($"| Enhanced time | - | {r.EnhancedTimeMs:F0} ms | - | - |")
            .AppendLine()
            .AppendLine($"## Scaling signal")
            .AppendLine($"Value: {r.ScalingSignal:F4} -- {r.ScalingSignalNote}")
            .AppendLine()
            .AppendLine($"## Notes")
            .AppendLine(string.IsNullOrWhiteSpace(r.Notes) ? "none" : r.Notes)
            .AppendLine()
            .AppendLine($"## Next step")
            .AppendLine(r.Passed
                ? $"Run Tier {r.Tier + 1}: runner.Run(\"{r.ExperimentId.Split('-')[0]}\", tier: {r.Tier + 1})"
                : "Improvement below 5%. Tune or skip to next experiment.")
            .ToString();
    }

    private static void WriteProgress(ExperimentV2Result r, string outputRoot)
    {
        string dir  = Path.Combine(outputRoot, "progress");
        Directory.CreateDirectory(dir);
        string jsonPath = Path.Combine(dir, "progress.json");

        Dictionary<string, object> progress;
        try
        {
            progress = File.Exists(jsonPath)
                ? JsonSerializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(jsonPath)) ?? new()
                : new();
        }
        catch { progress = new(); }

        progress[r.ExperimentId] = new
        {
            experiment_id   = r.ExperimentId,
            tier            = r.Tier,
            passed          = r.Passed,
            improvement_pct = Math.Round(r.ImprovementPct, 2),
            next_action     = r.NextAction,
            scaling_signal  = Math.Round(r.ScalingSignal, 4),
            last_run        = DateTime.UtcNow.ToString("O")
        };

        File.WriteAllText(jsonPath, JsonSerializer.Serialize(progress, Opts), Encoding.UTF8);

        var sb = new StringBuilder();
        sb.AppendLine("# Experiment progress");
        sb.AppendLine($"Updated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        sb.AppendLine();
        sb.AppendLine("| Experiment | Passed | Tier | Delta% | Signal | Next |");
        sb.AppendLine("|------------|--------|------|--------|--------|------|");

        foreach (var (id, _) in progress.OrderBy(kv => kv.Key))
        {
            var entry = progress[id];
            string entryJson = JsonSerializer.Serialize(entry);
            using var doc = JsonDocument.Parse(entryJson);
            var el = doc.RootElement;
            bool p   = el.TryGetProperty("passed", out var pv)          && pv.GetBoolean();
            int  t   = el.TryGetProperty("tier", out var tv)             ? tv.GetInt32()    : 0;
            double i = el.TryGetProperty("improvement_pct", out var iv)  ? iv.GetDouble()   : 0;
            double s = el.TryGetProperty("scaling_signal", out var sv)   ? sv.GetDouble()   : 0;
            string n = el.TryGetProperty("next_action", out var nv)      ? nv.GetString()!  : "";
            sb.AppendLine($"| {id} | {(p ? "YES" : "NO")} | {t} | {i:+0.0;-0.0}% | {s:F3} | {n} |");
        }

        File.WriteAllText(Path.Combine(dir, "progress.md"), sb.ToString(), Encoding.UTF8);
    }

    private static string FolderName(string id) => id.ToUpperInvariant() switch
    {
        "E01-AST-TOKENIZER"    => "E01-AST-TOKENIZER",
        "E02-FREQUENCY-RANKING"=> "E02-FREQUENCY-RANKING",
        "E03-NGRAM-MODEL"      => "E03-NGRAM-MODEL",
        "E04-BM25-CONTEXT"     => "E04-BM25-CONTEXT",
        "E05-SYNTAX-FILTER"    => "E05-SYNTAX-FILTER",
        "E06-PAGERANK-RANKING" => "E06-PAGERANK-RANKING",
        _                      => id
    };

    private static int NextSeq(string dir, string date)
    {
        int max = Directory.GetFiles(dir, $"run-{date}-*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f).Split('-').LastOrDefault())
            .Select(s => int.TryParse(s, out int v) ? v : 0)
            .DefaultIfEmpty(0).Max();
        return max + 1;
    }
}
```

### Gate B — Phase 3: how to check

**Command:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
**Expected output:** `Build succeeded. 0 Error(s)`

**Check that the files are created:**
```csharp
var fakeResult = new ExperimentV2Result
{
    ExperimentId      = "E01-AST-TOKENIZER",
    Tier              = 1,
    BaselinePrimary   = 185.23,
    EnhancedPrimary   = 42.17,
    PrimaryMetricName = "perplexity_3gram",
    LowerIsBetter     = true,
    ScalingSignal     = 0.038,
    ScalingSignalNote = "ast_saturation_ratio",
    BaselineTimeMs    = 45,
    EnhancedTimeMs    = 51,
    Notes             = "test"
};

string outputRoot = Path.Combine(Path.GetTempPath(), "expv2_gate_b");
var writeOp = ResultWriter.Write(fakeResult, outputRoot);

Console.WriteLine($"Write OK: {writeOp.IsSuccess}");       // True
Console.WriteLine($"JSON path: {writeOp.Value}");          // full path
Console.WriteLine($"JSON exists: {File.Exists(writeOp.Value)}"); // True

string mdPath = writeOp.Value!.Replace(".json", ".md");
Console.WriteLine($"MD exists: {File.Exists(mdPath)}");    // True

// Check the content of the JSON
var doc = JsonDocument.Parse(File.ReadAllText(writeOp.Value!));
Console.WriteLine($"improvement_pct: {doc.RootElement.GetProperty("improvement_pct").GetDouble()}");
// We expect: improvement_pct: 77.23
Console.WriteLine($"passed: {doc.RootElement.GetProperty("passed").GetBoolean()}");
// We expect: passed: True
Console.WriteLine($"next_action: {doc.RootElement.GetProperty("next_action").GetString()}");
// We expect: next_action: PROMOTE_TO_NEXT_TIER

// Check the progress files
string progressJson = Path.Combine(outputRoot, "progress", "progress.json");
string progressMd   = Path.Combine(outputRoot, "progress", "progress.md");
Console.WriteLine($"progress.json: {File.Exists(progressJson)}");  // True
Console.WriteLine($"progress.md: {File.Exists(progressMd)}");      // True

// Show the MD file
Console.WriteLine(File.ReadAllText(mdPath));

// Clean up
Directory.Delete(outputRoot, recursive: true);
```

**Expected content of the MD file:**
```
# E01-AST-TOKENIZER - Tier 1 - run-2026-05-01-001
Run at: 2026-05-01 10:00 UTC

## Result: PASSED

| Metric | Baseline | Enhanced | Delta | >= 5%? |
|--------|----------|----------|-------|--------|
| perplexity_3gram (down) | 185.2300 | 42.1700 | **+77.2% OK** | YES |
| Baseline time | 45 ms | - | - | - |
| Enhanced time | - | 51 ms | - | - |

## Scaling signal
Value: 0.0380 -- ast_saturation_ratio

## Next step
Run Tier 2: runner.Run("E01", tier: 2)
```

---

## Phase 4 — Patch Tier=1 + ExperimentRunner.cs

### First the patch: six lines in six files

Add the parameter `int tier = 1` last in each `Run(...)` method.
Change `Tier = 1` to `Tier = tier` in the record initializer.

**E01 — `Experiments/E01AstTokenizer.cs`**
- Line ~25: `public OperationResult<ExperimentV2Result> Run(string csharpSource, int bpeVocabSize = 512)` -> add `, int tier = 1`
- Line 88: `Tier = 1,` -> `Tier = tier,`

**E02 — `Experiments/E02FrequencyRanking.cs`**
- Line 23: `public OperationResult<ExperimentV2Result> Run(IReadOnlyList<string> sources)` -> add `, int tier = 1`
- Line 87: `Tier = 1,` -> `Tier = tier,`

**E03 — `Experiments/E03NgramModel.cs`**
- Find the method `Run(IReadOnlyList<int> tokens` -> add `, int tier = 1`
- Line 116: `Tier = 1,` -> `Tier = tier,`

**E04 — `Experiments/E04Bm25Context.cs`**
- Line ~27: `public OperationResult<ExperimentV2Result> Run(IReadOnlyList<(string Id, string Source)> documents, IReadOnlyList<(string Query, string ExpectedId)> queries)` -> add `, int tier = 1`
- Line 93: `Tier = 1,` -> `Tier = tier,`

**E05 — `Experiments/E05SyntaxFilter.cs`**
- Line 24: `public OperationResult<ExperimentV2Result> Run(string csharpSource)` -> add `, int tier = 1`
- Line 99: `Tier = 1,` -> `Tier = tier,`

**E06 — `Experiments/E06PageRank.cs`**
- Line ~26: `public OperationResult<ExperimentV2Result> Run(IReadOnlyList<(string Caller, string Callee)> callPairs)` -> add `, int tier = 1`
- Line 111: `Tier = 1,` -> `Tier = tier,`

### Update the Dispatcher — `ExperimentsV2Dispatcher.cs`

Add `int tier = 1` to all six methods and pass it on to the calls:
```csharp
public OperationResult<ExperimentV2Result> RunE01(
    string csharpSource, int bpeVocabSize = 512, int tier = 1)
    => _e01.Run(csharpSource, bpeVocabSize, tier);

public OperationResult<ExperimentV2Result> RunE02(
    IReadOnlyList<string> sources, int tier = 1)
    => _e02.Run(sources, tier);

public OperationResult<(ExperimentV2Result summary, List<NgramResultEntry> perNResults)>
    RunE03(IReadOnlyList<int> tokens, int maxN = 3, int tier = 1)
    => new E03NgramModel(maxN).Run(tokens, tier);

public OperationResult<ExperimentV2Result> RunE04(
    IReadOnlyList<(string Id, string Source)> documents,
    IReadOnlyList<(string Query, string ExpectedId)> queries,
    int tier = 1)
    => _e04.Run(documents, queries, tier);

public OperationResult<ExperimentV2Result> RunE05(
    string csharpSource, int tier = 1)
    => _e05.Run(csharpSource, tier);

public OperationResult<ExperimentV2Result> RunE06(
    IReadOnlyList<(string Caller, string Callee)> callPairs, int tier = 1)
    => _e06.Run(callPairs, tier);
```

**Check the compilation after the patch:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
**Expected output:** `Build succeeded. 0 Error(s)`

---

### Write the file `35.ExperimentsV2/ExperimentRunner.cs`

```csharp
namespace ExperimentsV2;

// ExperimentRunner -- the only entry point for running experiments.
// It connects DatasetLoader -> InputAdapters -> Dispatcher -> ResultWriter.
//
// HOW TO RUN ONE EXPERIMENT ON ONE TIER:
//   var runner = new ExperimentRunner(
//       projectRoot: @"/path/to/llm_mvp_core",
//       outputRoot:  @"/path/to/llm_mvp_core/experiments");
//   runner.Run("E01", tier: 1);
//
// HOW TO INCREASE THE LOAD (run the ladder Tier 1 -> 2 -> 3):
//   runner.RunTierLadder("E01");
//
// HOW TO RUN ALL SIX EXPERIMENTS:
//   runner.RunAll(tier: 1);
public sealed class ExperimentRunner
{
    private readonly string _projectRoot;
    private readonly string _outputRoot;
    private readonly ExperimentsV2Dispatcher _d = new();

    public ExperimentRunner(string projectRoot, string outputRoot)
    {
        _projectRoot = projectRoot;
        _outputRoot  = outputRoot;
    }

    // Run one experiment on one tier.
    // Prints one line to the console. Writes .json + .md to outputRoot.
    public OperationResult<ExperimentV2Result> Run(string id, int tier)
    {
        // Step 1: load the dataset
        Console.Write($"[{id}] Tier {tier} loading... ");
        var loadOp = DatasetLoader.Load(tier, _projectRoot);
        if (!loadOp.IsSuccess)
        {
            Console.WriteLine($"ERROR: {loadOp.ErrorMessage}");
            return OperationResult<ExperimentV2Result>.Fail(loadOp.ErrorMessage);
        }
        var ds = loadOp.Value!;
        Console.WriteLine($"{ds.FileCount} files, {ds.CombinedText.Length:N0} chars.");

        // Step 2: run the experiment
        Console.Write($"[{id}] Running... ");
        var expOp = Dispatch(id, ds, tier);
        if (!expOp.IsSuccess)
        {
            Console.WriteLine($"ERROR: {expOp.ErrorMessage}");
            return expOp;
        }
        var r = expOp.Value!;

        // Step 3: write the results
        var writeOp = ResultWriter.Write(r, _outputRoot);
        string fileLine = writeOp.IsSuccess
            ? $"-> {writeOp.Value}"
            : $"WRITE FAILED: {writeOp.ErrorMessage}";

        // Step 4: print the one-line result
        string arrow  = r.LowerIsBetter ? "down" : "up";
        string status = r.Passed ? "PASSED" : "NOT PASSED";
        Console.WriteLine(
            $"OK {r.PrimaryMetricName} ({arrow}) baseline={r.BaselinePrimary:F2} " +
            $"enhanced={r.EnhancedPrimary:F2} delta={r.ImprovementPct:+0.0;-0.0}% | {status} | {r.NextAction}");
        Console.WriteLine($"  {fileLine}");

        return OperationResult<ExperimentV2Result>.Ok(r);
    }

    // How to increase the load: run the ladder Tier 1 -> 2 -> 3.
    // It moves to the next tier if the experiment passed (improvement >= 5%).
    // It stops at the first failure or on reaching Tier 3.
    public void RunTierLadder(string id)
    {
        for (int tier = 1; tier <= 3; tier++)
        {
            Console.WriteLine();
            Console.WriteLine($"=== {id} -- Tier {tier} ===================================");
            var op = Run(id, tier);

            if (!op.IsSuccess)
            {
                Console.WriteLine($"The ladder stopped: {op.ErrorMessage}");
                return;
            }
            if (!op.Value!.Passed)
            {
                Console.WriteLine($"Лестница остановлена на Tier {tier}: улучшение < 5%.");  // "The ladder stopped at Tier {tier}: improvement < 5%."
                return;
            }
            if (tier == 3)
                Console.WriteLine($"ALL PASSED: {id} passed all three tiers!");
        }
    }

    // Run all six experiments on one tier.
    // Prints a summary table after all runs.
    public void RunAll(int tier)
    {
        string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06"];
        var results  = new List<(string Id, OperationResult<ExperimentV2Result> R)>();

        foreach (var id in ids)
        {
            Console.WriteLine();
            results.Add((id, Run(id, tier)));
        }

        // How to show the results: a summary table in the console
        Console.WriteLine();
        Console.WriteLine(new string('=', 72));
        Console.WriteLine($"SUMMARY -- all experiments at Tier {tier}");
        Console.WriteLine(new string('-', 72));
        Console.WriteLine($"{"ID",-8} {"Metric",-24} {"Baseline",10} {"Enhanced",10} {"Delta%",7}  Status");
        Console.WriteLine(new string('-', 72));

        foreach (var (id, op) in results)
        {
            if (!op.IsSuccess)
            {
                Console.WriteLine($"{id,-8} ERROR: {op.ErrorMessage}");
                continue;
            }
            var v = op.Value!;
            Console.WriteLine($"{id,-8} {v.PrimaryMetricName,-24} {v.BaselinePrimary,10:F3} " +
                              $"{v.EnhancedPrimary,10:F3} {v.ImprovementPct,7:+0.0;-0.0}  " +
                              $"{(v.Passed ? "PASSED" : "FAILED")}");
        }

        Console.WriteLine(new string('-', 72));
        int passed = results.Count(r => r.R.IsSuccess && r.R.Value!.Passed);
        Console.WriteLine($"Passed: {passed}/{ids.Length} at Tier {tier}");
        Console.WriteLine($"Results written to: {_outputRoot}");
        Console.WriteLine($"Summary: {Path.Combine(_outputRoot, "progress", "progress.md")}");
        Console.WriteLine(new string('=', 72));
    }

    private OperationResult<ExperimentV2Result> Dispatch(
        string id, DatasetContents ds, int tier)
    {
        return id.ToUpperInvariant() switch
        {
            "E01" => _d.RunE01(InputAdapters.ForE01(ds), tier: tier),
            "E02" => _d.RunE02(InputAdapters.ForE02(ds), tier: tier),
            "E03" => DispatchE03(ds, tier),
            "E04" => DispatchE04(ds, tier),
            "E05" => _d.RunE05(InputAdapters.ForE05(ds), tier: tier),
            "E06" => DispatchE06(ds, tier),
            _     => OperationResult<ExperimentV2Result>.Fail($"Unknown experiment: {id}")
        };
    }

    private OperationResult<ExperimentV2Result> DispatchE03(DatasetContents ds, int tier)
    {
        var adapt = InputAdapters.ForE03(ds);
        if (!adapt.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail(adapt.ErrorMessage);
        var r = _d.RunE03(adapt.Value!, tier: tier);
        return r.IsSuccess
            ? OperationResult<ExperimentV2Result>.Ok(r.Value!.summary)
            : OperationResult<ExperimentV2Result>.Fail(r.ErrorMessage);
    }

    private OperationResult<ExperimentV2Result> DispatchE04(DatasetContents ds, int tier)
    {
        var adapt = InputAdapters.ForE04(ds);
        if (!adapt.IsSuccess)
        {
            // E04 on Tier 1 -- an expected Fail, not a code error.
            Console.WriteLine($"  NOTE: {adapt.ErrorMessage}");
            return OperationResult<ExperimentV2Result>.Fail(adapt.ErrorMessage);
        }
        return _d.RunE04(adapt.Value!.Documents, adapt.Value!.Queries, tier: tier);
    }

    private OperationResult<ExperimentV2Result> DispatchE06(DatasetContents ds, int tier)
    {
        var adapt = InputAdapters.ForE06(ds);
        return adapt.IsSuccess
            ? _d.RunE06(adapt.Value!, tier: tier)
            : OperationResult<ExperimentV2Result>.Fail(adapt.ErrorMessage);
    }
}
```

---

## Gate B — Final check of everything

### Step 1: build

```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
**Expected output:**
```
Build succeeded.
0 Error(s)
0 Warning(s)
```

### Step 2: run E01 on Tier 1

```csharp
string projectRoot = @"/absolute/path/to/llm_mvp_core";
string outputRoot  = Path.Combine(projectRoot, "experiments");
var runner = new ExperimentRunner(projectRoot, outputRoot);

runner.Run("E01", tier: 1);
```

**Expected console output:**
```
[E01] Tier 1 loading... 3 files, 5 248 chars.
[E01] Running... OK perplexity_3gram (down) baseline=185.23 enhanced=42.17 delta=+77.2% | PASSED | PROMOTE_TO_NEXT_TIER
  -> /path/to/experiments/E01-AST-TOKENIZER/results/run-2026-05-01-001.json
```

**Check that the file exists:**
```csharp
string resultsDir = Path.Combine(outputRoot, "E01-AST-TOKENIZER", "results");
string[] jsonFiles = Directory.GetFiles(resultsDir, "*.json");
Console.WriteLine($"JSON files: {jsonFiles.Length}");  // We expect: 1

var doc = JsonDocument.Parse(File.ReadAllText(jsonFiles[0]));
Console.WriteLine($"passed={doc.RootElement.GetProperty("passed").GetBoolean()}");          // True
Console.WriteLine($"tier={doc.RootElement.GetProperty("tier").GetInt32()}");                 // 1
Console.WriteLine($"next_action={doc.RootElement.GetProperty("next_action").GetString()}"); // PROMOTE_TO_NEXT_TIER
```

### Step 3: how to increase the load (the ladder of tiers)

```csharp
runner.RunTierLadder("E01");
```

**Expected output:**
```
=== E01 -- Tier 1 ===================================
[E01] Tier 1 loading... 3 files, 5 248 chars.
[E01] Running... OK perplexity_3gram (down) ... delta=+77.2% | PASSED | PROMOTE_TO_NEXT_TIER
  -> .../E01-AST-TOKENIZER/results/run-2026-05-01-001.json

=== E01 -- Tier 2 ===================================
[E01] Tier 2 loading... 47 files, 38 412 chars.
[E01] Running... OK perplexity_3gram (down) ... delta=+69.4% | PASSED | PROMOTE_TO_NEXT_TIER
  -> .../E01-AST-TOKENIZER/results/run-2026-05-01-002.json

=== E01 -- Tier 3 ===================================
[E01] Tier 3 loading... 195 files, 141 000 chars.
[E01] Running... OK perplexity_3gram (down) ... delta=+63.1% | PASSED | PROMOTE_TO_NEXT_TIER
  -> .../E01-AST-TOKENIZER/results/run-2026-05-01-003.json
ALL PASSED: E01 passed all three tiers!
```

**Check that 3 files are created:**
```csharp
string[] files = Directory.GetFiles(
    Path.Combine(outputRoot, "E01-AST-TOKENIZER", "results"), "*.json");
Console.WriteLine($"Files after ladder: {files.Length}");  // We expect: 3
```

### Step 4: how to show the results of all experiments

```csharp
runner.RunAll(tier: 1);
```

**Expected table output:**
```
========================================================================
SUMMARY -- all experiments at Tier 1
------------------------------------------------------------------------
ID       Metric                   Baseline   Enhanced   Delta%  Status
------------------------------------------------------------------------
E01      perplexity_3gram          185.234     42.170    +77.2  PASSED
E02      top1_accuracy_pct           0.042      0.187   +345.2  PASSED
E03      perplexity_3gram          185.234     47.320    +74.4  PASSED
E04      NOTE: E04 requires Tier 2+ ...
E04      ERROR: E04 requires Tier 2+...
E05      syntax_correct_pct          0.710      0.990    +39.4  PASSED
E06      mrr_score                   0.110      0.130    +18.2  PASSED
------------------------------------------------------------------------
Passed: 5/6 at Tier 1
Results written to: /path/to/experiments
Summary: /path/to/experiments/progress/progress.md
========================================================================
```

**E04 on Tier 1 = the expected behaviour.** Run E04 with tier: 2:
```csharp
runner.Run("E04", tier: 2);
```

**Show the summary MD file (the main report for a human):**
```csharp
string progressMd = Path.Combine(outputRoot, "progress", "progress.md");
Console.WriteLine(File.ReadAllText(progressMd));
```

---

## How to show the results: the final file structure

After all runs:
```
experiments/
├── E01-AST-TOKENIZER/results/
│   ├── run-2026-05-01-001.json   <- Tier 1: passed=true, improvement_pct=77.23
│   ├── run-2026-05-01-002.json   <- Tier 2
│   └── run-2026-05-01-003.json   <- Tier 3
├── E02-FREQUENCY-RANKING/results/
│   └── run-2026-05-01-001.json
... (E03, E05, E06 likewise)
└── progress/
    ├── progress.json   <- summary for automation
    └── progress.md    <- THE MAIN REPORT for a human
```

**To show the final report:**
```csharp
Console.WriteLine(File.ReadAllText(Path.Combine(outputRoot, "progress", "progress.md")));
```

---

## Execution order for Claude Code

```
Step 1: Write Infrastructure/DatasetLoader.cs
        -> dotnet build
        -> we expect: Build succeeded. 0 Error(s)
        -> check: Load(1) returns 3+ files, Load(2) returns 47+ files

Step 2: Write Infrastructure/InputAdapters.cs
        -> dotnet build
        -> we expect: Build succeeded. 0 Error(s)
        -> check: ForE04(tier1Dataset) returns IsSuccess=False
           with a message containing "Tier 2+"

Step 3: Write Infrastructure/ResultWriter.cs
        -> dotnet build
        -> we expect: Build succeeded. 0 Error(s)
        -> check: Write(fakeResult) creates .json and .md files
           JSON parses, passed=true, next_action=PROMOTE_TO_NEXT_TIER

Step 4: Patch Tier=1 in six files (E01:88, E02:87, E03:116, E04:93, E05:99, E06:111)
        + update the Dispatcher (add int tier=1 to all RunE0X methods)
        -> dotnet build
        -> we expect: Build succeeded. 0 Error(s)

Step 5: Write ExperimentRunner.cs
        -> dotnet build
        -> we expect: Build succeeded. 0 Error(s)
        -> runner.Run("E01", tier: 1)
           CHECK: the console has the line "PASSED | PROMOTE_TO_NEXT_TIER"
           CHECK: the file experiments/E01-AST-TOKENIZER/results/run-*.json exists
           CHECK: the JSON contains passed=true, tier=1
        -> runner.RunTierLadder("E01")
           CHECK: 3 files have appeared in the folder E01-AST-TOKENIZER/results/
        -> runner.RunAll(tier: 1)
           CHECK: the table in the console contains the rows E01-E06
           CHECK: the file experiments/progress/progress.md exists
           SHOW the content of progress.md
```

---

## Check of the DNA rules

| Rule | Implementation |
|---|---|
| Rule 1 (data as records) | `DatasetContents` — sealed record with primitives |
| Rule 3 (OperationResult everywhere) | `Load()`, `ForE03/E04/E06()`, `Write()`, `Run()` |
| Rule 7 (idempotency) | File name = date+ordinal number, a repeat = a new file |
| Rule 8 (store before the event) | `Write()` writes JSON before MD, MD before progress |

---

*35.ExperimentsV2 Infrastructure Plan v1.1 — does not concern XIIGen*
