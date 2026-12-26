# Research-02 — Three tracks of specialised training
## Code-Compiler-RAG · Documentation Preprocessor · Tech-Language Model

**Project:** llm-mvp-core — Research-02
**Language:** C# / .NET 9
**This document does not concern XIIGen.**

---

## Why three separate tracks and not one general model

A general language model (GPT-2, LLaMA) learns from everything at once: fiction, news, code, documentation. This means that most of the model's capacity goes to knowledge that we do not need. Three specialised tracks are three small models, each ideal in its own niche.

An analogy from the compiler world: GCC is not one tool. It is a chain: preprocessor → syntactic analysis → semantic analysis → code generation. We build similar chains for three types of content.

---

## Track A — Code: a hybrid of a compiler, RAG and a language model

### Key idea

The compiler (Roslyn for C#) already **understands the structure of code perfectly**: types, scopes, calls, dependencies, control flow. A language model does not know this: it guesses the structure from text patterns. We use Roslyn as a precise structural analyser, and the language model learns only the semantics on top of this structure.

An analogy: the compiler knows that `validateToken()` returns `bool` and is called from three places. The language model sees only the text «validateToken». The hybrid combines both kinds of knowledge.

### Architecture: the syntax tree as the primary representation

```
Standard approach (what GPT-2, LLaMA do):
  Input code:      "public bool Validate(string token) { return token != null; }"
  Tokenization:    ["public", " bool", " Validate", "(", "string", " token", ")", ...]
  Training:        predict the next token in the sequence

Our approach (Track A):
  Input code:      "public bool Validate(string token) { return token != null; }"
  Roslyn parse:    Syntax tree (AST — Abstract Syntax Tree)
  ↓
  MethodDeclaration
    ├── ReturnType: bool
    ├── Name: Validate
    ├── Parameters: [(string, token)]
    └── Body:
          ReturnStatement
            └── BinaryExpression (!=)
                  ├── IdentifierName: token
                  └── NullLiteral
  ↓
  Tree nodes → training tokens (instead of text substrings)
  Tree edges → attention masks (the links between tokens are known in advance)
```

### Three levels of tokens for code

**Level 1 — Structural tokens (from the Roslyn AST):**
Each node of the tree = one token. The node type is encoded as a number.

```
MethodDeclaration  → token #1001
ReturnType         → token #1002
ParameterList      → token #1003
ReturnStatement    → token #1004
BinaryExpression   → token #1005
...
```

Vocabulary size: ~200 node types for C# (against 50000 for BPE). This is exactly the **small dataset**: a vocabulary 250 times smaller.

**Level 2 — Semantic tokens (from the Roslyn SemanticModel):**
What exactly the node means in the context of the program.

```
Identifier "token" → {
  type: string,
  scope: method_parameter,
  read: 1 time,
  written: 0 times,
  null_checked: yes
}
```

**Level 3 — Linked tokens (from GraphRAG):**
Which other parts of the code base are linked to this node.

```
Method Validate →  called from: [AuthService.Login, TokenMiddleware.Invoke]
                  similar methods: [VerifyToken, CheckToken, IsValidToken]
                  depends on: [string.IsNullOrEmpty, JwtDecoder.Decode]
```

### Attention mask from the tree

Standard transformer: every token «looks» at all previous tokens. This is O(n²) attention: expensive and not precise.

Our variant: a token «looks» only at:
- its parent in the tree (a direct link upwards)
- its children in the tree (a direct link downwards)
- its siblings (the same level of the tree)
- linked nodes from GraphRAG (calls, dependencies)

This reduces O(n²) to O(n × tree_depth): about O(n × 15) for typical C# code.

```
Ordinary attention for a file of 500 tokens:
  500 × 500 = 250 000 pairs

Tree attention for a file of 500 AST nodes:
  500 × 15  = 7 500 pairs (33 times fewer)
```

### Datasets for Track A

```
CodeSearchNet — MIT
https://github.com/github/CodeSearchNet
  2M functions: Python, Java, Go, PHP, Ruby, JavaScript
  Each function with a docstring → ideal for code+documentation

The Stack — Apache 2.0
https://huggingface.co/datasets/bigcode/the-stack
  C# subset: ~500K files
  We use only files that passed compilation (no syntax errors)

The Roslyn repository itself: MIT
https://github.com/dotnet/roslyn
  ~3M lines of well-structured C# code
  Real production code with tests
```

### Subprojects that are used:

```
Subproject 13 (CodeOptimizer) — Roslyn AST parsing of code → nodes and edges of the tree
Subproject 23 (OSSEquivalents/RoslynCodeAnalyzer) — call graph, CallGraphBuilder
Subproject 07 (GraphEngine) — storage of the dependency graph + PageRank
Subproject 08 (GraphRAG) — search for similar code fragments by vector
Subproject 06 (VectorSearch) — HNSW index for semantically similar functions
Subproject 29 (matrices — sparse) — sparse attention masks (CSR format)
Subproject 24 (LZ4 compression) — compression of AST serialisations
```

### Expected results of Track A

| Metric | Standard LLM on code | Track A (compiler hybrid) |
|---|---|---|
| Vocabulary size | 50 000 BPE tokens | 200 AST nodes + 5000 identifiers |
| Training dataset size | ~10 GB of code | ~800 MB of AST serialisations (LZ4) |
| Model parameters | 117M (GPT-2 small) | 12–25M (a small model) |
| Accuracy of predicting the next node | — | ~78–85% (structural accuracy) |
| Accuracy of type prediction | — | ~91–94% (Roslyn knows the type exactly) |
| Understanding of scope | ~60% | ~98% (Roslyn checks it explicitly) |
| Syntactically correct output | ~72% | ~99% (the tree is always correct) |
| Training steps to working quality | ~500K | ~50–80K (small vocabulary) |

---

## Track B — Documentation: a two-level preprocessor

### Key idea

Documentation is a translation of code into human language. We split this into two explicitly separated stages:

**Stage 1 (deterministic, without a language model):** Code → Normalised intermediate representation. Like TypeScript → JavaScript transpilation: precise, predictable, testable. The output is a structured «protocol» of what the code does, without the syntax of a programming language.

**Stage 2 (language model):** Intermediate representation → Human text. The model is trained to translate from the «protocol» into English, not from C# into English. This is simpler: the intermediate representation is standardised.

An analogy: a UN interpreter does not translate directly from Swahili into Finnish. First into French (lingua franca), then from French. The intermediate representation is our lingua franca.

### Stage 1 — Preprocessor of code into a structured protocol

Translation rules (deterministic, without ML):

```
Input C# code:
──────────────────────────────────────────────────────────────────
public async Task<AuthResult> LoginAsync(string email, string password)
{
    var user = await userRepository.FindByEmailAsync(email);
    if (user == null)
        return AuthResult.Failure("User not found");
    if (!passwordHasher.Verify(password, user.PasswordHash))
        return AuthResult.Failure("Invalid password");
    var token = jwtService.Generate(user);
    return AuthResult.Success(token);
}
──────────────────────────────────────────────────────────────────

Intermediate representation (Intermediate Representation):
──────────────────────────────────────────────────────────────────
FUNCTION: LoginAsync
  ASYNC: true
  INPUTS:
    - email: text
    - password: text (sensitive)
  OUTPUT: AuthResult (success/failure union)

  STEPS:
    1. LOOKUP user FROM storage BY email
    2. IF user NOT FOUND:
         RETURN failure("User not found")
    3. IF password DOES NOT MATCH user.stored_password:
         RETURN failure("Invalid password")
    4. CREATE token FROM user USING jwt_generator
    5. RETURN success(token)

  DEPENDENCIES: [userRepository, passwordHasher, jwtService]
  SIDE_EFFECTS: none (reads, does not write)
  ERROR_PATHS: [user_not_found, wrong_password]
──────────────────────────────────────────────────────────────────
```

This intermediate representation:
- Does not depend on the programming language (works for C#, Java, Python)
- Machine-readable (tests can be checked against it)
- Human-readable (a developer without knowledge of C# understands what the function does)
- Standardised (identical patterns give an identical representation)

### Preprocessor rules (the full set)

```
Rule 1: Each function → a FUNCTION block with INPUTS, OUTPUT, STEPS
Rule 2: Each for/foreach loop → ITERATE OVER [collection] DOING [body]
Rule 3: Each if/else → IF [condition]: [true_branch] ELSE: [false_branch]
Rule 4: Each await → WAIT FOR [async_operation]
Rule 5: Each new → CREATE [type] WITH [parameters]
Rule 6: Each throw → SIGNAL ERROR [error_type]: [message]
Rule 7: Each repository/service call → LOOKUP/SAVE/DELETE FROM [store]
Rule 8: String operations → COMBINE/SPLIT/SEARCH IN text
Rule 9: Mathematical operations → COMPUTE [formula]
Rule 10: Return → RETURN [type_success/failure]([значение])
```

Preprocessor implementation: Roslyn CSharpSyntaxWalker, a traversal of the AST that applies the rules. Deterministic, testable, without ML.

### Stage 2 — A small language model on the intermediate representation

The model is trained only to translate:
```
Input token:       LOOKUP user FROM storage BY email
Target text:       "Look up the user record in the database using their email address"

Input token:       IF user NOT FOUND: RETURN failure(...)
Target text:       "If no user is found with this email, return an authentication failure"
```

This is considerably simpler than training a model on raw C#:
- Vocabulary of the intermediate representation: ~150 keywords
- Training pairs: ~500K functions with docstrings (from CodeSearchNet)
- Model parameters: 8–15M (very small)

### Two-level storage graph of the documentation

```
GraphRAG for documentation:
  Node 1: Intermediate representation of the function LoginAsync
  Node 2: English docstring of LoginAsync
  Node 3: Test for LoginAsync
  Node 4: Intermediate representation of FindByEmailAsync
  ...
  Edges: «LoginAsync calls FindByEmailAsync» (from Roslyn CallGraph)
         «LoginAsync is described in» (IR → docstring)
         «LoginAsync is tested in» (function → test)
```

When documentation is needed for a new function:
1. Preprocessor → intermediate representation (fast, without a model)
2. GraphRAG → find three similar functions by the intermediate representation
3. Small LM → generate text with the context of similar docstrings

### Expected results of Track B

| Metric | Standard LLM | Track B |
|---|---|---|
| Training dataset size | 10 GB of code | 80 MB of intermediate representations |
| Model parameters | 117M | 8–15M |
| Docstring generation time | 1–3 s (full model) | 50–200 ms (small model) |
| Syntactic accuracy of the IR | — | 99% (deterministic parse) |
| Semantic accuracy of the documentation | ~65% (BLEU) | ~72–78% (fewer hallucinations) |
| Determinism of Stage 1 | — | 100% (rules, not a neural network) |
| Testability | hard | easy (the IR can be checked) |

---

## Track C — Language: the technical domain (English only)

### Key idea

A general language model is trained on everything. To complete technical documentation we need a model that deeply understands **technical English**: «the function returns a Task that resolves to an AuthResult», «implements the Repository pattern», «throws ArgumentNullException if input is null».

We load **only technical content** and get a small model that speaks like a technical writer, not like a fiction writer.

### What is part of the dataset (open sources only)

**Technical documentation:**
```
Microsoft Docs (CC BY 4.0) — docs.microsoft.com
  - .NET API documentation: ~500K articles
  - C# Language Spec: ~1000 pages

MSDN Documentation Archive — CC BY 4.0
  - Win32 API docs, a classic programming reference

MDN Web Docs (CC BY-SA 2.5) — developer.mozilla.org
  - JavaScript, CSS, HTML: ~50K articles
```

**Academic papers (algorithms and CS):**
```
ArXiv cs.* categories (open access)
  - cs.PL (Programming Languages): ~80K papers
  - cs.SE (Software Engineering): ~60K papers
  - cs.DS (Data Structures): ~40K papers
  Filter: English only, 2010–2024

ACM Digital Library (open papers)
  Only ACM Open Access: ~15K papers
```

**Books and textbooks (open):**
```
"Algorithms" by Dasgupta, Papadimitriou, Vazirani — open PDF
"Introduction to Algorithms" (MIT OpenCourseWare materials)
"The Art of Computer Programming" — no, closed licence
"Programming Language Pragmatics" — no
Project Gutenberg books with technical content — CC

"Clean Code" — no, closed licence
"Design Patterns" (Gang of Four) — no
But: all public summaries and annotations of books are allowed
```

**Technical blogs and RFCs:**
```
IETF RFCs (public domain)
  - RFC 7519 JWT, RFC 6749 OAuth2, RFC 7235 HTTP Auth
  - ~9000 RFC documents

Stack Overflow (CC BY-SA 4.0)
  - Only questions with a score > 10 and an accepted answer
  - Filter by tags: [c#] [algorithms] [data-structures] [design-patterns]
  - ~2M question-answer pairs
```

### Special processing for technical language

Technical English differs from ordinary English:
- High density of terms: «the idempotent operation returns a cached result»
- Structured sentences: «If X, then Y. Otherwise Z»
- Reference constructions: «As defined in Section 3.2», «See also: IDisposable»
- Conditional constructions: «throws when», «returns null if», «succeeds provided that»

Special tokenizer for Track C:

```
The standard BPE tokenizer splits:
  "ArgumentNullException" → ["Argument", "Null", "Exception"] (3 tokens)
  "async/await" → ["async", "/", "await"] (3 tokens)

Technical tokenizer of Track C:
  "ArgumentNullException" → 1 token (this is one concept)
  "async/await" → 1 token (this is one idiom)
  "returns null if" → 1 token (a fixed construction)
  "throws when" → 1 token
  "implements the X pattern" → a template token
```

This is implemented by extending subproject 01 (Tokenizer): we add a vocabulary of technical compound tokens (~5000 compound terms) before the standard BPE tokenization.

### How Track C completes the documentation (connection to Track B)

```
Pipeline for using Track B and Track C together:

Track B (Preprocessor):
  Code → Intermediate representation → Documentation draft

Track C (Language model):
  Draft + technical context → Final documentation

Concretely:
  1. Track B generates:
     "Authenticates user by email and password. Returns success with token or failure."

  2. Track C extends:
     "Authenticates a user by verifying their email address and password against stored
      credentials. On success, generates and returns a JWT Bearer token. Returns a failure
      result if the user is not found or if the password hash does not match.
      This method is asynchronous and follows the Repository pattern for user lookup.
      Throws ArgumentNullException if email or password is null."

  3. GraphRAG adds cross-references:
     "See also: LogoutAsync, RefreshTokenAsync, IUserRepository.FindByEmailAsync"
```

### Dataset and model size of Track C

```
Total volume of technical content:
  Microsoft Docs:     ~2 GB of text
  ArXiv cs.* papers: ~4 GB of text
  Stack Overflow:     ~3 GB of text
  IETF RFC:           ~500 MB of text
  Total:              ~9.5 GB (against 570 GB for Common Crawl)

After filtering (quality > threshold):
  About 3–4 GB of high-quality technical text

Target model parameters:
  Model: 25–45M parameters (GPT-2 small = 117M for comparison)
  Context window: 4096 tokens
  Technical vocabulary: 32 000 tokens (BPE + compound terms)
  Training steps: 100–200K
  Training time: 12–24 hours on CPU
```

### Expected results of Track C

| Metric | GPT-2 small (117M) | Track C (35M) |
|---|---|---|
| Technical BLEU on docstrings | ~0.28 | ~0.38–0.42 |
| Recognition of design patterns | ~45% | ~78% |
| Correct use of «throws/returns» | ~60% | ~88% |
| Hallucinations of method names | frequent | rare (knows the .NET API) |
| Model size | 460 MB | 140–180 MB |
| Inference time | 1–2 s | 200–400 ms |

---

## Comparison table of the three tracks

| Characteristic | Track A (Code) | Track B (Documentation) | Track C (Language) |
|---|---|---|---|
| Primary representation | Roslyn AST nodes | Intermediate protocol | Technical text |
| Vocabulary size | 200 + 5000 | 150 keywords | 32 000 |
| Dataset size (after compression) | ~800 MB | ~80 MB | ~3–4 GB |
| Model parameters | 12–25M | 8–15M | 25–45M |
| Deterministic part | Roslyn parse (100%) | Stage 1 preprocessor (100%) | none |
| Syntactically correct output | 99% (tree) | 99% (the IR is correct) | ~75% |
| Best dataset | CodeSearchNet + The Stack | CodeSearchNet (docstrings) | ArXiv + MS Docs + SO |
| Linked to subprojects | 07,08,13,23,24,29 | 07,08,13,24,32 | 01,06,08,24 |

---

## Integration chain: how the three tracks work together

```
DEVELOPER WRITES CODE
        │
        ▼
┌───────────────────────────────────────────────────────────────────┐
│  TRACK A — Code understanding                                     │
│                                                                   │
│  New function → Roslyn AST → Dependency graph                     │
│                              ↓                                    │
│                        GraphRAG search for similar functions      │
│                        «this function is similar to X, Y, Z»      │
└───────────────────────────┬───────────────────────────────────────┘
                            │  structural understanding
                            ▼
┌───────────────────────────────────────────────────────────────────┐
│  TRACK B — Documentation generation                               │
│                                                                   │
│  AST → Preprocessor → Intermediate representation                 │
│                       ↓                                           │
│                 Small LM → Documentation draft                    │
│                               «Authenticates user by...»          │
└───────────────────────────┬───────────────────────────────────────┘
                            │  draft
                            ▼
┌───────────────────────────────────────────────────────────────────┐
│  TRACK C — Language improvement                                   │
│                                                                   │
│  Draft + tech context → Language model → Final documentation      │
│                                             «Authenticates user   │
│                                             by verifying email    │
│                                             and password. Throws  │
│                                             ArgumentNullException  │
│                                             if...»                │
│                                                                   │
│  + Cross-references from GraphRAG                                 │
│  + Links to tests from Track A                                     │
└───────────────────────────────────────────────────────────────────┘
                            │
                            ▼
              FINISHED TECHNICAL DOCUMENTATION
```

---

## Testable hypotheses (with concrete numbers)

### Hypothesis A1: AST tokens converge faster than BPE
**Check:** Train both models for 50K steps. Compare perplexity on a test sample of code.
**Expectation:** Track A reaches perplexity 15 in ~40K steps, standard BPE in ~200K steps.
**Dataset:** 10K functions from The Stack (C#)

### Hypothesis A2: Tree attention needs 10–30× less memory
**Check:** Profiling of peak memory at batch=4, seq_len=512.
**Expectation:** Standard attention ~2.1 GB, tree attention ~200–400 MB.

### Hypothesis B1: The preprocessor correctly translates 95%+ of constructs
**Check:** Manual check of 500 random functions.
**Expectation:** 97%+ syntactically correct intermediate representations.

### Hypothesis B2: The two-level pipeline generates better docstrings
**Check:** BLEU score on 5000 functions from CodeSearchNet with reference docstrings.
**Expectation:** Track B: BLEU 0.39–0.43, standard LLM: BLEU 0.28–0.33.

### Hypothesis C1: The technical domain with 5× less data gives comparable quality
**Check:** Compare BLEU on technical text: model C (3 GB of data) vs GPT-2 small (40 GB).
**Expectation:** Model C is comparable to or better than GPT-2 on technical texts with a 13× smaller dataset.

---

## File structure of the project

```
Research-02/
├── TrackA-Code/
│   ├── AstTokenizer.cs             — Roslyn AST → sequence of tokens
│   ├── AstVocabulary.cs            — vocabulary of 200 node types + 5000 identifiers
│   ├── TreeAttentionMask.cs        — attention mask from the tree edges (CSR format)
│   ├── CallGraphEnricher.cs        — adds call edges from subproject 23
│   ├── AstCompressor.cs            — LZ4 compression of serialised ASTs
│   ├── CodeModelTrainer.cs         — training on AST tokens
│   └── TrackABenchmark.cs          — comparison with the BPE baseline
├── TrackB-Documentation/
│   ├── Stage1-Preprocessor/
│   │   ├── CodeToIRTranslator.cs   — deterministic translation of code into IR
│   │   ├── IRRules.cs              — 10 translation rules (each tested separately)
│   │   └── IRSerializer.cs         — serialisation of IR into a compact format
│   ├── Stage2-Language/
│   │   ├── IRToDocTrainer.cs       — training of a small LM: IR → English
│   │   └── DocGenerator.cs         — documentation generation through two stages
│   └── TrackBBenchmark.cs          — BLEU, ROUGE, human evaluation
├── TrackC-Language/
│   ├── TechTokenizer.cs            — BPE + compound technical terms
│   ├── TechCorpusBuilder.cs        — assembles the dataset from open sources
│   ├── TechModelTrainer.cs         — training on the technical domain
│   └── TrackCBenchmark.cs          — test on technical texts
├── Integration/
│   ├── ThreeTrackPipeline.cs       — A + B + C work together
│   └── IntegrationBenchmark.cs
└── Data/
    ├── download_codesearchnet.sh
    ├── download_arxiv_cs.sh
    ├── download_microsoft_docs.sh
    └── build_datasets.sh
```

---

## Order of implementation

| Step | What we do | Days | Depends on |
|---|---|---|---|
| 1 | AstTokenizer + AstVocabulary (Track A) | 5–6 | Subproject 13 (Roslyn) |
| 2 | TreeAttentionMask (Track A) | 3–4 | Subproject 29 matrices |
| 3 | Hypothesis A1: AST vs BPE (test) | 2 | Step 1-2 |
| 4 | IRRules + CodeToIRTranslator (Track B, Stage 1) | 6–8 | Subproject 13 |
| 5 | Hypothesis B1: preprocessor accuracy (test) | 1 | Step 4 |
| 6 | IRToDocTrainer + small LM (Track B, Stage 2) | 5–7 | Step 4 |
| 7 | TechTokenizer + TechCorpusBuilder (Track C) | 4–5 | Subproject 01 |
| 8 | TechModelTrainer (Track C) | 5–6 | Step 7 |
| 9 | Hypotheses B2 and C1 (tests) | 2–3 | Steps 6, 8 |
| 10 | Integration of the three tracks | 4–5 | Steps 3,6,8 |
| **Total** | | **37–47 days** | |

---

*Plan version 1.0 — Research-02, three tracks · does not concern XIIGen*
