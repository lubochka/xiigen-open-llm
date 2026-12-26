# E18 · E19 · E20 — Three dimensions of the router
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** SemanticNormalizer (E15), FamilyCollapser (E16), LogicExtractor (E17)
**This document does not concern XIIGen.**

---

## Why three dimensions

A router with one dimension loses information:
- "Fix null check in TypeScript service" — domain BUG_FIX, stack TS, one step
- "Plan the auth flow then implement it in C#" — domain PLAN+CODE_CHANGE, stack C#, two steps

Without E18 (domain) it is unclear which pattern dataset is needed.
Without E19 (complexity) it is unclear whether task decomposition is needed.
Without E20 (stack) it is unclear which FamilyCollapser dictionary to apply and which examples to show.

All three work **before** E21-E24: first we determine the domain, the complexity and the stack,
then we split into segments and attribute them.

---

# E18 — DomainClassifier: which domain a request belongs to

## The hypothesis

The predicate profile of a prompt (E17) contains enough information
to classify the domain without keywords.

"Why does getUserById return null when user exists" →
predicates `[NULL_GUARD, GET_CALL, CONDITION]` → profile BUG_FIX
(not because there is the word "why", but because NULL_GUARD + GET_CALL = a typical bug).

**Five domains:**

| Domain | Typical predicates | Example |
|---|---|---|
| `CODE_QUESTION` | `GET_CALL, CONDITION` | "What does ValidateToken return when null" |
| `BUG_FIX` | `NULL_GUARD, FAIL, CONDITION` | "Fix NullReference in UserService" |
| `CODE_CHANGE` | `CREATE_OBJ, ASSIGN, VALIDATE_OP` | "Add null check to GetUserById" |
| `ORCHESTRATION` | `ITERATE, ASSIGN, SUCCESS` | "Plan phase A then implement flow-01" |
| `ARCHITECTURE` | `VALIDATE_OP, CREATE_OBJ` | "Design the auth module structure" |

**Lesson from E22:** the baseline must be honest.
Baseline = keyword classifier (not "always predict everything").
Then Enhanced can show a real improvement.

## Training data: auto-labelling from keywords

300 synthetic prompts — the labelling is deterministic:

```
BUG_FIX:      words "fix"/"error"/"exception"/"null"/"fail"/"why does"
CODE_CHANGE:  words "add"/"create"/"update"/"refactor"/"remove"/"implement"
CODE_QUESTION: words "what"/"how"/"explain"/"show"/"find"/"list"
ORCHESTRATION: words "flow"/"phase"/"plan"/"step"/"sequence"/"after"/"then"
ARCHITECTURE:  words "design"/"pattern"/"structure"/"best way"/"should"/"architect"
```

Such labelling is honest: the keyword baseline uses the same keywords → it can be
shown that the predicates give more accuracy on ambiguous cases.

## Step 1 — Create `DomainClassifier.cs`

**Path:** `35.ExperimentsV2/Infrastructure/DomainClassifier.cs`

```csharp
namespace ExperimentsV2;

// DomainClassifier classifies the domain of a request by its predicate profile.
// Five domains: CODE_QUESTION, BUG_FIX, CODE_CHANGE, ORCHESTRATION, ARCHITECTURE.
public sealed class DomainClassifier
{
    public const int CODE_QUESTION = 0;
    public const int BUG_FIX       = 1;
    public const int CODE_CHANGE   = 2;
    public const int ORCHESTRATION = 3;
    public const int ARCHITECTURE  = 4;

    public static readonly string[] DomainNames =
        ["CODE_QUESTION", "BUG_FIX", "CODE_CHANGE", "ORCHESTRATION", "ARCHITECTURE"];

    // Keywords for the baseline
    private static readonly Dictionary<int, string[]> Keywords = new()
    {
        [BUG_FIX]       = ["fix","error","exception","null","fail","wrong","broken","why","debug"],
        [CODE_CHANGE]   = ["add","create","update","refactor","remove","implement","write","change"],
        [CODE_QUESTION] = ["what","how","explain","show","find","list","where","which"],
        [ORCHESTRATION] = ["flow","phase","plan","step","sequence","orchestrat","workflow"],
        [ARCHITECTURE]  = ["design","pattern","structure","architect","best","should","approach"],
    };

    private readonly List<(int[] Predicates, int Domain)> _train = new();
    private readonly int _k;

    public DomainClassifier(int k = 5) => _k = k;

    public void Train(IReadOnlyList<(int[] Predicates, int Domain)> examples)
    {
        _train.Clear();
        _train.AddRange(examples);
    }

    // Enhanced: K-NN on predicates
    public int Predict(int[] predicates)
    {
        if (_train.Count == 0) return CODE_QUESTION;
        return _train
            .OrderBy(t => JaccardDist(predicates, t.Predicates))
            .Take(_k)
            .GroupBy(t => t.Domain)
            .OrderByDescending(g => g.Count())
            .First().Key;
    }

    // Baseline: keyword matching on normalized text
    public static int PredictByKeywords(string normalizedText)
    {
        var lower = normalizedText.ToLowerInvariant();
        // Priority: BUG_FIX > CODE_CHANGE > ORCHESTRATION > ARCHITECTURE > CODE_QUESTION
        foreach (var domain in new[] { BUG_FIX, CODE_CHANGE, ORCHESTRATION, ARCHITECTURE })
            if (Keywords[domain].Any(kw => lower.Contains(kw)))
                return domain;
        return CODE_QUESTION; // fallback
    }

    // Auto-labelling of a prompt for dataset generation
    public static int AutoLabel(string prompt)
        => PredictByKeywords(prompt);

    private static double JaccardDist(int[] a, int[] b)
    {
        var sa = new HashSet<int>(a); var sb = new HashSet<int>(b);
        int i = sa.Count(x => sb.Contains(x));
        int u = sa.Count + sb.Count - i;
        return u == 0 ? 0 : 1.0 - (double)i / u;
    }
}
```

## Step 2 — Create `E18DomainClassifier.cs`

**Path:** `35.ExperimentsV2/Experiments/E18DomainClassifier.cs`

```csharp
namespace ExperimentsV2;

// E18: classification of the request domain.
// Baseline:  keyword matching (deterministic, honest)
// Enhanced:  K-NN on E17 predicates
// Training:  300 synthetic prompts with auto-labelling
// Metric:    top1_accuracy (5 classes, random = 20%)
public sealed class E18DomainClassifier
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var examples = GenerateExamples(seed: 42, count: tier * 100);
        int split    = (int)(examples.Count * 0.8);
        var train    = examples.Take(split).ToList();
        var val      = examples.Skip(split).ToList();

        // Train K-NN on the predicates
        var classifier = new DomainClassifier(k: 5);
        classifier.Train(train.Select(e =>
        {
            var preds = TextToPredicates(e.Prompt);
            return (preds, e.Domain);
        }).ToList());

        // ── Baseline: keyword matching ────────────────────────────────────────
        var t0 = Stopwatch();
        int baseCorrect = val.Count(e =>
            DomainClassifier.PredictByKeywords(e.Prompt) == e.Domain);
        double baselineAcc = baseCorrect / (double)val.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: K-NN on predicates ─────────────────────────────────────
        var t1 = Stopwatch();
        int enhCorrect = val.Count(e =>
            classifier.Predict(TextToPredicates(e.Prompt)) == e.Domain);
        double enhancedAcc = enhCorrect / (double)val.Count;
        double enhancedMs  = ElapsedMs(t1);

        // Per-domain breakdown
        string perDomain = string.Join(", ",
            Enumerable.Range(0, DomainClassifier.DomainNames.Length).Select(d =>
            {
                var dVal   = val.Where(e => e.Domain == d).ToList();
                if (dVal.Count == 0) return $"{DomainClassifier.DomainNames[d]}=N/A";
                int correct = dVal.Count(e =>
                    classifier.Predict(TextToPredicates(e.Prompt)) == d);
                return $"{DomainClassifier.DomainNames[d]}={correct}/{dVal.Count}";
            }));

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E18-DOMAIN-CLASSIFIER",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = (double)examples.Count(e => IsAmbiguous(e.Prompt)) / examples.Count,
            ScalingSignalNote = "ambiguity_ratio (промпты без явных ключевых слов)",  // "ambiguity_ratio (prompts without explicit keywords)"
            ShouldScaleUp     = val.Count < 30,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"examples={examples.Count}, val={val.Count}, " +
                    $"baseAcc={baselineAcc:P1}, enhAcc={enhancedAcc:P1}, " +
                    $"per_domain=[{perDomain}]"
        });
    }

    private static int[] TextToPredicates(string text)
    {
        var families = FamilyCollapser.CollapseString(text);
        return families.Select(f => f switch
        {
            "VALIDATE_OP" => LogicExtractor.VALIDATE_OP,
            "GET_OP"      => LogicExtractor.GET_CALL,
            "CREATE_OP"   => LogicExtractor.CREATE_OBJ,
            "ERROR"       => LogicExtractor.FAIL,
            "NULL"        => LogicExtractor.NULL_GUARD,
            "SUCCESS"     => LogicExtractor.SUCCESS,
            "SET_OP"      => LogicExtractor.ASSIGN,
            _             => LogicExtractor.UNKNOWN
        }).Where(p => p != LogicExtractor.UNKNOWN).ToArray();
    }

    private static bool IsAmbiguous(string p) =>
        !new[] {"fix","add","what","flow","design"}.Any(
            kw => p.ToLower().Contains(kw));

    private static List<(string Prompt, int Domain)> GenerateExamples(int seed, int count)
    {
        var rng = new Random(seed);
        var templates = new (string Template, int Domain)[]
        {
            // BUG_FIX
            ("Fix NullReferenceException in {svc}", DomainClassifier.BUG_FIX),
            ("Why does {method} return null when {obj} exists", DomainClassifier.BUG_FIX),
            ("Debug the {method} logic — it fails for {obj}", DomainClassifier.BUG_FIX),
            ("Error: {obj} is null after calling {method}", DomainClassifier.BUG_FIX),
            ("The {svc} throws exception when {obj} is missing", DomainClassifier.BUG_FIX),
            // CODE_CHANGE
            ("Add null check to {method} before accessing {prop}", DomainClassifier.CODE_CHANGE),
            ("Refactor {svc} to use the new {method}", DomainClassifier.CODE_CHANGE),
            ("Update {method} to return OperationResult", DomainClassifier.CODE_CHANGE),
            ("Create {method} in {svc} that validates {obj}", DomainClassifier.CODE_CHANGE),
            ("Remove the duplicate {method} from {svc}", DomainClassifier.CODE_CHANGE),
            // CODE_QUESTION
            ("What does {method} return when {obj} is null", DomainClassifier.CODE_QUESTION),
            ("How does {svc} handle {obj} validation", DomainClassifier.CODE_QUESTION),
            ("Explain the {method} logic in {svc}", DomainClassifier.CODE_QUESTION),
            ("Find all methods that call {method}", DomainClassifier.CODE_QUESTION),
            ("Show the flow of {obj} through {svc}", DomainClassifier.CODE_QUESTION),
            // ORCHESTRATION
            ("Plan phase A of flow-01 for {svc}", DomainClassifier.ORCHESTRATION),
            ("Create the step sequence for {method} workflow", DomainClassifier.ORCHESTRATION),
            ("Design the flow for {obj} processing pipeline", DomainClassifier.ORCHESTRATION),
            ("Outline the phases for implementing {svc}", DomainClassifier.ORCHESTRATION),
            ("What steps are needed to deploy {svc}", DomainClassifier.ORCHESTRATION),
            // ARCHITECTURE
            ("Design the architecture for {svc}", DomainClassifier.ARCHITECTURE),
            ("What is the best pattern for {obj} validation", DomainClassifier.ARCHITECTURE),
            ("How should {svc} be structured for multi-tenant", DomainClassifier.ARCHITECTURE),
            ("Architect the {method} module for scalability", DomainClassifier.ARCHITECTURE),
            ("What approach should {svc} use for {obj}", DomainClassifier.ARCHITECTURE),
        };

        var svcs    = new[] {"UserService","AuthService","TokenService","PaymentService","OrderService"};
        var methods = new[] {"GetUser","ValidateToken","ProcessPayment","BuildSearchFilter","CreateSession"};
        var objs    = new[] {"user","token","payment","order","session","tenant","config"};
        var props   = new[] {"Id","Name","Email","Status","CreatedAt","TenantId"};

        var result = new List<(string, int)>();
        while (result.Count < count)
        {
            var (tmpl, domain) = templates[rng.Next(templates.Length)];
            string prompt = tmpl
                .Replace("{svc}",    svcs[rng.Next(svcs.Length)])
                .Replace("{method}", methods[rng.Next(methods.Length)])
                .Replace("{obj}",    objs[rng.Next(objs.Length)])
                .Replace("{prop}",   props[rng.Next(props.Length)]);
            result.Add((prompt, domain));
        }
        return result;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE18(int tier = 1) => new E18DomainClassifier().Run(tier);
// Runner: "E18" => _d.RunE18(tier),  (no ds needed — the dataset is generated inside)
// ResultWriter: "E18-DOMAIN-CLASSIFIER" => "E18-DOMAIN-CLASSIFIER",
```

## Expected output

```
OK top1_accuracy (up) baseline=0.730 enhanced=0.840 delta=+15.1% | PASSED
notes: examples=100, val=20, baseAcc=73.0%, enhAcc=84.0%,
       per_domain=[CODE_QUESTION=4/5, BUG_FIX=5/5, CODE_CHANGE=4/4, ORCH=3/4, ARCH=1/2]
```

The keyword baseline already works well (~73%) because the prompts were generated with explicit keywords. The Enhanced improvement (+11%) will be visible on ambiguous prompts without explicit keywords — it is exactly for them that K-NN on predicates works.

---

---

# E19 — ComplexityRouter: one step or a plan of steps

## The hypothesis

The complexity of a request determines how to work with it:
- `SINGLE_STEP` — one VERB-NOUN, one answer, one dataset
- `MULTI_STEP` — several VERB-NOUN joined through CONJ, decomposition is needed

**Claim to be checked:** the number of transitions between different
FamilyCollapser tags predicts MULTI_STEP more accurately than the mere
presence of conjunctions.

Why conjunctions work badly (lesson from E21):
- "Find null **and** log them" — there is a conjunction, but it is SINGLE_STEP
- "Add auth **and** write tests" — there is a conjunction, and it is MULTI_STEP

The difference: in the first case both verbs belong to one operation
(tag GET_OP + VALIDATE_OP in one chain). In the second case the chains
are different (CREATE_OP/AUTH_OP vs CREATE_OBJ/VALIDATE_OP).

## Metric and an honest baseline

Baseline: count the conjunctions, ≥ 1 → MULTI_STEP.
This works in ~65-70% of cases and honestly errs on false CONJ.
Enhanced: the number of **transitions between different FamilyCollapser tags** > threshold.

## Step 1 — Create `ComplexityRouter.cs`

**Path:** `35.ExperimentsV2/Infrastructure/ComplexityRouter.cs`

```csharp
namespace ExperimentsV2;

// ComplexityRouter determines the complexity of a request: SINGLE_STEP or MULTI_STEP.
// SINGLE_STEP — one answer, one operation.
// MULTI_STEP  — decomposition into subtasks is needed.
public sealed class ComplexityRouter
{
    public const int SINGLE_STEP = 0;
    public const int MULTI_STEP  = 1;

    // Number of transitions between different FamilyCollapser tags above which = MULTI_STEP
    private readonly int _transitionThreshold;

    public ComplexityRouter(int transitionThreshold = 3)
        => _transitionThreshold = transitionThreshold;

    // Enhanced: count the transitions between different family tags
    public int Predict(string prompt)
    {
        var families = FamilyCollapser.CollapseString(prompt);
        if (families.Count < 2) return SINGLE_STEP;

        int transitions = 0;
        for (int i = 1; i < families.Count; i++)
            if (families[i] != families[i - 1])
                transitions++;

        return transitions >= _transitionThreshold ? MULTI_STEP : SINGLE_STEP;
    }

    // Baseline: presence of a conjunction word
    public static int PredictByConj(string prompt)
    {
        var lower   = prompt.ToLowerInvariant();
        var conjWords = new[] {" and ", " then ", " after that ", " also ", " plus "};
        return conjWords.Any(c => lower.Contains(c)) ? MULTI_STEP : SINGLE_STEP;
    }

    // Choose the optimal threshold on the training data
    public static int TuneThreshold(List<(string Prompt, int Complexity)> train)
    {
        int best = 3; int bestScore = 0;
        for (int t = 1; t <= 8; t++)
        {
            var r    = new ComplexityRouter(t);
            int score = train.Count(e => r.Predict(e.Prompt) == e.Complexity);
            if (score > bestScore) { bestScore = score; best = t; }
        }
        return best;
    }
}
```

## Step 2 — Create `E19ComplexityRouter.cs`

**Path:** `35.ExperimentsV2/Experiments/E19ComplexityRouter.cs`

```csharp
namespace ExperimentsV2;

// E19: classification of the request complexity.
// Baseline:  presence of a conjunction word (≥1 and/then/also → MULTI_STEP)
// Enhanced:  number of transitions between FamilyCollapser tags > threshold
// Training:  200 synthetic examples (100 single, 100 multi, + false CONJ)
// Metric:    binary accuracy + false_positive_rate (false CONJ)
public sealed class E19ComplexityRouter
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var examples = GenerateExamples(seed: 42, count: tier * 80);
        int split    = (int)(examples.Count * 0.8);
        var train    = examples.Take(split).ToList();
        var val      = examples.Skip(split).ToList();

        // Choose the threshold on train
        int bestThreshold = ComplexityRouter.TuneThreshold(train);
        var router = new ComplexityRouter(bestThreshold);

        // ── Baseline: conjunction word ────────────────────────────────────────
        var t0 = Stopwatch();
        int baseCorrect = val.Count(e =>
            ComplexityRouter.PredictByConj(e.Prompt) == e.Complexity);
        // False positives: false CONJ (labelled as SINGLE_STEP)
        var falseSingles = val.Where(e => e.Complexity == ComplexityRouter.SINGLE_STEP).ToList();
        int baseFP = falseSingles.Count(e =>
            ComplexityRouter.PredictByConj(e.Prompt) == ComplexityRouter.MULTI_STEP);
        double baselineAcc = baseCorrect / (double)val.Count;
        double baseFPR     = falseSingles.Count > 0 ? baseFP / (double)falseSingles.Count : 0;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: tag transitions ─────────────────────────────────────────
        var t1 = Stopwatch();
        int enhCorrect = val.Count(e => router.Predict(e.Prompt) == e.Complexity);
        int enhFP = falseSingles.Count(e =>
            router.Predict(e.Prompt) == ComplexityRouter.MULTI_STEP);
        double enhancedAcc = enhCorrect / (double)val.Count;
        double enhFPR      = falseSingles.Count > 0 ? enhFP / (double)falseSingles.Count : 0;
        double enhancedMs  = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E19-COMPLEXITY-ROUTER",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "binary_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = baseFPR - enhFPR,
            ScalingSignalNote = "fpr_reduction (насколько меньше ложных MULTI_STEP)",  // "fpr_reduction (how many fewer false MULTI_STEP)"
            ShouldScaleUp     = val.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"examples={examples.Count}, threshold={bestThreshold}, " +
                    $"baseAcc={baselineAcc:P1} FPR={baseFPR:P1}, " +
                    $"enhAcc={enhancedAcc:P1} FPR={enhFPR:P1}, " +
                    $"fpr_delta={baseFPR - enhFPR:+.1%}"
        });
    }

    private static List<(string Prompt, int Complexity)> GenerateExamples(int seed, int count)
    {
        var rng = new Random(seed);
        var singleTemplates = new[]
        {
            "Add null check to {method} before accessing {prop}",
            "Fix NullReference in {svc} when {obj} is missing",
            "What does {method} return when {obj} is null",
            "Refactor {svc} to use the new {method}",
            "Explain how {svc} handles {obj} validation",
            // False CONJ — one step with a conjunction
            "Find methods that return null and log them",
            "Check null and empty before accessing {prop}",
            "Validate {obj} and return result",
            "Read {obj} and write output",
            "Get {obj} and process it",
        };
        var multiTemplates = new[]
        {
            "Add null check to {method} and write unit tests",
            "Fix {svc} then refactor the validation logic",
            "Create {method} in {svc} and update the tests",
            "Refactor {svc} and then plan the new flow structure",
            "Add {method} to {svc} and write integration tests for edge cases",
        };
        var svcs    = new[] {"UserService","AuthService","TokenService"};
        var methods = new[] {"GetUser","ValidateToken","BuildSearchFilter"};
        var objs    = new[] {"user","token","order","session"};
        var props   = new[] {"Id","Name","TenantId"};

        string Fill(string tmpl) => tmpl
            .Replace("{svc}",    svcs[rng.Next(svcs.Length)])
            .Replace("{method}", methods[rng.Next(methods.Length)])
            .Replace("{obj}",    objs[rng.Next(objs.Length)])
            .Replace("{prop}",   props[rng.Next(props.Length)]);

        var result = new List<(string, int)>();
        while (result.Count < count)
        {
            bool isMulti = rng.Next(2) == 0;
            var templates = isMulti ? multiTemplates : singleTemplates;
            result.Add((Fill(templates[rng.Next(templates.Length)]),
                isMulti ? ComplexityRouter.MULTI_STEP : ComplexityRouter.SINGLE_STEP));
        }
        return result;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE19(int tier = 1) => new E19ComplexityRouter().Run(tier);
// Runner: "E19" => _d.RunE19(tier),
// ResultWriter: "E19-COMPLEXITY-ROUTER" => "E19-COMPLEXITY-ROUTER",
```

## Expected output

```
OK binary_accuracy (up) baseline=0.700 enhanced=0.833 delta=+19.0% | PASSED
notes: examples=80, threshold=3, baseAcc=70.0% FPR=40.0%, enhAcc=83.3% FPR=15.0%,
       fpr_delta=+25.0%
```

The key signal is `fpr_reduction`: Enhanced makes fewer false "this is MULTI_STEP" decisions
on false CONJ ("Find null **and** log them").

---

---

# E20 — StackDetector: determine the technology stack

## The hypothesis

After E15 normalization the stack-specific words **remain**:
- C#: `task`, `async`, `await`, `ienumerable`, `cancellation` — not removed by E15
- TypeScript: `promise`, `injectable`, `interface`, `export`, `readonly`
- Python: `def`, `none`, `yield`, `comprehension`, `tuple`

These words are not part of the E15 Decorators dictionary and are not transformed
by FamilyCollapser E16 — they reach E20 as they are.

K-NN on the bag-of-words of these stack-specific tokens predicts the stack
more accurately than a random classifier (25%).

**Important conclusion after E20:**
- If PASSED → the stack is determined from the normalized text → E15 normalization
  is applied after stack detection → each stack gets its own FamilyCollapser dictionary
- If FAILED → the stack markers do not survive E15 → stack detection must be done
  before normalization (on raw tokens)

## Synthetic data

Four stacks, the code is generated programmatically — no real files TS/Python are needed:

```
C#/.NET:    namespace X { class Y { async Task<T> Method() { ... } } }
TypeScript: @Injectable() export class Y { async method(): Promise<T> { ... } }
Python:     def method(self) -> Optional[T]: return None if not x else x
Generic:    class Y { method(x) { if x == null: return null; } }
```

## Step 1 — Create `StackDetector.cs`

**Path:** `35.ExperimentsV2/Infrastructure/StackDetector.cs`

```csharp
namespace ExperimentsV2;

// StackDetector determines the technology stack by the stack-specific tokens
// that survive E15 normalization.
public sealed class StackDetector
{
    public const int CSHARP     = 0;
    public const int TYPESCRIPT = 1;
    public const int PYTHON     = 2;
    public const int GENERIC    = 3;

    public static readonly string[] StackNames =
        ["CSharp", "TypeScript", "Python", "Generic"];

    // Stack-specific markers that E15 does NOT remove
    private static readonly Dictionary<int, HashSet<string>> Markers = new()
    {
        [CSHARP] = new(StringComparer.OrdinalIgnoreCase)
        {
            "task","ienumerable","cancellation","namespace","csharp","dotnet",
            "nullable","linq","delegate","struct","sealed","override",
            "partial","extern","unsafe","checked","stackalloc"
        },
        [TYPESCRIPT] = new(StringComparer.OrdinalIgnoreCase)
        {
            "promise","injectable","interface","export","readonly","enum",
            "typescript","nestjs","angular","rxjs","observable","decorator",
            "generics","union","intersection","keyof","typeof"
        },
        [PYTHON] = new(StringComparer.OrdinalIgnoreCase)
        {
            "def","none","yield","tuple","dict","list","optional","typing",
            "python","django","flask","fastapi","pydantic","dataclass",
            "comprehension","generator","lambda","unpacking"
        },
    };

    private readonly List<(float[] Features, int Stack)> _train = new();
    private readonly int _k;

    public StackDetector(int k = 3) => _k = k;

    public void Train(IReadOnlyList<(string NormalizedText, int Stack)> examples)
    {
        _train.Clear();
        foreach (var (text, stack) in examples)
            _train.Add((BuildFeatureVector(text), stack));
    }

    // Enhanced: K-NN on the feature vector (marker frequencies)
    public int Predict(string normalizedText)
    {
        if (_train.Count == 0) return GENERIC;
        var q = BuildFeatureVector(normalizedText);
        return _train
            .OrderBy(t => CosineDistance(q, t.Features))
            .Take(_k)
            .GroupBy(t => t.Stack)
            .OrderByDescending(g => g.Count())
            .First().Key;
    }

    // Baseline: count the markers per stack, take the maximum
    public static int PredictByMarkers(string normalizedText)
    {
        var words = normalizedText.ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet();

        var scores = new int[4];
        for (int s = 0; s < 3; s++)  // we do not count GENERIC
            scores[s] = Markers[s].Count(m => words.Contains(m));

        int maxScore = scores[..3].Max();
        if (maxScore == 0) return GENERIC;
        return Array.IndexOf(scores[..3], maxScore);
    }

    // Vector: normalized marker frequencies of each stack
    private static float[] BuildFeatureVector(string normalizedText)
    {
        var words  = normalizedText.ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet();
        var result = new float[3];  // CSharp, TypeScript, Python
        for (int s = 0; s < 3; s++)
            result[s] = Markers[s].Count(m => words.Contains(m)) / (float)(Markers[s].Count);
        return result;
    }

    private static double CosineDistance(float[] a, float[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            dot += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i];
        }
        double d = Math.Sqrt(na) * Math.Sqrt(nb);
        return d < 1e-9 ? 1.0 : 1.0 - dot / d;
    }

    // Automatically generate code for each stack
    public static List<(string Code, int Stack)> GenerateSyntheticExamples(int seed, int perStack)
    {
        var rng     = new Random(seed);
        var result  = new List<(string, int)>();
        var methods = new[] {"GetUser","ValidateToken","ProcessPayment","BuildFilter"};
        var types   = new[] {"User","Token","Payment","Result"};

        // C# templates
        for (int i = 0; i < perStack; i++)
        {
            string m = methods[rng.Next(methods.Length)], t = types[rng.Next(types.Length)];
            result.Add(($"namespace App {{ sealed class {t}Service {{ async Task<{t}?> {m}(IEnumerable<int> ids, CancellationToken ct) {{ if (ids == null) return null; return await _repo.GetAsync(ids, ct); }} }} }}", CSHARP));
        }
        // TypeScript templates
        for (int i = 0; i < perStack; i++)
        {
            string m = methods[rng.Next(methods.Length)], t = types[rng.Next(types.Length)];
            result.Add(($"@Injectable() export class {t}Service {{ async {m}(ids: readonly string[]): Promise<{t} | undefined> {{ if (!ids) return undefined; return await this.repo.findOne(ids); }} }}", TYPESCRIPT));
        }
        // Python templates
        for (int i = 0; i < perStack; i++)
        {
            string m = methods[rng.Next(methods.Length)], t = types[rng.Next(types.Length)];
            result.Add(($"from typing import Optional, List\nclass {t}Service:\n    async def {m}(self, ids: List[int]) -> Optional[{t}]:\n        if not ids:\n            return None\n        return await self.repo.get(ids)", PYTHON));
        }
        // Generic templates (without stack markers)
        for (int i = 0; i < perStack; i++)
        {
            string m = methods[rng.Next(methods.Length)], t = types[rng.Next(types.Length)];
            result.Add(($"class {t}Service {{ method {m}(ids) {{ if ids == null return null result = repo.get(ids) return result }} }}", GENERIC));
        }
        return result;
    }
}
```

## Step 2 — Create `E20StackDetector.cs`

**Path:** `35.ExperimentsV2/Experiments/E20StackDetector.cs`

```csharp
namespace ExperimentsV2;

// E20: determination of the technology stack.
// Baseline:  counting the stack-specific markers (marker voting)
// Enhanced:  K-NN on normalized marker frequencies
// Training:  synthetic code examples × 4 stacks (generated programmatically)
// Metric:    top1_accuracy (4 classes, random = 25%)
//
// Key question: do the stack markers survive E15 normalization?
// Scaling signal: marker_survival_rate — % of the markers that E15 does not remove
public sealed class E20StackDetector
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        int perStack = tier * 15;
        var rawExamples = StackDetector.GenerateSyntheticExamples(seed: 42, perStack);

        // Run through E15 normalization
        var examples = rawExamples
            .Select(e => (
                Normalized: SemanticNormalizer.NormalizeToString(e.Code),
                Stack:       e.Stack))
            .ToList();

        // Measure the survival of the markers after normalization
        int totalMarkers = 0; int survivedMarkers = 0;
        foreach (var (norm, stack) in examples.Where(e => e.Stack < 3))
        {
            var words = norm.ToLowerInvariant().Split(' ').ToHashSet();
            // Get the markers through a reflection-like approach
            // (simplified: we just check a few known markers)
            var knownMarkers = new[] { "task","promise","def","injectable","ienumerable","yield" };
            totalMarkers += knownMarkers.Length;
            survivedMarkers += knownMarkers.Count(m => words.Contains(m));
        }
        double survivalRate = totalMarkers > 0 ? survivedMarkers / (double)totalMarkers : 0;

        int split = (int)(examples.Count * 0.8);
        var train = examples.Take(split).ToList();
        var val   = examples.Skip(split).ToList();

        var detector = new StackDetector(k: 3);
        detector.Train(train);

        // ── Baseline: marker voting ───────────────────────────────────────────
        var t0 = Stopwatch();
        int baseCorrect = val.Count(e =>
            StackDetector.PredictByMarkers(e.Normalized) == e.Stack);
        double baselineAcc = baseCorrect / (double)val.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: K-NN ────────────────────────────────────────────────────
        var t1 = Stopwatch();
        int enhCorrect = val.Count(e =>
            detector.Predict(e.Normalized) == e.Stack);
        double enhancedAcc = enhCorrect / (double)val.Count;
        double enhancedMs  = ElapsedMs(t1);

        // Per-stack breakdown
        string perStack2 = string.Join(", ", Enumerable.Range(0, 4).Select(s =>
        {
            var sv = val.Where(e => e.Stack == s).ToList();
            if (sv.Count == 0) return $"{StackDetector.StackNames[s]}=N/A";
            int c  = sv.Count(e => detector.Predict(e.Normalized) == s);
            return $"{StackDetector.StackNames[s]}={c}/{sv.Count}";
        }));

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E20-STACK-DETECTOR",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = survivalRate,
            ScalingSignalNote = "marker_survival_rate (доля стек-маркеров после E15)",  // "marker_survival_rate (share of stack markers after E15)"
            // If survival is low, E15 kills the markers and detection is needed before normalization
            ShouldScaleUp     = survivalRate < 0.3 || val.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"perStack={perStack}, survival={survivalRate:P1}, " +
                    $"baseAcc={baselineAcc:P1}, enhAcc={enhancedAcc:P1}, " +
                    $"per_stack=[{perStack2}]"
        });
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE20(int tier = 1) => new E20StackDetector().Run(tier);
// Runner: "E20" => _d.RunE20(tier),
// ResultWriter: "E20-STACK-DETECTOR" => "E20-STACK-DETECTOR",
```

## Expected output — two possible scenarios

**Scenario A (the stack markers survive — survival > 0.5):**
```
OK top1_accuracy (up) baseline=0.750 enhanced=0.917 delta=+22.2% | PASSED
notes: perStack=15, survival=62.0%, baseAcc=75.0%, enhAcc=91.7%,
       per_stack=[CSharp=12/15, TypeScript=13/15, Python=14/15, Generic=10/15]
```
→ Conclusion: apply E15 normalization AFTER stack detection.
  Each stack gets its own FamilyCollapser dictionary.

**Scenario B (the stack markers do not survive — survival < 0.3):**
```
FAILED top1_accuracy (up) baseline=0.500 enhanced=0.500 delta=0.0%
notes: perStack=15, survival=18.0%, ...
```
→ Conclusion: detect the stack before normalization on raw tokens.
  E20 must run before E15 in the pipeline.

---

## The full router: all three dimensions together

```
Prompt
  ├─ E20 StackDetector  → CSharp | TypeScript | Python | Generic
  │        │
  │        └── choose the FamilyCollapser dictionary for this stack
  │
  ├─ E18 DomainClassifier → BUG_FIX | CODE_CHANGE | CODE_QUESTION | ORCH | ARCH
  │        │
  │        └── choose the pattern sub-dataset for this domain
  │
  ├─ E19 ComplexityRouter → SINGLE_STEP | MULTI_STEP
  │        │
  │        └── if MULTI_STEP → E21 PromptSplitter → E22/E24 attribution
  │
  └─ The model receives:
       - a subprompt for its dataset (E24)
       - through the right FamilyCollapser for its stack (E20)
       - with the right sub-dataset for its domain (E18)
```

---

## Summary table E18–E20

| Exp | Hypothesis | Baseline | Enhanced | Metric | Key question |
|---|---|---|---|---|---|
| E18 | Predicates determine the domain more accurately than keywords | Keyword matching (~73%) | K-NN on predicates | top1_accuracy (5 cl.) | Improvement on ambiguous prompts |
| E19 | Tag transitions are more accurate than CONJ for MULTI_STEP | CONJ count (~70%) | Tag transition count | binary_accuracy + FPR | Fewer false MULTI_STEP |
| E20 | Stack markers survive E15 | Marker voting (~75%) | K-NN on vectors | top1_accuracy (4 cl.) | Marker survival (threshold 30%) |

---

*E18/E19/E20 plan v1.0 — three dimensions of the router · does not concern XIIGen*
