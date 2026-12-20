# Xiigen experiments: a plain explanation, mathematics and navigation

**Start with [the plain explanation](SIMPLE-EXPLANATION.ru.md).** It shows at which place of the system the change was made, what this section usually does, which result is saved and which formula explains the mechanism.

This directory is prepared from the snapshots `llm_mvp_core@916c93cc96a674fd65d82b382c5277532fc5b717` and `xiigen-planning@d80d25515ba7e475a1cd9111d3f012e9b3805bee` as of 23 October 2026. The links to the evidence are pinned to these versions. No new training launches were made in this pass.

## A quick route by question

| What you want to understand | Where to go | Search keys |
|---|---|---|
| What is the difference between weights, attention and token probabilities? | [The map of the system](SIMPLE-EXPLANATION.ru.md#pipeline) | `attention softmax матрица` ("матрица" = matrix) |
| Why did one word start being translated differently? | [The context of the word book](SIMPLE-EXPLANATION.ru.md#context) | `book context T-TRAIN` |
| What exactly did KNN over parts of speech give? | [POS and the boundary by repeats](SIMPLE-EXPLANATION.ru.md#pos) | `E25 PQ01` |
| How did eight lessons give new combinations of translation? | [Passing and assembling parts](SIMPLE-EXPLANATION.ru.md#translation) | `P125 phrase_mappings ingress` |
| Why must training labels be corrected? | [AST, the method scope and labels](SIMPLE-EXPLANATION.ru.md#structure) | `MKSC NG01 label` |
| How are a route, a data set and a pattern chosen? | [Choice by features](SIMPLE-EXPLANATION.ru.md#selection) | `E18 E22 E23 E24 E40` |
| Why did what was already learned stop reaching the answer? | [Retention and reading of memory](SIMPLE-EXPLANATION.ru.md#memory) | `RETENTION IDENTITY KR01 KHE` |
| How can one lesson help another? | [Shared features and transfer](SIMPLE-EXPLANATION.ru.md#transfer) | `E48 перенос B03` ("перенос" = transfer) |
| Where is the real update of LoRA and DPO here? | [Weights, the optimizer and preferences](SIMPLE-EXPLANATION.ru.md#optimizer) | `MC01 AdamW LoRA DPO` |
| What changes in BPE? | [Counting and choosing merges](SIMPLE-EXPLANATION.ru.md#tokenization) | `BW01 BR01 tokenizer` |
| Why did it get cheaper with the same mathematics? | [Internal arithmetic](SIMPLE-EXPLANATION.ru.md#internals) | `GRADB AT01 RD01 SEXP01` |

## What is in the directory

| File | Purpose |
|---|---|
| [SIMPLE-EXPLANATION.ru.md](SIMPLE-EXPLANATION.ru.md) | The full explanation in plain language, with numbers, formulas and limitations |
| [BOOK-FORMULAS.md](BOOK-FORMULAS.md) | Ten mathematical supports with the exact sections and page numbers of the book |
| [EXPERIMENT-REGISTER.md](EXPERIMENT-REGISTER.md) | Short cards of results and candidates, including negative and partial ones |
| [SOURCE-INDEX.md](SOURCE-INDEX.md) | A map of the source folder and of the book, routes to the primary materials |
| [RETRIEVAL.md](RETRIEVAL.md) | Search, the format of the cards and an instruction for a future pass |
| [chunks.jsonl](chunks.jsonl) | Self-contained verifiable fragments for search and for connecting to a RAG |
| [sources.json](sources.json) | A catalogue of documents with paths, versions and availability marks |
| [query.py](query.py) | A working local search without installing libraries |
| [manifest.json](manifest.json) | The composition and the limits of the snapshot, the index schema |
| [REVIEW.md](REVIEW.md) | What is checked, which reservations are added and what was not checked |

## Try the search

From this directory:

```bash
python query.py "почему book зависит от контекста"
python query.py "AdamW история" --stage optimizer
python query.py "BPE" --outcome resource_gain
python query.py "E06" --json
python query.py "gradient" --sources
```

(The two sample queries mean "why book depends on context" and "AdamW history".) The search returns the explanation, the result, the limitation and the links together. This is a navigational RAG with ready lexical retrieval: it does not require a server, embeddings or a model. `chunks.jsonl` can be connected to another search; checking the primary source remains mandatory.

**How to read the numbers:** growth of accuracy, retention of an old answer and reduction of memory allocations are different results. The record `passed=true` does not replace the definition of the metric. The register keeps both the positive observations inside unsuccessful final launches and the limitations of positive panels.
