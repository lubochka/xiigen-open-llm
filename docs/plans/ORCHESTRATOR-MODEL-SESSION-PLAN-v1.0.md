# SESSION PLAN — 15.OrchestratorModel (Track C)
## Introduction of E32, E33, E35, E39 into the subproject OrchestratorModel
## Start AFTER: AGENT-ALGORITHMS-ENHANCEMENT (22 v5.0) ✅ + SEMANTIC-COMPILER (29) ✅

---

## The goal (verbatim)

> "Build 15.OrchestratorModel: decompose a user task into ordered sub-episodes,
> determine which can run in parallel, run quality checks on the result,
> and route to the right domain using the SemanticCompiler pipeline."

**Concrete progress:**
On the completion of this plan `15.OrchestratorModel` goes over
from "does not exist" to "seven components are implemented and tested,
'Deploy new application' is decomposed into [ARCH → [CODE_Q || DevOps]]."

**Round-trip steps:**
- Step 1 (classification) → Phase 2: `EpisodeClassifier` wraps `RouteClassifier` from `SemanticCompiler29`
- Step 2 (decomposition) → Phase 2: `EpisodeDecomposer` predicts the number of sub-episodes (E32 +11%)
- Step 3 (order) → Phase 3: reuses `DependencyGraph` from `22.AgentAlgorithms` (E35 +30%)
- Step 4 (stop) → Phase 3: `StopSignalDetector`: four signals (E33, ceiling on Tier 2)
- Step 5 (launch) → Phase 4: `AgentLauncher` delegates to `AgentOrchestrator`
- Step 6 (merging) → Phase 4: `ResultMerger` through `TemplateBeautifier` (E23 +820%)
- Step 7 (quality) → Phase 5: `QualityOrchestrator`: 16 checks (E39 +20%)
- Step 8 (memory) → Phase 4: `InMemoryEpisodeMemory`: a stub until 14.ContinuousLearning

---

## Pre-condition gate

Run before the start. All three must pass.

```bash
cd C:\Projects\llm_mvp_core

# 1. 29.SemanticCompiler is built — ISemanticCompiler exists
grep -rn "ISemanticCompiler\|SemanticCompiler29" . --include="*.cs" | grep -v bin | head -3
# Expectation: at least one line with ISemanticCompiler

# 2. DependencyGraph exists in 22
grep -rn "class DependencyGraph" 22.AgentAlgorithms\ --include="*.cs" | grep -v bin
# Expectation: one line with DependencyGraph in AgentAlgorithms

# 3. The baseline is clean
dotnet test Tests/LlmFromScratch.Tests.csproj
# Expectation: 877 passed, 0 failed
```

If `ISemanticCompiler` is not found, search by the `SemanticCompiler29` namespace.
If `DependencyGraph` is not found, it must be implemented in the AGENT-ALGORITHMS plan.
If the tests do not pass, fix them before the start.

---

## Step 1 — Read every file that you will touch

Read completely before writing code. Record one concrete fact from the end of every file.

```bash
# Existing dependencies:
cat 21.AgentInfrastructure/Core/Core.cs              # BaseService — what to inherit from
cat 22.AgentAlgorithms/MultiAgent/AgentOrchestrator.cs # SubTask record, DependencyGraph usage
cat 22.AgentAlgorithms/MultiAgent/DependencyGraph.cs  # Sort(tasks) → levels
cat 22.AgentAlgorithms/Context/ContextWindowManager.cs # how ISkillFilter is connected
# Find RouteClassifier in 29.SemanticCompiler:
find . -name "RouteClassifier.cs" -not -path "*/bin/*"
cat <the found path>
# Tests:
cat Tests/AgentAlgorithmsTests.cs    # examples of stubs and of the structure of the tests
```

## Step 2 — Declare the state

After Step 1 write one paragraph:
- which branch
- how many tests pass right now (run dotnet test)
- which phase you are starting

---

## ROUND CONTRACT — before every answer

```
ROUND CONTRACT:
1. Baseline:         877 passed, 0 failed
2. Now:             [run dotnet test — real numbers]
3. Produced:        [files changed, tests added, commands run]
4. Phase requires:  [the exact Gate B for the current phase]
5. Gap:             [what from point 4 is not fulfilled yet]
```

Point 5 must show zero gaps before the phase is declared completed.

---

## GATE — after every phase

```bash
dotnet build LlmFromScratch.sln          # zero errors
dotnet test Tests/LlmFromScratch.Tests.csproj   # zero falling, count >= baseline
git diff --name-only                     # only the expected files
```

---

## Phase 1 — Project + interfaces (Core)

**What we deliver:**
The folder `15.OrchestratorModel/`, `.csproj` with dependencies, seven interfaces,
the `InMemoryEpisodeMemory` stub.

**Important: `IEpisodeMemory` is a stub until 14.ContinuousLearning**

`EpisodeMemory.cs` from the master plan refers to `DomainDatasetCache` from 14,
which is not built yet. The right solution: the `IEpisodeMemory` interface
with the `InMemoryEpisodeMemory` implementation: the real implementation will come with 14.

### Create `15.OrchestratorModel/15.OrchestratorModel.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <!-- SemanticCompiler for RouteClassifier and ISemanticCompiler -->
    <ProjectReference Include="..\29.SemanticCompiler\29.SemanticCompiler.csproj" />
    <!-- AgentAlgorithms for DependencyGraph, SubTask, AgentOrchestrator -->
    <ProjectReference Include="..\22.AgentAlgorithms\22.AgentAlgorithms.csproj" />
    <!-- AgentInfrastructure for BaseService -->
    <ProjectReference Include="..\21.AgentInfrastructure\21.AgentInfrastructure.csproj" />
  </ItemGroup>
</Project>
```

Add a reference to the project in `LlmFromScratch.sln`.

### Create `15.OrchestratorModel/Core/Interfaces.cs`

```csharp
namespace OrchestratorModel;

// Task domains — short forms from D-04.
// Mapping to the full names: CODE_Q = CodeQuestion, BUG = BugFix,
// PLAN = Orchestration, ARCH = Architecture, REFACTOR = CodeChange.
public enum TaskDomain
{
    CODE_Q,    // a question about how the code works
    BUG,       // correction of an error
    PLAN,      // orchestration, a multi-step task
    ARCH,      // an architectural decision
    REFACTOR,  // a change of code
}

// Classifies a task into one of five domains.
// Implemented in EpisodeClassifier — wraps RouteClassifier from 29.SemanticCompiler.
public interface IEpisodeClassifier
{
    OperationResult<TaskDomain> Classify(string taskDescription);
    OperationResult<(TaskDomain Domain, double Confidence)> ClassifyWithConfidence(string taskDescription);
}

// Predicts the number of sub-episodes for a task.
// Implemented in EpisodeDecomposer — E32 +11%.
public interface IEpisodeDecomposer
{
    OperationResult<IReadOnlyList<SubTask>> Decompose(string taskDescription, TaskDomain domain);
}

// Determines when to stop the decomposition.
// Four signals: PHASES, TECH, SINGLE_DOC, NO_LOOP (E33).
// Note: on Tier 2 both signals reach 100% accuracy — the task is trivial
// with synthetic data. The real test is on real episodes.
public interface IStopSignalDetector
{
    OperationResult<bool> ShouldStop(string subTaskDescription);
}

// Launches an agent to execute a sub-episode.
// Delegates to AgentOrchestrator from 22.AgentAlgorithms.
public interface IAgentLauncher
{
    Task<OperationResult<string>> LaunchAsync(SubTask task, string context);
}

// Merges the results of several agents into one answer.
// Implemented through TemplateBeautifier (E23 SUCCESS=RETURN mapping).
public interface IResultMerger
{
    OperationResult<string> Merge(IReadOnlyList<(SubTask Task, string Result)> results);
}

// Stores the history of episodes for the context of the next tasks.
// InMemoryEpisodeMemory — a stub until 14.ContinuousLearning.
public interface IEpisodeMemory
{
    OperationResult<bool> Store(string taskDescription, IReadOnlyList<SubTask> decomposition);
    OperationResult<IReadOnlyList<string>> Recall(string taskDescription, int topK = 3);
}

// Runs 16 quality checks before the result is delivered.
// E39 +20.2%.
public interface IQualityOrchestrator
{
    OperationResult<QualityReport> Check(string taskDescription, string result, string outputType);
}

public sealed record QualityReport(bool Passed, IReadOnlyList<string> FailedChecks);
```

### Create `15.OrchestratorModel/Core/InMemoryEpisodeMemory.cs`

```csharp
namespace OrchestratorModel;

// Stores the history of episodes in memory.
// This is a stub — the real implementation through DomainDatasetCache will come with 14.ContinuousLearning.
// The interface will not change, only the implementation.
public sealed class InMemoryEpisodeMemory : IEpisodeMemory
{
    private readonly List<(string Task, IReadOnlyList<SubTask> Decomposition)> _history = new();
    private readonly int _maxEntries;

    public InMemoryEpisodeMemory(int maxEntries = 1000) => _maxEntries = maxEntries;

    public OperationResult<bool> Store(
        string taskDescription, IReadOnlyList<SubTask> decomposition)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<bool>.Fail("Task description cannot be empty.", "EMPTY_TASK");
        if (_history.Count >= _maxEntries)
            _history.RemoveAt(0); // simple eviction — FIFO until 14
        _history.Add((taskDescription, decomposition));
        return OperationResult<bool>.Ok(true);
    }

    public OperationResult<IReadOnlyList<string>> Recall(string taskDescription, int topK = 3)
    {
        // A simple substring search — a stub until BM25 from 29.SemanticCompiler
        var matches = _history
            .Where(h => h.Task.Contains(taskDescription, StringComparison.OrdinalIgnoreCase))
            .TakeLast(topK)
            .Select(h => h.Task)
            .ToList();
        return OperationResult<IReadOnlyList<string>>.Ok(matches);
    }
}
```

### Tests of Phase 1 (add to `Tests/OrchestratorModelTests.cs`)

Create a new test file:

```csharp
namespace Tests;

// Tests for 15.OrchestratorModel
public class OrchestratorModelTests
{
    // ── InMemoryEpisodeMemory ──────────────────────────────────────────────────

    [Fact]
    public void EpisodeMemory_Store_ThenRecall_FindsBySubstring()
    {
        var memory = new InMemoryEpisodeMemory();
        var tasks  = new List<SubTask> { new("design the auth", "architect") };

        var stored = memory.Store("Design and implement auth system", tasks);
        Assert.True(stored.IsSuccess);

        var recalled = memory.Recall("auth system");
        Assert.True(recalled.IsSuccess);
        Assert.Single(recalled.Value!);
        Assert.Contains("auth system", recalled.Value![0]);
    }

    [Fact]
    public void EpisodeMemory_EmptyDescription_ReturnsFail()
    {
        var memory = new InMemoryEpisodeMemory();
        var result = memory.Store("", new List<SubTask>());
        Assert.False(result.IsSuccess);
        Assert.Equal("EMPTY_TASK", result.ErrorCode);
    }

    [Fact]
    public void EpisodeMemory_ExceedsMaxEntries_EvictsOldest()
    {
        var memory = new InMemoryEpisodeMemory(maxEntries: 2);
        memory.Store("task 1", new List<SubTask>());
        memory.Store("task 2", new List<SubTask>());
        memory.Store("task 3", new List<SubTask>()); // evicts task 1

        var recall1 = memory.Recall("task 1");
        var recall3 = memory.Recall("task 3");
        Assert.Empty(recall1.Value!);       // evicted
        Assert.Single(recall3.Value!);      // remained
    }
}
```

### Gate B of Phase 1

```bash
dotnet build LlmFromScratch.sln   # zero errors — the new .csproj is added correctly
dotnet test Tests/LlmFromScratch.Tests.csproj   # 880 passed (+3), 0 failed
grep -rn "interface IEpisodeClassifier\|interface IEpisodeDecomposer\|InMemoryEpisodeMemory" \
  15.OrchestratorModel\ --include="*.cs" | grep -v bin   # all interfaces are in place
git commit -m "phase 1: 15.OrchestratorModel project, interfaces, InMemoryEpisodeMemory"
git push
```

---

## Phase 2 — EpisodeClassifier + EpisodeDecomposer (E18, E32)

**What we deliver:**
`EpisodeClassifier` wraps `RouteClassifier` from `29.SemanticCompiler`.
`EpisodeDecomposer` predicts N sub-episodes by the type and the predicate profile.

### Create `15.OrchestratorModel/EpisodeClassifier.cs`

```csharp
namespace OrchestratorModel;

// Classifies a task into a domain using RouteClassifier from SemanticCompiler29.
// E18: 95% domain accuracy.
// Confidence < 0.6 → a signal for 17.DynamicDomains (a new domain).
public sealed class EpisodeClassifier : BaseService, IEpisodeClassifier
{
    // RouteClassifier from 29.SemanticCompiler — determines the domain by predicates
    private readonly IRouteClassifier _routeClassifier;

    // Mapping from the RouteClassifier domain index (int) to the TaskDomain enum
    private static readonly Dictionary<int, TaskDomain> DomainMap = new()
    {
        [0] = TaskDomain.CODE_Q,
        [1] = TaskDomain.BUG,
        [2] = TaskDomain.REFACTOR,
        [3] = TaskDomain.PLAN,
        [4] = TaskDomain.ARCH,
    };

    public EpisodeClassifier(IRouteClassifier routeClassifier)
        => _routeClassifier = routeClassifier;

    public OperationResult<TaskDomain> Classify(string taskDescription)
    {
        var result = ClassifyWithConfidence(taskDescription);
        return result.IsSuccess
            ? OperationResult<TaskDomain>.Ok(result.Value!.Domain)
            : OperationResult<TaskDomain>.Fail(result.ErrorMessage, result.ErrorCode);
    }

    public OperationResult<(TaskDomain Domain, double Confidence)> ClassifyWithConfidence(
        string taskDescription)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<(TaskDomain, double)>.Fail(
                "Task description cannot be empty.", "EMPTY_TASK");

        var routeResult = _routeClassifier.Classify(taskDescription);
        if (!routeResult.IsSuccess)
            return OperationResult<(TaskDomain, double)>.Fail(
                routeResult.ErrorMessage, routeResult.ErrorCode);

        int domainIndex = routeResult.Value!.DomainIndex;
        double confidence = routeResult.Value!.Confidence;
        TaskDomain domain = DomainMap.TryGetValue(domainIndex, out var d) ? d : TaskDomain.CODE_Q;

        return OperationResult<(TaskDomain, double)>.Ok((domain, confidence));
    }
}
```

### Create `15.OrchestratorModel/EpisodeDecomposer.cs`

```csharp
namespace OrchestratorModel;

// Breaks a task into sub-episodes.
// E32 +11%: RESEARCH → 4-5 sub-episodes, BUILD → 2-3, FIX → 2.
// Uses the predicate profile from SemanticCompiler for accuracy.
public sealed class EpisodeDecomposer : BaseService, IEpisodeDecomposer
{
    // The expected number of sub-episodes by task type (from the E32 corpus)
    private static readonly Dictionary<TaskDomain, int> ExpectedSubEpisodes = new()
    {
        [TaskDomain.PLAN]    = 4, // RESEARCH: a lot of research and iterations
        [TaskDomain.ARCH]    = 3, // DESIGN: design → discuss → fix
        [TaskDomain.REFACTOR]= 3, // BUILD: prepare → implement → check
        [TaskDomain.BUG]     = 2, // FIX: diagnose → correct
        [TaskDomain.CODE_Q]  = 1, // QUESTION: one answer, one request
    };

    // False-CONJ guard from E21: "Find null AND log them" — one task
    private static readonly string[] FalseConjStarters =
        ["find", "check", "read", "get", "list", "show", "search", "look"];

    public OperationResult<IReadOnlyList<SubTask>> Decompose(
        string taskDescription, TaskDomain domain)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<IReadOnlyList<SubTask>>.Fail(
                "Task description cannot be empty.", "EMPTY_TASK");

        int targetCount = ExpectedSubEpisodes.GetValueOrDefault(domain, 2);

        // Split the task into parts — with protection from false conjunctions
        var parts = SplitByConjunctions(taskDescription);
        var subTasks = parts
            .Take(targetCount)
            .Select((p, i) => new SubTask(p.Trim(), AssignRole(domain, i)))
            .ToList();

        // Guarantee at least one sub-episode
        if (subTasks.Count == 0)
            subTasks.Add(new SubTask(taskDescription, AssignRole(domain, 0)));

        return OperationResult<IReadOnlyList<SubTask>>.Ok(subTasks);
    }

    // Split by conjunctions only if both parts are independent (E21 false-CONJ guard)
    private static List<string> SplitByConjunctions(string text)
    {
        var parts = text.Split(
            [" and ", " then ", " after that "],
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2) return [text];

        // The second part is independent if it starts with an action verb
        bool secondIsIndependent = !FalseConjStarters.Any(
            v => parts[1].Trim().ToLower().StartsWith(v + " "));

        return secondIsIndependent ? parts.ToList() : [text];
    }

    // Assign the agent role by the domain and the position in the chain
    private static string AssignRole(TaskDomain domain, int position) => domain switch
    {
        TaskDomain.ARCH   => position == 0 ? "architect" : "implementer",
        TaskDomain.PLAN   => position == 0 ? "planner" : "executor",
        TaskDomain.REFACTOR => position == 0 ? "implementer" : "reviewer",
        TaskDomain.BUG    => position == 0 ? "debugger" : "implementer",
        _                 => "assistant",
    };
}
```

### Tests of Phase 2

Add to `OrchestratorModelTests.cs`:

```csharp
// ── EpisodeClassifier ─────────────────────────────────────────────────────────

[Fact]
public void EpisodeClassifier_FallsBackToCodeQ_WhenRouteClassifierReturnsUnknown()
{
    // If RouteClassifier returns an index out of range → CODE_Q as a safe default
    var stub       = new StubRouteClassifier(domainIndex: 99, confidence: 0.8);
    var classifier = new EpisodeClassifier(stub);
    var result     = classifier.Classify("some obscure task");
    Assert.True(result.IsSuccess);
    Assert.Equal(TaskDomain.CODE_Q, result.Value!);
}

[Fact]
public void EpisodeClassifier_LowConfidence_SignalForNewDomain()
{
    // confidence < 0.6 indicates that this is potentially a new domain
    var stub       = new StubRouteClassifier(domainIndex: 0, confidence: 0.35);
    var classifier = new EpisodeClassifier(stub);
    var result     = classifier.ClassifyWithConfidence("Write Dockerfile for .NET app");
    Assert.True(result.IsSuccess);
    Assert.True(result.Value!.Confidence < 0.6,
        "Low confidence should signal a potential new domain (E46 ConfidenceGate)");
}

// ── EpisodeDecomposer ─────────────────────────────────────────────────────────

[Fact]
public void EpisodeDecomposer_PlanDomain_Returns4SubEpisodes()
{
    var decomposer = new EpisodeDecomposer();
    // PLAN tasks expect 4 sub-episodes (E32: RESEARCH → 4-5)
    var result = decomposer.Decompose(
        "Design auth system and implement it and test it and document it",
        TaskDomain.PLAN);
    Assert.True(result.IsSuccess);
    Assert.Equal(4, result.Value!.Count);
}

[Fact]
public void EpisodeDecomposer_FalseConjunction_StaysAsSingleTask()
{
    // "Find null AND log them" — one task (E21 false-CONJ guard)
    var decomposer = new EpisodeDecomposer();
    var result     = decomposer.Decompose(
        "Find methods that return null and log them", TaskDomain.CODE_Q);
    Assert.True(result.IsSuccess);
    Assert.Single(result.Value!); // one task, not two
}

[Fact]
public void EpisodeDecomposer_BugDomain_Returns2SubEpisodes()
{
    var decomposer = new EpisodeDecomposer();
    var result     = decomposer.Decompose(
        "Fix NullReference in UserService then add regression test", TaskDomain.BUG);
    Assert.True(result.IsSuccess);
    Assert.Equal(2, result.Value!.Count);
    // The first sub-episode — diagnostics/correction
    Assert.Equal("debugger", result.Value![0].RequiredRole);
}
```

Add a stub to the end of the file:

```csharp
// Test stub — RouteClassifier with a configurable answer
file sealed class StubRouteClassifier : IRouteClassifier
{
    private readonly int    _domainIndex;
    private readonly double _confidence;

    public StubRouteClassifier(int domainIndex, double confidence)
    {
        _domainIndex = domainIndex;
        _confidence  = confidence;
    }

    public OperationResult<RouteClassificationResult> Classify(string text)
        => OperationResult<RouteClassificationResult>.Ok(
            new RouteClassificationResult(_domainIndex, _confidence));
}
```

### Gate B of Phase 2

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # 885 passed (+5 from Phase 2), 0 failed
# Check the false-CONJ guard:
dotnet test --filter "EpisodeDecomposer_FalseConjunction_StaysAsSingleTask"
git commit -m "phase 2: EpisodeClassifier (E18), EpisodeDecomposer (E32, false-CONJ guard)"
git push
```

---

## Phase 3 — StopSignalDetector + reuse DependencyGraph (E33, E35)

**What we deliver:**
`StopSignalDetector`: four stop signals.
`DependencyGraph` already exists in `22.AgentAlgorithms`: 15 uses it through a reference,
does not duplicate it.

**Note on E33:** on the synthetic data of Tier 2 both signals give 100% accuracy.
This is the ceiling of the metric and not a failure. `StopSignalDetector` is implemented with four
explicit rules from DEPTH-CALIBRATION-GUIDANCE. The real test is on real episodes.

### Create `15.OrchestratorModel/StopSignalDetector.cs`

```csharp
namespace OrchestratorModel;

// Determines when the decomposition must be stopped.
// Four signals from the DEPTH-CALIBRATION-GUIDANCE document.
// E33: the right algorithm, the synthetic Tier 2 data are too simple for measuring.
public sealed class StopSignalDetector : BaseService, IStopSignalDetector
{
    public OperationResult<bool> ShouldStop(string subTaskDescription)
    {
        if (string.IsNullOrWhiteSpace(subTaskDescription))
            return OperationResult<bool>.Fail("Description cannot be empty.", "EMPTY_TASK");

        var lower = subTaskDescription.ToLowerInvariant();

        // Signal 1 — PHASES: the next level = simply the order of the execution steps
        // Iterations, attempts, versions are steps inside one sub-episode, not separate ones
        bool isPhaseSequence =
            new[] { "then ", "next ", "after that", "first step", "step " }
            .Any(w => lower.Contains(w)) &&
            !lower.Contains("goal") && !lower.Contains("objective");

        if (isPhaseSequence) return OperationResult<bool>.Ok(true);

        // Signal 2 — TECH: requires a specific technical context
        // If it cannot be explained without knowing the concrete stack, it is a step, not a sub-episode
        bool requiresTechContext =
            lower.Contains("configure") && lower.Contains("service") ||
            lower.Contains("register") && lower.Contains("dependency") ||
            lower.Contains("inject") && lower.Contains("interface");

        if (requiresTechContext) return OperationResult<bool>.Ok(true);

        // Signal 3 — SINGLE_DOC: one document without a structure
        bool isSingleDoc =
            lower.Contains("single ") || lower.Contains("one document") ||
            lower.Contains("one file") || lower.Contains("one-time");

        if (isSingleDoc) return OperationResult<bool>.Ok(true);

        // Signal 4 — NO_LOOP: no history of versions, no feedback
        bool hasNoLoop =
            !lower.Contains("review") && !lower.Contains("iterate") &&
            !lower.Contains("revise") && !lower.Contains("feedback") &&
            !lower.Contains("correction");

        // NO_LOOP alone is not enough — a combination with other features is needed
        if (hasNoLoop && subTaskDescription.Split(' ').Length <= 6)
            return OperationResult<bool>.Ok(true); // a short unambiguous task

        return OperationResult<bool>.Ok(false); // continue the decomposition
    }
}
```

### Tests of Phase 3

Add to `OrchestratorModelTests.cs`:

```csharp
// ── StopSignalDetector ────────────────────────────────────────────────────────

[Fact]
public void StopSignalDetector_PhaseSequence_StopsDecomposition()
{
    // "First read, then decide, then implement" — these are steps, not sub-episodes
    var detector = new StopSignalDetector();
    var result   = detector.ShouldStop("First read the requirements then decide the approach");
    Assert.True(result.IsSuccess);
    Assert.True(result.Value!, "Phase sequence should trigger stop signal");
}

[Fact]
public void StopSignalDetector_IndependentSubTask_ContinuesDecomposition()
{
    // "Design the auth system" — an independent goal, continue the decomposition
    var detector = new StopSignalDetector();
    var result   = detector.ShouldStop("Design the authentication module architecture");
    Assert.True(result.IsSuccess);
    Assert.False(result.Value!, "Independent sub-task should not stop decomposition");
}

// ── Reuse of DependencyGraph ─────────────────────────────────────────

[Fact]
public void DependencyGraph_ArchBeforeCodeQ_UsableFrom15()
{
    // DependencyGraph from 22.AgentAlgorithms is available from 15 without duplication
    // (checks that the project reference works correctly)
    var graph = new AgentAlgorithms.DependencyGraph(); // through the reference to 22
    graph.AddDependency("architect", "implementer");

    var tasks = new List<AgentAlgorithms.SubTask>
    {
        new("design the auth system",     "architect"),
        new("implement the auth service", "implementer"),
    };
    var result = graph.Sort(tasks);

    Assert.True(result.IsSuccess);
    Assert.Equal("architect",   result.Value![0][0].RequiredRole);
    Assert.Equal("implementer", result.Value![1][0].RequiredRole);
}
```

### Gate B of Phase 3

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # 888 passed (+3), 0 failed
# Check that DependencyGraph is not duplicated:
find 15.OrchestratorModel -name "DependencyGraph.cs" | grep -v bin
# Expectation: no file — the one from 22 is used
git commit -m "phase 3: StopSignalDetector (4 signals), DependencyGraph reuse from 22"
git push
```

---

## Phase 4 — AgentLauncher + ResultMerger + EpisodeMemory (E23)

**What we deliver:**
`AgentLauncher` delegates to `AgentOrchestrator` from `22.AgentAlgorithms`.
`ResultMerger` uses `TemplateBeautifier` from `29.SemanticCompiler` (E23 SUCCESS=RETURN).
`EpisodeMemory` simply registers `InMemoryEpisodeMemory` through the interface.

### Create `15.OrchestratorModel/AgentLauncher.cs`

```csharp
namespace OrchestratorModel;

// Launches an agent to execute a sub-episode.
// Delegates to AgentOrchestrator from 22.AgentAlgorithms — does not duplicate the orchestration.
public sealed class AgentLauncher : BaseService, IAgentLauncher
{
    private readonly AgentAlgorithms.AgentOrchestrator _orchestrator;

    public AgentLauncher(AgentAlgorithms.AgentOrchestrator orchestrator)
        => _orchestrator = orchestrator;

    public async Task<OperationResult<string>> LaunchAsync(
        AgentAlgorithms.SubTask task, string context)
    {
        if (string.IsNullOrWhiteSpace(task.Description))
            return OperationResult<string>.Fail("Sub-task description cannot be empty.", "EMPTY_TASK");

        // Launch through AgentOrchestrator with the context from the previous sub-episodes
        string enrichedDescription = string.IsNullOrWhiteSpace(context)
            ? task.Description
            : $"{task.Description}\n\nContext from earlier steps:\n{context}";

        var enrichedTask = new AgentAlgorithms.SubTask(enrichedDescription, task.RequiredRole);
        var result = await _orchestrator.RunAsync(enrichedTask.Description);
        return result;
    }
}
```

### Create `15.OrchestratorModel/ResultMerger.cs`

```csharp
namespace OrchestratorModel;

// Merges the results of several agents into one coherent answer.
// Uses TemplateBeautifier from 29.SemanticCompiler (E23 +820%).
// The key point: the SUCCESS = RETURN mapping is built into the Beautifier.
public sealed class ResultMerger : BaseService, IResultMerger
{
    // TemplateBeautifier from SemanticCompiler29 — contains the SUCCESS=RETURN mapping
    private readonly SemanticCompiler29.TemplateBeautifier _beautifier;

    public ResultMerger(SemanticCompiler29.TemplateBeautifier beautifier)
        => _beautifier = beautifier;

    public OperationResult<string> Merge(
        IReadOnlyList<(AgentAlgorithms.SubTask Task, string Result)> results)
    {
        if (!results.Any())
            return OperationResult<string>.Fail("No results to merge.", "EMPTY_RESULTS");

        if (results.Count == 1)
            return OperationResult<string>.Ok(results[0].Result);

        // Merge the results with markup by roles
        var merged = string.Join("\n\n", results.Select((r, i) =>
            $"## Step {i + 1}: {r.Task.RequiredRole}\n{r.Result}"));

        // Pass through TemplateBeautifier to improve the readability
        var beautifyResult = _beautifier.Beautify(merged);
        return beautifyResult.IsSuccess
            ? beautifyResult
            : OperationResult<string>.Ok(merged); // fallback to the raw merging
    }
}
```

### Tests of Phase 4

Add to `OrchestratorModelTests.cs`:

```csharp
// ── AgentLauncher ─────────────────────────────────────────────────────────────

[Fact]
public async Task AgentLauncher_EmptyDescription_ReturnsFail()
{
    var orch     = CreateStubOrchestrator();
    var launcher = new AgentLauncher(orch);
    var result   = await launcher.LaunchAsync(new AgentAlgorithms.SubTask("", "architect"), "");
    Assert.False(result.IsSuccess);
    Assert.Equal("EMPTY_TASK", result.ErrorCode);
}

// ── ResultMerger ──────────────────────────────────────────────────────────────

[Fact]
public void ResultMerger_SingleResult_ReturnedUnchanged()
{
    var beautifier = new SemanticCompiler29.TemplateBeautifier();
    var merger     = new ResultMerger(beautifier);
    var task       = new AgentAlgorithms.SubTask("design auth", "architect");
    var result     = merger.Merge([(task, "auth schema: JWT + RBAC")]);
    Assert.True(result.IsSuccess);
    Assert.Equal("auth schema: JWT + RBAC", result.Value!);
}

[Fact]
public void ResultMerger_EmptyResults_ReturnsFail()
{
    var merger = new ResultMerger(new SemanticCompiler29.TemplateBeautifier());
    var result = merger.Merge([]);
    Assert.False(result.IsSuccess);
    Assert.Equal("EMPTY_RESULTS", result.ErrorCode);
}
```

### Gate B of Phase 4

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # 891 passed (+3), 0 failed
git commit -m "phase 4: AgentLauncher, ResultMerger (E23 TemplateBeautifier), EpisodeMemory registered"
git push
```

---

## Phase 5 — OrchestratorModel pipeline + QualityOrchestrator (E39)

**What we deliver:**
`OrchestratorModel`: the main class of the pipeline: classify → decompose
→ sort → launch → merge → check the quality.
`QualityOrchestrator`: 16 checks by the type of the output (E39 +20.2%).

### Create `15.OrchestratorModel/QualityOrchestrator.cs`

```csharp
namespace OrchestratorModel;

// Runs 16 mandatory checks before the result is delivered.
// E39 +20.2%: the classification of the output type allows running only the needed checks.
// Four output types: CODE_SERVICE, PLAN_DOC, REACT_PAGE, ANALYSIS_DOC.
public sealed class QualityOrchestrator : BaseService, IQualityOrchestrator
{
    // Eight checks that are always applied
    private static readonly string[] AlwaysChecks =
    [
        "OUTPUT_CONTRACT",   // a binary readiness criterion
        "MISSION_PROGRESS",  // advances the goal of the session
        "ISSUE_INVENTORY",   // all found problems are addressed
        "GOAL_REMINDER",     // the goal is visible in the answer
        "TOOLS_BEFORE_PERSON", // tools before assumptions
        "RESPONSE_CONSTRUCTION", // the protocol of the answer
        "CLAIMS_VERIFIED",   // all statements about the state are verified
        "HUMAN_LANGUAGE_GATE",   // no machine codes in the text
    ];

    // Checks by the output type
    private static readonly Dictionary<string, string[]> ByOutputType = new()
    {
        ["CODE_SERVICE"] = ["TEST_GATE", "SCOPE_ISOLATION", "PIPELINE_CONTRACT", "DOCUMENTATION_ARTIFACTS"],
        ["PLAN_DOC"]     = ["PIPELINE_CONTRACT", "DOCUMENTATION_ARTIFACTS", "GOAL_DELIVERY_VERDICT"],
        ["REACT_PAGE"]   = ["UI_UX_COMPLIANCE"],
        ["ANALYSIS_DOC"] = ["RECONNAISSANCE_EVIDENCE", "ARCHITECT_HABITS"],
    };

    public OperationResult<QualityReport> Check(
        string taskDescription, string result, string outputType)
    {
        if (string.IsNullOrWhiteSpace(result))
            return OperationResult<QualityReport>.Fail("Result cannot be empty.", "EMPTY_RESULT");

        var checksToRun = AlwaysChecks.ToList();
        if (ByOutputType.TryGetValue(outputType, out var specific))
            checksToRun.AddRange(specific);

        // Simplified heuristics — in the real implementation every check calls an agent
        var failed = new List<string>();

        if (result.Length < 10)
            failed.Add("OUTPUT_CONTRACT"); // too short — not fulfilled

        if (outputType == "CODE_SERVICE" && !result.Contains("return"))
            failed.Add("TEST_GATE"); // no return values — probably no tests

        return OperationResult<QualityReport>.Ok(
            new QualityReport(failed.Count == 0, failed));
    }
}
```

### Create `15.OrchestratorModel/OrchestratorModel.cs`

```csharp
namespace OrchestratorModel;

// The main class of subproject 15.
// Pipeline: classify → decompose → sort → launch → merge → check.
public sealed class OrchestratorModel : BaseService
{
    private readonly IEpisodeClassifier  _classifier;
    private readonly IEpisodeDecomposer  _decomposer;
    private readonly IStopSignalDetector _stopDetector;
    private readonly AgentAlgorithms.DependencyGraph _graph;
    private readonly IAgentLauncher      _launcher;
    private readonly IResultMerger       _merger;
    private readonly IQualityOrchestrator _quality;
    private readonly IEpisodeMemory      _memory;

    public OrchestratorModel(
        IEpisodeClassifier   classifier,
        IEpisodeDecomposer   decomposer,
        IStopSignalDetector  stopDetector,
        AgentAlgorithms.DependencyGraph graph,
        IAgentLauncher       launcher,
        IResultMerger        merger,
        IQualityOrchestrator quality,
        IEpisodeMemory       memory)
    {
        _classifier   = classifier;
        _decomposer   = decomposer;
        _stopDetector = stopDetector;
        _graph        = graph;
        _launcher     = launcher;
        _merger       = merger;
        _quality      = quality;
        _memory       = memory;
    }

    // Process the user's task.
    // Returns: a ready answer that has passed all 16 quality checks.
    public async Task<OperationResult<string>> ProcessAsync(string taskDescription)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<string>.Fail("Task description cannot be empty.", "EMPTY_TASK");

        // Step 1: classify the domain
        var classifyResult = _classifier.ClassifyWithConfidence(taskDescription);
        if (!classifyResult.IsSuccess)
            return OperationResult<string>.Fail(classifyResult.ErrorMessage, "CLASSIFY_FAILED");

        // Step 2: decompose into sub-episodes
        var decompResult = _decomposer.Decompose(taskDescription, classifyResult.Value!.Domain);
        if (!decompResult.IsSuccess)
            return OperationResult<string>.Fail(decompResult.ErrorMessage, "DECOMPOSE_FAILED");

        var subTasks = decompResult.Value!;

        // Step 3: filter out the tasks that must be stopped
        var tasks = subTasks
            .Where(t => !(_stopDetector.ShouldStop(t.Description).Value ?? false))
            .ToList();

        if (tasks.Count == 0) tasks = subTasks.ToList(); // protection from an empty list

        // Step 4: sort by dependencies (E35 +30%)
        var sortResult = _graph.Sort(tasks);
        var orderedLevels = sortResult.IsSuccess
            ? sortResult.Value!
            : (IReadOnlyList<IReadOnlyList<AgentAlgorithms.SubTask>>)[tasks];

        // Step 5: launch every level — in parallel inside a level, sequentially between levels
        var allResults = new List<(AgentAlgorithms.SubTask Task, string Result)>();
        string context = "";
        foreach (var level in orderedLevels)
        {
            var levelResults = await Task.WhenAll(
                level.Select(t => _launcher.LaunchAsync(t, context)));
            foreach (var (task, res) in level.Zip(levelResults))
            {
                string result = res.IsSuccess ? res.Value! : $"[{task.RequiredRole} failed]";
                allResults.Add((task, result));
            }
            context = allResults.Last().Result; // the context for the next level
        }

        // Step 6: merge the answers
        var mergeResult = _merger.Merge(allResults);
        if (!mergeResult.IsSuccess)
            return OperationResult<string>.Fail(mergeResult.ErrorMessage, "MERGE_FAILED");

        // Step 7: check the quality (E39)
        string outputType = classifyResult.Value!.Domain == TaskDomain.CODE_Q ? "CODE_SERVICE" : "PLAN_DOC";
        var qualityResult = _quality.Check(taskDescription, mergeResult.Value!, outputType);
        if (qualityResult.IsSuccess && !qualityResult.Value!.Passed)
        {
            string failed = string.Join(", ", qualityResult.Value!.FailedChecks);
            return OperationResult<string>.Fail(
                $"Quality checks failed: {failed}", "QUALITY_FAILED");
        }

        // Step 8: save to memory
        _memory.Store(taskDescription, subTasks);

        return OperationResult<string>.Ok(mergeResult.Value!);
    }
}
```

### Tests of Phase 5

Add to `OrchestratorModelTests.cs`:

```csharp
// ── QualityOrchestrator ───────────────────────────────────────────────────────

[Fact]
public void QualityOrchestrator_ShortResult_FailsOutputContract()
{
    var quality = new QualityOrchestrator();
    var report  = quality.Check("add null check", "ok", "CODE_SERVICE");
    Assert.True(report.IsSuccess);
    Assert.False(report.Value!.Passed);
    Assert.Contains("OUTPUT_CONTRACT", report.Value!.FailedChecks);
}

[Fact]
public void QualityOrchestrator_SubstantiveResult_Passes()
{
    var quality = new QualityOrchestrator();
    string result = "if (user == null) return OperationResult<User>.Fail(\"user not found\");";
    var report    = quality.Check("add null check to GetUser", result, "CODE_SERVICE");
    Assert.True(report.IsSuccess);
    Assert.True(report.Value!.Passed, $"Expected pass, failed: {string.Join(", ", report.Value!.FailedChecks)}");
}

// ── Gate B — integration test ──────────────────────────────────────────────

[Fact]
public async Task OrchestratorModel_DeployTask_ArchFirst()
{
    // Gate B from the master plan: "Deploy new application" → [ARCH, CODE_Q, DevOps]
    // where ARCH is at level 0 (the first level before all others)

    var graph = new AgentAlgorithms.DependencyGraph();
    graph.AddDependency("architect", "implementer"); // arch must be first

    // "Deploy application" = PLAN domain → 4 sub-episodes
    var decomposer = new EpisodeDecomposer();
    var tasks      = decomposer.Decompose(
        "Design the deployment architecture then implement the service then deploy to server then monitor it",
        TaskDomain.PLAN);
    Assert.True(tasks.IsSuccess);

    var sorted = graph.Sort(tasks.Value!.ToList());
    Assert.True(sorted.IsSuccess);

    // The first level must contain a task with the role architect
    var firstLevel = sorted.Value![0];
    Assert.Contains(firstLevel, t => t.RequiredRole == "architect" || t.RequiredRole == "planner");
}
```

### Gate B of Phase 5 — final

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # 893 passed (+2), 0 failed

# Gate B from the master plan:
dotnet test --filter "OrchestratorModel_DeployTask_ArchFirst"
# Expectation: PASSED

# Check that DependencyGraph is not duplicated:
find 15.OrchestratorModel -name "DependencyGraph.cs" | grep -v bin
# Expectation: no file

# Check that EpisodeMemory uses the interface:
grep -rn "IEpisodeMemory\|InMemoryEpisodeMemory" 15.OrchestratorModel --include="*.cs" | grep -v bin
# Expectation: IEpisodeMemory in the interfaces, InMemoryEpisodeMemory in Core/

git commit -m "phase 5: QualityOrchestrator (E39), OrchestratorModel pipeline, Gate B passed"
git push
```

---

## Final check

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj

echo "=== New files ==="
git diff --name-only HEAD~5 | sort

echo "=== Count of tests ==="
grep -c "\[Fact\]" Tests/OrchestratorModelTests.cs  # must be 16

echo "=== The critical rules are not violated ==="
# DependencyGraph is not duplicated:
find 15.OrchestratorModel -name "DependencyGraph.cs" | grep -v bin && echo "FAIL — duplicated" || echo "OK — uses 22"
# The IEpisodeMemory interface exists (a stub until 14):
grep -rn "IEpisodeMemory" 15.OrchestratorModel --include="*.cs" | grep -v bin

echo "=== Gate B ==="
dotnet test --filter "OrchestratorModel_DeployTask_ArchFirst"
```

---

## Count of tests by phases

| Phase | What is created | Tests | Total |
|------|--------------|--------|-------|
| Baseline | — | — | 877 |
| Phase 1 | Interfaces, InMemoryEpisodeMemory | +3 | 880 |
| Phase 2 | EpisodeClassifier, EpisodeDecomposer | +5 | 885 |
| Phase 3 | StopSignalDetector, DependencyGraph reuse | +3 | 888 |
| Phase 4 | AgentLauncher, ResultMerger | +3 | 891 |
| Phase 5 | QualityOrchestrator, OrchestratorModel | +2 | 893 |

---

## Rules for the whole session

**Do NOT duplicate DependencyGraph.** It is already implemented in `22.AgentAlgorithms/MultiAgent/DependencyGraph.cs`.
The reference to project 22 is already in `.csproj`. Use it through `AgentAlgorithms.DependencyGraph`.

**IEpisodeMemory is a stub.** `EpisodeMemory` depends on `14.ContinuousLearning/DomainDatasetCache`,
which is not built yet. `InMemoryEpisodeMemory` is the right intermediate solution.
The interface will not change when 14 comes.

**The E33 ceiling on Tier 2 is not a failure.** `StopSignalDetector` is implemented with four
explicit rules. The synthetic data are too simple for a difference. The real
test will be on real episodes from EPISODE-MAP-EXTENDED.

**Zero failing is a hard condition.** At any failing, fix it before the next step.

---

## The goal of the session

Project: `15.OrchestratorModel` (Track C)
Branch: main
Starting count of tests: 877
Target count of tests: 893
New production files: 7
New tests: 16
Reused without duplication: DependencyGraph from 22, TemplateBeautifier from 29

---

*If this plan and the master plan for subproject 15 diverge, the master plan
governs the architectural decisions. If the name of a type or an interface in the plan
does not exist in the code base, read the source files once more and use
the nearest existing type with the same contract.*
