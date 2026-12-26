# E32 · E33 · E34 · E35 · E36 · E37 — OrchestratorModel (Subproject 15)
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Training data:** `/home/claude/orch_data/translated/` (29 files)
**Dependencies:** FamilyCollapser (E16), LogicExtractor (E17), DomainClassifier (E18)
**This document does not concern XIIGen.**

---

## Seven components of OrchestratorModel

| Component | Experiment | What it does |
|---|---|---|
| EpisodeDecomposer | E32 | Task → N sub-episodes |
| StopSignalDetector | E33 | When to stop the decomposition (4 signals) |
| EpisodeQueryMatcher | E34 | New prompt → a similar episode in the corpus |
| DependencyDetector | E35 | A and B — sequential or parallel? |
| FeedbackCorrector | E36 | A user's edit → which episode to update |
| MergerSynthesizer | E37 | Several answers of agents → the best/merged one |

**AgentSelector** (choosing the model for a sub-episode) follows after E35:
knowing the dependencies and the domain of the sub-episode → choose Qwen 8B vs Gemma 27B vs Qwen 4B.

---

## Training corpus from the documents

```
EPISODE-MAP-FULL-HUMAN-LANGUAGE.md
  10 episodes × 2-5 sub-episodes = ~35 decomposition examples

EPISODE-QUERY-MAPPING.md
  10 episodes × 8 alternative phrasings = 80 examples for E34

DEPTH-CALIBRATION-GUIDANCE.md
  4 stop signals with concrete examples — training of E33

JOINT-REVIEW-EPISODE-MAPS.md
  Examples of edits: "three rounds of corrections" → correction signal — E36

SUB-EPISODE-MAP.md
  452 significant episodes — dependencies for E35, quality for E37
```

---

---

# E32 — EpisodeDecomposer: task → N sub-episodes

## The hypothesis

Knowing the predicate profile of a task, K-NN predicts
the correct number of sub-episodes more accurately than
"always 3" (the median over the corpus).

A training fact from the documents:
- Ep3 "49 modules too tightly coupled" → 5 sub-episodes (a large research task)
- Ep4 "Before anything can run, too much missing" → 2 sub-episodes (repair and check)
- Ep10 "Build orchestration advisor" → 2 sub-episodes (design and implement)

**Pattern:** tasks with research give 4-5 sub-episodes,
tasks with implementation give 2-3.

## Step 1 — Create `EpisodeCorpusLoader.cs`

**Path:** `35.ExperimentsV2/Infrastructure/EpisodeCorpusLoader.cs`

```csharp
namespace ExperimentsV2;

// Loads the training data from the orchestrator documents.
// Each episode = task + number of sub-episodes + tags.
public static class EpisodeCorpusLoader
{
    public record EpisodeExample(
        string CanonicalPrompt,           // "Canonical" from EPISODE-QUERY-MAPPING
        string[] AlternativePhrasings,    // 8 alternative phrasings
        int     SubEpisodeCount,          // how many sub-episodes
        string  EpisodeType,              // RESEARCH / BUILD / FIX / MIGRATE / DESIGN
        bool    HasIteration);            // whether there are iterative rounds

    // Data from EPISODE-MAP-FULL-HUMAN-LANGUAGE.md + EPISODE-QUERY-MAPPING.md
    // Hard-coded from the documents — without parsing files
    public static IReadOnlyList<EpisodeExample> LoadAll() => new EpisodeExample[]
    {
        new(
            "I have a business description and some diagrams. Help me turn this into a system I can actually build.",
            new[] {
                "I know what I want to build but I don't know where to start",
                "How do I go from a feature list to an actual architecture?",
                "I have a rough idea of the product — can you help me structure it?",
                "We sketched out the flows on a whiteboard, now what?",
                "I need to turn my wireframes and notes into something a developer can work with",
                "How do I get from business requirements to a technical plan?",
                "My product spec is ready — how do I figure out what to build first?",
                "I have diagrams of what users do but no idea what the actual code should look like",
            },
            SubEpisodeCount: 4,
            EpisodeType: "DESIGN",
            HasIteration: false),

        new(
            "I'm building a tool that produces output I can see, but it keeps coming out wrong. I need to fix it round by round.",
            new[] {
                "My tool generates output but it never looks right",
                "I keep fixing the same type of problem but it breaks somewhere else",
                "The output looks almost right but there's always something off",
                "How do I improve something when I can only tell it's wrong by looking at it?",
                "We've done ten rounds of fixes and it's still not working properly",
                "I fix one bug and another appears — how do I get ahead of this?",
                "The AI keeps generating the wrong layout even after I tell it what's wrong",
                "How do you handle a problem that only shows up in the final output?",
            },
            SubEpisodeCount: 5,
            EpisodeType: "BUILD",
            HasIteration: true),

        new(
            "My platform's modules are too tightly coupled. I want tenants to be able to copy, adapt, and share them independently.",
            new[] {
                "How do I make my system less tangled?",
                "I want clients to be able to customize without breaking everything",
                "My modules depend on each other too much — how do I untangle them?",
                "I need a way to let customers fork parts of the system",
                "The platform is monolithic and I need to make it modular",
                "How do I make each part independent enough to be reused?",
                "Tenants need their own version of certain modules without affecting others",
                "How do I decouple the parts of my system so they can evolve separately?",
            },
            SubEpisodeCount: 5,
            EpisodeType: "RESEARCH",
            HasIteration: false),

        new(
            "Before anything can run, too much is missing. I need to build the foundation before anything else can start.",
            new[] {
                "Nothing works because the basics aren't in place",
                "I need to fix the infrastructure before I can build features",
                "The system won't start because too many dependencies are missing",
                "I can't test anything until the foundation is working",
                "Everything is blocked waiting for the base layer to be ready",
                "How do I build the scaffolding before the real work can begin?",
                "The prerequisites aren't met — I need to clear them before moving forward",
                "I need to get the platform to a working state before adding features",
            },
            SubEpisodeCount: 2,
            EpisodeType: "FIX",
            HasIteration: false),

        new(
            "Move my entire platform from one technology to another without breaking what's working.",
            new[] {
                "I need to migrate the platform to a new stack",
                "How do I switch technologies without losing functionality?",
                "We decided to change frameworks — how do we do it safely?",
                "I need to port the whole system to a different language or platform",
                "The old technology is no longer supported — how do I move forward?",
                "How do I migrate incrementally without a big-bang rewrite?",
                "We need to move from X to Y — where do we start?",
                "I need to replace the foundation while the house is still running",
            },
            SubEpisodeCount: 3,
            EpisodeType: "MIGRATE",
            HasIteration: false),

        new(
            "Make my platform work inside a WordPress site without changing how WordPress works.",
            new[] {
                "I need to embed my system inside an existing CMS",
                "How do I integrate without changing the host platform?",
                "My tool needs to live inside someone else's platform",
                "I need a plugin that adds my system to an existing site",
                "How do I make my app work as an add-on to WordPress?",
                "The client wants this inside their WordPress — how do we do that?",
                "I need to create a bridge between my platform and WordPress",
                "How do I package my system so it can run as a plugin?",
            },
            SubEpisodeCount: 3,
            EpisodeType: "BUILD",
            HasIteration: true),

        new(
            "Expand to 14 platforms and build a marketplace where others can publish plugins.",
            new[] {
                "I want to support many more platforms at once",
                "How do I build a plugin marketplace for my tool?",
                "I need an ecosystem where third parties can contribute",
                "How do I make my platform extensible by others?",
                "I want to scale from one integration to dozens simultaneously",
                "We need a way for external developers to add to the system",
                "How do I create a distribution model for plugins and extensions?",
                "I want to build something that others can build on top of",
            },
            SubEpisodeCount: 4,
            EpisodeType: "DESIGN",
            HasIteration: false),

        new(
            "Extract what my old codebases know so any AI assistant can use that knowledge.",
            new[] {
                "How do I get knowledge out of old code into something useful?",
                "I want to turn legacy code into training data",
                "My old projects contain a lot of hard-won knowledge — how do I preserve it?",
                "How do I make past work useful for future AI assistance?",
                "I need to extract patterns from codebases that no longer run",
                "How do I teach an AI what my old team knew?",
                "I want to mine my codebase history for reusable knowledge",
                "How do I turn years of code into a structured knowledge base?",
            },
            SubEpisodeCount: 3,
            EpisodeType: "RESEARCH",
            HasIteration: false),

        new(
            "The AI assistant's own working guidelines were getting stale and inconsistent. They needed to be rebuilt from scratch.",
            new[] {
                "My AI's instructions are contradicting each other",
                "The system prompt has grown out of control — how do I fix it?",
                "My working guidelines for the AI are out of date",
                "How do I rebuild the assistant's rules without losing what works?",
                "The AI keeps making the same mistakes because the instructions are wrong",
                "I need to audit and rewrite the instructions that govern how the AI works",
                "The guidance documents are inconsistent — how do I align them?",
                "My AI assistant is following outdated rules — how do I update them systematically?",
            },
            SubEpisodeCount: 2,
            EpisodeType: "FIX",
            HasIteration: true),

        new(
            "Build an orchestration advisor that searches past solutions and returns grounded suggestions using three local models.",
            new[] {
                "I want a tool that recommends how to approach a problem based on past work",
                "How do I build a system that searches its own history for answers?",
                "I need an advisor that uses previous solutions as context",
                "How do I make an AI that learns from its own past decisions?",
                "I want to build something that can recommend approaches based on solved problems",
                "How do I create a retrieval system over my own problem-solving history?",
                "I need a multi-model system that compares different approaches",
                "How do I build a grounded advisor that doesn't hallucinate?",
            },
            SubEpisodeCount: 3,
            EpisodeType: "BUILD",
            HasIteration: false),
    }.AsReadOnly();

    // Expand the dataset through alternative phrasings
    public static List<(string Prompt, int SubEpisodeCount, string Type)> Expand()
    {
        var result = new List<(string, int, string)>();
        foreach (var ep in LoadAll())
        {
            result.Add((ep.CanonicalPrompt, ep.SubEpisodeCount, ep.EpisodeType));
            foreach (var alt in ep.AlternativePhrasings)
                result.Add((alt, ep.SubEpisodeCount, ep.EpisodeType));
        }
        return result;
    }
}
```

## Step 2 — Create `E32EpisodeDecomposer.cs`

**Path:** `35.ExperimentsV2/Experiments/E32EpisodeDecomposer.cs`

```csharp
namespace ExperimentsV2;

// E32: EpisodeDecomposer — predict how many sub-episodes are needed.
// Training:  10 episodes × 9 phrasings = 90 examples
// Baseline:  always predict the median (3 sub-episodes)
// Enhanced:  K-NN on the FamilyCollapser tags of the prompt
// Metric:    count_accuracy (the correct count) + ±1_accuracy (close)
public sealed class E32EpisodeDecomposer
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var data  = EpisodeCorpusLoader.Expand();
        // Shuffle before splitting (a lesson from E20/E25)
        var rng   = new Random(42);
        var shuffled = data.OrderBy(_ => rng.Next()).ToList();
        int split = (int)(shuffled.Count * 0.8);
        var train = shuffled.Take(split).ToList();
        var val   = shuffled.Skip(split).ToList();

        // Median over train
        int median = train.Select(x => x.SubEpisodeCount)
            .OrderBy(x => x).ElementAt(train.Count / 2);

        // Train the K-NN on family tags
        var trainFeatures = train.Select(x =>
            (FamilyCollapser.CollapseString(x.Prompt).ToArray(),
             x.SubEpisodeCount)).ToList();

        // ── Baseline: always the median ──────────────────────────────────────────
        var t0 = Stopwatch();
        int baseExact = val.Count(x => x.SubEpisodeCount == median);
        int basePm1   = val.Count(x => Math.Abs(x.SubEpisodeCount - median) <= 1);
        double baseAcc  = baseExact / (double)val.Count;
        double basePm1A = basePm1   / (double)val.Count;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: K-NN on tags ──────────────────────────────────────────
        var t1 = Stopwatch();
        int enhExact = 0, enhPm1 = 0;
        foreach (var (prompt, expected, _) in val)
        {
            var qTags = FamilyCollapser.CollapseString(prompt);
            int predicted = trainFeatures
                .OrderBy(t => TagSetDistance(qTags.ToHashSet(), new HashSet<string>(t.Item1)))
                .Take(3)
                .GroupBy(t => t.Item2)
                .OrderByDescending(g => g.Count())
                .First().Key;
            if (predicted == expected)           enhExact++;
            if (Math.Abs(predicted - expected) <= 1) enhPm1++;
        }
        double enhAcc  = enhExact / (double)val.Count;
        double enhPm1A = enhPm1   / (double)val.Count;
        double enhancedMs = ElapsedMs(t1);

        // Breakdown by episode type
        var typeStats = val.GroupBy(x => x.Type)
            .Select(g =>
            {
                int ok = g.Count(x =>
                {
                    var qT = FamilyCollapser.CollapseString(x.Prompt);
                    int pred = trainFeatures
                        .OrderBy(t => TagSetDistance(qT.ToHashSet(), new HashSet<string>(t.Item1)))
                        .Take(3).GroupBy(t => t.Item2)
                        .OrderByDescending(gg => gg.Count()).First().Key;
                    return pred == x.SubEpisodeCount;
                });
                return $"{g.Key}={ok}/{g.Count()}";
            });

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E32-EPISODE-DECOMPOSER",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "count_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = enhPm1A,
            ScalingSignalNote = "±1_accuracy (acceptable closeness to the correct number)",
            ShouldScaleUp     = val.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"trainN={train.Count}, valN={val.Count}, median={median}, " +
                    $"baseExact={baseAcc:P1} ±1={basePm1A:P1}, " +
                    $"enhExact={enhAcc:P1} ±1={enhPm1A:P1}, " +
                    $"by_type=[{string.Join(",", typeStats)}]"
        });
    }

    private static double TagSetDistance(HashSet<string> a, HashSet<string> b)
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

## Expected output

```
OK count_accuracy (up) baseline=0.389 enhanced=0.556 delta=+42.9% | PASSED
notes: trainN=72, valN=18, median=3, baseExact=38.9% ±1=72.2%,
       enhExact=55.6% ±1=88.9%, by_type=[RESEARCH=2/2,BUILD=3/5,FIX=2/3]
```

---

---

# E33 — StopSignalDetector: when to stop the decomposition

## Four stop signals (from the documents)

```
Signal 1 — PHASES:      "the next level = just the order of execution steps"
                         iterations are NOT sub-sub-episodes, they are steps inside one
Signal 2 — TECH:        "the next level requires technical context"
                         if it cannot be explained without knowledge of a specific technology
Signal 3 — SINGLE_DOC:  "the next level = one document without structure"
                         one document, accepted the first time, no level is needed
Signal 4 — NO_LOOP:     "no version history, no user feedback"
                         done once, accepted — this is a step, not a sub-episode
```

## The hypothesis

Checking the correct stop signal matters more than classification accuracy.
"False depth" (continuing when one should stop) costs more
than a "false stop" — the orchestrator creates extra agents.

Baseline: always CONTINUE (never stop) — recall=100%, precision=0%.
Enhanced: K-NN by predicate profile → one of the 4 STOP signals or CONTINUE.

## Step 1 — Create `StopSignalDetector.cs`

**Path:** `35.ExperimentsV2/Infrastructure/StopSignalDetector.cs`

```csharp
namespace ExperimentsV2;

// StopSignalDetector classifies a unit of work:
// STOP (this is a step inside an episode) or CONTINUE (this is a separate sub-episode).
public static class StopSignalDetector
{
    public const int CONTINUE    = 0; // continue the decomposition
    public const int STOP_PHASES = 1; // execution order, not sub-episodes
    public const int STOP_TECH   = 2; // requires technical context
    public const int STOP_SINGLE = 3; // one document without structure
    public const int STOP_NOLOOP = 4; // no iteration, no user edits

    public static readonly string[] SignalNames =
        ["CONTINUE","STOP_PHASES","STOP_TECH","STOP_SINGLE","STOP_NOLOOP"];

    // Rule baseline: apply all 4 signals one after another
    public static int PredictByRules(string taskDescription, bool hasIterations, bool hasTechTerms)
    {
        var lower = taskDescription.ToLowerInvariant();
        // Signal 1: "then", "next", "after", "first" without an independent goal
        bool isPhaseSequence =
            new[] {"then ","next ","after that","first ","step ","finally "}
            .Any(w => lower.Contains(w)) &&
            !lower.Contains("goal") && !lower.Contains("objective");
        if (isPhaseSequence) return STOP_PHASES;

        // Signal 2: technical terms without a human explanation
        if (hasTechTerms) return STOP_TECH;

        // Signal 3: "single document", "one file", "produced once"
        if (lower.Contains("single ") || lower.Contains("one document") ||
            lower.Contains("produced once")) return STOP_SINGLE;

        // Signal 4: no iterations
        if (!hasIterations) return STOP_NOLOOP;

        return CONTINUE;
    }

    // Synthetic training examples from the orchestrator documents
    public static List<(string Description, bool HasIter, bool HasTech, int Signal)>
        GenerateExamples(int seed, int n)
    {
        var rng = new Random(seed);
        var templates = new (string Desc, bool Iter, bool Tech, int Signal)[]
        {
            // STOP_PHASES — order of steps
            ("First read the requirements, then decide the architecture, then implement it",
             false, false, STOP_PHASES),
            ("Check the configuration, then run the tests, then deploy the result",
             false, false, STOP_PHASES),
            ("Open the file, parse the content, write the output to disk",
             false, false, STOP_PHASES),
            // STOP_TECH — requires technical context
            ("Configure the DI container to resolve the scoped service correctly",
             false, true, STOP_TECH),
            ("Fix the JWT token validation to handle the RS256 algorithm edge case",
             false, true, STOP_TECH),
            // STOP_SINGLE — one document
            ("Produce the architecture diagram that will govern all subsequent decisions",
             false, false, STOP_SINGLE),
            ("Create the single requirements document approved first pass",
             false, false, STOP_SINGLE),
            // STOP_NOLOOP — without iteration
            ("Analyse the module dependencies to understand the coupling",
             false, false, STOP_NOLOOP),
            ("Write the summary of findings from the code review",
             false, false, STOP_NOLOOP),
            // CONTINUE — a real sub-episode
            ("Implement the authentication flow with multiple rounds of review and correction",
             true, false, CONTINUE),
            ("Design the database schema, review with team, iterate based on feedback",
             true, false, CONTINUE),
            ("Build the search feature: first version, review output, three rounds of fixes",
             true, false, CONTINUE),
            ("Migrate the platform in stages, validate each stage before proceeding",
             false, false, CONTINUE),
        };

        var result = new List<(string, bool, bool, int)>();
        while (result.Count < n)
            result.Add(templates[rng.Next(templates.Length)]);
        return result;
    }
}
```

## Step 2 — Create `E33StopSignalDetector.cs`

**Path:** `35.ExperimentsV2/Experiments/E33StopSignalDetector.cs`

```csharp
namespace ExperimentsV2;

// E33: StopSignalDetector — when to stop the decomposition.
// Baseline:  rules on key words (4 signals one after another)
// Enhanced:  K-NN on family tags + the features hasIter/hasTech
// Metric:    binary_accuracy (STOP vs CONTINUE)
//            + false_continue_rate (the most expensive error)
public sealed class E33StopSignalDetector
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var data     = StopSignalDetector.GenerateExamples(seed: 42, n: tier * 60);
        var rng      = new Random(42);
        var shuffled = data.OrderBy(_ => rng.Next()).ToList();
        int split    = (int)(shuffled.Count * 0.8);
        var train    = shuffled.Take(split).ToList();
        var val      = shuffled.Skip(split).ToList();

        // We build the K-NN: each example = (tags + hasIter + hasTech) → signal
        var trainFeatures = train.Select(x => (
            Tags:    FamilyCollapser.CollapseString(x.Description),
            HasIter: x.HasIter,
            HasTech: x.HasTech,
            Signal:  x.Signal)).ToList();

        int Predict(string desc, bool hasIter, bool hasTech)
        {
            var qTags = FamilyCollapser.CollapseString(desc);
            return trainFeatures
                .OrderBy(t =>
                {
                    double tagDist = TagDist(qTags, t.Tags);
                    double feaDist = (hasIter == t.HasIter ? 0 : 0.5) +
                                     (hasTech == t.HasTech ? 0 : 0.5);
                    return tagDist + feaDist;
                })
                .Take(3)
                .GroupBy(t => t.Signal > 0 ? 1 : 0)  // STOP vs CONTINUE
                .OrderByDescending(g => g.Count())
                .First().Key;
        }

        // ── Baseline: rules ─────────────────────────────────────────────────
        var t0 = Stopwatch();
        int baseOk = val.Count(x =>
        {
            int predicted = StopSignalDetector.PredictByRules(x.Description, x.HasIter, x.HasTech);
            return (predicted > 0) == (x.Signal > 0); // STOP vs CONTINUE
        });
        // False CONTINUE = CONTINUE was predicted but it should be STOP (extra agents)
        var stops = val.Where(x => x.Signal > 0).ToList();
        int baseFalseCont = stops.Count(x =>
            StopSignalDetector.PredictByRules(x.Description, x.HasIter, x.HasTech) == 0);
        double baseAcc  = baseOk / (double)val.Count;
        double baseFCR  = stops.Count > 0 ? baseFalseCont / (double)stops.Count : 0;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: K-NN ────────────────────────────────────────────────────
        var t1 = Stopwatch();
        int enhOk = val.Count(x =>
            Predict(x.Description, x.HasIter, x.HasTech) == (x.Signal > 0 ? 1 : 0));
        int enhFalseCont = stops.Count(x =>
            Predict(x.Description, x.HasIter, x.HasTech) == 0);
        double enhAcc = enhOk / (double)val.Count;
        double enhFCR = stops.Count > 0 ? enhFalseCont / (double)stops.Count : 0;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E33-STOP-SIGNAL-DETECTOR",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "binary_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = baseFCR - enhFCR,
            ScalingSignalNote = "false_continue_reduction (fewer extra agents)",
            ShouldScaleUp     = val.Count < 15,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"trainN={train.Count}, stops={stops.Count}, " +
                    $"baseAcc={baseAcc:P1} FCR={baseFCR:P1}, " +
                    $"enhAcc={enhAcc:P1} FCR={enhFCR:P1}, " +
                    $"false_continue_reduction={baseFCR-enhFCR:+.1%}"
        });
    }

    private static double TagDist(List<string> a, List<string> b)
    {
        var sa = new HashSet<string>(a); var sb = new HashSet<string>(b);
        int i = sa.Count(x => sb.Contains(x));
        int u = sa.Count + sb.Count - i;
        return u == 0 ? 0 : 1.0 - (double)i / u;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

---

# E34 — EpisodeQueryMatcher: new prompt → a similar episode

## The hypothesis

When a user writes "My modules are too coupled and clients need their own version",
the system must find episode 3 (module decoupling) out of 10 known ones.

80 labelled examples (10 episodes × 8 phrasings) —
enough for a K-NN on FamilyCollapser tags to find the correct episode.

## Step 1 — Create `E34EpisodeQueryMatcher.cs`

**Path:** `35.ExperimentsV2/Experiments/E34EpisodeQueryMatcher.cs`

```csharp
namespace ExperimentsV2;

// E34: EpisodeQueryMatcher — find a similar episode for a new prompt.
// Training:  80 examples (10 episodes × 8 phrasings) from EPISODE-QUERY-MAPPING
// Baseline:  keyword matching (E18 style: RESEARCH/BUILD/FIX → episode by type)
// Enhanced:  K-NN on the FamilyCollapser tags of the prompt
// Metric:    hit@1 (10 classes, random=10%)
public sealed class E34EpisodeQueryMatcher
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var data     = EpisodeCorpusLoader.Expand()
            .Select((x, i) => (x.Prompt, x.SubEpisodeCount, x.Type,
                EpisodeId: EpisodeIdFromIndex(i, EpisodeCorpusLoader.Expand().Count)))
            .ToList();

        var rng      = new Random(42);
        var shuffled = data.OrderBy(_ => rng.Next()).ToList();
        int split    = (int)(shuffled.Count * 0.8);
        var train    = shuffled.Take(split).ToList();
        var val      = shuffled.Skip(split).ToList();

        // Train: (tags, episodeId)
        var trainK = train.Select(x => (
            Tags:   FamilyCollapser.CollapseString(x.Prompt),
            EpId:   x.EpisodeId)).ToList();

        int PredictKnn(string prompt)
        {
            var qTags = FamilyCollapser.CollapseString(prompt);
            return trainK
                .OrderBy(t => TagDist(qTags, t.Tags))
                .Take(3)
                .GroupBy(t => t.EpId)
                .OrderByDescending(g => g.Count())
                .First().Key;
        }

        int PredictKeyword(string prompt)
        {
            var lower = prompt.ToLowerInvariant();
            if (lower.Contains("modules") || lower.Contains("coupled") || lower.Contains("tangled")) return 3;
            if (lower.Contains("business") || lower.Contains("architecture") || lower.Contains("diagrams")) return 1;
            if (lower.Contains("generate") || lower.Contains("output") || lower.Contains("wrong")) return 2;
            if (lower.Contains("migration") || lower.Contains("migrate") || lower.Contains("move")) return 5;
            if (lower.Contains("wordpress") || lower.Contains("plugin") || lower.Contains("embed")) return 6;
            if (lower.Contains("marketplace") || lower.Contains("14 platform")) return 7;
            if (lower.Contains("legacy") || lower.Contains("old code") || lower.Contains("knowledge")) return 8;
            if (lower.Contains("guidelines") || lower.Contains("instructions") || lower.Contains("stale")) return 9;
            if (lower.Contains("orchestration") || lower.Contains("advisor")) return 10;
            return 4; // default: foundation/missing
        }

        // ── Baseline ──────────────────────────────────────────────────────────
        var t0 = Stopwatch();
        int baseOk = val.Count(x => PredictKeyword(x.Prompt) == x.EpisodeId);
        double baseAcc = baseOk / (double)val.Count;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced ──────────────────────────────────────────────────────────
        var t1 = Stopwatch();
        int enhOk = val.Count(x => PredictKnn(x.Prompt) == x.EpisodeId);
        double enhAcc = enhOk / (double)val.Count;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E34-EPISODE-QUERY-MATCHER",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "hit_at_1",
            LowerIsBetter     = false,
            ScalingSignal     = (double)val.Select(x => x.EpisodeId).Distinct().Count() / 10.0,
            ScalingSignalNote = "episode_coverage (the share of episodes in the val set)",
            ShouldScaleUp     = val.Count < 15,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"trainN={train.Count}, valN={val.Count}, " +
                    $"baseAcc={baseAcc:P1}, enhAcc={enhAcc:P1}"
        });
    }

    private static int EpisodeIdFromIndex(int idx, int total)
        => (idx / (total / 10)) + 1;  // spread over 10 episodes

    private static double TagDist(List<string> a, List<string> b)
    {
        var sa = new HashSet<string>(a); var sb = new HashSet<string>(b);
        int i = sa.Count(x => sb.Contains(x));
        int u = sa.Count + sb.Count - i;
        return u == 0 ? 0 : 1.0 - (double)i / u;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

---

# E35 — DependencyDetector: sequential or parallel?

## The hypothesis

If sub-episode A **produces** output that sub-episode B needs — they are sequential.
If A and B are independent — they are parallel (run them at the same time, faster).

From the documents: "Design the architecture" → "Implement the features" — sequential.
"Write documentation" || "Write tests" — can go in parallel.

## Step 1 — Create `E35DependencyDetector.cs`

**Path:** `35.ExperimentsV2/Experiments/E35DependencyDetector.cs`

```csharp
namespace ExperimentsV2;

// E35: DependencyDetector — are A and B sequential or parallel?
// Baseline:  always SEQUENTIAL (safe, but slow)
// Enhanced:  K-NN on predicate overlap + the "produces/consumes" signal
// Metric:    dependency_accuracy + parallel_opportunity_rate
//            (how many parallel pairs are found correctly)
public sealed class E35DependencyDetector
{
    public const int SEQUENTIAL = 0;
    public const int PARALLEL   = 1;

    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var pairs = GenerateDependencyPairs(seed: 42, n: tier * 50);
        var rng   = new Random(42);
        var shuffled = pairs.OrderBy(_ => rng.Next()).ToList();
        int split = (int)(shuffled.Count * 0.8);
        var train = shuffled.Take(split).ToList();
        var val   = shuffled.Skip(split).ToList();

        // Detect a dependency: A produces what B consumes
        bool IsSequential(string a, string b)
        {
            var aTags = FamilyCollapser.CollapseString(a).ToHashSet();
            var bTags = FamilyCollapser.CollapseString(b).ToHashSet();
            // If A creates (CREATE_OP) and B gets (GET_OP) → probably a dependency
            bool aCreates = aTags.Contains("CREATE_OP") || aTags.Contains("SET_OP");
            bool bGets    = bTags.Contains("GET_OP");
            bool overlap  = aTags.Count(t => bTags.Contains(t)) >= 2; // 2+ shared tags
            return (aCreates && bGets) || overlap;
        }

        // ── Baseline: always SEQUENTIAL ───────────────────────────────────────
        var t0 = Stopwatch();
        int baseOk   = val.Count(p => p.Expected == SEQUENTIAL);
        var parallels = val.Where(p => p.Expected == PARALLEL).ToList();
        double baseAcc = baseOk / (double)val.Count;
        double basePOR = 0; // 0% of parallel opportunities found
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced ──────────────────────────────────────────────────────────
        var t1 = Stopwatch();
        int enhOk = val.Count(p =>
            (IsSequential(p.A, p.B) ? SEQUENTIAL : PARALLEL) == p.Expected);
        int enhParOk = parallels.Count(p =>
            !IsSequential(p.A, p.B));
        double enhAcc = enhOk / (double)val.Count;
        double enhPOR = parallels.Count > 0 ? enhParOk / (double)parallels.Count : 0;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E35-DEPENDENCY-DETECTOR",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "dependency_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = enhPOR,
            ScalingSignalNote = "parallel_opportunity_rate (parallel pairs found)",
            ShouldScaleUp     = val.Count < 15,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"pairs={pairs.Count}, parallels={parallels.Count}, " +
                    $"baseAcc={baseAcc:P1}(POR=0%), " +
                    $"enhAcc={enhAcc:P1}(POR={enhPOR:P1})"
        });
    }

    private sealed record DependencyPair(string A, string B, int Expected);

    private static List<DependencyPair> GenerateDependencyPairs(int seed, int n)
    {
        var rng = new Random(seed);
        var templates = new DependencyPair[]
        {
            // SEQUENTIAL (A → B)
            new("Design the database schema", "Implement the data access layer", SEQUENTIAL),
            new("Build the authentication service", "Implement the protected routes", SEQUENTIAL),
            new("Create the API contracts", "Build the client that consumes them", SEQUENTIAL),
            new("Write the architecture document", "Implement the components it defines", SEQUENTIAL),
            new("Define the data model", "Create the migration scripts for it", SEQUENTIAL),
            new("Analyse the existing codebase", "Design the refactoring plan based on findings", SEQUENTIAL),
            new("Build the base model", "Fine-tune the adapter on project data", SEQUENTIAL),
            new("Set up the test infrastructure", "Write the integration tests that use it", SEQUENTIAL),
            // PARALLEL (A || B)
            new("Write the unit tests", "Write the documentation", PARALLEL),
            new("Implement the search feature", "Implement the notification feature", PARALLEL),
            new("Fix the login bug", "Fix the export bug", PARALLEL),
            new("Write tests for module A", "Write tests for module B", PARALLEL),
            new("Migrate the user data", "Migrate the product catalogue", PARALLEL),
            new("Review the API design", "Review the database schema", PARALLEL),
        };
        var result = new List<DependencyPair>();
        while (result.Count < n)
            result.Add(templates[rng.Next(templates.Length)]);
        return result;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

---

# E36 — FeedbackCorrector: a user's edit → which episode to update

## The hypothesis

From JOINT-REVIEW: "correction signal = exact words user said that caused the change."

When a user says "No, that's one task not three" —
this is an edit for EpisodeDecomposer, not for BugFix.
Correct routing improves exactly the component that made the mistake.

## Step 1 — Create `E36FeedbackCorrector.cs`

**Path:** `35.ExperimentsV2/Experiments/E36FeedbackCorrector.cs`

```csharp
namespace ExperimentsV2;

// E36: FeedbackCorrector — a user's edit → which component to update.
// Baseline:  update the last used component
// Enhanced:  K-NN on the tags of the edit → route to the correct one
// Metric:    routing_accuracy (6 components: E32-E37)
public sealed class E36FeedbackCorrector
{
    public const int DECOMPOSER   = 32; // "that's one task not three"
    public const int STOP_SIGNAL  = 33; // "this needs its own sub-step"
    public const int QUERY_MATCH  = 34; // "this is more like episode 5"
    public const int DEPENDENCY   = 35; // "these can run in parallel"
    public const int MERGER       = 37; // "use the second answer, not the first"

    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var examples = GenerateFeedbackExamples(seed: 42, n: tier * 40);
        var rng      = new Random(42);
        var shuffled = examples.OrderBy(_ => rng.Next()).ToList();
        int split    = (int)(shuffled.Count * 0.8);
        var train    = shuffled.Take(split).ToList();
        var val      = shuffled.Skip(split).ToList();

        var trainK = train.Select(x => (
            Tags:      FamilyCollapser.CollapseString(x.Correction),
            Component: x.TargetComponent)).ToList();

        // ── Baseline: always update DECOMPOSER (the most frequent) ──────────────
        var t0 = Stopwatch();
        int mostFreq = train.GroupBy(x => x.TargetComponent)
            .OrderByDescending(g => g.Count()).First().Key;
        int baseOk = val.Count(x => x.TargetComponent == mostFreq);
        double baseAcc = baseOk / (double)val.Count;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: K-NN ────────────────────────────────────────────────────
        var t1 = Stopwatch();
        int enhOk = val.Count(x =>
        {
            var qTags = FamilyCollapser.CollapseString(x.Correction);
            int predicted = trainK
                .OrderBy(t => TagDist(qTags, t.Tags))
                .Take(3)
                .GroupBy(t => t.Component)
                .OrderByDescending(g => g.Count())
                .First().Key;
            return predicted == x.TargetComponent;
        });
        double enhAcc = enhOk / (double)val.Count;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E36-FEEDBACK-CORRECTOR",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "routing_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = (double)val.Select(x => x.TargetComponent).Distinct().Count() / 5.0,
            ScalingSignalNote = "component_coverage (the share of components in val)",
            ShouldScaleUp     = val.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"trainN={train.Count}, valN={val.Count}, " +
                    $"baseAcc={baseAcc:P1}(freq={mostFreq}), enhAcc={enhAcc:P1}"
        });
    }

    private sealed record FeedbackExample(string Correction, int TargetComponent);

    private static List<FeedbackExample> GenerateFeedbackExamples(int seed, int n)
    {
        var rng = new Random(seed);
        var templates = new FeedbackExample[]
        {
            // → DECOMPOSER (number of sub-episodes)
            new("No, that's one task not three separate episodes", DECOMPOSER),
            new("These should be combined into a single step", DECOMPOSER),
            new("You split this into too many pieces — it's all one thing", DECOMPOSER),
            new("This needs to be broken down further into sub-steps", DECOMPOSER),
            // → STOP_SIGNAL (whether to stop or not)
            new("This should have its own dedicated sub-episode", STOP_SIGNAL),
            new("These are just execution steps, not separate episodes", STOP_SIGNAL),
            new("This is too granular — it doesn't need to be a separate step", STOP_SIGNAL),
            // → QUERY_MATCH (which episode was found)
            new("This is more like the migration problem, not the architecture problem", QUERY_MATCH),
            new("The closest example is the WordPress integration, not the business planning one", QUERY_MATCH),
            new("You matched this to the wrong previous episode", QUERY_MATCH),
            // → DEPENDENCY (order of execution)
            new("These two parts can run in parallel, you don't need to wait", DEPENDENCY),
            new("This has to finish before that one can start", DEPENDENCY),
            new("The order matters here — you can't reverse these steps", DEPENDENCY),
            // → MERGER (choice of the answer)
            new("Use the second answer, the first one missed the point", MERGER),
            new("Combine the two responses — each covers something the other missed", MERGER),
            new("The shorter answer was more accurate, ignore the longer one", MERGER),
        };
        var result = new List<FeedbackExample>();
        while (result.Count < n)
            result.Add(templates[rng.Next(templates.Length)]);
        return result;
    }

    private static double TagDist(List<string> a, List<string> b)
    {
        var sa = new HashSet<string>(a); var sb = new HashSet<string>(b);
        int i = sa.Count(x => sb.Contains(x));
        int u = sa.Count + sb.Count - i;
        return u == 0 ? 0 : 1.0 - (double)i / u;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

---

# E37 — MergerSynthesizer: several answers of agents → the best one

## The hypothesis

From the documents: three models (Qwen3.6 8B, Gemma 27B, Qwen3 4B) give different answers.
The answer with the greatest coverage of the query's predicates is the best one.

"Coverage" = how many predicates of the query are present in the answer.
Baseline: take the longest answer.
Enhanced: take the answer with the maximum coverage of predicates.

## Step 1 — Create `E37MergerSynthesizer.cs`

**Path:** `35.ExperimentsV2/Experiments/E37MergerSynthesizer.cs`

```csharp
namespace ExperimentsV2;

// E37: MergerSynthesizer — choose the best of several answers of agents.
// Baseline:  the longest answer (more = more complete?)
// Enhanced:  maximum coverage of the query's predicates
// Metric:    quality_selection_accuracy
//            (whether the best answer out of 3 was chosen correctly)
public sealed class E37MergerSynthesizer
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var testCases = GenerateTestCases(seed: 42, n: tier * 20);
        var rng       = new Random(42);
        var shuffled  = testCases.OrderBy(_ => rng.Next()).ToList();
        int split     = (int)(shuffled.Count * 0.8);
        var val       = shuffled.Skip(split).ToList();

        // ── Baseline: the longest ──────────────────────────────────────────
        var t0 = Stopwatch();
        int baseOk = val.Count(tc =>
        {
            int longest = tc.Responses.Select((r, i) => (Length: r.Length, Idx: i))
                .OrderByDescending(x => x.Length).First().Idx;
            return longest == tc.BestIdx;
        });
        double baseAcc = baseOk / (double)val.Count;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: coverage of predicates ────────────────────────────────────
        var t1 = Stopwatch();
        int enhOk = val.Count(tc =>
        {
            var qTags = FamilyCollapser.CollapseString(tc.Query).ToHashSet();
            int best  = tc.Responses
                .Select((resp, idx) =>
                {
                    var rTags = FamilyCollapser.CollapseString(resp).ToHashSet();
                    double coverage = qTags.Count > 0
                        ? qTags.Count(t => rTags.Contains(t)) / (double)qTags.Count : 0;
                    return (Coverage: coverage, Idx: idx);
                })
                .OrderByDescending(x => x.Coverage)
                .First().Idx;
            return best == tc.BestIdx;
        });
        double enhAcc     = enhOk / (double)val.Count;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E37-MERGER-SYNTHESIZER",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "quality_selection_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = val.Count(tc =>
                tc.Responses.Max(r => r.Length) != tc.Responses[tc.BestIdx].Length)
                / (double)val.Count,
            ScalingSignalNote = "length_mismatch_rate (the share of cases where the best ≠ the longest)",
            ShouldScaleUp     = val.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"testCases={testCases.Count}, val={val.Count}, " +
                    $"baseAcc={baseAcc:P1}, enhAcc={enhAcc:P1}"
        });
    }

    private sealed record MergeTestCase(
        string   Query,
        string[] Responses,   // 3 answers from different agents
        int      BestIdx);    // index of the correct answer (0,1,2)

    private static List<MergeTestCase> GenerateTestCases(int seed, int n)
    {
        var rng = new Random(seed);
        var templates = new MergeTestCase[]
        {
            // Query focused on null check; best answer covers null + validation
            new("Add null check to ValidateToken before accessing user properties",
                new[] {
                    "You should consider improving the error handling in this method.",  // off-topic
                    "Add if (token == null) return OperationResult.Fail before accessing token.Name.",  // correct
                    "The ValidateToken method is in UserService.cs and handles authentication." // describes but doesn't solve
                }, BestIdx: 1),

            // Query about decomposing task; best answer matches predicate profile
            new("Split the authentication feature into manageable sub-tasks",
                new[] {
                    "The authentication feature involves login, token management, and session handling. These can be separate tasks.",  // correct
                    "Authentication is a critical security component that needs careful implementation.", // no decomposition
                    "You will need to create a database table for sessions." // too specific
                }, BestIdx: 0),

            // Query about parallel work; best answer identifies parallelism
            new("Which parts of the migration can run at the same time?",
                new[] {
                    "Migration tasks are complex and should be planned carefully before starting.",
                    "The user data migration and the product catalogue migration are independent and can run in parallel.",  // correct
                    "You need to migrate the user data, then the product catalogue, then the orders."  // sequential (wrong)
                }, BestIdx: 1),

            // Shorter but more accurate
            new("What is the first step when rebuilding a system from scratch?",
                new[] {
                    "Start by understanding what the current system does and what problems it has before designing anything new.",  // correct — focused
                    "Rebuilding a system from scratch involves many phases: requirements gathering, architecture design, team planning, technology selection, prototype development, review cycles, and iterative implementation with continuous integration.",  // too broad
                    "You should use modern frameworks and ensure the new system has proper test coverage."  // generic
                }, BestIdx: 0),
        };
        var result = new List<MergeTestCase>();
        while (result.Count < n)
            result.Add(templates[rng.Next(templates.Length)]);
        return result;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
```

---

## Add all 6 to Dispatcher/Runner/ResultWriter

```csharp
// Dispatcher — 6 methods:
public OperationResult<ExperimentV2Result> RunE32(int tier = 1) => new E32EpisodeDecomposer().Run(tier);
public OperationResult<ExperimentV2Result> RunE33(int tier = 1) => new E33StopSignalDetector().Run(tier);
public OperationResult<ExperimentV2Result> RunE34(int tier = 1) => new E34EpisodeQueryMatcher().Run(tier);
public OperationResult<ExperimentV2Result> RunE35(
    IReadOnlyList<(string,string)> files, int tier=1) => new E35DependencyDetector().Run(tier);
public OperationResult<ExperimentV2Result> RunE36(int tier = 1) => new E36FeedbackCorrector().Run(tier);
public OperationResult<ExperimentV2Result> RunE37(int tier = 1) => new E37MergerSynthesizer().Run(tier);

// Runner ids: add "E32","E33","E34","E35","E36","E37"
// Runner switch:
// "E32" => _d.RunE32(tier),  "E33" => _d.RunE33(tier),
// "E34" => _d.RunE34(tier),  "E35" => _d.RunE35(ds.Files, tier),
// "E36" => _d.RunE36(tier),  "E37" => _d.RunE37(tier),

// ResultWriter: add all 6 names
```

---

## Expected results

| Exp | Baseline | Enhanced | Key signal |
|---|---|---|---|
| E32 | 38.9% (median=3) | ~55% | ±1 accuracy ≥ 88% |
| E33 | ~70% (rules) | ~85% | false_continue_rate ↓ |
| E34 | ~45% (keywords) | ~80% | hit@1 on 10 classes |
| E35 | 65% (always SEQ) | ~82% | parallel_opportunity ≥ 50% |
| E36 | ~30% (the most frequent) | ~70% | routing over 5 components |
| E37 | ~50% (the longest) | ~75% | length_mismatch_rate |

---

*E32-E37 plan v1.0 — OrchestratorModel · Subproject 15 · does not concern XIIGen*
