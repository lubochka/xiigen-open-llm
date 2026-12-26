# Experiments — Plan: two technical bugs + Scale 2
## ResultWriter corrections + a Scale 2 run for E01 E02 E03 E06

**Project:** llm-mvp-core — subproject 34.Experiments\
**This document does not concern XIIGen.**

---

## State: what works, what does not work

**Works:**
- JSON files: correct, complete data
- E01 Scale 0 and 1: +33% / +41.5% ✅
- E02 Scale 0 and 1: +11% / +13.4% ✅
- E03 Scale 0 and 1: +14% / +15.4% ✅
- E06 Scale 0 and 1: +30% / +60.5% ✅

**Does not work:**
- All MD files are empty (0 bytes)
- progress.json contains only the last experiment that was run

---

## Bug 1 — Empty MD files

**File:** `Infrastructure/ResultWriter.cs`, method `BuildMarkdown()`

**Cause:** the method uses a C# raw string literal (`$"""..."""`).\
This syntax appeared in C# 11. In some build configurations on .NET 9\
a raw string literal with interpolation inside a conditional expression\
`{(r.Passed ? "..." : "...")}` may return an empty string instead of the contents.

**Diagnosis:** `File.WriteAllText(path, BuildMarkdown(...))` writes the file,\
JSON is written correctly by the same method, which means the problem is exactly in `BuildMarkdown`.\
The files are created (they are not absent), but they are 0 bytes, which means the method returned an empty string.

**Correction:** rewrite `BuildMarkdown` with `StringBuilder` instead of a raw string literal.\
This is guaranteed to work on all C# versions and does not depend on the project configuration.

```csharp
// Before (raw string literal: may give an empty string in some builds):
private static string BuildMarkdown(ExperimentResult r, DatasetContents d)
{
    return $"""
# {r.ExperimentId} — Scale {r.Scale}: {d.TierName}
...
""";
}

// Needed (StringBuilder: always reliable):
private static string BuildMarkdown(ExperimentResult r, DatasetContents d)
{
    var sb = new System.Text.StringBuilder();
    
    string verdict = r.Passed
        ? "✅ PASSED — PROMOTE_TO_NEXT_SCALE"
        : "❌ FAILED — ABANDON or TUNE";
    
    double baseAcc  = Math.Round(r.Baseline.AccuracyFraction * 100, 1);
    double enhAcc   = Math.Round(r.Enhanced.AccuracyFraction * 100, 1);
    double accDelta = Math.Round(r.AccuracyDeltaPct, 1);
    double timeSave = TimeSaved(r);
    double memSave  = MemorySaved(r);

    string accMark  = accDelta >= 5 ? "✅" : accDelta >= 0 ? "⚠️" : "❌";
    string timeMark = timeSave >= 5 ? "✅" : timeSave >= 0 ? "⚠️" : "❌";
    string memMark  = memSave  >= 5 ? "✅" : memSave  >= 0 ? "⚠️" : "❌";

    sb.AppendLine($"# {r.ExperimentId} — Scale {r.Scale}: {d.TierName}");
    sb.AppendLine($"**Run:** {DateTime.UtcNow:dd MMM yyyy HH:mm} UTC");
    sb.AppendLine();
    sb.AppendLine($"## Result: {verdict}");
    sb.AppendLine();
    sb.AppendLine("| Metric | Baseline | Enhanced | Δ |");
    sb.AppendLine("|---|---|---|---|");
    sb.AppendLine($"| Accuracy | {baseAcc}% | {enhAcc}% | {FormatDelta(accDelta)} {accMark} |");
    sb.AppendLine($"| Time (ms) | {Math.Round(r.Baseline.TimeMs, 0)} ms | {Math.Round(r.Enhanced.TimeMs, 0)} ms | {FormatSave(timeSave)} {timeMark} |");
    sb.AppendLine($"| Memory (MB) | {Math.Round(r.Baseline.MemoryMb, 1)} MB | {Math.Round(r.Enhanced.MemoryMb, 1)} MB | {FormatSave(memSave)} {memMark} |");
    sb.AppendLine();
    sb.AppendLine("## Dataset");
    sb.AppendLine($"- Tier: {d.TierName}");
    sb.AppendLine($"- Files: {d.Files.Count}");
    sb.AppendLine($"- Characters: {d.TotalChars:N0}");
    sb.AppendLine($"- Approx tokens: {d.ApproxTokens:N0}");
    sb.AppendLine();
    sb.AppendLine("## Notes");
    sb.AppendLine(r.Notes);
    sb.AppendLine();
    sb.AppendLine("## Next step");
    if (r.Passed)
        sb.AppendLine($"Promote {r.ExperimentId} to Scale {r.Scale + 1}");
    else
        sb.AppendLine($"Improvement {accDelta:+0.0;-0.0}% is below +5% threshold. Abandon or tune.");

    return sb.ToString();
}
```

**Gate B:** after the correction `RESULT-E01-scale0.md` contains the heading `# E01 — Scale 0`.

---

## Bug 2 — progress.json contains only one experiment

**File:** `Infrastructure/ResultWriter.cs`, method `UpdateProgress()`\
and `Infrastructure/ExperimentRunner.cs`, field `_allResults`

**Cause:** `_allResults` is an instance field of `ExperimentRunner`.\
If `Program.cs` creates a new `ExperimentRunner` for each experiment\
(or there are several sequential launches of the program),\
each instance starts with an empty `_allResults`.\
`UpdateProgress(_allResults)` overwrites `progress.json` every time\
with a list of one element.

**Correction:** `UpdateProgress` must read the existing `progress.json`,\
merge it with the new results, then write.\
This works regardless of the number of ExperimentRunner instances.

```csharp
// In ResultWriter.cs: a new method MergeAndUpdateProgress:
public void UpdateProgress(IReadOnlyList<ExperimentResult> newResults)
{
    string progressPath = Path.Combine(_outputDir, "progress.json");

    // Step 1: read the existing progress.json if there is one
    var existing = new List<(string Id, int Scale, double Delta, bool Passed, string NextAction)>();
    if (File.Exists(progressPath))
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(progressPath));
            if (doc.RootElement.TryGetProperty("experiments", out var exps))
            {
                foreach (var e in exps.EnumerateArray())
                {
                    existing.Add((
                        Id:         e.GetProperty("id").GetString()!,
                        Scale:      e.GetProperty("scale").GetInt32(),
                        Delta:      e.GetProperty("accuracy_delta_pct").GetDouble(),
                        Passed:     e.GetProperty("passed").GetBoolean(),
                        NextAction: e.GetProperty("next_action").GetString()!
                    ));
                }
            }
        }
        catch { /* if the file is damaged, start from a clean slate */ }
    }

    // Step 2: remove from the existing entries those that are being updated now
    var newKeys = newResults.Select(r => (r.ExperimentId, r.Scale)).ToHashSet();
    existing.RemoveAll(e => newKeys.Contains((e.Id, e.Scale)));

    // Step 3: merge and write
    var allEntries = existing
        .Select(e => new { id = e.Id, scale = e.Scale, accuracy_delta_pct = e.Delta,
                           passed = e.Passed, next_action = e.NextAction })
        .Concat(newResults.Select(r => new
        {
            id                 = r.ExperimentId,
            scale              = r.Scale,
            accuracy_delta_pct = Math.Round(r.AccuracyDeltaPct, 2),
            passed             = r.Passed,
            next_action        = r.NextAction
        }))
        .OrderBy(e => e.id).ThenBy(e => e.scale)
        .ToList();

    var summary = new { updated_at = DateTime.UtcNow.ToString("o"), experiments = allEntries };

    File.WriteAllText(progressPath,
        System.Text.Json.JsonSerializer.Serialize(summary,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

    // The same for progress.md
    BuildProgressMarkdownFile(newResults, progressPath.Replace(".json", ".md"), existing);
}
```

**Gate B:** run E01 Scale 1, then E03 Scale 1 with two separate calls of `runner.Run()`.\
`progress.json` must contain both entries.

---

## Part 2 — Scale 2 for E01, E02, E03, E06

All four passed Scale 0 and Scale 1. Now Scale 2.

**Scale 2 = subprojects 00–08 (~30 543 BPE tokens, 9 subprojects):**
```
00.TensorCore      ~12 968 tokens
01.Tokenizer        ~1 566 tokens
02.DatasetPipeline  ~1 535 tokens
03.TransformerModel ~4 346 tokens
04.TrainingLoop     ~2 370 tokens
05.Embeddings       ~1 015 tokens
06.VectorSearch     ~2 699 tokens
07.GraphEngine      ~1 937 tokens
08.GraphRag         ~2 107 tokens
TOTAL:             ~30 543 tokens
```

**Exact commands for Claude Code:**
```csharp
var runner = new ExperimentRunner(
    projectRoot: @"path\to\llm_mvp_core",
    outputDir:   @"experiments\results");

runner.Run("E01", scale: 2);
runner.Run("E02", scale: 2);
runner.Run("E03", scale: 2);
runner.Run("E06", scale: 2);
```

**Expected results of Scale 2:**

| Exp. | Scale 1 | Expectation for Scale 2 | Justification |
|---|---|---|---|
| E01 | +41.5% | +35–45% | K-Means on ~450 BPE tokens: the clusters are more stable |
| E02 | +13.4% | +14–18% | Entropy improves monotonically with data |
| E03 | +15.4% | +15–20% | The trigram is stable, the corpus is denser |
| E06 | +60.5% | +55–65% | C# AST grammar: the result should be stable |

**Transition criterion:** accuracy_delta ≥ 5% for each → we promote to Scale 3.

---

## Order of execution

```
Step 1: Correct BuildMarkdown (StringBuilder) in ResultWriter.cs
        Gate B: RESULT-E01-scale0.md contains the heading

Step 2: Correct UpdateProgress (read + merge) in ResultWriter.cs
        Gate B: two launches → both in progress.json

Step 3: Run Scale 2 for E01 E02 E03 E06
        Gate B: all four RESULT-*-scale2.json exist and are correct
```

---

## Summary table of changes

| File | What we change | Lines |
|---|---|---|
| `Infrastructure/ResultWriter.cs` | `BuildMarkdown`: raw string → StringBuilder | ~25 |
| `Infrastructure/ResultWriter.cs` | `UpdateProgress`: read + merge the existing progress.json | ~35 |

Total: 1 file, ~60 lines.

---

## Time estimate

| Task | Days |
|---|---|
| Bug 1 — BuildMarkdown | 0.5 |
| Bug 2 — UpdateProgress | 0.5 |
| Scale 2 run | 0.5 |
| **Total** | **1.5 days** |

---

⛔ STOP — I am waiting for approval.

*Experiments Fix + Scale 2 Plan v1.0 — does not concern XIIGen*
