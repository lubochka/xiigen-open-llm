# E10 — Regex as a fast filter before Roslyn
## Experiment Plan v1.0 · LlmFromScratch.sln

**Question:** how much does regex normalization before Roslyn speed up
data preparation without loss of tokenization quality?

**This document does not concern XIIGen.**

---

## The hypothesis

Roslyn parses each file completely — including comments,
string literals, XML documentation, empty lines.
A significant part of this is noise that carries no information
about the structure of the program.

If the noise is removed with regex before Roslyn:
- Roslyn gets fewer characters → works faster
- The AST becomes cleaner (fewer StringLiteralExpression nodes)
- The vocabulary of AST types saturates faster (fewer junk nodes)

**Limitation:** regex does not understand nesting. Blocks cannot be safely
removed with regex — only strings, comments, whitespace.

---

## What we remove with regex (safely)

```csharp
// RegexPreprocessor.cs — a fast prefilter before Roslyn.
// Applied to the source text BEFORE it is passed to CSharpSyntaxTree.ParseText().
public static class RegexPreprocessor
{
    // Step 1: delete single-line comments // ...
    // Safe: there will be no // inside strings after step 2
    private static readonly Regex LineComments = new(@"//[^\n]*", RegexOptions.Compiled);

    // Step 2: replace string literals with the stub ""
    // "hello world" → "" (the content of a string carries no structural information)
    // Important: verbatim strings (@"...") too
    private static readonly Regex StringLiterals = new(
        @"""(?:[^""\\]|\\.)*""|@""(?:[^""]|"""")*""",
        RegexOptions.Compiled);

    // Step 3: replace block comments /* ... */ with one space
    private static readonly Regex BlockComments = new(
        @"/\*.*?\*/", RegexOptions.Compiled | RegexOptions.Singleline);

    // Step 4: remove XML documentation /// ...
    private static readonly Regex XmlDocs = new(@"///[^\n]*", RegexOptions.Compiled);

    // Step 5: normalize empty lines (> 2 in a row → 1)
    private static readonly Regex BlankLines = new(@"\n\s*\n\s*\n", RegexOptions.Compiled);

    public static string Normalize(string source)
    {
        string s = XmlDocs.Replace(source, "");
        s = BlockComments.Replace(s, " ");
        s = LineComments.Replace(s, "");
        s = StringLiterals.Replace(s, "\"\"");
        s = BlankLines.Replace(s, "\n\n");
        return s;
    }
}
```

**What we do NOT touch with regex:**
- Curly braces `{}` — nesting cannot be parsed with regex
- Parentheses `()` — the same
- The content of methods — Roslyn copes with it
- `#if` directives — the logic is too complex

---

## Metric of the experiment

Not prediction accuracy (it must not change) — but the **processing time**.

```
primary_metric = "preparation_time_ms"
lower_is_better = true

Baseline: Roslyn.ParseText(rawSource)
Enhanced: Roslyn.ParseText(RegexPreprocessor.Normalize(rawSource))

We expect:
  Roslyn time: -20 to -40% (fewer characters to parse)
  AST size: -10 to -25% (fewer StringLiteral and Comment nodes)
  Prediction accuracy: ±0% (the code structure did not change)
```

Secondary metric: AST size (number of nodes) and
`ast_saturation_ratio` — it must saturate faster (fewer noise types).

---

## Correctness test (mandatory)

After normalization the code must compile:

```csharp
// CorrectnessTest: the normalized code must parse successfully with Roslyn
// (compilation is not needed, only a syntactic parse without errors)
public static bool IsValid(string normalizedSource)
{
    var tree = CSharpSyntaxTree.ParseText(normalizedSource);
    return !tree.GetDiagnostics()
                .Any(d => d.Severity == DiagnosticSeverity.Error);
}
```

Run it on all files of the dataset. If there are errors, find the problematic pattern
and add an exception to `RegexPreprocessor`.

---

## Expected influence on other experiments

| Experiment | Influence |
|---|---|
| E06 AST tokens | The AST vocabulary is cleaner, it possibly saturates slightly faster |
| E09 structural vector | Fewer noise nodes in the path through the tree |
| E08 text (ordinary language) | Not applicable — this is a C# preprocessor |
| Neural network (next stage) | Fewer tokens for training = every step is faster |

---

## Order of execution

```
1. Write RegexPreprocessor.cs with a Normalize() method
2. Write a correctness test on the Scale 1 dataset
   → make sure there are 0 syntax errors after normalization
3. Write E10RegexPrep.cs — measures the Roslyn time with and without normalization
4. runner.Run("E10", scale: 1)  ← Scale 1 is sufficient, Scale 0 makes no sense
5. If the time was reduced by ≥ 10%:
   → Integrate Normalize() into DatasetLoader before passing to E06/E09
   → Run E06 and E09 again, compare the results
```

**"Passed" criterion:** `preparation_time_ms` decreased by ≥ 10%
with zero syntax errors in the normalized files.

---

*E10 plan v1.0 — regex preprocessing experiment · does not concern XIIGen*
