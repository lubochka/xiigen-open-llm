# Diagnostic cards: mandatory training and the check of TTQ02

Date: 2026-10-27. Worker: `/root/repair_numerical_audit`. The phase is READ_ONLY_RESEARCH + the assigned Markdown. In this work build, tests, inference, training or experiment hosts were not launched; the sources, git and the saved results were read. The programmes below are future assignments, not performed experiments.

In ten new active P passports the permission of a zero learning budget is replaced by real native training with finite doses. Counting the historical P25 alias, which wrongly allowed skipping the new learning programme, 11 permissions are affected: 10 new PRIMARY and 1 old alias. [Document 36](../36-diagnostic-learning-programmes.md) contains the common table of recipes, the accounting of all Forward, the admission chain and the negative controls. This is a change of plans; the results of the new training are not obtained yet.

## What was read and what exactly was fixed

The original studied slice: commit `846144464a856cd3f118bcfc0165c8117b06c167`, containing TTQ02. During the reading the checkout moved through other people's commits via `25fa8a1aca58612010dcb9caa3e646930a49bda0` to `75107af930a1d4c55d60fa8a4ef7c01643f13cb0`. The worker did not do staging/commit/push. The historical wordings below refer to the original slice, and are not attributed to the already fixed file.

First the [active executor](../prompts/P-SERIES-CONTINUE-executor.md) was read in full, then 51 lines of [contract 34](../34-P-experiment-execution-contract.md). On the original slice executor:18 said "For a reader after training a new Train is not needed", contract 34:30 — "For a reader-only experiment a provenly trained S0 is enough". Luba's direct clarification requires real training in each new programme; an old trained checkpoint can be the start. The parent fixes these common surfaces, the index and the TTQ card; this worker did not edit them.

In the directory 125 P cards were found. For all 125 the top passport fields/the results of the targeted search for exceptions were read; the top passports of the ten rows below, the donor recipes and the named native sources were analysed fully and by address. This is not a full reading of each historical appendix and not 125 independent experimental checks. AGENTS/CLAUDE and the applicable repo skills were read by address; I do not claim a full reload of all big documents.

| ID / family | The former permission in the active passport, line14 of the original slice | The new learning programme and the exact budget | What this does not prove yet |
|---|---|---|---|
| P08 / sampling boundary | 0 updates; a ban on the common before/after learning loop | H64-RD: T1,T2,T1,T2, AdamW400→404, LR.001;12 Forward/4 Backward/12 samples | The quality of sampling does not follow from a change of the support |
| P09 / cache/full | 0 updates; only 12 reader Forward | H64-RD;≤20 Forward/4 Backward, cache/full on the common S1 | A match of the reader does not prove generalization |
| P75 / residual | Updates0,4prefill | H64-RD;12 Forward/4 Backward/12 samples | A controlled residual draw does not estimate the real frequency |
| P81 / input conditioning | Updates0; native reader "without training" | H64-RD;≤20 Forward/4 Backward;4 before and 6 after prompts | One trained sign does not prove a two-way dependence on the input |
| P99 / unknown ID | Updates0; only 4prefill and 16decode | H64-RD;12 Forward/4 Backward/16decode attempts | The fault ID256 is introduced experimentally; natural generation is not claimed |
| P100 / ties | Updates0;4Forward/12samples | H64-RD;12 Forward/4 Backward/12samples | In the absence of ties in the actual logits an effect on the actual answers is not proven |
| P10 / composed gradient | 0 updates; FD without the optimizer | Native DPO T1, fresh AdamW0→1;≤36 Forward/4 Backward (2train+2control)/12FD evaluations | FD proves the derivative of a concrete scalar, and not a semantic gain |
| P14 / per-side provenance | 0 updates; roundtrip/materialization without consumption | Native StepVector on the actual materialized T2 pair;≤2updates/4Backward/20Forward, the B update is mandatory | Keeping provenance and the quality of the model have different verdicts |
| P57 / semantic measurement | 0Train/0Load/0Flow; immutable old B-after outputs | Original P125 native B Train:1call/8lessons/48Flow/104scorer verdicts | An improvement of the scorer is not called an improvement of the model |
| P102 / teacher forcing | Updates0; only restore/read | Original AGC1 single DPO update from H512 S0;≤192Forward/2Backward;4rollouts≤46tokens | Teacher-forced accuracy does not replace the own answer |

In the cards the current budget/start/native paragraphs themselves were replaced; this is not only a top caveat. The historicals below PRIMARY are kept as history, and not as a zero-training permission. At the readback all ten passports have the link 36; the former forms `0 updates`, `Updates0`, `0 Train/0Load`, the ban before/after, `без новых updates` (without new updates) and `Только restore/read` (Only …) are absent in these active sections. This text readback confirms the contract of the document, not the readiness of the runtime host.

**An addition about P25; the owner of the edit is the parent.** The old P25-enru-cold-01 did 0Train/24Flow. Its historical readback is kept; using this alias as a permission to skip the new programme is not allowed. The parent assigns [P25-LEARNED-RESTORE-02](../cards/P25-cold-restore.md), a separate Q125 without renumbering the former 124: the same MEMORY-B writer,1Train/8lessons,24cold-before+24afterTrain+save/load fresh+24afterRestore=72Flow. Neural updates are not applicable; historical19/24 is not raised and does not replace the new result. This worker did not edit P25/index; the row records the agreed new setup, not its execution.

## The original sources, compatibility and the meaning of training

| Source / recipe | Confirmed by reading | Application and limit |
|---|---|---|
| [RD01 Program.cs:118](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RD01/a001/Program.cs:118), :141–142, :325–354 | H64 SFT400 preparation, acquisition predicate false→true; original continuation4, LR.001, T1/T2, AdamW .9/.95/1e-8 decay0, total404 | Six reader cards continue the checked bundle without a new 400 bootstrap; the restored moments400 and RNG are needed; a fresh AdamW0 changes the programme |
| [AGC1 bridge:525](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/Common/ContinuousLearning/AgcExperimentBridge.cs:525), :548; [DpoTrainer:363](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/Common/DPO/DpoTrainer.cs:363) | Fresh DPO optimizer0, single StepVector, LR1e-5, decay.01; the SFT moments are not imported | P10/P14 use this native learning mechanism in a new explicitly assigned H64 setup; this is not an original H64 DPO run that existed. P102 continues the original H512 |
| [AGC1 bridge:1007](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/Common/ContinuousLearning/AgcExperimentBridge.cs:1007), :456 | The original reference stays the canonical B0; only the policy is loaded S0 | P102 keeps this difference. A common reference S0 would change the DPO loss; such a substitution is removed in the final recipe |
| [AGC1 bridge:760](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/AGC1/Common/ContinuousLearning/AgcExperimentBridge.cs:760), :484–548 | Rich pairs→governance→content authority→exact material; recipient/profile; server-owned lease; mutation capability; CreateForProjectLora→StepVector | The whole regular chain is written in 36. A public constructor without a capability does not equal the available native path. P14 keeps the actual LocalModel rejected; it does not copy both AGC1 DeterministicGenerator constants |
| [P125 harness:48](../results/2026-10-18/P125-enru-memory-01/harness/Program.cs:48), :61–76 | One B TrainStructuredBatchAsync,8rows, promoted owner, ordinary Flow; this is real memory training | P57 repeats only the needed B trajectory from an empty state. Neural optimizer/LR are not applicable; the old snapshot stays evidence of the historical training |

Restore is enough to prove the origin of the starting state, for a separate check of the integrity of the checkpoint and for a historical readback. In a new experimental programme it is not enough instead of the assigned training. The H64 preparation proves the acquired T1, and not T2/EXAM; the H512 preparation is one postfix lesson, and not x20. If there is no such evidence or the bundle did not match, the row must not be closed with a random 0→0: a repetition of the original preparation with the former acquisition gate, a separate budget and a launch permission is needed.

In the other viewed passport fields the word "frozen" or neural updates0 does not automatically mean the absence of training:

| Family/ID | Why it is not included in the ten zero-training exceptions |
|---|---|
| P23/P69/P92/P115 | Random/frozen neural encoder is combined with a real native memory fit; this is memory training, and not neural network training |
| P56 | A trainable rule; the neural optimizer is not its writer |
| P62 | Two lessons are already part of the new programme; further reading is not obliged to train again |
| P76 / P110 | The common learning part of 400 / 2400updates exists; zero additional steps in the reader do not zero it |
| P86 | The historical component was without training; the new primary sets 1update/arm |
| P95/P97 | Two native fits of 2rows each; separate frozen units do not cancel the fit |
| P123/P124 | The native KNN fit is a learning mechanism; scaffold diagnostics separately |
| P125 and the historical P25 readback | P125 B/C have real native lessons; the later Load/Flow0Train reads the already trained memory. The historical result is not erased. But the new P25 must not be closed by the old zero-training alias: a separate P25-LEARNED-RESTORE-02 with a real Train is assigned to it |

This table is an analysis of the found wordings, not a claim about the sufficiency of the quality of all the other 115 programmes.

## TTQ02 / Q001: what the commit8461444 confirms

Read: local git show, [host](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/Program.cs), [report](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/report.md), metrics.json, training-progress.json, per-position.json, before-correction records and run.log. The original [N63CollisionProbe:117–150](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning/N63CollisionProbe.cs:117) were compared. The facts of execution belong to a saved run of someone else; the worker did not reproduce it.

| The checked claim | Source/raw | The narrow conclusion |
|---|---|---|
| The real original training was repeated | TTQ host:349–389; original N63:117–150: train IDs Encode(prompt+LF+chosen), LR.003, batch1, seq2048, max60, checkEvery10, AdamW .9/.95/.01/1e-8, clip1;60 loss entries and 6 progress records | The code calls the native Trainer and the saved records agree with 60updates. There is no new independent runtime proof here |
| The stop predicate is fixed to the original | The original checks the exact DPO ChosenIds/response mask; TTQ:379–389 exact read; before-correction:10losses,1progress, T1=21/23 | The joint training framing and the exact DPO exam are different; joint23/23 does not mean exact23/23. The fixed run ends at the 60 limit, because exact22/23 |
| A non-empty change on TRAIN | Exact per-position after:22 correct of 23 against 0 before, terminal true; loss7.759556→.00084102585 | A real partial learning of the training row; there is no full correct response23/23 |
| Transfer and control | Same-rule-other-name0→0/29, unrelated0→2/21; for both terminal false | 0→0 is not retention/transfer. The qualification terminal≥2rows is not passed: 1/3 |
| Reader indexing | In 18 saved panels (3states×2views×3rows) the sum of correct equals the stored correct_tokens; predicting_row=target_index−1; exactly 1terminal per row | The internal consistency of the raw is confirmed by parsing the JSON; the logits were not recomputed |
| The match of the trained and saved_auth | Digest `9dc0eb81b270357869b17513bc483387e8b24367dbbab193a4699bb5fc9f3804`; exact/joint per-position counts match | The projection of the parameters described below matched by the record of the run; this is not a full checkpoint/optimizer/RNG byte identity |

**TTQ-F1, P2: an incomplete cost counter.** [Program.cs:260](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/Program.cs:260) increases `forwards` only in ReadRow; [Trainer.cs:117](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:117) performs one more Forward/Backward/optimizer for each TrainSupervisedNextTokenStep. Therefore the corrected run:24 diagnostic +60 training =84total Forward,60Backward,60updates. The saved before-correction:19diagnostic +10training =29Forward,10Backward/updates. The two saved results together:113Forward,70Backward/updates; do not confuse with one corrected run. Report:95 and the commit «24 прямых прохода» (24 forward passes) without the scope of the counter undercount the training.

A logical counterexample without a launch: increase maxUpdates at an unchanged number of ReadRow; the training cost grows; the field forwards_performed does not include it. The existing oracle checks the positions and the match of values, not the accounting of Trainer calls. A future edit host/report: separate diagnosticForward,trainingForward,totalForward,backward,updates with a sum invariant; keep the attempt identity and a separate ledger of repetitions. Acceptance: the current saved records are explained by 84 and 29, and 24 stays an honest diagnostic count. The product source does not need to be changed for this; someone else's TTQ host/report was not edited now.

**TTQ-F2, P2: "bytewise state" is wider than StateDigest.** [Program.cs:185–195](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02/Program.cs:185) writes in a row only the float Data from GetCheckpointParameterEntries. The digest has no parameter names/shapes/RequiresGrad, optimizer moments/step, RNG, tokenizer/config. Report:32/117/130 and the commit extend it to state byte identity.

A logical counterexample without a launch: two objects with identical parameter Data and different AdamW moments or RNG cursor have the same StateDigest. The existing oracle compares exactly this projection and the panel scores, therefore it does not catch such a variant. A future edit: name the field parameter_data_digest and limit the conclusion to this comparison; for a separate full-state claim keep and compare the named tensors/metadata, optimizer schema+keys+step+moments, RNG entries and bundle identities. Acceptance: either a narrow honest wording without a full-state claim, or independent comparable artifacts of all named components. The current fresh trained checkpoint/optimizer/RNG bundle is not provided in the result inventory; their independent byte comparison was not performed here.

An additional refinement of the report: lines 129/142 "launched once" may describe the corrected launch, but a separate before-correction learning result is kept next to it. One should explicitly name this scope and the two observed training outcomes; do not erase the first one and do not count 70updates as the budget of the single corrected run.

The right outcome of Q001: the result is recorded, training is really present in the saved evidence, qualification FAIL1/3. This is not an unlaunched experiment and not a PASS. The new zero-training TTQ passport required a fix; the parent owns it and the queue.

## Handover and limits

The worker changed only the 10 listed P cards, 36 and this review; it did not change product/runner/dataset/weights and did not launch runtime. The parent edits the common contracts/index/prompts, the TTQ card and the common audit. This package does not claim 125 completed cycles, independent reruns or an all-state proof.

Open future work: implement the assigned hosts inside H with a real native writer/admission, execute only at a direct permission, keep full training/reader receipts and accept negative results without topping up the dose. After a simple change of Markdown the execution status stays SHALL_IMPLEMENT, and acquisition/retention unchecked for the new programmes.

