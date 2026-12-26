# Check of the repair R2–R4: numerical paths and completeness of the evidence

27 October 2026. Executor: the researcher `/root/repair_numerical_audit`. Phase: **READ_ONLY_RESEARCH plus this Markdown**. Product code, tests, weights and runtime state were not changed by this researcher; commands that change the Git index/branches and builds/tests/experiments/inference/training were not executed. Logical counterexamples are described below, not performed mutation runs. After the file was written, Git showed `AM` for it; the origin of the index change was not checked and is not attributed to the researcher.

**Result:** the former errors of the ATS scope and of the separate training core of SVD are corrected in the source that was read. Two concrete defects of the R4 evidence were found: the RNG comparison through `ToString()` does not read the content of the streams; the common test CS/RRD/MB does not execute the assigned restored training programme and does not compare the final state with an independent reference. This is not a proof of a new error of the numerical kernels themselves.

## 1. Identity and breadth of the check

The initial and re-read HEAD: `455398b082ddd1a88e6eb6ffe1daba56ea289611`. The actual C# diff `4a7839d4c0b` (ATS), `f9694321424` (SVD), `dc8eb29bd3a` (LC), `76c3b027280` and `d847a109cc5` (common qualification) was read. For `f04ba4dfe89`, `850b767904b`, `9f4e1bd2df2` the identities, the list of changed files and the current content of the corresponding sections of [66](../66-r4-row-evidence-2026-10-27.md) were checked. The last three changes are documentation, not new numerical implementations.

At the end of the reading `git diff --name-only HEAD --` returned an empty list for the analysed product/test files of ATS, SVD, LC, the common qualification, RNG, Trainer and two additional parent findings. This links the cited lines to the named HEAD; it is not a claim about the cleanliness of the whole checkout. Other people's current changes are not attributed to this researcher.

The current `AGENTS.md`/`CLAUDE.md` were read in addressed fragments, including the first-screen rules, and the addressed parts of the six assigned skills: architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, output-readability-gate, human-readable-architecture-audit. `human-communication-GLOSSARY.md` was read completely. **A full load of the large governance/skill files is not claimed.** Context Mode was applied; its file was read completely. The researcher did not create new subagents.

The original finding/acceptance were read in [64](../64-transfer-execution-audit-2026-10-27.md), [65](../65-transfer-repair-plan-2026-10-27.md), [57](../57-native-transfer-contract-gaps.md), the owners [LC/13](../13-dpo-reference-cache.md), [RRD/44](../44-rms-row-reduce.md), [ATS/45](../45-attention-transpose-strides.md) and the [former 41](../../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md). Not all historical lines of these large documents were reread completely.

## 2. N1 — the RNG of LC is compared without the content of the streams

**Priority P1. Type: a proven defect of the test oracle, not a detected corruption of the generator in the product.**

Exact target: [Tests/DpoReferenceScoreCacheTests.cs:209](C:/Projects/llm_mvp_core/Tests/DpoReferenceScoreCacheTests.cs:209), lines 209–211:

```csharp
Assert.Equal(
    plain.Fixture.Policy.CaptureRandomState(plain.Topology, plain.Identity, 2).ToString(),
    cached.Fixture.Policy.CaptureRandomState(cached.Topology, cached.Identity, 2).ToString());
```

[LlmModelRandomStateSnapshot](C:/Projects/llm_mvp_core/03.TransformerModel/Randomness/LlmModelRandomState.cs:29), lines 29–39, is a record without its own `ToString`. Its `Entries` has the type `IReadOnlyList<LlmModelRandomStateEntry>`. [LlmModel.CaptureRandomState](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:297), lines 297–317, passes an ordinary `List<LlmModelRandomStateEntry>` into it. The standard string representation of a record outputs the string representation of this collection, not each entry. The fields `AdapterKey`, `StreamDomain`, `InitializationSeed`, `DropoutSeed`, `ConsumedCursor` from lines 18–23 of the carrier are not compared by this assertion.

**Logical counterexample, not run.** In two snapshots keep identical format/algorithm/topology/configuration/step and an ordinary `List` of the same type; in the second replace only `Entries[0].ConsumedCursor` from 0 to 1. The string comparison of the outer snapshot does not tell them apart. One can likewise change a seed or a stream entry. This shows the defect of the comparison regardless of whether such a corruption happens in the current product.

An additional boundary: the fixture sets `Dropout=0` ([test:241](C:/Projects/llm_mvp_core/Tests/DpoReferenceScoreCacheTests.cs:241)); [Dropout.Forward:56](C:/Projects/llm_mvp_core/00.TensorCore/Layers/Dropout.cs:56) then returns the input without choosing a mask. Consequently this is not a runtime proof of the continuation of a non-zero dropout stream. **Dropout0 is an admissible assigned mode of LC**; changing it for the sake of the main comparison is not required: owner13:85 explicitly requires reconciling the RNG/state identity also at dropout0.

**Future exact edit.** In this Fact replace the two `ToString()` with a comparison of format, algorithm, topology/configuration identity, randomStateStep, the count and each ordered entry. An already existing correct pattern is in [DpoTrainerOptimizerStateHandoffTests.cs:418](C:/Projects/llm_mvp_core/Tests/DpoTrainerOptimizerStateHandoffTests.cs:418), lines 418–427. For sensitivity add a pure check of the comparer: an identical snapshot is accepted, a change of only one cursor/seed/stream is rejected. It does not require a new fit/Forward. If a separate stochastic continuation is needed, use the already assigned LC continuation contract with its own counted price; do not silently widen the main fixture.

**Acceptance.** A change of one entry with the other fields unchanged is necessarily detected; independent snapshots with the same content pass. The report names separately the identity check at dropout0 and the presence/absence of an experiment with non-zero draws. Before the edit, row 66:21 "the state of the random number generator" is confirmed only by the outer scalar fields, not by the full state of the streams.

**What LC really strengthened.** The new Fact:164–211 compares all listed policy values between capacity0 and 2, the frozen reference with the beginning, `Step==2`, the bytes of the exported AdamW, and requires a movement of the policy. This is a meaningful strengthening of the former four metrics. A skip of the last optimizer call with a decrease of Step is detected directly by an assertion. This is not cancelled by N1. The main H512 restored-start/readout contract of owner 13 and the negative lifecycle/authority/rollback axes remain a separate unclosed work; the tiny fixture from this Fact does not replace them.

## 3. N2 — the common CS/RRD/MB test replaces the restored training qualification and does not guard the full terminal state

**Priority P1. Type: a proven defect of qualification/oracle and an overstated closure of the axis in 66. A numerical error of CS/RRD/MB is not established by this.**

Targets: [RestoredStateLearningQualificationTests.cs:32](C:/Projects/llm_mvp_core/Tests/ExperimentFixes/RestoredStateLearningQualificationTests.cs:32), lines 32–75,112–133,149–159,171–190,201–214; [66:591](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/66-r4-row-evidence-2026-10-27.md:591), lines 591–605,635–648,653–655.

| Assigned by the owners 41/44 and confirmed by the historical raw | Done by the new test |
|---|---|
| V256/C64/H64/L1/Q4/KV2/FF176; q/v LoRA rank4/alpha8 | V64/C16/H16/L2/Q2/KV1/FF32; plain model without LoRA |
| A ready `h64-rms-row/v1` for RRD/MB; a separate `h64-causal-scores/v1` for CS | `SavedState()` creates a fresh model each time and gets the array from `Random(4242)`; `Restored()` copies float[] manually |
| Native checkpoint load, keyed AdamW step400 and family RNG/identity | Neither checkpoint load, nor optimizer import, nor RNG restore; a fresh AdamW step0 |
| The acquired TRAIN T1 is already correct; T1,T2,T1,T2; LR0.001; step400→404 | Four new ID arrays; LR0.05; step0→4; all parameters trainable |
| A/B for one factor; the full keyed terminal state, frozen state and readout | One current implementation is executed repeatedly; Final and Optimizer are compared only between these repetitions |

The verbatim assignment of the [former 41:72](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md:72): "Restore keyed AdamW moments/step400 and the RNG of this family; do not look for another donor, do not zero the optimizer and do not repeat 400updates". Lines 74–76 record the order, the LR and the budget. Owner 44:3 says separately that a scalar oracle does not replace these restored four updates. This is **not only a missing historical panel**, because the assigned trained continuation input itself is missing.

### 3.1. There is no acquired-before that could be kept

Gold of the last token of Lessons: 34,35,36,37. The pinned before: 42,37,43,46; after: 22,22,22,22. For the test's own readout this is **0/4→0/4**. The comment of the test:208–211 honestly denies the acquisition and names the constant answer; document 66:615–618 also admits the absence of learning. However, this cannot justify the closure of the assignment "restore what was already acquired and check the preservation". The movement of wrong answers and of parameters proves an update, not retention.

**Logical counterexample, not run.** An error of `LoadCheckpoint`, `TryImportPortableState` or `RestoreRandomState` can completely break the loading of the real donor; these three Facts do not call any of these paths and stay the same. This is not an assumption that the loader has an error; it is the exact boundary of the test.

### 3.2. Even inside the new fixture the full terminal state is not pinned

`Assert.NotEqual(saved, run.Final)` proves only some movement. The equality `first.Final == second.Final` proves the repeatability of one and the same implementation. The four pinned losses are measured before the corresponding updates: [Trainer.cs:117](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:117), lines 117–147; after the fourth update only four argmax remain.

**Exact logical counterexample, not run.** After the fourth `optimizer.Step` deterministically add 1 to one value of the input embedding of token 63. No lesson/readout contains token63. In the model the input embedding and the output head are created separately ([LlmModel.cs:104](C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs:104), lines 104–109), therefore such a corruption does not change these logits or argmax. All four losses are already computed; the AdamW Step/moments do not change; the weights still differ from the saved ones; both repeated launches get an identically corrupted Final. **All three new Facts will keep their assertions**, although one terminal parameter is wrong. This is checkable code logic, not the result of a performed mutation run and not a claim that the whole test suite passes.

The check "the moments are not empty" has an even simpler false positive: the bytes of a fresh step0 are compared with the bytes of step4 (:157–159), and [AdamWPortableState.ToBytes:152](C:/Projects/llm_mvp_core/04.TrainingLoop/Optimizers/AdamWPortableState.cs:152) serialises Step independently of the entries. If the exported state loses all entries but keeps Step4, the inequality with freshStep0 stays true, the repeated bytes coincide, and losses/weights are the same as before. The presence of m/v cannot be proven by such an assertion. The existing separate optimizer tests may catch part of such a corruption; this does not make this Fact an independent full-state oracle.

### 3.3. Repeatable moments are not a snapshot of the RNG

In :185–190 and 66:638–642 a conclusion about the generator is drawn from the repeatability of the optimizer bytes. There are no attached LoRA adapters, no native capture/restore and no comparison of their streams here. Even in a stochastic path an unused extra draw at the end of the programme can change the future sequence without changing the already computed weights/moments. Consequently the equality of their bytes does not imply the equality of the RNG cursor. The current plain deterministic smoke does not prove a stochastic continuation.

**Future exact edit.**

1. Keep the useful tiny numerical smoke with an honest name/comment and the boundary "repeatability of the current plain-model step". Remove from its description and from 66 the claim that it closes the assigned restored-learning/full-state/RNG qualification.
2. Implement the previously assigned native fixture of the owners 41/44: the exact existing family bundles, native keyed checkpoint/AdamW/RNG restore, a check of the trained T1 before the updates; with a missing/incompatible donor end with a refusal, do not change the donor, LR, model or budget and do not launch preparation.
3. Separate the native A/B of one delta and the B/B repeatability. Compare terminal keyed shapes/values/RequiresGrad, frozen snapshots, the expected set of optimizer keys, both moment arrays and Step, RNG entries. A pure resource factor needs an independent A receipt or an independent old composition, not one more launch of B. Keep the previously assigned 4updates/4BEFORE/4AFTER per arm; do not pass off this document as a permission to launch them.
4. Provide sensitivity to a corruption of one terminal weight with unchanged losses/argmax, to the loss of one moment entry with a correct Step and to a change of only the RNG cursor. Such future counterexamples should be counted separately; do not hide additional training launches inside the former budget.

**Acceptance.** The native load checks the exact family/identity and optimizer400; T1 is already correct; the assigned programme ends at 404. The A/B state coincides according to an independent reference, and each of the three listed defects is detected by the corresponding comparison. A broad learning of the rule is not required: the historical donor had 1/2TRAIN and a constant-label limitation. What is required is to keep the already observed acquired case and to separate this result from 0→0.

## 4. What was corrected in R2 and R3

### R2 / ATS: the former scope error is corrected in the source

`4a7839d4c0b` replaces the general reuse branch with [TensorOps.Transpose:866](C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs:866): `rank==4` and the normalised axes 1↔2. The destination address `((b*cSize+c)*aSize+a)*width+d` corresponds to a direct permutation of these axes; another rank/pair of axes is returned to the generic mapping with the former allocated coordinate. Identity/2D and the inverse backward are kept. Thus the concrete mismatch F3 of the old audit was removed, not merely a comment changed.

The tests [AttentionTransposeStrideTests](C:/Projects/llm_mvp_core/Tests/AttentionTransposeStrideTests.cs:39) keep the independent coordinate-walk oracle, both orders/negative axes, bitwise round-trip. The new cases :131–223 cover the accumulation of two gradients with an unequal upstream, a cancellation after progress with an unchanged input and the rank5 fallback. These are assertions that were read, not PASS results executed anew.

Open: the assigned native learned-state/resource A/B qualification of owner 45. The historical saving of AT01 is not a new measurement of the corrected HEAD; the absence of this qualification is not a ground to rewrite the correct narrow formula again.

### R3 / SVD: the real Run uses the common training core

`f9694321424` removes the inline counts→PPMI→SVD from [E10SvdPmiEmbedding.Run:103](C:/Projects/llm_mvp_core/34.Experiments/Experiments/E10SvdPmiEmbedding.cs:103); :109 calls `FitFixedTraining(train)`, :117 explicitly calls `ArgmaxDirected`. The split and the ID cap stay in Run:75–80. The source similarity is kept as a separate reader:226–227; the right factor is kept in :206–207. The former F4 is removed in the real consumer.

The new [SvdDirectedTargetReadingTests:94](C:/Projects/llm_mvp_core/Tests/SvdDirectedTargetReadingTests.cs:94) calls the real Run on exactly the assigned 500 IDs `i%3` and independently requires 100% from Bigram and from directed SVD. This cyclic target is sensitive to a return of the symmetric reader; the original three label-cycle cases and the similarity contract are kept. A runtime PASS of this consumer was not reproduced in this audit.

Open: the historical five-target before600/after2400 programme of 57§6, its self-controls and native receipts. The three-cycle does not replace this panel. The common-core edit itself does not prove a transfer to another SVD consumer or the training of neural RP01.

## 5. Checked historical data and the limits of the mutation evidence

The JSON data of A/B was read, not only the prose reports. The comparison below is processing of files that are already saved, without running model code.

| Source | What was checked in the content | Limit |
|---|---|---|
| [AT01 A](../../../../../experiments-v2/RP01-MICRO/AT01/a001/results/A/code-sign.json), [B](../../../../../experiments-v2/RP01-MICRO/AT01/a001/results/B/code-sign.json) | The saved `parameters_final` and `optimizer_final` of A/B coincide as JSON values; the losses `[1.1465623,1.2090048,1.1422932,1.2038769]` are equal; allocated13640016→12457296; donor optimizer400 | This is the old host/pin66947785…, not a native qualification of the current ATS |
| [RD01 A](../../../../../experiments-v2/RP01-MICRO/RD01/a001/results/A/code-sign.json), [B](../../../../../experiments-v2/RP01-MICRO/RD01/a001/results/B/code-sign.json) | The losses and the terminal trainable/optimizer SHA coincide; allocated13640016→12984816; before: T1 «+» is correct, T2 expects «−» and outputs «+» | The RD raw here contains state hashes; their equality is not turned into a claim that all actual arrays were restored anew |
| [CS01 A](../../../../../experiments-v2/RP01-MICRO/CS01/a001/results/A/result.json), [B](../../../../../experiments-v2/RP01-MICRO/CS01/a001/results/B/result.json) | Native restore receipt:16keys, optimizer400; the JSON terminal weights/optimizer records and the online-loss bits of A/B coincide, final404; T1/E2 are correct before/after, T2/E1 are wrong | The state descriptions/serialized moment data were compared; a live restore was not performed |
| [MB01 A](../../../../../experiments-v2/RP01-MICRO/MB01/a001/results/A/code-sign.json), [B](../../../../../experiments-v2/RP01-MICRO/MB01/a001/results/B/code-sign.json) | The terminal records/loss bits coincide. The actual A/B files `S1.weights.bin`320620B, `S1.optimizer.bin`7384B and `S1.rng.json`761B have equal bytes; these are hydrated files, not an LFS pointer | This is a real comparison of the saved bytes, but not a check that the current HEAD can load them compatibly |
| [SVD01 metrics](../../../../../experiments-v2/RP01-MICRO/SVD01/results/attempt-0001/metrics.json) | A-after2/5 and directed0/3, B-after5/5 and directed3/3; self-controls2/2; before3/5 and directed1/3 in both arms; payload120000→240000B | The content of the saved experiment was checked; no new fits were performed |
| [LC pair-summary](../../../../../experiments-v2/RP01-MICRO/N61-REF-CACHE/results/pair-summary.json) | Recorded acquired IDs after 1000 preparation; after A/B46/46 and 44/44, equal NLL/margins | This file is an already composed summary. The full terminal policy/AdamW/RNG state is not proven in it; owner13 admits a weights-only start and the absence of historical m/v/RNG |

The historical AT/RD/CS/MB data confirm a **non-zero acquired-before T1**, but not the sign rule: TRAIN1/2 is compatible with a constant. Therefore the new 0/4→0/4 smoke cannot be accepted as the same qualification. This is not a demand to raise the quality floor to 2/2 or to retrain the donor.

66 reports: LC skip-last-step mutation; CS perturbation `[1,0]`; RRD/MB multiplier1.0001; separate numerical perturbations of the common test and skip-last-update. These reports have no links to retained raw/TRX. According to the parent, the package handed over by the user contained commit subjects without raw paths. A targeted inventory of `TestResults`, `.tmp`, `.codex-test-temp` found no numerical repair log27.10. **These are author-reported mutation results, not runs independently checked here; the absence of found files does not prove that the author did not run them.** A search of the whole file system was not performed.

The CS caller connection is confirmed by the source [CausalSelfAttention.cs:280](C:/Projects/llm_mvp_core/03.TransformerModel/Layers/CausalSelfAttention.cs:280); rectangular WithPast:310 stays MatMul. The suggestion «the old consumer remained in the current source» was not confirmed. But a deliberate corruption of the result of the current `CausalScores` and a return of the consumer to the old dense kernel are different counterexamples: the numerical equality of two model paths does not by itself prove that the loss of the resource optimisation must fail the test. This is a coverage limit, not a newly found error of the current caller.

## 6. Limited independent check of two findings of the parent

Under a separate bounded order of the parent, the named tests and owners were read. Below is a review of its findings, not a new series of runtime checks by this researcher.

### IM — the body oracle checks only the route: confirmed, P1

[OrchestrationPlanTests.cs:266](C:/Projects/llm_mvp_core/Tests/OrchestrationPlanTests.cs:266), lines 266–298, claims the delivery of the body after restore, but checks `flow_ref=FLOW-33` and the absence of other FlowRefs. [TrainedRouteComposerUnit:19](C:/Projects/llm_mvp_core/42.ProjectWikiDomain/TrainedRouteComposerUnit.cs:19) creates this header from `grounding.FlowRef`; independently, :34 calls `SerializeChosen`, and :86–88 adds the chosen FlowRef/title/PlanText.

**Counterexample, not run:** remove only `chosen.PlanText` from SerializeChosen:88. The header, the chosen route, the title and the absence of other flows' IDs stay; the body disappears; the new Fact stays satisfied. This is more precise than the mutation «replace the whole body with another flow's body», which the presence of another flow's ID can indeed detect.

**Future edit:** in this Fact, pin independent content lines/steps of the expected `Chosen.PlanText` from the training source for FLOW-33; if needed, two separate payloads of one FlowRef in different versions. Check the restored body, not only the headers. **Acceptance:** removing only PlanText while the IDs are intact fails the body assertion; the original consumer passes. An actual corruption of the production body has not been established.

### BPE — the 1×/8× ratio does not protect no-match-copy: confirmed, P2

[BpeWeightedChunkTests.cs:222](C:/Projects/llm_mvp_core/Tests/BpeWeightedChunkTests.cs:222), lines 222–255, counts the Train expense of one and of eight repetitions and requires `eight < once*1.5`. [BpeTokenizer.cs:599](C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:599), lines 599–603, calls MergeChunk over the weighted representatives; no-match :632–633 returns the original list. A targeted reading and a search for `Same/ReferenceEquals/MergeChunk/GetMethod/Reflection` over the full content of `BpeNoMatchCopyTests.cs` and `BpeWeightedChunkTests.cs` found no reference-identity assertion for this result; a full line-by-line reading of both files is not claimed.

**Counterexample, not run:** return `new List<int>(ids)` instead of `ids` only on no-match. The learned vocabulary/hash/IDs stay the same. With equal representatives and merge passes, the added price Δ falls on both sides 1×/8×. If R≥S>0, `(R+Δ)/(S+Δ)≤R/S`: the relative threshold becomes weaker. The corpus repeats the same word chunks; the difference in the number of single newlines creates no new adjacent pairs. Even without promising an exact number Δ, this test is meant for BW grouping and does not set a budget for the specific FIX-BPE no-copy path.

**Future edit:** add a narrow no-match ownership oracle for the existing private MergeChunk through a controlled test adapter/reflection: an absent pair returns the same list and does not change the data; a present pair gives the required values and separate ownership. This is zero new training. Keep the separate BW1×/8× test and the historical tokenizer SHA; do not replace one with the other. **Acceptance:** the single mutation `return new List<int>(ids)` fails the no-copy oracle with the same semantic gold as before. The presence of the optimisation itself in the product is not disputed; a stable speed-up was not measured.

## 7. Further limited action

The parent may move N1/N2 and the confirmed IM/BPE coverage gaps into the common repair plan with exact owners. R2/R3 must be closed on the basis of the former concrete source findings, keeping the open native historical/resource programmes. New numerical product deltas are not justified by this review.

This document is a research deliverable. Neither the test repair, nor a new qualification, nor the proposed negative controls were performed by it, and they are not authorised automatically. A run requires a direct order of the user within a fixed budget.

Honesty check before output:

```text
claim_scope: 2 numerical evidence findings; narrow R2/R3 source closure; review of 2 parent findings
evidence_scope: actual source/diffs and retained historical data; no new runtime runs
count_claimed: 1 worker packet, not N passes
independent_evidence_count: source, specified commits and retained files named above; not test cycles
subagent_id_or_NONE: /root/repair_numerical_audit; no nested subagent
downgrade_needed: full native qualification and mutation-run success are not claimed
```
