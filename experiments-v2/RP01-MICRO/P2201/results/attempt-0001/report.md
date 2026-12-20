# P22.1: the position of the RNG preserves the continuation of the graph, it does not change the accuracy here

29.10.2026. **The execution is completed; the reproducibility of the continuation is confirmed; there is no growth of the quality of B relative to C; the product transfer is HOLD.**

After a real adding of u5–u8 all the arms acquired the second route: `build-first / implement,review`. Before this the partial memory knew only `review-first / review,implement`. This is the common learning result of the new lessons and not an advantage of saving the RNG.

| Ordinary answer | Warm, 4 records | A: continuous | B: load of the RNG | C: cold restart |
|---|---:|---:|---:|---:|
| TRAIN, route and steps are right | 4/8 | 8/8 | 8/8 | 8/8 |
| EXAM, route and steps are right | 2/4 | 4/4 | 4/4 | 4/4 |
| Right ones in all | 6/12 | 12/12 | 12/12 | 12/12 |
| Refusals / API errors | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |

Every arm acquired **u5,u6,u7,u8,e3,e4**, there are no losses. Separately B↔C: acquired/gained **0**, lost **0**; route, steps and the chosen IDs match. [All actual/gold/ID/score](outputs.jsonl), [comparison](comparison.json). EXAM are close paraphrases of U-OR, not independent families of tasks. Native confidence is a rounded cosine and not a probability of correctness.

In the common experimental adaptation the existing **SplitMix64, seed 42** is used. Warm is saved at cursor 4 **before A**. B restores the seed and the exact `ConsumedCursor` arithmetically; C deliberately starts at cursor 0. Native `System.Random` is static and without a pinned seed: its bitwise equivalence and shared-stream coupling are not checked by this experiment.

| Continuation | A | B | C |
|---|---|---|---|
| Cursor before → after | 4 → 9 | 4 → 9 | 0 → 4 |
| Actual draws per 4 new Add | 5 | 5 | 4 |
| Level of u5 / of the others | 1 / 0 | 1 / 0 | 0 / 0 |
| Graph relative to A | reference | matched | differs |
| Directed edges of level 0 | 56 | 56 | 56 |

The mechanism is activated: B reproduced the stream and the graph of A, C did not. At N=8, m=8 and efSearch=32 level 0 is complete; the difference of the upper level did not change the answers. This is **a useful result of reproducibility**, without a measured gain of quality. [Warm](warm-index.json), [A](A-index.json), [B](B-index.json), [C](C-index.json).

The actual dose: **1 BPE fit / 8 TRAIN rows; 8 unique vectors; 16 Add presentations = 4 setup + 4A + 4B + 4C; 2 loads; 48 Execute/Search, all completed; 56 Vectorize = 8 of the preparation + 48 requests; 18 training draws, 0 replay draws; 0 cold observations.** The full Unit.Train was not called: the native Vectorize/Add/Execute are used through the common boundary of gradual training. Warm contains only four output mappings; the new ones enter at Add. The gold is read after the actual. [Counters](metrics.json), [sources and adaptations](../../README.md).

| Resource window | A | B | C |
|---|---:|---:|---:|
| Load: ms / allocations B | — | 35.9173 / 196256 | 2.3918 / 113736 |
| 4 continued Add: ms / allocations B | 0,6956 / 13048 | 0,1520 / 13208 | 0,1374 / 13040 |
| 12 requests with evaluator/JSONL: ms / allocations B | 6.6233 / 148248 | 6.0457 / 148248 | 4.1190 / 148248 |
| CPU load / Add / panel, ms | — / 0 / 15.625 | 46.875 / 15.625 / 0 | 0 / 15.625 / 15.625 |
| Cumulative peak working set after the panel, B | 38948864 | 40038400 | 40423424 |

The price B↔C: allocations of the load **+72.554%**, Add **+1.288%**; wall Add **+10.626%**, panel **+46.776%**. The excesses over 5% are shown and not hidden behind the CPU exception. The fixed order warm→A→B→C, the first JIT/load and the coarse CPU quantum do not allow the difference of time or allocations to be ascribed only to the RNG. Setup: 151.1466 ms / 436808 B. The warm index with the RNG is 884 B against the legacy 858 B (**+26 B**); the final indexes are B 1703 B/C 1700 B; the tokenizer 5773 B and the output-state 3475 B are of the same size. This is a JSON payload and not a measurement of the efficiency of a large index.

One entry: [build](build-1.receipt.json) exit 0, 0 warnings/errors; [runtime](exit.json) PID 25852, exit 0, **1.5637 s**, the whole entry 18.9414 s. There are no repeats and no repair after the launch. The card's source snapshot is `6e58d068…`; the actual [entry HEAD](head.txt) is `74f43d6a7debc62fcdc2d3cd0be74a47c5636594`; the corresponding native Knn/Hnsw files match between them.

The result: `VALID_LEARNING`, `CONTINUITY_SUPPORTED`, `NO_MEASURED_QUALITY_GAIN`, **HOLD for the transfer**. An increase of the corpus/a change of the seed were not performed; the result does not refute quality-dependent effects of the RNG on large graphs and does not prove the readiness of the product Save/Load. The next in the queue is Q024/P23; the P22 card itself and the product are unchanged.
