# P19: the original mutable object can rewrite a learned answer

**28.10.2026 · P19-PRIMARY-01 / Q020 · COMPLETED · VALID_FOR_NAMED_UNIT · SUPPORTED_FOR_NAMED_METRIC.**

A deep snapshot at the training preserved **three right answers** that the original variant lost after a change of the caller object: **u1, e1, e2**. Both arms first really mastered eight lessons and answered right on the whole panel. This is a preservation of an acquired skill and not an additional training of B.

In A the regular reference to `Output` remains; B at `Train` copies the DTO and the nested `List<string>`. Every lesson and every arm has independent objects. After the before-panel the caller changes only u1: `route="foreign"`, `steps[0]="delete"`. Then the same live learner answers again at once; restore/repair/Train are absent. The gold and the recorded actual are independent of the mutable objects; the before-snapshots stayed the former ones.

| Yardstick | Cold stage | A before → after | B before → after |
|---|---|---|---|
| TRAIN: route / steps / full answer | 8 `NO_TRAINED_UNIT` | 8/8 → 7/8, all three yardsticks | 8/8 → 8/8 |
| EXAM: route / steps / full answer | 4 `NO_TRAINED_UNIT` | 4/4 → 2/4, all three yardsticks | 4/4 → 4/4 |
| Full panel | 12 observations, 0 native queries | 12/12 → 9/12 | 12/12 → 12/12 |
| Refusals / API errors | No trained Unit | 0 → 0 | 0 → 0 |
| Loss relative to its own before | — | u1, e1, e2 | none |
| B against A after the intervention | — | gained: u1, e1, e2 | lost: none |

`R` = `review-first:[review,implement]`; `I` = `build-first:[implement,review]`; `F` = `foreign:[delete,implement]`. All the before-answers of both arms equal the gold. The neighbour IDs and the cosine did not change.

| ID | Split | Gold / before A,B | A after | B after | Found ID | Cosine |
|---|---|---|---|---|---|---|
| u1 | TRAIN | R | F | R | u1 | 1 |
| u2 | TRAIN | R | R | R | u2 | 1 |
| u3 | TRAIN | R | R | R | u3 | 1,0000001 |
| u4 | TRAIN | R | R | R | u4 | 1,0000001 |
| u5 | TRAIN | I | I | I | u5 | 1,0000001 |
| u6 | TRAIN | I | I | I | u6 | 1,0000001 |
| u7 | TRAIN | I | I | I | u7 | 1,0000001 |
| u8 | TRAIN | I | I | I | u8 | 1,0000001 |
| e1 | EXAM | R | F | R | u1 | 0,83665997 |
| e2 | EXAM | R | F | R | u1 | 0,8017838 |
| e3 | EXAM | I | I | I | u5 | 0,6 |
| e4 | EXAM | I | I | I | u5 | 0,6 |

The control of a constant R gives 4/8 TRAIN and 2/4 EXAM; a constant refusal gives zero. The String control confirms only alias/reassignment of an immutable string, without a third fit/query. EXAM are close paraphrases; a transfer to independent families was not checked. `Confidence` is a rounded clamped cosine and not a probability of correctness.

| Actual dose | Value |
|---|---|
| Real Train / new lessons | 2 completed / 16 (8 per arm) |
| BPE fit / corpus rows / index Add | 2 / 16 / 16 |
| ExecuteAsync / Search attempts / completed | 48 / 48 / 48 |
| Vectorize / snapshots of Output | 64 / 8 only B |
| Observations in all | 60 = 12 cold + 48 requests |
| Restore / Train after the mutation / additional queries | 0 / 0 / 0 |
| Architecture | 64d; BPE320 TRAIN-only; k1; floor0; native HNSW m8/efConstruction64/efSearch32; 1 Unit, depth1; without a neural network/GPU |

| Resource window | A wall, ms | B wall, ms | A → B CPU, ms | A → B allocated, bytes |
|---|---:|---:|---:|---:|
| Native Train | 183,487 | 1,8532 | 62,5 → 0 | 469248 → 257480 |
| Before-panel, including capture/JSONL | 161.4122 | 136.006 | 171.875 → 140.625 | 457488 → 223648 |
| After-panel, including capture/JSONL | 123.2955 | 134.264 | 140.625 → 234.375 | 223504 → 223536 |
| The sum of 12 ExecuteAsync after the mutation | 1.9115 | 2.1502 | 62.5 → 93.75 | 101128 → 101128 |

The observed price of B after the mutation: panel wall **+8.896%**, CPU **+66.667%**, allocations **+0.0143%**; the final RSS/accumulated peak **37203968 → 40382464 B (+8.543%)**. Heap **3011728 → 4101032 B** is accumulated by the common process. The order A→B is fixed, without repeats; the HNSW graphs are random. These windows do not prove a causal resource gain or the price of the copying. B creates eight additional DTO/List snapshots. The matrix of vectors is nominally 2048 B/arm; the tokenizer file is 5773 B/arm; graph JSON 1661/1658 B and trained-state JSON 3607/3606 B are separate serialized containers.

**The transfer:** the benefit of preserving the answers is confirmed; the user's exception for a logical error of preservation is applicable. The observed excesses over 5% are given above, "without deteriorations of the resources" is not proven. The product is not changed. B protects only from the original caller DTO/List: `ExecuteAsync` still gives out the saved object, a mutation of a received answer was not checked. Arbitrary nested types and a full immutability are not proven.

One launch: runtime **1.4722899 s**, PID **15696**, exit **0**; the build **8.297156 s**, PID **16996**, **0 warnings/errors**. There were no repeats and no failures. NEXT: **Q021/P20-PRIMARY-01**.

Proofs: [metrics](metrics.json), [dose and finally](terminal-counters.json), [cold stage](before.json), [fixture](fixture.json), [A before](A.before.outputs.jsonl), [A after](A.after.outputs.jsonl), [B before](B.before.outputs.jsonl), [B after](B.after.outputs.jsonl), [mutation A](A.mutation.json), [mutation B](B.mutation.json), [string control](string-control.json), [trained A](A-trained/state.json), [trained B](B-trained/state.json), [A after](A-after/state.json), [B after](B-after/state.json), [exit](exit.json), [build](build-1.stdout.log), [source delta](../../source/adapter.diff), [reload and limits](../../execution-context.json).
