# 17.DynamicDomains - implementation documentation

Documentation status: D17 documented - parent review passed.
Last verified against source: 2026-06-08.

## 0. A short map for Luba

`17.DynamicDomains` is a small infrastructure project about the graph of transitions between sub-phases. It receives a list of already chosen sub-phases and a list of directed transitions `from -> to` and then answers two practical questions: is there a dependency between the chosen nodes, and which intermediate sub-phases have to be added as bridges. This is not a model, not training and not an adaptation to a user: the code stores no weights, does no inference, exports no checkpoint and has no manifest/locator/fresh-load/continue-training lifecycle. The current implementation is fully deterministic: the same list of transitions always gives the same reachability map and the same sorted list of bridges.

The data flow is simple: the calling layer passes `IReadOnlyCollection<string> routedIds` and `IReadOnlyCollection<DynamicDomainTransition> transitions`; `DomainGraphClosure` builds the technical maps of the graph, while `OrchestratorExpander` looks for intermediate nodes between the already chosen sub-phases. If there are no transitions or fewer than two sub-phases are chosen, the expander honestly returns an empty list of bridges.

## 1. UML for draw.io

```mermaid
classDiagram
    class DynamicDomainTransition {
        +string FromId
        +string ToId
    }
    class DomainGraphClosure {
        +HasAnyDependency(routedIds, transitions) bool
        +BuildPredecessorMap(routedIds, transitions) IReadOnlyDictionary~string,int~
        +BuildAdjacency(transitions) IReadOnlyDictionary~string,string[]~
        +ReachableTargets(source, adjacency) IEnumerable~string~
    }
    class OrchestratorExpander {
        +FindBridgeSubPhases(routedIds, transitions) string[]
        -FindPath(source, target, adjacency) string[]
    }
    class Caller {
        +routedIds
        +transitions
    }

    Caller --> DynamicDomainTransition : creates transition list
    Caller --> DomainGraphClosure : asks dependency closure
    DomainGraphClosure --> DynamicDomainTransition : groups FromId/ToId
    DomainGraphClosure --> DomainGraphClosure : adjacency and reachability
    Caller --> OrchestratorExpander : asks bridge sub-phases
    OrchestratorExpander --> DomainGraphClosure : reuses BuildAdjacency
    OrchestratorExpander --> OrchestratorExpander : BFS FindPath

    note for DynamicDomainTransition "A full deterministic record.\nStores only the directed edge FromId -> ToId."
    note for DomainGraphClosure "Full infrastructure logic.\nComputes reachability and the number of predecessors inside the chosen routedIds."
    note for OrchestratorExpander "Full infrastructure logic.\nFinds intermediate bridge nodes between the chosen sub-phases."
    note for Caller "Any external orchestrator/test.\nPasses ready ids and transitions; this project itself does not train and does not choose a meaning."
```

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `DynamicDomainTransition` | Describes one directed edge of the graph: from which sub-phase to which one can go. | A full deterministic record | `17.DynamicDomains/DynamicDomainGraph.cs:3` |
| `DomainGraphClosure` | Builds the adjacency map, walks the reachable targets and computes whether there is a dependency between the chosen routed ids. | Full infrastructure logic | `17.DynamicDomains/DynamicDomainGraph.cs:6-63` |
| `OrchestratorExpander` | Looks for intermediate bridge sub-phases between the chosen routed ids. | Full infrastructure logic | `17.DynamicDomains/DynamicDomainGraph.cs:66-115` |
| `Caller` | The external layer that has already decided which ids and transitions to pass. | Outside project D17 | Not implemented in `17.DynamicDomains` |

### 1.1 Simulations over the UML links

| Link | Example input | What happens | Expected result | What this does NOT prove |
|---|---|---|---|---|
| `Caller -> DynamicDomainTransition` | `new DynamicDomainTransition("plan", "implement")` | An edge of the graph is created without a check of the domain semantics. | The data have the link `plan -> implement`. | Does not prove that a model understood planning or that the transition is trained. |
| `Caller -> DomainGraphClosure` | `routedIds=["plan","test"]`, transitions=`plan->implement`, `implement->test` | `HasAnyDependency` builds predecessor counts for the chosen ids. | Reachability from `plan` is found for `test`, the result is `true`. | Does not prove the quality of orchestration; this is only a graph closure. |
| `DomainGraphClosure -> DynamicDomainTransition` | transitions=`A->B`, `A->B`, `B->C` | `BuildAdjacency` groups by `FromId` and removes duplicate targets. | `A: ["B"]`, `B: ["C"]`. | Does not prove that the edges are right or came from runtime evidence. |
| `DomainGraphClosure -> DomainGraphClosure` | source=`A`, adjacency=`A->B`, `B->C` | `ReachableTargets` goes through a stack and `seen` so as not to loop. | Returns `A`, `B`, `C` as reachable targets. | Is not a shortest path and does not rank the quality of paths. |
| `Caller -> OrchestratorExpander` | `routedIds=["plan","test"]`, transitions=`plan->implement`, `implement->test` | `FindBridgeSubPhases` checks every pair of routed ids and takes the middle of the found path. | Returns `["implement"]`. | Does not prove that `implement` has to be really launched in the product; this is only a topological insertion. |
| `OrchestratorExpander -> DomainGraphClosure` | transitions=`plan->implement`, `implement->test` | The expander reuses `BuildAdjacency`, does not build a separate model of the graph. | Receives the map `plan: ["implement"]`, `implement: ["test"]`. | Does not add training, user memory or a checkpoint. |
| `OrchestratorExpander -> OrchestratorExpander` | source=`plan`, target=`test` | `FindPath` does a BFS over a queue of paths. | Finds the path `["plan","implement","test"]`; the bridge after cutting the endpoints = `implement`. | Does not prove semantic reasoning; this is a deterministic path search. |

## 2. Algorithms without code

### 2.1 The transition edge `DynamicDomainTransition`

An analogy: this is like an arrow on a paper scheme of stages: "from planning one can go to implementation". The arrow does not decide what the user should do but only stores the direction.

| Field | Value |
|---|---|
| Class | `DynamicDomainTransition` |
| Constructor/record | `DynamicDomainTransition(string FromId, string ToId)` |
| Input | `FromId="plan"`, `ToId="implement"` |
| Output | an immutable record with two string ids |
| Status | A full deterministic record |

The steps of the current behaviour:

1. The external code passes two strings: the beginning and the end of the edge.
2. The record saves these strings as `FromId` and `ToId`.
3. There is no normalization, check of the existence of a sub-phase or training here.

What it does NOT do: it does not choose a route, does not validate the business meaning of the transition, is not a trained unit.

### 2.2 The dependency check `DomainGraphClosure.HasAnyDependency`

An analogy: there is a list of chosen stations of a route. The method asks: "is there among these stations one that can be reached from another chosen station along the arrows?"

| Field | Value |
|---|---|
| Class | `DomainGraphClosure` |
| Method | `HasAnyDependency(IReadOnlyCollection<string> routedIds, IReadOnlyCollection<DynamicDomainTransition> transitions)` |
| Input | `routedIds=["plan","test"]`, transitions=`plan->implement`, `implement->test` |
| Output | `bool`: `true` if at least one routed id has a predecessor inside the closure |
| Status | Full deterministic logic |

The steps of the current behaviour:

1. The method receives the already chosen `routedIds` and all known `transitions`.
2. Delegates the count to `BuildPredecessorMap`.
3. Looks whether there is a number greater than zero in the values of the map.
4. Returns `true` or `false`.

Branches:

| Branch | Example input | Why it is chosen | Expected result | QA |
|---|---|---|---|---|
| There is a dependency | `["plan","test"]`, `plan->implement`, `implement->test` | `test` is reachable from `plan` and is in `routedIds`. | `true` | No direct D17 unit tests were found; a future closure test is needed. |
| No dependency | `["plan","review"]`, transitions=`plan->implement` | `review` is unreachable and receives no predecessor count. | `false` | There is no direct test. |

What it does NOT do: it does not prove that the chosen sub-phases are right; does not build training; does not use ML/KNN/LLM.

### 2.3 The map of predecessors `BuildPredecessorMap`

An analogy: this is a counter "how many chosen starts can lead to every chosen target". If `test` can be reached from `plan`, the counter of `test` increases.

| Field | Value |
|---|---|
| Class | `DomainGraphClosure` |
| Method | `BuildPredecessorMap(IReadOnlyCollection<string> routedIds, IReadOnlyCollection<DynamicDomainTransition> transitions)` |
| Input | `routedIds=["plan","implement","test"]`, transitions=`plan->implement`, `implement->test` |
| Output | `IReadOnlyDictionary<string,int>`, for example `{ plan:0, implement:1, test:2 }` |
| Status | Full deterministic logic |

Steps:

1. Creates `predecessorCounts` with all `routedIds` and zero counters.
2. Builds the adjacency map from the transitions.
3. For every source from `routedIds` walks all reachable targets.
4. Does not count the source itself as its own predecessor.
5. Increases the counter only if the target is also among `routedIds`.
6. Returns the map of counters.

What it does NOT do: it does not return the paths themselves, does not check the quality of the graph, does not do a topological sort.

### 2.4 Adjacency and reachability `BuildAdjacency` / `ReachableTargets`

An analogy: `BuildAdjacency` rewrites the list of arrows into a phone book "from A one can go to B and C"; `ReachableTargets` then walks over this book until new nodes run out.

| Field | Value |
|---|---|
| Class | `DomainGraphClosure` |
| Methods | `BuildAdjacency(IReadOnlyCollection<DynamicDomainTransition> transitions)`, `ReachableTargets(string source, IReadOnlyDictionary<string,string[]> adjacency)` |
| Input | transitions=`A->B`, `A->B`, `B->C`; source=`A` |
| Output | adjacency=`A:["B"], B:["C"]`; reachable=`A,B,C` |
| Status | Full deterministic internal logic |

Branches:

| Branch | Example input | Why it is chosen | Expected result | QA |
|---|---|---|---|---|
| Duplicate edges | `A->B`, `A->B` | `.Distinct(StringComparer.Ordinal)` removes the repeated target. | `A:["B"]` | A direct D17 test is needed. |
| A cycle | `A->B`, `B->A` | `seen` does not let one node be walked endlessly. | `ReachableTargets("A")` finishes after `A,B`. | A direct D17 test on cycle safety is needed. |
| No outgoing edges | source=`Z`, adjacency without `Z` | `TryGetValue` returns false. | Only `Z` is returned. | A direct D17 test is needed. |

What it does NOT do: it does not sort by weights, does not compute a confidence, does not look for a shortest path for the public API.

### 2.5 Searching for bridges `OrchestratorExpander.FindBridgeSubPhases`

An analogy: if a person chose "plan" and "test" but there is an obligatory intermediate station "implementation" between them on the map, the method offers to add this station as a bridge.

| Field | Value |
|---|---|
| Class | `OrchestratorExpander` |
| Method | `FindBridgeSubPhases(IReadOnlyCollection<string> routedIds, IReadOnlyCollection<DynamicDomainTransition> transitions)` |
| Input | `routedIds=["plan","test"]`, transitions=`plan->implement`, `implement->test` |
| Output | `string[]`, for example `["implement"]` |
| Status | Full deterministic logic |

Steps:

1. If there are fewer than two routed ids or the transitions are empty, the method returns `[]` at once.
2. Turns `routedIds` into a set with `StringComparer.Ordinal`.
3. Builds the adjacency through `DomainGraphClosure.BuildAdjacency`.
4. For every pair of different routed ids calls the internal `FindPath`.
5. Removes the first and the last node from the found path, leaving only the bridge sub-phases.
6. Gathers the bridge ids without duplicates and returns them in the ordinal-sort order.

Branches:

| Branch | Example input | Why it is chosen | Expected result | QA |
|---|---|---|---|---|
| Not enough data | `routedIds=["plan"]`, transitions=`plan->test` | `routedIds.Count < 2`. | `[]` | There is no direct test. |
| There is a bridge | `["plan","test"]`, `plan->implement`, `implement->test` | `FindPath` finds a path of three nodes. | `["implement"]` | There is no direct test. |
| A direct edge without a bridge | `["plan","test"]`, `plan->test` | After `Skip(1).SkipLast(1)` the middle is empty. | `[]` | There is no direct test. |
| No path | `["plan","test"]`, transitions=`plan->implement` | `FindPath` returns `[]`. | `[]` | There is no direct test. |

What it does NOT do: it does not launch sub-phases, does not call the orchestrator, does not check the user's intent and does not prove model readiness.

### 2.6 The internal BFS `FindPath`

An analogy: the method first puts the path `[source]` into the queue, then gradually expands it by neighbours until the last node of the path becomes `target`.

| Field | Value |
|---|---|
| Class | `OrchestratorExpander` |
| Method | `FindPath(string source, string target, IReadOnlyDictionary<string,string[]> adjacency)` |
| Input | source=`plan`, target=`test`, adjacency=`plan:["implement"], implement:["test"]` |
| Output | `["plan","implement","test"]` or `[]` |
| Status | Full internal logic |

What it does NOT do: the method is private, therefore it is not an external contract of D17; it serves only `FindBridgeSubPhases`.

## 3. Where the logic sits in the code

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| The type of an edge | `17.DynamicDomains/DynamicDomainGraph.cs:3` | The whole data model of the project is reduced to a directed edge. | There is a concrete DTO/record for a transition. | There is no domain validation and training. |
| Dependency closure | `17.DynamicDomains/DynamicDomainGraph.cs:8-31` | The public API for the answer "is there a dependency". | The predecessor counters are built from the current graph. | Does not prove the quality of the original transitions. |
| Adjacency/reachability | `17.DynamicDomains/DynamicDomainGraph.cs:33-62` | The internal building blocks for the closure and the bridge search. | There is a cycle-safe walk with `seen`. | Is not a trainable graph model. |
| Bridge expansion | `17.DynamicDomains/DynamicDomainGraph.cs:68-88` | The public API for adding intermediate sub-phases. | The method returns only bridge nodes and not the endpoints. | Does not launch runtime orchestration. |
| Path search | `17.DynamicDomains/DynamicDomainGraph.cs:90-114` | The internal BFS path for the pair source/target. | Returns a path or an empty array. | Does not prove semantic planning. |
| Project assembly | `17.DynamicDomains/DynamicDomains.csproj:1-8` | Shows that this is a separate `net9.0` library without external dependencies. | The code compiles as a library project. | Is not a test of runtime behaviour. |

## 4. Short important code quotes

> Why it matters: this is the whole input data type of D17. It shows that the project works with directed transitions and not with trained representations or weights.
>
> What enters: two strings, for example `FromId="plan"`, `ToId="implement"`.
>
> What comes out: an immutable transition record.
>
> What it does not prove: the presence of a trained domain model or an asset lifecycle.

`17.DynamicDomains/DynamicDomainGraph.cs:3`

```csharp
public sealed record DynamicDomainTransition(string FromId, string ToId);
```

> Why it matters: `HasAnyDependency` contains no hidden heuristic; it reduces the decision to the numbers from `BuildPredecessorMap`.
>
> What enters: selected/routed ids and a list of transitions.
>
> What comes out: `true` if at least one routed id is reachable from another routed id.
>
> What it does not prove: the method does not know why the routed ids were chosen.

`17.DynamicDomains/DynamicDomainGraph.cs:8-13`

```csharp
    public static bool HasAnyDependency(
        IReadOnlyCollection<string> routedIds,
        IReadOnlyCollection<DynamicDomainTransition> transitions)
    {
        return BuildPredecessorMap(routedIds, transitions).Values.Any(value => value > 0);
    }
```

> Why it matters: it is visible here how the predecessor counts are computed. The counter increases only for a target that is reachable from the source and is itself among the routed ids.
>
> What enters: `routedIds=["plan","implement","test"]`.
>
> What comes out: a dictionary of the kind `{ plan:0, implement:1, test:2 }` for the chain `plan->implement->test`.
>
> What it does not prove: this is not a topological sort and not a runtime plan executor.

`17.DynamicDomains/DynamicDomainGraph.cs:15-31`

```csharp
    public static IReadOnlyDictionary<string, int> BuildPredecessorMap(
        IReadOnlyCollection<string> routedIds,
        IReadOnlyCollection<DynamicDomainTransition> transitions)
    {
        var predecessorCounts = routedIds.ToDictionary(id => id, _ => 0, StringComparer.Ordinal);
        var adjacency = BuildAdjacency(transitions);
        foreach (var source in routedIds)
        {
            foreach (var target in ReachableTargets(source, adjacency))
            {
                if (!string.Equals(source, target, StringComparison.Ordinal) && predecessorCounts.ContainsKey(target))
                    predecessorCounts[target]++;
            }
        }

        return predecessorCounts;
    }
```

> Why it matters: the adjacency is built strictly from `FromId` and `ToId`, and duplicate targets are removed. This makes the graph predictable.
>
> What enters: transitions=`A->B`, `A->B`, `B->C`.
>
> What comes out: `A:["B"]`, `B:["C"]`.
>
> What it does not prove: the input transitions can be bad; the method does not validate them as a product truth.

`17.DynamicDomains/DynamicDomainGraph.cs:33-41`

```csharp
    internal static IReadOnlyDictionary<string, string[]> BuildAdjacency(IReadOnlyCollection<DynamicDomainTransition> transitions)
    {
        return transitions
            .GroupBy(transition => transition.FromId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(transition => transition.ToId).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);
    }
```

> Why it matters: `seen` protects the walk against cycles, therefore the graph `A->B`, `B->A` does not turn into an endless loop.
>
> What enters: the source and the adjacency map.
>
> What comes out: an enumeration of the reachable ids, including the source itself.
>
> What it does not prove: the method does not assess the quality of a path and does not choose the best semantic route.

`17.DynamicDomains/DynamicDomainGraph.cs:43-62`

```csharp
    internal static IEnumerable<string> ReachableTargets(string source, IReadOnlyDictionary<string, string[]> adjacency)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>();
        stack.Push(source);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!seen.Add(current))
                continue;

            yield return current;
            if (!adjacency.TryGetValue(current, out var next))
                continue;

            foreach (var target in next)
                stack.Push(target);
        }
    }
```

> Why it matters: this early branch honestly shows the limit: without two routed ids or without transitions there can be no bridges.
>
> What enters: `routedIds=["plan"]` or empty transitions.
>
> What comes out: an empty array.
>
> What it does not prove: an empty result does not mean that the product orchestration is finished.

`17.DynamicDomains/DynamicDomainGraph.cs:68-77`

```csharp
    public static string[] FindBridgeSubPhases(
        IReadOnlyCollection<string> routedIds,
        IReadOnlyCollection<DynamicDomainTransition> transitions)
    {
        if (routedIds.Count < 2 || transitions.Count == 0)
            return [];

        var routed = routedIds.ToHashSet(StringComparer.Ordinal);
        var adjacency = DomainGraphClosure.BuildAdjacency(transitions);
        var bridges = new HashSet<string>(StringComparer.Ordinal);
```

> Why it matters: a bridge is taken as the middle of the found path: the source and the target are thrown away, so that the method returns only the missing intermediate sub-phases.
>
> What enters: the path `["plan","implement","test"]`.
>
> What comes out: `["implement"]`, sorted and without duplicates at the final return.
>
> What it does not prove: a bridge id is not a proof that a trained model chose the right phase.

`17.DynamicDomains/DynamicDomainGraph.cs:78-88`

```csharp
        foreach (var source in routed)
        {
            foreach (var target in routed.Where(id => !string.Equals(id, source, StringComparison.Ordinal)))
            {
                foreach (var bridge in FindPath(source, target, adjacency).Skip(1).SkipLast(1))
                    bridges.Add(bridge);
            }
        }

        return bridges.OrderBy(id => id, StringComparer.Ordinal).ToArray();
    }
```

> Why it matters: `FindPath` is an ordinary BFS over a queue of paths. It returns the first found path to the target or `[]` if there is no path.
>
> What enters: source=`plan`, target=`test`, adjacency=`plan:["implement"], implement:["test"]`.
>
> What comes out: `["plan","implement","test"]`.
>
> What it does not prove: a BFS path is not evidence of trained reasoning.

`17.DynamicDomains/DynamicDomainGraph.cs:90-114`

```csharp
    private static string[] FindPath(string source, string target, IReadOnlyDictionary<string, string[]> adjacency)
    {
        var queue = new Queue<string[]>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { source };
        queue.Enqueue([source]);

        while (queue.Count > 0)
        {
            var path = queue.Dequeue();
            var current = path[^1];
            if (string.Equals(current, target, StringComparison.Ordinal))
                return path;
            if (!adjacency.TryGetValue(current, out var next))
                continue;

            foreach (var candidate in next)
            {
                if (!seen.Add(candidate))
                    continue;
                queue.Enqueue([.. path, candidate]);
            }
        }

        return [];
    }
```

## 5. Test/e2e/QA mapping

In this documentation subphase the tests were only read/compared; `dotnet test` was not launched.

| Behaviour | Level of the check | Current evidence | Status | Next work order if there is a gap |
|---|---|---|---|---|
| `DomainGraphClosure.HasAnyDependency` returns `true` for a reachable pair of routed ids | Unit | No direct test by `rg "DomainGraphClosure"` was found. | Gap | Add D17 unit tests for the dependency closure. |
| `BuildAdjacency` removes duplicate targets | Unit | No direct test by `BuildAdjacency` was found. | Gap | Add an internal test through the public methods or InternalsVisibleTo if needed. |
| `ReachableTargets` is safe with cycles | Unit | No direct test by `ReachableTargets` was found. | Gap | Add a test with `A->B`, `B->A`. |
| `OrchestratorExpander.FindBridgeSubPhases` returns only intermediate nodes | Unit | No direct test by `OrchestratorExpander` was found. | Gap | Add D17 unit tests for the bridge path. |
| The link with a wider orchestrator context | Indirect/comment evidence | `Tests/OrchestratorModelTests.cs:73` contains a comment about the `DynamicDomains` confidence threshold, but the test does not call `17.DynamicDomains`. | Indirect only | Do not consider it direct coverage of D17. |

## 6. Anti-false-done checks

| Gate | The check for D17 |
|---|---|
| Not `ILearningMachine` | `17.DynamicDomains` is not `ILearningMachine`: the project has no `ILearningMachine`, `ILogicalUnit`, training, metrics, checkpoint, manifest, locator, export/import, fresh-load or continue-training lifecycle. |
| Not a trainable graph model | `17.DynamicDomains` is not a trainable graph model: `DynamicDomainTransition` stores the strings `FromId`/`ToId`, while `DomainGraphClosure` and `OrchestratorExpander` do deterministic graph algorithms without a trained/adaptive/user state. |
| JSON/report is not evidence | There is no runtime/model readiness claim for D17; any future JSON/report/static checks must not replace unit tests of the graph. |
| No hidden deterministic shortcut | The determinism is named directly: stack/queue/hash set/order by are not trained semantics. |
| An empty bridge is not a success proof | `[]` can mean "no data/path/intermediate node" and not "the orchestration is finished". |

## 7. The status of the implementation

| Component | File | Status | What really works now |
|---|---|---|---|
| `DynamicDomainTransition` | `17.DynamicDomains/DynamicDomainGraph.cs` | Full | The record stores `FromId` and `ToId` for a directed edge. |
| `DomainGraphClosure.HasAnyDependency` | `17.DynamicDomains/DynamicDomainGraph.cs` | Full | Returns `true` if there is a routed id with a counter greater than zero in the predecessor map. |
| `DomainGraphClosure.BuildPredecessorMap` | `17.DynamicDomains/DynamicDomainGraph.cs` | Full | Computes how many other routed ids can reach every routed id. |
| `DomainGraphClosure.BuildAdjacency` | `17.DynamicDomains/DynamicDomainGraph.cs` | Full | Groups the transitions by `FromId`, removes duplicates of `ToId`. |
| `DomainGraphClosure.ReachableTargets` | `17.DynamicDomains/DynamicDomainGraph.cs` | Full | Walks the reachable ids through a stack and `seen`, avoiding an endless loop. |
| `OrchestratorExpander.FindBridgeSubPhases` | `17.DynamicDomains/DynamicDomainGraph.cs` | Full | Returns a sorted unique list of intermediate ids between the routed ids. |
| `OrchestratorExpander.FindPath` | `17.DynamicDomains/DynamicDomainGraph.cs` | Full internal | The BFS looks for a path between the source and the target or returns `[]`. |
| `DynamicDomains.csproj` | `17.DynamicDomains/DynamicDomains.csproj` | Full project shell | `net9.0`, nullable/implicit usings, assembly/root namespace `DynamicDomains`. |

## 8. Sources and drift check

The source files read for D17:

- `17.DynamicDomains/DynamicDomainGraph.cs`
- `17.DynamicDomains/DynamicDomains.csproj`
- `Tests/OrchestratorModelTests.cs` for an honest QA mapping, without launching tests

Known gaps:

- No direct unit tests on `DomainGraphClosure` and `OrchestratorExpander` were found.
- The document describes only the current deterministic helper; it does not close the future product orchestration, training or asset lifecycle.

Documentation status: D17 documented - parent review passed.
