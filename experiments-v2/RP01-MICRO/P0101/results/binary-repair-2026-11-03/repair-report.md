# Q002: the restoration of the original binary artefacts

3 November 2026. Exactly 22 files of P01-PRIMARY-01 are restored: 20 files of weights and 2 files of AdamW. Each is read back and matches in all bytes, SHA-256 and size the original Git LFS object from the commit 776b68fed6becf4ac1c86043954166bde6ac6bd3. There is no new training, build or inference. The full list of the paths and identities before/after is in [evidence.json](evidence.json).

At the original HEAD 9fbb0df2cf749d2c430ca9cd4d6a9b9bff2f20eb these files contained damaged bytes published by the commit 187b54b8844a3cdce7d6c931afe0aa7dca67d9a0 ("local bin files"). For 22 of 22 an exact equality is proved: deleting each CR directly before an LF from the original gives the damaged file. 20 files of weights lost 2 bytes each, 2 of the optimizer 1 each; 42 bytes in all. The source of the program or pipeline that performed the transformation is NOT established. The historical commit and the damaged LFS objects are kept.

The check before the repair rejected all 22 files: the weights with nonfinite@39739, the optimizer with a missing byte in the last moments array. After the restoration a static parse reads 20 files of weights with 16 records each and 2 of the optimizer with 4 records each with step 402, all float values are finite, the exact EOF is reached. This is the executor's own parse of the binary format and not a start of the standard C# LoadCheckpoint/Restore. The native load is NOT checked in this work.

The 10 saved states of the two arms have steps 400…404; in each of the 8 transitions only 4 LoRA tensors of q/v change. All 12 base tensors are identical between the states and the arms. The 8 published successors match the corresponding saved weights and optimizer. Each rank's own S400 are restored exactly; reference/base, RNG, the receipts, the raw panels and the other 223 files of Q002 are preserved, as checked by the hashes.

The scientific result is not recomputed and not improved by this repair. The recovery of 28 October already completed 800 SFT and 8 DPO updates, terminal exit 0; this is a former additional expense on top of the 800 SFT of the first attempt. The remainder of the initial 4 DPO for each arm equals 0. Before the DPO T1 of both arms is qualified; the results TRAIN/EXAM differ between the ranks.

| Arm | T1 before→after | T2 before→after | E1 before→after | E2 before→after | Right | gained/lost |
|---|---|---|---|---|---|---|
| A, rank4 | +→+ right | +→+ wrong | −→− wrong | −→− right | 2/4→2/4 | 0/0 |
| B, rank8 | +→+ right | −→− right | *→* wrong | *→* wrong | 2/4→2/4 | 0/0 |

The old transfer_admission=NOT_GRANTED and the initial refusal of the admission are kept. The 8 historical StepVector are confirmed by the saved receipts/metrics together with the transitions of the states. The delta of the weights by itself does not prove a data gradient or an acquired skill. The equality 2/4 does not mean an acquisition of a skill, a superiority of rank8 or a gradient parity. The current operation added 0 model calls and 0 optimizer updates. The CPU/RAM and the time of the model were not measured anew; the old measurements are in the unchanged results/dpo-recovery-2026-10-28/metrics.json and report.md.

The obligatory agent/skill files, P01 entirely, the contracts 40/45/46/120 and the addressed 79/80 are read completely; the exact full/partial boundaries are listed in evidence.json. The primary check of the preservation of the other files had a double separator in the paths of the internal list; after a normalisation of the list 223 hashes are reconciled successfully. This is a mistake of the checking list and not an additional writing of files.

The changes of the executor are limited to the 22 restored binary files and these two new reports. The sources, the card, the index, experiments of others, the user prompt and the handover of the parent were not changed. The executor did not perform Git add/commit/push/merge. An independent check of the restored bytes and the publication remain with the parent.

claim_scope: an exact-byte restoration of 22 files of Q002.
evidence_scope: Git/LFS identities, a static parse, a full reading of the restored files and the hashes of 223 unchanged files.
count_claimed:22 restored files;2 new reports;0 new scientific runs;0 independent review passes.
independent_evidence_count:1 worker packet;0 independent post-repair reviews.
subagent_id_or_NONE:/root/experiment_q002.
downgrade_needed: the native C# restore and a new behaviour of the model were not checked; scientific success and a publication are not claimed.
