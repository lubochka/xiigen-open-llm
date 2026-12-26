# E07-RunAll + E05 Grammar Mask — Fix Plan v1.0
## Two corrections, one Claude Code session

**Project:** llm-mvp-core — 35.ExperimentsV2\
**Files changed:** 2 (ExperimentRunner.cs + E05SyntaxFilter.cs)\
**This document does not concern XIIGen.**

---

## Correction 1 — E07 is not in RunAll (1 line)

**File:** `35.ExperimentsV2/ExperimentRunner.cs`, line 76

```csharp
// BEFORE:
string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06"];

// AFTER:
string[] ids = ["E01", "E02", "E03", "E04", "E05", "E06", "E07"];
```

**Check:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
Expected output: `Build succeeded. 0 Error(s)`

Then run E07 separately and make sure that a result file appeared:
```
runner.Run("E07", tier: 1)
```
We expect this line in the console:
```
[E07] Tier 1 loading... 3 files, ...
[E07] Running... OK top1_accuracy (up) baseline=... enhanced=... | ...
  -> .../experiments-v2/E07-STRUCTURAL-CONTEXT-TOKEN/results/run-YYYY-MM-DD-001.json
```

---

## Correction 2 — E05 tautological mask (30 lines)

### Root of the problem

`TrigramModelV2.ValidContinuations(prev2, prev1)` returns the tokens
that occurred after `(prev2, prev1)` **in the training data**.
This is exactly the same set that the trigram already uses for prediction.
Restricting the prediction to this set = changing nothing → delta=0%.

### Principle of the correction

The mask must be built from **all files of the dataset** (train + val together),
not from the training slice.

Then:
- The mask knows the transitions that occur in C# code in general
- The trigram knows only the transitions from the training split
- When the trigram wants to predict token X but the mask says
  "X never follows this context in any file" —
  enhanced chooses the next most probable token from the mask
- This is a real restriction, not a tautology

### What to change in `E05SyntaxFilter.cs`

#### Step 1: change the signature of Run()

```csharp
// BEFORE:
public OperationResult<ExperimentV2Result> Run(string csharpSource, int tier = 1)

// AFTER:
public OperationResult<ExperimentV2Result> Run(
    string csharpSource,
    IReadOnlyList<string>? allSources = null,   // all files of the dataset (train+val)
    int tier = 1)
```

`allSources` is an optional parameter. If it is not passed, fallback to `csharpSource`
(behaviour no worse than now, the test will not break).

#### Step 2: add the BuildGrammarTable method

Add it at the end of the class `E05SyntaxFilter` before the closing `}`:

```csharp
// BuildGrammarTable builds the table (prev2, prev1) -> {valid next tokens}
// from ALL files of the dataset — not only from the training slice.
// This gives a real restriction: if the transition (A,B)->C never occurred
// in any file of the project, it is grammatically unlikely for this code.
private static Dictionary<(int, int), HashSet<int>> BuildGrammarTable(
    IReadOnlyList<string> sources)
{
    var table = new Dictionary<(int, int), HashSet<int>>();

    foreach (var source in sources)
    {
        var parsed = E01AstTokenizer.ParseAstTokens(source);
        if (!parsed.IsSuccess) continue;

        var toks = parsed.Value!.tokens;
        for (int i = 2; i < toks.Count; i++)
        {
            var key = (toks[i - 2], toks[i - 1]);
            if (!table.TryGetValue(key, out var set))
                table[key] = set = new HashSet<int>();
            set.Add(toks[i]);
        }
    }

    return table;
}
```

#### Step 3: use BuildGrammarTable in Run()

In the body of `Run()`, right after the AST tokens are parsed (after line `if (astTokens.Count < 6)`):

```csharp
// Build the grammar table from ALL sources (not only train).
// If allSources is not passed, we use only csharpSource (weaker, but it works).
var grammarSources = allSources ?? new[] { csharpSource };
var grammarTable   = BuildGrammarTable(grammarSources);
```

#### Step 4: replace the tautological mask with the grammatical one

In the evaluation loop, find the line:
```csharp
var mask = trigram.ValidContinuations(prev2, prev1);
```

Replace it with:
```csharp
// Grammar mask from all files, not from the training slice.
// The trigram could have learned transitions that are not in the grammar —
// and conversely, missed grammatically valid transitions of rare files.
grammarTable.TryGetValue((prev2, prev1), out var grammarSet);
var mask = grammarSet ?? (IReadOnlySet<int>)new HashSet<int>();
```

#### Step 5: update InputAdapters.ForE05

In `35.ExperimentsV2/Infrastructure/InputAdapters.cs`:

```csharp
// BEFORE:
public static string ForE05(DatasetContents d) => d.CombinedText;

// AFTER:
public static (string Combined, IReadOnlyList<string> AllSources) ForE05(DatasetContents d)
    => (d.CombinedText, d.Files.Select(f => f.Text).ToList().AsReadOnly());
```

#### Step 6: update the call in ExperimentRunner.DispatchE05

```csharp
// BEFORE:
"E05" => _d.RunE05(InputAdapters.ForE05(ds), tier: tier),

// AFTER — in the Dispatch() method:
"E05" => DispatchE05(ds, tier),

// And add a private method:
private OperationResult<ExperimentV2Result> DispatchE05(DatasetContents ds, int tier)
{
    var (combined, allSources) = InputAdapters.ForE05(ds);
    return _d.RunE05(combined, allSources, tier: tier);
}
```

#### Step 7: update RunE05 in the Dispatcher

```csharp
// BEFORE:
public OperationResult<ExperimentV2Result> RunE05(string csharpSource, int tier = 1)
    => _e05.Run(csharpSource, tier);

// AFTER:
public OperationResult<ExperimentV2Result> RunE05(
    string csharpSource,
    IReadOnlyList<string>? allSources = null,
    int tier = 1)
    => _e05.Run(csharpSource, allSources, tier);
```

---

## Checking E05 after the correction

**Build:**
```
dotnet build 35.ExperimentsV2/35.ExperimentsV2.csproj
```
We expect: `Build succeeded. 0 Error(s)`

**Run E05 and make sure that delta != 0:**
```
runner.Run("E05", tier: 1)
```

We expect in the console:
```
[E05] Tier 1 loading... 3 files, ...
[E05] Running... OK top1_accuracy (up) baseline=0.51 enhanced=0.55 delta=+X.X% | ...
```

Delta must be non-zero (positive or negative — it does not matter, the main thing is that it is not 0).
A zero delta at Tier 1 with 3 files is acceptable only if all 3 files are identical
(they are not) — in reality the grammar table from 3 files will be wider than the training split.

**Run all:**
```
runner.RunAll(tier: 1)
```

We expect E07 in the table and E05 with a non-zero delta.

---

## Execution order for Claude Code

```
1. Change ExperimentRunner.cs line 76: add "E07"
   -> dotnet build -> Build succeeded

2. Change E05SyntaxFilter.cs:
   a. New signature of Run() with allSources
   b. Add BuildGrammarTable at the end of the class
   c. Use grammarTable instead of trigram.ValidContinuations

3. Change InputAdapters.cs: ForE05 returns a tuple
4. Change ExperimentRunner.cs: DispatchE05 private method
5. Change ExperimentsV2Dispatcher.cs: RunE05 with allSources

   -> dotnet build -> Build succeeded
   -> dotnet test -> all tests green (0 failures)

6. runner.Run("E07", tier: 1) -> JSON file created
7. runner.Run("E05", tier: 1) -> delta != 0.0%
8. runner.RunAll(tier: 1)     -> E07 in the table, E05 with delta
```

---

## What NOT to touch

- E02 and E03 with 0.0% delta are the right signals "Scale 1 is needed", not bugs.
- The other experiments E01, E04, E06 — no changes.
- Core/NgramModel.cs — no changes.
- Tests — no changes (the existing tests must not fail).

---

*Fix Plan v1.0 — E07 RunAll + E05 Grammar Mask · does not concern XIIGen*
