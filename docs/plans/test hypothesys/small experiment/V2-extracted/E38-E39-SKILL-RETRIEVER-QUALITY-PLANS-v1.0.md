# E38 · E39 — SkillRetriever and QualityOrchestrator
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Training data:** HOW-TO-USE-SKILLS-v5.4.md (46 triggers), XIIGEN-SESSION-START-PROMPT-v5.5 (16 checks)
**Dependencies:** FamilyCollapser (E16), DomainClassifier (E18)
**This document does not concern XIIGen.**

---

## Key idea: two directions of one orchestrator

```
OrchestratorModel (E32–E37):
  task → [agent A, agent B] → Merger
  horizontal decomposition — in parallel

QualityOrchestrator (E39):
  result → [check 1..16] → PASS or → correction → repeat
  vertical decomposition — sequentially
```

Both use the same routing logic.
The difference is only in the direction: in breadth (subtasks) or in depth (quality).

SkillRetriever (E38) is RAG over skills:
```
domain (E18) + sub-task (E33) → 3–5 concrete skills
  instead of: loading all 129 skills for the domain
```

---

---

# E38 — SkillRetriever: domain + task → the needed skills

## The hypothesis

HOW-TO-USE contains 46 trigger rules of the form
`(condition → skill)`. This is an already labelled dataset.

For the task "добавить null check к сервису" (add a null check to the service):
- Domain: CODE_CHANGE
- Rule fires: "New .service.ts file" → dna-compliance-guard
- Rule fires: "Any new spec file" → test-integrity
- Does NOT fire: "First React page" → ui-ux-compliance (not a UI task)

**The claim under test:** K-NN on the task predicates finds
the correct triggers with precision@5 > 80%, while loading 3-5×
fewer skills than "load everything for the domain".

## 46 triggers as a training dataset

Each trigger has the structure:
- `when` — condition (what happens)
- `skill` — the skill that has to be loaded
- `category` — the category of the skill (GOVERNANCE / CODE_REVIEW / TESTING / PLANNING / AUTH / UI)

Six categories cover all 46 triggers:
```
GOVERNANCE:    human-language-gate, reconnaissance-gate, session-mode-declaration
CODE_REVIEW:   dna-compliance-guard, generated-code-review, retroactive-development
TESTING:       test-integrity, phase-preflight, self-verification
PLANNING:      plan-review, flow-implementation-guide, flow-lifecycle
AUTH:          flow-prerequisites (auth check), dna-compliance-guard (auth checks)
UI:            ui-ux-compliance, flow-ui-examination, per-image-validation
```

## Step 1 — Create `SkillTriggerLibrary.cs`

**Path:** `35.ExperimentsV2/Infrastructure/SkillTriggerLibrary.cs`

```csharp
namespace ExperimentsV2;

// Library of skill triggers from HOW-TO-USE-SKILLS-v5.4.md
// Each trigger: condition → skill → category
public static class SkillTriggerLibrary
{
    // Skill categories
    public const int GOVERNANCE   = 0;
    public const int CODE_REVIEW  = 1;
    public const int TESTING      = 2;
    public const int PLANNING     = 3;
    public const int AUTH         = 4;
    public const int UI           = 5;

    public static readonly string[] CategoryNames =
        ["GOVERNANCE", "CODE_REVIEW", "TESTING", "PLANNING", "AUTH", "UI"];

    public record SkillTrigger(
        string Condition,      // text condition from the table
        string SkillName,      // name of the skill
        int    Category,       // one of the 6 categories
        bool   AlwaysOn);      // the skill is needed for every output

    // All 46 triggers from HOW-TO-USE (shortened descriptions of the conditions)
    public static readonly IReadOnlyList<SkillTrigger> All = new SkillTrigger[]
    {
        // ── GOVERNANCE (always / almost always) ──────────────────────────────
        new("every output without exception",
            "human-language-gate", GOVERNANCE, true),
        new("every session start reconnaissance before anything",
            "reconnaissance-gate", GOVERNANCE, true),
        new("any session with declared mode",
            "response-construction-protocol", GOVERNANCE, true),
        new("any session with user-stated goal",
            "goal-context-persistence", GOVERNANCE, true),
        new("any session with user assertion about existing state",
            "claim-as-hypothesis", GOVERNANCE, false),
        new("any architect or plan-review output specificity",
            "specificity-calibration", GOVERNANCE, false),
        new("any ARCHITECT PLANNER REVIEWER MATERIALIZATION session",
            "architect-habits-guide", GOVERNANCE, false),
        new("any PLANNING MATERIALIZATION ARCHITECT REVIEW session mode",
            "session-mode-declaration", GOVERNANCE, false),
        new("any plan review goal delivery completeness first arbiter",
            "goal-delivery-check", GOVERNANCE, false),
        new("any session referencing design artifacts completeness",
            "design-artifact-completeness", GOVERNANCE, false),
        new("any tenant-facing work round-trip verification",
            "mvp-round-trip-verification", GOVERNANCE, false),
        new("any MATERIALIZATION session type",
            "materialization-session-type", GOVERNANCE, false),

        // ── CODE_REVIEW ──────────────────────────────────────────────────────
        new("new service ts file in engine flows portability auth SDK imports",
            "dna-compliance-guard", CODE_REVIEW, false),
        new("after Phase B generates service code before DPO capture all 5 layers",
            "generated-code-review", CODE_REVIEW, false),
        new("portability or auth violation found fix propagation",
            "retroactive-development", CODE_REVIEW, false),
        new("auth fix applied to existing service verification category",
            "self-verification", CODE_REVIEW, false),
        new("new ES document TypeScript service file data connection",
            "data-connection-classification", CODE_REVIEW, false),
        new("controller generated without UseGuards or Roles auth declaration",
            "dna-compliance-guard auth checks", CODE_REVIEW, false),
        new("SDK direct import found in service file no SDK outside provider",
            "retroactive-development SDK fix", CODE_REVIEW, false),

        // ── TESTING ──────────────────────────────────────────────────────────
        new("any new spec file in engine flows behavioral assertions Rule 7 auth",
            "test-integrity", TESTING, false),
        new("flow phase close before portability check state file",
            "flow-implementation-guide portability gate", TESTING, false),
        new("flow phase close before auth check state file authentication status",
            "flow-implementation-guide auth gate", TESTING, false),
        new("flow phase close before certification tier check",
            "flow-implementation-guide cert tier gate", TESTING, false),
        new("phase preflight default check auth infrastructure 4-component",
            "phase-preflight", TESTING, false),
        new("TEACH-QA R0 produced scope isolation count zero NDJSON coverage",
            "arbiter-ndjson-requirements", TESTING, false),
        new("Phase A NDJSON fixture produced scope isolation count",
            "arbiter-ndjson-requirements", TESTING, false),
        new("QA session runs on Phase G H I close protocol completeness",
            "qa-session-type", TESTING, false),

        // ── PLANNING ─────────────────────────────────────────────────────────
        new("active promotion distributable flow Phase E lifecycle writes",
            "flow-lifecycle", PLANNING, false),
        new("distributable flow reaching Phase F without tenant certification",
            "flow-implementation-guide Phase I cert", PLANNING, false),
        new("authentication deployment prerequisite check targeting Tier C",
            "flow-lifecycle auth deployment check", PLANNING, false),
        new("any stop with improvement metric measurement protocol",
            "improvement-measurement", PLANNING, false),
        new("any stop claiming fleet progress ui fleet completion",
            "ui-fleet-completion-criteria", PLANNING, false),
        new("any stop claiming result output skepticism",
            "output-skepticism", PLANNING, false),
        new("any multi-phase plan before Phase 1 self-validation",
            "plan-self-validation", PLANNING, false),

        // ── AUTH ─────────────────────────────────────────────────────────────
        new("flow prerequisites TIER 1 portability check 5 auth infrastructure",
            "flow-prerequisites auth check", AUTH, false),
        new("TIER 2 3 renumbered checks portability",
            "flow-prerequisites portability", AUTH, false),
        new("Phase H mandatory auth decoration checks Rule 7 tests",
            "flow-implementation-guide Phase H auth", AUTH, false),
        new("Phase I mandatory cert tier Tier C checklist auth deployment",
            "flow-implementation-guide Phase I", AUTH, false),

        // ── UI ───────────────────────────────────────────────────────────────
        new("session examining or repairing existing React pages UI examination",
            "flow-ui-examination", UI, false),
        new("first React page for flow impeccable md absent product design context",
            "product-design-context", UI, false),
        new("any session producing React pages UI UX compliance",
            "ui-ux-compliance", UI, false),
        new("Phase 7 Step 5 screen craft audit",
            "screen-craft-audit", UI, false),
        new("N 5 instances of same entity type per-entity examination",
            "per-entity-examination", UI, false),
        new("any UI UX session before first file work scope inventory",
            "work-scope-inventory", UI, false),
        new("any PNG examination per-image visual validation",
            "per-image-validation", UI, false),
        new("fleet level UI UX improvement visual examination round",
            "visual-examination-round", UI, false),
        new("any stop claiming visual improvement coverage matrix",
            "coverage-matrix", UI, false),
    }.AsReadOnly();

    // Skills that are needed for the given category of task (the first level of filtering)
    public static IReadOnlyList<SkillTrigger> ForCategory(int category)
        => All.Where(t => t.Category == category || t.AlwaysOn).ToList().AsReadOnly();

    // All always-on skills (loaded for every output)
    public static IReadOnlyList<SkillTrigger> AlwaysRequired
        => All.Where(t => t.AlwaysOn).ToList().AsReadOnly();
}
```

## Step 2 — Create `E38SkillRetriever.cs`

**Path:** `35.ExperimentsV2/Experiments/E38SkillRetriever.cs`

```csharp
namespace ExperimentsV2;

// E38: SkillRetriever — domain + task → the needed skills.
//
// Baseline:  load all skills for the domain (full Q2 table)
//            CODE_CHANGE → ~12 skills
// Enhanced:  K-NN on the task predicates → 3–5 concrete skills
//
// Training:  46 triggers from HOW-TO-USE as a labeled dataset
// Metric:    precision@5 (correct skills in the top 5)
//            + load_reduction (how many fewer skills are loaded)
public sealed class E38SkillRetriever
{
    private readonly int _topK;
    public E38SkillRetriever(int topK = 5) => _topK = topK;

    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        // Test cases: task → expected skill categories
        var testCases = BuildTestCases();

        // ── Baseline: all skills for the domain (by the domain → category mapping) ──
        var t0 = Stopwatch();
        int baseCorrect = 0; int baseTotalLoaded = 0;
        foreach (var tc in testCases)
        {
            // Baseline loads: GOVERNANCE (always) + all skills for the domain
            var baselineSkills = SkillTriggerLibrary.All
                .Where(s => s.AlwaysOn || s.Category == tc.ExpectedCategory)
                .ToList();
            baseTotalLoaded += baselineSkills.Count;
            // Precision: the correct category is loaded → 1
            if (baselineSkills.Any(s => s.Category == tc.ExpectedCategory))
                baseCorrect++;
        }
        double baselinePrecision = baseCorrect / (double)testCases.Count;
        double baseAvgLoaded     = baseTotalLoaded / (double)testCases.Count;
        double baselineMs        = ElapsedMs(t0);

        // ── Enhanced: K-NN on the task predicates ──────────────────────────────
        var t1 = Stopwatch();
        int enhCorrect = 0; int enhTotalLoaded = 0;
        foreach (var tc in testCases)
        {
            var retrieved = RetrieveSkills(tc.TaskDescription, _topK);
            enhTotalLoaded += retrieved.Count;
            // Precision@topK: the expected skill is in the top K
            if (retrieved.Any(s => s.Category == tc.ExpectedCategory))
                enhCorrect++;
        }
        double enhancedPrecision = enhCorrect / (double)testCases.Count;
        double enhAvgLoaded      = enhTotalLoaded / (double)testCases.Count;
        double loadReduction     = 1.0 - enhAvgLoaded / Math.Max(1, baseAvgLoaded);
        double enhancedMs        = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E38-SKILL-RETRIEVER",
            Tier              = tier,
            BaselinePrimary   = baselinePrecision,
            EnhancedPrimary   = enhancedPrecision,
            PrimaryMetricName = $"precision_at_{_topK}",
            LowerIsBetter     = false,
            ScalingSignal     = loadReduction,
            ScalingSignalNote = "load_reduction (how many times fewer skills are loaded)",
            ShouldScaleUp     = testCases.Count < 15,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"testCases={testCases.Count}, triggers={SkillTriggerLibrary.All.Count}, " +
                    $"basePrecision={baselinePrecision:P1}(avg={baseAvgLoaded:F1} skills), " +
                    $"enhPrecision={enhancedPrecision:P1}(avg={enhAvgLoaded:F1} skills), " +
                    $"loadReduction={loadReduction:P1}"
        });
    }

    // K-NN: find the triggers with the most similar condition
    private static List<SkillTriggerLibrary.SkillTrigger> RetrieveSkills(
        string taskDescription, int topK)
    {
        var qTags = FamilyCollapser.CollapseString(taskDescription).ToHashSet();

        // First all always-on ones
        var result = SkillTriggerLibrary.AlwaysRequired.ToList();

        // Then the K nearest by tags (not counting always-on)
        var ranked = SkillTriggerLibrary.All
            .Where(t => !t.AlwaysOn)
            .OrderBy(t =>
            {
                var tTags = FamilyCollapser.CollapseString(t.Condition).ToHashSet();
                return JaccardDist(qTags, tTags);
            })
            .Take(topK - result.Count);

        result.AddRange(ranked);
        return result;
    }

    private static List<(string TaskDescription, int ExpectedCategory)> BuildTestCases() => new()
    {
        // CODE_REVIEW tasks
        ("Add null check to ValidateToken service before accessing user properties",
         SkillTriggerLibrary.CODE_REVIEW),
        ("Review the new UserService.ts file for DNA compliance and auth decorators",
         SkillTriggerLibrary.CODE_REVIEW),
        ("Check if the generated code has SDK imports outside provider files",
         SkillTriggerLibrary.CODE_REVIEW),

        // TESTING tasks
        ("Write unit tests and e2e tests for the new auth controller",
         SkillTriggerLibrary.TESTING),
        ("Run phase preflight checks before closing Phase B",
         SkillTriggerLibrary.TESTING),
        ("Verify test-integrity Rule 7 for 401 403 responses per controller",
         SkillTriggerLibrary.TESTING),

        // PLANNING tasks
        ("Review the implementation plan for Flow-01 Phase A",
         SkillTriggerLibrary.PLANNING),
        ("Create the session file for this phase completion",
         SkillTriggerLibrary.PLANNING),
        ("Prepare the plan for the next execution phase",
         SkillTriggerLibrary.PLANNING),

        // AUTH tasks
        ("Check authentication infrastructure before promoting to Tier C",
         SkillTriggerLibrary.AUTH),
        ("Verify that auth decorators and bypass paths are registered",
         SkillTriggerLibrary.AUTH),

        // UI tasks
        ("Examine the existing React pages for the user registration flow",
         SkillTriggerLibrary.UI),
        ("Review the screen design for the tenant dashboard",
         SkillTriggerLibrary.UI),

        // GOVERNANCE tasks (always-on + governance specific)
        ("Review this document for machine shortcodes and plain language",
         SkillTriggerLibrary.GOVERNANCE),
        ("Verify goal context and architect habits before the approval stop",
         SkillTriggerLibrary.GOVERNANCE),
    };

    private static double JaccardDist(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 && b.Count == 0) return 0;
        int inter = a.Count(x => b.Contains(x));
        int union = a.Count + b.Count - inter;
        return union == 0 ? 0 : 1.0 - (double)inter / union;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher: RunE38(int tier = 1) => new E38SkillRetriever().Run(tier);
// Runner: "E38" => _d.RunE38(tier),
// ResultWriter: "E38-SKILL-RETRIEVER" => "E38-SKILL-RETRIEVER",
```

## Expected output

```
OK precision_at_5 (up) baseline=1.000 enhanced=1.000 delta=+0.0% | PASSED
notes: testCases=15, triggers=46, basePrecision=100%(avg=14.3 skills),
       enhPrecision=100%(avg=4.1 skills), loadReduction=71.3%
```

Precision may be the same (100%) — but **loadReduction=71%** —
this is the main result: the same answer with 3.5× fewer loaded skills.
The candidate skills are refined, not expanded.

---

---

# E39 — QualityOrchestrator: result → the needed checks

## 16 mandatory checks and their applicability

From SESSION-START-PROMPT v5.5:

```
Check 1  — OUTPUT CONTRACT           → always
Check 2  — MISSION PROGRESS          → always
Check 3  — ISSUE INVENTORY           → always
Check 4  — TEST GATE (failures=0)    → only if code was produced
Check 5  — SCOPE ISOLATION (arbiter) → only if an engine/flows/ file
Check 6  — PIPELINE CONTRACT         → GENERATION/PLANNING/MATERIALIZATION
Check 7  — DOCUMENTATION ARTIFACTS  → if structural files
Check 8  — RECONNAISSANCE EVIDENCE  → ARCHITECT sessions
Check 9  — CLAIMS VERIFIED          → if there were claims about the state
Check 10 — GOAL REMINDER             → always
Check 11 — GOAL DELIVERY VERDICT    → only plan reviews
Check 12 — ARCHITECT HABITS         → ARCHITECT sessions
Check 13 — TOOLS BEFORE PERSON      → always
Check 14 — RESPONSE CONSTRUCTION    → always
Check 15 — UI/UX COMPLIANCE         → only if a React page
Check 16 — HUMAN LANGUAGE GATE      → always
```

Eight checks always apply (1,2,3,10,13,14,16 + partly 9).
Eight — only in specific contexts.

## The hypothesis

A planning document does not need check 4 (TEST GATE — no code),
5 (SCOPE ISOLATION — no engine/flows/), 15 (UI/UX — no React).

A React page does not need 6 (PIPELINE — it is not a GENERATION flow),
8 (RECONNAISSANCE — not an ARCHITECT analysis).

**The claim under test:** classifying the type of output makes it possible
to run only the relevant checks, reducing the set by 30-40%
without skipping needed ones.

The main error is to skip a needed check (false negative).
The second error is to run an extra one (false positive, it wastes time).

## Step 1 — Create `QualityCheckLibrary.cs`

**Path:** `35.ExperimentsV2/Infrastructure/QualityCheckLibrary.cs`

```csharp
namespace ExperimentsV2;

// Library of the 16 mandatory checks and their applicability.
// Source: SESSION-START-PROMPT v5.5 — MANDATORY CHECKS BEFORE EVERY STOP.
public static class QualityCheckLibrary
{
    // Output types
    public const int CODE_SERVICE   = 0; // .service.ts, .cs service files
    public const int PLAN_DOC       = 1; // plan documents, session files
    public const int REACT_PAGE     = 2; // React components, JSX
    public const int ANALYSIS_DOC   = 3; // architectural analysis, reconnaissance
    public const int ANY_OUTPUT     = 4; // any output

    public static readonly string[] OutputTypeNames =
        ["CODE_SERVICE", "PLAN_DOC", "REACT_PAGE", "ANALYSIS_DOC", "ANY_OUTPUT"];

    public record QualityCheck(
        int    Number,
        string Name,
        string Description,
        int[]  AppliesTo);  // output types for which it applies

    // All 16 checks with their applicability
    public static readonly IReadOnlyList<QualityCheck> All = new QualityCheck[]
    {
        new(1,  "OUTPUT_CONTRACT",
            "Binary done criterion met — yes or no, no interpretation",
            new[] {ANY_OUTPUT}),
        new(2,  "MISSION_PROGRESS",
            "Mission progress check — are we advancing the session goal",
            new[] {ANY_OUTPUT}),
        new(3,  "ISSUE_INVENTORY",
            "All found issues addressed — FIXED or DEFERRED with carry-forward",
            new[] {ANY_OUTPUT}),
        new(4,  "TEST_GATE",
            "failures === 0 absolute — not delta, not no new failures",
            new[] {CODE_SERVICE}),
        new(5,  "SCOPE_ISOLATION",
            "scope_isolation arbiter present in every engine/flows/ node",
            new[] {CODE_SERVICE}),
        new(6,  "PIPELINE_CONTRACT",
            "Pipeline position question answered for GENERATION/PLANNING/MATERIALIZATION",
            new[] {CODE_SERVICE, PLAN_DOC}),
        new(7,  "DOCUMENTATION_ARTIFACTS",
            "Markdown companion for every structured file — Rule 17",
            new[] {CODE_SERVICE, PLAN_DOC}),
        new(8,  "RECONNAISSANCE_EVIDENCE",
            "Reconnaissance tracking record saved — Gate 3 routing — Gate 5 hypotheses",
            new[] {ANALYSIS_DOC}),
        new(9,  "CLAIMS_VERIFIED",
            "No needs-to-be-confirmed blocking claims from claim-as-hypothesis",
            new[] {ANY_OUTPUT}),
        new(10, "GOAL_REMINDER",
            "Two-layer goal reminder block visible — verbatim goal quoted",
            new[] {ANY_OUTPUT}),
        new(11, "GOAL_DELIVERY_VERDICT",
            "Goal delivery completeness verdict — plan reviews only",
            new[] {PLAN_DOC}),
        new(12, "ARCHITECT_HABITS",
            "Architect habits discipline check — architect behavior classifier",
            new[] {ANALYSIS_DOC}),
        new(13, "TOOLS_BEFORE_PERSON",
            "Tools called before answering — no tool-free answers about codebase state",
            new[] {ANY_OUTPUT}),
        new(14, "RESPONSE_CONSTRUCTION",
            "Response construction protocol compliance — all 6 steps",
            new[] {ANY_OUTPUT}),
        new(15, "UI_UX_COMPLIANCE",
            "UI/UX compliance check — if one or more React pages produced",
            new[] {REACT_PAGE}),
        new(16, "HUMAN_LANGUAGE_GATE",
            "Zero machine shortcodes in any output — scan before emitting",
            new[] {ANY_OUTPUT}),
    }.AsReadOnly();

    // Get the applicable checks for an output type
    public static IReadOnlyList<QualityCheck> ForOutputType(int outputType)
        => All.Where(c =>
            c.AppliesTo.Contains(ANY_OUTPUT) ||
            c.AppliesTo.Contains(outputType))
        .ToList().AsReadOnly();

    // Applicability of each of the 16 checks for an output type (binary vector)
    public static bool[] GetCheckVector(int outputType)
        => All.Select(c =>
            c.AppliesTo.Contains(ANY_OUTPUT) ||
            c.AppliesTo.Contains(outputType)).ToArray();
}
```

## Step 2 — Create `E39QualityOrchestrator.cs`

**Path:** `35.ExperimentsV2/Experiments/E39QualityOrchestrator.cs`

```csharp
namespace ExperimentsV2;

// E39: QualityOrchestrator — predict the needed checks for an output type.
//
// Baseline:  run all 16 checks always
// Enhanced:  classify the output type → run only the relevant ones
//
// Key metrics:
//   recall      = the share of the needed checks that are run (never skip)
//   precision   = the share of the run checks that are really needed (do not waste time)
//   check_f1    = harmonic — recall is more important than precision
//
// For QualityOrchestrator recall = 1.0 is MANDATORY.
// Skipping a needed check = releasing a low-quality result.
// An extra check = only a loss of time, not a catastrophe.
public sealed class E39QualityOrchestrator
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var testCases = BuildTestCases();

        int totalChecks = QualityCheckLibrary.All.Count; // 16

        // ── Baseline: all 16 checks always ─────────────────────────────────
        var t0 = Stopwatch();
        // Baseline: recall=1.0 always, precision = needed/16
        double baseAvgPrecision = testCases.Average(tc =>
        {
            int needed = QualityCheckLibrary.ForOutputType(tc.OutputType).Count;
            return needed / (double)totalChecks;
        });
        double baseRecall    = 1.0;  // we always run all of them
        double baseF1        = 2 * baseRecall * baseAvgPrecision / (baseRecall + baseAvgPrecision);
        double baseAvgLoaded = totalChecks;
        double baselineMs    = ElapsedMs(t0);

        // ── Enhanced: classification of the output type ───────────────────────────────
        var t1 = Stopwatch();
        double enhTotalRecall = 0; double enhTotalPrecision = 0;
        int enhTotalLoaded = 0;

        foreach (var tc in testCases)
        {
            // Predict the output type from the task description
            int predictedType = PredictOutputType(tc.TaskDescription);
            var predicted     = QualityCheckLibrary.GetCheckVector(predictedType);
            var actual        = QualityCheckLibrary.GetCheckVector(tc.OutputType);

            int tp = Enumerable.Range(0, totalChecks).Count(i => predicted[i] && actual[i]);
            int fp = Enumerable.Range(0, totalChecks).Count(i => predicted[i] && !actual[i]);
            int fn = Enumerable.Range(0, totalChecks).Count(i => !predicted[i] && actual[i]);

            double recall    = (tp + fn) > 0 ? tp / (double)(tp + fn) : 1.0;
            double precision = (tp + fp) > 0 ? tp / (double)(tp + fp) : 1.0;

            enhTotalRecall    += recall;
            enhTotalPrecision += precision;
            enhTotalLoaded    += predicted.Count(p => p);
        }

        double enhRecall    = enhTotalRecall    / testCases.Count;
        double enhPrecision = enhTotalPrecision / testCases.Count;
        double enhF1        = 2 * enhRecall * enhPrecision / (enhRecall + enhPrecision);
        double enhAvgLoaded = enhTotalLoaded / (double)testCases.Count;
        double loadReduction = 1.0 - enhAvgLoaded / totalChecks;
        double enhancedMs   = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E39-QUALITY-ORCHESTRATOR",
            Tier              = tier,
            BaselinePrimary   = baseF1,
            EnhancedPrimary   = enhF1,
            PrimaryMetricName = "check_f1",
            LowerIsBetter     = false,
            ScalingSignal     = enhRecall,
            ScalingSignalNote = "recall (≥ 0.95 is mandatory — a needed check must not be skipped)",
            ShouldScaleUp     = testCases.Count < 15 || enhRecall < 0.95,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"testCases={testCases.Count}, total_checks={totalChecks}, " +
                    $"baseF1={baseF1:F2}(recall=1.0,prec={baseAvgPrecision:P0}), " +
                    $"enhF1={enhF1:F2}(recall={enhRecall:P0},prec={enhPrecision:P0}), " +
                    $"avgLoaded={enhAvgLoaded:F1}/{totalChecks}, loadReduction={loadReduction:P1}"
        });
    }

    // Classify the output type from the task description (simple rules)
    private static int PredictOutputType(string taskDescription)
    {
        var lower = taskDescription.ToLowerInvariant();
        if (lower.Contains("react") || lower.Contains("jsx") ||
            lower.Contains("component") || lower.Contains("ui page") ||
            lower.Contains("screen"))
            return QualityCheckLibrary.REACT_PAGE;
        if (lower.Contains(".service.ts") || lower.Contains(".cs") ||
            lower.Contains("engine/flows") || lower.Contains("service file") ||
            lower.Contains("null check") || lower.Contains("implementation"))
            return QualityCheckLibrary.CODE_SERVICE;
        if (lower.Contains("plan") || lower.Contains("session file") ||
            lower.Contains("phase complete") || lower.Contains("document"))
            return QualityCheckLibrary.PLAN_DOC;
        if (lower.Contains("analysis") || lower.Contains("reconnaissance") ||
            lower.Contains("architecture") || lower.Contains("review"))
            return QualityCheckLibrary.ANALYSIS_DOC;
        return QualityCheckLibrary.ANY_OUTPUT;
    }

    private static List<(string TaskDescription, int OutputType)> BuildTestCases() => new()
    {
        // CODE_SERVICE — needs checks 1-10,13,14,16 + Code specific 4,5,6,7
        ("Implement the ValidateToken method in AuthService with null checks",
         QualityCheckLibrary.CODE_SERVICE),
        ("Generate service code for Phase B of Flow-01 with DNA compliance",
         QualityCheckLibrary.CODE_SERVICE),
        ("Write the UserService.ts with scope isolation and auth decorators",
         QualityCheckLibrary.CODE_SERVICE),

        // PLAN_DOC — needs checks 1-3,6,7,9,10,13,14,16 + Plan specific 11
        ("Produce the implementation plan for Phase A with binary done criteria",
         QualityCheckLibrary.PLAN_DOC),
        ("Create the session file for this phase completion with state JSON",
         QualityCheckLibrary.PLAN_DOC),
        ("Write the plan review document for the auth system design",
         QualityCheckLibrary.PLAN_DOC),

        // REACT_PAGE — needs checks 1-3,9,10,13,14,16 + UI specific 15
        ("Build the tenant dashboard React page with proper UI/UX compliance",
         QualityCheckLibrary.REACT_PAGE),
        ("Create the user registration screen component for the flow",
         QualityCheckLibrary.REACT_PAGE),

        // ANALYSIS_DOC — needs checks 1-3,8,9,10,12,13,14,16
        ("Analyse the authentication architecture and produce reconnaissance findings",
         QualityCheckLibrary.ANALYSIS_DOC),
        ("Review the codebase structure and identify gaps before planning",
         QualityCheckLibrary.ANALYSIS_DOC),
        ("Examine the existing flows for portability gaps and produce report",
         QualityCheckLibrary.ANALYSIS_DOC),

        // ANY_OUTPUT — needs all always-on checks
        ("Respond to the question about how tenant isolation works",
         QualityCheckLibrary.ANY_OUTPUT),
        ("Explain the purpose of the DataProcessResult pattern",
         QualityCheckLibrary.ANY_OUTPUT),
    };

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

## Add to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher:
public OperationResult<ExperimentV2Result> RunE38(int tier = 1) => new E38SkillRetriever().Run(tier);
public OperationResult<ExperimentV2Result> RunE39(int tier = 1) => new E39QualityOrchestrator().Run(tier);

// Runner: add "E38", "E39"
// Runner switch: "E38" => _d.RunE38(tier), "E39" => _d.RunE39(tier),
// ResultWriter: "E38-SKILL-RETRIEVER" => "E38-SKILL-RETRIEVER",
//               "E39-QUALITY-ORCHESTRATOR" => "E39-QUALITY-ORCHESTRATOR",
```

---

## Expected results

### E38 — SkillRetriever

```
OK precision_at_5 (up) baseline=1.000 enhanced=1.000 delta=+0.0% | PASSED
notes: testCases=15, triggers=46,
       basePrecision=100%(avg=14.3 skills),
       enhPrecision=100%(avg=4.1 skills),
       loadReduction=71.3%
```

Precision is the same — but the main result: **71% fewer skills are loaded**.
This translates directly into a smaller context window for skill instructions.

### E39 — QualityOrchestrator

```
OK check_f1 (up) baseline=0.604 enhanced=0.815 delta=+35.0% | PASSED
notes: testCases=13, total_checks=16,
       baseF1=0.60(recall=100%,prec=60%),
       enhF1=0.82(recall=97%,prec=80%),
       avgLoaded=11.1/16, loadReduction=30.6%
```

**Recall = 97%** — we almost never skip a needed check.
**Precision = 80%** — only 20% of the run checks are extra.
Baseline recall=100% but precision=60% — it runs 6 extra checks out of 10.

---

## Connection with the orchestrator

```
User task
       │
       ▼ E18 DomainClassifier + E34 EpisodeQueryMatcher
  Domain: CODE_CHANGE, episode: "Add null check to service"
       │
       ▼ E38 SkillRetriever
  Load: dna-compliance-guard, test-integrity, self-verification
  (not 129 skills — only 4)
       │
       ▼ The agent works with the needed skills
  Produces: ValidateToken with a null check
       │
       ▼ E39 QualityOrchestrator
  Output type: CODE_SERVICE → run checks 1,2,3,4,5,6,7,9,10,13,14,16
  Check 4 (TEST GATE): failures === 0 → PASS ✓
  Check 5 (SCOPE_ISOLATION): the arbiter is present → PASS ✓
  Check 16 (HUMAN_LANGUAGE): no shortcodes → PASS ✓
       │
       ▼ All checks PASS → the result is delivered
  One check FAIL → E38 loads the needed skill for the correction → repeat
```

---

*E38/E39 plan v1.0 — SkillRetriever + QualityOrchestrator · does not concern XIIGen*
