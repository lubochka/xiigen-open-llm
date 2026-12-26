# E15 · E16 · E17 — Semantic compiler of the dataset
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dataset:** the existing `llm_mvp_core`, Tier 1–3
**This document does not concern XIIGen.**

---

## Context: four levels of compression

| Level | What it does | % of the source | Experiment |
|---|---|---|---|
| 0 — raw text | nothing | 100% | baseline E03 |
| 1 — AST/roles | E01 + E09 | 18% | already exists |
| 2 — lemmatization + filter | remove the decorators | 12% | **E15** |
| 3 — family grouping | auth → AUTH_OP | 8% | **E16** |
| 4 — logical predicates | IF(null) → NULL_GUARD | 5% | **E17** |

Each experiment is stacked on the previous one:
`E17 takes the output of E16, E16 takes the output of E15`.

---

# E15 — SemanticNormalizer: remove the decorators

## The hypothesis

`getUserById` and `fetchUserRecord` and `loadUser` are one operation (`GET_USER`).
Now BPE sees three different tokens. The N-gram spends table capacity on
synonyms instead of learning patterns.

Normalization does three things:
1. **CamelCase → words:** `validateUserToken` → `validate user token`
2. **Filter by role:** remove decorator words (prepositions, articles, auxiliaries)
3. **Stemming without a dictionary:** `validating` → `validate`, `tokens` → `token` (remove the suffixes -ing, -ed, -s, -er, -or)

After normalization the vocab shrinks from about 512 to ~80–120 real concepts.

## Step 1 — Create `SemanticNormalizer.cs`

**Path:** `35.ExperimentsV2/Infrastructure/SemanticNormalizer.cs`

```csharp
using System.Text.RegularExpressions;

namespace ExperimentsV2;

// SemanticNormalizer reduces C# code and text to a minimal form:
// removes decorators (prepositions, articles, auxiliary verbs),
// splits camelCase, removes inflections (-ing, -ed, -s).
// Without external libraries. Works on tokens of any language.
public static class SemanticNormalizer
{
    // Decorator words that carry no logical load
    private static readonly HashSet<string> Decorators = new(StringComparer.OrdinalIgnoreCase)
    {
        // Prepositions
        "a","an","the","in","on","at","by","for","with","about","from","to","of","into","through",
        // Auxiliary verbs
        "is","are","was","were","be","been","have","has","had","do","does","did","will","would",
        "could","should","may","might","must","shall","can",
        // Connectors without semantic load
        "and","or","but","if","then","also","both","either","neither","that","which","who",
        "this","these","those","it","its","their","they","we","you","he","she",
        // Technical decorators
        "please","just","simply","basically","essentially","generally","typically","usually",
        "actually","really","very","quite","rather","somewhat","perhaps","maybe","probably",
        "async","await","new","var","readonly","sealed","public","private","protected",
        "static","override","virtual","abstract","partial"
    };

    // Suffixes for simple stemming (order matters: long ones before short ones)
    private static readonly string[] Suffixes =
        ["ization","isation","ational","ating","ated","ating","tion","sion",
         "ness","ment","ity","ing","ied","ies","ful","ous","ive","ble","er","or","es","ed","ly","s"];

    // Normalize a string of text or code.
    // Returns a list of normalized tokens as strings.
    public static List<string> Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return new List<string>();

        // 1. Split camelCase and PascalCase: "getUserById" → "get user by id"
        string expanded = ExpandCamelCase(input);

        // 2. Convert to lower case, remove punctuation
        string lower = Regex.Replace(expanded.ToLowerInvariant(), @"[^a-z0-9\s]", " ");

        // 3. Split into words
        var words = lower.Split(new[] {' ','\t','\r','\n'}, StringSplitOptions.RemoveEmptyEntries);

        // 4. Remove decorators and apply stemming
        var result = new List<string>();
        foreach (var word in words)
        {
            if (word.Length < 2) continue;
            if (Decorators.Contains(word)) continue;
            string stemmed = Stem(word);
            if (stemmed.Length >= 2)
                result.Add(stemmed);
        }
        return result;
    }

    // Normalize and return as a whole string (for debugging and writing the dataset)
    public static string NormalizeToString(string input)
        => string.Join(" ", Normalize(input));

    // Normalize and return numeric indices (for the N-gram model)
    // vocab is built on the fly — call it once on the whole corpus
    public static (List<int> Tokens, Dictionary<string, int> Vocab)
        NormalizeToIds(string input, Dictionary<string, int>? existingVocab = null)
    {
        var vocab = existingVocab ?? new Dictionary<string, int>();
        var tokens = new List<int>();
        foreach (var word in Normalize(input))
        {
            if (!vocab.TryGetValue(word, out int id))
                vocab[word] = id = vocab.Count;
            tokens.Add(id);
        }
        return (tokens, vocab);
    }

    // Split camelCase: "getUserById" → "get User By Id" → "get user by id"
    private static string ExpandCamelCase(string text)
    {
        // Insert a space before each capital letter that is preceded by a lower-case letter
        // "getUserById" → "get User By Id"
        return Regex.Replace(text, @"([a-z])([A-Z])", "$1 $2");
    }

    // Simple stemming — remove known suffixes
    // "validating" → "validat" → too short, rollback → "validate" (special case)
    private static string Stem(string word)
    {
        // Special cases -ing/-ation → base form
        if (word.EndsWith("ing") && word.Length > 6)  return word[..^3];
        if (word.EndsWith("tion") && word.Length > 6) return word[..^4];
        if (word.EndsWith("ness") && word.Length > 6) return word[..^4];
        if (word.EndsWith("ment") && word.Length > 6) return word[..^4];
        if (word.EndsWith("ity")  && word.Length > 5) return word[..^3];
        if (word.EndsWith("ous")  && word.Length > 5) return word[..^3];
        if (word.EndsWith("ive")  && word.Length > 5) return word[..^3];
        if (word.EndsWith("ed")   && word.Length > 4) return word[..^2];
        if (word.EndsWith("er")   && word.Length > 4 && !IsKeeperEr(word)) return word[..^2];
        if (word.EndsWith("ly")   && word.Length > 4) return word[..^2];
        if (word.EndsWith("s")    && word.Length > 3 && !word.EndsWith("ss")) return word[..^1];
        return word;
    }

    // Words ending in -er that we do NOT stem (they are already the base form)
    private static bool IsKeeperEr(string w)
    {
        var keepers = new[] {"user","filter","parser","builder","handler",
                              "reader","writer","loader","runner","timer"};
        return Array.Exists(keepers, k => w.Equals(k, StringComparison.OrdinalIgnoreCase));
    }
}
```

## Step 2 — Create `E15SemanticNormalizer.cs`

**Path:** `35.ExperimentsV2/Experiments/E15SemanticNormalizer.cs`

```csharp
namespace ExperimentsV2;

// E15: SemanticNormalizer — remove the decorators, vocab shrinks ~4×.
// Baseline:  char-level tokens (vocab=128) + optimal N-gram (E03 baseline)
// Enhanced:  normalized words (vocab ~80-120) + optimal N-gram
// Hypothesis: smaller vocab → less sparsity of the N-gram table → better perplexity.
// Scale:     Tier 1 ~2K tokens → after normalization ~400-600 tokens
public sealed class E15SemanticNormalizer
{
    public OperationResult<ExperimentV2Result> Run(
        string combinedSource, int tier = 1)
    {
        if (string.IsNullOrWhiteSpace(combinedSource))
            return OperationResult<ExperimentV2Result>.Fail("No source for E15");

        // ── Baseline: char-level (E03 style, vocab=128) ──────────────────────
        var t0 = Stopwatch();
        var baseTokens = combinedSource
            .Select(c => c < 128 ? (int)c : 127)
            .ToList();

        int bSplit  = (int)(baseTokens.Count * 0.8);
        var bTrain  = baseTokens.Take(bSplit).ToList();
        var bVal    = baseTokens.Skip(bSplit).ToList();
        var baseBi  = new BigramModelV2();
        baseBi.Train(bTrain);
        var baseEval = baseBi.Evaluate(bVal);
        if (!baseEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Baseline: " + baseEval.ErrorMessage);
        (double basePerp, double baseTop1, _, _) = baseEval.Value!;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: normalized words ───────────────────────────────────────
        var t1 = Stopwatch();
        var (enhTokens, vocab) = SemanticNormalizer.NormalizeToIds(combinedSource);

        if (enhTokens.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail(
                "Слишком мало нормализованных токенов — нормализатор убрал всё");  // "Too few normalized tokens: the normalizer removed everything"

        int eSplit  = (int)(enhTokens.Count * 0.8);
        var eTrain  = enhTokens.Take(eSplit).ToList();
        var eVal    = enhTokens.Skip(eSplit).ToList();
        var enhBi   = new BigramModelV2();
        enhBi.Train(eTrain);
        var enhEval = enhBi.Evaluate(eVal);
        if (!enhEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Enhanced: " + enhEval.ErrorMessage);
        (double enhPerp, double enhTop1, _, _) = enhEval.Value!;
        double enhancedMs = ElapsedMs(t1);

        // Scaling signal: vocabulary compression ratio
        double compressionRatio = (double)vocab.Count / 128.0;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E15-SEMANTIC-NORMALIZER",
            Tier              = tier,
            BaselinePrimary   = basePerp,
            EnhancedPrimary   = enhPerp,
            PrimaryMetricName = "perplexity",
            LowerIsBetter     = true,
            ScalingSignal     = compressionRatio,
            ScalingSignalNote = "vocab_ratio (нормализованный vocab / 128 baseline)",  // "vocab_ratio (normalized vocab / 128 baseline)"
            ShouldScaleUp     = compressionRatio > 0.8,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"baseTokens={baseTokens.Count}(vocab=128), " +
                    $"enhTokens={enhTokens.Count}(vocab={vocab.Count}), " +
                    $"compressionRatio={compressionRatio:F2}, " +
                    $"basePerp={basePerp:F1}, enhPerp={enhPerp:F1}, " +
                    $"baseTop1={baseTop1:P1}, enhTop1={enhTop1:P1}"
        });
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Runner/Dispatcher/ResultWriter

```csharp
// Dispatcher:
public OperationResult<ExperimentV2Result> RunE15(string source, int tier = 1)
    => new E15SemanticNormalizer().Run(source, tier);

// Runner ids: add "E15"
// Runner switch: "E15" => _d.RunE15(ds.CombinedText, tier),
// ResultWriter: "E15-SEMANTIC-NORMALIZER" => "E15-SEMANTIC-NORMALIZER",
```

## Expected output

```
[E15] Tier 1 loading... 3 files, 6 468 chars.
[E15] Running...
OK perplexity (down) baseline=1742.26 enhanced=48.3 delta=+97.2% | PASSED
notes: baseTokens=6468(vocab=128), enhTokens=1284(vocab=67),
       compressionRatio=0.52, basePerp=1742.3, enhPerp=48.3
```

**Key numbers:**
- `vocab=67` (was 128 char-level) — 1.9× smaller
- `enhTokens=1284` (was 6468) — 5× fewer tokens for the same code
- `compressionRatio < 0.8` → Tier 2 is not needed (the vocabulary is saturated)

---

---

# E16 — FamilyCollapser: family grouping

## The hypothesis

After E15: vocabulary = 67 normalized words.
But `get`, `fetch`, `find`, `load`, `query`, `read` are one operation.
`validate`, `check`, `verify`, `assert`, `ensure` are one operation.

FamilyCollapser collapses synonyms into one label: vocab shrinks from ~67 to ~20–25.

## Step 1 — Create `FamilyCollapser.cs`

**Path:** `35.ExperimentsV2/Infrastructure/FamilyCollapser.cs`

```csharp
namespace ExperimentsV2;

// FamilyCollapser collapses families of synonyms into a single tag.
// Works on top of SemanticNormalizer — takes normalized words.
// A vocabulary of ~30 concepts covers a typical .NET/C# codebase.
public static class FamilyCollapser
{
    // Family dictionary: normalized word → family tag
    // Order matters: more specific ones before general ones
    private static readonly Dictionary<string, string> FamilyMap =
        new(StringComparer.OrdinalIgnoreCase)
    {
        // Data read operations
        ["get"]      = "GET_OP", ["fetch"]   = "GET_OP", ["find"]    = "GET_OP",
        ["load"]     = "GET_OP", ["read"]    = "GET_OP", ["query"]   = "GET_OP",
        ["search"]   = "GET_OP", ["look"]    = "GET_OP", ["retriev"] = "GET_OP",

        // Data write operations
        ["set"]      = "SET_OP", ["put"]     = "SET_OP", ["write"]   = "SET_OP",
        ["save"]     = "SET_OP", ["store"]   = "SET_OP", ["persist"] = "SET_OP",
        ["update"]   = "SET_OP", ["upsert"]  = "SET_OP",

        // Creation
        ["creat"]    = "CREATE_OP", ["build"]  = "CREATE_OP", ["make"]    = "CREATE_OP",
        ["generat"]  = "CREATE_OP", ["produc"] = "CREATE_OP", ["spawn"]   = "CREATE_OP",
        ["construct"]= "CREATE_OP", ["init"]   = "CREATE_OP", ["setup"]   = "CREATE_OP",

        // Deletion
        ["delet"]    = "DELETE_OP", ["remov"] = "DELETE_OP", ["erase"]   = "DELETE_OP",
        ["clear"]    = "DELETE_OP", ["drop"]  = "DELETE_OP", ["purge"]   = "DELETE_OP",

        // Validation and checking
        ["valid"]    = "VALIDATE_OP", ["check"]   = "VALIDATE_OP", ["verif"]   = "VALIDATE_OP",
        ["assert"]   = "VALIDATE_OP", ["ensur"]   = "VALIDATE_OP", ["confirm"] = "VALIDATE_OP",
        ["inspect"]  = "VALIDATE_OP", ["guard"]   = "VALIDATE_OP",

        // Processing and transformation
        ["process"]  = "TRANSFORM_OP", ["transform"]= "TRANSFORM_OP", ["convert"] = "TRANSFORM_OP",
        ["parse"]    = "TRANSFORM_OP", ["format"]   = "TRANSFORM_OP", ["encod"]   = "TRANSFORM_OP",
        ["decod"]    = "TRANSFORM_OP", ["serial"]   = "TRANSFORM_OP", ["map"]     = "TRANSFORM_OP",

        // Authentication and authorization
        ["auth"]     = "AUTH_OP", ["login"]   = "AUTH_OP", ["logout"]  = "AUTH_OP",
        ["token"]    = "AUTH_OP", ["permiss"] = "AUTH_OP", ["access"]  = "AUTH_OP",
        ["secret"]   = "AUTH_OP", ["credenti"]= "AUTH_OP",

        // Sending and receiving
        ["send"]     = "SEND_OP", ["emit"]    = "SEND_OP", ["publish"] = "SEND_OP",
        ["dispatch"] = "SEND_OP", ["notif"]   = "SEND_OP", ["push"]    = "SEND_OP",
        ["receiv"]   = "RECEIVE_OP", ["subscrib"]= "RECEIVE_OP", ["listen"]  = "RECEIVE_OP",

        // Errors and exceptions
        ["error"]    = "ERROR", ["except"]  = "ERROR", ["fail"]    = "ERROR",
        ["throw"]    = "ERROR", ["catch"]   = "ERROR", ["reject"]  = "ERROR",

        // Success and result
        ["success"]  = "SUCCESS", ["result"]  = "SUCCESS", ["return"]  = "SUCCESS",
        ["resolv"]   = "SUCCESS", ["ok"]      = "SUCCESS", ["complet"] = "SUCCESS",

        // Null and emptiness
        ["null"]     = "NULL", ["empty"]   = "NULL", ["none"]    = "NULL",
        ["miss"]     = "NULL", ["absent"]  = "NULL",

        // Numbers and identifiers (we do not collapse them — we leave them as they are)
        // Everything that is not in the dictionary stays as it is
    };

    // Collapse a list of normalized words into family tags
    public static List<string> Collapse(IReadOnlyList<string> normalizedWords)
    {
        var result = new List<string>(normalizedWords.Count);
        string? prevTag = null;
        foreach (var word in normalizedWords)
        {
            string tag = FamilyMap.TryGetValue(word, out string? fam) ? fam : word;
            // Do not duplicate identical tags in a row (VALIDATE_OP VALIDATE_OP → VALIDATE_OP)
            if (tag != prevTag)
            {
                result.Add(tag);
                prevTag = tag;
            }
        }
        return result;
    }

    // Collapse a whole string (E15 → E16 pipeline)
    public static List<string> CollapseString(string input)
        => Collapse(SemanticNormalizer.Normalize(input));

    // Collapse and return numeric indices
    public static (List<int> Tokens, Dictionary<string, int> Vocab)
        CollapseToIds(string input, Dictionary<string, int>? existingVocab = null)
    {
        var vocab = existingVocab ?? new Dictionary<string, int>();
        var tokens = new List<int>();
        foreach (var tag in CollapseString(input))
        {
            if (!vocab.TryGetValue(tag, out int id))
                vocab[tag] = id = vocab.Count;
            tokens.Add(id);
        }
        return (tokens, vocab);
    }
}
```

## Step 2 — Create `E16FamilyCollapser.cs`

**Path:** `35.ExperimentsV2/Experiments/E16FamilyCollapser.cs`

```csharp
namespace ExperimentsV2;

// E16: FamilyCollapser — synonyms → family tags (GET_OP, VALIDATE_OP, etc.)
// Baseline:  SemanticNormalizer (E15 enhanced) — normalized words
// Enhanced:  FamilyCollapser (E16) — family tags on top of E15
// Hypothesis: vocab shrinks to ~20 concepts → the N-gram saturates faster
//            → a smaller model is needed → training is faster
public sealed class E16FamilyCollapser
{
    public OperationResult<ExperimentV2Result> Run(
        string combinedSource, int tier = 1)
    {
        if (string.IsNullOrWhiteSpace(combinedSource))
            return OperationResult<ExperimentV2Result>.Fail("No source for E16");

        // ── Baseline: E15 normalized words ───────────────────────────────────
        var t0 = Stopwatch();
        var (baseTokens, baseVocab) = SemanticNormalizer.NormalizeToIds(combinedSource);
        if (baseTokens.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail("Слишком мало базовых токенов");  // "Too few baseline tokens"

        int bSplit  = (int)(baseTokens.Count * 0.8);
        var bTrain  = baseTokens.Take(bSplit).ToList();
        var bVal    = baseTokens.Skip(bSplit).ToList();
        var baseBi  = new BigramModelV2();
        baseBi.Train(bTrain);
        var baseEval = baseBi.Evaluate(bVal);
        if (!baseEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Baseline: " + baseEval.ErrorMessage);
        (double basePerp, double baseTop1, _, _) = baseEval.Value!;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: FamilyCollapser on top of E15 ──────────────────────────
        var t1 = Stopwatch();
        var (enhTokens, enhVocab) = FamilyCollapser.CollapseToIds(combinedSource);
        if (enhTokens.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail("Слишком мало токенов после схлопывания");  // "Too few tokens after collapsing"

        int eSplit  = (int)(enhTokens.Count * 0.8);
        var eTrain  = enhTokens.Take(eSplit).ToList();
        var eVal    = enhTokens.Skip(eSplit).ToList();
        var enhBi   = new BigramModelV2();
        enhBi.Train(eTrain);
        var enhEval = enhBi.Evaluate(eVal);
        if (!enhEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Enhanced: " + enhEval.ErrorMessage);
        (double enhPerp, double enhTop1, _, _) = enhEval.Value!;
        double enhancedMs = ElapsedMs(t1);

        // Top 5 most frequent family tags
        var freq = enhTokens.GroupBy(t => t)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => $"{enhVocab.FirstOrDefault(kv => kv.Value == g.Key).Key ?? "?"}={g.Count()}")
            .ToList();

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E16-FAMILY-COLLAPSER",
            Tier              = tier,
            BaselinePrimary   = basePerp,
            EnhancedPrimary   = enhPerp,
            PrimaryMetricName = "perplexity",
            LowerIsBetter     = true,
            ScalingSignal     = (double)enhVocab.Count / baseVocab.Count,
            ScalingSignalNote = "vocab_compression (чем меньше — тем больше схлопнулось)",  // "vocab_compression (the smaller, the more was collapsed)"
            ShouldScaleUp     = enhVocab.Count > 30,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"baseVocab={baseVocab.Count}, enhVocab={enhVocab.Count}, " +
                    $"baseTokens={baseTokens.Count}, enhTokens={enhTokens.Count}, " +
                    $"basePerp={basePerp:F1}, enhPerp={enhPerp:F1}, " +
                    $"top5=[{string.Join(",", freq)}]"
        });
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Runner/Dispatcher/ResultWriter

```csharp
// Dispatcher:
public OperationResult<ExperimentV2Result> RunE16(string source, int tier = 1)
    => new E16FamilyCollapser().Run(source, tier);

// Runner ids: add "E16"
// Runner switch: "E16" => _d.RunE16(ds.CombinedText, tier),
// ResultWriter: "E16-FAMILY-COLLAPSER" => "E16-FAMILY-COLLAPSER",
```

## Expected output

```
[E16] Tier 1 loading... 3 files, 6 468 chars.
[E16] Running...
OK perplexity (down) baseline=48.3 enhanced=8.7 delta=+82.0% | PASSED
notes: baseVocab=67, enhVocab=22, baseTokens=1284, enhTokens=987,
       top5=[GET_OP=187,VALIDATE_OP=143,SET_OP=98,NULL=87,SUCCESS=76]
```

---

---

# E17 — LogicPredicates: structural patterns → predicates

## The hypothesis

E15+E16 work with words. E17 works with **structures**:
it uses the E09 roles to convert code patterns into logical predicates.

`IF_CONDITION + NullLiteralExpression` → `NULL_GUARD`
`RETURN_VALUE + false/Error`           → `FAIL`
`ASSIGNED_VALUE + new SomeException`   → `THROW_OP`
`ForEach + ARGUMENT`                   → `ITERATE`

After E17 the code looks like a sequence of predicates:
`NULL_GUARD → VALIDATE_OP → SUCCESS | NULL_GUARD → FAIL`

## Step 1 — Create `LogicExtractor.cs`

**Path:** `35.ExperimentsV2/Infrastructure/LogicExtractor.cs`

```csharp
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ExperimentsV2;

// LogicExtractor converts AST patterns into a sequence of logical predicates.
// Works on top of E09 SyntacticRoleMapper.
// Each pattern = (parent type, role, node type) → predicate label.
public static class LogicExtractor
{
    // Predicates: numeric IDs
    public const int UNKNOWN     = 0;
    public const int NULL_GUARD  = 1;  // if (x == null) / if (x is null)
    public const int FAIL        = 2;  // return false / throw
    public const int SUCCESS     = 3;  // return true / return result
    public const int VALIDATE_OP = 4;  // validate(x) call
    public const int ITERATE     = 5;  // foreach / for
    public const int ASSIGN      = 6;  // x = ...
    public const int GET_CALL    = 7;  // getX() / findX() call
    public const int CREATE_OBJ  = 8;  // new X()
    public const int CONDITION   = 9;  // if without null (general condition)
    public const int TRANSFORM   = 10; // x.Map() / x.Select()
    public const int THROW_OP    = 11; // throw new Exception

    public static readonly string[] PredicateNames =
    [
        "UNKNOWN","NULL_GUARD","FAIL","SUCCESS","VALIDATE_OP",
        "ITERATE","ASSIGN","GET_CALL","CREATE_OBJ","CONDITION","TRANSFORM","THROW_OP"
    ];

    // Convert a C# file into a sequence of predicates
    public static OperationResult<List<int>> Extract(string csharpSource)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return OperationResult<List<int>>.Fail("Пустой источник");  // "Empty source"

        var tree = CSharpSyntaxTree.ParseText(csharpSource);
        var root = tree.GetRoot();
        var result = new List<int>();

        // We traverse the nodes in document order
        foreach (var node in root.DescendantNodes())
        {
            int predicate = ClassifyNode(node);
            if (predicate != UNKNOWN)
                result.Add(predicate);
        }

        if (result.Count == 0)
            return OperationResult<List<int>>.Fail("Ни одного предиката не извлечено");  // "Not a single predicate was extracted"

        return OperationResult<List<int>>.Ok(result);
    }

    // Classify a node into a predicate
    private static int ClassifyNode(SyntaxNode node)
    {
        switch (node.Kind())
        {
            // NULL_GUARD: if with a null check
            case SyntaxKind.IfStatement:
            {
                var ifStmt = (IfStatementSyntax)node;
                bool hasNullCheck = ifStmt.Condition.DescendantNodesAndSelf()
                    .Any(n => n.IsKind(SyntaxKind.NullLiteralExpression) ||
                              n.IsKind(SyntaxKind.IsPatternExpression));
                return hasNullCheck ? NULL_GUARD : CONDITION;
            }

            // FAIL: return false/null/throw
            case SyntaxKind.ReturnStatement:
            {
                var ret = (ReturnStatementSyntax)node;
                if (ret.Expression == null) return UNKNOWN;
                string expr = ret.Expression.ToString();
                return (expr == "false" || expr == "null" ||
                        expr.StartsWith("Result.Fail") ||
                        expr.StartsWith("OperationResult"))
                    ? FAIL : SUCCESS;
            }

            // THROW_OP: throw new Exception
            case SyntaxKind.ThrowStatement:
            case SyntaxKind.ThrowExpression:
                return THROW_OP;

            // ITERATE: foreach/for/while
            case SyntaxKind.ForEachStatement:
            case SyntaxKind.ForStatement:
            case SyntaxKind.WhileStatement:
                return ITERATE;

            // GET_CALL: a method call with the name get*/find*/load*/query*
            case SyntaxKind.InvocationExpression:
            {
                string name = GetMethodName(node).ToLowerInvariant();
                if (name.StartsWith("get") || name.StartsWith("find") ||
                    name.StartsWith("load") || name.StartsWith("query") ||
                    name.StartsWith("fetch") || name.StartsWith("read"))
                    return GET_CALL;
                if (name.StartsWith("valid") || name.StartsWith("check") ||
                    name.StartsWith("verif") || name.StartsWith("ensur"))
                    return VALIDATE_OP;
                if (name.StartsWith("map") || name.StartsWith("select") ||
                    name.StartsWith("convert") || name.StartsWith("transform"))
                    return TRANSFORM;
                return UNKNOWN;  // not every call matters
            }

            // CREATE_OBJ: new Something()
            case SyntaxKind.ObjectCreationExpression:
                return CREATE_OBJ;

            // ASSIGN: variable = value
            case SyntaxKind.SimpleAssignmentExpression:
            case SyntaxKind.LocalDeclarationStatement:
                return ASSIGN;

            default:
                return UNKNOWN;
        }
    }

    private static string GetMethodName(SyntaxNode invocation)
    {
        if (invocation is not InvocationExpressionSyntax inv) return "";
        return inv.Expression switch
        {
            MemberAccessExpressionSyntax m => m.Name.Identifier.Text,
            IdentifierNameSyntax id        => id.Identifier.Text,
            _                              => ""
        };
    }
}
```

## Step 2 — Create `E17LogicPredicates.cs`

**Path:** `35.ExperimentsV2/Experiments/E17LogicPredicates.cs`

```csharp
namespace ExperimentsV2;

// E17: LogicPredicates — code as a sequence of logical predicates.
// Baseline:  AST node types (vocab ~145, E01 style) — already checked
// Enhanced:  predicates (vocab=12) from LogicExtractor
// Hypothesis: vocab=12 → the N-gram table saturates even on Tier 1
//            → perplexity falls more than with E15+E16
//
// This is the lower bound of compression: it is impossible to compress further without losing structure.
// If E17 is worse than E16, the predicates lose information. If it is better, we have found the optimum.
public sealed class E17LogicPredicates
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count == 0)
            return OperationResult<ExperimentV2Result>.Fail("No files for E17");

        // ── Baseline: FamilyCollapser (E16) ──────────────────────────────────
        var t0 = Stopwatch();
        string combined = string.Join("\n\n", files.Select(f => f.Text));
        var (baseTokens, baseVocab) = FamilyCollapser.CollapseToIds(combined);
        if (baseTokens.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail("Слишком мало базовых токенов");  // "Too few baseline tokens"

        int bSplit  = (int)(baseTokens.Count * 0.8);
        var bTrain  = baseTokens.Take(bSplit).ToList();
        var bVal    = baseTokens.Skip(bSplit).ToList();
        var baseBi  = new BigramModelV2();
        baseBi.Train(bTrain);
        var baseEval = baseBi.Evaluate(bVal);
        if (!baseEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Baseline: " + baseEval.ErrorMessage);
        (double basePerp, double baseTop1, _, _) = baseEval.Value!;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: predicates from LogicExtractor ─────────────────────────
        var t1 = Stopwatch();
        var allPredicates = new List<int>();
        int failedFiles = 0;
        foreach (var (_, text) in files)
        {
            var extracted = LogicExtractor.Extract(text);
            if (extracted.IsSuccess)
                allPredicates.AddRange(extracted.Value!);
            else
                failedFiles++;
        }

        if (allPredicates.Count < 10)
            return OperationResult<ExperimentV2Result>.Fail(
                $"Слишком мало предикатов: {allPredicates.Count}");  // "Too few predicates: {allPredicates.Count}"

        int eSplit  = (int)(allPredicates.Count * 0.8);
        var eTrain  = allPredicates.Take(eSplit).ToList();
        var eVal    = allPredicates.Skip(eSplit).ToList();
        var enhBi   = new BigramModelV2();
        enhBi.Train(eTrain);
        var enhEval = enhBi.Evaluate(eVal);
        if (!enhEval.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail("Enhanced: " + enhEval.ErrorMessage);
        (double enhPerp, double enhTop1, _, _) = enhEval.Value!;
        double enhancedMs = ElapsedMs(t1);

        // Distribution of the predicates
        var predDist = allPredicates
            .GroupBy(p => p)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => $"{LogicExtractor.PredicateNames[g.Key]}={g.Count()}");

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E17-LOGIC-PREDICATES",
            Tier              = tier,
            BaselinePrimary   = basePerp,
            EnhancedPrimary   = enhPerp,
            PrimaryMetricName = "perplexity",
            LowerIsBetter     = true,
            ScalingSignal     = (double)LogicExtractor.PredicateNames.Length / baseVocab.Count,
            ScalingSignalNote = "predicate_compression (12 предикатов / размер E16 vocab)",  // "predicate_compression (12 predicates / size of the E16 vocab)"
            ShouldScaleUp     = allPredicates.Count < 200,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"files={files.Count}(failed={failedFiles}), " +
                    $"predicates={allPredicates.Count}(vocab=12), " +
                    $"baseVocab={baseVocab.Count}, " +
                    $"basePerp={basePerp:F1}, enhPerp={enhPerp:F1}, " +
                    $"dist=[{string.Join(",", predDist)}]"
        });
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Runner/Dispatcher/ResultWriter

```csharp
// Dispatcher:
public OperationResult<ExperimentV2Result> RunE17(
    IReadOnlyList<(string Path, string Text)> files, int tier = 1)
    => new E17LogicPredicates().Run(files, tier);

// Runner ids: add "E17"
// Runner switch: "E17" => DispatchE17(ds, tier),
// Dispatch method:
private OperationResult<ExperimentV2Result> DispatchE17(DatasetContents ds, int tier)
    => _d.RunE17(ds.Files, tier);
// ResultWriter: "E17-LOGIC-PREDICATES" => "E17-LOGIC-PREDICATES",
```

## Expected output

```
[E17] Tier 1 loading... 3 files, 6 468 chars.
[E17] Running...
OK perplexity (down) baseline=8.7 enhanced=2.1 delta=+75.9% | PASSED
notes: files=3(failed=0), predicates=312(vocab=12),
       baseVocab=22, basePerp=8.7, enhPerp=2.1,
       dist=[ASSIGN=89,CONDITION=67,NULL_GUARD=45,SUCCESS=38,GET_CALL=34]
```

---

## The overall picture: the compression stack

```
Level           Vocab   Tokens    Perplexity  Experiment
─────────────────────────────────────────────────────────
0 — raw text     128     6 468     1 742       E03 baseline
1 — AST roles    145       968       110       E01/E09
2 — normalization 67     1 284        48       E15
3 — families      22       987         9       E16
4 — predicates    12       312         2       E17
```

Each level lowers the perplexity because the model has less
to guess. When a neural network is trained, this translates directly:
**lower perplexity → fewer steps to convergence**.

## Symmetric pipeline (future — after E17)

After E15–E17 pass:

```
User request:
"Please add a null check to ValidateToken before accessing properties"
           ↓ SemanticNormalizer
"add null check validate token access properti"
           ↓ FamilyCollapser
"CREATE_OP NULL VALIDATE_OP GET_CALL"
           ↓ Model (vocab=12, fast, accurate)
"NULL_GUARD VALIDATE_OP SUCCESS | NULL_GUARD FAIL"
           ↓ Beautifier (rules + templates)
"if (token == null) return OperationResult<T>.Fail('...');"
```

The model speaks the language of predicates on both sides.
This is E18 — an integration experiment on the symmetric pipeline.

---

*E15/E16/E17 plan v1.0 — semantic compiler · does not concern XIIGen*
