# P17: a full re-encoding preserved two old answers after a new BPE

The topic is the orchestration of work with code: first review or first change. The executor is `/root/sequential_experiment_executor`, assigned Astra 6 xhigh; the platform does not disclose the actual metadata of the model. The parent `/root` read the adapter and the consumer in a targeted way; this is not a full independent audit.

The execution is completed (`COMPLETED`), the training is valid for the memory of the order of actions (`VALID_FOR_NAMED_UNIT`), the benefit is confirmed for the preservation of two answers (`SUPPORTED_FOR_NAMED_METRIC`). Before the training there was no Unit, then a real `Train` acquired 8/8 training answers and gave 4/4 on close paraphrases.

Both arms restored one S0 and trained BPE on the same nine inputs. A deliberately kept the eight old vectors; B re-encoded all nine. The new lesson: `inspect change then implement code` → `review-first`, `[review, implement]`. The tokenizers A/B match; in B the coordinates u1/u2/u3/u5/u6 changed. Before the measurement of the preservation and after it there were no additional trainings. Only the evaluator receives the gold, after the actual answer.

| Indicator | Before the training | S0 / before both arms | A after | B after |
|---|---:|---:|---:|---:|
| Old TRAIN, the route and the whole order | No Unit | 8/8 | 6/8 | 8/8 |
| EXAM, the route and the whole order | No Unit | 4/4 | 4/4 | 4/4 |
| New u9 | Not assigned | Not measured | 1/1 | 1/1 |
| All assigned answers | 12 observations without a Unit | 12/12 | 11/13 | 13/13 |
| Refusals / invalid outputs | Not model answers | 0 / 0 | 0 / 0 | 0 / 0 |
| Growth of B relative to A / losses | — | — | — | u5,u6 / none |
| Retention of the old skill | — | 100% | 75% | 100% |

Below `R` means `review-first` and `[review, implement]`, `B` means `build-first` and `[implement, review]`. In the cells: the answer / the chosen ID / the rounded cosine. The cosine is not a probability of correctness.

| ID | Gold | S0 | A | B |
|---|---|---|---|---|
| u1 | R | R/u1/1 | R/u9/.8 | R/u1/1 |
| u2 | R | R/u2/1 | R/u9/1 | R/u2/1 |
| u3 | R | R/u3/1 | R/u3/.8 | R/u3/1 |
| u4 | R | R/u4/1 | R/u4/1 | R/u4/1 |
| u5 | B | B/u5/1 | **R/u9/.6, an error** | B/u5/1 |
| u6 | B | B/u6/1 | **R/u9/.6, an error** | B/u6/1 |
| u7 | B | B/u7/1 | B/u7/1 | B/u7/1 |
| u8 | B | B/u8/1 | B/u8/1 | B/u8/1 |
| e1 | R | R/u1/.8367 | R/u9/.5477 | R/u1/.7303 |
| e2 | R | R/u1/.8018 | R/u9/.7303 | R/u2/.7303 |
| e3 | B | B/u5/.6 | B/u7/.4 | B/u5/.6 |
| e4 | B | B/u5/.6 | B/u8/.5071 | B/u5/.6761 |
| u9 | R | Not measured | R/u9/1 | R/u2/1 |

| Real work | S0 | A | B | In all |
|---|---:|---:|---:|---:|
| New presentations of lessons | 8 | 1 | 1 | 10 |
| BPE fit / processed corpus rows | 1 / 8 | 1 / 9 | 1 / 9 | 3 / 26 |
| Initial building / rebuildings of the index | 1 / 0 | 0 / 1 | 0 / 1 | 1 / 2 |
| Actual index Add | 8 | 9 | 9 | 26 |
| Re-encodings during the training/rebuilding | 8 | 1 | 9 | 18 |
| An additional control without a refit | 8 Encode | 0 | 0 | 8 Encode; 0 query/fit |
| Native query / all Vectorize | 12 / 28 | 13 / 14 | 13 / 22 | 38 / 64 |
| Cold observations | 12 | — | — | 12; observations in all 50 |
| Restoration of S0 | — | 1 | 1 | 2 |

The control without a refit kept 8/8 vectors exactly. Both arms contain all u1–u9. The constant `review-first`: 4/8 of the old TRAIN, 5/9 after the addition and 2/4 EXAM; a constant refusal does not solve a single row. u9 matches u2 by the bag vector, therefore the right answer of B on u9 does not prove a separate semantic generalization.

| Resources and the boundary of the window | S0 | A | B |
|---|---:|---:|---:|
| Train as a whole, ms / CPU ms / allocated B | 297.7045 / 109.375 / 446888 | — | — |
| BPE refit, ms / CPU ms / allocated B | Inside Train | 2.0876 / 0 / 199888 | 2.0218 / 15.625 / 199888 |
| Encode + index rebuild, ms / CPU ms / allocated B | Inside Train | .9291 / 0 / 26944 | 1.114 / 15.625 / 66128 |
| Restore + refit + rebuild + saving, ms / CPU ms / allocated B | — | 89.9546 / 78.125 / 651392 | 57.5792 / 62.5 / 572504 |
| Query + JSONL writing, ms / CPU ms / allocated B | 38.6582 / 31.25 / 286400 | 17.8172 / 15.625 / 149416 | 11.6434 / 15.625 / 147984 |
| Heap before → after the training window, B | 1093920→1545264 | 2937864→3597144 | 3789832→4364336 |
| Working set before → after the training window, B | 30806016→33644544 | 36995072→38211584 | 38481920→39059456 |
| Accumulated process peak after the requests, B | 35880960 | 38473728 | 39243776 |
| Numeric vector payload, B | 2048 | 2304 | 2304 |
| Tokenizer / native index JSON / state JSON, B | 5773 / 1661 / 3570 | 5773 / 1875 / 3921 | 5773 / 1893 / 3933 |
| Neural layers/parameters/updates; GPU | Not applicable | Not applicable | Not applicable |
| Unit / actual depth / Flow | 1 / 1 / 0 | 1 / 1 / 0 | 1 / 1 / 0 |

The benefit of B: u5/u6 are preserved, +25 percentage points of the old TRAIN. The price of encode/rebuild: +39,184 B (+145.428%) of allocations and +.1849 ms (+19.901%) of time. The common window is cheaper by 12.111% of allocations, but the order S0→A→B is fixed, there are no repeats; a causal gain of speed/total memory is not established. CPU has a coarse resolution. The EXAM accuracy does not change; relative to S0 the cosine of e1/e2 fell in B too.

The transfer: **there is no new FIX, there are no automatic changes**: the current [native Train](../../../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs#L137) already retrains BPE and re-encodes the whole corpus. The experiment confirms the needed current contract and gives material for a future regression coverage. The price of allocations exceeds 5%, but the user's exception for an explicit logical loss of right answers does not allow the proven benefit of the preservation to be set to zero; the separate CPU exception does not apply to allocations. Native HNSW m8/64/32 is saved with the graph; its RNG is not pinned. For 8/9 nodes layer 0 is fully connected and ef>N, a tie is resolved by the insertion ID; this is a limited justification of the comparability of the search, not a check of large indexes. EXAM is close to TRAIN. 64d, k1, floor0 are unchanged; the manual preparation time is not measured.

One entry, build exit0 without warnings in 17.1571611 s; runtime PID27720 exit0 in 1.9962109 s; 19.3791061 s in all. There were no training failures, no repeats and no excess of the dose. While reading the raw data one PowerShell command had a syntax error before its execution; only the reading was corrected, the model was not called.

The raw evidence: [fixture](fixture.json), [cold](before.json), [S0](S0.outputs.jsonl), [A](A.outputs.jsonl), [B](B.outputs.jsonl), [metrics and resources](metrics.json), [control](no-refit-control.json), [finally counters](terminal-counters.json), [exit](exit.json), [build](build-1.receipt.json). The states: [S0](S0/state.json), [A](A/state.json), [B](B/state.json), next to them the native tokenizer/index. The implementation: [Program](../../Program.cs), [adapter](../../src/ExperimentStateAdapter.cs), [native diff](../../source/adapter.diff), [context and reading](../../execution-context.json).
