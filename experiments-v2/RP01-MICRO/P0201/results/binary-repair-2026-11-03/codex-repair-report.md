# P02: the restoration of the saved binary results

Exactly 27 files of P0201 are restored: 26 files of weights and one state of AdamW. Each file is read after the writing and matches byte for byte the exact original from Git LFS stated for the same path in the commit `e3b5ae9d72f9b320fa70d512cc1f342e248ec29f`. The full list of the paths, OIDs, sizes before/after and static checks is in [codex-evidence.json](codex-evidence.json).

The commit `187b54b8844a3cdce7d6c931afe0aa7dca67d9a0` saved damaged bytes. For all 27 files deleting a CR directly before an LF from the original gives the damaged version; 54 bytes are lost in total. The source of the program or of the process of the normalisation is **not established (UNKNOWN)**. The repair copies the original bytes entirely; an insertion of CR by a guess and a text processing were not applied.

The original scientific result does not change: both arms kept **2/4 → 2/4**, separately TRAIN **1/2 → 1/2** and EXAM **1/2 → 1/2**. T1 and E2 are right; T2 and E1 remained wrong. An acquisition of a new skill is not shown.

| Saved run | SFT | DPO | Updates in all |
|---|---:|---:|---:|
| attempt-0001 | 4 | 8 | 12 |
| optimizer-handoff-repair-2026-10-28 | 4 | 8 | 12 |
| identity-preserving-readback | 0 | 0 | 0 |
| The current binary repair | 0 | 0 | 0 |

So the previous expense is **12 + 12 = 24 updates** (8 SFT and 16 DPO). The creation of the common S0 is not attributed here anew. The initial run reset the DPO optimizer to step 0. The historical repair of the handoff preserved AdamW: A went through DPO 400→404, B went through SFT 400→404 and DPO 404→408 with a common unchanged reference S0. Its eight calls of the optimizer are confirmed by the saved DPO receipts/metrics and the transitions of the states; the delta of the weights by itself does not prove a data gradient or an acquired skill.

The later historical identity-only readback of the four states A400, B404, A404-final and B408-final imported the corrected RNG identities with zero changes of the step. This is not a repetition of the training and not a new measurement of the quality. The numerical answers were measured before this correction of the identity. The historical entry-exit of both stages contain exit 0; they are not passed off as checks performed now.

The fresh check is limited to the saved bytes. The static JavaScript parse is compared with the saved format `LlmModel.WriteKeyedCheckpoint` and `AdamWPortableState`. The originals and the restored files are read to the exact EOF: 26 checkpoints of 16 records each, the optimizer of 4 records with step 4. The sizes, the shapes, the uniqueness of the names and the finiteness of the float values are checked. Before the repair 26 files of weights were rejected with `nonfinite@39739`, the state of the optimizer with `payloadEOF@6872`.

**A native C# load, build, tests, Train/SFT/DPO, Forward/Backward, Generate and scoring were not performed now: 0 calls.** The static parse and the equality to the original are not a new native acceptance, a check of a live recipient/lease or a new scientific result.

Before the first writing a picture of the 848 existing files of P0201 was taken. The other 821 files are read again: the SHA-256 and the sizes matched, no existing files are added or deleted. The old raw data, reports, receipts, code, configuration and scientific inputs are kept. The new files of this repair are only `codex-repair-report.md` and `codex-evidence.json` in the current folder.

Git commands were used only for reading (exit 0). The adding to the index, the commit and the publication remain with the parent. The working HEAD at the entry into the repair: `3552bd170d0a82f89d7d4f1e5690d461b90423ba`.

The sources: [the original status](../attempt-0001/status.json), [the historical report](../optimizer-handoff-repair-2026-10-28/report.md), [metrics](../optimizer-handoff-repair-2026-10-28/metrics.json), [SFT steps](../optimizer-handoff-repair-2026-10-28/sft-steps.json), [identity status](../optimizer-handoff-repair-2026-10-28/identity-preserving-readback/status.json), [training exit](../optimizer-handoff-repair-2026-10-28/entry-exit.json), [identity exit](../optimizer-handoff-repair-2026-10-28/identity-preserving-readback/entry-exit.json).
