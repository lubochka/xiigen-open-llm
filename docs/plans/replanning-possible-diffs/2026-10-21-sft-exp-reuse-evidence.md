# SFT-EXP-REUSE-01: the primary evidence and the closed document recipe

21 October 2026. Worker `/root/rp01_primary_evidence`, one researcher, without nested delegation. **READ_ONLY_RESEARCH + the allowed Markdown/JSON.** Runtime, build/test/inference/Train/Encode/checkpoint load, the creation of a host, a change of product/runner/raw/weights and Git mutations — 0. The documents below are an applied result; the workability of the future host is not checked.

## The applied snapshot

- [The card](experimets/cards/SFT-EXP-REUSE-01.md): No. 45 after IDENTITY-TRAIN-INDEX-01, NEXT=IDENTITY-M1-01; H=core/experiments-v2/RP01-MICRO/SEXP01, R=H/results/attempt-0001, one Run.ps1.
- [Standalone prompt](experimets/prompts/SFT-EXP-REUSE-01-executor.md): the full path of the card, the default session model, the immediate STOP/NEXT, guards and budgets.
- [Source contract](reconciliation/sexp-source-contract.json):87 exact native .cs, 28 dependency metadata, separately the future PA01 reader with provenance, the A/B patch contract and 28Forward/8Backward/8updates.
- This evidence; the global queue/index/registry/other cards belong to the parent and were not changed by this worker.

Core HEAD at the fresh read: `fb9175cc752d41e1cb525e0609b7c96140940217`; the planning pin of this intake `fc0dd1b04d61a963906cdc1ab29dffd2ee9e520c` is passed to the parent. The old dd150aa/0ea in the incoming are their snapshots. At the moment of the metadata check21Oct the PA01 and SEXP01 directories were absent. This is an existence check, not a proof of the ABI or of the suitability of the binaries.

## The primary fact and a separate hypothesis

[SupervisedTrainingExecution.cs:19–31](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/SupervisedTrainingExecution.cs:19) is a real production caller. [Trainer.cs:102–145](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:102) does shifted inputs/targets, training Forward, CE, BackwardLoss, clip and AdamW. [BackwardLoss:408–419](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:408) computes one and the same MathF.Exp in the denominator and the gradient loop, the logits do not change between them. [426](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:426) calls the real autograd. This confirms the participation of the factor in the training; it does not confirm a measured speedup.

B keeps Exp in one float[V] per call, keeps float/the order sum/division/scale/gradient and the whole rest of the learner. [CrossEntropy:1600–1624](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1600) separately does another NV Exp and does not change. The formula named loss operations3NV→2NV is analytical; projections/attention/autograd are not included. At V256,N35,4updates per arm backward71680→35840, CE35840 for both; B adds 4096bytes of scratch payload plus headers. The time/CPU/total allocations remain NOT_MEASURED.

The close [DpoTrainer:1072–1121](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:1072) already keeps Exp in expVals; N62-R2 moved the allocation out of the position loop, and did not remove the repeated Exp. [The saved R2 report:9–11](experimets/results/2026-10-20/N62-R2-01/report.md:9) is a separate completed attempt, not a result of SEXP. [MASK:91–97](experimets/cards/E-SFT-RESPONSE-MASK.md:91) changes the target weights/objective; SEXP keeps the full-sequence SFT. LF03/GRAD-ACCUM/DLT are discussed by the incoming as neighbouring factors; their new runtime review was not executed by this snapshot.

## The assigned compatible before and the remaining training limit

The incoming H64/sign S0 is not presented. The author's decision does not send the executor to look for it: use the already assigned PA01 chain H16 learned snapshot → truthful accepted SFT bundle → PrepareStartLatest. The mechanism of Trainer contains no H64-specific branch; a change of the common topology for a **new** experiment is admissible, but its result will not become a result of the original H64/sign proposal.

[RESTORE Program:37–60](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/Program.cs:37) sets H16/V256/context64/qvLoRA2 and the literal One/Two/Three/Four/Pos. [84–113](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/Program.cs:84): the historical 1000updates, SaveCheckpoint, ExportPortableState, fresh attach-before-Load, TryImport. [123–129](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/Program.cs:123): the separate historical 200continuation. Nothing of this was executed again.

In [raw JSON](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results/restore-minimal-set.json), `measurement.afterPriorTraining`: One2/20+Two1/20=3/40, whole-response exact0/2, mean response NLL4.766696420187372, rank51.825. `afterRestore` reproduces the same panel of 5 rows; in all three panels×5=15records. `afterContinuedTraining`:4/40, exact0/2,NLL4.711598363502413; Pos NLL5.8079633717111525→5.857194149707198 gets worse. The saved partial tokens are not full answers/a generalization. The restoration of the old trained state does not guarantee a new gain in 4updates.

[Score:228–261](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/Program.cs:228) gives the full context, shifted row t→gold[t+1], response mask t+1≥prefix, strict-greater rank, lowestID argmax ties, double NLL. These are 20 new scoring Forward on A0/A1/B0/B1 of 5 rows each; 8training Forward, in all 28. The negative controls are already inside the panel; Generate0. The full-sequence training does not turn into a response-only objective. The UTF8 literal lengths36/36/40/38/44 and response20/20/22/21/28 are checked by an ordinary byte count of the texts, without a native Encode.

The PA01 reader is a future module [contract:86–121](experimets/cards/PARENT-ADOPTION-01.md:86), not an already existing native SFT API. It chooses accepted000002/optimizer1000, reads the exact handoff and the full truthful schema, not a fake DPO/no-update baseline. SEXP byte-copies the same actually executed module; PA01 `technicalStatus=COMPLETED`/`handoffReady=true` is a concrete dependency, not executed now. The RNG identity remains the PA01 `LoraPairRandomSeedAuthority(20261020UL,"restore-minimal-set","restore-minimal-set")` and the native topology/lora hash, adoption epoch ResetAtAdoptionDropoutZero. A historical cursor is not invented and ApplySeeded is not called after Load. The comparison of m/v includes every float32 coordinate/keys/dims/step, not only the bool import. The new flat scheduler counter0 is not a reset of AdamW: [CosineWithWarmup:28–35](C:/Projects/llm_mvp_core/04.TrainingLoop/Schedulers/CosineWithWarmup.cs:28) at identical min/max gives .0003.

## Closure and lifecycle — concrete corrections of the incoming recipe

The Incoming36 source whitelist is insufficient for the accepted PA01 reader. Live87=81CL+6TrainingLoop; 28 metadata deps exclude the original TrainingLoop.dll. The native six-file blobs are confirmed by `git ls-tree`/`rev-parse` at the current core pin. All 87 text bytes are read and the SHA compared for the documentary manifest; this is not a semantic review of every CL file and not a build.

TrainingLoop is a separate library with the former identity and the source IVT LlmFromScratch.Tests. The copied CL and Runner use a ProjectReference of **the same** A/B TrainingLoop, so that the reader optimizer/TrainingConfig and the Runner Trainer do not diverge in types. [N63I CL project:6–44](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63I/Native/ContinuousLearning.csproj:6) confirms the identity/IVT/explicit dependency boundary. Source list/deps are closed, the actual ABI and the newly authored helper/runner compilation remain unchecked. DLL/payload bytes were not read/not hashed; their SHA is inherited metadata for a future automatic check.

Root execution.claim before Prepare/build; no common model stage. Arm CreateNew before PrepareStartLatest/constructor/load/panel. Any existing R/study/claim/arm/raw/partial, even without a root claim, stops the attempt. A direct build/arm is not a bypass: active wrapper nonce/PID/starttime + exactpath guard. All source/project/scripts must be completed before one Run chain; hidden owned processes, bounded timeouts, no retry/namespace escape. State/parity tests belong to the future protocol; they are not executed by this documentation.

## Intake — the sense of every assigned file

The root of the incoming: `C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-audit-dd150aa5`.

| File / semantic scope | What is taken into account |
|---|---|
| cards/SFT-EXP-REUSE-01.md, full, 109 lines | One useful new factor; H64 unknownS0,36fileclosure,16readouts, .001/TotalSteps4 and oldNEXT are not transferred automatically. Assigned are H16/PA01,87+28closure,.0003/2000,20readouts, route45→M1. The source operation count is not turned into a performance result. |
| 02-neural-diagnostic-conflict.md, full, 41 lines | A readout does not prove a full skill; the original H512 B0 is not to be replaced by H16. The proposed pre-run NEEDS_DIAGNOSTIC_TRAINING_RECIPE is not introduced on top of live29: fixed acquisition/resource attempts are admissible; the whole-skill objective OPEN and the retention requires a measured before. There is no proof that 2updates must give 0. |
| 06-new-hypotheses-and-novelty.md, full, 65 lines | A limited novelty of SFT Exp, the differences R2/MASK, the analytical memory tradeoff; the reject log is not promoted into new IDs. 1281 is inherited search coverage, not our semantic review. |
| data/independent-review.md, full, 61 lines | Another's reviewer `/root/units_retrieval` and its LF03 numbers are kept as an attributed historical review, not a new pass of ours. Banner completed08/NEXT09 does not close the user's training goal 08 and does not replace the current route. |
| data/sft-exp-novelty-search-receipt.json, fully parsed/traversed | All base/delta query/hit records are parsed structurally; the fields path/line/text, counts/pins are looked through. This is a search receipt, not 1248/1281 independent semantic reviews. |

A fresh local addressed search before the creation of SEXPdocs covered 1313Markdown planning possibleDifs+canonicaldocs with four regexes. By BackwardLoss/exponentialSum21matches/8files, precise-repeat-Exp4matches/3files (in the incoming), expVals40matches/26files. Exactrepeat-Exp outside the incoming packet is not found by this query. The fourth wide SFT/softmax/reuse query gave context hits; its full output was truncated, I do not declare an exact count here. The selected primary/nearest MASK/R2 are read, not all 1313 files for the sense. This is a limited absence of a found duplicate, not a global novelty of the softmax optimization.

## Limits and readback

The new model/call budget is assigned by the author in advance, not by the user; a warmup until PASS, a full-answer gate and a new checkpoint search are not added. The full skill remains OPEN at 0/2→0/2, but the measured cost/NLL/rank/partial tokens remain their own facts. Any measured useful improvement is accepted by its own axis without a new minimum-gain threshold; the numerical tolerance serves as an equivalence check, not as a filter of success. The resource difference of one A→B does not prove a stable speedup.

Context-mode execute/index initially returned only indexed sections; the subsequent search/execute did not complete and were stopped as hung tool cells. Further a bounded PowerShell reading/analysis of the text was used. A successful context search or a saving of earlier read input is not declared. Canonical governance/skills were read bytewise with an extraction of targeted headings/guards; the big output was truncated, a full semantic reload is not declared. Phase/model/default/ownership rules are taken from the direct current order and the live instructions.

After the parent targeted review corrected are the any-existing-R refusal, the active owner guard for a direct build/arm, the absence of a minimum NLL gain gate and the limitation of the role of Astra to the current research order only. These are edits of the text, not new experimental checks. Real unverified items remain: the PA01 future module/status/handoff, the actual dependency binary matching/ABI, the build of the new host, the runtime cost/parity/learning outcome. Not one of these gaps orders the executor to choose another data/model/budget.

## The inventory of the texts actually read

Below is the SHA256 of the full read text byte content; the semantic scope separately. Besides the table, 87native text paths/hashes are fully listed in the source contract: their byte verification is not equal to 87 semantic reviews. Metadata28DLL do not enter the text bytes inventory as read binaries.

| Full path | Read scope | SHA256 |
|---|---|---|
| C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-audit-dd150aa5/cards/SFT-EXP-REUSE-01.md | Full semantic text,109lines | 4ba8de6a01c11e2c9f51f195f182d804744c453ccab2edaaf296e1d135250472 |
| C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-audit-dd150aa5/02-neural-diagnostic-conflict.md | Full semantic text,41lines | 3633a3217f589c2d0d0d80b03b6141a9af95c76fa8b2c5148dfae6398e30bc95 |
| C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-audit-dd150aa5/06-new-hypotheses-and-novelty.md | Full semantic text,65lines | 3b01013978a02faed07d5d3dcdd6cab8022f2221986c806498e925b8e5280e3d |
| C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-audit-dd150aa5/data/independent-review.md | Full semantic text,61lines; attributed historical | ed0792b15dc103c235772f8b18dfbd9941690d676738855d7760010377361b8b |
| C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-evidence-audit-dd150aa5/data/sft-exp-novelty-search-receipt.json | Full JSON parse and traversal of all query/hit records | 01bdc5c7aadbeadd1c16e06f5d2664fc1a7aa107521a8e52812c0b9fcbe5f2fb |
| C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs | Full bytes; semantic1–147,377–430 | 3d82a7edd6afa6303e09f8a4cdd7a20abc05d457ac2dc33ea41b27aba761fb60 |
| C:/Projects/llm_mvp_core/04.TrainingLoop/TrainingLoop.csproj | Full semantic project | 39db4a8f90493ec4e2e52b2f5b1fb31f52e83020a1b77d18e600fba674c30816 |
| C:/Projects/llm_mvp_core/04.TrainingLoop/TrainingConfig.cs | Full semantic record | a57c3f820717504832e4ec1222f084e0d3d27d375de7f9b9d6db96b0f07d1a1b |
| C:/Projects/llm_mvp_core/04.TrainingLoop/Schedulers/CosineWithWarmup.cs | Full semantic source | 3a1b6d7e9d1dca2bccb1665980db24a1962066bc908a36598f610b31e06ecfab |
| C:/Projects/llm_mvp_core/04.TrainingLoop/Optimizers/AdamW.cs | Full bytes; targeted API/constructor/export/import references | d2df3110f6f88082fbea7b87fa55b4390f2ef1f6c63dcb84ed8f2ff5c03a2b38 |
| C:/Projects/llm_mvp_core/04.TrainingLoop/Optimizers/AdamWPortableState.cs | Full bytes/hash; codec not independently semantically re-reviewed this slice | 3d94600ce52e8863d9198c5289fa251d020563cf2371a2654b9e83d543df3a42 |
| C:/Projects/llm_mvp_core/04.TrainingLoop/Optimizers/AdamWStateSnapshot.cs | Full bytes/hash; no independent semantic rereview | 8fd4fa569e4dbff68e1d38fc15e4d9c35f59500e1fa7340fc1a9e80b7dd2a176 |
| C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/SupervisedTrainingExecution.cs | Full semantic source1–32 | 279319decfd9241b7ed3013e07c9ce7c35ce983af078d9274059860e165357fe |
| C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs | Full bytes; semantic1582–1630 | 91eca0cadd00203fbb587b870a969e5292628ac80b9bc9085ba90e7b454f8877 |
| C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs | Full bytes; semantic1072–1127 | 5a6d8aeb38c062956d8543745637a5b35b74a4a34284f67d3953f0d8000730b5 |
| C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/Program.cs | Full bytes; semantic30–140,207–279 | a1569aa251eb0e0704407dc525d3ce6371eb9a94f0f1ca0569574a6899d63304 |
| C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results/restore-minimal-set.json | Full JSON parse; all15panel records+restore verification inspected; losses structurally parsed | bda100b0109e9024b2ca6ee3ddaf563ea81ddc16258910c1a7316f2d10e56e2b |
| C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63I/Native/ContinuousLearning.csproj | Full semantic project1–47 | 95c1954dbc8178c8fec2170dbbf94597f96c555c61f607d3d615d56ba08acee5 |
| C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/reconciliation/pa01-source-contract.json | Full JSON parse;81source entries/29deps/9metadata traversed | f5c963b40736363cdcd0c5af5acd969418052a08f69f844bc942b3818aaa37c3 |
| C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/reconciliation/sc01-source-contract.json | Full JSON parse; targeted6TrainingLoop entries | 426b404d341a991e5ac87d010aae4b4a2eb12299314d35a69b80fba83f0567c4 |
| C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/PARENT-ADOPTION-01.md | Full bytes; semantic ownership/module/profile/restore; truncated initial output recovered55–137 | 74d20910541ac884a15cd3501177cbdb98f9211b5ff8b5661226032fa297c4db |
| C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/E-SFT-RESPONSE-MASK.md | Full bytes; semantic75–105 | b3cfd9b2fc44e17ca57f3c1cd3d2b8fe957df318f78727b9319900d1436376fb |
| C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01/report.md | Full bytes; semantic1–18 and search73/75 | 2a886c8b76c8e89f085bc6ed709ac48470d5888f8dc95b50bd63f0bcea812943 |
| C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/29-learned-start-and-parent-continuation.md | Full semantic text1–53 | f35e2c7c6892241d14064ecaf8e9f3260e51877478c1975ddb86fbfb9d1996d8 |

## The final targeted readback

Read are the current own card/prompt/evidence in full as text, the source contract parsed. In card:5 the default model and the limitation of Astra to exactly the current research; :36–46 exact87+28 and the variant assembly references; :50–58 PA01/1000 and 0/2 full answers; :76 ceiling28Forward/8Backward; :86 early claims/any-existing-R/direct owner; :90–99 single command chain/finite limits; :110 any useful improvement without a new minimum-gain. Prompt:7/11/13 agrees guards/start/budget. JSON87entries/28deps, original TrainingLoop.dll0, TrainerA/B destinations coincide with the card, queue45→IDENTITY-M1-01. The local Markdown links of these three own documents are checked for existence: broken0. This is a static readback of documentation, not a compile/runtime proof and not an approval of the whole corpus.

The inventory above contains 24 named text sources with SHA; 87 native source entries are disclosed separately in the JSON and partly overlap with this table. Incoming novelty JSON: base query hits4/0/3/36, delta0/0/1/0 — 44hit records in all. Another's review history is not counted as a new independent pass of ours. Exactly 4 own live documentation paths are changed; experiments/hosts/product/raw were not changed. The next actions of the executor are already assigned by the recipe, but this packet does not give a separate execution authority.
