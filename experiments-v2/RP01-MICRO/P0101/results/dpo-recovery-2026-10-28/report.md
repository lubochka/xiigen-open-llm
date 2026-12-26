# P01: the admission to DPO is restored; the correctness of the answers did not change

28.10.2026. The domain is the sign of an integer difference in C#. The executor `/root/p01_executor`, Astra xhigh. The independent check: `/root/p01_review`, [the packet and the corrections](independent-review.md).

The rank of LoRA sets the number of low-rank directions of a change of the q/v projections of the attention: A is 4, B is 8. The scale alpha/r = 2, dropout = 0, the base is frozen; the initial function is identical. The SFT teaches the next symbols on two ready tasks; the goal of the DPO is to prefer the indicated sign to the wrong one.

Because of the missing AdamW moments **new 800 SFT updates** are performed, 400 per rank, separately from the previous 800. The weights matched the old ones: 0 differences, the maximum difference 0 ([A](reproduction-A.json), [B](reproduction-B.json)). The full weights/optimizer/RNG are saved and restored. Through the live server admission **four `DpoTrainer.StepVector` per arm** are performed, optimizer 400→404. The reference is each arm's own frozen S400; LR = 1e−5, beta = 0.1, decay = 0.01, there is no clipping ([A](effective-A.json), [B](effective-B.json)).

## The answers before and after the DPO

`GenerateDetailed`: one token, temperature 0, topK 0, topP 1, EOS=null; without gold at the input. The panels of the states 400→404: [A before](before-A.json), [after](after-A.json), [B before](before-B.json), [after](after-B.json).

| ID / group | Full prompt | Gold | A before → after | B before → after |
|---|---|---|---|---|
| T1 / TRAIN | `C# result sign: 9-4 =` | `+` | `+` → `+` | `+` → `+` |
| T2 / TRAIN | `C# result sign: 4-9 =` | `-` | `+` → `+` | `-` → `-` |
| E1 / EXAM | `C# result sign: 8-3 =` | `+` | `-` → `-` | `*` → `*` |
| E2 / EXAM | `C# result sign: 3-8 =` | `-` | `-` → `-` | `*` → `*` |
| Right ones | Full panel | 4 | **2/4 → 2/4** | **2/4 → 2/4** |
| Acquired / lost | Comparison before/after | — | **0 / 0** | **0 / 0** |

Margin = logP(gold)−logP(other sign); its growth does not guarantee a growth of the probability of gold. In B/E2 the margin is positive, but the wrong `*` wins.

| Arm / ID | logP(gold) before → after | Margin before → after | Change of the margin |
|---|---|---|---|
| A / T1 | −1.3478642 → −1.3449564 | 1.8612363 → 1.8677185 | improvement |
| A / T2 | −2.428025 → −2.4297233 | −0.19842625 → −0.19067383 | improvement; logP(gold) got worse |
| A / E1 | −3.05016 → −3.0616229 | −0.47885656 → −0.48585534 | deterioration |
| A / E2 | −2.5475593 → −2.5516632 | 0.38618255 → 0.39344144 | improvement; logP(gold) got worse |
| B / T1 | −0.80274737 → −0.80600643 | 1.9157182 → 1.9038544 | deterioration |
| B / T2 | −0.7574302 → −0.7543301 | 2.4267683 → 2.4696696 | improvement |
| B / E1 | −5.339386 → −5.3422966 | −1.9450364 → −1.9500644 | deterioration |
| B / E2 | −3.6709864 → −3.668472 | 2.0681694 → 2.0723193 | improvement; the answer is wrong |

Loss/rewards `metrics.Step=401..404` refer to the inputs 400..403; the saved weights to the outputs 401..404 ([sidecar](reader-metadata.json)). There are no new measurements.

## The price and the evidence

| Indicator | A rank4 | B rank8 |
|---|---:|---:|
| New SFT / DPO updates | 400 / 4 | 400 / 4 |
| SFT next-token targets | 8400 | 8400 |
| SFT interval, ms | 3218.3107 | 2326.7132 |
| SFT CPU, ms | 3593,75 | 2796,875 |
| SFT allocated bytes | 1095358736 | 1109757728 |
| DPO intervals of the wrapper, sum ms | 608.4166 | 432.3767 |
| Native StepVector, sum ms | 587.9379 | 416.4862 |
| DPO CPU, sum ms | 484.375 | 687.5 |
| DPO allocated bytes | 54599632 | 55344056 |

The SFT includes the saving of S400; the DPO includes the native publication/reading of the counter and excludes the subsequent `SaveState`. Nested intervals are not added up. Allocated bytes are allocations and not RAM. The sources: [SFT A](sft-A.json), [B](sft-B.json), [metrics/DPO](metrics.json).

**880 Forward / 832 Backward**: SFT 800/800 and 16 generation Forward are a structural count of successful calls; DPO 32 policy+8 reference Forward/32 Backward are native counters; 24 scoring are a counter of calls. The generations are included in the 880. The Stopwatch of the runner from the initialisation to the metrics: **9858.337 ms**, without the build/start of the process; peak RSS **67215360 bytes**. A speed-up is not proved.

The performed [entry](../../Run-Experiment.ps1): `pwsh -NoProfile -File experiments-v2/RP01-MICRO/P0101/Run-Experiment.ps1`; session 66371, [run](run.log), [exit 0](entry-exit.json), [status](status.json). The full weights/optimizer/RNG: [S400 A](state-S400-arm-A/state.json), [B](state-S400-arm-B/state.json), [DPO4 A](state-DPO4-arm-A/state.json), [B](state-DPO4-arm-B/state.json).

## The result of the check

Three remarks of the reviewer are corrected: the guard before the error writer; a sidecar with the binding of the states; an understandable report. [The executed source](executed-source/RecoveryProgram.cs.txt) and [the previous report](report.generated-at-run.md) are kept. After the execution only the guard/comments of C# are changed; [target build](post-review-build.log) is exit 0. There was no repeated start of the DLL.

**The admission of the native DPO is corrected; the correctness is unchanged; the broad hypothesis/transfer is not confirmed.** A superiority of rank 8 on this panel is not shown: B is better on T2, worse on E2. The VRAM/full historical price are unknown. The global immutability of the product tree/identity of the DLL are not confirmed independently. There is no repeated independent review; raw/state/status/exit are kept.
