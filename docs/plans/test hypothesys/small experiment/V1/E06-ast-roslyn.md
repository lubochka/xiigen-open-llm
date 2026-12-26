# E06 — Roslyn AST nodes vs flat BPE text
## Tokenization through the C# syntax tree instead of BPE
**Project:** llm-mvp-core · **This document does not concern XIIGen.**

---

## The hypothesis
BPE sees: ["public", " bool", " Validate", "(", "string", " token", ")"]
Roslyn sees: [MethodDeclaration, ReturnType, Identifier, ParameterList, Parameter]

AST tokens:
  - A vocabulary of ~40 types (against ~800 BPE per .cs file)
  - C# grammar is deterministic: MethodDeclaration is ALMOST ALWAYS followed by ParameterList
  - Transition matrix 40×40 = 1600 cells vs 800×800 = 640000

This is the most important experiment. If Markov on AST types is almost deterministic
(accuracy 80–95%), this proves that C# code has a deep structure
which BPE completely ignores.

Source: Aider repo-map + Roslyn AST from subprojects 13 and 23.

---

## Increasing load levels (Scale Ladder)

Every experiment goes through three levels. Moving on is allowed only if the previous one gave ≥5% improvement.

| Level | Name | Dataset | Run time | Instrument |
|---|---|---|---|---|
| Scale 0 | Markov-micro | 1 file (~1 000 tokens) | < 10 ms | Markov chain |
| Scale 1 | Markov-small | 1 subproject (~9 000 tokens) | < 100 ms | Markov chain |
| Scale 2 | Markov-medium | 5 subprojects (~45 000 tokens) | < 500 ms | Markov chain |
| Scale 3 | Probe-net | 1 subproject + probe network 2L×64d | < 3 min | Probe neural network |
| Scale 4 | Probe-medium | 5 subprojects + probe network | < 15 min | Probe neural network |
| Scale 5 | Full | The whole project + transformer | hours | Subprojects 03+04 |

**Stop rule:** if Scale N gave < 5% on all metrics, the experiment is marked ABANDON.
We do not launch the next level for nothing.

## Dataset tiers

```
Scale 0 (Markov-micro):   BpeTokenizer.cs                   ~1 000 tokens
Scale 1 (Markov-small):   01.Tokenizer/                     ~9 100 tokens
Scale 2 (Markov-medium):  01 + 02 + 05 + 07 + 09            ~30 000 tokens
Scale 3 (Probe-net):      01.Tokenizer + probe (2L, 64d)    ~9 100 tokens
Scale 4 (Probe-medium):   01+02+05+07+09 + probe             ~30 000 tokens
Scale 5 (Full):           whole project + transformer        ~141 000 tokens
```

---

## What changes

**Baseline (original):** BPE tokenization of .cs files. A vocabulary of ~800 unique tokens per file. Matrix of 640000 cells.

**Enhanced (improvement):** CSharpSyntaxTree.ParseText → node types as tokens. A vocabulary of ~40 SyntaxKind. Matrix of 1600 cells.

**Uses subprojects:** 01.Tokenizer, 13.CodeOptimizer (Roslyn), 23.OssEquivalents (RoslynCodeAnalyzer)

---

## Markov implementation (Scale 0–2)

```csharp
// E06: the most important one — AST nodes vs BPE text
// baseline:  standard BPE tokens
var bpeTokens = BpeTokenizer.EncodeToInts(File.ReadAllText(filePath));

// enhanced:  AST node types through Roslyn
// SyntaxKind.MethodDeclaration = 8651 → we normalize into 0..39
var syntaxTree = CSharpSyntaxTree.ParseText(File.ReadAllText(filePath));
var astTokens = syntaxTree.GetRoot().DescendantNodes()
    .Select(n => (int)n.Kind())   // SyntaxKind enum value
    .ToArray();

// Normalization: SyntaxKind values → 0..39
var uniqueKinds = astTokens.Distinct().OrderBy(x => x).ToList();
var kindToIndex = uniqueKinds.Select((k,i) => (k,i)).ToDictionary(x => x.k, x => x.i);
var normalizedAst = astTokens.Select(k => kindToIndex[k]).ToArray();

// Markov on normalizedAst → matrix ~40×40 = 1600 cells
// Markov on bpeTokens    → matrix ~800×800 = 640000 cells
```

---

## Notes for each level

**Scale 0:** BpeTokenizer.cs, one file: AST ~200 nodes (~40 types), BPE ~150 tokens (~800 unique). Matrix 1600 vs 640000.

**Scale 1:** 01.Tokenizer (9 files): AST of all files. Node types ~55 (more types on more files). Matrix ~3000 vs 640000.

**Scale 2:** 5 subprojects: ~70 AST types. Matrix ~5000 vs 640000. We compare accuracy.

**Scale 3:** Probe: embedding on SyntaxKind instead of BPE. Vocabulary 70 instead of 10000 → the embed table is 143 times smaller.

**Scale 4:** Probe on 5 subprojects: we confirm that the small AST vocabulary does not lose accuracy.

**Scale 5:** Full transformer: an AST transformer for code generation. Final test.

---

## Expected results at Scale 0

| Metric | Expected improvement |
|---|---|
| accuracy | +40 to +60% |
| time | +8 ms per file (Roslyn parse) |
| memory | -99.7% |
| cpu | -99% |
| disk | -99% |

---

## Alternative approach

Instead of SyntaxKind types use roles in the AST: "left side of an assignment", "if condition", "return value". Semantic roles vs structural types.

---

## Stop condition (ABANDON)

If AST accuracy < BPE accuracy, something is wrong with the node normalization. Check that SyntaxKind.Token nodes are filtered out.

---

## Output format: JSON + MD

Every run writes two files:

```
experiments/E06/
  RESULT-E06-scale{N}.json    ← machine-readable
  RESULT-E06-scale{N}.md      ← human-readable
```

### JSON template (filled in automatically)

```json
{
  "experiment_id": "E06",
  "scale": N,
  "dataset_tokens": 9100,
  "baseline": {
    "accuracy_pct": 34.2,
    "time_ms": 45,
    "memory_mb": 87,
    "cpu_ms": 120,
    "disk_kb": 0
  },
  "enhanced": {
    "accuracy_pct": 41.8,
    "time_ms": 48,
    "memory_mb": 12,
    "cpu_ms": 35,
    "disk_kb": 0
  },
  "delta": {
    "accuracy_pct": +22.2,
    "time_pct": -6.7,
    "memory_pct": +86.2,
    "cpu_pct": +70.8,
    "disk_pct": 0.0
  },
  "passed": true,
  "next_action": "PROMOTE_TO_SCALE_2",
  "notes": ""
}
```

### MD template

```markdown
# E06 scale {N} — [name]
**Dataset:** ~9 100 tokens | **Level:** Markov-small

| Metric | Baseline | Enhanced | Δ |
|---|---|---|---|
| Accuracy | 34.2% | 41.8% | **+22.2% ✅** |
| Time | 45 ms | 48 ms | -6.7% ✅ |
| Memory | 87 MB | 12 MB | **+86.2% ✅** |
| CPU | 120 ms | 35 ms | **+70.8% ✅** |
| Disk | 0 KB | 0 KB | 0% ✅ |

**Result: PASSED → PROMOTE_TO_SCALE_2**
```

---

## Related documents

- `EXPERIMENT-HARNESS-v2-MARKOV-PROXY.md` — Markov framework
- `EXPERIMENT-INDEX.md` — index of all six experiments
- `E06-ast-roslyn/RESULT-E06-scale*.json` — results of the runs

*E06 v1.0 — micro-experiments · LlmFromScratch.sln*