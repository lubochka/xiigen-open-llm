# 07.GraphEngine - implementation documentation

`07.GraphEngine` is the infrastructure of the knowledge graph: it stores nodes of code or documents and directed weighted links between them, can find neighbours, compute PageRank and save/load the graph in JSON. Structural data pass through the project: `GraphNode`, `GraphEdge`, `KnowledgeGraph`, and not trained weights of a model. These are deterministic graph algorithms and persistence, not semantic reasoning, not `ILearningMachine` and not a proof of product quality.

Important for Luba: the graph helps to show "who is linked with whom" and which nodes can be more important by references. But if a graph is saved in JSON or PageRank has been computed, this does not yet mean that the system understands the meaning of the project or that a model is trained. This is only a neat map of links.

## 1. A simple UML scheme

```mermaid
classDiagram
    class GraphNode {
        +string Id
        +string Name
        +string Type
        +string FilePath
        +string Signature
        +string RawText
        +float[] Embedding
        +double PageRankScore
    }
    class GraphEdge {
        +string From
        +string To
        +string RelationType
        +double Weight
    }
    class KnowledgeGraph {
        -Dictionary~string, GraphNode~ _nodes
        -Dictionary~string, List~GraphEdge~~ _outEdges
        -Dictionary~string, List~GraphEdge~~ _inEdges
        +AddNode(GraphNode node)
        +AddEdge(GraphEdge edge)
        +OutEdges(string nodeId) IReadOnlyList~GraphEdge~
        +InEdges(string nodeId) IReadOnlyList~GraphEdge~
        +Neighbours(string nodeId) IEnumerable~GraphNode~
        +TryGetNode(string id, out GraphNode node) bool
        +int NodeCount
        +int EdgeCount
    }
    class PageRankCalculator {
        +ComputePageRank(KnowledgeGraph graph)
        +PersonalisedPageRank(KnowledgeGraph graph, IEnumerable~string~ seeds) IReadOnlyList~(string id, double score)~
    }
    class GraphSerializer {
        +Save(KnowledgeGraph graph, string path)
        +Load(string path) KnowledgeGraph
    }

    KnowledgeGraph --> GraphNode : stores nodes by id
    KnowledgeGraph --> GraphEdge : stores in/out edges
    PageRankCalculator ..> KnowledgeGraph : reads the links and writes the score
    PageRankCalculator ..> GraphNode : updates PageRankScore
    GraphSerializer ..> KnowledgeGraph : saves and restores
    GraphSerializer ..> GraphNode : serializes nodes
    GraphSerializer ..> GraphEdge : serializes edges

    note for GraphNode "FULLY IMPLEMENTED\nDTO of a node: id, name, type, text, embedding and PageRankScore."
    note for GraphEdge "FULLY IMPLEMENTED\nDTO of a directed link: From -> To, RelationType, Weight."
    note for KnowledgeGraph "FULLY IMPLEMENTED\nIn-memory graph: adds nodes/edges, returns incoming/outgoing links and neighbours."
    note for PageRankCalculator "FULLY IMPLEMENTED\nDeterministic PageRank and personalised PageRank with iterations until convergence."
    note for GraphSerializer "FULLY IMPLEMENTED\nJSON persistence: a tmp file, then a rename into the target path."
```

Legend:

| Class | What it does | Status | Where it lives |
|---|---|---|---|
| `GraphNode` | Describes one node of the graph: a class, a method, a file, an interface or another object | Full data shape | `07.GraphEngine/Models/GraphNode.cs` |
| `GraphEdge` | Describes a directed link between two nodes and its weight | Full data shape | `07.GraphEngine/Models/GraphEdge.cs` |
| `KnowledgeGraph` | Holds the dictionaries of nodes and the lists of incoming/outgoing edges | Full in-memory implementation | `07.GraphEngine/KnowledgeGraph.cs` |
| `PageRankCalculator` | Computes the importance of nodes by incoming references and weights | Full deterministic implementation | `07.GraphEngine/PageRankCalculator.cs` |
| `GraphSerializer` | Saves and loads the graph in JSON | Full persistence implementation | `07.GraphEngine/GraphSerializer.cs` |

## 2. Simulations of the connections and the expected results

| Connection | Example input | What happens | Expected result | What it does NOT prove |
|---|---|---|---|---|
| `KnowledgeGraph -> GraphNode` | `AddNode(new GraphNode { Id="a", Name="A", Type="Class" })` | `_nodes["a"]` receives a new node, the empty lists `_outEdges["a"]` and `_inEdges["a"]` are created for it | `TryGetNode("a")` returns `true`, `NodeCount == 1` | does not prove that the node was found semantically correctly |
| `KnowledgeGraph -> GraphEdge` | there are the nodes `a` and `b`, then `AddEdge(new GraphEdge { From="a", To="b", RelationType="Calls", Weight=1 })` | the edge is added to `_outEdges["a"]` and `_inEdges["b"]` | `OutEdges("a")[0].To == "b"`, `InEdges("b")[0].From == "a"` | does not prove path finding or reasoning |
| `KnowledgeGraph -> GraphEdge`, the error branch | there is only the node `a`, then the edge `a -> z` | `AddEdge` checks both endpoints and throws `InvalidOperationException` | the graph does not accept an edge to an absent node | is not business validation with `OperationResult` |
| `KnowledgeGraph -> GraphNode`, neighbours | `a -> b`, `a -> c` | `Neighbours("a")` takes `OutEdges("a")`, extracts `To`, filters the ids, returns the nodes | the list contains `b` and `c` | this is one step along outgoing edges, not a general shortest path |
| `PageRankCalculator -> KnowledgeGraph` | the triangle `a -> b -> c -> a` | `ComputePageRank` iterates the ranks, takes into account incoming edges, dangling nodes and the damping factor | the sum of `PageRankScore` is about `1.0` | PageRank does not prove semantic importance without the quality of the graph |
| `PageRankCalculator -> GraphNode` | after `ComputePageRank(g)` | the calculator writes `rank[id]` into `graph.Nodes[id].PageRankScore` | the nodes receive numeric scores | a score is not a trained confidence of a model |
| `GraphSerializer -> KnowledgeGraph` | a graph of 3 nodes and 3 edges, the path `*.graph.json` | `Save` assembles nodes/edges, writes tmp, moves the file; `Load` adds the nodes and the edges anew | after load: `NodeCount == 3`, `EdgeCount == 3` | JSON persistence is not a model asset lifecycle |

## 3. Algorithms without code in plain language

### Algorithm A: the form of the node `GraphNode`

Imagine a card in a catalogue: the name of the object, where it lies, its signature, its text and its numeric embedding are written on it. `GraphNode` is such a card for the graph.

| Field | Value |
|---|---|
| Class | `GraphNode` |
| Method/function | record properties: `Id`, `Name`, `Type`, `FilePath`, `Signature`, `RawText`, `Embedding`, `PageRankScore` |
| File and line | `07.GraphEngine/Models/GraphNode.cs:3` |
| Input parameters/DTO | object initializer, for example `{ Id="m1", Name="Run", Type="Method" }` |
| Output DTO/result | the object `GraphNode` with init-only fields and a changeable `PageRankScore` |
| Status | Full data shape |

Current behaviour: the record sets the fields but computes nothing itself. `PageRankScore` changes later through `PageRankCalculator`. The field `Embedding` stores `float[]`, but `07.GraphEngine` does not build embeddings itself.

What the algorithm does not do: it does not check that `Type` is permitted, does not read files, does not train a model and does not prove that `RawText` was chosen correctly.

### Algorithm B: the form of the link `GraphEdge`

This is an arrow on a map: from which node we go, to which node we come, what the link means and how weighty it is.

| Field | Value |
|---|---|
| Class | `GraphEdge` |
| Method/function | record properties: `From`, `To`, `RelationType`, `Weight` |
| File and line | `07.GraphEngine/Models/GraphEdge.cs:3` |
| Input parameters/DTO | object initializer, for example `{ From="a", To="b", RelationType="Calls", Weight=2.0 }` |
| Output DTO/result | the object `GraphEdge` |
| Status | Full data shape |

Current behaviour: the record stores the link and the weight. The meaning of `RelationType` is left as a string, for example `Calls`, `Defines`, `Inherits`, `Implements`.

What the algorithm does not do: it does not check whether the endpoints exist; `KnowledgeGraph.AddEdge` does that.

### Algorithm C: adding and finding nodes in `KnowledgeGraph`

This is like a card index: if a card with the same `Id` comes, the new card replaces the old one.

| Field | Value |
|---|---|
| Class | `KnowledgeGraph` |
| Method/function | `AddNode(GraphNode node)`, `TryGetNode(string id, out GraphNode node)` |
| File and line | `07.GraphEngine/KnowledgeGraph.cs:17` |
| Input parameters/DTO | `GraphNode node`, for example `Id="x", Name="X"`; for the search `id="x"` |
| Output DTO/result | `AddNode` returns nothing; `TryGetNode` returns `bool` and `out GraphNode` |
| Status | Full in-memory implementation |

Steps:
1. `AddNode` puts `node` into `_nodes` by the key `node.Id`.
2. If there are no outgoing/incoming lists for this id yet, creates empty lists.
3. If the id already existed, the node is overwritten, but the lists of edges for this id are kept.
4. `TryGetNode` looks for the id in `_nodes` and returns `true/false`.

Branches: an empty graph has `NodeCount == 0`; a repeated `AddNode` with the same id leaves one node but with new fields.

What the algorithm does not do: it does not delete old edges when a node is overwritten, does not validate `Type`, does not return `OperationResult`.

### Algorithm D: adding edges and getting neighbours in `KnowledgeGraph`

This is like adding a road between two cities that already exist. If one city is absent, the road is not built.

| Field | Value |
|---|---|
| Class | `KnowledgeGraph` |
| Method/function | `AddEdge(GraphEdge edge)`, `OutEdges(string nodeId)`, `InEdges(string nodeId)`, `Neighbours(string nodeId)` |
| File and line | `07.GraphEngine/KnowledgeGraph.cs:24` |
| Input parameters/DTO | `GraphEdge edge`, for example `From="a", To="b", Weight=1`; `nodeId="a"` |
| Output DTO/result | the lists `GraphEdge` or `IEnumerable<GraphNode>` |
| Status | Full in-memory implementation |

Steps:
1. `AddEdge` checks that `_nodes` contains `edge.From` and `edge.To`.
2. If an endpoint is absent, throws `InvalidOperationException`.
3. If both endpoints exist, adds the edge to `_outEdges[From]` and `_inEdges[To]`.
4. `OutEdges` and `InEdges` return the list if the id is found, otherwise an empty list.
5. `Neighbours` takes the outgoing edges, reads `To`, leaves only the ids that are in `_nodes`, and returns the corresponding nodes.

Branches: an unknown `nodeId` in `OutEdges`/`InEdges` gives an empty list; an unknown endpoint in `AddEdge` gives an exception; an isolated node in `Neighbours` gives an empty list.

What the algorithm does not do: there is no separate general method of path finding or shortest path in the current `KnowledgeGraph`. It documents only the implemented one-hop neighbors behavior.

### Algorithm E: ordinary PageRank

This is like computing the importance of pages by references: if important nodes refer to a node, its score grows.

| Field | Value |
|---|---|
| Class | `PageRankCalculator` |
| Method/function | `ComputePageRank(KnowledgeGraph graph)` |
| File and line | `07.GraphEngine/PageRankCalculator.cs:15` |
| Input parameters/DTO | `KnowledgeGraph graph` with nodes and weighted directed edges |
| Output DTO/result | the method returns nothing; it writes `PageRankScore` into `GraphNode` |
| Status | Full deterministic implementation |

Steps:
1. Takes the list of ids from `graph.Nodes.Keys`.
2. If the graph is empty, returns at once.
3. Initializes the rank `1.0 / n` for every node.
4. Up to `MaxIter = 100` times computes the dangling mass from the nodes without outgoing edges.
5. For every node sums the contribution of incoming edges, normalized by the total weight of the outgoing edges of the source.
6. Computes the new rank through `DampingFactor = 0.85`.
7. Sums `delta`; if `delta < 1e-6`, stops.
8. Writes the final rank into `PageRankScore`.

Branches: an empty graph does not fail; disconnected nodes receive a positive score through the teleport/dangling share; a heavier edge gives a larger contribution to the target node.

What the algorithm does not do: it does not learn, does not know the meaning of the relation type, does not build the graph and does not prove the quality of the data.

### Algorithm F: personalised PageRank

This is PageRank with a "point of interest": the teleport mass is distributed over the seed nodes.

| Field | Value |
|---|---|
| Class | `PageRankCalculator` |
| Method/function | `PersonalisedPageRank(KnowledgeGraph graph, IEnumerable<string> seeds)` |
| File and line | `07.GraphEngine/PageRankCalculator.cs:61` |
| Input parameters/DTO | `graph`; `seeds`, for example `["a"]` or `["n0","n4"]` |
| Output DTO/result | `IReadOnlyList<(string id, double score)>`, sorted by score downwards |
| Status | Full deterministic implementation |

Steps:
1. Takes the ids; if the graph is empty, returns an empty list.
2. Turns the seeds into `HashSet`.
3. If there are seeds, only the seed nodes receive the teleport; if not, the dangling mass is distributed as in the ordinary variant.
4. At every iteration computes the incoming weighted contribution.
5. Updates the rank until convergence or up to 100 iterations.
6. Returns the pairs `(id, score)` sorted by score downwards.

Branches: an empty graph returns `[]`; a seed node receives the teleport preference; several seeds share the seedWeight.

What the algorithm does not do: it does not check that the seed ids exist in the graph, does not return an explanation path, is not a trainable ranking model.

### Algorithm G: JSON save/load in `GraphSerializer`

This is like putting the whole card index and all arrows into a box, writing the box into a temporary file and then replacing the target file.

| Field | Value |
|---|---|
| Class | `GraphSerializer` |
| Method/function | `Save(KnowledgeGraph graph, string path)`, `Load(string path)` |
| File and line | `07.GraphEngine/GraphSerializer.cs:14` |
| Input parameters/DTO | `KnowledgeGraph graph`; `string path`, for example `tmp.graph.json` |
| Output DTO/result | `Save` writes a file; `Load` returns a new `KnowledgeGraph` |
| Status | Full persistence implementation |

Steps:
1. `Save` gathers `Nodes` from `graph.Nodes.Values`.
2. Gathers all `Edges` through `graph.Nodes.Keys.SelectMany(id => graph.OutEdges(id))`.
3. Writes the serialized JSON into `path + ".tmp"`.
4. Moves tmp into `path` with overwrite.
5. `Load` reads the JSON, deserializes `SerializedGraph`.
6. Creates a new `KnowledgeGraph`, first adds all nodes, then all edges.

Branches: an empty graph round-trip gives `0` nodes and `0` edges; if the JSON is not deserialized, the code throws `InvalidOperationException`.

What the algorithm does not do: graph persistence is not a model asset lifecycle, a checkpoint, a manifest, a locator or a trained state.

## 4. Where the logic sits in the code

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| Node DTO | `07.GraphEngine/Models/GraphNode.cs:3` | fixes the fields of a node | the shape of the graph data | the validity of the type or the quality of the embedding |
| Edge DTO | `07.GraphEngine/Models/GraphEdge.cs:3` | fixes a directed link and the weight | the shape of the link | the existence of the endpoints |
| Graph mutation/search | `07.GraphEngine/KnowledgeGraph.cs:17` | the central in-memory state | add/get/edge/neighbors/count behavior | general path finding |
| PageRank | `07.GraphEngine/PageRankCalculator.cs:15` | deterministic ranking by the structure of the graph | iterative PageRank and personalised PageRank | semantic reasoning |
| Persistence | `07.GraphEngine/GraphSerializer.cs:14` | JSON save/load boundary | round-trip graph state | model asset lifecycle |

## 5. Short important code quotes

> **Why it matters:** `GraphNode` shows which data are really stored in a node. `Embedding` is only a field here and not a computation of an embedding. `PageRankScore` is changeable, because `PageRankCalculator` writes the result there.

```csharp
public string RawText       { get; init; } = "";
public float[] Embedding    { get; init; } = [];
public double PageRankScore { get; set; }
```

Source: `07.GraphEngine/Models/GraphNode.cs:10`.

> **Why it matters:** `AddNode` overwrites a node by id and guarantees the presence of the lists of incoming/outgoing edges. Input: `GraphNode { Id="x" }`. Output: the state of the graph changes, but the method returns nothing.

```csharp
_nodes[node.Id] = node;
_outEdges.TryAdd(node.Id, []);
_inEdges.TryAdd(node.Id, []);
```

Source: `07.GraphEngine/KnowledgeGraph.cs:19`.

> **Why it matters:** this is the only strict validation branch when an edge is added. If `To="z"` is absent, the code throws an exception and does not add the link.

```csharp
if (!_nodes.ContainsKey(edge.From) || !_nodes.ContainsKey(edge.To))
    throw new InvalidOperationException($"Both endpoints must exist: {edge.From} → {edge.To}");
```

Source: `07.GraphEngine/KnowledgeGraph.cs:26`.

> **Why it matters:** `Neighbours` implements only a one-hop move along outgoing edges. Inside, the method takes `OutEdges`, then turns the `To` ids into `GraphNode`.

```csharp
OutEdges(nodeId)
    .Select(e => e.To)
    .Where(_nodes.ContainsKey)
    .Select(id => _nodes[id]);
```

Source: `07.GraphEngine/KnowledgeGraph.cs:39`.

> **Why it matters:** PageRank uses the fixed parameters `0.85`, `1e-6`, `100`. This is a deterministic numerical algorithm and not a trainable model.

```csharp
private const double DampingFactor = 0.85;
private const double Convergence  = 1e-6;
private const int    MaxIter      = 100;
```

Source: `07.GraphEngine/PageRankCalculator.cs:11`.

> **Why it matters:** the formula shows the actual current behavior: the rank of a node is made of the base teleport and the contribution of the incoming weighted edges plus the dangling share.

```csharp
double newRank = (1 - DampingFactor) / n
               + DampingFactor * (sum + dangling / n);
```

Source: `07.GraphEngine/PageRankCalculator.cs:43`.

> **Why it matters:** the personalised branch differs by the teleport: if a node is in the seeds, it receives the seedWeight, otherwise the teleport equals zero. This is a bias towards the seed nodes, not semantic training.

```csharp
double teleport = seedSet.Contains(id) ? seedWeight : 0;
double danglingShare = seedSet.Count > 0
    ? (seedSet.Contains(id) ? dangling * seedWeight : 0)
    : dangling / n;
```

Source: `07.GraphEngine/PageRankCalculator.cs:84`.

> **Why it matters:** persistence writes a tmp file and then renames it. This confirms the atomic-write style but does not prove a model lifecycle.

```csharp
var tmp = path + ".tmp";
File.WriteAllText(tmp, JsonSerializer.Serialize(data, JsonOpts));
File.Move(tmp, path, overwrite: true);
```

Source: `07.GraphEngine/GraphSerializer.cs:24`.

## 6. Test/e2e/QA mapping and honest gaps

| Behaviour | Evidence | What it confirms | Limit |
|---|---|---|---|
| A node is added and found | `Tests/GraphEngineTests.cs:20` | `AddNode` + `TryGetNode` return the expected `Name` | does not check all fields of `GraphNode` |
| An edge to an unknown endpoint cannot be added | `Tests/GraphEngineTests.cs:29` | `AddEdge` throws `InvalidOperationException` | exception-based API, not `OperationResult` |
| In/out edges work | `Tests/GraphEngineTests.cs:38` | `OutEdges("a")` and `InEdges("a")` give the right endpoints | synthetic triangle only |
| The PageRank sum is about 1 | `Tests/GraphEngineTests.cs:48` | the ranks are normalized on the triangle | not a benchmark of the graph quality |
| The personalised seed is higher | `Tests/GraphEngineTests.cs:59` | the seed `"a"` becomes the top score in the triangle | does not explain semantic relevance |
| Save/load roundtrip | `Tests/GraphEngineTests.cs:69` | 3 nodes and 3 edges are restored | not a model asset lifecycle |
| Empty graph/counts | `Tests/GraphEngineEdgeCaseTests.cs:14` | an empty graph and the PageRank empty branches do not fail | does not check malformed JSON |
| Node overwrite | `Tests/GraphEngineEdgeCaseTests.cs:42` | a repeated id overwrites the node | does not check the consequences for old edges |
| Neighbours | `Tests/GraphEngineEdgeCaseTests.cs:56` | one-hop outgoing neighbors are returned | shortest path is absent |
| Disconnected PageRank | `Tests/GraphEngineEdgeCaseTests.cs:86` | disconnected nodes receive a positive score and the sum is about 1 | does not prove semantic importance |
| Weight sensitivity | `Tests/GraphEngineEdgeCaseTests.cs:137` | a heavy edge raises the score of the target | only a small synthetic graph |
| Empty save/load | `Tests/GraphEngineEdgeCaseTests.cs:155` | empty graph round-trip | does not check a schema migration |

In this bounded work order no tests were launched because of a direct prohibition. The QA mapping rests on the test files that were read and on line refs, and not on a fresh runtime report.

Honest gaps:

- The current `KnowledgeGraph` has no separate method of path search, shortest path or full traversal. There is only `Neighbours(string nodeId)` for one-hop outgoing neighbors.
- There is no deletion of nodes/edges.
- There is no schema validation for `GraphNode.Type` and `GraphEdge.RelationType`.
- `GraphSerializer.Load` does not contain a versioned schema migration.

## 7. Checks against false readiness

- `07.GraphEngine` is not `ILearningMachine`; there is no `TrainBatch`, checkpoint, manifest, locator or learned state here.
- PageRank and personalised PageRank are deterministic graph algorithms. They must not be passed off as a trainable semantic authority.
- The JSON file after `GraphSerializer.Save` is persistence evidence and not a model asset lifecycle and not proof of product reasoning quality.
- The presence of the `Embedding` field in `GraphNode` does not mean that GraphEngine trains embeddings or checks their quality.
- Static grep, JSON/report/smoke evidence do not replace real graph behavior tests if runtime graph behavior is claimed.

## 8. The table of the implementation status

| Component | File | Status | What really works now |
|---|---|---|---|
| `GraphNode` | `07.GraphEngine/Models/GraphNode.cs` | Full | DTO fields: `Id`, `Name`, `Type`, `FilePath`, `Signature`, `RawText`, `Embedding`, mutable `PageRankScore` |
| `GraphEdge` | `07.GraphEngine/Models/GraphEdge.cs` | Full | DTO fields: `From`, `To`, `RelationType`, `Weight` |
| `KnowledgeGraph` | `07.GraphEngine/KnowledgeGraph.cs` | Full | `AddNode`, `AddEdge`, `OutEdges`, `InEdges`, `Neighbours`, `TryGetNode`, `NodeCount`, `EdgeCount` |
| `PageRankCalculator` | `07.GraphEngine/PageRankCalculator.cs` | Full | `ComputePageRank` mutates `PageRankScore`; `PersonalisedPageRank` returns sorted scores |
| `GraphSerializer` | `07.GraphEngine/GraphSerializer.cs` | Full | `Save` writes JSON through `.tmp`; `Load` reconstructs graph |
| Path search | there is no separate method | Not implemented | Documented as a gap: there is only the one-hop `Neighbours`, not full path finding |
| Product semantic reasoning | absent in this project | Not implemented | The graph infrastructure can support RAG but is not trained reasoning |

Documentation status: draft/pass for D2B sub-agent evidence. Last verified against source: 2026-06-08. Known gaps: no fresh test run by work-order rule; no implemented full path search; no delete/update APIs; no schema migration.
