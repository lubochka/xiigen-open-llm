# 120. After P102: an audit of the transfer, of the experiment and of the context of the executor

<!-- POST107-ROOT-AUDIT-2026-11-02:START -->
## Refinement after P107: 2 November 2026

This is a **historical slice after P102**. The later state is described in [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md) and [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md): R09 terminal metrics is already implemented; the build of Tests is corrected; the targeted P85/facade remains open. Now 107 recorded/23 future, nextQ108. The other requirements below are preserved in the part that is not closed; the old dates, budgets and results are not rewritten.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


Date: 2 November 2026. **The audit is performed; product repairs and new experiments were not performed by this package.** Checked: core `15745b357e055055ee9bc58b52cc374d90580961` and planning `d03db13dd8a3d4b6323e9d6e8a452f6323b4addd`. [The addressed plan 121](121-post102-addressed-repair-plan-2026-11-02.md), [the coverage 122](122-post102-card-coverage-and-context-2026-11-02.md), [the context of the executor 40](../experimets/40-effective-executor-context-2026-11-02.md).

## The main result

P102 really showed a wrong independent answer about 10 to the exam with 20. One DPO update improved the number of right teacher-forced positions 36→37, but the free text did not change. This narrow result is preserved. However, the report compares different metrics as one quality; the working evaluator differs from the calibrated one; the full canonical gold does not fit into the chosen limit; a part of the explanation of the gradients and a part of the accounting of the execution go beyond the evidence. Therefore **RESULT_RECORDED is preserved; the acceptance and the causal claims are NEEDS_FIX; a new trained ability is not proven**.

The transfer of P85 already changed the real MethodKnn: with an equal number of votes the distance is compared, then the ordinal label. The saved component oracle35/35 supports the change. The standard build/test of the project and the ordinary facade are not checked by this oracle. This is an open acceptance, and not an absent product edit.

## 1. What is checked anew

Compared with the previous audit `ecd0642d` three published commits are checked: P102 `f4de316a`, the transfer of P85 `e7b131f1`, the publication of four cards `15745b35`. Their 72 changed files were obtained by the pinned SHA; the bytes are reconciled with the Git blob hashes: 71 through fetch_file and required-changes.md with a size of 1129939bytes separately through fetch_blob (SHA0d2fbb6f64adf68460b73039de544d625744ccfa). Separately 12 owners of product/runner paths were read anew. The accuracy of P102 is checked by the saved JSON, by the sources of bridge/runner and by the journals; an independent review was performed by one executor. The old P93–P101 are used as a historical support, a full new recomputation of all these experiments is not claimed.

**The agreement before the publication.** After the main audit the commit `c8f3908f372d2597c87a553f539eaed5d8748ba6` with P103 appeared: 27changed files, without product changes. Its new row Q103, the addition to required-changes, host/results and .gitattributes are preserved. The check of P103 is limited here to the intake reconciliation of source/receipt/the main numbers; it is not declared as full as the audit of P102. The details and the exact area are in [concurrent intake](../../../../experiments-v2/_audits/2026-11-02-post102-executor-audit/p103-concurrent-intake.md).

The current Q table: **130 rows, 103 RESULT_RECORDED, 27 DESIGNED_NOT_RUN; the next is Q104/P104-PRIMARY-01**. The four Q127–Q130 are now published, unlike in slice 116. The catalogue contains 275 cards plus the common fixture and the index. This is a check of the composition of the remote tree, not a scientific attestation of 275 experiments. 44 experiment cards and 12 transfer cards are strengthened in an addressed way; all 28 items Q103–Q130 that were future on the original slice are included; by the publication P103 is already recorded, 27 future Q104–Q130 remain. In planning 7 original setups are strengthened. [Matrix 122](122-post102-card-coverage-and-context-2026-11-02.md) lists the exact files and checks.

New Train/inference/.NET/PowerShell/native tests in this audit: **0**. The Python recomputation does not execute C# and does not deserialize the checkpoint payload. The `.bin` in the available snapshot are Git LFS pointers. The saved runs of the authors are not passed off as new runs of ours.

## 2. The independently reproducible results of P102

Sources: [before](../../../../experiments-v2/RP01-MICRO/P10201/results/attempt-0001/before.json), [after](../../../../experiments-v2/RP01-MICRO/P10201/results/attempt-0001/after.json), [arms](../../../../experiments-v2/RP01-MICRO/P10201/results/attempt-0001/arms.json), [report](../../../../experiments-v2/RP01-MICRO/P10201/results/attempt-0001/report.md). The full addresses and the limitation of the method are in the [evidence README](../../../../experiments-v2/_audits/2026-11-02-post102-executor-audit/README.md).

| Observation | Before | After | What exactly is measured |
|---|---:|---:|---|
| TRAIN teacher-forced |46/46|46/46| The sum of the right positions with gold prefixes |
| EXAM teacher-forced |36/47|37/47| Position 21 is acquired, numbering from 0; lost 0 |
| EXAM mean NLL |1.5593541|1.5593718| The saved mean NLL deteriorated by 0.0000177; the full set of logits for a repeated computation of the NLL is not saved |
| EXAM free answer |"It writes 10…"|"It writes 10…"| A wrong number instead of 20; the full text is identical |
| Initial match of the re-encoded EXAM answer |7|7| The length of a continuous prefix; not teacher-forced accuracy |
| Baseline "always the TRAIN sentence" |7|7| The same prefix; no advantage over this baseline was found |
| Optimizer step |0|1| The regular StepVector in the experimental bridge |
| Changed coordinates |—|53248| A field of the saved report and the fingerprint; not a measurement of the nonzero gradient count |

All four independent texts are equal to `It writes 10 because postfix increment assigns the old value to y.`. For TRAIN these are the correct number/law, for EXAM a wrong number. One must not conclude from this one pair that the model can do nothing at all.

## 3. New errors and the limits of the proof

### F102-01. A different correctness function is checked

[Bridge](../../../../experiments-v2/RP01-MICRO/P10201/src/P102TrainingStepBridgeCopy.cs), lines 381–409: the calibration `actual.Trim()==gold`. Lines 682–718: `SemanticAnswerCorrect` receives `receipt.Text.StartsWith(goldSentence)`. The first criterion and the second one are not equivalent. A correct gold with a contradicting tail will pass the working check; a correct paraphrase will not pass. MutationProbe1112–1117 changes/compares a bool, it does not run the corrupted text through the working evaluator.

The correction: one common callable, separate exact/number/law/contradiction/truncation, the calibration and the result call it in the same way. An unsupported wording gets UNJUDGEABLE and not a hidden PASS or an exclusion from the denominator. The four texts that are saved already can be re-evaluated without training; the current conclusion TRAIN1/1, EXAM0/1 will remain. The correcting interpretation is added to this audit; the C# scorer is not changed so far.

### F102-02. Different metrics and an unverified capacity

TF37 is all the matching positions; own7 is a continuous prefix after `Encode(receipt.Text)`. There is no full actual generated ID trace: only the first token73 is actually saved, the other ProducedTokenIds are re-encoded from the text. A simple position-by-position comparison of these re-encoded arrays happens to give 7 here too, but "a fivefold quality" does not follow from two different procedures.

MaxNewTokens46 against the canonical EXAM47 does not allow the assigned full gold to fit in such a representation. All four stop reasons are LENGTH_LIMIT. Without the full vocabulary the absolute impossibility of another segmentation ≤46 is not asserted. The first error of the number arises considerably earlier than the truncation, therefore the cap does not justify the wrong 10. The historical cap/raw are not rewritten. A full trace and a restored readout can become only a separate continuation, bounded in advance, from S0/S1 with additional Train0.

### F102-03. An unsuccessful exit allows a repetition of work that is already paid for

[Runner](../../../../experiments-v2/RP01-MICRO/P10201/Run-Experiment.ps1),9–20 forbids a start only on a successful exit. Bridge191–208 picks the next suffix when a claim exists. There is no check of a live process/stage. Therefore a second process next to the first one and a full repetition after a late failure after the update are possible. The stated build timeout600s in runner72–76 is not implemented by a timer for `Start-Process -Wait`.

**In the historical P102 no double training was found:** the three preceding runtime failures are located in LoadModels before scoring/Train. The finding concerns the admission of a future repeated execution. What is required is one logical claim, a terminal receipt for any error, a saved stage and a recovery from S1 instead of a repeated Train. The mechanism can be checked with a cheap child that has a counter of the side effect, without a model.

### F102-04. The signature of the sources and the price cover only a part of the execution

Six builds took 284.98s in total; there were four runtime entries, three of them early failures. The last successful process took 109.939367s; its 192 Forward agree with the source-derived count, 2 Backward and 1update. Its allocated32188097352bytes are cumulative allocations, not peak987226112bytes. The total CPU/allocations and the full duration of all attempts are UNKNOWN: one of the early terminal times is absent. A violation of the scientific limit 192 is not proven; the full price of the preparation is not contained in the successful runtime.

Manifest6 contains 341 entries and correct hashes of the host's five own files, but it omits the explicitly connected `25.ModelServer/ContinuousLearning/CodeDocumentationGenerationConfiguration.cs` and also the closure of the definitions of ProjectReference/imports. The prebuild glob over 13 directories is not equal to the graph of the build inputs that are really consumed. This is a concrete continuation of RF02, not a proof of substituted inputs. Evaluated project instances and consumed bytes are needed.

### F102-05. The causal explanation is stronger than the data

In [DpoTrainer](../../../../11.DPO/DpoTrainer.cs),1240–1248 the derivative of the log probability over the whole vocabulary contains `oneHot(target)-softmax`. Two selected answers do not mean an absence of a gradient at the other logits. The correct statement: a pair-relative objective does not guarantee a specific third answer/greedy behaviour. The single cause of the generalization error is not established by this experiment.

53248 changed weights are not equal to 53248 nonzero data gradients: AdamW applies decay separately. At the first step the normalized component contains `g/(abs(g)+epsilon)`, and not always exactly learningRate. The raw gradient census is not saved; it cannot be restored from the changed count alone.

"Unnamed" is defined here relative to the full EXAM carrier, including prompt/chosen/rejected. At 10 positions an outsider is above the gold. The TRAIN/non-TRAIN partition4/6 refers to the overall argmax of these positions; for BestUnnamedId it is partition1/9. Both numbers are reproducible under their own definitions. An EXAM-local outsider must not be called a token that was never trained at all.

### F102-06. An unmeasured state is called not applicable

After step1 the fingerprint of the optimizer moments remains the string "not applied before the first step", because null was passed. This is an absence of a measurement by this observer, not a proof of the absence of the moments: a save path exists. The fresh restore and the keyed payload hash remain unverified. In the same way, the preservation of the restored files before/after one successful attempt does not establish the writer of their old damage and does not exclude a conditional failure of this path.

## P103, which arrived before the publication: the result is kept, the additional conclusion is limited

The limited [input check of P103](../../../../experiments-v2/_audits/2026-11-02-post102-executor-audit/p103-concurrent-intake.md) confirms the main A/B: 0→3 recipients, 0/3→3/3 correct named answers, 1/4→4/4 with the unknown taken into account, the preservation of markers1/6. This is a recall of three training texts and routing, not unseen generalization.

The full program is wider than PRIMARY: 12+17=29observations; 6+16=22offered lesson rows, of them 19admitted; 3+12=15 non-empty Unit.Train. Separately there were 1 rejected Train(empty) and 1standalone BPE fit; inside the successful Unit.Train there are another 15 nested BPE fits. From the source of the successful branches 18ExecuteAsync are derived, therefore 29observations must not be called 29model calls. A separately recorded surplus does not mean that the original common budget was kept to.

The check of the "continuation" creates unitThree and a new unitContinued with different unitId, does not pass the first state into the second one and then does not ask the first object. The sizes 3 and 1 refer to independent fits: a measured loss of the former memory, forgetting or restore are not established by this. Statically, the factory Train builds a new memory, but this is a different conclusion. The runner prints 600/900/1800s without an executable timer; stopwatch1273.3265ms does not include the whole build/run/report cost. The Source/receipt intake is not a full repeated audit of the 27 files of this commit. These limitations are added to recorded, without a correction of the raw and without new launches.

## 4. What is really transferred already and what is still open

| Boundary | Current fact by the source | Remainder |
|---|---|---|
| P85 MethodKnn | Count → minimum distance → ordinal label is already in Predict; 35/35 in the saved Roslyn oracle, 4/4 of the corrected queries, 24/24 of the retained ones | A native project test and SemanticCompilerFacade; the oracle compiles the selected .cs directly. Sibling predictors and cutoff ties are separate hypotheses |
| P89 unscaled loss | The producer and both monitors already use the unscaled value | Do not assign the producer again; the extended ordinary acceptance under 118 |
| BPE capacity / EOS | The reached size and the reason are returned; the fabricated EOS is removed | The unknown-token Decode continues to skip an ID silently; a UTF-8 prefix policy is still needed |
| Translation batch | The syntax preflight of the training rows exists | HeldOut is evaluated after the mutations; the JSON type and other late failures do not provide a common atomicity |
| Translation KNN | The target predicate is applied after the capped retrieval; the threshold of the caller comes later than the decision of the tier | All conditions of the admission before the cap/the stop of the tier; a valid sixth and a fallback after an unfit full match |
| Wiki final metrics | The weighted average over the steps is computed correctly | This is a trajectory average passed as Final* into the publication gate; a real final-state readout is needed |
| MethodKnn scoped target | The ordinary expression-body extractor is corrected | ExtractOuterBodyKindBag still returns empty at Body=null; Q130 checks a different path |
| RF02 source binding | The repeated hash extra/optional is already added | The full graph closure and the immutability of the bytes that are really consumed are not closed |

The remainder has concrete owners, failure witnesses and criteria in [121](121-post102-addressed-repair-plan-2026-11-02.md). The correction of MethodKnn must not be transferred to the domain classifier or to all KNN by one search by name.

## 5. Why the former cards turned out to be insufficient

The main start prompt listed four skills, while the mandatory architecture/planning/review remained in other layers. More important is that neither this list nor the promise of an "independent gold" itself connected the rule with a working callable and a counterexample. The old upper blocks still named nextQ102 and 101/25/126, although the table already contained Q102 recorded and Q127–Q130. Such a context makes it possible to fulfil the old task formally and to miss the actual error.

What is corrected: the active entry points, the single package 40, 44 experiment and 12 transfer cards with addressed WRONG/CORRECT/acceptance; seven planning setups are connected with them. In the new cards three missing links and five `file.cs:line` inside href are repaired. The historical blocks are marked with their own date; the factors, the doses, the order and the original scientific raw are kept.

## 6. What to count as the completion of this audit

Completed are the source/evidence review, the documentary correction of the statements, the plan of the product repair and the distribution of the rules to the named cards. The correction of production and the acceptance of the native tests remain future actions. The full catalogue is not declared checked by the fact that the rows exist; a correction of the report does not turn into a new experiment. The machine matrix, the saved recalculation and the independent review are in the [evidence pack](../../../../experiments-v2/_audits/2026-11-02-post102-executor-audit/README.md).
