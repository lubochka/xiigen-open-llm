# P18: an explicit refusal on an incompatible dimension of the trained memory

Domain: the orchestration of work with code; the task is the route and the order of two actions. Executor: `/root/sequential_experiment_executor`, Astra 6 / xhigh were requested; the actual runtime metadata of the model are not disclosed. The parent read the guard and the order invalid→valid; there was no separate repeated launch by a reviewer.

`execution_status: COMPLETED`; `learning_validity: VALID_FOR_NAMED_UNIT`; `hypothesis_status: SUPPORTED_FOR_NAMED_METRIC`: an explicit diagnosis of a corrupted request.

## What was changed

The hypothesis: a check of the length before the search will detect an incompatible vector while keeping the answers of the trained memory. The real `KnnLogicalUnit.Train` trained BPE and HNSW on eight lessons. S0 is saved before the evaluation; two independent readers are restored from it. A uses the original search, B adds only the guard. The first request of every reader was u1 with the length 64→63; then on the same instance 12 ordinary requests were performed, without a restoration or a repair.

The actual consumer is [HNSW Search and its own cosine](../../../../../06.VectorSearch/HnswIndex.cs#L98) and not a direct call of `Distances`. The copy and the intervention: [guard](../../src/KnnLogicalUnit.cs#L233), [the order of the measurements](../../Program.cs#L121), [diff](../../source/adapter.diff).

## What it was checked on

The exact data are [fixture.json](fixture.json): TRAIN 8, EXAM 4; both routes are balanced. EXAM are close paraphrases, not independent families. The gold is read only after the actual. A constant review-first gives TRAIN 4/8, EXAM 2/4; a constant refusal gives 0 right answers.

| State / indicator | Before the training | S0 | A after invalid | B after invalid |
|---|---:|---:|---:|---:|
| TRAIN: the route and the order | No trained instance | 8/8 | 8/8 | 8/8 |
| EXAM: the route and the order | No trained instance | 4/4 | 4/4 | 4/4 |
| Refusals on valid | Not applicable | 0/12 | 0/12 | 0/12 |
| Losses of right answers of S0 | Not applicable | — | 0 | 0 |
| Saved tokenizer/index/output bytes | None | 11,008 | Without changes | Without changes |

| The corrupted request, separately from accuracy | A | B |
|---|---|---|
| Length | 64→63 | 64→63 |
| Answer | review-first [review, implement], u1, cosine 1 | QUERY_DIMENSION_MISMATCH, output is absent |
| Search attempts / completions | 1/1 | 0/0 |
| An explicit refusal before the search | 0/1 | 1/1 |

R = review-first [review, implement]; B = build-first [implement, review]. The value of the cosine is a similarity and not a probability of correctness.

| ID | Gold | S0 | A | B | Neighbour S0/A/B | Cosine S0/A/B |
|---|---|---|---|---|---|---:|
| u1 | R | R | R | R | u1 | 1 |
| u2 | R | R | R | R | u2 | 1 |
| u3 | R | R | R | R | u3 | 1 |
| u4 | R | R | R | R | u4 | 1 |
| u5 | B | B | B | B | u5 | 1 |
| u6 | B | B | B | B | u6 | 1 |
| u7 | B | B | B | B | u7 | 1 |
| u8 | B | B | B | B | u8 | 1 |
| e1 | R | R | R | R | u1 | 0.8367 |
| e2 | R | R | R | R | u1 | 0.8018 |
| e3 | B | B | B | B | u5 | 0.6 |
| e4 | B | B | B | B | u5 | 0.6 |

## The actual work and the price

| Counter | Assigned / performed |
|---|---|
| Train / lessons / BPE fit / corpus rows / Add | 1 / 8 / 1 / 8 / 8 |
| Cold observations | 12, without native retrieval |
| ExecuteAsync | 38 = 12 S0 + 13 A + 13 B |
| Search attempts / completions | 37 / 37 = 12 + 13 + 12 |
| B guard before Search | 1 |
| Vectorize / restore | 46 = 8 training ones + 38 query; 2 restore |
| Observations in all | 50 = 12 cold + 38 ExecuteAsync |
| Additional training / repeats / extra queries | 0 / 0 / 0 |
| Configuration before/after | 64d, BPE320 TRAIN-only, k1, floor0, HNSW m8/64/32 |
| Vector payload / index JSON / tokenizer / state JSON | 2048 / 1666 / 5773 / 3569 bytes, the same |
| Neural layers/parameters/optimizer/VRAM | Not applicable: KNN/BPE memory on the CPU |
| Unit count/depth; Flow levels | 1/1; 0, without a change |
| Preparation / effort | One experimental host; manual minutes were not measured |

| Resource, scope | A | B | Change |
|---|---:|---:|---|
| 12 valid: the sum of the wall times of the separate ExecuteAsync calls, ms | 2.651 | 2.735 | +3.169% |
| 12 valid: the sum of process CPU, ms | 46.875 | 78.125 | +31.25; discreteness/the instrument |
| 12 valid: allocated bytes | 107 848 | 107 848 | 0 |
| Invalid: wall, ms | 0.6338 | 0.2508 | −60.429%; different work |
| Invalid: CPU, ms | 0 | 0 | Below the resolution |
| Invalid: allocated bytes | 9120 | 6400 | −2720; the search is skipped |
| The whole valid panel with the instrument and JSONL: wall, ms | 138.8924 | 147.4295 | +6.147% |
| The same panel: CPU, ms | 140.625 | 156.25 | +15.625 |
| The same panel: allocated bytes | 256 728 | 256 768 | +40, +0.0156% |
| Heap without a forced GC, before→after, bytes | 3 202 296→3 462 104 | 3 716 024→3 978 168 | Snapshots, not the retained heap |
| RSS before→after the panel, bytes | 38 305 792→38 682 624 | 38 965 248→39 227 392 | A shared process |
| Accumulated peak of the process, bytes | 38 862 848 | 39 227 392 | +364 544 |
| Restore: wall / CPU, ms; allocations, bytes | 42.4409 / 31.25; 211 232 | 2.3888 / 0; 132 408 | A fixed order |

The common Train: 249.3119 ms wall, 93.75 ms CPU, 447 112 allocated bytes; heap 1 093 688→1 561 664, RSS 30 998 528→34 185 216 bytes. [Build](build-1.receipt.json): 16.5857481 s, 0 errors/warnings. [Runtime](exit.json): 2.0447489 s, exit 0; entry 18.8023206 s. There are no runtime errors and no repeats.

## Gains, losses and the boundary of the transfer

The shape diagnosis improved 0/1→1/1; this is a useful result. 12 answers were acquired after Train; between A/B gained/lost = 0/0. The removed coordinate equals zero: this input did not show distortions of the norm or of the answer. The ordinary native vectorizer always creates 64d; a defect of the ordinary text route is not proven. A change of BPE at an unchanged length is not detected by this guard.

The order S0→A→B without repeats limits causal conclusions about the resources. The individual wall/allocations exclude evaluator/JSONL; CPU includes the maintenance of the instrument, the step of the counter is 15.625 ms. The growth of the full window +6.147% is shown next to it; there is no automatic admission as "without deteriorations >5%". The candidate is a guard before Search; the logical diagnosis is considered separately under the user's exception, the product transfer remains a separate decision. The product was not changed.

The raw evidence: [metrics](metrics.json), [terminal counters](terminal-counters.json), [cold](before.json), [S0](S0.arm.json), [A](A.arm.json), [B](B.arm.json), [invalid A](A.invalid.json), [invalid B](B.invalid.json), [context and reading](../../execution-context.json).
