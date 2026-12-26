# AST-SIB-CACHE-01: a cache of the neighbouring positions inside training: the state is the same, 93.6% fewer allocations on the wide tree

One thing was changed: inside `TrainFromSource` the position of a node among the children and the number of the children of the parent are counted once per parent and are kept in the cache of one call. The public `Extract(node, fileId)` and the path of a request are untouched: in arm B it still calls `siblings.IndexOf(node)` (Native/B.cs:58). What was actually trained was the real `StructuralKnnPredictor.TrainFromSource` from the pinned source `0b76ab9` (blob `b3aa5d37`): one training in each of four fresh processes, the memory of the model grew from 0 to 5122 pairs (the narrow profile) and to 4106 pairs (the wide one). The whole section of training was measured, the Roslyn parse, the traversal of the nodes, the extraction of the vectors, the writing `_training`, by the allocated bytes of the thread and `Stopwatch`. The other readings matched: the trained state is bitwise identical in both arms, all 16 answers after training matched, zero divergences.

## Results

| Reading | Narrow: A | Narrow: B | Wide: A | Wide: B |
|---|---:|---:|---:|---:|
| `train_allocated_bytes` | 2 990 888 | **2 593 904** | 35 788 384 | **2 302 072** |
| The difference of allocations | — | −396 984 (−13.3%) | — | −33 486 312 (−93.6%) |
| `train_elapsed_ms` | 64,89 | **46,87** | 238,62 | **28,57** |
| The difference of time | — | −18.02 ms | — | −210.05 ms |
| `training_calls` / `TrainingSize` | 1 / 0→5122 | 1 / 0→5122 | 1 / 0→4106 | 1 / 0→4106 |
| `trained_pairs_sha256` | `36671a3a…` | `36671a3a…` (matched) | `4040836d…` | `4040836d…` (matched) |
| `next_compact_id_accuracy` | 0 → 0,750 | 0 → 0,750 | 0 → 0,4375 | 0 → 0,4375 |
| `prediction_disagreements` | — | 0 | — | 0 |
| AST nodes of the input / max. width of a parent | 5123 / 128 | the same | 4107 / 1025 | the same |

The budget is kept: 4 trainings, 128 `Predict`, no warm-ups and repetitions. All six phases finished with the code 0 without timeouts (`process-status-*.json`).

## The gains and the deteriorations

The gain: fewer allocations with bitwise the same trained state, 93.6% on the wide tree and 13.3% on the narrow one. The mechanism is confirmed by the maximal width of a parent: 1025 children in the wide profile against 128 in the narrow one, and the saving grows together with it, as the quadratic analysis of the card predicts.

The deteriorations: not a single measured one. B holds two dictionaries for the time of one call; their cost is already included in the shown allocations.

Honestly about time: every arm is one cold process, and the first JIT falls inside the marked section. For the narrow profile the difference of 18 ms is comparable with this noise and is not presented as a stable acceleration. For the wide profile the difference of 210 ms (8.4 times) matches the deterministic saving of allocations (15.5 times) in direction and order, and arm A was performed last there, so the order does not explain it.

## The limits

The accuracy of the panel (0.750 and 0.4375) is the correctness of the compact codec on 16 requests and neither compilability nor semantic accuracy. The experiment measures `TrainFromSource`; an acceleration of `SemanticCompilerFacade.TrainStructuralKnn` is not claimed: a separate integration of the cache is needed. The conclusion is not transferred to non-C# domains.

The verdict: `SUCCESS` on the axis `train_allocated_bytes / C# AST` with a proven equivalence of the trained state.

The raw data: [arm A narrow](nA/metrics.json), [B narrow](nB/metrics.json), [A wide](wA/metrics.json), [B wide](wB/metrics.json), [the summary](comparison.json), [the only factor](source-ab.diff), [the passport](manifest.json).
