# P22.1: the continuation of a trained memory and the position of the RNG

Assignment: Q023 / P22-PRIMARY-01, 29.10.2026. The only entry: `Run-Experiment.ps1`; the result: `results/attempt-0001/report.md`.

One BPE320 fit on eight TRAIN texts U-OR, eight fixed 64d vectors. Setup presents u1–u4, then A continues the live memory, B restores the saved memory with the RNG, C restores it without the position of the RNG. Every arm adds u5–u8. In all 16 presentations of Add, two loads, 48 ordinary ExecuteAsync; there is no additional cold panel. New output mappings enter only with the corresponding Add.

The common adaptation of the native HNSW is an isolated `TensorCore.Randomness.SplitMix64Random`, seed 42. B restores `ConsumedCursor` arithmetically, without replay/draw. C is an explicitly modelled cold restart with cursor 0. This is not a bitwise reproduction of the native static System.Random. The snapshots B/C are written before the continuation of A.

The native sources KnnLogicalUnit/HnswIndex match between the card's snapshot `6e58d068db4de36b82afff49fd8a8f98eba8eb9c` and the entry HEAD `74f43d6a7debc62fcdc2d3cd0be74a47c5636594`. The copy of Knn keeps Vectorize/ExecuteAsync and the normal OperationResult; the full Train is replaced by the common boundary Prepare + ContinueAdd, since PRIMARY requires one frozen BPE and a gradual adding. The manifest is updated equally. HNSW Search, cosine, Add graph logic and the tie by insertion ID are kept. The differences of the copy: a capturable RNG, an optional field for saving the position, a record of the actually consumed draws and a read-only export of the graph.

The gold is unchanged and is read by the evaluator after the actual. EXAM does not enter BPE or the index. No seed sweeps, additional queries, product fixes or generic tests. The resources are recorded in the order warm → A → B → C; the panel window includes the evaluator and JSONL, therefore the times are not a causal estimate of a speed-up.

A full fresh reload of the mandatory instructions/skills/contracts and of the whole card was performed before the implementation. The historical multi-cycle programmes are not activated; the permission is the current sequential experimental programme of Luba.
