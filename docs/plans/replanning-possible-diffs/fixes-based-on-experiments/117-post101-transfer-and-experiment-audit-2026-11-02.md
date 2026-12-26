# Audit of the transfers and of the execution of P93–P101, 2 November 2026

<!-- POST102-AUDIT-2026-11-02:START -->
## The boundary of this historical slice

This document preserves the results of the audit after P101. Later P102, the MethodKnn distance tie fix and Q127–Q130 were published; their new check and the statuses in force are in [120](120-post102-transfer-and-executor-audit-2026-11-02.md), the clarified remainder is in [121](121-post102-addressed-repair-plan-2026-11-02.md). The former 101/25/126 are not recounted here in retrospect. The current queue is 103recorded/27designed out of 130, NEXTQ104; below the original proofs and the plan of its own date are preserved.
<!-- POST102-AUDIT-2026-11-02:END -->


## What is corrected and what still requires work

The last commits close several concrete defects, but not the whole chain of the transfer of an experiment into an ordinary product call. The new unscaled loss is already read by both convergence guards; HNSW checks the levels of the neighbours and the maximum depth; the additional inputs of the launch are reconciled again before the child process. These works must not be assigned again as missing.

Other limits persist: ordinary decoding can hide an unknown token number; the mean over the training steps is called the final result and takes part in two publication thresholds; a translation batch can partly change the live memory before the refusal; the search finishes a level and limits the candidates before the full admission of the ordinary reader. The candidate filter from P101 is admissible only for its one-token ASCII contract: a global rule `tokenId < 128` in a byte vocabulary would exclude Russian, Hebrew and other multi-byte answers.

**The plan in force:** [118-post101-addressed-repair-plan-2026-11-02.md](118-post101-addressed-repair-plan-2026-11-02.md). **The changed cards:** [119-post101-card-hardening-and-coverage-2026-11-02.md](119-post101-card-hardening-and-coverage-2026-11-02.md). The previous 113–116 preserve historical proofs; their OPEN/DONE and the former NEXT refer to the slices stated there. Below every conclusion is assigned its own level of confirmation.

## 1. The slice, the sources and the method of the check

The main source: `lubochka/llm_mvp_core@3194310941c428ef9a5e643c4dc9d7ad7d15447e`, branch `codex/dpo-implementation`. Planning: `lubochka/xiigen-planning@6ed289b26ce198e16890fe4c7dd6b0ae55f885d9`, branch `llm_plan3`. The changes of 24 commits after audit 116, the current producers/readers of the affected contracts and the published results P9301–P10101 were considered. This is an addressed audit of the listed chains, not a certificate for all files of the project and all 271 experiment cards.

The text sources are reconciled with the Git blob of the chosen commit. The saved answers, gold, transitions of the rows, counters, the upper boundary of the capacity of the corpus and 70 combinations of the tie control were recounted independently. For the old risks the current owners and the ordinary calling paths were read separately. The independent participant `/root/audit_method` checked the old risks and nine new experiments; its notes and recount are included in [experiments-v2/_audits/2026-11-02-post101-transfer-audit](../../../../experiments-v2/_audits/2026-11-02-post101-transfer-audit/README.md).

**In this check:** new Train/optimizer updates: 0; new .NET/PowerShell builds and native product tests: 0. Only a Python recount of the saved JSON, of the arithmetic counterexamples and of the integrity of the documents was executed. The environment has no `dotnet`/`pwsh`. A saved launch of the author is designated precisely as saved, a written test as written, a conclusion from the code as a conclusion from the code. The two non-UTF8 stdout files of P94/P97 are not used as the primary source of numbers. The binary checkpoints are present in the remote tree; their content is not deserialized in this audit. The local absence of a binary payload is not a loss of the state.

## 2. Essential open limits of the transfer

### A101-01. The correction of the end of the answer does not eliminate the silent loss of a token

In [BpeTokenizer](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/01.Tokenizer/BpeTokenizer.cs) `EosToken` now equals `null`, and [TextGenerator](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/09.Inference/TextGenerator.cs) takes the special end of the answer only from the explicit `verifiedEosToken`. This is a right separate transfer of commit `3194310941c4`.

However, `Decode` still replaces an unknown ID with `Array.Empty<byte>()`. The check of the admissibility of IDs in the generator is switched on only for the detailed path. Consequently, the ordinary `Generate` and the direct `Decode` did not receive the same contract. In the saved P99 eight insertions of an unknown ID do not change the visible correct text; all eight must be visible to the caller as a refusal/error of decoding, not as a literally correct result. An artificial model with non-matching vocab 2048/336 shows the reachability of the ordinary path; this is not a measurement of the frequency in trained operation.

**Correction and acceptance:** A101-R1 is a single checkable decoding boundary, an explicit unknown ID and its position, a refusal before the publication of a partial answer; the ordinary and the detailed path; positive controls of a correct composition of bytes. The coincidence of the final string with gold is by itself not sufficient.

### A101-02. The one-token filter of P101 must not be transferred to the whole of UTF-8

[P101 Program](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/experiments-v2/RP01-MICRO/P10101/Program.cs) selects the admissible one-token answers of the byte vocabulary by the condition `tokenId < 0x80`. In the assigned experiment the answer is one ASCII operator. In ordinary text `Я` (the letter Ya) is encoded by the bytes `[208,175]`, `א` by `[215,144]`, `🙂` by `[240,159,153,130]`; every full stream is correct, but such a filter excludes all its bytes. This is a provable limit of the candidate, **not an introduced regression of the current Sampler**.

**Correction and acceptance:** A101-R2: first determine the contract of the stream and of the terminal policy. The validity is checked by the accumulated UTF-8 prefix and the finished answer, not by the independent decodability of every token. Check Russian, Hebrew, emoji, a split multi-byte character, a wrong sequence and an end on an unfinished prefix. Neither a global ASCII whitelist nor a hidden additional generation beyond maxTokens is assigned by this audit.

### A101-03. The Final fields in the Wiki report contain the mean of the trajectory

[ProjectWikiDpoMetricRunner](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs) collects the metrics of `StepMany`, then computes `sum(metric * PairCount) / sum(PairCount)`. The weight by the number of pairs is correct; the former suspicion about a mixing of scales is not confirmed by this computation. But the mean is written into `FinalLoss`, `FinalAccuracy`, `FinalRewardMargin` from [the model of the report](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/42.ProjectWikiDomain/ProjectWikiDomainModels.cs). The metrics of a step describe the computation before the update; the mean of the trajectory does not measure the final checkpoint.

The fields are really read by the thresholds of [CrossStackBusinessFlowGraphTrainingPipeline](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/42.ProjectWikiDomain/CrossStackBusinessFlowGraphTrainingPipeline.cs) and [ManifestPublisher](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/42.ProjectWikiDomain/CrossStackBusinessFlowGraphManifestPublisher.cs); they also spread through the report adapters. This is not only an unfortunate name of a field. With equal weights the accuracy `[1,1,1,0]` gives a mean of 0.75, and `[0,0,0,1]` gives 0.25: a threshold on the mean can decide the opposite of the last measurement. These are arithmetic witnesses with the other admission conditions fixed, **not a claim that a historical wrong publication was found**. Even the last metric of a step does not yet replace a new reading of the final state.

**Correction and acceptance:** A101-R3: separate trajectory mean, last-step-pre-update and final-state-evaluation; the final state is read on the fixed TRAIN/EXAM without new updates. Choose the metric for every consumer explicitly. The saved old Final must not be renamed into a "measured final" without a migration note.

### A101-04. RF01: a refusal of a batch is possible after a partial write

[TranslationMachine](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/27.TranslationDomain/TranslationMachine.cs) checks the syntax of JSON beforehand, then trains the live units and only after that evaluates held-out. The valid JSON `42` instead of the expected `ExecutorInput` passes the syntactic look-through, but can fail at deserialization after the first correct lesson has been written. An error of the late held-out has the same limit. This is a static counterexample by the current owners, not a new native run.

**Correction and acceptance:** preserve RF01, choose a staging of the whole changed batch and a single publication after typed validation, the training and held-out. Check memory/history/readiness/version/answers right after the refusal and before any restore. Separate cases: a wrong type of a late row, an error of the trainer, a cancellation, a late held-out and a version conflict. Leave the old syntactic guard as a useful early check.

### A101-05. RF06: two different premature completions of the search

In [TranslationUnitContracts](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/27.TranslationDomain/TranslationUnitContracts.cs) `Take(k)` precedes `ApplyCandidatePredicate`: five unsuitable results can hide a sixth suitable one. Besides, the cascade finishes the full-tier at the source threshold 0.35, whereas [the ordinary EN→RU executor](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/27.TranslationDomain/TranslationTrainedUnits.cs) later requires 0.60. A candidate of 0.50 closes the full-tier, then it is discarded by the caller; the suitable prefix of 1.00 is not visited. Moving the targetPredicate before Take is not enough by itself.

**Correction and acceptance:** the full admission of the ordinary reader must take part in the completion of the tier and in the cap. Logical aliases of one lesson do not count as independent votes. Two separate negative witnesses are needed, and the priority of a really suitable full-tier must be preserved. The ordinary executor must receive the result without a bypass through exact/phrase/wordmap.

### A101-06. RF02: the rehash is already done, the identity of the actually read bytes is still a separate task

[New-RunBinding](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/experiments-v2/_runners/run-binding/New-RunBinding.ps1) now reconciles the required/optional/extra inputs before the child. The saved test with a real child Reader confirms the reading of the declared bytes in its fixture; the checker of malformed claims is corrected too. These changes are useful and do not require a repeated implementation.

What remains is the interval between the check and the reading, and also the MSBuild instance identity: the queue of the source closure keeps path/depth, visited is bound to the path, the evaluation explicitly passes Configuration, but not the full set of effective ProjectReference properties. Two instances of one project with different properties are not equal to one path. The full chain New-RunBinding→MSBuild→child is not confirmed by a manual phase6fixture. On this slice the ordinary callers that were found do not yet present non-empty optional/extra; the risk of the API is not presented as proven damage of past experiments.

**Correction and acceptance:** RF02d-residual is the chosen immutable snapshot/owned-handle contract before the consumption; RF02a is the keyed evaluated instance `(path, effective properties)`; RF02b/c is the semantic admission of the terminal and the full accounting of the attempts. Separately keep the unchanged/missing/changed controls that have already been passed.

### A101-07. Remainders of the ordinary consumers

**RF05a:** the zero-overlap guard of the router already works in the source. The unweighted vote k5 can still give the exact CODE_Q to a distant majority; on the seven seed lessons the source-derived computation gives 4/7, and a permutation changes the disputed choice. This is not a new native accuracy. An explicit rule for an exact match/for conflicts, all seven controls and a trace of the ordinary wrapper up to its confidence are needed; the static seed memory is not equal to the whole architecture of learned routing.

**P98 producer→consumer:** `BpeTokenizer.Train` returns the size/reason of the completion, but [BuildTokenizer of the ordinary trainer](https://github.com/lubochka/llm_mvp_core/blob/3194310941c428ef9a5e643c4dc9d7ad7d15447e/18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs) ignores the result for now. It must not be claimed that its concrete corpus necessarily falls short of 512; a gap of observability is confirmed, not a concrete refusal of this training string. An unreachable request is admissible for a small corpus: an honest outcome and a chosen policy are required, not a universal exception.

**P83:** the main expression-body extractor is corrected. The scoped target with a separate Body-only contract is a separate extension; it does not cancel the transfer that is done. The ordinary caller acceptance with a real assembly is not yet closed by structural component tests.

## 3. What is already executed in the sources

| Change | Confirmed boundary | What must not yet be ascribed to this commit |
|---|---|---|
| P89, `49a7a3876f61` + `cf84528f4523` | UnscaledLoss is accumulated row by row; `LogicalDpoTrainingUnit` and the checkpoint bridge read it | A new native acceptance of the whole pair producer/ordinary consumer was not performed here; the historical P89 was cold optimizer0, 3 updates each, without a saving |
| HNSW, `7fef16e51b71` | Load refuses when the level of a neighbouring node is absent and when MaxLevel is not global; the EfConstruction guard is preserved | The written native test and the old 12/12 search answers are not equal to a new acceptance of the whole loading/continuation |
| Run binding, `2bf86c0c6352`, `7796a35697e8` | A repeated fingerprint of optional/extra; the saved real child reads the declared bytes | The frozen consumption and the full MSBuild entry remain separate |
| Claim checker, `c96e10d98622` | The saved 8 malformed fixtures no longer crash the checker | This is not a proof of the completeness of all formats/of all malicious inputs |
| Missing metrics, `024860a3caa6` | LastLoss/LastAccuracy nullable, an absence is not replaced by zero | A new ordinary zero-update scenario is not proven; nullable by itself does not measure a value |
| BPE outcome, `2d9f58cea93d` | Requested/achieved/merge count/exit reason are returned by the producer | All old callers can ignore the return; the observability of the ordinary flow is still needed |
| Confidence, `09219dc7cdb7` | `UseLowConfidenceLessonSignal`; the obsolete alias addresses the same state; the answer and the warning are preserved | The threshold does not become a promised minimum confidence or an automatic refusal |
| EOS, `3194310941c4` | BPE does not invent an EOS; the generator uses an explicitly passed end | The unknown ID and the UTF-8 stream are other duties |

The RNG step0 as a marker of an absent state is not declared a new measurement: the suspicion is refuted by the current contract of the reader. A lawful sentinel must not be corrected as "a zero unknown measurement". Likewise, the correct mean over the number of pairs does not need a replacement of the formula because of the wrong name Final.

## 4. Check of the nine new experiments

In the table "recorded" means that results are present. This is not a universal PASS, not a proof of all original subcases and not a permission for a transfer.

| Experiment | What the recount of the saved data confirms | The exact limit of the conclusion |
|---|---|---|
| P93 | 12/12 answers are right, 4 warnings below 0.70; DEV8/8 and EXAM4/4 | PAV fits0, transforms0. The calibrator is not trained; the distinguishing of right/wrong answers is not evaluated. Warning+answer is not an abstention |
| P94 | Complete sets 3/5→5/5; lost references 2→0; the same neighbours/confidence 5/5 | 4 retention and 1 held-out row; a simple rule by words also gives 5/5. The contract of the set is improved, an advantage of the training over the rule is not shown |
| P95 | The executed choice Retry/Stop2/4→4/4; the change of the memory really reached Flow | The structural keys repeat; a simple rule coincides. This is a transfer of a correction of a known relation, not a generalization to an unknown class |
| P96 | All three arms 12/12; 24started=24awaited in each; lost 0; max concurrency1/2/1; trivial rule12/12 | The synchronous unit under an async signature gave no speed-up from two copies; B-fixed eliminates the measured superfluous resource. Cancellation/quota/late-result belong to other subcases. A general limit of async orchestration is not proven |
| P97 | The final sink 5/10→10/10, the corrected arm 10/10; two unlawful graphs are rejected before the execution | A simple rule gives the same. The memory of the order answers 10/10 even in A, therefore its answer must not be replaced by the quality of the sink |
| P98 | The requests 629/2048 gave the same 336 tokens/80 merges; 20/20 round-trip in each arm | The upper boundary of the corpus, 393, is below both requests; a comparison of a larger actual capacity did not take place. 6 Train and the additional readings are taken into account |
| P99 | 16 lawful streams are preserved; 8 unknown-ID are hidden by the product Decode and rejected by the corrected copy | The BPE diagnostics and the reachability of the generator were performed. The original neural segment was not executed; the budget records a late change of the task on the basis of P98. The card must explicitly link this replacement with the status |
| P100 | 4 real updates; learned panel2/4; boundary ties0; in 70 synthetic 4-of-8 controls strict-K admits the IDs with the frequencies 35,35,30,22,13,5,0,0 | The bias is proven on the tie controls; two IDs are unreachable precisely in this panel. The four learned readings did not show an actual boundary tie; no general quality win is established |
| P101 | 100 updates400→500; exact over checkpoints0/10/25/50/100 =2/2/1/1/2 of 4; TRAIN1/2→2/2, EXAM1/2→0/2 | T2 is acquired, E2 is lost; the total 2/4 hides the regression. The product Step refused at the admission; the updates were made by DpoStepCopy with native computing parts, not by the standard Step |

The primary JSON and the programs are in `experiments-v2/RP01-MICRO/P9301` … `P10101`; the exact used files and Git/SHA256 are listed in the audit manifest. An addressed current conclusion is added to every card, and the original passport and raw are preserved.

## 5. Corrections of the precision of the explanations

1. **The loss with individual scales.** For the weights `(0.5,0.5)`, loss `(0.2,0.8)`, Signal `(1,2)` the results are weighted0.9, unscaled0.5, a false division 0.6. The error 0.1/0.5 = **20%**, and not 40%. The numbers in the oracle are right; its line in words and the repetition in `required-changes.md`/`docs/projects/11-dpo.md` are erroneous. The current documents are corrected; the historical oracle-output is preserved with this correction. This does not refute the correctness of the new formula UnscaledLoss.
2. **P101 objective parity.** The writer compares product.Loss with copy.Loss, although the copy multiplies it by 13/12. For all five checkpoints product.Loss coincides with copy.UnscaledLoss up to the saved precision; the four other fields also coincide. Therefore the right conclusion is "the reconciliation of the objective metrics is confirmed on the same quantities; the reconciliation of gradients/updates with the native Step was not performed". This must not be turned into a full attestation of the copy, and the historical false must not be rewritten without a separate hash-bound correction.
3. **P101 causality of the optimizer.** `mean(abs(w_end-w_start))/steps` is the mean final displacement per number of steps, not the mean size of a separate step. With the movements `+1,-1` the first quantity is 0, the second is 1. Endpoints alone do not prove a suppression by the second moment and a change of the sign of the gradient. These are admissible hypotheses that need a separate control; no new training is assigned for the sake of explaining an old report.
4. **P93 one-class DEV.** The empirical share of successes is defined and equals 1; the monotone constant 1 has Brier0 on this panel. What stays undefined is the benefit of distinguishing errors and the transferability of the calibration to errors. The wording "the empirical probability is not defined" is too strong. The recorded refusal to train PAV is not replaced by a new fit.
5. **P100 frequency and JIT.** "Approximately 47%" in the explanation of the two-candidate distribution is a computed probability, not a measured frequency of failures. By the saved logits the probability of byte182 is approximately 46.0–46.1% with the named settings; this is not an observed frequency. In P96/P97/P100 the difference of the first/next timing does not prove JIT as the only cause: a warm-up and an order of measurement are needed. The saved times remain a fact of their own protocol; the causal attribution is lowered to an assumption.

The corrections are a new qualification over unchanged primary data. The historical reports, stdout, model weights and optimizer/RNG files are not rewritten. For a future writer a correction contains the target digest, the previous conclusion, the new conclusion and the exact ground; it does not turn a derived number into a directly measured one.

## 6. States, budget and the ordinary reader

P101 really started from the recorded optimizer400 and reached 500; P89 actually started from 0. A common folder S0 or the word restore do not prove the equality of optimizer/moments/scheduler/RNG. For P101 the additional reading repair agrees with main by five recorded weight hashes, token IDs, texts and logits `+/-`; this is a check of saved evidence, not a new loading of the binary files by this auditor.

The full expense includes the preparatory Fit, the control queries, the failed builds, the repeated readings and the diagnostic calls. For example, P94 has the main node calls 4/6 and the additional 1/2, and P99 has 6 BPE Train with the original plan of 4. These expenses are visible in raw and must not disappear from the summary; a recorded change of the task is not declared unauthorized only because of a discrepancy with the initial number. In P94–P97 a separate BPETrain of the twin vocabulary is visible in the program and in the description, but not in all common budget tables: memory_fits is correct for the KNN memory and does not denote all learner calls. Separate rows are needed: parent memory fit, the nested BPETrain and the additional twin BPETrain, without a double count of independent programs. "Not measured", "derived from the structure", "measured" remain different sources of a number.

The check of the learned state must reach the subject result: for a Unit, the typed set and the associations; for a Flow, the executed relation; for a Graph, the recorded sink state. The same answer of a trivial rule does not cancel the reality of the training, but limits the proof of its necessity/advantage. A static refusal in an illegal graph does not become an acquired neural network skill.

## 7. Accounting of the execution, the cards and the planning

Nine outdated rows Q093–Q101 are replaced by qualified RESULT_RECORDED. In total on this slice there are **101 recorded /25 designed out of 126 Q**; the next one not yet recorded is **Q102/P102-PRIMARY-01**. The first 92 rows are inherited from the previous reconciliation; they did not pass a new full scientific attestation. P99 is separately marked as a changed scope, P93 as an untrained calibration, P100/P101 with their own limits. The new NEXT is navigation, not a launch within the audit.

[119-post101-card-hardening-and-coverage-2026-11-02.md](119-post101-card-hardening-and-coverage-2026-11-02.md) lists every passport actually changed and the named check. The common contract and the continuation prompt receive short rules about equal scales, an unchanged gold, the distinction of warning/abstention, the object of the training and the ordinary consumer. No block raises the dose of the training or assigns a repetition of an already paid experiment for the sake of correcting a report.

Planning receives a separate current summary and a link to the single core index. The historical local reports and the unconfirmed Q127–Q130 do not become new published assignments.

## 8. The skills applied and the checkability of the plan

The applicable sections of the project skills were used: architecture (`architect-behavior-classifier`), the transition from intent to plan (`intent-to-plan`, `phase-planning`), the check of the plan (`plan-review`, `plan-self-validation`), the check of code/claims (`code-examination`, `generated-code-review`, `claim-verification`), experiments (`experiment-design`, `test-integrity`), prompts (`prompt-patch-authoring`) and understandable communication (`human-readable-architecture-audit`, glossary). This is an addressed reading of the current rules, not a claim of a complete reading of all archives of skills.

Their practical result: a named owner and an ordinary reader for every edit; separate negative/positive witnesses; a decision about the architecture before the implementation; the distinction of source/stored-run/fresh-recomputation; concrete WRONG/CORRECT in the cards. The checkable actions and dependencies are in 118, and the actual checks and their limitations are in the audit evidence. A missing check stays open and is not masked by the number of rows of a table.

## 9. Late reconciliation of the publication: 03714d8

After the main slice a commit appeared, `03714d8f8d220d8653396d0c976fd0d076759afd`: two saved oracle files and an addition to required-changes, without a change of the product. It is preserved completely. The new oracle additionally shows the unreachability of the mask-only repair in the greedy branch and an unused new overload with the old delegate binding. Its 46 checks are saved component evidence, not a new launch by the auditor. The round trip of one token rejects the range rule on a learned BPE, but it also does not replace the multi-token UTF-8 prefix contract. The exact qualification and the byte-by-byte merging of the common registry are in the [publication addition](../../../../experiments-v2/_audits/2026-11-02-post101-transfer-audit/publication-reconciliation.md). NEXT remains Q102.
