# Project 12 — SearchEngine (a search engine based on the Lucene algorithms)

## Place in the Solution

```
LlmFromScratch.sln
├── ...
└── 12.SearchEngine/     — inverted index, BM25, HNSW, analyzers
```

This project extends Graph RAG (project 08) with a full search engine.
It uses projects 06 (VectorSearch) and 07 (GraphEngine).

---

## What it is and why

OpenSearch and Elasticsearch are distributed servers on top of one core: Apache Lucene. Lucene is a Java library, all its code is open under Apache 2.0. All the algorithms live exactly there: the inverted index, BM25, text analyzers, HNSW for vector search.

This project implements the same in C# without Java, without the JVM, without external servers. The result is an embeddable search engine that works right inside the .NET process.

It is useful for:
- Searching a code base in a VS Code plugin (without an external OpenSearch server)
- Searching documentation in Graph RAG
- Full-text search over any documents

---

## Sources to study

```
Algorithms:
https://github.com/apache/lucene                    Apache 2.0 · Java

Concrete files:
lucene/core/src/java/org/apache/lucene/search/similarities/BM25Similarity.java
lucene/core/src/java/org/apache/lucene/index/IndexWriter.java
lucene/core/src/java/org/apache/lucene/util/hnsw/HnswGraphBuilder.java
lucene/core/src/java/org/apache/lucene/analysis/standard/StandardTokenizer.java

The original BM25 paper:
"Okapi at TREC-3" Robertson et al. 1994
```

---

## Structure of the subproject

```
12.SearchEngine/
├── Analysis/
│   ├── IAnalyzer.cs         — the analyzer interface
│   ├── StandardAnalyzer.cs  — splitting text into tokens
│   ├── LowercaseFilter.cs   — converting to lower case
│   ├── StopWordFilter.cs    — removing stop words (и, в, на... in Russian)
│   └── StemFilter.cs        — stemming (playing → play)
├── Index/
│   ├── InvertedIndex.cs     — the main data structure
│   ├── IndexWriter.cs       — writing documents
│   ├── IndexReader.cs       — reading and searching
│   ├── Segment.cs           — an index segment
│   └── TermDictionary.cs    — the dictionary of terms
├── Search/
│   ├── BM25Scorer.cs        — the relevance algorithm
│   ├── QueryParser.cs       — parsing a text query
│   ├── BooleanQuery.cs      — AND/OR/NOT queries
│   └── SearchResult.cs      — a search result
├── Storage/
│   ├── IndexStorage.cs      — storage on disk
│   └── SegmentMerger.cs     — merging segments
└── Tests/
    └── SearchEngineTests.cs
```

---

## Phase 1 — Analyzers (2–3 days)

An analyzer is a pipeline of text transformations before indexing. The same pipeline is applied to the search query. This is exactly why "Running" and "run" find one document: both turn into the token "run".

```csharp
// Analysis/IAnalyzer.cs
public interface IAnalyzer
{
    // Text → a list of tokens
    // "Hello World!" → ["hello", "world"]
    IEnumerable<AnalyzedToken> Analyze(string text);
}

public record AnalyzedToken
{
    public string Term     { get; init; } = ""; // the normalized token
    public int    Position { get; init; }       // the position in the text
    public int    Start    { get; init; }       // the byte offset of the beginning
    public int    End      { get; init; }       // the byte offset of the end
}

// Analysis/StandardAnalyzer.cs
// The standard analyzer: splitting → lower case → stop words
// Read: lucene/analysis/common/.../StandardAnalyzer.java
public class StandardAnalyzer : IAnalyzer
{
    private readonly HashSet<string> stopWords;

    public StandardAnalyzer(IEnumerable<string>? customStopWords = null)
    {
        // The standard stop words of English
        stopWords = new HashSet<string>(
            new[] { "a", "an", "the", "is", "are", "was", "were",
                    "in", "on", "at", "to", "for", "of", "and", "or" }
            .Concat(customStopWords ?? [])
        );
    }

    public IEnumerable<AnalyzedToken> Analyze(string text)
    {
        int position = 0;

        // Step 1: we split into tokens by spaces and punctuation marks
        foreach (var (token, start, end) in Tokenize(text))
        {
            // Step 2: lower case
            var lower = token.ToLowerInvariant();

            // Step 3: we remove punctuation marks at the edges
            var clean = lower.Trim('.', ',', '!', '?', ';', ':', '"', '\'');

            // Step 4: we skip stop words and empty strings
            if (string.IsNullOrEmpty(clean) || stopWords.Contains(clean))
                continue;

            // Step 5: stemming, reducing to the root form
            var stem = Porter.Stem(clean);

            yield return new AnalyzedToken
            {
                Term     = stem,
                Position = position++,
                Start    = start,
                End      = end
            };
        }
    }

    // Splitting into tokens: we find the word boundaries
    private IEnumerable<(string token, int start, int end)> Tokenize(string text)
    {
        int start = -1;
        for (int i = 0; i <= text.Length; i++)
        {
            bool isLetter = i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_');

            if (isLetter && start < 0)
                start = i;
            else if (!isLetter && start >= 0)
            {
                yield return (text[start..i], start, i);
                start = -1;
            }
        }
    }
}

// Analysis/PorterStemmer.cs
// The Porter stemming algorithm of 1980
// Read: https://tartarus.org/martin/PorterStemmer/
// The suffix rules for English
// "running" → "run", "happiness" → "happi", "studies" → "studi"
public static class Porter
{
    public static string Stem(string word)
    {
        if (word.Length <= 2) return word;

        word = Step1a(word); // plural: caresses → caress, flies → fli
        word = Step1b(word); // -ing, -ed: walking → walk, hoped → hope
        word = Step1c(word); // -y → -i: happy → happi
        word = Step2(word);  // suffixes: ational → ate, izer → ize
        word = Step3(word);  // suffixes: icate → ic, ful → empty
        word = Step4(word);  // suffixes: -ance, -ence, -er, -ic...
        word = Step5(word);  // the final trimming

        return word;
    }

    private static string Step1a(string w)
    {
        if (w.EndsWith("sses")) return w[..^2];
        if (w.EndsWith("ies"))  return w[..^2];
        if (w.EndsWith("ss"))   return w;
        if (w.EndsWith("s"))    return w[..^1];
        return w;
    }

    // ... the remaining steps by the same scheme
    // the full implementation: ~150 lines of suffix rules
}
```

---

## Phase 2 — The inverted index (3–4 days)

An inverted index is a dictionary where the key is a token and the value is the list of documents that contain this token. It is called inverted because an ordinary index goes from a document to its words, while this one goes the other way round.

```
Ordinary:   document_1 → [word_A, word_B, word_C]
Inverted:   word_A → [document_1, document_3, document_7]
                  word_B → [document_1, document_2]
```

```csharp
// Index/PostingsList.cs
// The list of occurrences of a token in documents
// Read: lucene/core/src/java/org/apache/lucene/index/PostingsEnum.java
public class PostingsList
{
    // The sorted list of the documents that contain this term
    // Every record: (docId, frequency, positions in the document)
    private readonly SortedList<int, Posting> postings = new();

    public void Add(int docId, int position)
    {
        if (!postings.TryGetValue(docId, out var posting))
        {
            posting = new Posting { DocId = docId };
            postings[docId] = posting;
        }
        posting.Frequency++;
        posting.Positions.Add(position);
    }

    // Document Frequency: in how many documents the term occurs
    // It is used in BM25 to compute IDF
    public int DocumentFrequency => postings.Count;

    public IEnumerable<Posting> GetAll() => postings.Values;
}

public class Posting
{
    public int DocId     { get; init; }
    public int Frequency { get; set; }      // TF, the frequency in the document
    public List<int> Positions { get; } = new(); // for phrase queries
}

// Index/InvertedIndex.cs
// The main data structure
public class InvertedIndex
{
    // Term → the list of documents
    private readonly Dictionary<string, PostingsList> terms = new();

    // The metadata of documents: id → (length, path to the file)
    private readonly Dictionary<int, DocumentInfo> documents = new();

    // The average number of tokens in a document (needed for BM25)
    private double averageDocLength;
    private int nextDocId = 0;

    // Add a document to the index
    public int AddDocument(string text, string path, IAnalyzer analyzer)
    {
        int docId = nextDocId++;
        var tokens = analyzer.Analyze(text).ToList();

        documents[docId] = new DocumentInfo
        {
            Path      = path,
            Length    = tokens.Count, // the length in tokens
            RawText   = text
        };

        // We add every token to the inverted list
        foreach (var token in tokens)
        {
            if (!terms.TryGetValue(token.Term, out var postings))
            {
                postings = new PostingsList();
                terms[token.Term] = postings;
            }
            postings.Add(docId, token.Position);
        }

        // We recompute the average document length
        averageDocLength = documents.Values.Average(d => d.Length);

        return docId;
    }

    // Searching for the documents that contain a term
    public PostingsList? GetPostings(string term) =>
        terms.TryGetValue(term, out var p) ? p : null;

    public int TotalDocuments      => documents.Count;
    public double AvgDocLength     => averageDocLength;
    public DocumentInfo? GetDoc(int id) => documents.GetValueOrDefault(id);
}

// Index/SegmentMerger.cs
// Segments are sub-indexes. Every time documents are added,
// a new segment is created. Periodically segments are merged into one.
// This is the key to performance: the search goes in parallel
// over all segments, then the results are joined.
// Read: lucene/core/src/java/org/apache/lucene/index/SegmentMerger.java
public class SegmentMerger
{
    // Merge several indexes into one
    // The algorithm: sorting the dictionaries + merging the posting lists
    public InvertedIndex Merge(IEnumerable<InvertedIndex> segments) { ... }
}
```

---

## Phase 3 — BM25 (2 days)

BM25 (Best Match 25) is an algorithm for ranking documents by relevance to a query. It replaced TF-IDF and became the standard. It is used in Lucene, OpenSearch, Elasticsearch, Whoosh.

The formula:
```
Score(D, Q) = Σ IDF(qi) * (tf * (k1+1)) / (tf + k1 * (1 - b + b * dl/avgdl))

Where:
  qi   — a token of the query
  IDF  — Inverse Document Frequency: log((N - df + 0.5) / (df + 0.5) + 1)
         rare words are more important than frequent ones
  tf   — the frequency of the token in the document
  k1   — the saturation of TF (usually 1.2): it lowers the influence of very frequent words
  b    — the length normalization (usually 0.75): a penalty for long documents
  dl   — the length of the document in tokens
  avgdl — the average document length in the collection
```

```csharp
// Search/BM25Scorer.cs
// Read: lucene/.../BM25Similarity.java, the main class for understanding
public class BM25Scorer
{
    private readonly float k1 = 1.2f; // the saturation of TF
    private readonly float b  = 0.75f; // the length normalization

    // Compute the IDF of a term
    // N: the total number of documents, df: in how many of them the term occurs
    // The formula from Lucene: log(1 + (N - df + 0.5) / (df + 0.5))
    private float ComputeIdf(int totalDocs, int docFrequency)
    {
        return MathF.Log(1 + (totalDocs - docFrequency + 0.5f) / (docFrequency + 0.5f));
    }

    // Compute the contribution of one term to the score of a document
    // tf: the frequency in the document, dl: the length of the document, avgdl: the average one
    private float ComputeTermScore(float idf, int tf, int docLength, double avgDocLength)
    {
        float norm = 1 - b + b * (docLength / (float)avgDocLength);
        float tfNorm = (tf * (k1 + 1)) / (tf + k1 * norm);
        return idf * tfNorm;
    }

    // Estimate the relevance of a document to a query
    // queryTerms: the tokens of the query after the analyzer
    public Dictionary<int, float> Score(
        InvertedIndex index,
        IEnumerable<string> queryTerms)
    {
        var scores = new Dictionary<int, float>();

        foreach (var term in queryTerms)
        {
            var postings = index.GetPostings(term);
            if (postings is null) continue;

            float idf = ComputeIdf(index.TotalDocuments, postings.DocumentFrequency);

            foreach (var posting in postings.GetAll())
            {
                var docInfo = index.GetDoc(posting.DocId)!;
                float termScore = ComputeTermScore(
                    idf, posting.Frequency,
                    docInfo.Length, index.AvgDocLength
                );

                scores[posting.DocId] = scores.GetValueOrDefault(posting.DocId) + termScore;
            }
        }

        return scores;
    }
}

// Search/SearchEngine.cs
// Joins the analyzer, the index and BM25 into a single search interface
public class SearchEngine
{
    private readonly InvertedIndex index;
    private readonly IAnalyzer     analyzer;
    private readonly BM25Scorer    scorer;

    public SearchEngine(IAnalyzer? analyzer = null)
    {
        this.index    = new InvertedIndex();
        this.analyzer = analyzer ?? new StandardAnalyzer();
        this.scorer   = new BM25Scorer();
    }

    // Add a document to the index
    public int Index(string text, string path) =>
        index.AddDocument(text, path, analyzer);

    // Find the top-K documents for a query
    public List<SearchResult> Search(string query, int topK = 10)
    {
        // 1. We analyze the query with the same analyzer as the documents
        var queryTerms = analyzer.Analyze(query).Select(t => t.Term);

        // 2. BM25 computes a score for every document
        var scores = scorer.Score(index, queryTerms);

        // 3. We sort by descending score
        return scores
            .OrderByDescending(kv => kv.Value)
            .Take(topK)
            .Select(kv => new SearchResult
            {
                DocId    = kv.Key,
                Score    = kv.Value,
                Path     = index.GetDoc(kv.Key)!.Path,
                Snippet  = GenerateSnippet(index.GetDoc(kv.Key)!.RawText, query)
            })
            .ToList();
    }

    // Generate a fragment of text around the words found
    // Read: lucene/highlighter/, the highlighting algorithm
    private string GenerateSnippet(string text, string query, int snippetLen = 200)
    {
        var queryWords = query.ToLower().Split(' ');
        var lower      = text.ToLower();

        int bestPos = 0;
        foreach (var word in queryWords)
        {
            int pos = lower.IndexOf(word);
            if (pos >= 0) { bestPos = pos; break; }
        }

        int start = Math.Max(0, bestPos - snippetLen / 2);
        int end   = Math.Min(text.Length, start + snippetLen);
        return (start > 0 ? "..." : "") + text[start..end] + (end < text.Length ? "..." : "");
    }
}
```

---

## Phase 4 — Hybrid search BM25 + vector (2 days)

It joins keyword search (BM25) and semantic search (HNSW from project 06) by the Reciprocal Rank Fusion scheme, the standard method of joining rankings from different systems.

```csharp
// Search/HybridSearch.cs
// Read: OpenSearch hybrid search documentation + the RRF paper of 2009
public class HybridSearch
{
    private readonly SearchEngine  keywordSearch;
    private readonly HnswIndex     vectorIndex;
    private readonly EmbeddingModel embedder;

    // RRF — Reciprocal Rank Fusion
    // Joins two rankings without normalizing the scores
    // rrf_score = Σ 1 / (k + rank_i)  where k = 60 (the smoothing constant)
    // A document in top-1 of keyword and top-1 of vector → the highest total score
    private const float RrfK = 60f;

    public async Task<List<SearchResult>> SearchAsync(string query, int topK = 10)
    {
        // 1. Keyword search through BM25
        var keywordResults = keywordSearch.Search(query, topK * 2);

        // 2. Vector search through HNSW
        var queryEmbedding  = await embedder.EmbedAsync(query);
        var vectorResults   = vectorIndex.Search(queryEmbedding, topK * 2);

        // 3. RRF: we join the rankings
        var rrf = new Dictionary<string, float>();

        for (int rank = 0; rank < keywordResults.Count; rank++)
        {
            var id = keywordResults[rank].Path;
            rrf[id] = rrf.GetValueOrDefault(id) + 1f / (RrfK + rank + 1);
        }

        for (int rank = 0; rank < vectorResults.Count; rank++)
        {
            var id = vectorResults[rank].id;
            rrf[id] = rrf.GetValueOrDefault(id) + 1f / (RrfK + rank + 1);
        }

        // 4. We sort by the RRF score
        return rrf
            .OrderByDescending(kv => kv.Value)
            .Take(topK)
            .Select(kv => new SearchResult { Path = kv.Key, Score = kv.Value })
            .ToList();
    }
}
```

---

## Phase 5 — Persistence (1–2 days)

```csharp
// Storage/IndexStorage.cs
// We save the index to disk and load it back
// Lucene uses a complex binary format with the files .tim, .doc, .pos
// We use simple JSON + a binary file for the posting lists
public class IndexStorage
{
    // Save the index
    // Files: terms.json (the dictionary), postings.bin (binary data), docs.json
    public void Save(InvertedIndex index, string directory)
    {
        Directory.CreateDirectory(directory);

        // The dictionary of terms → offsets in the binary file
        var termOffsets = new Dictionary<string, long>();
        using var postingsFile = File.Create(Path.Combine(directory, "postings.bin"));

        // For every term we write its posting list
        // Format: [docId: int32][frequency: int32][positionsCount: int32][positions: int32[]]
        foreach (var (term, postings) in index.GetAllTerms())
        {
            termOffsets[term] = postingsFile.Position;
            foreach (var posting in postings.GetAll())
            {
                Write(postingsFile, posting.DocId);
                Write(postingsFile, posting.Frequency);
                Write(postingsFile, posting.Positions.Count);
                foreach (var pos in posting.Positions) Write(postingsFile, pos);
            }
        }

        // We save the dictionary of offsets
        File.WriteAllText(
            Path.Combine(directory, "terms.json"),
            JsonSerializer.Serialize(termOffsets)
        );

        // We save the metadata of the documents
        File.WriteAllText(
            Path.Combine(directory, "docs.json"),
            JsonSerializer.Serialize(index.GetAllDocs())
        );
    }

    private static void Write(Stream s, int value)
    {
        var bytes = BitConverter.GetBytes(value);
        s.Write(bytes);
    }

    // Load the index
    public InvertedIndex Load(string directory) { ... }
}
```

---

## Connection with the other projects of the Solution

```
12.SearchEngine
  ↑ uses
05.Embeddings    — for the vector part of HybridSearch
06.VectorSearch  — the HNSW index for vector search
01.Tokenizer     — BPE tokens as input data (optional)

  ↓ is used in
08.GraphRag      — replaces or complements LocalSearch
                   HybridSearch → a more accurate search over a code base
```

---

## Total time

| Phase | Content | Days |
|---|---|---|
| 1 | Analyzers, stemming | 2–3 |
| 2 | The inverted index | 3–4 |
| 3 | BM25 and search | 2 |
| 4 | Hybrid search BM25 + HNSW | 2 |
| 5 | Persistence | 1–2 |
| **Total** | | **10–13 days** |

The full Solution after project 12 is added: **47–63 days**.
