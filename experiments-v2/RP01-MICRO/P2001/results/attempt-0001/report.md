# P20: the protection of an edge did not change the reading of eight learned lessons

Domain: the orchestration of work with code. Executor: gpt-6-astra xhigh. A self-check of the sources and of the raw data is performed; an independent review of the whole experiment was not completed at the moment of this record.

The execution is completed (`COMPLETED`), the training is valid (`VALID_FOR_NAMED_UNIT`). The effect of the protection from pruning was not tested (`NOT_TESTED_FOR_PRUNING_EFFECT / HOLD`): the trigger was absent. The automatic row `NOT_SUPPORTED_IN_VALID_COMPARISON` in metrics is received only from gained=0 and is not a negative verdict on the hypothesis; [the corrected interpretation](interpretation.json) keeps the original raw.

[Passport](../../../../../docs/plans/replanning-possible-diffs/experimets/cards/P20-hnsw-reachability.md), [fixtures](fixture.json), [before](before.json), [metrics](metrics.json), [counters](terminal-counters.json), [exit](exit.json).

The original [KnnLogicalUnit.Train/ExecuteAsync](../../../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs#L137) trains BPE and writes the vectors/answers into HNSW. A keeps native pruning. B protects the bidirectional edge of level 0 to the nearest earlier reachable parent: [diff](../../source/hnsw.diff), [adapter](../../src/GraphEvidence.cs). The common adaptation of the RNG is a separate Random(42) for every arm; Search is not replaced by an exact scan. The gold is available to the evaluator only after the actual.

Two independent fits on 8 lessons each gave the same vectors and levels: all 0. Cold is an absence of a trained Unit and not 12 searches. There is no repeated training/restore. This is an acquisition of a memory and not a check of a restoration.

| Quality and work | Before the training | A after | B after |
|---|---:|---:|---:|
| TRAIN: route / steps / full answer | no Unit | 8/8 / 8/8 / 8/8 | 8/8 / 8/8 / 8/8 |
| EXAM: route / steps / full answer | no Unit | 4/4 / 4/4 / 4/4 | 4/4 / 4/4 / 4/4 |
| Cold observations / native queries | 12 / 0 | — | — |
| Train completed / lessons / BPE fits | 0 | 1 / 8 / 1 | 1 / 8 / 1 |
| BPE corpus rows / graph builds / Add | 0 | 8 / 1 / 8 | 8 / 1 / 8 |
| Execute / Search attempts / completions | 0 | 12 / 12 / 12 | 12 / 12 / 12 |
| Vectorize (training ones + query) | 0 | 8 + 12 | 8 + 12 |
| Exact scans / comparisons, separately | 0 | 12 / 96 | 12 / 96 |
| Choice of the parent: comparisons, separately | 0 | 0 | 28 |
| Recall@1 relative to exact | not applicable | 12/12 | 12/12 |
| Refusals / wrong answers | no Unit | 0 / 0 | 0 / 0 |
| Stored / reachable IDs | 0 | 8 / 8 | 8 / 8 |
| Level0 directed edges / degree of every node | 0 | 56 / 7 | 56 / 7 |
| Degree > m8 / > level0 cap16 | 0 | 0 / 0 | 0 / 0 |
| Reverse-prune decisions / actual deletions | 0 | 0 / 0 | 0 / 0 |
| Protected registrations / prevented deletions | 0 | 0 / 0 | 7 / 0 |
| Parent edges added outside the native choice | 0 | 0 | 0 |

In all 16 lessons,36 observations=12cold+24native,24oracle scans/192comparisons separately. Acquired are u1–u8/e1–e4 in both arms; B against A gained=[], lost=[]. Constant review-first:4/8 TRAIN,2/4 EXAM; constant refusal:0/12, without additional calls.

| ID | Gold: route; steps | A actual | B actual | A/B neighbour = exact ID | Cosine A=B |
|---|---|---|---|---|---:|
| u1 (TRAIN) | review-first; review→implement | review-first; review→implement | review-first; review→implement | u1 / u1 | 1 |
| u2 (TRAIN) | review-first; review→implement | review-first; review→implement | review-first; review→implement | u2 / u2 | 1 |
| u3 (TRAIN) | review-first; review→implement | review-first; review→implement | review-first; review→implement | u3 / u3 | 1.0000001 |
| u4 (TRAIN) | review-first; review→implement | review-first; review→implement | review-first; review→implement | u4 / u4 | 1.0000001 |
| u5 (TRAIN) | build-first; implement→review | build-first; implement→review | build-first; implement→review | u5 / u5 | 1.0000001 |
| u6 (TRAIN) | build-first; implement→review | build-first; implement→review | build-first; implement→review | u6 / u6 | 1.0000001 |
| u7 (TRAIN) | build-first; implement→review | build-first; implement→review | build-first; implement→review | u7 / u7 | 1.0000001 |
| u8 (TRAIN) | build-first; implement→review | build-first; implement→review | build-first; implement→review | u8 / u8 | 1.0000001 |
| e1 (EXAM) | review-first; review→implement | review-first; review→implement | review-first; review→implement | u1 / u1 | 0.83665997 |
| e2 (EXAM) | review-first; review→implement | review-first; review→implement | review-first; review→implement | u1 / u1 | 0.8017838 |
| e3 (EXAM) | build-first; implement→review | build-first; implement→review | build-first; implement→review | u5 / u5 | 0.6 |
| e4 (EXAM) | build-first; implement→review | build-first; implement→review | build-first; implement→review | u5 / u5 | 0.6 |

The direct answers: [A JSONL](A.outputs.jsonl), [B JSONL](B.outputs.jsonl). The cosine is a similarity and not a probability of correctness. EXAM are close paraphrases of one family.

| Resource and boundary | A | B | B−A |
|---|---:|---:|---:|
| Train wall / CPU, ms | 317.2242 / 109.375 | 9.9874 / 15.625 | −307.2368 / −93.75 |
| Train allocated, B | 445512 | 263632 | −181880 (−40.825%) |
| Train heap before→after, B | 1094216→1545240 | 3339280→3609648 | a shared live process |
| Train RSS before→after, B | 32247808→34844672 | 39129088→39444480 | a shared live process |
| Train cumulative peak, B | 34844672 | 39444480 | +4599808 |
| 12 Execute in all wall / CPU, ms | 14.5133 / 62.5 | 3.6741 / 140.625 | −10.8392 / +78.125 |
| 12 Execute allocated, B | 104616 | 104488 | −128 |
| 12 exact scans wall / CPU, ms | 7.7578 / 62.5 | 0.7412 / 125 | −7.0166 / +62.5 |
| 12 exact scans allocated, B | 7232 | 7104 | −128 |
| The panel with oracle/capture/JSONL wall / CPU, ms | 385.5612 / 453.125 | 371.9574 / 562.5 | −13.6038 / +109.375 (+24.138% CPU) |
| The panel allocated, B | 666560 | 335536 | −331024 (−49.662%) |
| The panel heap before→after, B | 2300672→2970736 | 3695168→4027280 | a shared live process |
| The panel RSS before→after, B | 36716544→38313984 | 39542784→40873984 | a shared live process |
| The panel cumulative peak, B | 38313984 | 40873984 | +2560000 (+6.682%) |
| Vector payload / tokenizer, B | 2048 / 5773 | 2048 / 5773 | 0 / 0 |
| Native graph JSON, B | 1658 | 1658 | 0 |
| Logical payload of protected pairs, B | 0 | 56 | +56; without the HashSet overhead |
| Graph evidence JSON / state JSON, B | 939 / 3695 | 1357 / 3693 | +418 / −2; the format of the evidence |

The observed decrease of the expenses is given, but the order is fixed A→B, without repeats/a warm-up: a causal resource gain of the protection is not established. The heap is not forcibly collected, the peak is accumulated; CPU is a coarse process counter. VRAM/neural layers/parameters are not applicable; one Unit of depth 1, Flow0, the configuration 64d/BPE320/k1/floor0/m8/64/32 is unchanged. The preparation effort is not measured separately.

The graph is a fully connected memory N8; all the learned records are present, reachable and chosen as exact. Seven registrations do not prove the prevention of a loss: the pruning was not activated. The result does not refute the original large/synthetic-m2 case and does not justify a new product FIX. The overall transfer is HOLD: a useful causal effect of B is not shown; the observed peak +6.682% exceeds 5%, the CPU exception does not cancel this memory excess.

The states: [A](A-trained/state.json), [B](B-trained/state.json), [graph A](A-after/graph-evidence.json), [graph B](B-after/graph-evidence.json). Native Save keeps the graph; protected metadata are separate, a restoration is not claimed.

One entry: build12.686503s, runtime2.3440978s, PID5428, exit0. [Build log](build-1.stdout.log):0errors,1warning CS8602 Program.cs:50. There are no execution errors/repeats; after terminal the sources were not changed and no rebuild was performed.

