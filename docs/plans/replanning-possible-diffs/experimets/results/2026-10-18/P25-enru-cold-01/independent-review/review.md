# The independent check of P25.2 / D04: cold restore EN→RU

**REVIEW_ACCEPT_ENRU_COLD_RESTORE_WITH_LIMITS.** The real cold load restored the former observed behaviour: **24/24 answers and the full saved state matched**; the accuracy stayed **19/24**. New lessons, batches and neural updates: **0**. This is a confirmation of the restoration of memory on this panel; there is no gain of quality or new training.

Reviewer `/root/p86_independent_astra_review`, requested `gpt-6-astra/ultra`; a runtime attestation of the model is not available. Read: the full card P25, preregistration/report, harness/comparator, the sources of import and the checkpoint contracts, the raw outputs/state and receipts. The previous independent meaning analysis of P125 was used, without repeated training and without a new subject panel. One separate cold rerun is allowed by the parent in the current EXPERIMENT_EXECUTION; there are no nested agents.

## What was really restored

In [harness:35](../harness/Program.cs:35) the native `LoadCheckpointAsync` is called. [TranslationMachine.cs:629](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:629) reads the JSON from the disk, creates a **new** machine and calls `ImportCheckpoint`. [ImportCheckpoint:339](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:339) restores scalars/readiness/version, KNN, tokenizer, Executors, verifier, history and identities. [KNN import:345](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:345) clears the store and adds the saved triples through `AddPair`; [Executor import:515](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:515) restores the maps. There are no calls of `TrainOnExample` or `TrainStructuredBatchAsync` in this path. The historical eight identities and one batch are kept, and not executed again.

Then 24 queries go through the same ordinary `GetOrchestratorAsync().RunAsync` and `TranslationRoutingFlow`. The harness does not read TRAIN, gold or retained answers. At the reviewer rerun comparator/gold/retained copies were placed into the directory only after the end of the native process. The native writing is limited to the new `independent-review/rerun`; the original checkpoints were not overwritten.

A is the saved observations of P125 B_after, and not a trained process alive at the same time. Source is a bytewise copy of P125 B_trained: **8930 bytes**, SHA256 `125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c`. The same source and the same native DLL were used in the repetition.

## The own comparison

[The checking code](verify-evidence.cjs) compared the original JSON directly with the post-load/post-inference checkpoints and separately with three canonical JSON of each launch. Only the root `ExportedAtUtc` is excluded; the naming snake_case/camelCase is normalized with a check of key conflicts. The values, all fields and the order of the arrays are kept. Thus the typed canonicalization did not hide missed learned arrays in this snapshot.

The native canonical SHA256 in all cases is `8b03a483d5d32385fb22efdd164f633efc2ae92ca88813ac1f50a88f0c573305`. The independent JSON normalization gives a different but single hash `03bcb776c2cf59360c61696f87420e9a3807859668cb8a8d863be15d23dc1141`; this is another serialization format, not a divergence of the state.

Kept: 8 exact mappings, 16 phrase mappings, 24 shared-KNN triples, empty word/surface maps, 8 identities and 1 historical batch, version 0.1.1, readiness=true, internal accuracy=0 and TatoebaLoop=null. Import has a filter of word maps, but here these maps are empty; other snapshots are not covered by this result.

All 24 author and 24 reviewer outputs were compared with the former P125 B_after. All product fields were compared, including text, route, confidence, verdict, metrics, warnings, evidence and summary. Excluded: arm/phase, latency and the new `summaryId`, and its new value was checked by RunId. The new `allocatedBytes`, absent in P125, is treated as a cost, not an answer. Divergences: **0**. [The full own checks](independent-validation.json).

| Saved result | Author's cold | Reviewer's cold |
|---|---:|---:|
| Answer match | 24/24 | 24/24 |
| Strictly right | 19/24 | 19/24 |
| Accepted by the system | 22/24 | 22/24 |
| Exact / near / composition | 8/8, 3/3, 8/8 | 8/8, 3/3, 8/8 |
| Gains / losses | 0 / 0 | 0 / 0 |

After checking the full equality, the former independent meaning decisions of P125 were carried over: 19 right, two explicit errors (`cc01` prohibition→command, `cc04` question→command), one ambiguous link of objects (`cc03`, a strict failure), two abstentions. Keeping these errors does not count as a quality success. The private states of the other Executors are kept; the behaviour of other languages with the common KNN was not measured.

## Repetition, integrity and cost

One new native process **PID8728**, start `2026-10-18T15:31:21.2013489Z`, was launched by the parent Node PID15408. This is a different process from P125 PID14620 and the author's P25 PID4136. The child PID is confirmed by the launcher receipt and the native environment. Native/comparator exits **0/0**, wall **902.9774 / 166.2059 ms**; build was not performed. [Commands and exits](command-receipts.json), [isolation and environment](rerun-receipt.json), stdout/stderr are kept next to them.

Checked: eight source/PDB checksums, the DLL/PDB identity, 12 freeze hashes, 49 manifest hashes; 27 dependencies matching by assembly identity have the former hashes of P125. This is not a full PDB audit of all dependencies. During the reviewer launch **170 files of P125, 114 author files of P25 and 10 native source/build files** did not change; [the original hashes](immutable-files-before.json). The author's report is not changed, SHA256 `f48c6c649059eb90b79baf5b2f57e6def4810dcfa0600e7daad74055afa7c590`.

The author's load **97.9842 ms**, the reviewer's **75.9628 ms**. The time of one load is not a speed-up benchmark: the OS file cache was not flushed; the order/JIT/load were not equalized. Cold means a new process and owner. The author's process peak **56 147 968 bytes**, the reviewer's **54 407 168 bytes**. The author's sampled group maximum **65 241 088 bytes** is confirmed by the arithmetic of the samples; the full peak of the group/computer was not measured. The reviewer has no own descendant sampler, despite the common text `scope` in the harness cost. The Unit depth is not instrumented; 8 Units / 1 Flow and the depth 2 are facts from the code; there are no neural layers.

The wrong tokenizer/corpus-hash control was not launched: schema/importer does not contain such a content-hash identity contract. The external SHA guard is not a capability of the native API to refuse at a wrong tokenizer/corpus. Therefore the whole set of conditions of P25.2 is not declared closed. P25.3/.4, other snapshots/languages, a cold OS cache and long-term retention were not checked. No obstacles were found for the narrow conclusion about the restoration of this snapshot and its 24 answers.
