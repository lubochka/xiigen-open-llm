# Q008 / P07: a check of the saved result, 4 November 2026

**ROOT_ACCEPTED_SAVED_EVIDENCE.** The parent accepted Q008 within the limits of the saved ASCII evidence: 8/131, 123 remain. The main result core 6d0b3cf1cb0b8b137e74e7810b42222b8a63e6dd is published; planning 2a3d528734e4d37132dd550571e810ebfafd60db is published. All 18 source files match Git 797dfb5702c; a restoration is not required. Four saved fingerprints of the product code matched the actual source 3c4c3c771e.

One historical BPE Train on "ab ab ab ab" created a vocabulary of 257 and the merge (97,98)→256. The joint encoding lost the pure target of the answer; the separate materialisation kept it. This is a result about the boundary of tokens and not about an improvement of the answers of the model. The empty initial vocabulary decoded into an empty string and is not a suitable donor.

| Row | Before: IDs A/B; pure targets | After A: IDs; targets | After B: IDs; targets |
|---|---|---|---|
| EXAM (a,b) | [97,98] / [97,98]; 1/1 | [256]; 0 | [97,98]; 1 |
| EXAM (a,c) | [97,99] / [97,99]; 1/1 | [97,99]; 1 | [97,99]; 1 |
| CONTROL (x,y) | Not measured | [120,121]; 1 | [120,121]; 1 |

The independent check used fixed strings, UTF8 bytes and a Base64 vocabulary. The positions of the answer are saved; the full masks are not saved. The mask of B [0,1] and the target (row0, ID98) are computed and not obtained by a new native call. The control xy used separate Encode, without CreateBatch.

The old proposal "add the missing protection Validate" is wrong: an exact check of the IDs/masks already existed then. Its owners are stated in plans82/83; a new transfer was not performed. The current BPE differs in the training API, the nullable EosToken and DecodeToBytes; Q008 does not read EosToken. The ASCII result does not prove RU/HE or multi-byte boundaries.

| Historical expense | Confirmation |
|---|---|
| 1 Train; 16 Encode | 13 direct records +3 by the source |
| 1 CreateBatch | Inside it another 1 Save(Stream), 1 Load(Stream); 3 logical saves in all |
| Successful build | MSBuild 28.51 s; external timer 31.301 s |
| Execution | External 3.078 s; internal 2.035 s; Train 0.015699 s |
| First unsuccessful build | 100.541 s, CS1503: only the old report; the raw log is absent |

CPU/RAM are not measured. The runner does not enforce the printed time limits. The old logs are kept.

The fresh saved ASCII checker: the original data exit0; one substitution of a position 1→0: OWNERSHIP/SCORED_RESPONSE_POSITIONS, exit2. These are two processes of checking data and not a native acceptance. New build/Train/Load/Encode/CreateBatch/Forward/Generate: 0. A repeated training is not required; the load of the state and plan83 remain UNRUN.

The sources: [evidence and commands](codex-evidence.json), [checker](codex-check-saved.mjs), [Program](../../Program.cs)214,309–355,559–633; [Validate](../../../../../11.DPO/Models/DpoExactPairMaterial.cs)120–137; [runner](../../Run-Experiment.ps1)90–128; [the old report](../attempt-0001/report.md)58,111.
