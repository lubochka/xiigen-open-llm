# P21: the check of the size preserved all 12 answers of the trained memory

Domain: the orchestration of work with code. Executor: gpt-6-astra xhigh, /root/sequential_experiment_executor. The parent /root checked the sources in a targeted way; the whole host is not independently checked.
execution_status: COMPLETED. learning_validity: VALID_FOR_NAMED_UNIT. hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the preservation of the answers at malformed ingress. A general rollback on exceptions is not tested.

One real Train trained BPE and HNSW on eight lessons. Before it there was no instance; after it TRAIN8/8, EXAM4/4. From one S0 independent readers were created. A accepted the truncated vector u1 with the ID bad; B checked the size before the mutation and refused. The first following requests were executed on the same live instances, without a restoration/repair. The gold is independent and is read only after the actual.

| Indicator | S0 / before the intervention | A after | B after |
|---|---:|---:|---:|
| Right TRAIN route / steps / full answer | 8/8 / 8/8 / 8/8 | 0/8 / 0/8 / 0/8 | 8/8 / 8/8 / 8/8 |
| Right EXAM route / steps / full answer | 4/4 / 4/4 / 4/4 | 0/4 / 0/4 / 0/4 | 4/4 / 4/4 / 4/4 |
| Errors of the ordinary API | 0/12 | 12/12 | 0/12 |
| Invalid Add attempts / completions | — | 1/1 | 1/0 |
| A correct rejection of bad before the mutation | — | 0/1 | 1/1 |
| Count / IDs | 8 / u1–u8 | 9 / u1–u8,bad | 8 / u1–u8 |
| Reachable nodes / edges of level0 | 8 / 56 | 9 / 72 | 8 / 56 |
| Entry / maxLevel | 5 / 1 | 5 / 1 | 5 / 1 |
| Native Save / equality of the state to the original | saved | successful / no | successful / yes |
| Vector payload, float32 bytes | 2048 | 2300 | 2048 |
| Native index JSON, bytes | 1661 | 1870 | 1661 |
| Tokenizer / output+config JSON, bytes | 5773 / 3569 | 5773 / 3569 | 5773 / 3569 |

All A actual=null, hits=[]: this is KNN_LOGICAL_UNIT_INFERENCE_FAILED from IndexOutOfRangeException and not a wrongly chosen route. The removed coordinate equals 0, however the further 64d Search reads the 63d candidate beyond its boundary.

R = review-first, steps=[review,implement]; I = build-first, steps=[implement,review]. "error" below means an absence of an answer.

| ID / split | Gold | S0 actual | A actual | B actual | S0/B selected ID |
|---|---|---|---|---|---|
| u1 TRAIN | R | R | error | R | u1 |
| u2 TRAIN | R | R | error | R | u2 |
| u3 TRAIN | R | R | error | R | u3 |
| u4 TRAIN | R | R | error | R | u4 |
| u5 TRAIN | I | I | error | I | u5 |
| u6 TRAIN | I | I | error | I | u6 |
| u7 TRAIN | I | I | error | I | u7 |
| u8 TRAIN | I | I | error | I | u8 |
| e1 EXAM | R | R | error | R | u1 |
| e2 EXAM | R | R | error | R | u1 |
| e3 EXAM | I | I | error | I | u5 |
| e4 EXAM | I | I | error | I | u5 |

Acquired are u1–u8/e1–e4; the loss of A from S0 is all 12, of B it is 0. B against A preserves 12 answers (+100 p.p.; a relative percentage at A=0 is not defined). A constant R: TRAIN4/8, EXAM2/4; a constant refusal 0/12. EXAM are close paraphrases, not a new family.

| Resource window | Shared training S0 | Restore A / B | Invalid Add A / B | Panel 12 A / B |
|---|---:|---:|---:|---:|
| Wall, ms | 183.7756 | 34.5014 / 1.8031 | 0.2706 / 1.0232 | 154.3553 / 146.7034 |
| CPU, ms | 62.5 | 31.25 / 0 | 0 / 0 | 156.25 / 187.5 |
| Allocated, bytes | 445632 | 211008 / 132184 | 5792 / 864 | 227016 / 242184 |
| Heap before→after A, bytes | 1126328→1569936 | 3134472→3351552 | 3359776→3368000 | 3507168→3732440 |
| Heap before→after B, bytes | shared | 3826184→3963360 | 3971584→3979808 | 3988032→4248712 |
| RSS before→after A, bytes | 30887936→34099200 | 37330944→38187008 | 38199296→38203392 | 38277120→38776832 |
| RSS before→after B, bytes | shared | 38916096→39055360 | 39063552→39075840 | 39088128→39927808 |
| Cumulative peak A / B, bytes | 34099200 | 38187008 / 39055360 | 38203392 / 39075840 | 38776832 / 39927808 |

Panel B: allocations+15168B (+6.681%), CPU+20%, peak+2.968%; Add wall+278.123%. The fixed S0→A→B and the different work error/success exclude a causal speedup; the panel includes the instrument/JSONL, the individual calls do not. CPU has a coarse resolution. The growth of allocations exceeds 5% and is not covered by the CPU exception. The benefit of preserving the right answers is recognized separately under the logical exception P1-L; there is no general admission as "without deteriorations".

Actually:1fit/8lessons/1BPE/8validAdd;2invalidAdd attempts,1completed;36Execute/Search attempts,24completed Search,12API failures;44Vectorize,2restores,12cold,48observations. Bad is not a ninth lesson. Build8.7677115s,0warnings/errors; runtime1.5443367s, exit0, PID23032; entry10.4233261s, session73310. There are no repeats and no added dose. One Unit, depth 1, Flow0;64d/BPE320/k1/floor0/HNSW8/64/32. Neural layers/parameters,VRAM are not applicable; the manual effort was not measured separately.

Native Random is not pinned; the same graph is restored and not the RNG. Search and the tie by insertion ID are kept. The condition of the input defect was activated, but A Add did NOT throw: the rollback of a failed Add is not measured. Native Vectorize creates 64d; bad is introduced by an experimental seam. The eight valid Add were performed without the guard: the acceptance of a new valid Add with the guard switched on, NaN/Inf/alias and a working restore of a corrupted state were not checked. Saveability does not prove operability. The candidate is a shape preflight in [HnswIndex.Add](../../../../../06.VectorSearch/HnswIndex.cs#L49); the product is not changed.

The evidence: [fixture](fixture.json), [cold](before.json), [S0](S0.arm.json), [A fault](A.invalid-add.json), [B fault](B.invalid-add.json), [A outputs](A.outputs.jsonl), [B outputs](B.outputs.jsonl), [metrics](metrics.json), [exact interpretation](interpretation.json), [terminal counters](terminal-counters.json), [exit](exit.json), [build](build-1.receipt.json), [native/copy diff](../../source/hnsw.diff), [provenance](../../source/provenance.json). The raw data and the executed code are saved.

