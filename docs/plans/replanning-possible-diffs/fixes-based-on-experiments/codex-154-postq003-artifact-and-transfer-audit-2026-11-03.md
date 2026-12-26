# 154. Audit after the restoration of Q002/Q003: artifacts, measurements and transfers

Date: 3 November 2026. Source slice of core: `7ce6b14ca7bb353ed5f57179f0561053496d36ae`; planning: `eabb34aa261521f442264b135ec474a652bb48a2`. This is an audit and an addressed documentary repair on Luba's order. No new training, inference, native Load or product changes were performed.

**Main conclusion:** the restoration of 49 files of Q002/Q003 is confirmed by the published identity of the original Git/LFS pointers, but it does not close the wider defect of saved states. Within RP01-MICRO another 3401 previously existing `.bin` files keep the Git version of change `187b54b`; 19 other paths address a concrete text of an unfinished merge conflict. Two published shared S1 do not match their own manifests. This requires a repair of the artifacts and of the conditions of their acceptance, not repeated training or declaring all old scientific results false.

[Addressed plan 155](codex-155-postq003-addressed-repair-plan-2026-11-03.md) · [coverage 156](codex-156-postq003-card-coverage-2026-11-03.md) · [contract 50](../experimets/codex-50-postq003-binary-and-historical-evidence-contract-2026-11-03.md) · [reproducible evidence](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-README.md).

## 1. What was checked and what changed in parallel

The full Git trees of **the delta of one commit in one subtree** were checked: `experiments-v2/RP01-MICRO`, parent `68f0ce4949958b6d560b1630626fdfcc2af8f0dc` → `187b54b8844a3cdce7d6c931afe0aa7dca67d9a0` → `7ce6b14c`. A full audit of each of the 131 scientific experiments or of all binary files of the repository is not claimed here. The saved panels P01/P02/P03 were fully recomputed; P127 was checked in a targeted way for completeness, for the identity of the published outputs and for the limits of the existing evidence. POST131 P126–P131 and the product remainders were reconciled with the current 149–153 and with the immutability of the corresponding sources.

During the work, core moved on to `c1f3c448881c7bcaf44e38d15631a5634143e6bf`, planning to `f0037a8981c0a2b04f57acf18696e339ed96573e`. Four new core commits and two planning commits were read. The last core commit updated the handover of Q004: the parent marks 4/131 sequential checks; the next one in order, Q005, is not yet assigned. This is its count of sequential execution, not the number of scientific acceptances of our audit. The new [153 on P115/P127](codex-153-p115-p127-transfer-boundaries-2026-11-03.md), the corrected registry and a separate [check report of P03](../../../../experiments-v2/RP01-MICRO/P0301/results/codex-review-2026-11-03/codex-report.md) were preserved. They are not a result of this session. In this delta there are no product edits and no changes of source raw or `.bin`; the binary classification stays applicable. P0301 has 13 files at the source slice; after the parallel commit two review files were added; no final checkpoint was added by them.

Four levels are separated: the existence of a recorded attempt; the preservation and availability of its artifacts; the measured result on a concrete panel; the acceptance of the ordinary product path. `RESULT_RECORDED`, a matching SHA or a green report of one level do not establish the others.

## 2. F154-01 — the scale of the change of binary files

Commit `187b54b` with the message `local bin files` changed 137 directories of RP01-MICRO. The full current trees of 123 of them are still equal to the trees of this commit. 288 recursive root snapshots were recomputed: 6309 tree checks with repetitions, **2282 unique Git tree SHAs**, mismatches 0. In addition, nine chain trees from the roots of three commits to RP01-MICRO were checked. This makes it possible to reproduce the whole list of paths instead of estimating the scale from the truncated GitHub compare.

| Category at `7ce6b14c` | Paths | Exact meaning |
|---|---:|---|
| Existing modified, current = `187b54b` | 3401 | The changed Git identity remained; the content of all LFS objects was not downloaded |
| Existing modified, current = original | 49 | 22 P0101 + 27 P0201 returned to the original pointer identity |
| Existing modified, current differs from both versions | 19 | All 19 investigated; see F154-02 |
| Added in `187b54b`, current the same | 33 | Original absent; cannot be qualified as corruption by comparison with a non-existent old version |
| **Total** | **3502** | **3469 modified + 33 added** |

Source: [full list](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-binary-path-inventory.json), [directory roots](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-changed-directory-roots.json). 146 different pointer bodies were checked by Git blob SHA1. They cover a targeted, not random, sample of 118 paths: all 49 restored, all 19 later changes, the two shared S1 and neighbouring saved states. For 118 comparisons original→187 the LFS OID changed; the decrease of the declared size was 2 bytes for 112 paths, 1 for 4, 3 for 2. This is not a statistical estimate of the other paths and not proof of a CR/LF conversion for each object.

**Consequence for the transfer:** a reusable donor must not be selected only by the old status of the card or by the presence of a file name. First the concrete consumed path is matched against the assigned original and the materialized bytes. A repair of all 3401 by the assumed rule «add CR» is inadmissible: restoration goes only from exact original objects with confirmed lineage. The other 33 added ones pass their own provenance check, without an invented original.

## 3. F154-02 — 19 paths address the text of a merge conflict instead of a checkpoint

For each path the text was independently assembled from two original LFS pointers: the LFS header, `<<<<<<< HEAD`, at187 OID/size, `=======`, original OID/size, `>>>>>>> e235f0971d6172f020822d42c61fe34a2819f9f8`, with LF and a final LF. Its length is **289 bytes**, and its SHA256 **exactly equals the published current LFS OID in all 19 cases**. This is a check of the content identity of concrete bytes, not a guess from the small size.

| Directory | Paths |
|---|---:|
| P6801 | 2 |
| P6901 | 4 |
| P7501 | 1 |
| P7601 | 1 |
| P7801 | 10 |
| P8101 | 1 |
| **Total / unique OIDs** | **19 / 10** |

Full text, paths, hashes and limits of the proof: [conflict-content-identity.json](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-conflict-content-identity.json). For example, P6801/A addresses `99eebd05c8efcef59377c289aa854dcbb608f90f46c3a1986cebca109c5cf5cf`,289; original: 320620 bytes. For the selected P68/P69/P78 histories the change is related to merge `7dfaeab72ca40e3045a11449167c2a5cceddd51a`; for P68 both parent pointers were read separately. The first appearance of each of the 19 paths across the whole commit history is not certified here.

**Limit:** backing objects from the LFS server were not downloaded in this session; their availability and native Load were not checked. It is confirmed that the current pointers define the content identity of the conflict text. An ordinary search for `<<<<<<<` in a tracked Git file can pass: outside lies a correct LFS pointer, and the conflict is in the addressed content.

**Repair condition:** for the 19 paths restore the exact original payload, check the real type/structure and EOF, source→staged pointer→published pointer→fresh materialized readback. A negative control uses a correct external LFS pointer that addresses the conflict text; it must refuse before the publication of a trained state. A known loss of bytes and a conflict are different causes, not one universal text replacement.

## 4. F154-03 — shared starts P11/P12 contradict their own manifests

| Donor / S1.weights.bin | Manifest/original SHA256 | Current LFS SHA256 | Bytes original→current |
|---|---|---|---:|
| p11-embedding-r29/v1 | `e5c01297f5fe4347005eb2bb2d93a70ac6b72a93e519a9e73c3694b32b010a37` | `9f66a3574bd96f979726488e5eea1d3cfb3e6ccffb819a853175589913d87722` | 320620→320618 |
| p12-warmup4-r29/v1 | `431c105e645f0a5f9d61a1376726ed302ca9dc5fe400413941d80f311aded637` | `a84fc96eeeba6051331de8cbc85cd0783000641502c1230b8943fa1c15613490` | 320620→320618 |

Sources: [P11 manifest](../../../../experiments-v2/RP01-MICRO/_shared-learned-starts/p11-embedding-r29/v1/manifest.json), [P12 manifest](../../../../experiments-v2/RP01-MICRO/_shared-learned-starts/p12-warmup4-r29/v1/manifest.json), pointer comparison. For P12 the bytes are taken from the original pointer: the manifest does not contain them. Mapping103 links these states to the executed checks `EmbeddingLearningReachabilityTests` / `WarmupFirstSupervisedUpdateTests`, owners 29-D3 / 29-W1.

The current fitness of precisely these two saved S1 requires restoration. The historical correction embedding/warmup does not automatically become wrong because of a later damage of the file. `S1.optimizer.bin` was not recognised as damaged by this sample. The common `h64-rms-row/v1/S0` was not changed by this commit; the claim «all shared starts are broken» is wrong. It is forbidden to re-point the manifest to the current damaged OID: that would legalise another donor instead of restoring the assigned one.

## 5. F154-04 — Q002 and Q003: preservation restored, scientific result unchanged

The current row of Q002 at the source pin still claimed `RESULT_RECORDED_PARTIAL;800SFT,DPO0/admission blocked`. This is the description of the first stage. The [dpo-recovery status](../../../../experiments-v2/RP01-MICRO/P0101/results/dpo-recovery-2026-10-28/status.json) records COMPLETED,800SFT+8DPO, transfer `NOT_GRANTED`. Eight receipts were recomputed: A/B×updates1…4, optimizer steps401…404, outcomeRETURNED, one completed optimizer call each. The known expense is the former 800SFT plus the new 800SFT+8DPO; `other_historical_attempt_cost` remains NOT_RECONCILED, and another attempt's preparation is not counted as free.

Q003/P0201 contains the original 4SFT+8DPO and repair4SFT+8DPO: **24 known updates**, of them 8SFT+16DPO. The later identity-only readback and binary repair added 0 updates. For the restoration of Q002, 22 original pointers were published, for Q003, 27. In this sample the decrease original→187 is 42+54=96 bytes. Proof of the exact payload bytes was published earlier by the executors of the repairs; in this audit 49/49 pointer identities were independently confirmed, not a new native readback.

A fresh computation of the correct sign directly from the four arithmetic prompts, followed by a comparison with Produced, confirms for each arm of P01 and P02 **2/4→2/4, gained0/lost0**. In P01 the different arms have a different distribution of TRAIN/EXAM, therefore the same 2/4 are not declared to be the same answers. In P02 TRAIN and EXAM are 1/2 each. The changes of margin/logits keep their particular meaning but do not turn into acquired correct answers or a superiority of one mode.

**Documentary repair:** the current row of Q002 now describes the completed recovery as RESULT_RECORDED, keeps the first partial stage and both prices, and keeps `NOT_GRANTED`. This is a reconciliation of already recorded facts, not a new experiment and not a scientific/product promotion. All 131 rows have a record of the result; history is not erased.

## 6. P03 / Q004: improvement of one loss, deterioration of the panel, incomplete state archive

The computation from the saved rows gives A2/4→2/4, B2/4→1/4; E2 was lost, new correct rows 0. For B/T1 the answer NLL decreases **1.3478641510009766→1.1172657012939453**, Δ−0.23059844970703125. The mean NLL of the whole panel increases by **0.10234785079956055**. The useful particular shift is kept next to the deterioration; it is not replaced by a general «failure» and is not passed off as a growth of overall accuracy.

The full published subtree of P0301 at 7ce contains 13 files; there are no final serialized weights/moments/RNG in it. `after.json` contains digests, step/counts and rows. `Program.cs` writes these observations, and a BinaryWriter over a MemoryStream is used for the digest; there is no explicit SaveCheckpoint of the final state. The values of the four moments cannot be restored from count=4. This is **FINAL_STATE_NOT_PUBLISHED_IN_P0301**, not a claim of the absence of any external archive. Finding the exact genuine archive is admissible; training a similar state anew and attributing it to the old attempt is forbidden.

The parallel report 579d already made important clarifications: training loss1.1465623 is the mean over 21 positions **before the update**, and answer NLL is another metric of the last position; only T1 was presented; a fresh AdamW0→1 deliberately did not load the saved moments. U+FFFD in the answers of B is text of the observation, not a known token ID. The equality of one loss does not prove the equality of all states, and delta896/896 does not prove the correctness of the derivatives. These corrections are accepted and propagated into the card; they are not attributed to the current audit as new discoveries.

The historical counters host:2optimizer/2training forward/1backward/16generation/16scoring; these are recorded counters, not a fresh native trace. The lower historical passport and the current check do not permit a repeat of PRIMARY.

## 7. F154-05/06 — two concrete gaps of the saved-verifier orders

### P131: InputRoot must end with `/evidence`

In 150§5.2, `results/attempt-0001/continuation-0001` was assigned. But `Run-Experiment.ps1` passes `evidenceRoot`, and `SavedEvidence.cs` reads `data/`, `source-proof.json`, `writer.json`, `reader.json`, `raw-writer.json` and `raw-reader.json` directly under InputRoot. The correct root: **`experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/evidence`**. 150, 49 and the experiment's own card were corrected. Attempt root, saved evidence input, the producer archive and the new output have separate values. This is a documentary error of the entry; the native verifier after the future implementation is not yet accepted.

### P127: immutability during the check does not prove the provenance of the package

Before the repair, the requirement «immutable historical bytes» was formulated, but no concrete external set of result hashes was assigned. `build-identity.json` describes source/DLL, and an identical input inventory before/after accepts a copy that was substituted already before the start. The new 153 publishes two metrics SHA256 and corrects their interpretation; this is a useful source, but the verifier itself does not yet bind all historical outputs to an external authority.

A concrete [trusted historical output manifest](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-p127-trusted-historical-output-manifest.json) was added: **all 15 published result files of both attempts** at 7ce, their Git blob SHA1, SHA256 and bytes. It is read from the pinned audit commit outside the changeable input_root; a hash from the checked package itself does not get the status of authority. When execution is assigned, the pin of the new audit commit must be recorded explicitly. The authenticity of the original report does not mean that all its conclusions are true: the errors found by 153 remain a separate correction.

Historic mode requires these original bytes, its own producer/verifier compatibility and the completeness of each attempt: 68 reads + 12 graphs. The synthetic validator fixture has a separate identity and mode and does not get into historical accepted runs. A change of route+steps+summary+local manifest under the former attempt must be rejected by an **external** digest. A positive synthetic C=B or a scientifically wrong B must remain a VALID procedure when consistent; the absence of a separate historical native-flow remains NOT_RECORDED. Adding the manifest does not retroactively create a second record of the native answer.

## 8. What remains in the product transfers

The full tree SHAs of `11.DPO`, `18.CapabilityTraining`, `27.TranslationDomain`, `Tests` are equal at b277→7ce; the later examined delta changes documents and the P03 review. Therefore the former remarks are not closed by new DOCS commits and are not counted as new findings of this audit.

| Existing owner | Remainder and criterion |
|---|---|
| transfer/Q01,135-R01-CONCURRENCY | `TryPublishVersionCAS` throws away the observed version; `DescribeLostUpdate` reads CurrentVersion later. The result of the same CAS is needed so that the conflict receipt names the real winner. In Evaluate, cancellation after `BeforeMeasuredAccuracyPublishBarrier` is not re-checked before publication; the Train branch is already corrected. Assigned deterministic race/cancellation tests are required; the old state/version stay unchanged on cancel |
| Q01/R17, candidate lifecycle | The Store API exists; a sufficient acceptance of the wiring into the assigned ordinary composition and of restoring the losing candidate by a new process remains open. This is not a claim of the absence of all connections in the project |
| R128-02 | The ledger belongs to the capability, the owner is optional, the public admitted constructor allows recipient=null. Keep 146: the real issuer/project→mutable recipient/generation and the common ownership history, including a new capability over an already occupied recipient. Identical checkpoint bytes do not mean one mutable object |
| R128-03 | The resolver selects the first row of one family, then compares SourceRowId: a lawful second ID of identical content gets a false early refusal. Select the declared ID among the independently matched trusted rows, then apply the roles and the separate Dev/Test policies; the forbidden overlap must reach its own refusal code |
| R117-04/P115 | The new 153 localised the loss of the null/empty Output before framing. Keep its producer and ordinary-reader tests; do not create a second cache |
| P126/P127/P128/P129/P131 saved checks | Keep the concrete owners 146/150/152 and the current prompts; the new 50 adds integrity roots/authority and does not replace the native finalizer/outer exit |

The old BOM/hash defect, corrected by b4af, is not reopened. Separate actually executed embedding/warmup corrections are not cancelled. The historical 16338 tests = 15615pass+628fail+95skip are not a fresh run; it is forbidden to subtract three assumed corrections and declare 625 current failures. The OR filter, the 14 P131 FQNs and the completeness of P127 were already clarified in 3552/152; here they are not passed off again as new defects.

## 9. Actions performed and the limit of acceptance

The current cards and their handed-over tasks were changed, not only a common report added. The exact matrix 156 links every edit to the found cause, to the positive/negative controls and to the remaining owner. The original scientific raw, source, checkpoints, data, gold, budgets and product code are preserved. The two queues are not merged; the existing transfer/Q01 does not replace the sequential check of experiments. The parallel report Q004 and the handover c1f3 are taken into account: Q005 is named next in order, still without assignment. This audit does not assign it automatically.

Fresh check: Python offline recomputation, Git tree/blob hashes, the full list of 3502, all 19 conflict identities, 49 restored pointers, 42 original files, the arithmetic gold/rows and the historical authority. An independent reviewer separately restored the results from the primary entries/bodies/rows. The [receipt](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-verification-result.json) and the [review](../../../../experiments-v2/_audits/postq003-2026-11-03/codex-independent-findings-review.md) contain the exact limits.

`dotnet` and `pwsh` are absent in this environment. C#/PowerShell build/discovery/tests, a new native Load and the actual availability of the LFS backing objects remain **UNRUN**. This does not block the completed documentary audit; the future implementation and its native acceptance cannot be called done. The current project skills on architecture, planning, review, prompt engineering, testing/QA/automation/debug and communication were applied within the recorded scope of reading; a full repeated re-reading for meaning of the whole multi-megabyte stack is not claimed.
