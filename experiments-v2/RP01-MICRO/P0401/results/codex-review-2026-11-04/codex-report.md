# Q005 / P04: the restoration of the saved weights, 4 November 2026

Exactly eight checkpoints of the attempt attempt-0001 are restored with the exact LFS bytes of the commit 1fe55ce63c6. The commit 187b54b8844 deleted two CR before LF in each: offsets 36124/56972, the size 320620→320618. The normalising process is UNKNOWN. Readback: 8/8 equal the originals; the 22 previous non-binary files are unchanged.

A static parse of the originals: 16 records, finite numbers, the exact EOF; 12 frozen arrays equal S0, four LoRA are changed. The final payload hashes matched after.json. The damaged files are rejected at nonfinite@39739. This is a check of the bytes/the structure, a native Load was not performed.

The historical training is confirmed by the saved StepVector receipts, the counters and the transitions of the state together; a delta of the weights alone does not prove a data gradient or an acquired skill. Both models began with their own restored optimizer/RNG, step400; after it is step404. The common reference S0 is kept by the receipts. The actual decay=.01, there is no clipping.

| Row / Kind | Gold | A before→after | B before→after | Δ gold NLL A / B, % |
|---|---|---|---|---:|
| T1 / TRAIN | + | +→+ | +→+ | −0.02116 / −0.21573 |
| T2 / TRAIN | − | +→+ | +→+ | −0.01115 / +0.06993 |
| E1 / EXAM | + | −→− | −→− | +0.34459 / +0.37585 |
| E2 / EXAM | − | −→− | −→− | +0.09293 / +0.16110 |

In both arms 2/4→2/4, TRAIN and EXAM 1/2 each; 0 are acquired/lost. Five small NLL regressions make the old "there are no deteriorations" more precise. A benefit of B on the common gold panel is not shown; the cause "a small dose" is not established.

DecideHypothesis:863–880 compares incomparable shares of chosen>rejected: the rejected ones differ. The historical NOT_SUPPORTED_IN_VALID_COMPARISON is kept; the winner of the algorithm is not established. The native Accuracy means a positive margin relative to the reference and not the correctness of an answer. The last step margin A/B=0.00124623/0.00046982 refers to the state before update4; the final one=0.00185778/0.00071173. All three logP and the separate sides of the pairs are in the evidence.

The historical expense of one saved attempt: 8 StepVector/optimizer, 16 pairs, 64 Forward, 32 Backward, 16 Generate, 16 scoring; four S0 Loads and eight checkpoints. 704 is the host sum of the sides; 1408 training positions are derived from 64×22 and are not a separate counter; the panel is 672.

| Resource | Saved value |
|---|---:|
| Wall metrics / terminal | 12.3240691 / 12.398682 s |
| Training A / B | 2.0777146 / 1.8897313 s |
| CPU / peak RAM | 2.375 s / 68173824 bytes |
| Checkpoints after the restoration | 2564960 bytes |
| Build.log | 146.36 s; to what the "≈4.5 min" belongs is not established |

A causal speed-up is not proved. The full final optimizer/RNG, the logits and the generated token IDs are not saved. The control of identical strings did not reach the encoded-collision guard. The derivatives are not checked. New Train/Forward/Generate/Load/build/tests: 0; a product acceptance is not claimed. The owner of the clarification of DpoMetrics is already 77/M1–M2, without a duplicate.

The sources: [raw](../attempt-0001/metrics.json), [the steps](../attempt-0001/arms.json), [the source](../../Program.cs), [the exact paths/OID and the limits](codex-evidence.json); the historical source references are inside the evidence.
