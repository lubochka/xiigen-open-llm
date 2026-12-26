# EXPERIMENT-INDEX.md
## Six micro-experiments — index

| ID | Name | Method | Key metric | Plan file |
|---|---|---|---|---|
| E01 | Semantic token families vs flat BPE | K-Means clustering of tokens instead of ind... | accuracy | [E01-semantic-families.md](E01-semantic-families.md) |
| E02 | Shannon entropy and compression of the token stream | Zstandard compression vs plain uint16 shards... | accuracy | [E02-shannon-compression.md](E02-shannon-compression.md) |
| E03 | Local attention window vs full context | CSR sparse attention (40 positions) vs den... | accuracy | [E03-sparse-window.md](E03-sparse-window.md) |
| E04 | PMI initialization of weights vs random | PMI-SVD embedding init vs Xavier random... | accuracy | [E04-pmi-init.md](E04-pmi-init.md) |
| E05 | Hierarchical prediction vs flat softmax | Two-level Markov: first the cluster, t... | accuracy | [E05-hierarchical-prediction.md](E05-hierarchical-prediction.md) |
| E06 | Roslyn AST nodes vs flat BPE text | Tokenization through the syntax tree ... | accuracy | [E06-ast-roslyn.md](E06-ast-roslyn.md) |

## Launch order

Recommended order: E06 (AST, fast and telling) → E05 (hierarchy) → E01 (families) → E04 (PMI) → E03 (window) → E02 (compression)

## Promotion rule

Scale N → Scale N+1 only if: accuracy ≥ +5% OR (any 3 metrics ≥ +5% AND accuracy ≥ 0%).

## Related documents

- `EXPERIMENT-HARNESS-v2-MARKOV-PROXY.md` — technical details of the Markov level
- `RESEARCH-04-UNIFIED-PREDICTION-FRAMEWORK-v1.md` — theoretical justification
- `MICRO-EXPERIMENT-FRAMEWORK-v1.md` — common measurement framework
- `schema/experiment-result.schema.json` — JSON Schema for the results