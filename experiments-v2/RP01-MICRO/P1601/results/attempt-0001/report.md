# P16: word pairs changed the distances, the right decisions stayed 12/12

The domain is the orchestration of work with code; the order review/implement (P16.1) is checked. The executor is `/root/sequential_experiment_executor`, Astra 6 xhigh was requested; separate runtime metadata of the model are not disclosed by the platform. The parent read the assigned sections of the runner; this is not a repeated experiment.

`execution_status=COMPLETED`, `learning_validity=VALID_FOR_NAMED_UNIT`. The hypothesis of an additional gain in route/steps: `NOT_SUPPORTED_IN_VALID_COMPARISON`. Both memories were really trained and exceeded the constant answer. A broad understanding of order is not proven.

The copy of [native Train/Vectorize/ExecuteAsync](../../source/KnnLogicalUnit.original.txt) builds BPE and a memory of 8 lessons, then returns the output of the nearest example. A keeps the bag vector. B adds neighbouring words through one StableHash per pair, with the weight 2 in the predicate half before the common L2. Both are assigned 64d, k1, floor0 and the native exact BruteForceIndex. For BPE 320 tokens were requested, 309 were actually trained. The gold is absent from the query and is used only after the actual. [Diff](../../source/adapter.diff), [runner](../../Program.cs), [fixture](fixture.json).

## Before and after a real training

| Indicator | Common cold before | A after | B after |
|---|---:|---:|---:|
| Trained instances / records of the memory | 0 / 0 | 1 / 8 | 1 / 8 |
| Right route **and** steps, TRAIN | no instance | 8/8 | 8/8 |
| Right route **and** steps, EXAM | no instance | 4/4 | 4/4 |
| Refusals / observations | 12/12 NO_TRAINED_UNIT | 0/12 | 0/12 |
| Real fit / presentations of lessons | 0 / 0 | 1 / 8 | 1 / 8 |
| Real ExecuteAsync/Search | 0 | 12 | 12 |
| Neural updates | not applicable | 0 | 0 |
| Levels Unit / Flow / executed depth | 0 / 0 / 0 | 1 / 0 / 1 | 1 / 0 / 1 |

The plan and the fact matched: 2 fit, 16 presentations, 12 cold observations and 24 real requests. The constant `review-first` with the steps review→implement: TRAIN4/8, EXAM2/4; a constant refusal: 0/12. Both arms acquired 12 answers relative to the absent memory; A→B gained0/lost0.

## Every answer received

Designations: **R** = `review-first`, the steps `review,implement`; **I** = `build-first`, the steps `implement,review`. The training confidence of both arms is 1; this is a similarity and not a calibrated probability.

| Row | Gold | A actual | B actual | A / B confidence |
|---|---|---|---|---|
| u1 | R | R | R | 1 / 1 |
| u2 | R | R | R | 1 / 1 |
| u3 | R | R | R | 1 / 1 |
| u4 | R | R | R | 1 / 1 |
| u5 | I | I | I | 1 / 1 |
| u6 | I | I | I | 1 / 1 |
| u7 | I | I | I | 1 / 1 |
| u8 | I | I | I | 1 / 1 |
| e1 | R | R | R | 0.8367 / 0.7223 |
| e2 | R | R | R | 0.8018 / 0.6599 |
| e3 | I | I | I | 0.6000 / 0.4457 |
| e4 | I | I | I | 0.6000 / 0.4052 |

## The change of the representation and the price

| Measurement | A | B | Meaning |
|---|---:|---:|---|
| Cosine of the opposite u1/u5 | 0.67612344 | 0.59470105 | Already distinguishable in A |
| Cosine of the opposite u2/u6 | 0.67612344 | 0.47031710 | The separation grew, the answers are the former ones |
| L2 u1/u5 | 0.8048312 | 0.90033215 | Geometry, not accuracy |
| L2 u2/u6 | 0.8048312 | 1.029255 | Geometry, not accuracy |
| Fit, external window, ms | 258.5686 | 5.8515 | One order A→B |
| Fit, native stopwatch, ms | 61.4357 | 5.8426 | A narrower window inside Train |
| Fit CPU, ms | 93.750 | 15.625 | A coarse resolution of a short measurement |
| Fit allocated, bytes | 429904 | 247720 | −182184; −42.3778% of the observed allocations |
| 12 queries + writing of JSONL, ms | 37.5013 | 8.3571 | Includes Append, not a pure retrieval latency |
| Queries + JSONL CPU, ms | 46.875 | 15.625 | The same window |
| Queries + JSONL allocated, bytes | 307976 | 124896 | The same window |
| The whole arm with the snapshots, ms | 377.2337 | 40.8986 | The saving is part of the price |
| The whole arm CPU, ms | 218.750 | 46.875 | The same window |
| The whole arm allocated, bytes | 1159264 | 442832 | The same window |
| Managed heap before/after fit, bytes | 1112888 / 1557944 | 2606520 / 2852216 | Without forced GC; not the retained heap of the model |
| Working set before/after fit, bytes | 30871552 / 33513472 | 36155392 / 36433920 | One common process |
| Cumulative peak after the arm, bytes | 35700736 | 36700160 | +999424; the peak includes the former work |
| Payload 8×64 float vectors, bytes | 2048 | 2048 | Without changes |
| Tokenizer artifact, bytes | 5773 | 5773 | Without changes |
| State JSON, bytes | 9345 | 9628 | +283 (+3.03%); includes the differing manifest metrics |
| Neural layers / VRAM | not applicable | not applicable | BPE and a trained memory, the GPU is not used |

The smaller observed allocations/time are kept as a resource result of this launch; the fixed order cold A→warm B does not establish a causal saving from the bigrams. The size of the JSON grew, the confidence of all four EXAM fell; the answers did not get worse. There are no additional repeats/warm-ups.

The control of spaces: 12/12 identical directed pairs; **only the added channel** was checked, without additional Encode/Search. The full whitespace invariance of the Unit was not checked. EXAM are close paraphrases of the same family. A pure collision of identical bag vectors was not reproduced: A already distinguishes both opposite pairs. The transfer into the product is **HOLD**: an additional practical benefit of the factor is not established here.

## The evidence and the limits

The build exit0:15.384406s, one CS8604 nullable warning,0errors; runtime exit0:1.6406412s, PID15488, start2026-10-28T16:40:31.4652140Z. The full entry17.2701647s; the inner stopwatch before the writing of metrics0.8896525s. The original handle55514 reached terminal; there were no repeats, runtime failures and repairs after the launch. The warning is kept, the source was not changed after the runtime.

[Raw metrics](metrics.json), [cold](before.json), [A outputs](A.outputs.jsonl), [B outputs](B.outputs.jsonl), [A state](A.state.json), [B state](B.state.json), [A tokenizer](A.tokenizer.json), [B tokenizer](B.tokenizer.json), [spaces](whitespace-control.json), [counters](terminal-counters.json), [exit](exit.json), [build receipt](build-1.receipt.json), [full build log](build-1.stdout.log), [rereading and tool binding](../../execution-context.json).

State is an experimental record of the actually trained vectors/id/output/config. The unsupported BruteForceIndex.Save was not called; the product restore was not checked. The preparatory read-only path errors and the refusal of context-mode are reflected separately; they did not spend the training budget. The card, the product and other experiments are not changed.
