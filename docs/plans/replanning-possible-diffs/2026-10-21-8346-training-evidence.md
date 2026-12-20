# 8346: the primary training testimonies of N63C, 21 October 2026

Phase: **READ_ONLY_RESEARCH + the assigned Markdown**. Worker `/root/rp01_primary_evidence`, without nested delegation. The current bounded slice is eight input Markdown, the N63C saved evidence and an addressed check of PA01/N63IL. This is not an overview of all 40 files of the arrival. Build/test/Train/inference/Generate and others' processes were not started; host/source/raw/weights/Git were not changed. Binary checkpoints were not read, not hashed and not loaded. Others' executed calls below are information from the saved texts, not actions of this worker.

At the moment of the reading core HEAD=`256f603e70032c11b1f4ffabbdd1fefdab642ea5` (read-only `git rev-parse HEAD`). The attachment reports planning `fc0dd1b04d..8346dfb697`; the incoming source below remains a historical cutoff, and the live documents and raw are read separately. The model overrides, protected scope and old NEXT in the input audit do not cancel the current phase, the default session executor and the live queue. The counters of others' reviews do not become our checks.

## 1. What is corrected in the live card

In the first snapshot only [N63-correction-collision.md](experimets/cards/N63-correction-collision.md) is changed, including its embedded prompt: added are the found first probe raw, separate statuses of the initial A / the completed first probe / partial02 / build-blocked03; the former current "result/panel is not found" is removed. Specified are the useful partial indicators and regressions, the source-to-binary custody gap and the full23/23 predicate. Mandatory30/31, the default model, the regular wait, STOP/NEXT and the ban on repetitions are kept. The later directly ordered addition of HNSW and the clarification of the framing are described in §9–12; this is an extension of the documentation, not runtime.

PA01/N63IL were not edited: at a single reading of the metadata **both actual host roots were absent**, which agrees with [PA01:19](experimets/cards/PARENT-ADOPTION-01.md:19) DESIGNED_NOT_MATERIALIZED/NOT_RUN and [N63IL:19](experimets/cards/N63-INGRESS-LENGTH-LEARNED-01.md:19) DESIGNED_NOT_RUN. This is a local fact of the absence of exactly `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01` and `.../N63IL`, not a proof that nobody anywhere started a similar work. PA01 handoff1000 and the N63IL consumer recipe remain future ones; their source plan is not passed off as a result.

## 2. The first probe: what is really recorded

[The primary JSON](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json) is read in full and parsed structurally: all root fields, 24 acquisition checkpoints, six panels of three rows each, arm metrics, budget and limitations. SHA256=`82ccee30d16891737382d1cd28ec27b8fe1b5ac7401dda1275094033bea60ac4`.

- [Acquisition:17–195](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json:17):600 SFT updates at LR.0001; correct T1 grows 0→1→4→7→13→17→20→21→22 and remains 22/23 up to 600. The online full-sequence loss7.759556→0.000028034774 is not equal to the response NLL and does not prove a whole-response exact.
- [W0:198; Wauth:230](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json:198): T1 0/23→22/23, exact=false; response NLL7.307878→1.1099185; mean-logP margin0.2279687→1.1063861. EXAM Q1/Q2 correct0, the denominators 29/21.
- [A after DPO:262; B after DPO:326](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json:262): the recorded panels coincide in all fields; T1 22/23,false,NLL1.1079743,margin1.1252952. The DPO checkpoint metrics of both arms:step1,loss.13489959,accuracy1,objective=`response-sum-softplus-signal-weighted-v3`. This is an equality of the observed outputs, not a bytewise check of the whole learned/optimizer/RNG state.
- [A after SFT:294; B after SFT:358](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json:294): after 100 SFT each A20/23,false,NLL1.1158044,margin−.119724035; B21/23,false,NLL1.1042708,margin1.1151558. B relative to A has +1 correct token, NLL−.0115336,margin+1.234879835. These are useful observations of a partial token/preference behaviour.
- Regressions next to it: both arms lost a part of 22/23; the B EXAM NLL is worse than A: Q1 7.074539 against 6.987412, Q2 7.250893 against 7.2149773. Q1/Q2 correct still 0. There is no mastered full answer, free generation or a proven EXAM transfer.
- [Budget:596–606](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results/n63c-probe.json:596):600 acquisition SFT+200 arm SFT+2 DPO=802 optimizer updates;60 score calls=24 acquisition checks+36 panel sides;Generate0. Whole run632.0084716s, process peak1180323840bytes. The time/allocations are kept as observations, without a causal speedup; we do not reconstruct the full cost of all model calls above the explicit raw budget from the changed source.

The factor in the raw: A SFT.Response=`static int Abs(int n)=>n<0?n:-n;`, B=`static int Abs(int n)=>n<0?-n:n;`, DPO chosen/rejected are kept. Fixture SHA=`fcf2e07aa283ad40622b7c05eee738d0c490c5c2448f686fde935775ecff1992`, exact collision=true. This is not a statement about the production teacher provenance or the reachability of such a pair in the current Incremental pipeline.

**The qualified before is not closed.** Before SFT both arms have 22/23,E=false, and the card checks the retention of an acquired full TRAIN answer 23/23,E=true. The partial evidence must not be zeroed or passed off as a full fit. For the claim "DPO acquired the answer" also !E0&&E1 is needed; an SFT-pretrained E0=true would give another, retention claim. The separate probe does not complete the old B and does not turn the original 4updates into 802.

## 3. The current source and the saved provenance

Path: [N63CollisionProbe.cs](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs). The full bytes are read for the SHA; the semantic readback — 43–521 and the addressed caller/receipt sections. SHA256=`04a7be5f0e13ba096aced3458bb4931b162d377e24a6b2d9d2ca949eeb4b88ab`.

| Native causal chain / limit | Exact lines |
|---|---|
| Current constants60/.003/20 against raw600/.0001/100 |54–58|
| Full SFT joint encode, Trainer and AdamW, real acquisition TrainSupervisedNextTokenStep |117–150|
| Save authority weights, Wauth panel; both arms are called at acquiredExact=false |155–167|
| The late CreateNew result, verdict C>0 "ACQUIRED" |173–201|
| Arm native LoadModels, weights-only authority restore, PrepareBatches |253–267|
| Real governance/content/lease/capability, DPO publication observer and native RNG callback |270–341|
| DPO StepVector, then a fresh SFT AdamW, joint encode,100/20source-defined steps, final weights-only save |341–375|
| Score calls model.Forward(training:false), logits row i→target ids[i+1], mask[i+1], first-ID argmax and strict-greater rank |434–471|
| Native start from B0 Step1/no-parent/InitialBaselineNoUpdate, not an accepted SFT parent |477–505|

The current source cannot be declared the exact source of the binary that executed the first probe: budget/constants are already different, the shared CL source copy changed. [Program.cs:15–16](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/Program.cs:15) calls this bridge; [Probe.csproj](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/Probe.csproj) refers to the N63C libraries. Their presence does not restore the historical build custody. The final keyed m/v/RNG bundle and its equality are not confirmed. An identical first loss/DPO JSON does not replace such a check.

[Report probe:22–23](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/report.md:22) derives the same initial state from an identical DPO loss — this is stronger than the measurements. [The original N63C report:73–89](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C/results/report.md:73) at the same time declares the old margin/NLL movement unfit as any finding and the new hypothesis right by 22/23. The live card now separates the diagnostic evidence, the partial preference evidence and the open full-learning goal. These external historical reports were not rewritten.

## 4. Uncompleted paths and an error of waiting

This is one frozen filesystem/readout snapshot, not an observation of an ongoing process:

1. [results-02/progress.log:1–17](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-02/progress.log:1): acquisition60, Wauth22/23,false; the A DPO is finished, then SFT5/20 and 10/20. [The A DPO JSON](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-02/A_stale_rejected_text/checkpoints/dpo_step_000001.json) contains step1/loss.24438997. The final `results-02/n63c-probe.json` was absent. The result/full expense UNKNOWN, not 0.
2. [cycle.log:2–6](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/cycle.log:2) already chooses results-03, then BUILD_BLOCKED. In [build.log:48–51](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/build.log:48) MSB3027/MSB3021: ContinuousLearning.dll locked by .NET Host13004. This is a PID from the saved log, not a checked live process. Result03directory/JSON were absent; training03 is not confirmed. `run.log` is empty, which by itself does not prove never-started of the previous paths.
3. [Run-Probe.ps1:14–21](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/Run-Probe.ps1:14) first rewrites cycle.log, then chooses the first-free results02..99; 25–34 updates the shared source list; 39–48 build→run. This is a concrete conflict with the present contract 31: an unknown attempt must not be bypassed by a new root or a repetition of the entry. The runtime script was not changed.
4. The source comment:49–53 states a two-minute limit of the background and explains the reduction of the budget. The comment is not documentation of the tool/API and does not prove a kill of the process. The normal bounded wait of the same handle continues; two fast empty polls require going over to a wait/addressed diagnostics, not to a third attempt or a user-run. The current worker did not manage another's PID and did not start the tool for a check.

## 5. RNG and the counters of the original N63C

The native [RepositoryOwnedDpoRandomStateFile.cs:417–428](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/RepositoryOwnedDpoRandomStateFile.cs:417) requires the canonical `BuildFileName(step)`; `after-sft.rng.json` is not accepted. The already assigned document correction is a separate owner-only `sft-state/dpo_random_state_step_000001.bin` for SFT, without a collision with the DPO checkpoint and without weakening the writer.

The saved original A has 1 DPO+1 SFT and 18scores before a late save error; B is absent. The final 0/0counter at an error does not prove the absence of already returned updates. The card keeps a monotonic issued/returned/applied and a separate saveStatus; an unknown applied is not turned into 0. The current study does not repeat updates for the sake of a corrected receipt. The cost residual CPU/alloc scoring includes setup/snapshot above the wall ScoreAll, therefore it must not be transferred as the pure cost of 18 Forward. This is a source/readback correction, not a new experiment.

## 6. Eight input files: a full semantic coverage

All paths of the table are relative to **C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-causal-audit-fb9175cc/**. Every Markdown is read in full; the hash of the full bytes is not an additional semantic review.

| File | Examined content | SHA256 |
|---|---|---|
|07-neural-source-audit.md|Native DPO/SFT chains, SANITY/RESTORE/N63I/R receipts, a new SiLU factor; do not mix topology/partial/full and source with result|23a838d5672e7561d0ae7dc68564060b5fa7ab94240657d6f081bbdcf8c6175c|
|10-late-core-delta-d962f958.md|The original N63C partialA, RNG-name, late-counter, scoring-cost scope; PA01/SC01/SEXP designs are not executed|510e7a7252665e4cb54bb3bf4a08e781a322efc51e17d03b89c7ebd7b99eaa4f|
|11-final-cutoff-256f603e.md|The first complete probe802/60,22/23, changed source and partial02; the old queue/model labels are not to be transferred|a9a65250eaee3866f40774fbe9b61eef1ff77e9df940ec856e10375572cf1bc0|
|evidence/core-delta-n63c.md|Detailed A metrics and negative limits; a mechanical RNG repair does not create a learned before|9365047ea7ea3bc468c9d9d5793bc77af62a19fca783dd0f28c19856ff0eed47|
|evidence/core-delta-parent-sft.md|Truthful SFT-adoption schema future, ordinal2/step1000, N63IL200, SEXP8; not a fakeDPO and not a result of the plan|66ca0b9fac66d56dd7e2d14e5499fdf51994052bbcac08a31d32dacb1aec2e09|
|evidence/core-final-n63c-probe.md|The panels and the aggregate budget of the first probe; the source of the present constants diverges; EXAM0 and full false|cea2f9052b54e33a7249f7fb722aa817e6f17941625e101bf6e8aa8cff3db238|
|evidence/core-final-candidates.md|RNG/counters/collision candidate are already known; a registration does not mean an approved transfer|fd24beee2e797b64e888d2ff33ccc8835dcbc9f3251cd05da19084b441c3e3c5|
|evidence/review-final-learning.md|Another's review is meta-claims, including HNSW manifest parity and the N63I block; not our cycles or independent runtime checks|7648d2ef9617d4e885ca5156a548882bc92b3ffcdf1d353daabf038cc6279367|

The attachment `C:/Users/usr01/.codex/attachments/4366446e-012c-453c-bf03-01bbbec051ae/Pasted text.txt` is read in full: 91 lines, pull summary40files/create paths. Enumerating55objects is not a number of files/experiments/reviews. The other files of the packet are read by the parent; this 8-file slice does not declare their semantic coverage.

## 7. The primary sources: the exact read inventory

The prefix P=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/`. All listed JSON are read in full and parsed; for the other files "Full" means the whole text semantically. The source hash does not prove the binary custody.

| Path from P | Coverage | SHA256 of the full bytes |
|---|---|---|
|N63C-PROBE/results/n63c-probe.json|Full JSON, all records/fields|82ccee30d16891737382d1cd28ec27b8fe1b5ac7401dda1275094033bea60ac4|
|N63C-PROBE/report.md|Full 102 lines; the overclaims are qualified above|d15f6c2e6eb1592cdf2c42f03357b124b4912757693bdd8f6b0b378c4102b28d|
|N63C-PROBE/Program.cs|Full 34 lines; Run/return/catch|db12d9b44326c1be377096100e5712bb1fc359977d6875baa3b3cf460e155422|
|N63C-PROBE/Probe.csproj|Full 30 lines; copied project references|b8b6da40ca356b0e7ec464031cb44e200ab30a66c6c5c12ee7adca3394384a2f|
|N63C-PROBE/Run-Probe.ps1|Full 48 lines; retry-root/build/shared-copy mechanics|e9689ef18f4c2b80ddde368628f9ab1389de5434864581f5934e40f594d9caaf|
|N63C-PROBE/cycle.log|Full 6 lines|d26a4eb40676565216b44311d93c107952e3ea625fa905afbfc3ac24e35a498b|
|N63C-PROBE/run.log|Empty 0bytes|e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855|
|N63C-PROBE/results-02/progress.log|Full 17 lines; partial calls|f08016713cdfda06886f39ae1645e353338872f12e6c99615f1fd31ee1c6a899|
|N63C-PROBE/results/A_stale_rejected_text/checkpoints/dpo_step_000001.json|Full JSON|d327c8bd385a41de0b68bf8900bcd1faeee079e875693dca3addb62b06dc4405|
|N63C-PROBE/results/B_corrected_text/checkpoints/dpo_step_000001.json|Full JSON|d327c8bd385a41de0b68bf8900bcd1faeee079e875693dca3addb62b06dc4405|
|N63C-PROBE/results-02/A_stale_rejected_text/checkpoints/dpo_step_000001.json|Full JSON|1e113afb6a5bee1fec904c3261e4a043c82a7c30a905dc43417f8bb5842796e3|
|N63C/results/report.md|Full 107 lines; the original A and the late probe interpretation|02b2b5b361fd0e6c9df83bb0c202da94690418800631dbc7db83389485701ecb|
|N63C/results/candidate.md|Full 21 lines; the existing candidate|0acceaeb661c059346ca9d9d8f99cf91b6b0eb6c9a3e41386cb2e9d7a4ccf16f|
|N63C-PROBE/build.log|Only error48–51/95–96; not a full semantic read|Not declared|

Additionally: N63CollisionProbe.cs scope/hash in §3; native RepositoryOwnedDpoRandomStateFile.cs414–434; the live N63C card in full with parts of the source recipe/embeddedprompt; PA01/N63IL only the addressed status/parent/budget paragraphs, not a full repeated review. Their `pa01-source-contract.json` is not included in the semantic inventory: the attempt of the output was cut and is not a read proof. The original A raw was read in the previous packet; the current new slice rests on its explicitly quoted readback and the current source/report, it does not pass it off as a repeated full check.

## 8. The remaining exactly limited gaps

A full 23/23 before on a compatible H512/V629/qv8 T1 is not presented; the first probe source-to-binary custody and the full final optimizer/RNG are not closed; the final result02/its aggregate UNKNOWN; actual PA01/N63IL are not materialized. These are fields of the author of the next setting, not a task for the executor to look for another checkpoint/budget/host. A new runtime recipe is not assigned in this slice. The current evidence does not prove a breakage of all parent selectors: the native DPO path and the future truthful SFT path differ. The useful partial candidate is kept with the regressions; the full training objective of N63C remains OPEN.

## 9. The next ordered snapshot: HNSW query norm

Read in full is the input card `C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-causal-audit-fb9175cc/cards/HNSW-QUERY-NORM-REUSE-01.md`: 239 lines, 46868bytes, SHA256=`b5e8c9cfb565bb700432d41bd4b524337ab775a4f9da430841e83cd341a94b93`. In total here **nine incoming Markdown** are read in full, not 40 packet files. Others' novelty/review counts remained attributed to the incoming, not new passes of ours.

Created are [the live card](experimets/cards/HNSW-QUERY-NORM-REUSE-01.md) and [the standalone prompt](experimets/prompts/HNSW-QUERY-NORM-REUSE-01-executor.md). Host H=C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/HNQ01; R=H/results; the external entry `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/HNQ01/Run-HNQ01.ps1`. These are **future** places/command; the host file was not created and not started. The route 47→48IDENTITY→49KN; currentNEXT10PA01 is not changed.

The primary causality is confirmed by the reading: [KnnLogicalUnit.cs:132–154](C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:132) really Train BPE320→HNSW Add of all lessons; [216–256](C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:216) the reader uses the learned tokenizer/index/exampleMap. [HnswIndex.cs:49–97](C:/Projects/llm_mvp_core/06.VectorSearch/HnswIndex.cs:49) calls the query methods, [167/175/198/215/228](C:/Projects/llm_mvp_core/06.VectorSearch/HnswIndex.cs:164) — exactly five cosine sites. [Distances.cs:10–20](C:/Projects/llm_mvp_core/06.VectorSearch/Distances.cs:10) sums the query squares every time. B is limited to a local per-method norm, not a global cache/alias repair/SIMD. Eight nodes do not cover the reverse pruning, the observer does not count the readout work as training work.

The full bytes of all 10native sources and 3fixtures are extracted readonly `git show fb9175...:<path>`, the Git blob hashes are checked and coincided with the tables of the input card and the working bytes at the moment of the reading. The native callbacks were not executed. Full semantic read: HnswIndex245 lines, Distances41, KnnLogicalUnit323, OperationResult26, SemanticCore114, RegexSplitter22, VocabEntry11, IVectorIndex14. LogicalContracts1–112 and BpeTokenizer21–86,553–626 are read by address; the late output 521–553 was partly cut, therefore a full repeated semantic review of all helpers/canonical loader is not declared. All three JSON are parsed: 8training examples with all fields, 24eval cases, 24gold cases with all accepted variants. The nested inputJson/chosenOutputJson are parsed separately: the targets are real Russian strings, not literal Unicode escape text.

Clear document corrections of the incoming are assigned:

- The external root is replaced by HNQ01/work; kept are 10sourcecopies/3fixtures. The single external controller owns Prepare→two builds→A→B→report; global MSBuild properties act before Sdk.props. The source closure is not declared a compile proof.
- Early H/execution.claim and R/study.claim before copy/build/native; child nonce/PID/start and per-arm issued.marker before Train. The H claim is opened with FileShare.Read for a child read, without a permission of another's write. Any existingR even without a claim is a refusal, not a new root. A late rawCreateNew is insufficient.
- Qualification before≥2 different correct old labels out of 4 exceeds constant1/4; after≥1 new correct exact from x05..x08 of every arm. This is an author's criterion of a real learned readout, not a threshold of resource success. The main finite budget is not increased:4Train,24Add,96Execute,4Save. A failure keeps objectiveOPEN; neither a search for a seed nor additional calls are allowed.
- Manifest TrainingTimeMs/ManagedAllocationBytes are excluded from the semantic parity. Norm elements/builds is derived arithmetic by the actual Add counters; not CPU timing. One A→B is not a stable speedup. The data of P125 are used by the supervised genericUnit, not neuralDPO/TranslationMachine.
- The full mandatory30/31, the default model, three status fields, the ordinary candidate registration≤120 words and the immediate STOP/NEXT are present in both documents. The external protected rule does not forbid the current allowed Markdown.

An attempt of one composite shell command of writing Markdown was rejected by an automatic check before the start: `blocked by policy`, no other reason was given. Nothing was created by this command. The allowed separate documents were then written by addressed apply_patch; host/runner/scripts were not created.

## 10. An addressed independent readback of SILU, without editing others' files

Read in full are the current [SILU card](experimets/cards/SILU-SIGMOID-REUSE-01.md) 299 lines and [prompt](experimets/prompts/SILU-SIGMOID-REUSE-01-executor.md) 42 lines of the first read edition; then by address the updated items. The native [TensorOps.cs:1129–1162](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:1129), [Trainer.cs:117–147](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:117), [SwiGLUFeedForward.cs:40–51](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/SwiGLUFeedForward.cs:40) confirm factor/caller; the 36sources manifest is read as a document, not all 36source files again. The wrong shortened path LFT01/src was my unsuccessful read attempt, and not an absence of the exact nested subtree in the card; this attempt is not counted as a source read.

The parent applied three addressed remarks, the fresh readback confirms:

1. [Card:124](experimets/cards/SILU-SIGMOID-REUSE-01.md:124), prompt:32: the requirement of at least one and the same TRAIN row W0exact=false→W400exact=true. Without new readouts, without a statement that 1/2 exceeds the constant baseline or masters the whole rule.
2. [Card:203](experimets/cards/SILU-SIGMOID-REUSE-01.md:203), prompt:34: the execution claim before the build with nonce/PID/start; a separate Program study CreateNew before W0; existingS/R/claim is kept; leafS/R is created by Program after the guard. A direct Program repeat is not allowed by the old claim.
3. [Card:264](experimets/cards/SILU-SIGMOID-REUSE-01.md:264), prompt:38: an ordinary useful completion mandatorily registers a candidate≤120 words in required-changes; STOP/NEXT above the formalities.

In this narrow readback no other essential contradictions of factor/budget are found:400common+4A+4B=408updates,8568shiftedtargets,24readout; the denominator in B keeps x/d and reads it in backward, cachepayload14784bytes for 21×176float is a calculation, not a measurement. Build/ABI/performance/the success of training are not checked. This is not an approval of the whole corpus or a runtime readiness.

## 11. A late primary clarification of N63C: the preparation and the scorer have different contexts

Additionally read by address is **exactly the copy** `C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/DPO/Models/DpoExactPairMaterial.cs`:15–25,63–85,123–153,153–181 and the property matches37–59/87. The full bytes for SHA256=`d1688024db221f8a4ea7d4a28b0238671d7a057a0713d6e70905c947321f9a7f`,10485bytes; a full semantic review of the file is not declared. The DpoBatch.cs property ExactMaterial:25 is also checked.

Facts of the source: FramingVersion:21=`prompt-response-segments-no-separator-v2`; 72–78 separately EncodeSegment(prompt)/chosen/rejected; 140–146 native encode/decode validity; 171–176 concatenate the IDs without LF/BOS/EOS. ChosenLength=PromptLength+chosenResponseLength, SequenceLength=max(chosen,rejected); the response mask covers PromptLength..ChosenLength. In N63CollisionProbe.cs:124 the common preparation encodes Prompt+LF+Chosen; 357 treatment encodes Prompt+LF+Response. Panel:419–420 and SideScore:445–449 read the DPO IDs/response mask, rowi→targeti+1. **A low SFT loss here does not check the same context that is qualified by the scorer.**

This is a possible explanation of 22/23, not a proven causal cause: the raw does not give a per-target proof, the source-to-binary custody of the first complete probe remains unknown. No new runtime/new hypothesis is made, no endless increase of the steps is proposed.

In the N63C card and the embedded prompt a concrete document repair of **the common preparation** is assigned: after the former PrepareBatches take T1batch.ExactMaterial.ChosenLength and the IDs from T1batch.ChosenIds.Data[0..ChosenLength), check the native material/integer IDs, create a List<int> once. Not padding/LF/BOS/EOS, not a repeated BPEEncode of the glued text. The former NativeTrainer is still full-sequence, the scorer is still the original masked response; the loss and the responseNLL are not mixed. The treatment remains Prompt+LF+armResponse and ARejected/BChosen — its framing/production path is not silently repaired by a second factor. This closes the concrete choice of the preparation input, but does **not** present a full23/23 snapshot or a new execution authority. The other gaps of §8 are kept.

## 12. The final readback and the actual limits

Four Markdown are changed: the N63C card, the HNSW card, the HNSW standalone prompt and this evidence. PA01/N63IL and SILU were not edited by the worker. Read by address are the live N63C newraw/context sections and the embedded prompt, HNSWqualification/claim/budget/status/entry/report paragraphs. A static check of three card/prompt files:0broken Markdown links,0externalGitHub sourceURLs; the mandatory30/31 text coincides with the current SFT-EXP-REUSE after a normalization of CRLF/LF. The raw bytes of the block differ only by line breaks, therefore a bytewise equality is not declared. The readability of the qualification and of the prompt is corrected without a change of the sense.

The parent later reported an external doc-only HEAD=`003083feab72157e54184bb66d0d940f48d836fd` and 229docpaths relative to 256cutoff. This is an attributed message of the parent, not my new Git diff or publication; the initial incoming cutoff is kept. The worker did not execute commit/push or a repeated full corpus review. The full packet 40 and the global49route are checked by the parent; here is a limited substantive readback of the assigned sources/documents. Experimental calls of this worker:0.
