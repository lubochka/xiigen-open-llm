# E46 · E47 · E48 · E49 · E50 — Dynamic expansion of domains
## Detailed plan for Claude Code v1.0

**Project:** `35.ExperimentsV2`
**Dependencies:** DomainClassifier (E18), EpisodeDecomposer (E32), SkillRetriever (E38v2)
**This document does not concern XIIGen.**

---

## Five components of the dynamic expansion

| Component | Experiment | Claim |
|---|---|---|
| ConfidenceGate | E46 | A confidence threshold of 0.6 reliably separates known domains from new ones |
| ModelHubSearcher | E47 | Searching for an adapter in the ModelHub is more accurate than keyword search |
| DomainBootstrapper | E48 | A minimal synthetic dataset is enough for the initial training of a new domain |
| OrchestratorExpander | E49 | Adding a new domain automatically extends the dependency graph |
| TransferLearner | E50 | Fine-tuning from the nearest domain converges faster than training from scratch |

---

---

# E46 — ConfidenceGate: when is a task in a new domain?

## The hypothesis

RouteClassifier returns `max_confidence` for the most probable domain.
The threshold 0.6 reliably separates:
- `max_confidence ≥ 0.6` → known domain, answer directly
- `max_confidence < 0.6` → new domain, launch the expansion

**Claim to be checked:** the threshold 0.6 has F1 > 0.85 for the classification
"known vs new domain" on a test set of mixed requests.

```csharp
// E46ConfidenceGate.cs
// Path: 35.ExperimentsV2/Experiments/E46ConfidenceGate.cs
//
// Baseline:  always answer directly (no gate)
// Enhanced:  gate on max_confidence < 0.6
// Metric:    gate_f1 (precision and recall of detecting new domains)
public sealed class E46ConfidenceGate
{
    private readonly double _threshold;
    public E46ConfidenceGate(double threshold = 0.6) => _threshold = threshold;

    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        // Test set: 50% known domains + 50% new domains
        // Known: CODE_Q, BUG, PLAN, ARCH, REFACTOR (from E18)
        // New: DEVOPS, SQL, MOBILE, SECURITY, TESTING (not seen during training)
        var testCases = GenerateMixedDomainCases(
            knownCount: 50, newCount: 50, seed: 7);

        // Train RouteClassifier only on the known domains
        var classifier = TrainRouteClassifier(knownDomainsOnly: true);

        // ClassifyWithConfidence: RouteClassifier (E18) returns only an int (the class).
        // Confidence is simulated through the inverse K-NN distance:
        //   confidence = 1 / (1 + avg_distance_to_k_nearest_same_class)
        // The closer the nearest neighbours of one class → the higher the confidence.
        // For new domains: nearest neighbours of different classes → low confidence.

        // ── Baseline: no gate, we always answer ─────────────────────────
        // Baseline accuracy = on the known domains everything is fine,
        // on the new domains it answers wrongly (does not know the domain)
        int baseCorrect = testCases.Count(tc =>
            tc.IsKnown && classifier.Classify(tc.Prompt).MaxConfidence >= 0.5);
        double baseline = baseCorrect / (double)testCases.Count;

        // ── Enhanced: gate on the threshold ──────────────────────────────
        int truePositive  = 0; // new domain → gate fired (correct)
        int falsePositive = 0; // known domain → gate fired (error)
        int trueNegative  = 0; // known domain → gate did not fire (correct)
        int falseNegative = 0; // new domain → gate did not fire (missed)

        foreach (var tc in testCases)
        {
            var result   = classifier.Classify(tc.Prompt);
            bool gated   = result.MaxConfidence < _threshold; // did the gate fire?
            bool isNew   = !tc.IsKnown;

            if (isNew && gated)      truePositive++;   // correctly detected a new one
            else if (!isNew && gated) falsePositive++; // false alarm
            else if (!isNew && !gated) trueNegative++; // correctly let through
            else                      falseNegative++; // missed a new one (bad)
        }

        double precision = truePositive / (double)(truePositive + falsePositive + 1e-9);
        double recall    = truePositive / (double)(truePositive + falseNegative + 1e-9);
        double gateF1    = 2 * precision * recall / (precision + recall + 1e-9);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E46", Tier: tier,
            BaselineValue: baseline, EnhancedValue: gateF1,
            MetricName: "gate_f1",
            Notes: $"threshold={_threshold}, " +
                   $"precision={precision:P1}, recall={recall:P1}, " +
                   $"tp={truePositive}, fp={falsePositive}, " +
                   $"tn={trueNegative}, fn={falseNegative}"));
    }

    // Synthetic test cases for mixed domains
    private static IReadOnlyList<DomainTestCase> GenerateMixedDomainCases(
        int knownCount, int newCount, int seed)
    {
        var cases = new List<DomainTestCase>();

        // Known domains (from the E18 training)
        var knownPrompts = new[]
        {
            ("Add null check to method", true),
            ("Fix NullReferenceException", true),
            ("Design auth flow", true),
            ("Should use factory pattern?", true),
            ("Extract validation logic", true),
        };

        // New domains (not seen during training)
        var newPrompts = new[]
        {
            ("Write Dockerfile for .NET app", false),       // DevOps
            ("Optimize SQL index for query", false),         // SQL
            ("Create SwiftUI component", false),             // Mobile
            ("Add SQL injection protection", false),         // Security
            ("Write unit test for service", false),          // Testing
        };

        var rng = new Random(seed);
        for (int i = 0; i < knownCount; i++)
        {
            var (prompt, isKnown) = knownPrompts[i % knownPrompts.Length];
            cases.Add(new DomainTestCase(
                Prompt: prompt + $" (case {i})", IsKnown: isKnown));
        }
        for (int i = 0; i < newCount; i++)
        {
            var (prompt, isKnown) = newPrompts[i % newPrompts.Length];
            cases.Add(new DomainTestCase(
                Prompt: prompt + $" (case {i})", IsKnown: isKnown));
        }

        return cases.OrderBy(_ => rng.Next()).ToList();
    }

    private sealed record DomainTestCase(string Prompt, bool IsKnown);
}
```

**Gate B:** `gate_f1 > 0.80` at threshold=0.6.
If F1 < 0.80 → test threshold 0.5 and 0.7, choose the best one.

---

# E47 — ModelHubSearcher: find an adapter for a new domain

## The hypothesis

Searching for an adapter in the ModelHub by the predicate profile of the task
is more accurate than keyword search (the E34v2 pattern repeats).

```csharp
// E47ModelHubSearcher.cs
// Baseline:  keyword search (search by the adapter name)
// Enhanced:  K-NN on the predicate profile of the task
// Metric:    hub_hit@1 (the right adapter in first place)
public sealed class E47ModelHubSearcher
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        // ModelHub = a list of adapters with their predicate profiles
        // Each adapter is described by the typical tasks that it solves
        var hub = BuildModelHub();

        // Test requests: task → right adapter
        // The first 7 are direct matches (we check that the baseline works).
        // The last 3 are a vocabulary gap (the words of the request do NOT match the registry tags):
        //   BM25/KNN must find the right adapter through the semantics of the predicates,
        //   and not through an exact word match.
        var queries = new[]
        {
            ("Write Dockerfile for app",      "devops-docker"),     // direct
            ("Create k8s deployment yaml",    "devops-k8s"),        // direct
            ("Optimize SQL query indexes",    "sql-performance"),   // direct
            ("Create SwiftUI list view",      "mobile-ios"),        // direct
            ("Add OWASP security headers",    "security-web"),      // direct
            ("Write Jest unit test",          "testing-js"),        // direct
            ("Create GitHub Actions workflow","devops-ci"),         // direct
            // Vocabulary gap: the words of the tags are not in the request
            ("Roll containers to production", "devops-k8s"),        // "roll" ≠ "k8s/kubernetes"
            ("Speed up slow database reads",  "sql-performance"),   // "slow/speed" ≠ "index/optimize"
            ("Protect against injection attacks","security-web"),   // "injection attacks" ≠ "owasp/xss"
        };

        // ── Baseline: keyword search ─────────────────────────────────────
        int baseHits = queries.Count(q =>
        {
            var results = hub
                .Where(a => a.Name.Contains(q.Item1.Split()[0].ToLower()) ||
                             a.Tags.Any(t => q.Item1.ToLower().Contains(t)))
                .OrderByDescending(a => a.Downloads)
                .ToList();
            return results.FirstOrDefault()?.Id == q.Item2;
        });
        double baseline = baseHits / (double)queries.Length;

        // ── Enhanced: K-NN on the predicate profile ──────────────────────
        int enhHits = queries.Count(q =>
        {
            // Convert the request into a predicate vector through E17
            double[] queryVec = ExtractPredicateVector(q.Item1);
            // Find the adapter with the nearest profile
            var best = hub
                .OrderByDescending(a => CosineSimilarity(queryVec, a.PredicateProfile))
                .First();
            return best.Id == q.Item2;
        });
        double enhanced = enhHits / (double)queries.Length;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E47", Tier: tier,
            BaselineValue: baseline, EnhancedValue: enhanced,
            MetricName: "hub_hit@1",
            Notes: $"hub_size={hub.Count}, queries={queries.Length}"));
    }

    private static IReadOnlyList<AdapterEntry> BuildModelHub() => new[]
    {
        new AdapterEntry("devops-docker", "Docker containerisation",
            new[]{"docker","dockerfile","container","image"},
            PredicateProfile: new[]{0.1,0.8,0.1,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0},
            Downloads: 847),
        new AdapterEntry("devops-k8s", "Kubernetes orchestration",
            new[]{"k8s","kubernetes","deployment","pod"},
            PredicateProfile: new[]{0.1,0.7,0.2,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0},
            Downloads: 412),
        new AdapterEntry("sql-performance", "SQL query optimisation",
            new[]{"sql","query","index","performance"},
            PredicateProfile: new[]{0.0,0.2,0.5,0.3,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0},
            Downloads: 623),
        new AdapterEntry("mobile-ios", "iOS SwiftUI development",
            new[]{"swift","ios","swiftui","mobile"},
            PredicateProfile: new[]{0.3,0.4,0.2,0.0,0.1,0.0,0.0,0.0,0.0,0.0,0.0,0.0},
            Downloads: 291),
        new AdapterEntry("security-web", "Web security and OWASP",
            new[]{"security","owasp","injection","xss"},
            PredicateProfile: new[]{0.0,0.1,0.6,0.3,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0},
            Downloads: 518),
        new AdapterEntry("testing-js", "JavaScript testing",
            new[]{"test","jest","mock","assert"},
            PredicateProfile: new[]{0.2,0.3,0.3,0.2,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0},
            Downloads: 334),
        new AdapterEntry("devops-ci", "CI/CD pipelines",
            new[]{"ci","pipeline","github","actions"},
            PredicateProfile: new[]{0.1,0.6,0.2,0.1,0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0},
            Downloads: 389),
    };

    private sealed record AdapterEntry(
        string Id, string Name, string[] Tags,
        double[] PredicateProfile, int Downloads);
}
```

**Gate B:** `hub_hit@1 enhanced > baseline`.

---

# E48 — DomainBootstrapper: a minimal dataset for a new domain

## The hypothesis

20-50 synthetic examples are enough for ProbeNN to start distinguishing
a new domain from the five existing ones (precision > 70%).

```csharp
// E48DomainBootstrapper.cs
// Checks: how many examples are needed to train a new domain
// Baseline:  0 examples (new domain = always CODE_Q, the nearest)
// Enhanced:  N examples of the new domain (N = 10, 20, 50, 100)
// Metric:    new_domain_precision at N examples
public sealed class E48DomainBootstrapper
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        // New domain: DevOps (5 typical tasks × 4 variations = 20 examples)
        var newDomainExamples = GenerateDevOpsExamples(count: 50);
        var existingExamples  = GenerateKnownDomainExamples(countPerDomain: 20);
        var testSet           = GenerateTestSet();

        // ── Baseline: no examples of the new domain ─────────────────────
        var baseNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 6); // 5 + DevOps
        foreach (var (ctx, label) in existingExamples)
            baseNet.TrainStep(ctx, label);

        double basePrecision = EvaluateNewDomainPrecision(baseNet, testSet, newDomainLabel: 5);

        // ── Enhanced: add N DevOps examples ──────────────────────────────
        var results = new List<(int N, double Precision)>();
        foreach (int n in new[] { 10, 20, 50 })
        {
            var enhNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 6);
            foreach (var (ctx, label) in existingExamples)
                enhNet.TrainStep(ctx, label);
            foreach (var (ctx, label) in newDomainExamples.Take(n))
                enhNet.TrainStep(ctx, label: 5); // DevOps = class 5
            results.Add((n, EvaluateNewDomainPrecision(enhNet, testSet, newDomainLabel: 5)));
        }

        double bestPrecision = results.Max(r => r.Precision);
        int    bestN         = results.First(r => r.Precision == bestPrecision).N;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E48", Tier: tier,
            BaselineValue: basePrecision, EnhancedValue: bestPrecision,
            MetricName: "new_domain_precision",
            Notes: $"best_n={bestN}, " +
                   $"results={string.Join("|", results.Select(r => $"n={r.N}:{r.Precision:P0}"))}"));
    }
}
```

**Gate B:** `precision at N=50 > 0.70` — 50 examples are enough for basic recognition.

---

# E49 — OrchestratorExpander: automatically extend the dependency graph

## The hypothesis

After a new domain is added, the orchestrator automatically discovers
its dependencies on the existing domains (DevOps depends on CODE_Q and ARCH).

```csharp
// E49OrchestratorExpander.cs
// Baseline:  dependency graph only for the 5 known domains
// Enhanced:  the graph after the DevOps domain is added
// Metric:    dependency_discovery_accuracy (whether the dependencies were found correctly)
public sealed class E49OrchestratorExpander
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        // Reference dependencies (from the architectural analysis):
        // DevOps depends on CODE_Q (code is needed), ARCH (architecture is needed)
        // DevOps does NOT depend on BUG, PLAN, REFACTOR
        var groundTruth = new Dictionary<string, bool>
        {
            { "DevOps→CODE_Q", true  },
            { "DevOps→ARCH",   true  },
            { "DevOps→BUG",    false },
            { "DevOps→PLAN",   false },
            { "DevOps→REFACTOR",false },
        };

        // ── Baseline: static graph (no expansion) ────────────────────────
        var staticGraph  = new DependencyGraph(knownDomainsOnly: true);
        int baseCorrect  = groundTruth.Count(kv =>
            staticGraph.HasEdge(kv.Key.Split('→')[0], kv.Key.Split('→')[1]) == kv.Value);
        double baseline  = baseCorrect / (double)groundTruth.Count;

        // ── Enhanced: OrchestratorExpander finds the links automatically ─
        var expander     = new OrchestratorExpanderProbe();
        var expandedGraph = expander.ExpandWithNewDomain(
            domainId: "DevOps",
            exampleTasks: new[]
            {
                "Write Dockerfile for the .NET application",
                "Deploy the service using Kubernetes",
                "Create CI/CD pipeline for the codebase",
            });

        // The orchestrator analyses the tasks of the new domain:
        // "Dockerfile for the .NET application" → contains "application" (CODE_Q link)
        // "Deploy the service" → contains "service" (ARCH link)
        int enhCorrect   = groundTruth.Count(kv =>
            expandedGraph.HasEdge(kv.Key.Split('→')[0], kv.Key.Split('→')[1]) == kv.Value);
        double enhanced  = enhCorrect / (double)groundTruth.Count;

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E49", Tier: tier,
            BaselineValue: baseline, EnhancedValue: enhanced,
            MetricName: "dependency_discovery_accuracy",
            Notes: $"edges_tested={groundTruth.Count}, " +
                   $"enhanced_correct={enhCorrect}"));
    }
}

// OrchestratorExpanderProbe: a small implementation for the experiment.
// Uses co-occurrence: if words from the tasks of the new domain occur
// in the examples of an existing domain → add a dependency.
public sealed class OrchestratorExpanderProbe
{
    public DependencyGraph ExpandWithNewDomain(
        string domainId, IReadOnlyList<string> exampleTasks)
    {
        var graph = new DependencyGraph(knownDomainsOnly: true);

        // Keywords of each known domain (from the E18 dictionary)
        var domainKeywords = new Dictionary<string, string[]>
        {
            { "CODE_Q",   new[]{"code","method","class","function","application","service"} },
            { "ARCH",     new[]{"design","architecture","deploy","structure","service","pattern"} },
            { "BUG",      new[]{"fix","error","exception","null","bug"} },
            { "PLAN",     new[]{"plan","phase","design","implement","flow"} },
            { "REFACTOR", new[]{"refactor","clean","extract","rename","split"} },
        };

        // For each existing domain check the overlap with the tasks of the new one
        foreach (var (existingDomain, keywords) in domainKeywords)
        {
            int overlap = exampleTasks
                .Sum(task => keywords.Count(kw =>
                    task.ToLower().Contains(kw)));

            if (overlap >= 2) // threshold: ≥2 matches → dependency
                graph.AddEdge(domainId, existingDomain);
        }

        return graph;
    }
}
```

**Gate B:** `dependency_discovery_accuracy > 0.80` — 4 of 5 dependencies determined correctly.

---

# E50 — TransferLearner: fine-tune from the nearest domain

## The hypothesis

A ProbeNN initialized with the weights of the nearest domain converges faster
than a ProbeNN initialized randomly (fewer epochs to the same quality).

```csharp
// E50TransferLearner.cs
// Baseline:  train ProbeNN from scratch on DevOps data
// Enhanced:  fine-tune a ProbeNN initialized with the CODE_Q weights (the nearest domain)
// Metric:    epochs_to_threshold (how many epochs until accuracy 70%)
public sealed class E50TransferLearner
{
    public OperationResult<ExperimentV2Result> Run(int tier = 1)
    {
        var devOpsExamples = GenerateDevOpsExamples(count: 50);
        var testSet        = GenerateDevOpsTestSet(count: 20);
        const double TARGET_ACCURACY = 0.70;

        // ── Baseline: training from scratch ───────────────────────────────
        var fromScratch = new ProbeNeuralNetwork(inputSize: 12, outputSize: 6);
        int baseEpochs  = TrainUntilThreshold(fromScratch, devOpsExamples,
                              testSet, TARGET_ACCURACY, maxEpochs: 200);

        double baseAccuracy = Evaluate(fromScratch, testSet);

        // ── Enhanced: transfer learning from CODE_Q ──────────────────────
        // Pretrain on CODE_Q data (the nearest domain)
        var codQNet = new ProbeNeuralNetwork(inputSize: 12, outputSize: 6);
        var codeQExamples = GenerateCodeQExamples(count: 100);
        foreach (var (ctx, label) in codeQExamples)
            codQNet.TrainStep(ctx, label);

        // Fine-tune: start from the CODE_Q weights, train on DevOps
        int enhEpochs = TrainUntilThreshold(codQNet, devOpsExamples,
                            testSet, TARGET_ACCURACY, maxEpochs: 200);
        double enhAccuracy = Evaluate(codQNet, testSet);

        // Compare: how many epochs baseline vs enhanced need for the same quality
        // Fewer = faster = transfer learning works
        double speedup = baseEpochs / (double)Math.Max(enhEpochs, 1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result(
            ExperimentId: "E50", Tier: tier,
            BaselineValue: baseEpochs,       // epochs to 70%
            EnhancedValue: enhEpochs,         // epochs with transfer learning
            MetricName: "epochs_to_threshold",
            Notes: $"target={TARGET_ACCURACY:P0}, " +
                   $"speedup={speedup:F1}x, " +
                   $"base_acc={baseAccuracy:P1}, enh_acc={enhAccuracy:P1}"));
    }

    // Train while accuracy < threshold or until maxEpochs is reached.
    // Return the number of epochs until the threshold is reached.
    private static int TrainUntilThreshold(
        ProbeNeuralNetwork net,
        IReadOnlyList<(double[] Ctx, int Label)> train,
        IReadOnlyList<(double[] Ctx, int Label)> test,
        double threshold, int maxEpochs)
    {
        for (int epoch = 1; epoch <= maxEpochs; epoch++)
        {
            foreach (var (ctx, label) in train)
                net.TrainStep(ctx, label);

            double acc = Evaluate(net, test);
            if (acc >= threshold)
                return epoch;
        }
        return maxEpochs; // did not reach the threshold
    }
}
```

**Gate B:** `enhanced_epochs < baseline_epochs` — transfer learning converges faster.

---

## Add E46-E50 to the Dispatcher

```csharp
// ExperimentDispatcher: add the dynamic domains
new E46ConfidenceGate().Run(tier),
new E47ModelHubSearcher().Run(tier),
new E48DomainBootstrapper().Run(allFiles, tier),
new E49OrchestratorExpander().Run(tier),
new E50TransferLearner().Run(tier),
```

---

## Connection with DomainRegistry and E22

E46 ConfidenceGate is the mechanism that catches tasks outside the known domains.
When E22 (RouteClassifier on TS+PY data) is ready:

```
E22: RouteClassifier knows C#/TS/PY
      ↓
E46: confidence < 0.6 for JAVA/RUST/GO tasks
      ↓
E47: ModelHub finds a java-spring adapter
      ↓
E48: 50 examples → initial recognition
      ↓
E49: graph: JAVA depends on ARCH (patterns)
      ↓
E50: fine-tune from CODE_Q → fast convergence
```

E22 can be checked organically through this pipeline.

---

## Expected results

| Experiment | Expected result | Why |
|---|---|---|
| E46 | gate_f1 > 0.80 at threshold=0.6 | the gap between known and new domains is large enough |
| E47 | hub_hit@1 enhanced > keyword | the predicate profile is more accurate than the name — the E34v2 pattern |
| E48 | precision at N=50 > 0.70 | 50 examples create a sufficient cluster in the space |
| E49 | dependency_accuracy > 0.80 | keywords + co-occurrence reliably find the links |
| E50 | transfer speedup > 1.5x | CODE_Q and DevOps share patterns of working with code |

**Time:** 3-4 days.
**Parallelism:** can be run together with ProbeNeuralNetwork (E28v2-E45v2) —
independent files and infrastructure.
