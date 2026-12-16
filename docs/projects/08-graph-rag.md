# 08.GraphRag - implementation documentation

`08.GraphRag` is the infrastructure of Graph Retrieval-Augmented Generation (Graph RAG): it takes the knowledge graph from `07.GraphEngine`, embeddings from `05.Embeddings`, the vector index from `06.VectorSearch`, and then assembles a text context for the next layer. The project does not generate an answer itself, does not train a model and is not `ILearningMachine`. Its current deterministic/heuristic logic: embed the query, find similar nodes, expand through personalised PageRank, merge the results and assemble `ContextText`.

In simple words: this is like a librarian's assistant who first finds cards similar by text, then looks which cards are important in the graph of links, and puts the best fragments into one context folder. But the presence of such a folder does not prove the quality of the final answer of the model and is not evidence of training.

## 1. A simple UML scheme

```mermaid
classDiagram
    class Indexer {
        -EmbeddingModel _embedder
        -IVectorIndex _vectorIndex
        +Indexer(EmbeddingModel embedder, IVectorIndex vectorIndex)
        +IndexGraphAsync(KnowledgeGraph graph, CancellationToken ct) Task
    }
    class LocalSearch {
        -EmbeddingModel _embedder
        -IVectorIndex _vectorIndex
        -KnowledgeGraph _graph
        +Search(string query, int topK) List~SearchResult~
    }
    class GlobalSearch {
        -EmbeddingModel _embedder
        -IVectorIndex _vectorIndex
        -KnowledgeGraph _graph
        -PageRankCalculator _pageRank
        +Search(string query, int seedK, int topK) List~SearchResult~
    }
    class HybridRetriever {
        -LocalSearch _local
        -GlobalSearch _global
        +Retrieve(string query, int topK) RetrievalContext
    }
    class RetrievalContext {
        +string Query
        +List~SearchResult~ Results
        +string ContextText
        +int TokenCount
    }
    class SearchResult {
        +string NodeId
        +string Name
        +string Type
        +string RawText
        +float VectorScore
        +double GraphScore
        +double CombinedScore
        +string Source
    }
    class EmbeddingModel
    class IVectorIndex
    class KnowledgeGraph
    class PageRankCalculator

    Indexer ..> EmbeddingModel : builds an embedding
    Indexer ..> IVectorIndex : writes the node vector
    Indexer ..> KnowledgeGraph : reads nodes
    LocalSearch ..> EmbeddingModel : query -> vector
    LocalSearch ..> IVectorIndex : vector nearest search
    LocalSearch ..> KnowledgeGraph : id -> GraphNode
    LocalSearch --> SearchResult : local rows
    GlobalSearch ..> EmbeddingModel : query -> vector
    GlobalSearch ..> IVectorIndex : seed ids
    GlobalSearch ..> PageRankCalculator : personalised PageRank
    GlobalSearch ..> KnowledgeGraph : id -> GraphNode
    GlobalSearch --> SearchResult : global rows
    HybridRetriever ..> LocalSearch : local candidates
    HybridRetriever ..> GlobalSearch : graph candidates
    HybridRetriever --> RetrievalContext : merged context
    RetrievalContext --> SearchResult : contains results

    note for Indexer "FULLY IMPLEMENTED\nGoes over the nodes of the graph, chooses the text of a node, builds an embedding and puts it into the vector index."
    note for LocalSearch "FULLY IMPLEMENTED\nLocal retrieval: query embedding -> nearest vector hits -> SearchResult by the nodes of the graph."
    note for GlobalSearch "FULLY IMPLEMENTED\nGlobal retrieval: vector seeds -> personalised PageRank -> SearchResult by structural closeness."
    note for HybridRetriever "FULLY IMPLEMENTED\nMerges local/global, weighs, deduplicates by NodeId and builds ContextText."
    note for RetrievalContext "FULLY IMPLEMENTED\nDTO of the retrieval answer: query, results, context text, rough token count."
    note for SearchResult "FULLY IMPLEMENTED\nDTO of one found record: node fields, vector score, graph score, combined score, source."
```

Legend:

| Class | What it does | Status | Where it lives |
|---|---|---|---|
| `Indexer` | Indexes the nodes of `KnowledgeGraph` into `IVectorIndex` through `EmbeddingModel` | Full implementation | `08.GraphRag/Indexer.cs` |
| `LocalSearch` | Looks for similar nodes by vector similarity and returns `SearchResult` | Full implementation | `08.GraphRag/LocalSearch.cs` |
| `GlobalSearch` | Finds seed nodes through the vector index and expands them through personalised PageRank | Full implementation | `08.GraphRag/GlobalSearch.cs` |
| `HybridRetriever` | Merges the local/global results and builds the final context | Full implementation | `08.GraphRag/HybridRetriever.cs` |
| `RetrievalContext` | DTO of the final retrieval context | Full data shape | `08.GraphRag/Models/RetrievalContext.cs` |
| `SearchResult` | DTO of one found record | Full data shape | `08.GraphRag/Models/SearchResult.cs` |

## 2. Simulations of the connections and the expected results

| Connection | Example input | What happens | Expected result | What it does NOT prove |
|---|---|---|---|---|
| `Indexer -> KnowledgeGraph` | a graph with the node `Id="n1", RawText="OAuth flow"` | `IndexGraphAsync` goes over `graph.Nodes.Values` | every node is considered once | does not prove the completeness of the graph construction |
| `Indexer -> EmbeddingModel` | a node with `RawText=""`, `Signature="void Run()"`, `Name="Run"` | `Signature` is chosen, then `_embedder.Embed(text)` | `float[] embedding` is created | does not prove the quality of the embedding |
| `Indexer -> IVectorIndex` | the embedding for `n1` and the metadata `{name,type,filePath}` | `_vectorIndex.Add(embedding, node.Id, meta)` | the vector index receives a record with the id of the node | does not prove retrieval quality |
| `LocalSearch -> EmbeddingModel` | query `"OAuth"` | the query turns into a vector through `_embedder.Embed(query)` | there is `queryVec` for the vector search | is not semantic reasoning |
| `LocalSearch -> IVectorIndex` | `queryVec`, `topK=10` | `_vectorIndex.Search(queryVec, topK)` returns the hits `(id, score)` | a list of candidate ids | does not prove that the ids are relevant for the product |
| `LocalSearch -> KnowledgeGraph` | hit id `"n1"` | `TryGetNode` filters the hits that are not in the graph | only existing nodes get into the result | missing graph nodes silently dropped |
| `GlobalSearch -> IVectorIndex` | query `"auth"`, `seedK=5` | the vector search chooses the seed ids | the seeds are passed into personalised PageRank | the seed ids are not a trained ground truth |
| `GlobalSearch -> PageRankCalculator` | seeds `["n1"]` | `PersonalisedPageRank(_graph, seeds)` ranks all nodes by the structure | sorted graph scores | a PageRank score is not a model confidence |
| `HybridRetriever -> LocalSearch/GlobalSearch` | `Retrieve("auth", topK:15)` | launches both searches, then merges | the local/global candidates are merged | does not prove the quality of the LLM answer |
| `HybridRetriever -> RetrievalContext` | merged results with raw text | `BuildContext` adds snippets up to the limit `MaxTokens * 4` | `ContextText`, `TokenCount=contextText.Length/4` | a rough token estimate is not tokenizer evidence |

## 3. Algorithms without code in plain language

### Algorithm A: the DTO `SearchResult`

This is the card of one found node: who was found, which text can be given to the model, which scores came from the vector and graph branches.

| Field | Value |
|---|---|
| Class | `SearchResult` |
| Method/function | record properties: `NodeId`, `Name`, `Type`, `RawText`, `VectorScore`, `GraphScore`, `CombinedScore`, `Source` |
| File and line | `08.GraphRag/Models/SearchResult.cs:3` |
| Input parameters/DTO | object initializer, for example `NodeId="n1", Source="local"` |
| Output DTO/result | a `SearchResult` row |
| Status | Full data shape |

Current behaviour: the record stores values. `Source` can be `"local"`, `"global"` or `"hybrid"` by the current retriever branches.

What it does not do: it does not validate the source, does not explain why the node is relevant, does not prove the quality of RAG.

### Algorithm B: the DTO `RetrievalContext`

This is the folder that retrieval prepares for the next layer: the original query, the list of found cards, the glued text and a rough estimate of tokens.

| Field | Value |
|---|---|
| Class | `RetrievalContext` |
| Method/function | record properties: `Query`, `Results`, `ContextText`, `TokenCount` |
| File and line | `08.GraphRag/Models/RetrievalContext.cs:3` |
| Input parameters/DTO | object initializer from `HybridRetriever.Retrieve` |
| Output DTO/result | `RetrievalContext` |
| Status | Full data shape |

Current behaviour: the DTO computes nothing itself; `HybridRetriever` fills the values.

What it does not do: it does not call the LLM, does not check the factual accuracy of the answer, does not store training evidence.

### Algorithm C: indexing the graph into the vector index

This is like going over all cards of the graph, choosing the best text of a card and putting its numeric fingerprint into a fast search.

| Field | Value |
|---|---|
| Class | `Indexer` |
| Method/function | `IndexGraphAsync(KnowledgeGraph graph, CancellationToken ct = default)` |
| File and line | `08.GraphRag/Indexer.cs:23` |
| Input parameters/DTO | `KnowledgeGraph graph`; optional `CancellationToken` |
| Output DTO/result | `Task`; side effect: records in `IVectorIndex` |
| Status | Full implementation |

Steps:
1. Takes every `GraphNode` from `graph.Nodes.Values`.
2. Checks cancellation through `ct.ThrowIfCancellationRequested()`.
3. Chooses the text through `BuildNodeText`: first `RawText`, then `Signature`, then `Name`.
4. Builds the embedding through `_embedder.Embed(text)` inside `Task.Run`.
5. Assembles the metadata: `name`, `type`, `filePath`.
6. Adds the embedding to `_vectorIndex` with `node.Id`.

Branches: `RawText` has priority over `Signature`, `Signature` over `Name`; a cancellation interrupts the process; an empty graph adds nothing.

What it does not do: it does not build `KnowledgeGraph` itself, does not train embeddings, does not check that `IVectorIndex` persistence is switched on.

### Algorithm D: local search

These are the nearest similar cards by numbers: the question turns into an embedding, the vector index returns ids, the graph gives the text and PageRank.

| Field | Value |
|---|---|
| Class | `LocalSearch` |
| Method/function | `Search(string query, int topK = 10)` |
| File and line | `08.GraphRag/LocalSearch.cs:24` |
| Input parameters/DTO | `query`, for example `"OAuth flow"`; `topK` |
| Output DTO/result | `List<SearchResult>` |
| Status | Full implementation |

Steps:
1. `_embedder.Embed(query)` builds the query vector.
2. `_vectorIndex.Search(queryVec, topK)` returns the hits `(id, score)`.
3. The hits are filtered through `_graph.TryGetNode(h.id, out _)`.
4. `GraphNode` is taken for every existing id.
5. `SearchResult` is created: `VectorScore=h.score`, `GraphScore=node.PageRankScore`, `CombinedScore=h.score + node.PageRankScore`, `Source="local"`.
6. The results are sorted by `CombinedScore` downwards.

Branches: if a vector hit id is absent in the graph, it is dropped; if the graph PageRank was not computed, `GraphScore` will be the current value of the node, usually the default `0`.

What it does not do: it does not expand along the graph, does not call PageRank, does not generate an answer.

### Algorithm E: global search through personalised PageRank

This is a search "near important linked nodes": first the seed nodes are chosen by vector similarity, then the graph structure raises the linked nodes.

| Field | Value |
|---|---|
| Class | `GlobalSearch` |
| Method/function | `Search(string query, int seedK = 5, int topK = 20)` |
| File and line | `08.GraphRag/GlobalSearch.cs:32` |
| Input parameters/DTO | `query`, `seedK`, `topK` |
| Output DTO/result | `List<SearchResult>` |
| Status | Full implementation |

Steps:
1. The query turns into a vector through `_embedder.Embed(query)`.
2. The vector index looks for the `seedK` nearest ids.
3. These ids are passed into `_pageRank.PersonalisedPageRank(_graph, seeds)`.
4. The first `topK` scores are taken.
5. The scores are filtered through `_graph.TryGetNode`.
6. `SearchResult` is created with `GraphScore=t.score`, `CombinedScore=t.score`, `Source="global"`.

Branches: if the graph is empty, PageRank returns an empty list; if a seed is absent in the graph, the behaviour depends on `PageRankCalculator` and the graph ids, but the result is filtered by `TryGetNode` anyway.

What it does not do: it does not use the vector score in the final global result, does not explain the path, does not train the ranking.

### Algorithm F: the hybrid merge and the assembly of the context

This is the final folder: local results receive the weight `0.6`, global ones `0.4`, identical `NodeId` values are merged.

| Field | Value |
|---|---|
| Class | `HybridRetriever` |
| Method/function | `Retrieve(string query, int topK = 15)` |
| File and line | `08.GraphRag/HybridRetriever.cs:24` |
| Input parameters/DTO | `query`, `topK` |
| Output DTO/result | `RetrievalContext` |
| Status | Full implementation |

Steps:
1. Launches `_local.Search(query, topK)`.
2. Launches `_global.Search(query, topK: topK)`.
3. `MergeAndRank` puts the local results into a dictionary by `NodeId`, multiplying `CombinedScore` by `LocalWeight = 0.6`.
4. For a global result with the same `NodeId` adds `GraphScore * GlobalWeight = 0.4` and sets `Source="hybrid"`.
5. For a new global result puts `CombinedScore = GraphScore * 0.4`, `Source="global"`.
6. Sorts the merged values by `CombinedScore`, takes `topK`.
7. `BuildContext` makes the snippets: if `RawText` is empty, uses `"[Type] Name"`, otherwise adds the raw text.
8. Stops the assembly if `used + snippet.Length > MaxTokens * 4`, where `MaxTokens = 3000`.
9. Returns `RetrievalContext` with `TokenCount = contextText.Length / 4`.

Branches: an identical `NodeId` becomes `hybrid`; a result only in local stays `local`; a result only in global stays `global`; an empty `RawText` gives a short fallback snippet.

What it does not do: `TokenCount` is a rough estimate, not BPE tokenization; `Retrieve` does not check the hallucination risk and does not call a generator.

## 4. Where the logic sits in the code

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| DTO of the result | `08.GraphRag/Models/SearchResult.cs:3` | a single row of the retrieval output | the shape of the score/source fields | the relevance of the result |
| DTO of the context | `08.GraphRag/Models/RetrievalContext.cs:3` | the final object for the next layer | query/results/context/token estimate | the quality of the model's answer |
| Graph indexing | `08.GraphRag/Indexer.cs:23` | links graph nodes with the vector index | embedding + vector add pipeline | training of embeddings |
| Local search | `08.GraphRag/LocalSearch.cs:24` | direct vector retrieval by query | local candidates | global graph reasoning |
| Global search | `08.GraphRag/GlobalSearch.cs:32` | vector seeds + personalised PageRank | graph-expanded candidates | trained ranker |
| Hybrid merge | `08.GraphRag/HybridRetriever.cs:24` | merging the retrieval branches into a context | weighted merge/context build | RAG product quality |

## 5. Short important code quotes

> **Why it matters:** `Indexer` depends explicitly on `EmbeddingModel` and `IVectorIndex`: GraphRag does not build the embedding model itself and is not a vector index.

```csharp
private readonly EmbeddingModel _embedder;
private readonly IVectorIndex   _vectorIndex;
```

Source: `08.GraphRag/Indexer.cs:14`.

> **Why it matters:** choosing the text of a node has real branches. If there is `RawText`, it wins; otherwise `Signature` is taken; otherwise `Name`.

```csharp
if (!string.IsNullOrEmpty(node.RawText)) return node.RawText;
if (!string.IsNullOrEmpty(node.Signature)) return node.Signature;
return node.Name;
```

Source: `08.GraphRag/Indexer.cs:44`.

> **Why it matters:** local search proves the path query -> vector hits -> graph nodes. Missing ids are dropped through `TryGetNode`.

```csharp
float[] queryVec = _embedder.Embed(query);
var hits = _vectorIndex.Search(queryVec, topK);
```

Source: `08.GraphRag/LocalSearch.cs:26`.

> **Why it matters:** the local `CombinedScore` is a simple sum of the vector score and the already recorded PageRank. This is a heuristic score, not a trained confidence.

```csharp
VectorScore  = h.score,
GraphScore   = node.PageRankScore,
CombinedScore = h.score + node.PageRankScore,
```

Source: `08.GraphRag/LocalSearch.cs:40`.

> **Why it matters:** global search takes the seed ids from the vector index and then calls personalised PageRank. This is a structural expansion, not the generation of an answer.

```csharp
var seeds = _vectorIndex.Search(queryVec, seedK).Select(h => h.id);
var pprScores = _pageRank.PersonalisedPageRank(_graph, seeds);
```

Source: `08.GraphRag/GlobalSearch.cs:35`.

> **Why it matters:** the weights of the hybrid merge are fixed as the constants `0.6` and `0.4`; they are not trained in the current code.

```csharp
private const double LocalWeight  = 0.6;
private const double GlobalWeight = 0.4;
private const int    MaxTokens    = 3_000;
```

Source: `08.GraphRag/HybridRetriever.cs:11`.

> **Why it matters:** if one node is found both by local and by global, the source becomes `"hybrid"`, and the score is made of the local-weighted existing score and the global graph score.

```csharp
CombinedScore = existing.CombinedScore + r.GraphScore * GlobalWeight,
Source        = "hybrid"
```

Source: `08.GraphRag/HybridRetriever.cs:63`.

> **Why it matters:** the context builder limits the text by the approximate formula `MaxTokens * 4`; this is not a real tokenizer.

```csharp
if (used + snippet.Length > MaxTokens * 4) break;
sb.AppendLine(snippet);
```

Source: `08.GraphRag/HybridRetriever.cs:94`.

## 6. Test/e2e/QA mapping and honest gaps

A focused `rg` over `Tests` and `08.GraphRag` did not find direct tests of `GraphRag`, `RetrievalContext`, `HybridRetriever`, `LocalSearch`, `GlobalSearch` or `Indexer`. Only a project reference in `Tests/LlmFromScratch.Tests.csproj` and tests of the neighbouring components were found.

| Behaviour | Current evidence | Status | Limit / next work order |
|---|---|---|---|
| `Indexer.IndexGraphAsync` builds embeddings and writes into `IVectorIndex` | source evidence `08.GraphRag/Indexer.cs:23` | QA gap | a targeted unit/integration test with a fake embedder or a small real graph/index is needed |
| `LocalSearch.Search` filters missing graph ids and computes the scores | source evidence `08.GraphRag/LocalSearch.cs:24` | QA gap | a test with controlled `IVectorIndex` hits and `KnowledgeGraph` is needed |
| `GlobalSearch.Search` uses vector seeds + personalised PageRank | source evidence `08.GraphRag/GlobalSearch.cs:32` | QA gap | a test where a seed affects the top results is needed |
| `HybridRetriever.Retrieve` merge/deduplicate/source labels/context limit | source evidence `08.GraphRag/HybridRetriever.cs:24` | QA gap | a test for the local/global duplicate `NodeId`, the source `"hybrid"` and the context limit is needed |
| `SearchResult` and `RetrievalContext` shapes | source evidence model files | QA gap | the DTO shape is covered by compilation, but there are no behavioral tests |
| Neighbouring dependencies | `Tests/VectorSearchTests.cs`, `Tests/GraphEngineTests.cs`, `Tests/IntegrationTests2.cs` | related only | confirm the neighbouring projects but not the GraphRag pipeline |

In this bounded work order no tests were launched because of a direct prohibition. Therefore the document makes no runtime claim that GraphRag tests pass.

## 7. Checks against false readiness

- `08.GraphRag` is not `ILearningMachine`; there is no `TrainBatch`, checkpoint, manifest, locator or learned state here.
- Retrieval outputs (`SearchResult`, `RetrievalContext`) are not evidence of training a model and do not prove product RAG quality.
- The vector score, PageRank score and hybrid score are deterministic/heuristic infrastructure and not a trained semantic confidence.
- A JSON/report/static check cannot replace real GraphRag unit/integration tests if runtime retrieval behavior is claimed.
- The assembly of `ContextText` does not prove that the downstream LLM will answer correctly or without hallucination.

## 8. The table of the implementation status

| Component | File | Status | What really works now |
|---|---|---|---|
| `SearchResult` | `08.GraphRag/Models/SearchResult.cs` | Full | DTO fields: `NodeId`, `Name`, `Type`, `RawText`, `VectorScore`, `GraphScore`, `CombinedScore`, `Source` |
| `RetrievalContext` | `08.GraphRag/Models/RetrievalContext.cs` | Full | DTO fields: `Query`, `Results`, `ContextText`, `TokenCount` |
| `Indexer` | `08.GraphRag/Indexer.cs` | Full source implementation, QA gap | `IndexGraphAsync` indexes graph nodes into `IVectorIndex`; direct tests not found |
| `LocalSearch` | `08.GraphRag/LocalSearch.cs` | Full source implementation, QA gap | `Search` embeds query, calls vector index, maps hits to graph nodes |
| `GlobalSearch` | `08.GraphRag/GlobalSearch.cs` | Full source implementation, QA gap | `Search` uses vector seeds and personalised PageRank |
| `HybridRetriever` | `08.GraphRag/HybridRetriever.cs` | Full source implementation, QA gap | `Retrieve` merges local/global results and builds bounded context text |
| Product RAG quality | absent in this project | Not proven | runtime retrieval tests and downstream answer-quality gates are needed |
| Trained semantic reasoning | absent in this project | Not implemented | deterministic retrieval infrastructure, not trained reasoning |

Documentation status: draft/pass for D2C sub-agent evidence. Last verified against source: 2026-06-08. Known gaps: no direct GraphRag tests found; no fresh test run by work-order rule; no trained model evidence; token count is rough estimate.
