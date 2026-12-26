# Three Specialized Model Pipelines
## Code · Documentation · Technical Language
## Solution: LlmFromScratch.sln — Experimental Plan X-02 v1.0

**Document type:** architectural plan of three specialised pipelines\
**Datasets:** CodeSearchNet (MIT, 6M functions from 6 languages), WikiText-103 (MIT), arXiv CS (open), Stack Overflow Data Dump (CC BY-SA 4.0)\
**This document does not concern XIIGen.**

---

## Why three separate pipelines and not one

A single language model trained on a mixture of code, documentation and technical texts learns a compromise: it can do everything a little. Three specialised pipelines solve three different tasks with different methods:

| Pipeline | Method | Analogy |
|---|---|---|
| Code | Compiler + RAG + submodels | How a compiler works: structure, not text |
| Documentation | Preprocessor → LLM | How TypeScript → JavaScript works |
| Technical language | Narrow corpus → small model | How a specialised dictionary works |

Key observation: raw code is structured data pretending to be text. A BPE tokenizer treats `if (x > 0)` as a sequence of characters. The compiler knows that it is a conditional statement with a comparison expression. The code pipeline uses the knowledge of the compiler.

---

## Pipeline 1 — Code: a compiler-RAG hybrid with submodels

### Main idea

Standard training on code: take 100 GB of code from GitHub → run BPE → train a transformer. The model must "discover" by itself that `factory.CreateUser()` is the Factory pattern, that `async/await` is a wrapper over tasks, that `IDisposable` is linked to the release of resources.

Pipeline 1: build a compiler-RAG hybrid that already knows this structure. Train not on text but on structure. Instead of one big model, many small submodels, each an expert in one conceptual family.

### Five stages of the pipeline

**Stage 1 — Lexer (deterministic)**

The input file goes through a lexer that follows the rules of the language grammar. The output is not BPE tokens but typed tokens with a position:

```
Input code:
  public async Task<UserDto> GetUserAsync(int userId)

Lexer tokens:
  [KEYWORD:public pos=0] [KEYWORD:async pos=7] [KEYWORD:Task pos=13]
  [OPERATOR:< pos=17] [TYPE:UserDto pos=18] [OPERATOR:> pos=25]
  [KEYWORD:void pos=... ]  ... etc.
```

Subproject used: 13 (Code Optimizer): it already has a Roslyn integration. Extend `RoslynCodeAnalyzer` to output the full token stream.

**Stage 2 — AST parser (deterministic)**

Token stream → syntax tree. Each function becomes a self-contained subtree:

```
MethodDeclaration
├── Modifiers: [public, async]
├── ReturnType: Task<UserDto>
├── Name: GetUserAsync
├── Parameters: [userId: int]
└── Body:
    ├── LocalVariable: user = await _repository.FindAsync(userId)
    ├── IfStatement: user == null → throw NotFoundException
    └── ReturnStatement: new UserDto(user)
```

Each node of the tree has a type (MethodDeclaration, IfStatement, ReturnStatement), a name, child nodes, and references to type declarations. This is what the compiler knows: BPE never knows this.

Subprojects used: 13 (Roslyn AST), 07 (Graph Engine for storing the tree).

**Stage 3 — Semantic analysis (deterministic)**

AST + type resolution + dependency graph:

```
GetUserAsync:
  calls: [_repository.FindAsync, UserDto.ctor, NotFoundException.ctor]
  called_by: [UserController.GetUser, AdminController.GetUser]
  uses_pattern: [Repository, DTO, NullCheck]
  concept_family: "data_access"
  pagerank_score: 0.0082  (called from many places)
```

Patterns are detected by heuristics: the Repository pattern = a service that calls an interface with Find/Save/Delete methods. The DTO pattern = a class with only public properties and without methods.

Subprojects used: 07 (Knowledge Graph + PageRank), 22 (Agent Algorithms — Symbol Graph traversal).

**Stage 4 — Compiler-RAG hybrid**

AST nodes are indexed in two indexes at the same time:

Index 1 — structural (new): a query by AST type and pattern.
```
Query: "all methods that use the Repository pattern and return a DTO"
→ returns a list of AST nodes by a structural criterion
→ without semantic search over the text
```

Index 2 — semantic (subproject 06 HNSW): a query by semantic closeness through function embeddings.
```
Query: "how to handle null in data access methods"
→ returns examples that are similar in meaning
```

Hybrid result = the union of the structural and the semantic queries. This is what neither pure RAG (it does not know the AST structure) nor the compiler (it does not know semantic closeness) can do.

Subprojects used: 06 (HNSW Vector Search), 07 (Graph Engine), 08 (Graph RAG), 21 (Agent Infrastructure — Tool system).

**Stage 5 — Submodels on micro-corpora**

Instead of training one model on 100 GB of code, train N small models, each on a semantically coherent micro-corpus:

| Submodel | Conceptual family | Corpus size | Model size |
|---|---|---|---|
| AuthModel | authentication, JWT, roles, guards | 2–5 GB | 50M parameters |
| DataAccessModel | repositories, ORM, transactions | 3–8 GB | 100M parameters |
| ErrorHandlingModel | exceptions, result types, retry | 1–3 GB | 30M parameters |
| AsyncModel | Task, async/await, SemaphoreSlim | 2–4 GB | 50M parameters |
| ApiModel | controllers, routes, middleware | 2–5 GB | 70M parameters |

Each micro-corpus is assembled through a structural query to the compiler-RAG hybrid: "give me all functions with pattern X". This is incomparably denser than a random sample from GitHub.

**Why this creates small datasets:**
The standard GitHub dataset: 100 GB, of which 80% is boilerplate, comments, tests, configs.
The AuthModel micro-corpus: 2–5 GB, only functions that relate directly to authentication. The density of the training signal is 10–40 times higher.

Subprojects used: 03 (Transformer), 04 (Training Loop), 10 (LoRA — for continued training of the submodels).

### Structure of the new code

```
ExperimentRunner/
└── CodePipeline/
    ├── Lexer/
    │   └── LanguageAwareLexer.cs       — Roslyn-based, produces typed tokens
    ├── Ast/
    │   ├── AstNodeExtractor.cs         — turns a Roslyn SyntaxTree into a graph of nodes
    │   └── PatternDetector.cs          — detects architectural patterns
    ├── SemanticAnalysis/
    │   ├── TypeResolver.cs             — resolves type references through the symbol table
    │   └── ConceptFamilyClassifier.cs  — assigns a function to a conceptual family
    ├── HybridIndex/
    │   ├── StructuralAstIndex.cs       — structural index (by AST node type + pattern)
    │   └── HybridAstRagRetriever.cs    — combines structural + semantic queries
    └── SubModelDatasetBuilder/
        └── ConceptFamilyDatasetExporter.cs — exports a micro-corpus per family
```

---

## Pipeline 2 — Documentation: Preprocessor + LLM

### Main idea

The problem with training an LLM to write documentation for code: the model must at the same time understand the syntax of C# (or TypeScript, or Python), work out the logic of the function, and put this into English. Three different tasks in one step.

Split into two levels:
- Level 1 (preprocessor): mechanically translate the code into structured pseudocode. No language model: just rules. Like the TypeScript compiler: it does not know English, it simply translates syntax.
- Level 2 (LLM): take the structured pseudocode and write documentation. The model now works only with language, not with syntax.

### Level 1 — Preprocessor (deterministic)

Input: source code\
Output: a structured representation of the algorithm

Example of translation:

```csharp
// Input C# code:
public async Task<List<User>> GetActiveUsersAsync(int tenantId)
{
    var users = await _cache.GetAsync<List<User>>($"users:{tenantId}");
    if (users != null) return users;
    
    users = await _repository.FindAsync(u => u.TenantId == tenantId && u.IsActive);
    await _cache.SetAsync($"users:{tenantId}", users, TimeSpan.FromMinutes(10));
    return users;
}
```

```
// Structured pseudocode (preprocessor output):
FUNCTION: get active users
INPUT: tenant identifier (integer)
OUTPUT: list of user objects (possibly empty)

STEP 1: check cache
  CACHE_KEY: "users:{tenant identifier}"
  IF cache contains key → return cached value immediately (early exit)

STEP 2: query data source
  FILTER: records where tenant matches AND record is active
  ASSIGN result to users

STEP 3: populate cache
  STORE users under cache key with 10 minute expiration

STEP 4: return users
```

The translation rules are deterministic:
- `if (x) return y` → `IF condition → return value immediately (early exit)`
- `await cache.GetAsync(key)` → `check cache with key`
- `filter lambda` → `FILTER: condition in human words`
- `SetAsync(..., TimeSpan.FromMinutes(10))` → `with 10 minute expiration`

This is implemented as a set of rules on top of the AST from pipeline 1: not a neural network, just templates.

Subprojects used: 13 (Roslyn AST), 22 (Agent Algorithms — a RulesFileParser analogue for the translation rules).

**Why this matters:** the LLM now gets an input that:
- Does not depend on the programming language (C# and Python give the same pseudocode)
- Is explicitly structured (STEP 1, STEP 2, conditions)
- Does not require knowledge of syntax
- Is verifiable (it can be checked that the pseudocode matches the code)

### Level 2 — LLM on structured input

The model gets structured pseudocode and generates documentation. It is trained on pairs (pseudocode → documentation) from open repositories with documentation already written.

Training pairs:

```
Input (level 2):
  FUNCTION: get active users
  INPUT: tenant identifier (integer)
  OUTPUT: list of user objects
  STEP 1: check cache ... [full pseudocode]

Expected output (from existing documentation):
  "Returns all active users for the specified tenant, using a 10-minute 
   cache to reduce database load. Returns an empty list if no active users 
   exist. Thread-safe for concurrent requests to the same tenant."
```

Dataset for level 2: repositories with C# XML documentation (`/// <summary>`) or JSDoc: pairs (function → documentation) are extracted automatically, and the function is run through the level 1 preprocessor.

Assumed size of the level 2 dataset: 500 MB – 2 GB of pairs (pseudocode, documentation). This is 50–200 times less than training on raw code.

**Comparison with the usual approach:**

| Parameter | Direct training on code | Pipeline 2 (two-level) |
|---|---|---|
| What the LLM sees | Raw C# / TypeScript | Structured pseudocode |
| Dataset size | 50–200 GB of code | 0.5–2 GB of pairs |
| Language dependence | Yes (C# and TS have to be learned separately) | No (the pseudocode is the same) |
| Verifiability | No | Yes (the preprocessor is deterministic) |
| Model size | 1–7B parameters | 100–500M parameters |

### Structure of the new code

```
ExperimentRunner/
└── DocumentationPipeline/
    ├── Level1Preprocessor/
    │   ├── AstToPseudocodeRules.cs     — rules for translating AST nodes into pseudocode
    │   ├── PseudocodeFormatter.cs      — formats the structured output
    │   └── TranslationVerifier.cs      — checks that the pseudocode covers all AST branches
    ├── DatasetBuilder/
    │   ├── DocCommentExtractor.cs      — extracts XML doc / JSDoc from repositories
    │   └── PseudocodDocPairBuilder.cs  — builds pairs (pseudocode, documentation)
    └── Level2Model/
        ├── DocModelTrainer.cs          — trains the LLM on pseudocode→documentation pairs
        └── DocModelInference.cs        — generates documentation for new pseudocode
```

---

## Pipeline 3 — Technical language: Narrow corpus + Compact model

### Main idea

Standard LLMs are trained on a mixture: web pages, books, code, forums, news. Technical vocabulary is a small part. The model knows the word "sort" in 50 different contexts: tidying up, cards, sorting data, social class, a bank payment.

For technical documentation we need a model in which the word "sort" means only sorting data, "tree" means only a data structure, "complexity" means only computational complexity.

Technically: a narrow corpus creates a model with very low entropy on the technical vocabulary: it predicts technical terms much more accurately.

### Corpus

Only these sources:

```
Technical books (open):
  - SICP (Structure and Interpretation of Computer Programs) — public domain
  - The Art of Computer Programming vol. 1-4 — out of copyright (old editions)
  - Algorithm Design Manual (Skiena) — fragments in open access
  - Clean Code, Clean Architecture (Robert Martin) — excerpts
  - Design Patterns (GoF) — excerpts

Papers and preprints:
  - arXiv CS (Computer Science) — the whole archive, open access
  - ACM DL open papers
  - ICML, NeurIPS, ICLR open proceedings

Specifications and RFCs:
  - All RFCs (IETF) — public domain
  - ECMA-262 (JavaScript spec)
  - C# Language Specification (open)
  - Python Language Reference

Technical documentation:
  - .NET API docs (MIT)
  - MDN Web Docs (CC BY-SA)
  - Linux kernel Documentation/ (GPL)
  - PostgreSQL documentation (PostgreSQL License)
```

Do not include: the general web, Reddit, Stack Overflow answers (too noisy), Wikipedia (too general).

Approximate corpus size: 10–30 GB of text. For comparison: GPT-3 was trained on ~570 GB. This is deliberately smaller.

### Specialised tokenizer

An ordinary BPE tokenizer learns from co-occurrence statistics and does not know that `O(n log n)` is a separate concept, that `HashMap` is two words, that `async/await` is a pair.

For the technical tokenizer:
- A preliminary vocabulary of technical terms (from technical Wikipedia articles + API documentation)
- Reserved merges: `O(n_log_n)` → one token, `async_await` → one token, `HashMap` → one token
- BPE on top of this for the rest of the vocabulary

As a result, technical concepts = one token → the model sees them as single atoms, not as sequences of characters.

Subproject used: 01 (BPE Tokenizer): extend it with a preliminary vocabulary.

### Compact domain model

Parameters: 50–200M (against 1–7B for general models). Why this works at such a small size:

1. Narrow domain = no need to store knowledge about cooking, history, sport
2. The technical corpus is more regular = less variability to memorise
3. Specialised tokenizer = technical concepts are already built in as atoms

Training: standard Language Modeling (next-token prediction) on the technical corpus. Use subprojects 03 (Transformer) and 04 (Training Loop) without changes.

### How it works together with pipeline 2

The output of pipeline 2 (documentation) is fed to the input of pipeline 3 as a prompt:

```
Pipeline 2 created:
  "Returns active users for the tenant from cache or database."

Pipeline 3 adds:
  "Returns active users for the tenant from cache or database. 
   Time complexity: O(1) for cache hit, O(n) for database query where n 
   is the number of active users. Thread-safe. Cache TTL: 10 minutes.
   See also: IUserRepository.FindAsync, ICache.SetAsync."
```

The pipeline 3 model adds:
- Computational complexity (O-notation)
- Thread safety annotations
- References to related APIs
- Technical warnings (throws, nullable return, etc.)

This is what a general LLM guesses, while the technical domain model knows it with high accuracy because of the specialised corpus.

### Structure of the new code

```
ExperimentRunner/
└── TechnicalLanguagePipeline/
    ├── CorpusBuilder/
    │   ├── ArxivCsDownloader.cs        — downloads papers from the arXiv CS section
    │   ├── RfcDownloader.cs            — all RFCs from IETF
    │   ├── OpenSourceDocExtractor.cs   — extracts documentation from open projects
    │   └── CorpusFilter.cs             — filters out non-technical texts
    ├── DomainTokenizer/
    │   ├── TechnicalVocabularyBuilder.cs — builds the preliminary vocabulary of technical terms
    │   └── DomainBpeTrainer.cs         — BPE with reserved technical merges
    ├── CompactModelTrainer/
    │   └── DomainModelTrainer.cs       — trains the 50–200M model
    └── DocAugmenter/
        ├── TechnicalAnnotator.cs       — adds complexity, thread-safety, see-also
        └── AugmentedDocMerger.cs       — combines the output of pipeline 2 and pipeline 3
```

---

## How the three pipelines work together

```
Request: "document this file"
         │
         ▼
┌─────────────────────────────────┐
│  Pipeline 1 — CODE              │
│  Roslyn → AST → Semantics        │
│  Compiler-RAG hybrid             │
└──────────────┬──────────────────┘
               │ structured AST + patterns
               ▼
┌─────────────────────────────────┐
│  Pipeline 2 — DOCUMENTATION      │
│  Level 1: AST → pseudocode       │
│  Level 2: pseudocode → text      │
└──────────────┬──────────────────┘
               │ draft documentation
               ▼
┌─────────────────────────────────┐
│  Pipeline 3 — TECHNICAL LANGUAGE│
│  Augmentation with technical     │
│  annotations + references        │
└──────────────┬──────────────────┘
               │
               ▼
          Final documentation
          accurate, verifiable,
          technically annotated
```

Pipeline 1 also supplies data for training pipeline 2 (pseudocode→documentation pairs from open repositories with XML-doc).

---

## Expected results and metrics

### Metrics for pipeline 1 (code)

| Metric | How to measure |
|---|---|
| Density of the training signal | perplexity of a submodel on a ≤5 GB micro-corpus vs a general model on 50 GB |
| Pattern detection accuracy | % of correctly detected patterns on the CodeSearchNet benchmark |
| Submodel dataset size | MB per conceptual family |
| Time to target loss | steps to loss < 2.0 for a submodel vs a general model |

### Metrics for pipeline 2 (documentation)

| Metric | How to measure |
|---|---|
| BLEU score | comparison with existing XML-doc on 10,000 CodeSearchNet functions |
| Factual accuracy | % of statements in the documentation confirmed by the AST (no invented parameters) |
| Language independence | the same BLEU for C# and Python functions that implement the same algorithm |
| Model size | parameters needed to reach the same BLEU as a 7B general model |

### Metrics for pipeline 3 (technical language)

| Metric | How to measure |
|---|---|
| Technical term accuracy | % of correctly used O-notation annotations |
| See-also relevance | precision@3 on the task of finding related APIs |
| Perplexity on tech text | on the arXiv CS test set |
| Size vs quality | how small the model can be made at the same accuracy |

---

## Order of implementation

**Step 1 — Pipeline 2, Level 1 (the most valuable first result)**

The AST→pseudocode preprocessor needs no training. It is pure rules on top of the already implemented Roslyn AST from subproject 13. It can be done in 1–2 weeks and immediately gives verifiable pseudocode.

**Step 2 — Pipeline 1, Stages 1–3**

Lexer, AST parser, semantic analysis: they use the existing Roslyn. Only PatternDetector and ConceptFamilyClassifier are new.

**Step 3 — Pipeline 3, Corpus + Tokenizer**

Download and filter the technical corpus. Extend the BPE tokenizer with a technical vocabulary. Train a compact model of 50–100M parameters.

**Step 4 — Pipeline 2, Level 2 + dataset**

Collect pairs (pseudocode, documentation) from open repositories. Train.

**Step 5 — Pipeline 1, Stages 4–5 (compiler-RAG hybrid)**

The hardest part is integrating the structural index with the existing HNSW. Implement it last.

---

## Subprojects of the Solution involved

| Subproject | Used in |
|---|---|
| 01 Tokenizer | P3: extension with a technical vocabulary |
| 03 Transformer | P1: submodels; P2: level 2 LLM; P3: compact model |
| 04 Training Loop | All three pipelines |
| 05 Embeddings | P1: semantic index of functions |
| 06 Vector Search (HNSW) | P1: semantic part of the hybrid index |
| 07 Graph Engine | P1: storing the AST as a graph; semantic graph |
| 08 Graph RAG | P1: hybrid retriever |
| 10 LoRA | P1: continued training of the submodels |
| 13 Code Optimizer | P1+P2: Roslyn AST, the basis of everything |
| 22 Agent Algorithms | P2: RulesFileParser for the translation rules |
| 28S–32S Semantic NLP | P1: conceptual families of tokens |

---

*Experimental plan X-02 v1.0 — three specialised pipelines: code, documentation, technical language. It does not concern XIIGen.*
