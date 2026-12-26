# E10 — Regex as a pre-filter before Roslyn
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`\
**Dataset:** the existing `llm_mvp_core` (nothing has to be downloaded)\
**This document does not concern XIIGen.**

---

## What we do and why

Roslyn parses each .cs file completely — including comments,
string literals, XML documentation. This is extra work.

We add one filter: we clean the text with a regex BEFORE passing it to Roslyn.
We measure: whether data preparation got faster without a loss of quality.

---

## Step 1 — Create RegexPreprocessor.cs

**Path:** `35.ExperimentsV2/Infrastructure/RegexPreprocessor.cs`

```csharp
using System.Text.RegularExpressions;

namespace ExperimentsV2;

// RegexPreprocessor removes noise from C# files before passing them to Roslyn.
// Goal: reduce the volume of text that Roslyn has to parse.
// Guarantee: the normalized code is syntactically correct (only cleaner).
public static class RegexPreprocessor
{
    // The order of application is important: first XML docs, then block comments, then strings.
    private static readonly Regex XmlDocs = new(
        @"///[^\n]*", RegexOptions.Compiled);

    private static readonly Regex BlockComments = new(
        @"/\*.*?\*/", RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex LineComments = new(
        @"//[^\n]*", RegexOptions.Compiled);

    private static readonly Regex StringLiterals = new(
        @"@""(?:[^""]|"""")*""|""(?:[^""\\]|\\.)*""",
        RegexOptions.Compiled);

    private static readonly Regex ExtraBlankLines = new(
        @"\n(\s*\n){2,}", RegexOptions.Compiled);

    // Normalize C# source code.
    // Returns the text without comments, with empty string literals,
    // without extra empty lines.
    public static string Normalize(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) return source;
        string s = XmlDocs.Replace(source, "");
        s = BlockComments.Replace(s, " ");
        s = LineComments.Replace(s, "");
        s = StringLiterals.Replace(s, "\"\"");
        s = ExtraBlankLines.Replace(s, "\n\n");
        return s;
    }
}
```

**Check the build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 2 — Create E10RegexPrep.cs

**Path:** `35.ExperimentsV2/Experiments/E10RegexPrep.cs`

```csharp
using Microsoft.CodeAnalysis.CSharp;

namespace ExperimentsV2;

// E10: measures the speed-up of Roslyn parsing after regex normalization.
// Baseline: Roslyn.ParseText(rawSource)
// Enhanced: Roslyn.ParseText(RegexPreprocessor.Normalize(rawSource))
// Metric: the parse time of the whole dataset in milliseconds.
public sealed class E10RegexPrep
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count == 0)
            return OperationResult<ExperimentV2Result>.Fail("No files for E10");

        // Step 1: check that the normalization does not break the syntax
        int syntaxErrors = 0;
        foreach (var (path, text) in files)
        {
            string normalized = RegexPreprocessor.Normalize(text);
            var tree = CSharpSyntaxTree.ParseText(normalized);
            bool hasErrors = tree.GetDiagnostics()
                .Any(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
            if (hasErrors) syntaxErrors++;
        }

        if (syntaxErrors > 0)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Normalization broke the syntax in {syntaxErrors} files — check RegexPreprocessor");

        // Step 2: measure the baseline — Roslyn on the raw files
        var t0 = Stopwatch.GetTimestamp();
        int baselineNodes = 0;
        foreach (var (_, text) in files)
        {
            var tree = CSharpSyntaxTree.ParseText(text);
            baselineNodes += tree.GetRoot().DescendantNodes().Count();
        }
        double baselineMs = ElapsedMs(t0);

        // Step 3: measure enhanced — regex + Roslyn
        var t1 = Stopwatch.GetTimestamp();
        int enhancedNodes = 0;
        int totalCharsRaw = 0;
        int totalCharsNorm = 0;
        foreach (var (_, text) in files)
        {
            totalCharsRaw += text.Length;
            string normalized = RegexPreprocessor.Normalize(text);
            totalCharsNorm += normalized.Length;
            var tree = CSharpSyntaxTree.ParseText(normalized);
            enhancedNodes += tree.GetRoot().DescendantNodes().Count();
        }
        double enhancedMs = ElapsedMs(t1);

        // Scaling signal: how much the text shrank after normalization
        double charReductionPct = totalCharsRaw > 0
            ? (1.0 - (double)totalCharsNorm / totalCharsRaw) * 100.0
            : 0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E10-REGEX-PREP",
            Tier              = tier,
            BaselinePrimary   = baselineMs,
            EnhancedPrimary   = enhancedMs,
            PrimaryMetricName = "parse_time_ms",
            LowerIsBetter     = true,
            ScalingSignal     = charReductionPct,
            ScalingSignalNote = "char_reduction_pct (what % of the characters the regex removed)",
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes             = $"files={files.Count}, " +
                                $"charsRaw={totalCharsRaw:N0}, " +
                                $"charsNorm={totalCharsNorm:N0}, " +
                                $"reduction={charReductionPct:F1}%, " +
                                $"nodesBaseline={baselineNodes}, " +
                                $"nodesEnhanced={enhancedNodes}, " +
                                $"syntaxErrors={syntaxErrors}"
        });
    }

    private static long Stopwatch() => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t0)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t0)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

**Check the build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 3 — Add E10 to the Runner and the Dispatcher

### Add a method to `ExperimentsV2Dispatcher.cs`:

```csharp
public OperationResult<ExperimentV2Result> RunE10(
    IReadOnlyList<(string Path, string Text)> files,
    int tier = 1)
    => new E10RegexPrep().Run(files, tier);
```

### In `ExperimentRunner.cs` — two places:

**1. Add `"E10"` to the `ids` array:**
```csharp
// BEFORE:
string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06", "E07"];

// AFTER:
string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06", "E07", "E10"];
```

**2. Add to the switch in `Dispatch()`:**
```csharp
"E10" => DispatchE10(ds, tier),
```

**3. Add a private method after `DispatchE07`:**
```csharp
private OperationResult<ExperimentV2Result> DispatchE10(DatasetContents ds, int tier)
    => _d.RunE10(ds.Files, tier);
```

**Check the build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

---

## Step 4 — Add E10 to ResultWriter

In `Infrastructure/ResultWriter.cs`, in the method `FolderName()`, add the line:
```csharp
"E10-REGEX-PREP" => "E10-REGEX-PREP",
```

---

## Step 5 — Run and check the results

**Launch command:**
```csharp
var runner = new ExperimentRunner(
    projectRoot: @"C:\Projects\llm_mvp_core",   // substitute the real path
    outputRoot:  @"C:\Projects\llm_mvp_core\experiments-v2");

runner.Run("E10", tier: 1);
```

**Expected console output:**
```
[E10] Tier 1 loading... 3 files, 6 468 chars.
[E10] Running...
OK parse_time_ms (down) baseline=45.23 enhanced=28.91 delta=-36.1% | PASSED | PROMOTE_TO_NEXT_TIER
  -> .../experiments-v2/E10-REGEX-PREP/results/run-YYYY-MM-DD-001.json
```

**Expected numbers:**
- `char_reduction_pct` (scaling signal): 15–35% (the regex removes comments and strings)
- `parse_time_ms` delta: from -10% to -40% (depends on how saturated the files are with comments)
- `syntaxErrors`: **strictly 0** — if it is not 0, stop and correct RegexPreprocessor

**Check the JSON file:**
```csharp
// After the run read the JSON and make sure:
var json = JsonDocument.Parse(File.ReadAllText(".../E10-REGEX-PREP/results/run-...-001.json"));
Console.WriteLine(json.RootElement.GetProperty("notes").GetString());
// We expect: "files=3, charsRaw=6468, charsNorm=XXXX, reduction=XX%, syntaxErrors=0"
```

---

## Step 6 — If E10 passed: integrate it into DatasetLoader

If `improvement_pct >= 10` (speed-up ≥ 10%) — add the normalization
to `Infrastructure/DatasetLoader.cs`.

Find the line where the text of the file is read:
```csharp
// BEFORE:
files.Add((f, File.ReadAllText(f, Encoding.UTF8)));

// AFTER:
var raw = File.ReadAllText(f, Encoding.UTF8);
files.Add((f, RegexPreprocessor.Normalize(raw)));
```

After this, run all experiments again:
```csharp
runner.RunAll();
```

Compare the time in progress.md — the total preparation time must decrease.

---

## What to look at in progress.md after the run

```
| Experiment | Passed | Tier | Delta% | Signal | Next |
| E10-REGEX-PREP | YES | 1 | -XX.X% | XX.X | PROMOTE_TO_NEXT_TIER |
```

A minus sign on delta is good (the time decreased, lower_is_better=true).

---

## Tests

After the build add a test:
```csharp
// In the test project:
[Fact]
public void Normalize_RemovesComments_PreservesSyntax()
{
    string source = """
        // single-line comment
        /// XML docs
        /* block */
        public class Foo
        {
            string s = "hello world";
            void Bar() { }
        }
        """;

    string normalized = RegexPreprocessor.Normalize(source);

    // Comments are removed
    Assert.DoesNotContain("single-line", normalized);
    Assert.DoesNotContain("XML docs", normalized);
    Assert.DoesNotContain("block", normalized);

    // The string is replaced by ""
    Assert.DoesNotContain("hello world", normalized);

    // The code is syntactically correct
    var tree = CSharpSyntaxTree.ParseText(normalized);
    Assert.False(tree.GetDiagnostics()
        .Any(d => d.Severity == DiagnosticSeverity.Error));
}
```

```
dotnet test
```
We expect: all tests are green.

---

*E10 plan v1.0 · does not concern XIIGen*
