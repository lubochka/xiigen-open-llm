# P01: the restoration of the memory of the optimizer and a real DPO

The missing moments were restored by separate 800 SFT updates (400 per rank), then 4 native DPO updates were performed in each. These are new 800, separately from the 800 in the saved attempt. The old results are kept. The weights of the restoration matched the old S400 numerically; optimizer400/RNG are restored from the recorded files. The DPO continued the step 400→404 with decay.01, without clipping, LR1e-5, beta.1.

| Arm | ID | Gold | Before DPO | After DPO | Change |
|---|---|---|---|---|---|
| A rank4 | T1 | `+` | `+` | `+` | without a change of the correctness |
| A rank4 | T2 | `-` | `+` | `+` | without a change of the correctness |
| A rank4 | E1 | `+` | `-` | `-` | without a change of the correctness |
| A rank4 | E2 | `-` | `-` | `-` | without a change of the correctness |
| B rank8 | T1 | `+` | `+` | `+` | without a change of the correctness |
| B rank8 | T2 | `-` | `-` | `-` | without a change of the correctness |
| B rank8 | E1 | `+` | `*` | `*` | without a change of the correctness |
| B rank8 | E2 | `-` | `*` | `*` | without a change of the correctness |

The full logP/margin and the times of the panel: before-A/B.json, after-A/B.json; the real StepVector timings and resources of each update: dpo-*.json; the price of the SFT: sft-A/B.json; all the moments, the RNG and the weights are saved. An independent review was not performed. The conclusion is limited to four rows and one run; a general transfer of the rule and an admission into the product are not established. CPU/allocated/elapsed are recorded separately; the VRAM is not measured.

| Indicator | Rank4 A | Rank8 B |
|---|---:|---:|
| New SFT / DPO updates | 400 / 4 | 400 / 4 |
| DPO elapsed_ms (the sum of the measured intervals) | 608.4166 | 432.3767 |
| DPO allocated_bytes (the sum of the measured intervals) | 54599632 | 55344056 |
| SFT elapsed_ms, including the saving of S400 | 3218.3107 | 2326.7132 |
| SFT allocated_bytes | 1095358736 | 1109757728 |

The whole new run: 880 model Forward, 832 Backward; 16 generations are already included in the 880. Of the 840 training Forward 800 SFT are counted structurally from the successful calls, 40 DPO are measured by the native counters (32 policy + 8 reference). The other 40 are 24 scoring and 16 generations. The total process: 9858.337 ms, the peak RSS67215360 bytes. The difference in time of one sequential A/B does not prove a speed-up of the algorithm.

In correctness, gained=0/lost=0 in both arms. An improvement of the gold margin: A T1 1.8612363→1.8677185; A T2 −0.19842625→−0.19067383; B T2 2.4267683→2.4696696. Deteriorations: A E1 −0.47885656→−0.48585534; B T1 1.9157182→1.9038544; B E1 −1.9450364→−1.9500644. The margin of E2 grew in both, but B goes on outputting the wrong `*`. The comparison of the ranks keeps B's loss of E2 relative to A; "rank8 without regressions" is wrong.
