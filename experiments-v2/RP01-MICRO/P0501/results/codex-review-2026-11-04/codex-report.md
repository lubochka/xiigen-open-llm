# Q006: the saved results of P0501 and P05Q01: 4 November 2026

**30 original binary files** are restored: eight of P0501 and 22 of P05Q01. The commit 187b54b8844 deleted 60 CR bytes before LF; the program that performed the normalisation is unknown. Whole checked LFS objects are copied from 2f31dc31611/8649f0790f3. All 50 binaries match the originals; the 170 previous non-binary files are kept. A strict static parse confirmed the finite numbers and the exact EOF. **A native Load was not performed.** The restoration of the worker went into the joint commit fea11f1dcc0 of another author; root independently checked 50+170.

The historical receipts, events and states confirm the paid **8 DPO  + 400 SFT**. The preparation of the common donor of 400 SFT is a separate previous expense. The old report of P0501 also reports an unsuccessful preliminary numerical control; there is no separate receipt of its calls/costs. The corrections 79/r29 added 0 model calls; the eight controls of r29 are historical.

| Saved panel | Before → after | Acquired / lost |
|---|---:|---:|
| P0501 A and B: T1–T4, training | 0/4 → 0/4 | 0 / 0 |
| P0501 A and B: E1–E2, examination | 0/2 → 0/2 | 0 / 0 |
| P0501 A and B: R-T1/R-T2, full answer | 0/2 → 0/2 | 0 / 0 |
| P05Q01: T1–T4 and R-T1/R-T2, strict/semantic | 0/6 → 0/6 in all 21 panels | 0 / 0 |

ID/Kind/gold are compared independently; the correctness is recomputed from the raw files, in P05Q01 also from 126 token receipts. The eight-token reader of P0501 does not correspond to the previous one-character donor: R-T1 keeps the first "+", R-T2 wrongly outputs "+". P05Q01 used LF/EOS but after 400 SFT remained **UNQUALIFIED**; A/B and EXAM were not started.

The sum uses the response mask; the average divides the score and the derivative by the weight of the same positions. The DPO subtracts the reference contrast: a raw gap of the lengths by itself does not prove a defect. The fourth step loss refers to the state after the third update; the final panels are after the fourth. The nonzero difference of the shifts of the length axis 0.00016108155 is kept; the numerical error is not measured.

| Historical resource | P0501 | P05Q01 |
|---|---:|---:|
| Training F/B | 128/64, counters of the copy | 400/400, source-derived |
| Generation | 32 | 126; 1134 observed F |
| Wall, window metrics/status | 9.0432351/9.2901332 s | status 11.4210945 s; process 11.9314531 s |
| CPU / peak RAM | 4.53125 s / 80621568 bytes | CPU unknown / 65605632 bytes |
| Build | log 49.89 s | three processes 213.4052706 s; the last log 31.97 s |

1280 training tokens are the sum of the tensors without a repeated reference traversal; with it there are 2560 source-derived positions, including the padding. The 2856 of the panel do not cover all the autoregressive inputs. A causal speed-up is not established.

The deltas of the weights do not prove a data gradient or a skill. P0501 did not save the full final optimizer/RNG and token IDs/logits; P05Q01 saved 21 full states. Seven historical source hashes matched, the current Trainer/preparation differ. There is no check of the full gradient/transaction parity. The generic checker does not exclude a symmetrical loss of rows. **The training goal is OPEN, the transfer HOLD; new Train/Forward/Generate/Load/build/tests 0.**

The sources: [the exact paths, bytes, panels, resources and limits](codex-evidence.json); [P0501 raw](../attempt-0001/metrics.json), [the correction r29](../attempt-0001/audit-correction-r29/corrected-receipt.json), [P05Q01 terminal](../../../P05Q01/results/attempt-0001/status.json), [events](../../../P05Q01/results/attempt-0001/events.ndjson).
