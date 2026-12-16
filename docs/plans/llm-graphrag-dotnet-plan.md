# LLM and Graph RAG — the plan for porting to .NET
## Solution: LlmFromScratch.sln — 11 subprojects

Every subproject is a separate class library or a console application.
Dependencies exist only between our own projects: no external NuGet packages except TorchSharp for matrix operations.

The order of implementation follows the dependencies: every next project uses the previous one.

---

## Structure of the Solution

```
LlmFromScratch.sln
├── 01.Tokenizer/              — BPE tokenizer
├── 02.DatasetPipeline/        — preparation of the data set
├── 03.TransformerModel/       — the architecture of the model
├── 04.TrainingLoop/           — the training loop
├── 05.Embeddings/             — vector representations of text
├── 06.VectorSearch/           — search over vectors
├── 07.GraphEngine/            — the knowledge graph and PageRank
├── 08.GraphRag/               — the Graph RAG system
├── 09.Inference/              — token generation
├── 10.LoRA/                   — further training without retraining the whole model
├── 11.DPO/                    — training on human preferences
└── Tests/                     — the tests of every project
```

---

## Project 01 — Tokenizer (BPE tokenizer)

### What it is and why

BPE stands for Byte Pair Encoding. It is an algorithm that turns text into numbers (tokens) so that frequent words and their parts are short numbers while rare ones are long sequences. Without a tokenizer the model cannot work with text at all: it accepts only numbers.

Example: the word "playing" can be split as ["play", "##ing"] → [4821, 2480]. This lets the model understand that "playing", "played", "player" are related words, because they begin with the same token "play".

### Source to study

```
https://github.com/karpathy/minbpe
MIT · Python

minbpe/basic.py      — read it completely, 150 lines
```

### What to implement

```csharp
// Tokenizer/BpeTokenizer.cs

public class BpeTokenizer
{
    // The vocabulary: index → a string of bytes
    // For example: 4821 → "play", 2480 → "ing"
    private Dictionary<int, byte[]> vocab;

    // The merge table: a pair of tokens → a new token
    // For example: (4821, 2480) → 7301 means "play"+"ing" = "playing"
    private Dictionary<(int, int), int> merges;

    // TRAINING: we read text, count which pairs of bytes occur
    // together most often, merge the most frequent pair into a new token,
    // and repeat until we reach the needed vocabulary size
    public void Train(string text, int vocabSize)
    {
        // Step 1: split the text into bytes (every byte = a token 0..255)
        // Step 2: find the most frequent pair of neighbouring tokens
        // Step 3: replace all occurrences of this pair by a new token
        // Step 4: write the merge into merges
        // Step 5: repeat from step 2 while vocab.Count < vocabSize
    }

    // ENCODING: text → a list of numeric tokens
    // We apply the learned merges in the same order as in training
    public List<int> Encode(string text) { ... }

    // DECODING: a list of numeric tokens → text
    // The reverse vocabulary: number → bytes → string
    public string Decode(List<int> tokens) { ... }

    // Save the vocabulary to disk / load it from disk
    public void Save(string path) { ... }
    public static BpeTokenizer Load(string path) { ... }
}
```

### How it works inside

```
Input text:     "hello world hello"
Bytes:          [104,101,108,108,111, 32,119,111,114,108,100, 32,104,101,108,108,111]

Iteration 1: the most frequent pair (108,108) occurs 2 times
            → we merge it into the new token 256
            [104,101,256,111, 32,119,111,114,256,100, 32,104,101,256,111]

Iteration 2: the most frequent pair (104,101) occurs 2 times
            → we merge it into the new token 257
            [257,256,111, 32,119,111,114,256,100, 32,257,256,111]

...and so on up to the needed vocabulary size
```

### Files of the project

```
01.Tokenizer/
├── BpeTokenizer.cs     — the main class
├── VocabEntry.cs       — a vocabulary entry
├── RegexSplitter.cs    — the preliminary splitting of text into words
└── Tests/
    └── BpeTokenizerTests.cs
```

---

## Project 02 — DatasetPipeline (preparation of the data set)

### What it is and why

The model does not read code files directly. It needs a continuous stream of numeric tokens cut into pieces of equal length. This project reads all source files, tokenizes them, glues them into one long stream, cuts it into pieces of 2048 tokens and saves them to disk as uint16 arrays.

uint16 means that every token takes 2 bytes (numbers from 0 to 65535). This is a compromise between precision (most vocabularies have fewer than 65535 tokens) and the file size (instead of 4 bytes of float32 we use 2 bytes).

### Source to study

```
https://github.com/karpathy/nanoGPT
MIT · Python

data/shakespeare_char/prepare.py   — read it completely, ~50 lines
```

### What to implement

```csharp
// DatasetPipeline/DatasetBuilder.cs

public class DatasetBuilder
{
    private readonly BpeTokenizer tokenizer;
    private readonly int seqLen;       // the length of one piece (usually 2048)
    private readonly int shardSize;    // tokens per file (10 million)

    // The main method: a folder with code files → a folder with .npy files
    // 1. We walk over all .ts, .cs, .py files recursively
    // 2. We tokenize every file
    // 3. We add a special end-of-file token between files
    // 4. When shardSize tokens have been gathered, we save a shard
    public async Task BuildAsync(string sourceDir, string outputDir) { ... }

    // Reads the next batch from the shards for training
    // Returns (input tokens, target tokens)
    // The target ones are the input ones shifted by 1 position to the right
    // The model learns to predict the next token
    public (long[,] inputs, long[,] targets) NextBatch() { ... }

    // Saves a uint16 array in the NumPy .npy format
    // Format: a 128-byte header + the data
    private void SaveShard(ushort[] tokens, string path) { ... }

    // Reads an .npy file back into an array
    private ushort[] LoadShard(string path) { ... }
}
```

### How an .npy file is built

```
Bytes 0-5:    the magic number "\x93NUMPY"
Bytes 6-7:    the format version (1, 0)
Bytes 8-9:    the length of the header
Bytes 10-127: the header, a description of the array in the Python dict format
              {'descr': '<u2', 'fortran_order': False, 'shape': (10000000,)}
Bytes 128+:   the data, uint16 numbers in a row without separators
```

### Files of the project

```
02.DatasetPipeline/
├── DatasetBuilder.cs    — assembling the data set from files
├── NpyWriter.cs         — writing the .npy format
├── NpyReader.cs         — reading the .npy format
├── DataLoader.cs        — feeding batches during training
└── Tests/
    └── DatasetTests.cs
```

---

## Project 03 — TransformerModel (the architecture of the neural network)

### What it is and why

Transformer is a neural network architecture published by Google in 2017 in the paper "Attention Is All You Need". All large language models are built on it now: GPT, Claude, Llama, OLMo. The main idea: instead of reading text from left to right sequentially (as the old recurrent networks did), every word simultaneously "looks" at all other words and decides which of them matter for understanding it.

The attention mechanism is a mathematical way to ask "how strongly is word X related to word Y in this context". The model itself learns to understand these relations.

### Source to study

```
https://github.com/karpathy/nanoGPT
MIT · Python

model.py   — read it completely, 300 lines
```

### What to implement

```csharp
// TransformerModel/Layers/RmsNorm.cs
// Normalizes the values in a layer before the computations
// Without normalization the numbers grow and the training diverges
// RMS stands for Root Mean Square, the square root
// of the mean of the squares. It is simpler than LayerNorm and works no worse.
public class RmsNorm : Module<Tensor, Tensor>
{
    // gamma: trainable scaling weights, one per dimension
    private readonly Parameter gamma;
    private readonly float eps; // a small number so as not to divide by zero

    // Formula: x / sqrt(mean(x^2) + eps) * gamma
    public override Tensor forward(Tensor x) { ... }
}

// TransformerModel/Layers/RotaryEmbedding.cs
// RoPE, Rotary Position Embedding, encodes the position in the text
// The model does not know that token 5 comes after token 4: it has to be told.
// RoPE rotates the query and key vectors by an angle that depends on the position.
// This lets the model "see" the distance between tokens.
public class RotaryEmbedding : Module
{
    // Get the cosine and sine matrices for the given sequence length
    public (Tensor cos, Tensor sin) GetFrequencies(int seqLen, Device device) { ... }
    // Apply the rotation to a vector
    public static Tensor Apply(Tensor x, Tensor cos, Tensor sin) { ... }
}

// TransformerModel/Layers/CausalSelfAttention.cs
// The self-attention mechanism, the heart of the Transformer
// Causal means that a token can look only backwards
// and not forwards. Otherwise the model would "cheat" in training:
// it would see the answer before predicting it.
//
// Q = Query: what I am looking for
// K = Key: what I offer to others
// V = Value: what I carry in myself
//
// GQA = Grouped Query Attention: several Q heads share one K and V
// It saves memory 4-8 times with a small loss of quality
public class CausalSelfAttention : Module<Tensor, Tensor>
{
    private readonly Linear q_proj; // the query projection
    private readonly Linear k_proj; // the key projection
    private readonly Linear v_proj; // the value projection
    private readonly Linear o_proj; // the output projection
    private readonly RotaryEmbedding rope;

    // Compute attention:
    // 1. Project x into Q, K, V
    // 2. Apply RoPE to Q and K
    // 3. Scores = Q @ K^T / sqrt(head_dim)
    // 4. Mask: future positions = -infinity
    // 5. Weights = softmax(scores)
    // 6. Output = weights @ V
    // 7. Project back through o_proj
    public override Tensor forward(Tensor x) { ... }
}

// TransformerModel/Layers/FeedForward.cs
// A two-layer neural network after every attention block
// If attention answers the question "what to look at",
// the FFN answers the question "what to do with it"
//
// SwiGLU = Swish-Gated Linear Unit
// A more modern activation function than ReLU
// gate controls how much information to let through
// up widens the dimension 4 times
// down compresses it back
public class SwiGLUFeedForward : Module<Tensor, Tensor>
{
    private readonly Linear gate_proj; // the gate: what to let through
    private readonly Linear up_proj;   // the widening
    private readonly Linear down_proj; // the compression back

    // gate = silu(x @ gate_proj): a smooth switch
    // up   = x @ up_proj
    // return (gate * up) @ down_proj
    public override Tensor forward(Tensor x) { ... }
}

// TransformerModel/TransformerBlock.cs
// One Transformer block = normalization + attention + normalization + FFN
// Plus residual connections:
// x = x + attention(norm(x))
// x = x + ffn(norm(x))
// Residual connections let the gradients flow
// through 32+ blocks without fading
public class TransformerBlock : Module<Tensor, Tensor> { ... }

// TransformerModel/LlmModel.cs
// The full model: embedding + N blocks + the final normalization + lm_head
// lm_head is the Language Model Head, a projection from D dimensions into vocab_size
// to get the probability of every token as the next one
public class LlmModel : Module<Tensor, Tensor>
{
    private readonly Embedding token_embedding; // the table: token → vector
    private readonly ModuleList<TransformerBlock> blocks;
    private readonly RmsNorm final_norm;
    private readonly Linear lm_head; // the projection onto the vocabulary

    public override Tensor forward(Tensor tokenIds) { ... }
}
```

### Files of the project

```
03.TransformerModel/
├── Config/
│   └── ModelConfig.cs       — the parameters of the architecture (layers, sizes)
├── Layers/
│   ├── RmsNorm.cs
│   ├── RotaryEmbedding.cs
│   ├── CausalSelfAttention.cs
│   └── SwiGLUFeedForward.cs
├── TransformerBlock.cs
├── LlmModel.cs
└── Tests/
    └── ModelTests.cs
```

---

## Project 04 — TrainingLoop (the training loop)

### What it is and why

The training loop is the process of training the model. The model makes a prediction, compares it with the right answer, computes how much it erred (Loss, the loss function) and slightly corrects its weights in the direction of a smaller error. This process is repeated millions of times on billions of tokens.

AdamW is an algorithm for optimizing weights. It stands for Adaptive Moment estimation with Weight decay. "Adaptive" means that the learning rate is tuned automatically and separately for every weight: slowly changing weights learn faster.

Gradient Accumulation makes it possible to imitate a large batch (for example, 32 examples) with limited video memory: we process 2 examples 16 times before updating the weights.

### Source to study

```
https://github.com/karpathy/nanoGPT
MIT · Python

train.py   — read it completely, 300 lines
```

### What to implement

```csharp
// TrainingLoop/Optimizers/AdamW.cs
// Updates the weights of the model after every step
// m, the first-order moment: where we were moving in the last steps
// v, the second-order moment: how unstably we were moving
// weight_decay, a penalty for large weights, prevents overfitting
public class AdamW
{
    private readonly float lr;           // the learning rate
    private readonly float beta1 = 0.9f; // the smoothing coefficient of the moment m
    private readonly float beta2 = 0.95f; // the smoothing coefficient of the moment v
    private readonly float weightDecay = 0.1f;
    private readonly float eps = 1e-8f;

    // step() is called once after backward()
    // Updates every weight: w = w - lr * m_hat / (sqrt(v_hat) + eps) - lr * wd * w
    public void Step(IEnumerable<Parameter> parameters) { ... }
}

// TrainingLoop/Schedulers/CosineWithWarmup.cs
// The learning rate scheduler
// Warmup: in the first N steps the rate grows linearly from 0 to max_lr
//   without this, large gradients at the beginning destroy the randomly
//   initialized weights
// Cosine decay: after the warmup the rate goes down smoothly
//   along a cosine from max_lr to min_lr
public class CosineWithWarmup
{
    public float GetLr(int step) { ... }
}

// TrainingLoop/Trainer.cs
// The main training loop
public class Trainer
{
    // One training step:
    // 1. Get a batch from the DataLoader
    // 2. Forward pass: the model predicts the next token for every position
    // 3. Loss: the cross-entropy between the prediction and the right token
    //    Cross-entropy = -log(the probability of the right token)
    //    The more confident the wrong answer, the larger the penalty
    // 4. Backward pass: compute the gradients (how much every weight affects the error)
    // 5. Gradient clipping: limit the gradients so that there is no explosive growth
    // 6. Optimizer step: update the weights
    // 7. Zero the gradients for the next step
    public async Task<float> TrainStepAsync(LlmModel model, DataLoader data) { ... }

    // Save a checkpoint, a snapshot of the weights at a certain moment
    // It makes it possible to continue the training after a break
    // or to roll back to a previous version if something did not go as it should
    public void SaveCheckpoint(LlmModel model, AdamW optimizer, int step, string dir) { ... }

    // Load a checkpoint and continue the training
    public void LoadCheckpoint(LlmModel model, AdamW optimizer, string path) { ... }
}
```

### Files of the project

```
04.TrainingLoop/
├── Optimizers/
│   └── AdamW.cs
├── Schedulers/
│   └── CosineWithWarmup.cs
├── Trainer.cs
├── TrainingConfig.cs   — batch_size, seq_len, lr, warmup_steps...
└── Tests/
    └── TrainerTests.cs
```

---

## Project 05 — Embeddings (vector representations of text)

### What it is and why

An embedding is a way to turn text into a vector of numbers so that texts similar in meaning are close in the mathematical space. For example, the vector of the word "кошка" (cat, feminine) and the vector of the word "кот" (cat, masculine) will be very close, while the vector of the word "самолёт" (aeroplane) will be far away.

In Graph RAG embeddings are needed to find similar pieces of code or documentation from a question in natural language. The question "how does authentication work" turns into a vector, and we look for code vectors that are close to this vector.

Mean Pooling is averaging the vectors of all tokens of a sentence into one vector. The Transformer gives a vector for every token, while we need one vector for the whole text.

### Source to study

```
https://github.com/UKPLab/sentence-transformers
Apache 2.0 · Python

sentence_transformers/models/Pooling.py   — 150 lines
```

### What to implement

```csharp
// Embeddings/EmbeddingModel.cs
// Uses a trained Transformer (project 03) to generate embeddings
// The difference from a language model: we are interested not in lm_head
// but in the hidden state after all blocks
public class EmbeddingModel
{
    private readonly LlmModel encoder;

    // Text → a vector of a fixed length
    // 1. Tokenize the text
    // 2. Run it through the encoder (without lm_head)
    // 3. Apply mean pooling
    // 4. L2 normalize (the length of the vector = 1)
    //    The normalization is needed for cosine similarity to work correctly
    public float[] Embed(string text) { ... }

    // Processing several texts in one run (faster than one at a time)
    public float[][] EmbedBatch(IList<string> texts) { ... }
}

// Embeddings/MeanPooling.cs
// Averaging the token vectors taking the attention mask into account
// The attention mask is needed because we pad short texts
// with zero tokens to a fixed length (padding)
// Zero tokens must not affect the average
public static class MeanPooling
{
    // tokenVectors: (batch_size, seq_len, hidden_dim)
    // attentionMask: (batch_size, seq_len), 1 for real tokens, 0 for padding
    // Result: (batch_size, hidden_dim)
    public static Tensor Pool(Tensor tokenVectors, Tensor attentionMask) { ... }

    // L2 normalization: vector / ||vector||
    // After the normalization all vectors have length 1
    // and cosine similarity = dot product (faster to compute)
    public static Tensor Normalize(Tensor vectors) { ... }
}
```

### Files of the project

```
05.Embeddings/
├── EmbeddingModel.cs
├── MeanPooling.cs
└── Tests/
    └── EmbeddingTests.cs
```

---

## Project 06 — VectorSearch (search over vectors)

### What it is and why

When we have embeddings for thousands of pieces of code, we need to find quickly the ones that are close to the query vector. The query can be compared with all vectors in a row (brute force): this is exact but slow. HNSW makes it possible to find the nearest neighbours thousands of times faster at the price of a small loss of accuracy.

HNSW stands for Hierarchical Navigable Small World, a hierarchical navigation graph in a small world. Several layers of the graph are built: the upper layers are sparse (fast navigation), the lower ones are dense (exact search). The search begins at the top and goes down.

Cosine Similarity is the cosine of the angle between two vectors. It equals 1 if the vectors coincide, 0 if they are perpendicular, -1 if they are opposite. It is used because the direction of the vector (the meaning) matters to us and not its length.

### Source to study

```
https://github.com/nmslib/hnswlib
Apache 2.0 · C++

hnswlib/bruteforce.h    — read it first, 200 lines
hnswlib/hnswalg.h       — read it second, 800 lines
hnswlib/space_cosine.h  — the distance formulas, 30 lines
```

### What to implement

```csharp
// VectorSearch/Distances.cs
// Mathematical functions of the distance between vectors
public static class Distances
{
    // Cosine similarity = dot(a, b) / (||a|| * ||b||)
    // If the vectors are normalized (length = 1), then = simply dot(a, b)
    public static float CosineSimilarity(float[] a, float[] b) { ... }

    // Euclidean distance = sqrt(sum((a_i - b_i)^2))
    // The geometric distance in a multidimensional space
    public static float EuclideanDistance(float[] a, float[] b) { ... }

    // Inner Product, the scalar product = sum(a_i * b_i)
    // For normalized vectors it coincides with cosine similarity
    public static float InnerProduct(float[] a, float[] b) { ... }
}

// VectorSearch/BruteForceIndex.cs
// A naive search: we compare the query with all vectors in a row
// Slow, O(n), but absolutely exact
// Use it for: small collections (<10000 vectors),
// testing the correctness of HNSW
public class BruteForceIndex
{
    private readonly List<(float[] vector, string id)> items;

    public void Add(float[] vector, string id) { ... }

    // Return the topK nearest vectors and their identifiers
    public List<(string id, float score)> Search(float[] query, int topK) { ... }
}

// VectorSearch/HnswIndex.cs
// A hierarchical graph for fast approximate search
// It is built once, the search works in O(log n)
public class HnswIndex
{
    // The HNSW parameters:
    // M: the number of links of every node (usually 16)
    //   a larger M = better quality but more memory
    // efConstruction: the width of the search during the building (usually 200)
    //   larger = better quality but it takes longer to build
    // efSearch: the width of the search during a query (usually 50)
    //   larger = better quality but a slower search
    private readonly int M;
    private readonly int efConstruction;
    private int efSearch;

    // The graph: for every node, a list of neighbours at every level
    // The level of a node is chosen randomly on insertion
    // The upper levels: rare nodes for fast navigation
    // The lower level: all nodes
    private readonly Dictionary<int, List<int>[]> graph;

    // Add a vector:
    // 1. Choose a random maximum level for the new node
    //    (the probability decreases exponentially with the level)
    // 2. From the top level to level+1: find the nearest node (greedily)
    // 3. At every level from level to 0: find the ef_construction nearest
    //    and add the best M as neighbours of the new node
    // 4. For every neighbour added: check its list of neighbours
    //    and possibly replace a far neighbour by the new node
    public void Add(float[] vector, string id) { ... }

    // Find the topK nearest:
    // 1. Begin from the entry node at the top level
    // 2. At every level except 0: move greedily to the nearest neighbour
    // 3. At level 0: find the ef_search nearest candidates
    // 4. Return the topK of the candidates
    public List<(string id, float score)> Search(float[] query, int topK) { ... }

    // Save the index to disk and load it back
    public void Save(string path) { ... }
    public static HnswIndex Load(string path) { ... }
}
```

### Files of the project

```
06.VectorSearch/
├── Distances.cs
├── BruteForceIndex.cs
├── HnswIndex.cs
├── IndexEntry.cs       — a record: id + vector + metadata
└── Tests/
    └── SearchTests.cs  — check that HNSW finds the same as brute force
```

---

## Project 07 — GraphEngine (the knowledge graph and PageRank)

### What it is and why

The knowledge graph stores the relations between code entities: classes, methods, files. A graph node is an entity (for example, the method ValidateToken), an edge is a relation (for example "calls" or "is defined in"). The graph makes it possible to find not only a direct text match but also the structural context, everything connected with the entity found.

PageRank is an algorithm for ranking graph nodes invented by Larry Page for ranking web pages. A node is important if other important nodes refer to it. In the context of code: a method that is called from many places is more important than a method that is called rarely.

Personalized PageRank is a variant where we set initial "weights of interest" for some nodes (the ones we found through vector search), and the algorithm spreads importance over the graph from these nodes.

### Source to study

```
https://github.com/networkx/networkx
BSD 3-Clause · Python

networkx/algorithms/link_analysis/pagerank_alg.py   — 80 lines
```

### What to implement

```csharp
// GraphEngine/Graph.cs
// A directed weighted graph
public class KnowledgeGraph
{
    // Nodes: id → entity
    private readonly Dictionary<string, GraphNode> nodes;
    // Edges: from → list of (to, weight, relation_type)
    private readonly Dictionary<string, List<GraphEdge>> edges;

    public void AddNode(GraphNode node) { ... }
    public void AddEdge(GraphEdge edge) { ... }

    // Get all neighbours of a node (incoming and outgoing)
    // hops: how many steps deep
    public IEnumerable<GraphNode> GetNeighbors(string nodeId, int hops = 2) { ... }

    // All incoming edges: who refers to this node
    public IEnumerable<GraphEdge> InEdges(string nodeId) { ... }
    // All outgoing edges: to whom this node refers
    public IEnumerable<GraphEdge> OutEdges(string nodeId) { ... }
}

// GraphEngine/PageRank.cs
// The power iteration algorithm:
// We begin with a uniform distribution of importance (1/N for every node)
// At every iteration every node gives its importance to its neighbours
// in proportion to the weight of the edges
// We repeat until the distribution becomes stable
public class PageRankCalculator
{
    // damping: the damping factor (usually 0.85)
    //   It means: with probability 0.85 we follow a link,
    //   with probability 0.15 we teleport to a random node
    //   It prevents the situation when all the rating goes into isolated clusters
    private readonly double damping = 0.85;

    // Compute PageRank without personalization
    public Dictionary<string, double> Compute(KnowledgeGraph graph, int iterations = 50) { ... }

    // Personalized PageRank:
    // personalization: a dictionary id → weight for the anchor nodes
    // The teleportation happens not uniformly but according to personalization
    // The result: importance spreads from the anchor nodes over the graph
    public Dictionary<string, double> ComputePersonalized(
        KnowledgeGraph graph,
        Dictionary<string, double> personalization,
        int iterations = 50) { ... }
}

// GraphEngine/Models/GraphNode.cs
public record GraphNode
{
    public string Id          { get; init; } = "";
    public string Name        { get; init; } = "";
    public string Type        { get; init; } = ""; // Class, Method, File, Interface
    public string FilePath    { get; init; } = "";
    public string Signature   { get; init; } = ""; // the full signature of a method/class
    public string RawText     { get; init; } = ""; // the source code
    public float[] Embedding  { get; init; } = []; // the vector from project 05
    public double PageRankScore { get; set; }
}

// GraphEngine/Models/GraphEdge.cs
public record GraphEdge
{
    public string From         { get; init; } = "";
    public string To           { get; init; } = "";
    public string RelationType { get; init; } = ""; // Calls, Defines, Inherits
    public double Weight       { get; init; } = 1.0;
}
```

### Files of the project

```
07.GraphEngine/
├── KnowledgeGraph.cs
├── PageRankCalculator.cs
├── GraphSerializer.cs   — saving/loading the graph as JSON
├── Models/
│   ├── GraphNode.cs
│   └── GraphEdge.cs
└── Tests/
    └── PageRankTests.cs
```

---

## Project 08 — GraphRag (the Graph RAG system)

### What it is and why

Graph RAG stands for Graph-based Retrieval Augmented Generation. The essence: before answering a question, the system finds relevant context in the code base and adds it to the request to the model. Without this the model would answer only from its training data and would know nothing about the concrete project.

A two-level search:
- Local search is a vector search over concrete pieces of code. It quickly answers questions like "what does method X do"
- Global search is a walk over the graph with personalized PageRank. It answers questions like "how do data flow through the authentication system"

### Source to study

```
https://github.com/gusye1234/nano-graphrag
MIT · Python

nano_graphrag/base.py   — read it completely, 400 lines
```

### What to implement

```csharp
// GraphRag/Indexer.cs
// Indexes a code base: parses files → builds a graph → creates embeddings
public class RagIndexer
{
    private readonly KnowledgeGraph graph;
    private readonly HnswIndex vectorIndex;
    private readonly EmbeddingModel embedder;

    // The full pipeline of indexing one file:
    // 1. Parse the file (through Roslyn or a ts-morph subprocess)
    // 2. Extract the entities: classes, methods, interfaces
    // 3. Extract the relations: calls, inheritance, dependencies
    // 4. Add the nodes and edges to the graph
    // 5. Create an embedding for every entity (name + signature + code)
    // 6. Add the embedding to the vector index
    public async Task IndexFileAsync(string filePath) { ... }

    // Compute PageRank for the whole graph after the indexing
    // Save the ranks in the graph nodes
    public void ComputeRanks() { ... }
}

// GraphRag/LocalSearch.cs
// A fast search for concrete facts in the vector index
public class LocalSearch
{
    private readonly HnswIndex index;
    private readonly KnowledgeGraph graph;

    // Find the topK nodes most similar to the query in meaning
    // Return their source code as context
    public List<SearchResult> Search(float[] queryEmbedding, int topK = 10) { ... }
}

// GraphRag/GlobalSearch.cs
// A structural search through a walk over the graph with personalized PageRank
public class GlobalSearch
{
    private readonly KnowledgeGraph graph;
    private readonly PageRankCalculator pageRank;

    // On the basis of the nodes found by the local search:
    // 1. Create the personalization: the nodes found get a high weight
    // 2. Compute personalized PageRank
    // 3. Walk the graph N steps from the top nodes
    // 4. Return the related context sorted by PageRank
    public List<GraphNode> Search(
        List<SearchResult> localResults,
        int hops = 2,
        int topK = 20) { ... }
}

// GraphRag/HybridRetriever.cs
// Joins the local and the global search into one context for the model
public class HybridRetriever
{
    private readonly LocalSearch local;
    private readonly GlobalSearch global;
    private readonly EmbeddingModel embedder;

    // The full pipeline of a query:
    // 1. Create the embedding of the query
    // 2. Local search → concrete matches
    // 3. Global search → structural context
    // 4. Deduplication and ranking by PageRank
    // 5. Assemble the text context to be sent to the LLM
    public async Task<RetrievalContext> RetrieveAsync(string query) { ... }
}
```

### Files of the project

```
08.GraphRag/
├── Indexer.cs
├── LocalSearch.cs
├── GlobalSearch.cs
├── HybridRetriever.cs
├── Models/
│   ├── SearchResult.cs
│   └── RetrievalContext.cs
└── Tests/
    └── RetrieverTests.cs
```

---

## Project 09 — Inference (token generation)

### What it is and why

Inference is using a trained model to generate text. The model takes a sequence of tokens and predicts the next one. We choose one token, add it to the sequence and ask the model again. This is repeated until we get the needed result.

KV-cache (Key-Value cache) is a cache of intermediate computations. When every new token is generated, the Key and Value vectors of all previous tokens do not change. By caching them we avoid recomputation and speed generation up tens of times.

Temperature, Top-K, Top-P are ways to control the "randomness" of generation. Temperature = 0.0 always gives the same deterministic output (greedy). Temperature = 1.0 is the standard behaviour. Temperature > 1.0 is a more random output.

### Source to study

```
https://github.com/karpathy/nanoGPT
MIT · Python

model.py GPT.generate()   — autoregression with a cache

https://github.com/ggerganov/llama.cpp
MIT · C

src/llama-sampling.cpp    — all sampling algorithms
```

### What to implement

```csharp
// Inference/KvCache.cs
// The cache of the K and V tensors for all previous tokens
// The structure: layer → (K tensor, V tensor)
public class KvCache
{
    // cache[layer_idx] = (keys, values)
    // keys shape: (batch, n_kv_heads, seq_len_so_far, head_dim)
    private readonly (Tensor keys, Tensor values)?[] cache;

    // Get the cached K,V for a layer and add new ones
    public (Tensor keys, Tensor values) Update(
        int layerIdx,
        Tensor newKeys,
        Tensor newValues) { ... }

    // Clear the cache before a new request
    public void Clear() { ... }
}

// Inference/Sampler.cs
// Choosing the next token from the probability distribution
public class Sampler
{
    // Greedy: we always take the token with the maximum probability
    // Deterministic but monotonous
    public int SampleGreedy(Tensor logits) { ... }

    // Temperature scaling: we divide the logits by temperature before softmax
    // A low temperature (0.1) = confident predictions = monotonous
    // A high temperature (2.0) = blurred predictions = diverse
    public int SampleWithTemperature(Tensor logits, float temperature) { ... }

    // Top-K: we zero all tokens except the K most probable ones
    // It prevents choosing completely inappropriate tokens
    public int SampleTopK(Tensor logits, int k, float temperature = 1.0f) { ... }

    // Top-P (nucleus sampling): we take the minimal set of tokens
    // whose total probability >= P
    // More adaptive than Top-K: with a confident prediction the set is small
    public int SampleTopP(Tensor logits, float p, float temperature = 1.0f) { ... }
}

// Inference/TextGenerator.cs
// Autoregressive text generation
public class TextGenerator
{
    private readonly LlmModel model;
    private readonly BpeTokenizer tokenizer;
    private readonly Sampler sampler;

    // Generate a continuation of the text
    // Returns IAsyncEnumerable to stream tokens as they are generated
    public async IAsyncEnumerable<string> GenerateAsync(
        string prompt,
        int maxNewTokens = 512,
        float temperature = 0.7f,
        int topK = 50,
        float topP = 0.9f,
        CancellationToken ct = default)
    {
        // 1. Tokenize the prompt
        // 2. Initialize the KV-cache
        // 3. The generation loop:
        //    a. A forward pass only for the new token (with the KV-cache)
        //    b. Take the logits of the last position
        //    c. Sample the next token
        //    d. If it is the EOS token, stop
        //    e. Decode and return
        //    f. Add to the sequence and repeat
    }
}
```

### Files of the project

```
09.Inference/
├── KvCache.cs
├── Sampler.cs
├── TextGenerator.cs
└── Tests/
    └── GeneratorTests.cs
```

---

## Project 10 — LoRA (further training without retraining the whole model)

### What it is and why

LoRA stands for Low-Rank Adaptation. The full weights of a language model take 14+ GB. Retraining all weights on our own data requires a huge amount of memory and data, and the result will easily destroy the original knowledge of the model.

LoRA adds small adaptation matrices on top of the existing weights and trains only them. Instead of a matrix W of 4096×4096 (16M parameters) we train two matrices, A (4096×16) and B (16×4096), only 131K parameters in total. This is 120 times fewer.

The rank is the size of the intermediate dimension (16 in the example above). The higher the rank, the more parameters and the higher the quality of the adaptation, but the more memory.

### Source to study

```
https://github.com/microsoft/LoRA
MIT · Python

loralib/layers.py   — read it completely, 200 lines
```

### What to implement

```csharp
// LoRA/LoraLinear.cs
// A linear layer with a LoRA adaptation
// Replaces the ordinary Linear in attention models
public class LoraLinear : Module<Tensor, Tensor>
{
    private readonly Linear baseLayer;  // the frozen base weights
    private readonly Parameter loraA;   // matrix A (in_features × rank)
    private readonly Parameter loraB;   // matrix B (rank × out_features)
    private readonly float scale;       // alpha / rank: the scale of the LoRA contribution
    private readonly float dropout;

    // A is initialized randomly (small values)
    // B is initialized with zeros so that at the start the LoRA contribution = 0
    // This is important: at the beginning of fine-tuning the model behaves like the original one

    // forward: baseLayer(x) + (x @ A^T @ B^T) * scale
    // The base weights are frozen: requires_grad = false
    // Only loraA and loraB are trained
    public override Tensor forward(Tensor x) { ... }

    // Merge LoRA into the base weights for inference without overhead
    // W_merged = W + B @ A * scale
    // After the merge A and B can be deleted
    public Linear MergeWeights() { ... }
}

// LoRA/LoraApplicator.cs
// Applies LoRA to all needed layers of the model
public class LoraApplicator
{
    // Replace the Linear layers in attention by LoraLinear
    // Usually we replace only q_proj and v_proj: this is enough
    // k_proj and o_proj can be left frozen
    public static void Apply(LlmModel model, LoraConfig config) { ... }

    // Get only the trainable parameters (loraA and loraB)
    // They are passed to the optimizer instead of all parameters of the model
    public static IEnumerable<Parameter> GetTrainableParams(LlmModel model) { ... }

    // Save only the LoRA adapter (~50-100 MB instead of 14 GB)
    public static void SaveAdapter(LlmModel model, string path) { ... }

    // Load the adapter on top of the base model
    public static void LoadAdapter(LlmModel model, string path) { ... }
}

// LoRA/LoraConfig.cs
public record LoraConfig
{
    public int   Rank        { get; init; } = 16;    // the size of the adaptation
    public float Alpha       { get; init; } = 32f;   // scale = alpha / rank
    public float Dropout     { get; init; } = 0.05f; // regularization
    public string[] TargetModules { get; init; } =   // which layers to adapt
        ["q_proj", "v_proj"];
}
```

### Files of the project

```
10.LoRA/
├── LoraLinear.cs
├── LoraApplicator.cs
├── LoraConfig.cs
└── Tests/
    └── LoraTests.cs
```

---

## Project 11 — DPO (training on human preferences)

### What it is and why

DPO stands for Direct Preference Optimization. After the basic training the model can generate text, but the text is not necessarily useful or right. DPO trains the model further so that it prefers "good" answers to "bad" ones, using pairs of examples (chosen, the selected answer, and rejected, the declined one).

In the context of code documentation: chosen is a correctly written JSDoc with an exact description of the parameters and the behaviour, rejected is an inexact or empty JSDoc. The model learns to distinguish them and to generate chosen quality.

The difference from RLHF (Reinforcement Learning from Human Feedback): DPO does not require a separate reward model and does not use the PPO algorithm (Proximal Policy Optimization). It is mathematically equivalent but 10 times simpler to implement.

### Source to study

```
https://github.com/eric-mitchell/direct-preference-optimization
MIT · Python

trainers.py   — read it completely, 300 lines
```

### What to implement

```csharp
// DPO/DpoTrainer.cs
public class DpoTrainer
{
    private readonly LlmModel policy;      // the model we train
    private readonly LlmModel reference;   // a frozen copy of the original model
    private readonly float beta = 0.1f;    // the strength of the KL divergence from the reference
    // The KL divergence is a measure of how far the policy has gone from the reference
    // beta regulates: a high beta = we stay closer to the original model

    // DPO Loss, the loss function
    //
    // log_prob(chosen | policy)  : the probability of the good answer by our model
    // log_prob(rejected | policy): the probability of the bad answer by our model
    // log_prob(chosen | reference)  : the same by the original model
    // log_prob(rejected | reference): the same by the original model
    //
    // rewards_chosen  = log_prob(chosen|policy)  - log_prob(chosen|reference)
    // rewards_rejected = log_prob(rejected|policy) - log_prob(rejected|reference)
    //
    // loss = -log(sigmoid(beta * (rewards_chosen - rewards_rejected)))
    //
    // The meaning: maximize the difference in how much the model
    // prefers chosen in comparison with the reference
    public float ComputeDpoLoss(
        Tensor chosenLogProbs,
        Tensor rejectedLogProbs,
        Tensor refChosenLogProbs,
        Tensor refRejectedLogProbs) { ... }

    // Compute the log probability of an answer sequence at the given prompt
    // It is needed for chosen and rejected, and for policy and reference (4 runs)
    public Tensor GetLogProbs(LlmModel model, Tensor promptTokens, Tensor responseTokens) { ... }

    // One training step on a batch of (prompt, chosen, rejected) pairs
    public async Task<DpoMetrics> TrainStepAsync(DpoBatch batch) { ... }
}

// DPO/DpoDataset.cs
// The data set of preference pairs
public class DpoDataset
{
    // Load the pairs from a JSON file
    // Format: [{"prompt": "...", "chosen": "...", "rejected": "..."}]
    public static List<DpoPair> LoadFromJson(string path) { ... }

    // Tokenize and pack into batches
    public IEnumerable<DpoBatch> GetBatches(int batchSize) { ... }
}

// DPO/Models/DpoPair.cs
public record DpoPair
{
    public string Prompt   { get; init; } = ""; // the question or the context
    public string Chosen   { get; init; } = ""; // the preferred answer
    public string Rejected { get; init; } = ""; // the undesirable answer
}
```

### Files of the project

```
11.DPO/
├── DpoTrainer.cs
├── DpoDataset.cs
├── Models/
│   ├── DpoPair.cs
│   ├── DpoBatch.cs
│   └── DpoMetrics.cs
└── Tests/
    └── DpoTests.cs
```

---

## The order of implementation and the dependencies

```
01.Tokenizer
    ↓
02.DatasetPipeline  (uses 01)
    ↓
03.TransformerModel (does not depend on others)
    ↓
04.TrainingLoop     (uses 02, 03)
    ↓
05.Embeddings       (uses 01, 03)
    ↓
06.VectorSearch     (does not depend on anything: pure mathematics)
    ↓
07.GraphEngine      (uses 05, 06)
    ↓
08.GraphRag         (uses 05, 06, 07)
    ↓
09.Inference        (uses 01, 03)
    ↓
10.LoRA             (uses 03, 04)
    ↓
11.DPO              (uses 04, 10)
```

---

## The Solution file

```xml
<!-- LlmFromScratch.sln -->
Project("...") = "Tokenizer",        "01.Tokenizer\Tokenizer.csproj"
Project("...") = "DatasetPipeline",  "02.DatasetPipeline\DatasetPipeline.csproj"
Project("...") = "TransformerModel", "03.TransformerModel\TransformerModel.csproj"
Project("...") = "TrainingLoop",     "04.TrainingLoop\TrainingLoop.csproj"
Project("...") = "Embeddings",       "05.Embeddings\Embeddings.csproj"
Project("...") = "VectorSearch",     "06.VectorSearch\VectorSearch.csproj"
Project("...") = "GraphEngine",      "07.GraphEngine\GraphEngine.csproj"
Project("...") = "GraphRag",         "08.GraphRag\GraphRag.csproj"
Project("...") = "Inference",        "09.Inference\Inference.csproj"
Project("...") = "LoRA",             "10.LoRA\LoRA.csproj"
Project("...") = "DPO",              "11.DPO\DPO.csproj"
```

---

## The final table of time

| Project | Name | Days |
|---|---|---|
| 01 | BPE tokenizer | 3–4 |
| 02 | Preparation of the data set | 2–3 |
| 03 | The Transformer architecture | 7–10 |
| 04 | The training loop | 4–5 |
| 05 | Embeddings | 2–3 |
| 06 | Vector search | 4–5 |
| 07 | The graph and PageRank | 3–4 |
| 08 | Graph RAG | 4–5 |
| 09 | Token generation | 2–3 |
| 10 | LoRA adaptation | 3–4 |
| 11 | DPO training | 3–4 |
| **Total** | | **37–50 days** |
