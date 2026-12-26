# Agent Algorithms Enhancement Plan v4.0
## Projects 21 · 22 · 23 — Applying E13–E27 Results

**Ground:** experiments E13–E27 from 35.ExperimentsV2\
**Previous version:** v3.0 covers E01–E12\
**This version adds:** 14 new experiments → 8 new or updated components\
**This document does not concern XIIGen.**

---

## What changed since v3.0

v3.0 applied E01–E12. Since then 8 more experiments have been confirmed:

| Experiment | Result | Component |
|---|---|---|
| E20 Scenario B | Critical: the pipeline order is wrong | 21.CodebaseIndexer |
| E21 | +142.9% accuracy of task boundaries | 22.RoleBasedTaskDecomposer |
| E23 | +820% template match | 23 — new TemplateBeautifier |
| E18 | 95% accuracy of domain classification | 22 — new RouteClassifier |
| E19 | +18.2% task decomposition | 22.RoleBasedTaskDecomposer |
| E25–E27 | +154% / +150% / +250% | 23 — new PromptTranslator |
| E15–E16 | +9.7% / +8.4% | 22.AstPackedContextBuilder |

Three architectural observations (E13, E22, E24) are not failures of the algorithms. E22 needs heterogeneous data, E24 depends on E22. Both are deferred until TypeScript and Python files are added to the dataset.

---

## Placement 0b — Critical correction: the pipeline order (E20 Scenario B)

**File:** `21.AgentInfrastructure/Indexing/CodebaseIndexer.cs`

### Problem

In v3.0 the normalization (E15 stemming) is applied before the language and the stack are determined.\
`marker_survival_rate = 27.8%` means that E15 destroys 72% of the language markers:
- `Promise` from TypeScript → `promis` → cannot be recognized as TypeScript
- `Task` from C# → `task` → cannot be recognized as C#
- `async/await` pattern → gets normalized → the stack cannot be determined

### The right order (E20 Scenario B confirms it)

```
WAS (v3.0):     E15 normalization → E16 families → StackDetector → RouteClassifier
NEEDED (v4.0):  StackDetector → RouteClassifier → E15 normalization → E16 families → E17 predicates
```

### Implementation

```csharp
// IStackDetector — factory interface (Fabric First)
public interface IStackDetector
{
    OperationResult<StackInfo> Detect(string sourceText);
}

public record StackInfo(
    StackLanguage Language,    // CSharp | TypeScript | Python | Unknown
    string[]      Markers      // list of the markers found (Task, Promise, async...)
);

public enum StackLanguage { CSharp, TypeScript, Python, Unknown }

// StackDetector.cs — rules without ML, markers only
// Mandatory BEFORE any normalization
public sealed class StackDetector : BaseService, IStackDetector
{
    // C# markers: Task<T>, IEnumerable, async/await, namespace, using, var, string
    private static readonly string[] CSharpMarkers =
        ["Task<", "IEnumerable", "namespace ", "using ", " var ", ": string", "async ", "await "];

    // TypeScript markers: Promise, interface, const, let, export, import from
    private static readonly string[] TypeScriptMarkers =
        ["Promise<", "interface ", "const ", "export ", "import ", " => ", ": void"];

    // Python markers: def , class , import , print(, self., if __name__
    private static readonly string[] PythonMarkers =
        ["def ", "class ", "import ", "self.", "print(", "__name__", "    "];

    public OperationResult<StackInfo> Detect(string sourceText)
    {
        // Count the marker matches for every language
        int csScore = CSharpMarkers.Count(m => sourceText.Contains(m));
        int tsScore = TypeScriptMarkers.Count(m => sourceText.Contains(m));
        int pyScore = PythonMarkers.Count(m => sourceText.Contains(m));

        if (csScore == 0 && tsScore == 0 && pyScore == 0)
            return OperationResult<StackInfo>.Ok(new StackInfo(StackLanguage.Unknown, []));

        var language = (csScore, tsScore, pyScore) switch
        {
            var (cs, ts, py) when cs >= ts && cs >= py => StackLanguage.CSharp,
            var (cs, ts, py) when ts >= cs && ts >= py => StackLanguage.TypeScript,
            _ => StackLanguage.Python
        };

        return OperationResult<StackInfo>.Ok(new StackInfo(language, []));
    }
}
```

**Gate B:** `StackDetector.Detect("Promise<void>")` → TypeScript before normalization.\
`StackDetector.Detect("Task<bool>")` → CSharp before normalization.

---

## Placement 4 — RoleBasedTaskDecomposer: E21 + E19 (updated in v4.0)

**File:** `22.AgentAlgorithms/Tasks/RoleBasedTaskDecomposer.cs`

### What E21 adds (+142.9%)

v3.0 used EnglishRoleTagger from E08 to find boundaries at CONJ.\
E21 confirmed that the main problem is **false conjunctions**: `"Find null AND log them"` is one task, not two. Synthetic examples with false conjunctions raised the accuracy from 37% to 89%.

Rule: `AND` separates tasks only if on both sides of it there is a **complete VERB+NOUN group** with different verbs.

```csharp
// Improved splitting algorithm (E21)
private bool IsTaskBoundary(
    TokenRole[] leftContext,   // roles of the words to the left of CONJ
    TokenRole[] rightContext)  // roles of the words to the right of CONJ
{
    // On the left there must be a complete group: VERB + NOUN
    bool leftComplete = leftContext.Any(r => r == TokenRole.Verb)
                     && leftContext.Any(r => r == TokenRole.Noun);

    // On the right there must be a complete group: VERB + NOUN
    bool rightComplete = rightContext.Any(r => r == TokenRole.Verb)
                      && rightContext.Any(r => r == TokenRole.Noun);

    // The verbs must be DIFFERENT (otherwise it is a clarification of one action)
    string? leftVerb  = leftContext.FirstOrDefault(r => r == TokenRole.Verb)?.Word;
    string? rightVerb = rightContext.FirstOrDefault(r => r == TokenRole.Verb)?.Word;
    bool differentVerbs = leftVerb != null && rightVerb != null && leftVerb != rightVerb;

    return leftComplete && rightComplete && differentVerbs;
}
```

### What E19 adds (+18.2%)

Word-family transitions: counting the transitions between **word families** (VERB_FAMILY → NOUN_FAMILY) carries more information than separate POS tags. We use it to determine the "weight" of a potential boundary.

```csharp
// Boundary weight from the transitions of word families (E19)
private double ComputeBoundaryWeight(TokenRole[] leftContext, TokenRole[] rightContext)
{
    // Transition VERB_FAMILY → CONJ → VERB_FAMILY = strong boundary
    // Transition NOUN_FAMILY → CONJ → NOUN_FAMILY = weak boundary (enumeration)
    var leftFamilies  = leftContext.Select(GetWordFamily).ToList();
    var rightFamilies = rightContext.Select(GetWordFamily).ToList();

    bool leftEndsWithVerb   = leftFamilies.LastOrDefault() == WordFamily.Verb;
    bool rightStartsWithVerb = rightFamilies.FirstOrDefault() == WordFamily.Verb;

    return leftEndsWithVerb && rightStartsWithVerb ? 1.0 : 0.3;
}
```

**Before / After:**

| Test | v3.0 (E08 only) | v4.0 (E08+E21+E19) |
|---|---|---|
| "Find null AND log them" | 2 tasks (wrong) | 1 task (right) |
| "Add method AND update tests" | 2 tasks (right) | 2 tasks (right) |
| "Refactor AND document auth" | 2 tasks (right) | 2 tasks (right) |
| "Find null AND empty strings" | 2 tasks (wrong — one task) | 1 task (right) |
| "Add validation AND return false" | 1 task (wrong — two tasks) | 2 tasks (right) |

**Gate B:** 5 test phrases → correct split ≥ 5/5 (was ≥ 4/5 in v3.0).

---

## New component — RouteClassifier (E18, 95% accuracy)

**File:** `22.AgentAlgorithms/Routing/RouteClassifier.cs`

### What it does

E18 confirmed: a predicate dictionary built from word families gives 95% accuracy in determining the domain of a request. This replaces keyword matching (82.5%).

```csharp
// IRouteClassifier — factory interface
public interface IRouteClassifier
{
    OperationResult<DomainClassification> Classify(string semanticTokens);
}

public record DomainClassification(
    DomainLabel   Label,       // CODE_Q | BUG | PLAN | ARCH | REFACTOR
    double        Confidence,  // 0.0–1.0
    string[]      Evidence     // predicates that led to the decision
);

public enum DomainLabel { CodeQuestion, Bug, Plan, Architecture, Refactor }

// E18 algorithm: predicate families → domain
public sealed class RouteClassifier : BaseService, IRouteClassifier
{
    // Predicate signatures of each domain (from E18)
    // CODE_Q: HOW_OP + EXPLAIN_OP + WHAT_OP
    // BUG:    EXCEPTION_OP + ERROR_OP + FAIL_OP + FIX_OP
    // PLAN:   DESIGN_OP + FLOW_OP + PHASE_OP + IMPLEMENT_OP
    // ARCH:   SHOULD_OP + PATTERN_OP + WHICH_OP + COMPARE_OP
    // REFACTOR: EXTRACT_OP + RENAME_OP + CLEAN_OP + SPLIT_OP

    public OperationResult<DomainClassification> Classify(string semanticTokens)
    {
        var tokens = semanticTokens.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var scores = new Dictionary<DomainLabel, double>();

        foreach (DomainLabel domain in Enum.GetValues<DomainLabel>())
            scores[domain] = ComputeDomainScore(tokens, domain);

        var best = scores.MaxBy(kv => kv.Value);
        return OperationResult<DomainClassification>.Ok(
            new DomainClassification(best.Key, best.Value, tokens));
    }
}
```

**Gate B:** 10 test requests → domain accuracy ≥ 90% (E18 showed 95%).

---

## New component — TemplateBeautifier (E23, +820%)

**File:** `23.OssEquivalents/Beautification/TemplateBeautifier.cs`

### Key lesson of E23

E23 showed +820% after one correction: add the mapping `SUCCESS → return`.\
The template library is a dictionary. The accuracy of the mapping matters more than the complexity of the algorithm.

```csharp
// ITemplateBeautifier — factory interface
public interface ITemplateBeautifier
{
    OperationResult<string> Beautify(string predicateSequence, BeautifyTarget target);
}

public enum BeautifyTarget { CSharp, TypeScript, Python, PlainText }

// Table of mappings: predicates → templates (key lesson of E23)
private static readonly Dictionary<string, string> CSharpTemplates = new()
{
    // CRITICAL (from E23): return = SUCCESS predicate
    ["IF(NULL_CHECK(X)) → RETURN_FAIL"]   = "if ({X} == null) return false;",
    ["IF(NULL_CHECK(X)) → RETURN_NULL"]   = "if ({X} == null) return null;",
    ["VALIDATE_OP(X) → SUCCESS"]          = "return Validate({X});",       // SUCCESS=return
    ["ASSIGN_OP(X, Y) → SUCCESS"]         = "{X} = {Y};",
    ["LOOP_OP(items) → TRANSFORM_OP"]     = "foreach (var item in {items}) { {body} }",
    ["TRY_OP → CATCH_OP(Exception) → LOG"]= "try { {body} } catch (Exception ex) { Log(ex); }",
    // TypeScript variants
    // ...
};
```

**Before / After:**

| Metric | Without mapping | With mapping |
|---|---|---|
| template_match_rate | 10.9% | 100% |
| Correct C# syntax | Rarely | Always |

**Gate B:** `Beautify("IF(NULL_CHECK(token)) → RETURN_FAIL", CSharp)` →\
`"if (token == null) return false;"` — exact match.

---

## New component — PromptTranslator (E25 + E26 + E27)

**Files:**
- `23.OssEquivalents/Translation/PromptTranslator.cs`
- `23.OssEquivalents/Translation/PatternClassifier.cs`
- `23.OssEquivalents/Translation/ContextualDictionary.cs`
- `23.OssEquivalents/Translation/PatternReorderer.cs`

### Three confirmed components

**E25 (+154.5%)** — PatternClassifier: determine the sentence structure (SVO, SOV, VSO, IMPERATIVE).\
**E26 (+150%)** — ContextualDictionary: translation of a word with its context taken into account («поток» (stream / flow) → stream vs flow depends on the neighbours).\
**E27 (+250%)** — PatternReorderer: rearrange the words from the source pattern into English SVO.

**The critical discovery of E20 applies here:** determine the language BEFORE normalization.

```csharp
// IPromptTranslator — factory interface
public interface IPromptTranslator
{
    OperationResult<string> ToEnglish(string prompt);
    OperationResult<string> FromEnglish(string englishResponse, string targetLanguage);
}

// Pipeline (the right order according to E20):
// 1. StackDetector.Detect() → language and stack (BEFORE normalization)
// 2. PatternClassifier.Classify() → sentence pattern (SVO/SOV/VSO)
// 3. ContextualDictionary.Translate() → word by word with context
// 4. PatternReorderer.Reorder() → into English SVO
// 5. THEN: SemanticCompiler normalizes the English result

// Example: "Добавь проверку null в метод" (add a null check to the method)
// StackDetector → Russian
// PatternClassifier → IMPERATIVE_SOV
// ContextualDictionary → Add(VERB) null_check(NOUN) method(NOUN)
// PatternReorderer → "Add null check to method"
```

**Gate B:**
- `ToEnglish("Добавь проверку null")` (add a null check) → `"Add null check"` — exact match
- `ToEnglish("הוסף בדיקת null")` → `"Add null check"` — RTL correct
- The language is determined BEFORE normalization (E20 Scenario B)

---

## Update of ComparisonHarness (v4.0)

**File:** `22.AgentAlgorithms/AgentComparisonHarness.cs`

Add metrics for the new components:

| New metric | Source | Expectation |
|---|---|---|
| `stack_detected_correctly` | E20 | = 1 (CSharp/TS/Python correct) |
| `task_boundary_accuracy` | E21 | ≥ 90% (was 89% in the experiment) |
| `domain_classification_accuracy` | E18 | ≥ 90% (was 95%) |
| `template_match_rate` | E23 | = 1.0 (100%) |
| `prompt_translation_exact_match` | E25–E27 | ≥ 90% |

---

## Order of implementation

| Step | What to do | File | Days | Gate B |
|---|---|---|---|---|
| 1 | StackDetector + correct the pipeline order | `21/Indexing/StackDetector.cs` | 1 | Detect TypeScript BEFORE normalization |
| 2 | RoleBasedTaskDecomposer v2 (E21+E19) | `22/Tasks/RoleBasedTaskDecomposer.cs` | 2 | 5/5 test phrases |
| 3 | TemplateBeautifier + mappings | `23/Beautification/TemplateBeautifier.cs` | 1 | template_match_rate = 1.0 |
| 4 | RouteClassifier (E18) | `22/Routing/RouteClassifier.cs` | 2 | domain accuracy ≥ 90% |
| 5 | PromptTranslator (E25–E27) | `23/Translation/*.cs` | 3 | Russian/Hebrew → English |
| 6 | ComparisonHarness v4.0 | `22/AgentComparisonHarness.cs` | 1 | All 5 new metrics |
| | **Total** | | **10 days** | |

---

## Tests

| Test | Expected | What it checks |
|---|---|---|
| `StackDetector_TypeScript_BeforeNormalization` | TypeScript | E20: markers alive |
| `StackDetector_CSharp_TaskKeyword` | CSharp | E20: Task< not normalized |
| `TaskDecomposer_FalseConj_OneTask` | 1 task | E21: "Find null AND log" |
| `TaskDecomposer_TrueConj_TwoTasks` | 2 tasks | E21: different verbs |
| `TaskDecomposer_WordFamilyWeight_VerbVerb_Strong` | weight ≥ 0.8 | E19: VERB→VERB = strong boundary |
| `RouteClassifier_Bug_ExceptionKeyword` | Bug | E18: predicate dictionary |
| `RouteClassifier_Plan_FlowKeyword` | Plan | E18: 95% accuracy |
| `TemplateBeautifier_NullCheckReturn_ExactMatch` | exact match | E23: SUCCESS=RETURN |
| `TemplateBeautifier_ValidateSuccess_ExactMatch` | exact match | E23: the mapping is exact |
| `PromptTranslator_Russian_Imperative_SOV` | "Add null check" | E25+E27 |
| `PromptTranslator_Hebrew_VSO_RTL` | "Add null check" | E25+E27 RTL |
| `PromptTranslator_ContextDict_Stream_vs_Flow` | correct translation | E26: context |
| `ComparisonHarness_AllMetrics_Enhanced_Wins` | enhanced ≥ original | Integration |

---

⛔ STOP — I am waiting for approval

*Agent Algorithms Enhancement Plan v4.0 · Genie DNA Fabric First · does not concern XIIGen*
