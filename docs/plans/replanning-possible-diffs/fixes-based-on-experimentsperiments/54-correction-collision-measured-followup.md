# FIX-N63C: an addition on the measured retention of a corrected answer

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks LEARN:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


Date: 2026-10-23. This is an addition to the existing **FIX-N63C**, not a new FIX-ID. The main product edit, the exact matching of the pair and the transaction recovery remain in [plan 17](../fixes-based-on-experiments/17-dpo-sft-correction-collision.md). The priority is set by the [current registry](01-registry.md); the number of the old experimental queue is not an execution route here.

So far only the reading of the sources and the writing of this plan are done. Implementation, build, tests, training and a repetition of the experiment were not launched. The future implementation inherits the [transfer and execution contract](02-native-transfer-and-test-repair.md). The saved N63C and N63C-PROBE do not become re-executable because this document appeared.

## 1. What was added to plan 17

The new source is [results-03/n63c-probe.json](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-03/n63c-probe.json), [its report.md](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-03/report.md:44) and [progress.log](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-03/progress.log). They are published in `0e437c2887618ec389b8011ad8632c4d428a3c95`. At the time of reading the current HEAD was `916c93cc96a674fd65d82b382c5277532fc5b717`. Git write commands were not performed by this research.

Plan 17 used another saved experiment: 600 preparation steps, then one DPO and 100 SFT per arm; TRAIN after SFT was A=20/23, B=21/23. The new result cannot be appended to the old one as a continuation of one trajectory. In `results-03` the preparation was 60 SFT, then one DPO and 20 SFT per arm. The result was A=20/23, B=22/23. The new ground is the retention of all **previously acquired 22 tokens**, not mastery of the whole answer.

| Measurement of the new experiment | Common trained start | After DPO, A and B | A after the outdated SFT | B after the corrected SFT |
|---|---:|---:|---:|---:|
| TRAIN T1: correct tokens | 22/23 | 22/23 | 20/23 | 22/23 |
| T1: mean NLL chosen | 0.5733602 | 0.5728762 | 1.1680962 | 0.6226763 |
| T1: mean advantage of chosen over rejected | +0.8254118 | +0.8356108 | −0.6125487 | +0.8769186 |
| EXAM Q1: correct tokens | 0/29 | 0/29 | 0/29 | 0/29 |
| Q1: mean NLL chosen | 6.7388034 | 6.7392793 | 6.2907543 | 6.7964600 |
| EXAM Q2: correct tokens | 2/21 | 2/21 | 2/21 | 1/21 |
| Q2: mean NLL chosen | 6.4019790 | 6.4020770 | 6.0767740 | 6.7142390 |

There is no full correct answer for T1 either before or after the intervention. B is better than A in the retention of TRAIN and in the sign of preference, but its TRAIN NLL is worse than its own trained start; Q2 loses one correct token, both EXAM NLL deteriorate. A improves the EXAM NLL while destroying the preference of T1. This is a limited positive result on one trained row with explicit regressions, sufficient for a clarification of the candidate plan; generalization is not proven, and no permission to transfer into the product follows from this.

Saved expense: 60 preparatory SFT + 2 DPO + 40 SFT of the arms, 42 diagnostic Forward, 0 Generate and no external teachers. These are 102 updates; 42 does not include the training Forward. The time of the whole experiment is 129.196996 s, the peak working set 1 206 616 064 bytes. Time and allocations of A/B were observed, but the change of the lesson text does not isolate a computational optimization here; no separate resource FIX is derived from them.

## 2. Primary code and the limits of the conclusion

[N63CollisionProbe.cs:54](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:54) sets `60 / 0.003 / 20 / 0.003`: the limit and LR of the preparation, the number and LR of the SFT of an arm. The blob of the current file is `95bbf8a7f8ae67bc028d4906837304a76bfaea40`. Unlike the old result, these constants agree with `results-03`. This is a check of the source and the receipt, not a restored attestation of the executed DLL: there is no full source/binary binding of the new process in the read set.

- [LoadModels:477–509](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:477) checks the configuration, B0 manifest/weights, `InitialBaselineNoUpdate`, 55 named parameters and 39 base ones; policy/reference are created separately. [RunArm:264](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:264) then loads the acquired policy weights, keeping B0 reference.
- [RunArm:289–345](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:289) passes simulation authority, lease, mutation capability and the real `DpoTrainer.CreateForProjectLora(...).StepVector`. The matching DPO metrics confirm the same observed readings, but by themselves do not prove the bytewise equality of the whole state of the two arms.
- [RunArm:350–375](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:350) creates a fresh AdamW, makes 20 real `Trainer.TrainSupervisedNextTokenStep`, evaluates the panel and saves `after-sft.bin`. There is no saving of the final SFT moments/RNG here. The DPO checkpoint step1 has separate native optimizer/RNG; they do not replace the final SFT state.
- [Preparation:124](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:124) and [SFT:357](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:357) encode `Prompt + LF + Response`. [DpoExactPairMaterial.cs:21](C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs:21), lines 72–78 and 171–176, sets `prompt-response-segments-no-separator-v2`: a separate encoding of segments and a concatenation without LF/EOS. [SideScore:434–449](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:434) counts targets through the response mask. Therefore the small full-sequence SFT loss 0.00084102585 does not mean a full correct DPO-scored answer. Framing is a known difference of contexts, not a proven cause of the last wrong token.
- [DPO checkpoint A](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-03/A_stale_rejected_text/checkpoints/dpo_step_000001.json) and [B](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-03/B_corrected_text/checkpoints/dpo_step_000001.json) contain native `RewardMargin=1.3741179`, objective `response-sum-softplus-signal-weighted-v3`. This is not the mean readout margin +0.8356108 from the table; they must not be interchanged.

The phrase of the report about the impossibility of training in four steps refers to the observed original attempt, not to all learners or budgets. Its words "identical numbers mean that one state was restored" are stronger than the available attestation. Here these limitations are kept, and the original raw/report are not rewritten.

## 3. What to transfer into the product, and what is already provided for

No new matching rules are required. Sections 2–3 of plan 17 are inherited: only an exact `Ordinal` match of domain/prompt and `SFT.Response == admittedPair.Rejected`; the only admissible chosen; ambiguity is a refusal before mutation. Do not change DPO→SFT, lesson weights, the order/number of examples, LoRA, the tokenizer or framing at the same time as the factor. The new receipt does not allow simulation to stand in for the real product authority and does not cancel the dependencies of the registry.

The addresses of the future edit stay the same:

1. `C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/DpoSupervisedCorrectionProjection.cs` is a planned internal helper, absent for now. It returns an immutable projection and typed lineage bindings; the old indexed source is not overwritten.
2. [IncrementalTrainer.cs:385–432](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/IncrementalTrainer.cs:385) — after the real admission, before `tokenSequences`, manifest/hash and `CandidateProvenanceSeed`, pass the projection to all linked consumers. Now line 402 encodes the original `Prompt + LF + Response`. A correction of only the runner or the cache does not transfer the mechanism into the product.
3. Versioning of `BuildTrainingExampleBatchSha256` and the durable candidate seed, `FileDpoPairStore` transaction snapshot/Prepare — strictly according to plan 17. Do not reinterpret v1 as v2; the restored binding defines the same material without repeated DPO/SFT. The new measurement does not create yet another admission or recovery scheme.

The mathematical meaning is kept: DPO increases the relative preference of chosen over rejected, and the following SFT on rejected minimizes `−log p(rejected | prompt)` and can direct the gradient against the previous correction. Replacing only the matched stale target removes this concrete competition of target texts. This is not a theorem of monotonicity of NLL, of EXAM quality or of gradient compatibility for any pairs; the observed regressions of B show this limitation.

## 4. The exact addition to the future training check

This section replaces the donor and the expense of the **new transfer check** from section 4 of plan 17. Historical results do not change. Do not launch the old N63CollisionProbe, do not repeat 60/600 preparation steps and do not create another seed/fixture on a mismatch.

**Data.** Transfer [correction-collision.json](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-ingress-and-retention-review/ingress/fixtures/correction-collision.json>) byte by byte into the future `C:/Projects/llm_mvp_core/Tests/Fixtures/ExperimentFixes/v1/N63C/correction-collision.json`. SHA256 of the original bytes: `fcf2e07aa283ad40622b7c05eee738d0c490c5c2448f686fde935775ecff1992`. TRAIN only `// file: Abs.cs`, chosen `static int Abs(int n)=>n<0?-n:n;`, rejected `static int Abs(int n)=>n<0?n:-n;`. Q1 `Magnitude.cs` and Q2 `Sign.cs` are EXAM only. The fixture label `CODE_Q` does not replace the native runtime-domain `code-documentation`; an authored simulation is not a product legal-teacher receipt.

**The saved start.** Assigned: [results-03/authority-acquired.bin](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE/results-03/authority-acquired.bin), 47 899 519 bytes. The published Git LFS oid: `sha256:59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f`. This is the checked text of the pointer, not a digest of the working binary computed now. The future preflight reconciles the full bytes and the typed schema; the present research did not load the binary and did not check ABI.

Model H512/V629/C2048/L4/Q8/KV2/FF1408, LoRA q/v rank8, alpha16, dropout0. Configuration `C:/Projects/llm_mvp_core/config/code-documentation/generation-v1.json`, SHA256 `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40`. The native `CodeDocumentationGenerationConfiguration.ReadVerified` and `CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart` are used with the same declared inputs and guards as in LoadModels; B0 manifest `c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d`, weights `a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911`.

Before loading the donor call the [typed validator](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:911): `LlmModel.ValidateFullCheckpointArtifact(stream, cfg, new FullCheckpointLoraTopology(8, new[] { "q_proj", "v_proj" }), maximumArtifactBytes: 47899519)`; `IsSuccess && Value` are required, then a separate stream/load. A base-only overload does not fit these LoRA weights. After the native installation of compatible adapters load the donor policy; do not initialize parameters after load. Reference stays B0. Do not register this simulation donor as a canonical accepted parent.

This is a new, explicitly defined epoch from a **weights-only** start: DPO optimizer fresh step0, SFT AdamW fresh step0 in both arms. Historical SFT moments are neither imported nor invented. The same initial RNG is obtained from two native B0 `PrepareStart` with one `AdapterSeedAuthority`; after loading the donor and before the first score save `CaptureRandomState` with identities computed through `LoraRandomStateIdentity` from these config/seeds, and restore the same snapshot in both arms through `RestoreRandomState`. The snapshot is marked as a new initial step0, not as the restored RNG of the 60th SFT step.

| Future expense | A | B | Total |
|---|---:|---:|---:|
| New preparation/additional warmup updates | 0 | 0 | 0 |
| Native DPO StepVector on T1 | 1 | 1 | 2 |
| SFT on T1 after DPO | 20 | 20 | 40 |
| Panels: before, after DPO, after SFT; T1/Q1/Q2 × chosen/rejected | 18 Forward | 18 Forward | 36 Forward |
| Training Forward: DPO 4 + SFT 20 | 24 | 24 | 48 |
| All Forward / Backward | 42 / 22 | 42 / 22 | **84 / 44** |

In total **42 updates**, 84 Forward, 44 Backward, 0 Generate/external calls. The numbers of training passes are a calculation of the defined native composition, not a counter of a new launch: [DpoTrainer.cs:878–904](C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:878) makes two reference/policy Forward and two Backward per pair, [Trainer.cs:117](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:117) one Forward per supervised step. DPO LR 1e−5 (`DpoTrainer.DefaultLearningRate`, line 363), one `StepVector` with chosen/rejected and an unchanged reference; SFT LR=min=max0.003, batch1, seq2048, accumulation1, warmup0, clip1, AdamW(.9,.95,decay.01,eps1e−8), TotalSteps20. A uses the stale response; B uses the result of the product exact projection. All other inputs are identical. The full sums include both independent before-panels; there are no additional model checks for the sake of the report.

Before the intervention the input identities, all weights/RNG and the native readouts of A/B, T1 denominator23/correct22 must match. The already assigned before-panels are a check of fitness; no additional Forward for its sake. On a mismatch analyse custody, material and framing, without training until the needed answer appears. After the full fixed A/B, any useful change of correct tokens, NLL or preference is recorded on its own axis with the regressions next to it. The historical `20/23` and `22/23` after the intervention are an evidence reference point, not a promised exact oracle or a reason to repeat the test. The whole-answer objective stays open while the answer is incomplete.

## 5. Tests, addressed commands and restoration without repeated training

For the new check the file `C:/Projects/llm_mvp_core/Tests/ExperimentFixes/DpoSftCollisionLearningTests.cs`, namespace `LlmFromScratch.Tests.ExperimentFixes` is assigned. This is the chosen placement of the class planned earlier in 17, not a second class of the same name. Two Facts: `CaptureLearning` and `CompareCompletedReceipts`. The first executes only its own arm from the table; the second reads the completed A/B receipts and makes 0 Train/Forward/Generate.

The common test preparation before A may extract a native seam without changing the lesson text: the baseline helper returns original/v1, B implements projection/v2 according to 17. Test B calls this product helper and does not repeat the replacement rule in the fixture runner. An independent wiring spy proves that `IncrementalTrainer` passes projected IDs into `ISupervisedTrainingStepExecutor`; the learner microtest and the spy together must not be called a measured production end-to-end training.

New/clarified checks without an additional model fit:

- `DpoSftCorrectionProjectionTests`: exact collision, already chosen, a different prompt/domain, empty pairs, ambiguous chosen, unchanged order/weight/original ID; v1 bytes without correction and v2 binding with an exact transaction pair ID. The expected material is built from the frozen fixture, not from the result of the helper under check.
- `IncrementalTrainer_ConsumesProjectedTokensBeforeBinding`: the spy reconciles precisely `Encode(prompt + LF + chosen)` and hash/provenance of the projection. DPO-material stays a separate no-separator material. The test must not "correct" framing together with the response factor.
- `CorrectionCandidate_RecoversWithoutSecondMutation`: the saved v1/v2 bindings and states are read again without a second DPO/SFT. CandidatePrepared/CandidateReady and the race of snapshot/Prepare keep the conditions of plan 17.
- `CompareCompletedReceipts`: counts token-level and whole exact separately, outputs all Q1/Q2 regressions, checks the budget and identities. Capture saves the full terminal state, the already available metrics/qualification and the write errors independently; the COMPLETE receipt is written last. An error of formatter/validation does not allow repeating capture.

The existing `EmptyPairs_PreserveSupervisedPathWithoutDpoExecution`, reference-mutation and pipeline-domain guards from [IncrementalTrainerDpoWiringTests.cs](C:/Projects/llm_mvp_core/Tests/IncrementalTrainerDpoWiringTests.cs:441) are kept. In particular, EmptyPairs calls the real `TrainAsync`: zero DPO does not mean zero SFT. They are **not assigned as a free addition** to the budget 42/84/44. Do not apply the old wide filter from 17:111 to this bounded capture; separate existing guards require their own expense accounted in advance according to 02, without attributing unexecuted failures to them.

The future common `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` according to 02 gets the existing PlanId `FIX-N63C`, stage A/B and the assigned `XIIGEN_FBE_*`; do not create a separate launcher. Output: `C:/Projects/llm_mvp_core/artifacts/fbe/FIX-N63C/attempt-0001/`, `learning/A`, `learning/B`, `contracts/B`, `report.ru.md`. Inside the corresponding stage, after one Rebuild, only the exact Facts are executed:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --list-tests --filter "FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.DpoSftCollisionLearningTests.CaptureLearning"
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.DpoSftCollisionLearningTests.CaptureLearning"
# Only after completed A and completed B, once, without training:
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.DpoSftCollisionLearningTests.CompareCompletedReceipts"
```

These are commands of future, not yet implemented tests, not a claim of their existence or current workability. Discovery must find exactly one Fact. Rebuild ≤15 minutes, one capture ≤5 minutes, comparison ≤1 minute are limits of observation according to 02, not a reason to change steps or to consider the process finished automatically. The completed A of the same pair is reused for B. A foreign owner, an unknown outcome or a partial capture forbid a new issuance; a live handle keeps being waited for, and a suitable saved state is used to restore the write/report without new training. An automatic attempt-0002 is not assigned.

The executor is the actual default model of the future session, without override. STOP/NEXT is executed immediately on a direct order: do not finish the former report/manifest, do not repeat a consumed experiment. The standard bounded wait refers to the same handle; there is no promise of an auto-notification instead of waiting, no additional background monitor and no artificial work. The report in Russian according to 02 separates native learning, wiring, source custody, partial answers and regressions.

## 6. Coverage of this documentary check

The new report/progress/run log, the corresponding sections of the native Probe and IncrementalTrainer, the framing/scoring anchors, the relevant sections of plan 17 and of contract 02 were read substantively. The new JSON was parsed in full as a structure; acquisition, panels, both arms, budget and limitations were compared. Both step1 JSON and the Git LFS pointers of three saved weights were read. The fixture was read and its SHA256 checked. The existing test EmptyPairs was examined in a targeted way; the whole test corpus was not checked.

Binary checkpoints were not loaded and not validated by the native API; the source of the executed DLL was not separately attested. There are no new experiments, tests or independent runtime reviews here. Only this Markdown was added: a new retention measurement, the exact donor and a smaller source-backed training matrix for the already existing FIX-N63C. The product projection and durable recovery remain a plan for now.
