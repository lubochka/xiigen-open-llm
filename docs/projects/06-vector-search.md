# 06.VectorSearch - implementation documentation

`06.VectorSearch` is the infrastructure of searching for the nearest vectors. It accepts ready `float[]` vectors, stores them together with an `id` and optional metadata, and then returns the nearest `id` values by a numeric measure of similarity. This matters for RAG, memory, search by embeddings and future trainable modules, but the project itself is not a trainable semantic authority: `BruteForceIndex`, `HnswIndex` and `Distances` do not learn, do not understand text and do not prove the quality of a model.

## 1. A simple UML scheme

```mermaid
classDiagram
    class IVectorIndex {
        <<interface>>
        +int Count
        +Add(float[] vector, string id, Dictionary~string,string~? metadata)
        +Search(float[] query, int topK) List~(string id, float score)~
    }
    class IndexEntry {
        +string Id
        +float[] Vector
        +Dictionary~string,string~ Metadata
    }
    class Distances {
        +CosineSimilarity(float[] a, float[] b) float
        +EuclideanDistance(float[] a, float[] b) float
        +InnerProduct(float[] a, float[] b) float
    }
    class BruteForceIndex {
        -List~IndexEntry~ _entries
        -int _dimensions
        +Add(float[] vector, string id, Dictionary~string,string~? metadata)
        +Search(float[] query, int topK) List~(string id, float score)~
        +Save(string path)
        +Load(string path) BruteForceIndex
    }
    class HnswIndex {
        -List~float[]~ _vectors
        -List~string~ _ids
        -List~List~List~int~~~ _graph
        -int _dimensions
        +HnswIndex(int m, int efConstruction, int efSearch)
        +SetEfSearch(int ef)
        +Add(float[] vector, string id, Dictionary~string,string~? metadata)
        +Search(float[] query, int topK) List~(string id, float score)~
        +Save(string path)
        +Load(string path) HnswIndex
    }

    IVectorIndex <|.. BruteForceIndex
    IVectorIndex <|.. HnswIndex
    BruteForceIndex --> IndexEntry : stores the records
    BruteForceIndex --> Distances : computes the cosine
    HnswIndex --> Distances : computes the cosine
```

## 2. Simulations of the connections and the expected results

| Connection | Example input | What happens | Expected result | What must not be considered a proof |
|---|---|---|---|---|
| `05.Embeddings` -> `BruteForceIndex.Add` | `Embed("alpha")` gives `float[]`, then `Add(vector, "alpha")` | the index saves the vector and the id as `IndexEntry` | the next search by the same vector can return `"alpha"` as top-1 | it must not be claimed that the search understood the word "alpha"; it compared numbers |
| `BruteForceIndex.Search` -> `Distances.CosineSimilarity` | query `[1, 0.1, 0]`, the records `[1,0,0]`, `[0,1,0]` | the index scans all records, computes the cosine, sorts by score downwards | the first will be the id with the maximum cosine | the fact of a top-1 by itself must not be accepted as a proof of the quality of embeddings on a real corpus |
| `HnswIndex.Add` -> graph | several vectors with `m: 8`, `efConstruction: 40` | every node is given a random level, then bidirectional links with the neighbours are built | `Count` grows, the search receives candidates through the graph | the accuracy of exact KNN must not be claimed: HNSW is approximate here |
| `HnswIndex.Save` -> `HnswIndex.Load` | the path `*.hnsw` | the index serializes vectors/ids/meta/graph into a temporary file and renames it | after loading, a search by the same request returns the expected id in the test | the JSON of the index file is not enough for a claim of product-quality retrieval |
| `Distances` -> both indexes | a zero or orthogonal vector | the cosine computes dot/norm, with an almost zero denominator returns `0f` | no division by zero in this helper | this is not training and not semantic reasoning |
| the refusal branch `BruteForceIndex.Add` (since 30.10.2026) | the index holds two rows of the length 2, `Add([1,0,0], "лишняя")` comes (the id means "superfluous") | the check of the shape fires before the only changing line | `ArgumentException` with the text `VECTOR_DIMENSION_MISMATCH: expected 2, actual 3`; `Count` stays 2; the answer to the former request matches bit for bit | a refusal before the state changes is not the same as a rollback in the middle of an addition; a rollback is not proven |
| the refusal branch `BruteForceIndex.Search` (since 30.10.2026) | the same index, the request `[1]` or `[1,0,0]` | the check of the length of the request fires before the first comparison | `ArgumentException` with the text `QUERY_DIMENSION_MISMATCH: expected 2, actual 1` (or `actual 3`) | before, a short request answered silently and wrongly, while a long one failed inside the comparison; this was measured by substitution controls and not derived by reasoning |
| the ownership branch `BruteForceIndex.Add` (since 30.10.2026) | `Add(callerVector, "совпадает")` (the id means "matches"), then the calling side changes `callerVector` | a copy lies in the record, foreign cells do not affect it | the answer to the former request did not change: `совпадает:1;в-стороне:0.6` before and after (the second id means "aside") | this does not prove the immutability of the record `IndexEntry` itself; it is only proven that no public member gives it out |
| the refusal branch `HnswIndex.Load`, visible corruption of the navigation (since 01.11.2026) | a saved file of eight nodes where the entry point is named 99, or node 0 refers to the neighbour 99 or -1 | the check of the navigation fires before an instance is created | `InvalidOperationException` with the code `INDEX_ENTRY_POINT_OUT_OF_RANGE` or `INDEX_NEIGHBOUR_OUT_OF_RANGE`; a usable instance is not given out | before, such a file loaded and the index exception came during the walk; on a full graph of eight nodes this is every request, on a large sparse one only a part of the requests, therefore "always at once" must not be claimed |
| the refusal branch `HnswIndex.Load`, silent corruption of the navigation (since 01.11.2026) | the same file where the entry point is -1 with eight vectors, or node 0 has an empty list of levels, or the top level is 7 with a single-level entry point | the same check of the navigation fires before an instance is created | `InvalidOperationException` with the code `INDEX_ENTRY_POINT_OUT_OF_RANGE`, `INDEX_GRAPH_NODE_EMPTY` or `INDEX_MAX_LEVEL_MISMATCH` | this is the most dangerous group: before, the first case answered with an empty list while the counter was not empty, and the two others gave neither an exception nor a different answer on twelve frozen requests: there was corruption, but no sign of it; a refusal at loading does not prove the full integrity of the index |

| the refusal branch `HnswIndex.Load`, cross-node corruption of the levels (since 01.11.2026, the third record) | the same file of eight nodes where the top level of the entry point 5 starts to refer to node 0 (which has only the zero level), or node 0 receives two empty levels and becomes deeper than the declared top | two new cross-node checks fire before an instance is created | `InvalidOperationException` with the code `INDEX_NEIGHBOUR_LEVEL_MISSING` ("node 5 level 1 points at node 0, which has only 1 levels") or `INDEX_MAX_LEVEL_NOT_GLOBAL` ("top level 1 disagrees with the deepest stored node 0, whose top level is 2") | **this is the most dangerous class: the accuracy panel is blind to it, and this was measured and not assumed.** In the published evidence of the audit of the execution boundaries (`experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/components/hnsw-run-04/results.json`, read from the published commit) the former loading **accepted both** corrupted copies, and on both of them all **12 of 12** checking requests returned the expected identifiers. The cause was measured: the zero level of this state is complete, every one of the eight nodes is linked with all the others, therefore the scan of the lower level finds the right answer regardless of the damage above. A refusal at loading proves neither the full integrity of the index nor that the consequence would be the same on a large sparse graph |

## 3. Algorithms without code in plain language

### Algorithm A: the contract `IVectorIndex`

- Where it is: `06.VectorSearch/IVectorIndex.cs:4`.
- Signatures: `int Count { get; }`, `void Add(float[] vector, string id, Dictionary<string,string>? metadata = null)`, `List<(string id, float score)> Search(float[] query, int topK)`.
- Input: a dense vector `float[]`, a string `id`, optional metadata, a query vector `float[]`, the limit `topK`.
- Output: the number of saved elements and a list of pairs `(id, score)`.
- Current behaviour: the interface sets the minimal contract for an index; it does not set training, deletion, updating, validation of the dimension or saving to disk.
- Clarification of 30.10.2026: the interface itself still does not require a dimension, but **both** its implementations now check it in the same way and both keep their own copies of the passed array and dictionary. Before, the promise depended on which implementation the calling side happened to have: `HnswIndex` received both protections on 29–30 October, and `BruteForceIndex` only on 30 October, by a kindred walk. Until then one contract had two different behaviours.
- Branches and limits: implementations can be exact or approximate; the calling code must itself understand the origin of the vectors and the meaning of score.

### Algorithm B: the record `IndexEntry`

- Where it is: `06.VectorSearch/IndexEntry.cs:3`.
- Signature: `record IndexEntry(string Id, float[] Vector, Dictionary<string,string> Metadata)`.
- Input: `Id`, an array of numbers and a metadata dictionary.
- Output: an immutable record with these three fields.
- Current behaviour: `BruteForceIndex` is used as a simple storage row. The metadata is saved in the record, but `Search` returns only `id` and `score`.
- Clarification of 30.10.2026: **copies** are put into the record: the index's own array and its own dictionary with the key comparer of the calling side preserved. The record itself stays changeable in content (a record does not make an array immutable), but no public member gives it out, therefore the stored data can no longer be changed from outside.
- What it does not do: it does not normalize the vector, does not check the schema of metadata, does not save data to disk.

### Algorithm C: `Distances.CosineSimilarity`, `EuclideanDistance`, `InnerProduct`

- Where it is: `06.VectorSearch/Distances.cs:3`.
- Signatures: `CosineSimilarity(float[] a, float[] b)`, `EuclideanDistance(float[] a, float[] b)`, `InnerProduct(float[] a, float[] b)`.
- Input: two arrays `float[]`; in fact the same length is expected, there is no separate check of the dimension.
- Output: one number `float`.
- Current behaviour: cosine goes over all coordinates, computes the dot product and the norms, returns `0f` if the denominator is less than `1e-9f`; euclidean returns the root of the sum of squared differences; inner product returns the dot product.
- Branches and limits: with a different length of the arrays an indexing error is possible; this is a math helper, not a quality metric of a retrieval system.
- Clarification of 30.10.2026: the helper itself still has no check, and this is deliberate: the callers put it. The asymmetry matters: the loop goes over the length of the **first** argument. Therefore a first argument shorter than the second gives a silent wrong answer by the beginning of the vectors without any error, while a longer first one gives a failure `IndexOutOfRangeException`. Both indexes now reject a request of another length before this helper is called, therefore both branches are unreachable through them.

### Algorithm D: `BruteForceIndex.Add` and `BruteForceIndex.Search`

- Where it is: `06.VectorSearch/BruteForceIndex.cs:9`.
- Signatures: `Add(float[] vector, string id, Dictionary<string,string>? metadata = null)` and `Search(float[] query, int topK)`.
- Input: a new vector with an id; a query vector and `topK`.
- Output: `Add` returns nothing; `Search` returns `List<(string id, float score)>`.
- Current behaviour (since 30.10.2026):
  1. `Add` first checks the shape of the vector: an absent array, an empty array and a length that does not match the already accepted dimension are rejected by a violation of the call contract (`VECTOR_REQUIRED`, `VECTOR_EMPTY`, `VECTOR_DIMENSION_MISMATCH`) **before the only changing line**, therefore the counter does not grow on a refusal and the rejected record does not get inside.
  2. The first accepted vector sets the accepted dimension of the index; the field is derived from the accepted vectors and is not stored anywhere.
  3. `Add` adds `IndexEntry(id, its own copy of the array, its own copy of the dictionary)` to the internal list.
  4. `Search` on an index that has not accepted anything yet returns an empty list to a request of any length.
  5. Otherwise `Search` rejects an absent request and a request of another length (`QUERY_REQUIRED`, `QUERY_DIMENSION_MISMATCH`) before the first comparison.
  6. Then as before: a pass over all `_entries`, `Distances.CosineSimilarity(query, e.Vector)` for every record, sorting by score downwards, the first `topK`.
- Branches and limits: an empty index gives an empty list; a `topK` larger than the size of the index returns the available records. `Save` and `Load` of `BruteForceIndex` exist in the class but throw `NotImplementedException`, therefore this index is only in-memory now, and exactly because of that the checks of the saved state that `HnswIndex.Load` has are absent here deliberately and not by oversight. Non-numbers, infinities, work from several threads and a rollback in the middle of an addition stay separate contracts and are not closed here.

### Algorithm E: `HnswIndex.Add`, `Search`, `Save`, `Load`

- Where it is: `06.VectorSearch/HnswIndex.cs:18`.
- Constructor: `HnswIndex(int m = 16, int efConstruction = 200, int efSearch = 50)`.
- Main signatures: `Add(float[] vector, string id, Dictionary<string,string>? metadata = null)`, `Search(float[] query, int topK)`, `Save(string path)`, `static Load(string path)`.
- Input: dense vectors and ids for building the graph, a query and `topK` for the search, a file path for persistence.
- Output: `Search` returns `List<(string id, float score)>`; `Save` writes a file; `Load` returns a restored `HnswIndex`.
- Current behaviour:
  1. `Add` first checks the shape of the vector (`VECTOR_REQUIRED`, `VECTOR_EMPTY`, `VECTOR_DIMENSION_MISMATCH`) before the three internal lists and before drawing from the level generator, and then saves **copies** of vector/metadata and the id in the internal lists; the placement of the node goes by its own copy and not by foreign memory.
  2. The new node is given a random level through `RandomLevel`.
  3. If this is the first node, it becomes `_entryPoint`.
  4. For the following nodes the index descends greedily from the top levels and at every needed level looks for candidates through `SearchLayer`.
  5. The chosen neighbours are linked bidirectionally; if a neighbour has too many edges, the list is cut through `SelectNeighbours`.
  6. If the new level is above the old `_maxLevel`, the new node becomes the entry point.
  7. `Search` on an empty index returns an empty list; otherwise it descends greedily to level 0, launches a beam search of the width `Math.Max(_efSearch, topK)` and returns the first `topK` candidates.
  8. `Save` writes JSON into the temporary file `path + ".tmp"` and moves it atomically to the target path; `Load` first checks the shape of the saved vectors, then the navigation (the entry point, the levels and the neighbours), then the parameter of continuation, the construction width, and only after that restores vectors/ids/meta/graph and the parameters.
- Branches and limits: this is an approximate search that depends on random levels and on the parameters `m`, `efConstruction`, `efSearch`; the metadata is stored but is not returned outside through `Search`. The line "there is no explicit check of the same dimension of vectors" became outdated on 29.10.2026 and is replaced: the check is in the acceptance, in the request and at loading a saved index (`INDEX_COLLECTION_MISSING`, `INDEX_COUNT_MISMATCH`, `INDEX_VECTOR_EMPTY`, `INDEX_VECTOR_DIMENSION_MISMATCH`). The schema of the file did not change at that: the accepted dimension is derived from the first saved vector, therefore old files are read as before. At loading the dictionaries are intentionally not copied: the parser has just created them, and there is nobody to hold them.
- Clarification of 01.11.2026, the ninth work of the repair: the separate phrase that the consistency of the entry point and the graph is not checked at loading became outdated and is replaced. The loading now rejects a damaged navigation before an instance is created by six named codes: `INDEX_EMPTY_STATE_INCONSISTENT` (there are no vectors, but the navigation names a node), `INDEX_ENTRY_POINT_OUT_OF_RANGE` (the entry point is not one of the saved nodes, including -1 with a non-empty set), `INDEX_GRAPH_NODE_MISSING` (a node has no list of levels), `INDEX_GRAPH_NODE_EMPTY` (a node has no zero level), `INDEX_GRAPH_LEVEL_MISSING` (a level has no list of neighbours) and `INDEX_NEIGHBOUR_OUT_OF_RANGE` (a neighbour is not one of the saved nodes). The top level is kept equal to the depth of the entry point (`INDEX_MAX_LEVEL_MISMATCH`): an addition maintains this equality exactly, because the entry point and the top level change only together (`06.VectorSearch/HnswIndex.cs:105`, `:140`). The schema of the file did not change again, the real saved states are read as before. The ground of the admission is the removal of a defect named by the audit (`docs/plans/replanning-possible-diffs/51-vector-index-admission-and-partial-state.md`, the paragraph about `Save`/`Load`); **there is no measured experiment on this edit**, the prediction of the refusal is taken from the source and not from a run. The paths of accepting a vector and answering a request are not touched: outside the loading method the file did not change by a single byte.
- Clarification of 01.11.2026, the second record: the ninth work of the repair was closed **partially**, and this is a correction of the former wording. It closed the STATE of the navigation and did not close its PARAMETERS, which the audit pointed out after experiment eighty-eight (plan 116 and the analysis RF02/RF09 of the same date, the gap RFD-01). Now the construction width is checked both at loading (`INDEX_CONSTRUCTION_BEAM_INVALID`, the last of the checks, after all the former ones and before an instance is created) and in the constructor (a violation of the call contract with the same code). Why this matters exactly silently: the field is stored as an ordinary integer, therefore **an absent field gives zero**; with zero the beam search over a layer in an addition returns an empty list of candidates, the selection of neighbours is empty too, and the loop of bidirectional links is not executed even once: the new node stays without neighbours at all its levels, while the old nodes receive no references to it, and at that the index is considered valid and answers. This was measured by a number on a verbatim transfer of the logic (`Tests/ExperimentFixes/oracle-hnsw-construction-beam.ps1`, panel 1): with a zero width the new node has **0** neighbours and **0** old nodes refer to it, with the widths 20 and 64 it is **3 and 3**, with the width 1 it is **1 and 1**. The SEARCH width gives no defect with zero and is deliberately not checked: the public search takes `Math.Max(_efSearch, topK)`, which was also measured in the same program. The number of neighbours `m` needs its own policy of permitted values, and it does not enter this repair.
- What is NOT checked at loading even after this work: a node deeper than the top level, a reference of a node to itself, repeated neighbours, the mutuality of edges, the reachability of all nodes by a walk, the positivity of `m` and `efSearch` (for `efConstruction` a check appeared on 01.11.2026, see the record above), non-numbers and infinities in the saved coordinates, repeated identifiers, the correspondence of metadata to the identifiers. This work must not be called a full check of the integrity of a saved index.
- Clarification of 01.11.2026, the third record: from the list in the line above **two points are closed**, the others stay as they were. Two cross-node checks were added: a neighbour must live up to the level of the reference (`INDEX_NEIGHBOUR_LEVEL_MISSING`) and the declared top must **equal** the depth of the deepest node and not only the depth of the entry point (`INDEX_MAX_LEVEL_NOT_GLOBAL`). Both stand after all the former checks of the state and before an instance is created; the order and the codes of the former refusals are not changed. The source of the requirement is the clarified contract of the repair `114-post88-addressed-repair-plan-2026-11-01` (the section on a consistent graph) and the published audit of the execution boundaries `116-post89-execution-boundary-audit-2026-11-01`; the versions of the **published tip** were read, because the copy of the contract on disk differs from it.
  - The third check of the contract, that the entry point belongs to the global top level, is **intentionally absent** as a separate line: from the former equality "the depth of the entry point = the declared top" and the new equality "the global maximum = the declared top" the third follows, and a separate refusal code would be unreachable.
  - Why both defects are silent: both branches of the navigation ask, before they walk the neighbours, whether the current node has the level (`06.VectorSearch/HnswIndex.cs`, the greedy descent and the beam search over a layer), therefore an edge to an absent level does not fail with an error but **shortens** the descent, while a node deeper than the declared top is not visited at all: the descent starts from the declared level.
  - Measured by a number on a verbatim transfer of the logic (`Tests/ExperimentFixes/oracle-hnsw-inter-node-levels.ps1`, **33 comparisons of 33, exit code zero**): the intact frozen state is accepted, the depths of the nodes are `0,0,0,0,0,1,0,0`, the global maximum 1 equals the declared top, there are **0** violating edges; both corrupted copies are rejected by their own codes; the **eleven** former distinct codes of refusal at loading fired exactly as before; the positive controls of an empty and a single-node index are accepted.
  - The boundary of distinguishability, named directly: in the check of the neighbour's level it is exactly the **non-strict** comparison that bears the load (a neighbour with exactly `l` levels does not have the level `l`, because levels are counted from zero): a shift of the threshold by one lets the whole defect through and at that does not give a single false refusal. In the global check exactly **one** half of the equality is reachable today, "no node is deeper than the declared top"; the second half, an overstated top, is intercepted by the **former** check of the match with the depth of the entry point and does not get to the new check. So the equality is written for resistance to a future weakening of the former check, while its load-bearing part today is only the half about a deep node.
  - The mutuality of directed edges is **not** required: the native cutting of neighbours does not promise it, and such a requirement would reject lawful graphs. A reference of a node to itself stays lawful and is fixed by a positive control.
  - There is no measured experiment on this edit: not a single training, not a single addition, not a single run of the platform. The native acceptance of the platform is marked `NOT_EXECUTED` and not `PASS`.

## 4. Short code quotes with an explanation

The contract of the index:

```csharp
public interface IVectorIndex
{
    int Count { get; }
    void Add(float[] vector, string id, Dictionary<string, string>? metadata = null);
    List<(string id, float score)> Search(float[] query, int topK);
}
```

Source: `06.VectorSearch/IVectorIndex.cs:4`. This matters because the whole project is reduced to two operations: add a vector and find the nearest ones. Inputs: `float[]`, `id`, metadata, `query`, `topK`. Output: the pairs `id/score`. This quote does not prove the presence of training or the quality of search.

The form of a record:

```csharp
public record IndexEntry(string Id, float[] Vector, Dictionary<string, string> Metadata);
```

Source: `06.VectorSearch/IndexEntry.cs:3`. This shows that a record stores the id, the numeric vector and the metadata. Important: `BruteForceIndex.Search` returns not the whole `IndexEntry` but only `id` and `score`.

Cosine with protection against a zero norm:

```csharp
float denom = MathF.Sqrt(na) * MathF.Sqrt(nb);
return denom < 1e-9f ? 0f : dot / denom;
```

Source: `06.VectorSearch/Distances.cs:14`. This explains the branch where an almost zero denominator does not lead to a division by zero but gives `0f`. This does not check that the arrays have the same length.

The exact scan in `BruteForceIndex`:

```csharp
return _entries
    .Select(e => (e.Id, Distances.CosineSimilarity(query, e.Vector)))
    .OrderByDescending(t => t.Item2)
    .Take(topK)
    .ToList();
```

Source: `06.VectorSearch/BruteForceIndex.cs:20`. This proves that `BruteForceIndex` does a full scan and sorts by the cosine score. Such a search is exact relative to its metric, but it is slow on large collections and is not trainable.

The protections of the simple index added on 30.10.2026 (line numbers are by the current file):

```csharp
if (_dimensions >= 0 && vector.Length != _dimensions)
    throw new ArgumentException(
        $"VECTOR_DIMENSION_MISMATCH: expected {_dimensions}, actual {vector.Length}", nameof(vector));
```

Source: `06.VectorSearch/BruteForceIndex.cs:45`. Why this matters: the block stands **above** the only line that changes the state, therefore on a refusal the counter does not grow and the rejected record does not get into memory.

```csharp
_entries.Add(new IndexEntry(
    id,
    [.. vector],
    metadata is null ? [] : new Dictionary<string, string>(metadata, metadata.Comparer)));
```

Source: `06.VectorSearch/BruteForceIndex.cs:62`. Why this matters: the index's own array and its own dictionary go into the record. Before, there were a foreign array and a foreign dictionary here, and the calling side could change its cells after the acceptance: the answer to the former request changed without an addition and without a reload. `metadata.Comparer` carries over the key comparer chosen by the calling side, so that the meaning of a search by key does not change together with the copy.

An empty HNSW and the top-level search:

```csharp
if (_entryPoint == -1) return [];

int currEntry = _entryPoint;
for (int l = _maxLevel; l > 0; l--)
    currEntry = GreedySearch(query, currEntry, l);
```

Source: `06.VectorSearch/HnswIndex.cs:94`. This proves the branch of an empty index and the beginning of the greedy descent. This does not prove exact KNN: an approximate search layer is used below.

HNSW persistence through a temporary file:

```csharp
var tmp = path + ".tmp";
File.WriteAllText(tmp, JsonSerializer.Serialize(data));
File.Move(tmp, path, overwrite: true);
```

Source: `06.VectorSearch/HnswIndex.cs:124`. This matters for saving the graph. But the presence of a JSON file of the index is not a proof of the quality of retrieval on real data.

## 5. The link with the neighbouring projects

- `05.Embeddings` can produce `float[]`, which are then put into `BruteForceIndex` or `HnswIndex`. The check `Tests/IntegrationTests2.cs:91` shows the chain `EmbeddingModel` -> `BruteForceIndex` -> nearest neighbour.
- `07.GraphEngine` and `08.GraphRag` can use ids and scores as retrieval candidates but must separately decide what a found id means in the graph or in the RAG context.
- Future trainable units can rest on retrieval as infrastructure, but `06.VectorSearch` itself does not implement `ILearningMachine` and must not be disguised as a trainable unit.

## 6. QA, tests and honest gaps

| Check | Source | What it confirms | Limit |
|---|---|---|---|
| `BruteForce_ReturnsExactNearestNeighbour` | `Tests/VectorSearchTests.cs:10` | top-1 for a simple set returns the expected id | a small synthetic case, not a real collection |
| `Hnsw_ReturnsReasonableNearestNeighbour` | `Tests/VectorSearchTests.cs:36` | HNSW on a simple set finds the expected top-1 | does not prove recall on large data |
| `Hnsw_SaveLoad_PreservesResults` | `Tests/VectorSearchTests.cs:50` | saving/loading keep the result of the search | does not check damaged files or backward compatibility |
| Edge cases: empty/count/topK/order/metadata | `Tests/VectorSearchEdgeCaseTests.cs:15` | empty indexes, counters, topK, sorting and metadata have concrete assertions | metadata is not returned from `Search`, it only affects the stored entry |
| `CosineSimilarity` boundary values | `Tests/VectorSearchEdgeCaseTests.cs:128` | opposite and scaled vectors give the expected cosine values | there is no test for different lengths of arrays |
| BruteForce/HNSW integration agreement | `Tests/IntegrationTests.cs:121` | for one synthetic set HNSW and brute force agree on top-1 | is not a statistical recall benchmark |
| Embedding -> store -> search | `Tests/IntegrationTests2.cs:91` | an embedding vector can be saved and found through `BruteForceIndex` | does not prove the quality of embeddings or semantic understanding |
| The shape of the vector and the ownership of memory in `HnswIndex` | `Tests/ExperimentFixes/NativeHnswShapePreflightTests.cs`, `Tests/ExperimentFixes/NativeHnswStoredMemoryOwnershipTests.cs` | 16 + 3 checks: a vector and a request of a foreign length are rejected, a saved index with different lengths is not given out, a change of the array and the dictionary from outside does not change the answer, and since 01.11.2026 eight more cases of refusing a damaged navigation at loading plus the acceptance of a real saved state with two levels | does not cover non-numbers, infinities, multithreading and a rollback in the middle of an addition; the xUnit run in the session of the transfer was closed by the settings, therefore the algorithm is proven by the executable oracle `Tests/ExperimentFixes/oracle-hnsw-load-integrity-51-r9.py`, and the words "the checks passed" were not said |
| The parameter of continuation and the preservation of the frozen navigation in `HnswIndex` (since 01.11.2026, the second record) | the same `Tests/ExperimentFixes/NativeHnswShapePreflightTests.cs` plus the oracle `Tests/ExperimentFixes/oracle-hnsw-construction-beam.ps1` and its readings `-output.txt` | three new checks: `LoadRejectsMissingOrNonPositiveConstructionBeam` (three copies of the verified initial state, with the field removed, zero and minus one; each is rejected before an instance is given out, plus the refusal of a direct creation of an instance and a control of a false refusal on an explicit width of 64); `LoadPreservesFrozenNavigationAndAnswers` (the verified bytes are loaded directly, **without a rebuild**, the entry point 5, the top level 1, the settings 8/64/32, the identifiers, the coordinates and the whole graph are compared structurally, then the twelve own nearest answers of the second frozen set); `SaveLoadPreservesFurtherNativeAdd` (empty answers, two additions, saving, loading, a continued addition and three self-hits) | the native acceptance quota of the plan, three additions, three savings, six loadings, twenty-two searches and a reading **by a fresh process** with a receipt, was **NOT met**: building and running the platform are closed by the rights of the session, therefore this part is marked as not done and not as passed; a reading by a fresh process is not done in the permanent check at all. The former case of acceptance is left as it was: it rebuilds the sample by eight random additions and therefore does not check the preservation of the original topology, and this was the found gap of its oracle |
| Cross-node agreements of the levels in `HnswIndex.Load` (since 01.11.2026, the third record) | the same `Tests/ExperimentFixes/NativeHnswShapePreflightTests.cs` plus the checkable program `Tests/ExperimentFixes/oracle-hnsw-inter-node-levels.ps1` and its readings `-output.txt` | three new checks: `LoadRejectsUpperEdgeToNodeWithoutThatLevel` (the top level of the entry point starts to refer to a node without this level: the refusal `INDEX_NEIGHBOUR_LEVEL_MISSING` before an instance is given out, plus a control of a false refusal on an unchanged state); `LoadRejectsNodeDeeperThanTheDeclaredTopLevel` (a node that is not the entry point receives two empty levels: the refusal `INDEX_MAX_LEVEL_NOT_GLOBAL`, the former check did not see this, because it compares the top only with the depth of the entry point); `LoadAcceptsEmptyAndSingleNodeIndexes` (the positive controls of the contract: an empty index with the policy "minus one / minus one", a single-node one with one and with two levels, a lawful reference of a node to itself at the top) | **an xUnit run was NOT performed**: the lane of building and testing is closed by the rights of the session, therefore this part is marked `NOT_EXECUTED` and not as passed. It was proven by a verbatim transfer of the chain of checks: **33 comparisons of 33**, exit code zero, including the preservation of the **eleven** former distinct refusal codes and the named boundary of distinguishability for each new check. The syntax of both changed files was checked by Roslyn parsing (zero errors); this is a parse of the syntax and **not** a build and not a type check. The blindness of the accuracy panel was compared with the published evidence of the audit and not measured anew: the navigation and the search did not enter the transfer |
| The shape of the vector and the ownership of memory in `BruteForceIndex` | `Tests/ExperimentFixes/NativeBruteForceShapeAndOwnershipTests.cs` | 7 checks: a refusal by dimension before the counter grows, a refusal to an empty and an absent vector, a refusal to a request of another length, attacks on the array and on the dictionary do not change the answer, the list of public members is fixed, `Save`/`Load` refuse by design | the metadata marks are read through reflection, because this class has no product door to them; does not cover non-numbers, infinities, multithreading and a rollback in the middle of an addition |

An honest gap: within the original work order no tests were launched because of a direct prohibition. The lines about `BruteForceIndex` and `HnswIndex` clarified on 29–30.10.2026 rest on the runs saved in `experiments-v2/_runners/R29-AUDIT-R11-attempt-0001/`, `experiments-v2/_runners/R29-FOLLOWUP-HNSW-OWNERSHIP-attempt-0001/` and `experiments-v2/_runners/R29-FOLLOWUP-BRUTEFORCE-PARITY-attempt-0001/`. The other lines of the table are still a reading of the sources and not a fresh runtime report.

## 7. Checks against false readiness

- The JSON file `HnswIndex.Save` must not be accepted as a proof of the quality of retrieval: it proves only the serialization of the current graph.
- A smoke/report/static grep must not be accepted as a replacement of a real search on a representative set if product-quality retrieval is claimed.
- `06.VectorSearch` is not `ILearningMachine`; `BruteForceIndex` and `HnswIndex` are deterministic/approximate search helpers on top of ready vectors.
- A match of an id in synthetic tests does not prove trained semantics. Such a claim needs data, metrics, runtime runs and quality boundaries.
- A deterministic KNN/HNSW path must not be hidden as a trainable unit: training must live in the projects that really change the parameters of a model or a trainable state.

## 8. The table of the implementation status

| Component | Status | Ground | Honest limit |
|---|---|---|---|
| `IVectorIndex` | implemented contract | `06.VectorSearch/IVectorIndex.cs:4` | the contract is minimal, without persistence/update/delete |
| `IndexEntry` | implemented data shape | `06.VectorSearch/IndexEntry.cs:3` | metadata is stored but not returned in `Search` |
| `Distances` | implemented math helpers | `06.VectorSearch/Distances.cs:3` | there is no check of the dimension of the arrays; the calling indexes put it and not the helper |
| `BruteForceIndex` | implemented in-memory exact scan with a check of the shape and its own memory (30.10.2026) | `06.VectorSearch/BruteForceIndex.cs:9` | `Save`/`Load` throw `NotImplementedException`, therefore the checks of the saved state are absent deliberately; non-numbers, infinities, multithreading and a rollback in the middle of an addition are not closed |
| `HnswIndex` | implemented approximate index with save/load, a check of the shape, a check of the navigation, of its parameter of continuation and of the cross-node agreements of the levels at loading, and its own memory (29–30.10.2026, the navigation 01.11.2026, the construction width 01.11.2026 by the second record, the cross-node levels 01.11.2026 by the third record) | `06.VectorSearch/HnswIndex.cs:18` | approximate, randomized levels, without a proven benchmark recall; non-numbers, infinities, multithreading and a rollback in the middle of an addition are not closed; in the navigation **the third record closed** a node deeper than the top level (`INDEX_MAX_LEVEL_NOT_GLOBAL`) and the level of a neighbour (`INDEX_NEIGHBOUR_LEVEL_MISSING`); still **not** closed are repeated neighbours, the mutuality of edges (intentionally: the native cutting does not promise it), the reachability by a walk and the positivity of `m`/`efSearch` (`efConstruction` is closed). A reference of a node to itself is recognized as lawful and fixed by a positive control and not left as a gap. The native acceptance of the platform for the third record is `NOT_EXECUTED` |
| Product reasoning | absent in this project | there are no `ILearningMachine` and no training API | retrieval can support the product but does not replace a trainable model |
