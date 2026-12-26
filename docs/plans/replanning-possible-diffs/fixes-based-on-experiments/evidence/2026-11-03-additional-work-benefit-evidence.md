# 54 additional work items: the original experiment, the indicators and the ground for the queue

Date: 3 November 2026. This is a study of saved evidence and documentation. New builds, tests, training, generation, experiments and git operations were not performed.

This analyses **54 independent work items beyond the former 60**, not 54 new experiments. The N numbers are taken from the [independent accounting](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/evidence/2026-11-03-independent-work-accounting.md>). N07/T111 is not counted separately: the addressed correction is part of N21/FIX-KDP. The [registry](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md>) defines the ownership of the work items; the numbers below are taken from the reports themselves, from the saved results and from the addressed audits, not derived from the number of registry rows.

**It must not be claimed that all 54 passed the admission rule.** Among them are transfers with a local useful effect, repairs of proven errors, checks of code already introduced and held hypotheses. A repair or check work item may have no A/B of its own; in that case this is said directly, and percentages are not invented.

## How to read the admission

- **Priority I** requires a useful improvement of more than 5% and no deteriorations of other indicators of more than 5%. **Priority II** is a smaller useful gain with the same limit on deteriorations. CPU is excluded; wall-time, allocations, retained heap and the state volume do not become CPU automatically.
- **REPAIR** means an independent ground: a specific error of diagnosis, of an address, of saving or of restoring an answer. This is not a proof of a gain in trainability and not a claim that the resource price has disappeared.
- **VERIFY** means the necessary acceptance of an existing transfer. The result of the original experiment is not counted a second time as a new positive effect of the check task.
- **CONDITIONAL_P1** means only a candidate for the first priority on the named local useful indicator. This is **not a full admission**: the remaining resource, consumer or causal boundary is listed.
- **HOLD** forbids calling a transfer unconditionally passed under the rule. In particular, N24/P54: allocations+75.18%; N26/P60: loss of a word; N40/P35: allocations+56.40%; N42/P53: valid allocations+11.19%; N52/P08: allocations+155.65%. For a proven saving error, the independent ground for a repair remains separately.
- A zero in the denominator is not turned into an "infinite improvement": for 0→N the absolute difference/percentage points are given. Percentages are relative: (B−A)/A×100%; p.p. is a change of a share. "Not measured" does not mean "without deteriorations".

The state of implementation is given only within the limits of the already existing addressed audits/accounting. This document does not replace a new check of the current code and does not declare the acceptance performed. The saved test journal is historical evidence; it does not mean that tests were run in this study.

## The boundary of reading

The large mandatory governance/skill files were processed completely as input data; the applicable sections were extracted and read exactly. This is **not a claim of a word-for-word personal reading of every line of all historical files**. The local AGENTS, RTK, Context Mode, code-execution, code-examination, prompt-patch-authoring and glossary were read completely; in the large canonical AGENTS/CLAUDE and the other mandatory skills, a targeted semantic reading of the applicable sections was performed. The parent's last work order permitted such a boundary instead of an endless output of historical text. A literal "reload complete" is not claimed.

The primary reports and the needed raw fields were read in a targeted way; the presence of a link does not mean that the whole corresponding JSON was read in full. After the correction of N01, the existence of 133 unique source addresses, the composition of the 54 unique work items and the JSON format were checked. Such a check of the document is not a product test.

## Analysis of the work items

### N01. 135-R01-INTERFACE — repair of the interface contract of the measurement

**Experiment and change.** Not an independent experiment. TranslationMachine stopped implementing ILearningMachine: EvaluateAsync got a third optional argument expectedStateVersion that is not in the interface. Restore EvaluateAsync(evalSet,ct) with exactly two arguments; move the check of the named version into a separate EvaluateAtVersionAsync(evalSet,expectedStateVersion,ct).

**Accuracy.** There is no accuracy A/B at all for the signature correction. This work item does not concern the owner/payload choice of P111.

**Useful indicator before → after.** Before: a method with a third argument, even an optional one, does not implement the two-argument member of the interface. The current source: EvaluateAsync on lines 727–732 has exactly two arguments and delegates to the separately named EvaluateAtVersionAsync on 743–746.

**Deteriorations and limits.** The historical non-buildable state is described in the comment 719–726; a new build was not run here. The match of the current signature was read directly; this does not prove that the other consumers and the runtime pass. Percentages were not measured.

**Admission: REPAIR_CONTRACT; NO_LEARNING_GAIN_CLAIM.** The ground is a specific broken contract of the measurement and the impossibility of building the corresponding area, not an improvement of training. This is an already introduced repair of the interface; an independent positive experiment or priority I/II does not follow from it.

Sources: [1: TranslationMachine.cs](<C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs>); [2: codex-135-post113-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md>).

### N02. 135-R01-CONCURRENCY — repair of the state

**Experiment and change.** The analysis of concurrent fixes and a late state evaluation in audit 134; an observed production race is not claimed. Publish a memory change and its evaluation with a version check; a late evaluation of S0 must not replace the evaluation of S1.

**Accuracy.** There is no new A/B of answers.

**Useful indicator before → after.** A scenario was analysed: two readers of v7 publish v8, and the last save loses the first change. The attachment of an old evaluation to a new memory was analysed separately. These are logical counterexamples, not a measured frequency of failures.

**Deteriorations and limits.** According to the accounting, CAS partly exists; the chain of the chosen payload and the evaluation version stay boundaries. The percentages of losses/load were not measured.

**Admission: REPAIR.** Protecting already accepted fixes and the reliability of the diagnosis is an independent ground; the percentages of training gain are not applicable here.

Sources: [1: codex-134-post113-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md>); [2: codex-135-post113-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md>).

### N03. 135-R09-PAIR — repair of the memory address

**Experiment and change.** P106 and audit 123/134: the service PAIR key could include a semantic admission with zero similarity; different writers and readers use related keys. Canonicalize the key uniformly at writing, fixing, reading and restoration; separately confirm RULE/import and a lawful positive case.

**Accuracy.** There is no independent A/B of this transfer. A fix of the P106 annotation is not equal to a fix of all word roles.

**Useful indicator before → after.** Before: a service pair could be counted as a semantic ground. According to the accounting, the canonicalization is already introduced; the full ordinary cycle of writing/reading/loading still requires acceptance. The percentage was not measured.

**Deteriorations and limits.** At P106 the punctuation cases kept 0/2; this is a limit of the original experiment that the canonicalization did not remove.

**Admission: REPAIR.** A lawful repair of a false admission and of the restoration of keys; it must not be presented as a new growth of the model's accuracy.

Sources: [1: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [2: codex-134-post113-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md>); [3: codex-135-post113-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md>); [4: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/report.md>); [5: 26-arm-B-reads-and-verdicts.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/26-arm-B-reads-and-verdicts.json>).

### N04. 135-R02-EXECUTION — repair of the launch diagnostics

**Experiment and change.** Audit 134 of the common boundary build/run and former attempts; there is no independent training A/B. Separate the completion state of the build and of the execution, link the receipt with the really executed callback and the consumed files, apply a common deadline.

**Accuracy.** The accuracy of the model is not measured by this.

**Useful indicator before → after.** A path was analysed: a common terminal after build suppresses run, callback=0, but exit=0. An explicit non-launch must result, and not a successful result. Separate child repairs belong to the same work.

**Deteriorations and limits.** The number of suppressions that really happened and the time saving were not measured. A new run was not performed in this research session.

**Admission: REPAIR.** An execution diagnostics error is a direct independent ground of the queue; not an optimization of training.

Sources: [1: codex-134-post113-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md>); [2: codex-135-post113-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md>); [3: codex-127-postmerge-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md>).

### N05. T110 — qualification of the numerical kernel; the global transfer is held

**Experiment and change.** P110: scalar and vector computation of one projection on one trained state; an independent double-oracle. Check the numerical equivalence of the saved outputs and the tolerance limits; do not transfer the local kernel as a speed-up of the whole training.

**Accuracy.** A=12/16, B=12/16; accuracy gain 0. The general training 0/16→12/16 is not an A/B of the kernel.

**Useful indicator before → after.** Max. absolute error 1.3435864723e-6→5.6376216051e-7 (−58.04%); max. relative 2.0233471079e-5→3.2370326193e-5 (+59.98%). Argmax divergences A/B=0.

**Deteriorations and limits.** The error of the separate coordinate token0 grew by about 188.77%, token1 by 22.48%. The internal time of the kernel .5039→.7418ms (+47.21%), the external one 3.8354→1.3959ms; order/JIT are not separated. This is not a proven common speedup.

**Admission: HOLD_GLOBAL; VERIFY_SAVED.** An improvement of one aggregate does not cancel a deterioration of another; a saved qualification of equivalence is admissible. A useful gain of the ordinary training consumer is not proven.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11001/results/attempt-0001/report.md>); [2: scalar-equivalence.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11001/results/attempt-0001/raw/scalar-equivalence.json>); [3: corruption-control.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11001/results/attempt-0001/raw/corruption-control.json>); [4: codex-130-p110-numeric-projection-disposition-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-130-p110-numeric-projection-disposition-2026-11-02.md>).

### N06. T112 — repair of the meter and of the data provenance

**Experiment and change.** P112: a split by rows against a split by material family with training one and the same unit. Link the split, training, the report and the control with one unchanged actually read material; exclude the intersection of related examples.

**Accuracy.** EXAM 2/4→2/4, DEV 1/2→1/2; a constant answer also 2/4. In the exam 2 rows were acquired and 2 lost.

**Useful indicator before → after.** Overlapping families 2→0; DEV confidence .7143/.8845→.3333. This is a removal of a leak and of a false confidence, and not a quality gain.

**Deteriorations and limits.** The label balance changes 4R/2B→3R/3B; the family control changes the training composition. A decrease of confidence must not be declared a correctness regression or a new accuracy gain.

**Admission: REPAIR.** A proven dishonesty of the independence of the check justifies a diagnostics repair. A new transfer must confirm the actually consumed bytes; there is no separate A/B of such a transfer.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/results/attempt-0001/report.md>); [2: material-ledgers.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/results/attempt-0001/raw/material-ledgers.json>); [3: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/results/attempt-0001/arms.json>); [4: codex-132-p112-material-lineage-transfer-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-132-p112-material-lineage-transfer-2026-11-02.md>).

### N08. T113 — a conditional representation policy

**Experiment and change.** P113: a common L2 normalization of text and predicates against a separate normalization of channels with equal weights. Keep the joint normalization by default; consider a separate opt-in only for a named consumer and its useful metric.

**Accuracy.** EXAM 4/4→4/4, retention8/8→8/8, short queries 4/4→4/4; acquired 0, lost 0.

**Useful indicator before → after.** The share of predicate energy of long queries about .00124→.5; the artificial arithmetic margin −.000935→+.499376. This is a change of geometry, and not an additional right answer.

**Deteriorations and limits.** The predicate share of the short channel falls by about 9.48% as a planned redistribution; by itself this is not a regression of a useful metric. Allocations1237464→1051624 are not qualified with respect to order/JIT.

**Admission: HOLD_GLOBAL; CONDITIONAL.** There is no measured useful gain of the ordinary consumer. Neither a larger energy nor its decrease by themselves give priority I/II; a global transfer is not justified by the original experiment.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11301/results/attempt-0001/report.md>); [2: channel-receipts.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11301/results/attempt-0001/raw/channel-receipts.json>); [3: arithmetic-fixture.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11301/results/attempt-0001/raw/arithmetic-fixture.json>); [4: codex-133-p113-channel-balance-disposition-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-133-p113-channel-balance-disposition-2026-11-02.md>).

### N09. 135-R08-P114 — repair of the zero DPO weight

**Experiment and change.** P114: A processes pairs of weights [1,0] with a lower threshold .01; B excludes the zero one; C contains only the positive one. Do not run Forward/Backward and do not count the zero pair in the denominator; confirm the match of B with C.

**Accuracy.** The ordinary accuracy 2/4→2/4; a constant answer also 2/4. No growth of accuracy was found.

**Useful indicator before → after.** Forward8→4 and Backward4→2 (−50% of calls); the normalized weight of the positive pair .990099→1. B matches the P-only C in weights/moments within tolerances.

**Deteriorations and limits.** A separate boundary of the tiny-positive floor remained; the all-zero case was not run in the original training experiment. The time/memory percentages of the ordinary consumer are not established.

**Admission: REPAIR; CONDITIONAL_P1_COST.** A zero pair must not change the gradient — an independent error. Half as many calls prove the local volume of work, but not a full resource admission and not a quality gain.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11401/results/attempt-0001/report.md>); [2: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11401/results/attempt-0001/raw/arms.json>); [3: fingerprints-and-comparisons.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11401/results/attempt-0001/raw/fingerprints-and-comparisons.json>); [4: codex-135-post113-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md>).

### N10. 124-S03 — repair of the admission diagnostics

**Experiment and change.** P104 and audit 123: the router trusted the saved PassedGate and thresholds, admitting non-numeric/inadmissible observations. Check the finiteness and the range of observations, apply the trusted thresholds before the ordinary Route/ExecuteAsync.

**Accuracy.** There is no training A/B; the acceptance gate is not the accuracy of an answer.

**Useful indicator before → after.** Before: the saved flag could permit a launch with an unfit evaluation. After: according to the accounting, the finite+trusted threshold code is introduced; its own negative and ordinary cases are still separate from the existence of the code.

**Deteriorations and limits.** The frequency of such checkpoints and the resource price were not measured. Old tests with a constant good gate did not check this error.

**Admission: REPAIR.** A false conclusion of the meter about readiness is an independent ground. An invented percentage of training improvement is not required.

Sources: [1: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [2: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>); [3: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/results/attempt-0001/report.md>).

### N11. 124-S06 — repair of the evaluation restore

**Experiment and change.** P104/audit 123: the local threshold .75, but the import could accept accuracy .1; the second ImportCheckpoint copied PassesGate directly. One validator of finiteness, range and the threshold .75 for both load paths before changing the state and a repeated export.

**Accuracy.** There is no training accuracy comparison; .1 and .75 are admission values, and not A/B results.

**Useful indicator before → after.** Before: .1 does not pass the local gate, but passes the import at valid references. The required result: both entries reject .1/.749 and accept the lawful .75 equally. The code of the common validator is already named in the accounting.

**Deteriorations and limits.** This is a reachable contract divergence, and not an established historical incident with a bad checkpoint. Performance was not measured.

**Admission: REPAIR.** An error of restoration and of re-saving the diagnosis falls directly under an independent repair.

Sources: [1: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [2: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>); [3: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/results/attempt-0001/report.md>).

### N12. 127-M02b — repair of restoring a readable answer

**Experiment and change.** P101: on saved states the generator chose a single byte 182 that does not form a finished character. Distinguish a mask of admissible candidates before the choice from cutting an unfinished tail of an already ready string; confirm the admissible UTF8 continuations.

**Accuracy.** At points 25 and 50, the restriction to admissible single-token answers returned EXAM0/2→1/2 (+50 p.p.; the relative percentage from 0 is not defined). At 100 it did not fix the answer.

**Useful indicator before → after.** Of 20 saved readings, 6 had an inadmissible top token; 2 became correct. In 14 lawful rows the tokenID and logit matched byte for byte. 0 new optimizer updates.

**Deteriorations and limits.** At 100 a lawful but wrong asterisk is chosen. A mask only for a single character does not automatically allow general UTF8 generation. The current trim-tail does not prove a pre-choice mask.

**Admission: REPAIR.** The restoration of a readable answer has an independent ground; the effect is local and does not remove the model deterioration caused by continued training.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10101/results/attempt-0001/report.md>); [2: codex-127-postmerge-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md>); [3: 121-post102-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md>).

### N13. 124-S01 — repair of the negative controls

**Experiment and change.** P104 and audit 123/134: the old "controls" returned false by enum, without passing the damaged object through the real meter. Check an honest and an intentionally damaged record by one real path; separate an execution exception from a right negative result.

**Accuracy.** P104 attempt2 had lawful 2/5→4/5 and correct outcomes 3/5→5/5; this is the original experiment, not a gain of the control repair.

**Useful indicator before → after.** The new saved repair record contains 9 distinguishable pairs; 16 old conditions remain uncovered. The number boolean=21 is not equal to 21 proven controls.

**Deteriorations and limits.** SafeRun, which turns any exception into false, may accept a breakage as a successful rejection. There is no full percentage of fixed meters.

**Admission: REPAIR.** An explicit defect of admission diagnostics is an independent ground. What enters the queue is the reliability of the check, and not a repeated accuracy increase.

Sources: [1: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [2: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>); [3: codex-134-post113-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md>); [4: negative-controls-replay.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/results/s02-repair-0001/negative-controls-replay.json>).

### N14. 124-S05 — repair of the consistency of the saved meaning

**Experiment and change.** P106 raw armB: the fixed pattern/signature coexist with «проверь» (check)=NOUN and «файл» (file)=VERB/IMPERATIVE, lemma «фай» (a truncated stem). Fix a single semantic result together with the tokens, POS, roles and tags; do not change only the two top fields.

**Accuracy.** The punctuation rows keep 0/2. For this holistic repair there is no independent A/B yet.

**Useful indicator before → after.** Before: the annotation and the roles of the same words contradict each other; the two top rows may look fixed. Required after: a consistent parse and saving/reading of the same result.

**Deteriorations and limits.** The suffix rule wrongly counts «файл» (file) as a verb; a fix of only the annotation cache does not remove the tokenization error. Resources were not measured.

**Admission: REPAIR.** There is a primary raw with a contradictory restored parse. This is a lawful repair of the answer integrity, but without a claimed percentage of accuracy gain.

Sources: [1: 26-arm-B-reads-and-verdicts.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/26-arm-B-reads-and-verdicts.json>); [2: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/report.md>); [3: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [4: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>).

### N15. 124-S07 — repair of the report and of the saved conclusions

**Experiment and change.** P103: the raw conclusion about forgetting was refuted — two independent Train were compared, not a continuation of one trajectory; an addressed correction was created. The ordinary reporter must apply the checked correction by source hash/path/JSON pointer and keep the original history.

**Accuracy.** There is no A/B of accuracy for the repair. The old claim about forgetting must not be counted as a measured effect.

**Useful indicator before → after.** Before: the ordinary report may repeat an already refuted conclusion. A helper for reading corrections exists; the connection with the ordinary reporters stays a separate work.

**Deteriorations and limits.** A correction with a foreign hash must be rejected. A historical raw must not be silently overwritten, and a quality counter must not be improved by renaming.

**Admission: REPAIR.** A fix of a proven diagnostics error is lawful regardless of the percentage; the presence of a helper is not equal to a fix of the user report.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10301/results/attempt-0001/report.md>); [2: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [3: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>); [4: codex-claim-corrections.json](<C:/Projects/llm_mvp_core/experiments-v2/_audits/2026-11-02-post107-audit/codex-claim-corrections.json>).

### N16. 124-S08 — check of the transferred tie-break

**Experiment and change.** P85 and the subsequent MethodKnn repair: at an equal number of votes take into account the distance to the nearest example before the ordinal fallback. Confirm the already introduced tie resolution in the native predictor and the ordinary SemanticCompilerFacade; do not repeat the implementation.

**Accuracy.** There is no independent accuracy pair before/after of exactly this check work. The original P85 about the set of obligations cannot be attributed to the tie-break entirely.

**Useful indicator before → after.** The component saved check 35/35; according to the audit, native targeted and reaching the predictor through the facade are not confirmed. 35/35 are control cases, not accuracy on 35 new tasks.

**Deteriorations and limits.** The build of the common Tests and the filter of 173 tests that belong to other work do not confirm this consumer. There is no resource comparison.

**Admission: VERIFY.** It is lawful as a missing acceptance of an already transferred memory reading error; this is not a separate experimental gain or a new algorithm.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8501/results/attempt-0001/report.md>); [2: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [3: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>); [4: 121-post102-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md>).

### N17. 124-S13 — repair of the definition of a correct answer

**Experiment and change.** P102: calibration compares the full Trim==gold, generation uses StartsWith(gold); actual IDs were substituted by a repeated Encode of the ready string. One evaluator for calibration and the result; keep the really issued IDs separately from the re-encoded ones; reject a contradicting tail.

**Accuracy.** The original P102: prompted tokens 36/47→37/47 (+2.78% relative to the count), own generation 7/47; these are different ways of reading, not a gain of the scorer repair.

**Useful indicator before → after.** Before: a contradicting answer with a right beginning could be counted as right. After, the full assigned semantic condition must be checked. The repair has no A/B of its own.

**Deteriorations and limits.** In the original P102, exam loss1.5593541→1.5593718 (+0.00114%) got worse while token accuracy grew; new training is not required for an honest recount of the verdict.

**Admission: REPAIR.** Explicitly different definitions of correctness and non-real emitted IDs are an independent diagnostics defect, and not a proven training improvement.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/results/attempt-0001/report.md>); [2: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>); [3: 121-post102-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md>).

### N18. 127-M05a — repair of the observability of the search

**Experiment and change.** P66: KnnReached was derived from the name of the chosen adapter, and not from the event of a search attempt. Record search_attempted, the number of candidates/admissible ones, the chosen lesson and the final source in the real search path.

**Accuracy.** The original P66 revealed 2/2 previously hidden polarity cases instead of 0/2; the translation quality was not improved by this. This repair has no A/B of answers.

**Useful indicator before → after.** From the old raw one can learn selected/not-selected; attempted=NOT_MEASURED. Unknown must not be replaced by false. The new receipt must distinguish an early exact, a search without admissible ones and a chosen neighbour.

**Deteriorations and limits.** The old raw do not allow restoring the missing event. The percentage of visits and the speed gain were not measured.

**Admission: REPAIR.** A false observation of execution is an independent diagnostics error; the repair is lawful without an invented A/B.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/report.md>); [2: frozen-flow-raw.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/frozen-flow-raw.json>); [3: codex-127-postmerge-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md>).

### N19. 127-M05b — repair of the work count

**Experiment and change.** P66: pairSimilarityEvaluations reflected the number of admission/pair decisions, but repeated physical ComputeTokenOverlap were not counted. Count each real callable in a single wrapper with categories admission/grid/oracle/edge; keep unique pairs and updates separately.

**Accuracy.** The accuracy of the answer is not the subject of this work item.

**Useful indicator before → after.** The historical 12 admission evaluations are not equal to the full number of calls; the audit keeps 12+1 and an additional evaluation of 26 (source-derived 39). The ledger must grow by 1 at an additional call even of the same pair.

**Deteriorations and limits.** This is a correction of an understated cost, not a reduction 39→12 and not a found saving. There is no measured after of its own yet.

**Admission: REPAIR.** A proven defect of the cost meter by itself justifies the queue; no new Train are needed for an honest description.

Sources: [1: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/metrics.json>); [2: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/report.md>); [3: codex-127-postmerge-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md>).

### N20. T108-CARRIER — repair of the passing of features

**Experiment and change.** P108: reading predicates only from string[] against typed reading of admissible collections. Keep the predicates from List/read-only carriers, and explicitly reject an unsupported/damaged carrier.

**Accuracy.** Routing 12/12→12/12, controls8/8→8/8; the answers were already copied from memory and do not prove the quality of the features.

**Useful indicator before → after.** Delivered predicates 4/12→12/12 (+200% relative; +66.67 p.p.); a named refusal on an inadmissible carrier0/2→2/2 (the relative percentage from 0 is not defined).

**Deteriorations and limits.** The historical trace of consumed files/finalization is incomplete; do not count the repair receipt as a new training result. There is no resource A/B.

**Admission: REPAIR.** A silent loss of saved/passed features and the absence of a diagnosis are an independent ground; not a growth of the model's accuracy.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801/results/attempt-0001/report.md>); [2: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801/results/attempt-0001/arms.json>); [3: 126-p108-predicate-carrier-transfer-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/126-p108-predicate-carrier-transfer-2026-11-02.md>); [4: m06-measurer-repair-receipt.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801/results/m06-repair-0001/m06-measurer-repair-receipt.json>).

### N21. FIX-KDP — a single work item of reading the domain memory and of the addressed correction

**Experiment and change.** KDP compares the base reading with domain principles; KDR separately adds routing and functions. P111/T111 is a child check of the owner of the correction, not a 55th independent work item. Switch on the domain rules through the lawful constructor; keep the owner unit from the choice to the change and the restoration of the state.

**Accuracy.** KDP S1: RU5/8→8/8 (+60%), HE6/8→8/8 (+33.33%), OR5/8→8/8 (+60%); CS6/8 and EN8/8 unchanged. KDR: fixed10/46→domain24/46→domain+functions28/46.

**Useful indicator before → after.** The pure addition of functions KDR24→28 (+16.67%); the full 10→28 mixes two factors. P111 correct owner1/2→2/2, foreign changes 1→0; allocations33752→33752 per transition.

**Deteriorations and limits.** KDP HE-retention4/4→3/4 arises in the common training trajectory and is not proven as an A/B regression of the principles. In KDR, RU/HE routes0/8 remain a failure. The resources are mostly process-wide; the full −5% limit is not confirmed.

**Admission: CONDITIONAL_P1; REPAIR_OWNER.** There is a local growth of right readings >5%, but a broad switch-on requires an ordinary consumer/resources. The protection of addressed saving of a fix has an independent ground. Do not claim accelerated training.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDP01/results/attempt-01/report.md>); [2: raw.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDP01/results/attempt-01/raw.json>); [3: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDR01/results/attempt-01/report.md>); [4: raw.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDR01/results/attempt-01/raw.json>); [5: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11101/results/attempt-0001/report.md>); [6: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11101/results/attempt-0001/arms.json>); [7: 74-knn-domain-constructor-transfer.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/74-knn-domain-constructor-transfer.md>).

### N22. FIX-P51-TOPIC — repair of the exact-memory address

**Experiment and change.** P51: the same source text in different topics conflicts in ExactSourceMap. Include the topic in the key at the writer, the reader and the checkpoint, keeping the lawful old profile.

**Accuracy.** Ordinary consumer2/4→4/4 (+100% relative; +50 p.p.); training controls2/3→3/3 (+50%).

**Useful indicator before → after.** False acceptances 1→0; distinguishable exact keys 2→3 (+50% of records). This is the prevention of a collision of already learned answers.

**Deteriorations and limits.** ArmA with the full machine and ArmB with the direct flow do not give comparable time/allocations. Heap670472→833168 was taken cumulatively, not as an independent A/B. The price of the additional key is not qualified.

**Admission: REPAIR; CONDITIONAL_P1.** A collision of addresses of a saved answer justifies the repair. The local accuracy passes the threshold >5%, but a full priority I over all resources is not proven yet.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5101/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5101/results/attempt-0001/metrics.json>); [3: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5101/results/attempt-0001/arms.json>); [4: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

### N23. FIX-P52-TAGS — repair of the metadata of a learned answer

**Experiment and change.** P52: for the chosen pair the grammatical tags of the opposite side were used. Write and read the tags of exactly the chosen answer consistently with its tokens.

**Accuracy.** Exact translation 4/4→4/4; correct tense tags on saving 0/2→2/2 and on the actual parse 0/2→2/2.

**Useful indicator before → after.** Improvement of the tags +100 p.p.; the relative percentage from zero is not defined. This is a fix of the content of a saved pair, and not four more right translations.

**Deteriorations and limits.** The exact-map bypasses KNN; full RULE keys 0/4 reachable. The helper correction by itself does not close the outdated tokens/tags; prefix collisions remain.

**Admission: REPAIR.** The primary experiment shows wrong saving/restoration of grammatical metadata. A lawful independent repair; there is no common gain of translation accuracy.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5201/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5201/results/attempt-0001/metrics.json>); [3: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

### N24. FIX-P54-PHRASE-COVERAGE — a conditional change of the phrase choice

**Experiment and change.** P54: greedy takes a long first phrase and leaves a word over, bounded partition finds a covering set. Choose the partition with full admissible coverage within a limited range; keep the fallback and the length limit.

**Accuracy.** Panel 3/4→4/4 (+33.33%; +25 p.p.), controls3/3→3/3. On the main query, 2/3→3/3 words are covered.

**Useful indicator before → after.** The useful gain is one more right assembled answer. The eight-word edge with 2→3 covered words is still rejected; the nine-word fallback does not change.

**Deteriorations and limits.** Allocated bytes19336→33872 (+75.18%). The observed time 37983.8→130173µs (+242.71%) is not separated from JIT/order, but cannot be declared admissible through the CPU exception.

**Admission: HOLD_UNCONDITIONAL; CONDITIONAL_REPAIR.** By the criterion >5% without >5% of other deteriorations, an unconditional transfer does not pass because of memory. A limited repair of a concrete wrong reading with an explicitly accepted price is possible; the independent ground and the resource boundary must be named.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5401/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5401/results/attempt-0001/metrics.json>); [3: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

> **Note of 10 November 2026 (executor): the memory expense "before → after" and the growth of plus 75.18**
> **percent in the column "Deteriorations and limits" above belong to the REJECTED PROTOTYPE of the experiment, not**
> **to the planner installed in the product.** So the admission class of this work item too,
> `HOLD_UNCONDITIONAL` because of memory, was computed from the numbers of the prototype. Within the reading limits of this
> document and as of its date the record is correct; as the price of the accepted transfer it is read wrongly.
>
> **What was measured for the installed planner.** The slice of the qualification of the phrase coverage (the stable
> name `FIX-P54-PHRASE-COVERAGE`), accepted on 10 November 2026, measured the installed form
> for the first time: an isolated comparison of two assemblers on six readings gives 9 248 against 1 344 bytes, plus
> 588.1 percent; the dense input gives 4 656 against 224 bytes, plus 1 978.57 percent; the share of a whole
> product reading of six rows: 239 488 bytes in all, the share of the planner about 3.3 percent, and this
> share is declared a LOWER ESTIMATE, and not an exact share.
>
> **Which decision was made and by whom.** The third denominator governs: the share of a whole product
> reading. The first two compare the planner with the former assembler, which is not able to do what is required,
> therefore such a ratio measures the price of a new ability, and not a deterioration of the product. The transfer is admitted
> as a small deterioration below the owner's threshold of five percent, but NOT WITH A MARGIN: it is separated from the
> threshold by 1.7 percentage points, and three conditions are named, under any of which the admission is cancelled.
> The parent architect made the decision and published it.
>
> **A caveat about the form: the prototype numbers are inapplicable not only by size, but also in essence.** The
> product contains a different algorithm than the prototype: dynamic programming with one best
> path per point instead of enumeration. The prototype paid with memory for storing all ready variants;
> the installed form does not do this by construction.
>
> **Where the evidence and the decision lie.** The evidence directory of the slice is
> `artifacts/fbe/FIX-P54-PHRASE-COVERAGE/attempt-0001/`; it has the memory use measurement document
> (`allocation-measurement.md`, the section "The verdict by the threshold") and the document of claim boundaries
> (`claim-boundaries.md`). The decision about the denominator is the note of the transfer usefulness filter
> (`../../claude-transfer-benefit-filter-2026-11-10.md`, the section "The architect's decision of the same day: which
> denominator governs the admission by memory expense"). The same substitution of the carrier is already marked in the registry
> of transfers (`../01-registry.md`, the row of the queue about the phrase coverage).
>
> **The original text was deliberately left unchanged.** The same prototype percentage stands in two more places
> of this document: in the rule for reading the admission (section "How to read the admission", item **HOLD**) and in
> the array of the section "Data for integration" at the end of the file. They too are left as they are: this is accounting
> history. How many carriers in total carry this number across the project was not measured, and this note makes
> no such claim.

### N25. FIX-P56 — repair of a false word match

**Experiment and change.** P56: a search through Contains accepts a part of a word as the required whole term. Check the boundaries of the whole term in the assigned signature branch, keeping the admissible forms.

**Accuracy.** Main panel 3/4→4/4 (+33.33%), edge2/4→4/4 (+100%); controls/coverage 4/4 unchanged.

**Useful indicator before → after.** False acceptance 1→0; a concrete issuance of a foreign answer by a substring is fixed.

**Deteriorations and limits.** The real native signature differs from the copy: ordinary reachability is not proven. "not ready" is accepted in both arms; polarity is outside this factor. Train allocations41808→39416 (−5.72%) are not qualified with respect to order.

**Admission: REPAIR; CONDITIONAL_P1.** A wrong reading of a saved pair gives an independent narrow ground. The gain >5% is local; it must not be extended to all Contains and to an unconfirmed ordinary consumer.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5601/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5601/results/attempt-0001/metrics.json>); [3: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

### N26. FIX-P60 — a memory saving with an answer regression

**Experiment and change.** P60: remove repeated records of one pair created by full/prefix/structure paths. Keep a unique pair once while keeping the semantics of admission and of the full answer.

**Accuracy.** Training controls4/4→4/4. A new query with please: A refuses, B answers without "please"; this does not prove a full new right answer.

**Useful indicator before → after.** Memory 1704→1164bytes (−31.69%); pairs12→8 (−33.33%); duplicates 4→0; unique pairs 8→8.

**Deteriorations and limits.** On the polarity case an incomplete answer appears instead of a refusal: false acceptance 0/1→1/1. Train333000→16104bytes and 236→5ms compare different full/warmed-up paths, not a causal gain.

**Admission: HOLD_UNCONDITIONAL.** There is a saving >5%, but the original experiment reveals a deterioration of correctness. Only a limited repair of duplication keeping the refusal/full answer is admissible in the queue; an unconditional switch-on is unlawful by the user's rule.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001/results/attempt-0001/metrics.json>); [3: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001/results/attempt-0001/arms.json>); [4: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

### N27. FIX-P62 — repair of a foreign answer on a weak match

**Experiment and change.** P62: the full source signature admits an answer by an irrelevant partial match. Apply the original source guard with the threshold .35 before issuing a saved pair.

**Accuracy.** Component 1/3→3/3 (+200%; +66.67 p.p.); ordinary consumer2/2→2/2.

**Useful indicator before → after.** Foreign answers 2→0; correct refusal on an unknown input 0→1. Two of three ordinary branches bypass the checked memory.

**Deteriorations and limits.** The resources of the arms were not measured separately; the time difference is mixed with JIT. The component gain must not be attributed to the whole ordinary flow.

**Admission: REPAIR.** A refusal instead of a foreign restored answer is an independent ground of a narrow repair. There is no measured growth of ordinary accuracy.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6201/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6201/results/attempt-0001/metrics.json>); [3: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

### N28. FIX-P64 — repair of the admission of a candidate in the cascade

**Experiment and change.** P64: the found top candidate is unfit, but the search stops before a lawful lower candidate. Check the admissibility of a candidate before the final choice/limitation of the list and look for an admissible next one within the set boundary.

**Accuracy.** Component 1/2→2/2 (+100%; +50 p.p.), ordinary2/2→2/2; the saved lawful controls without losses.

**Useful indicator before → after.** Lookup1→2, in the worst described case 1→3. Inadmissible target 0 in both arms on 14 readings; after the restoration the result is kept.

**Deteriorations and limits.** The number of accesses grows +100%/+200%; this is a structural cost, not a measured CPU and not a free exception. Time/memory by arm are absent. A limitation before the check may still lose the sixth lawful candidate.

**Admission: REPAIR.** Wrong restoration/discarding of lawful memory justifies a fix. There is no full admission of the optimization under the 5% rule; a separate control cap/admission is mandatory.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6401/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6401/results/attempt-0001/metrics.json>); [3: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

### N29. FIX-P65 — conditional admission of a verified new lesson

**Experiment and change.** P65: a confirmed contrast pair is included in the memory; earlier it did not pass admission. Accept only an addressed verified contrast pair together with a proof of truth and an ordinary consumer receipt.

**Accuracy.** Ordinary consumer2/3→3/3 (+50%; +33.33 p.p.); there are no lost correct rows in the panel.

**Useful indicator before → after.** Pairs 3→6, exact entries1→2 (+100% in count). One new trusted manifest is required.

**Deteriorations and limits.** The number of records doubled; bytes/retained heap were not measured. This is a price that cannot be declared ≤5%. The manifest form itself does not check the truth. The time is mixed with the warm-up.

**Admission: CONDITIONAL_P1; NO_GLOBAL_ADMISSION.** There is a useful local gain, but the origin and the cost of a new lesson are part of the admission. This is not a free training improvement and not an automatic permission for any contrast pair.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501/results/attempt-0001/metrics.json>); [3: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501/results/attempt-0001/arms.json>); [4: 111-post-p55-transfer-plan-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md>).

### N30. R34-FB — delivery of a correction into memory training

**Experiment and change.** P42: A does not turn a user's rejection into a lesson, B accepts an addressed correction and trains the memory. Bring the ordinary feedback through to TrainStructuredBatchAsync of the correct unit with the original rejected answer and a limit on repeated application.

**Accuracy.** On two corrected known queries 0/2→2/2 (+100 p.p.; the percentage from 0 is not defined); the original training 8/8. This is not a held-out generalization.

**Useful indicator before → after.** Accepted lessons 0→2; exact entries8→10 and pairs24→30 (+25% in count); the state changes after actual training.

**Deteriorations and limits.** The content of the lessons and the memory volume differ; the absence of a common price does not allow declaring an unconditional priority I. The current record of the corrected response without Train is not equal to a memory fix.

**Admission: REPAIR_DELIVERY; CONDITIONAL_P1.** Restoring the expected chain of a user fix is lawful as a delivery repair. The effect is remembering two really given fixes, and not improving the ability on new tasks.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4201/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4201/results/attempt-0001/metrics.json>); [3: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4201/results/attempt-0001/arms.json>); [4: 106-feedback-and-transition-memory-plan-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/106-feedback-and-transition-memory-plan-2026-10-30.md>).

### N31. R34-CA — repair of the transition-memory address

**Experiment and change.** P47: the address of the transition cache without the current predicate makes different states collide. Include the current predicate in the transition key and keep this distinction at reading/restoration.

**Accuracy.** Control 8/12→12/12 (+50%; +33.33 p.p.); reference4/4→4/4; no correct answers were lost.

**Useful indicator before → after.** Destructive collisions 4→0; all collisions 8→4; unique addresses 4→8 (+100%).

**Deteriorations and limits.** Doubling the number of addresses is the price of the state; bytes/stable time are not qualified separately. The transfer is proven for the narrow experimental E30PredicateCache, not for any product dispatcher.

**Admission: REPAIR; CONDITIONAL_P1.** An addressing error of a saved answer is an independent ground. The local accuracy grew >5%, but the common resource/consumer admission cannot be declared closed yet.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4701/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4701/results/attempt-0001/metrics.json>); [3: 106-feedback-and-transition-memory-plan-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/106-feedback-and-transition-memory-plan-2026-10-30.md>).

### N32. EVID-P115-ACCEPTANCE — acceptance of the already transferred snapshot

**Experiment and change.** P115: recomputing the corpus statistics for each candidate against an unchanged snapshot with a version check. Confirm the ordinary/native consumer, cold build, invalidation and restoration of the already introduced snapshot; do not count the acceptance as a new algorithm.

**Accuracy.** Answers 2/4→2/4; blind10/20 are repetitions of the same four queries, not 20 independent tasks; the order of candidates matches.

**Useful indicator before → after.** Warm stemming156→4 (−97.44%); allocated159344→28336bytes (−82.22%). Cold build6800bytes,4 stems,10.0631ms; cold+warm35136bytes (−77.95% against 159344).

**Deteriorations and limits.** The retained memory of the snapshot itself was not measured A/B. The wall-time on 4 queries is not qualified. The same number of documents does not guarantee the same data; such a damaged receipt was rejected.

**Admission: VERIFY; CONDITIONAL_P1_COST.** There is a strong local resource effect, but this row is the missing acceptance of an existing transfer. For a full I, retained memory, the cold path and the ordinary restoration remain.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/report.md>); [2: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/arms.json>); [3: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/metrics.json>); [4: lineage-controls.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/raw/lineage-controls.json>).

### N33. R31-QD — repair of the dimension diagnostics

**Experiment and change.** P18: a query of dimension 63 gets into the trained 64-dimensional search and silently returns the first answer. Before Search check the dimension and return the named QUERY_DIMENSION_MISMATCH.

**Accuracy.** The lawful TRAIN8/8 and EXAM4/4 unchanged. On an unlawful query, the correct refusal 0/1→1/1.

**Useful indicator before → after.** Before: review-first with cosine1 at a wrong form; after: a refusal before the search. The state size 11008bytes does not change.

**Deteriorations and limits.** The percentage from a zero number of right refusals is not defined. This is not an increase of the model's accuracy on valid queries.

**Admission: REPAIR.** A false answer instead of a diagnosis of a wrong input is an independent ground of the queue.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1801/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1801/results/attempt-0001/metrics.json>); [3: 97-learned-knn-state-integrity-transfer-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/97-learned-knn-state-integrity-transfer-plan-2026-10-29.md>).

### N34. R31-OO — repair of the ownership of the learned memory

**Experiment and change.** P19: an external change of the input DTO after Train changes the answers of A; B keeps an owned snapshot. Copy the accepted data and return a safe snapshot of the result in the assigned typed contract.

**Accuracy.** Before the external mutation 12/12 both; after, A9/12, B12/12 (+33.33%; +25 p.p.). TRAIN7/8→8/8, EXAM2/4→4/4.

**Useful indicator before → after.** The memory of B keeps the learned answer without an additional Train; allocated101128bytes for both on 12 Execute.

**Deteriorations and limits.** The observed time 1.9115→2.1502ms (+12.49%) is a deterioration of wall-time in a short measurement, not the excluded CPU. JIT and the initial train are not separated.

**Admission: REPAIR.** Protecting an answer from a foreign mutation is a direct independent repair. On the basis of this record an unconditional resource priority I must not be declared.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1901/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1901/results/attempt-0001/metrics.json>); [3: 97-learned-knn-state-integrity-transfer-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/97-learned-knn-state-integrity-transfer-plan-2026-10-29.md>).

### N35. R31-RF — check of the full recomputation of the trained memory

**Experiment and change.** P17: after a vocabulary change, retrain/re-encode only the new records against the whole corpus. Keep the consistency of the encoder and of all old vectors; confirm the already existing full refit with an ordinary regression case.

**Accuracy.** Old TRAIN6/8→8/8 (+33.33%), EXAM4/4→4/4; all rows 11/13→13/13 (+18.18%). The original retention S0=8/8.

**Useful indicator before → after.** An incomplete recomputation loses two old answers, a complete one keeps them. This is an invariant of a consistent memory, not a new way of training.

**Deteriorations and limits.** Window encode/rebuild allocations +39184bytes (+145.43%); time +.1849ms (+19.90%). The total window allocations −12.11% are mixed with order/JIT and do not cancel the price of the rebuild.

**Admission: VERIFY_REPAIR.** The repair of the loss of old answers is lawful regardless of a new A/B of the check task. The full Train already recomputes the corpus; a repeated implementation is not needed. Do not claim an optimization without a price.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1701/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1701/results/attempt-0001/metrics.json>); [3: 97-learned-knn-state-integrity-transfer-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/97-learned-knn-state-integrity-transfer-plan-2026-10-29.md>).

### N36. R32-DR — conditional integration of adding lessons

**Experiment and change.** P36: Train with only the new row replaces the corpus; Train with the full corpus keeps the old answers. If an ordinary caller really wants append, it must explicitly form the full corpus or call a separate assigned append API.

**Accuracy.** Before, 2/3 for both; after, A1/3, B3/3 (+200% relative to A; +66.67 p.p.). B keeps two old answers and adds a new one.

**Useful indicator before → after.** The number of stored rows 1→3 (+200%); B gets additional old presentations. This is a difference of data, not a new learner.

**Deteriorations and limits.** Under the contract, Train means replacement; a wrong ordinary caller using replacement instead of append is not established. Changing Train itself to append would be a change of the contract. The storage price is increased.

**Admission: HOLD_WITHOUT_CALLER; CONDITIONAL_REPAIR.** The experiment proves the expected replacement semantics. Only a found wrong integration or an explicitly required append consumer lawfully enters the independent repair queue; the experiment does not prove a general Train error.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3601/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3601/results/attempt-0001/metrics.json>); [3: 99-new-learning-consumer-transfer-addenda-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md>).

### N37. R32-DQ — repair of the answer to an empty query

**Experiment and change.** P37: an empty query vector chooses the first label, which changes with the order of writing. Reject a query without meaningful features instead of issuing an arbitrary trained label.

**Accuracy.** Forward and reverse order: 3/4→4/4 (+33.33%; +25 p.p.) each; 3 lawful controls kept.

**Useful indicator before → after.** On an empty query A issues CSharp or Tests, B issues an explicit absence of an answer 000000.

**Deteriorations and limits.** There are no new useful features and no new training; its own resource price is not established.

**Admission: REPAIR.** A proven false reading of memory without a ground is an independent diagnostic repair; not a new growth of ability on meaningful queries.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3701/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3701/results/attempt-0001/metrics.json>); [3: 99-new-learning-consumer-transfer-addenda-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md>).

### N38. R32-SR — conditional transfer of the skill choice

**Experiment and change.** P32: pure Jaccard gives a tie; the signal of the trained generic KNN changes the choice and the actually executed steps. Connect an observable typed learned score into the assigned SkillRetriever consumer, checking the origin of the signal.

**Accuracy.** All 6/12→12/12 (+100%; +50 p.p.); EXAM2/4→4/4; TRAIN4/8→8/8. 6 really chosen/loaded/executed steps changed.

**Useful indicator before → after.** The source of the useful signal is the generic Knn route prediction. The scores of SkillValueUnit itself =0 in both arms, therefore its trainability is not confirmed by the experiment.

**Deteriorations and limits.** The resource boundary of the ordinary catalogue is not established. A on this panel is degenerate into a constant review because of ties; the result is not proven for the full catalogue.

**Admission: CONDITIONAL_P1.** There is a useful local effect >5%, but it cannot be attributed to another unit or counted as globally admitted without a cost and an ordinary consumer.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3201/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3201/results/attempt-0001/metrics.json>); [3: 99-new-learning-consumer-transfer-addenda-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md>).

### N39. R32-EX — check of the boundary of a known formula

**Experiment and change.** P29: the trained ExpressionCompletion memory stores known right-hand sides and refuses on unknown ones. Keep an explicit refusal for an unknown formula at ordinary consumption; do not declare the memory a solver of new expressions.

**Accuracy.** Cold memory 0/10; after training 8/8 known ones (4 exact + 4 whitespace variants) and 2 correct refusals. The permuted wrong RHS were not reproduced 0/8.

**Useful indicator before → after.** A constant answer gives 2/8. This is a proof of the memory of known pairs; there is no independent A/B of the new refusal wrapper.

**Deteriorations and limits.** A generalization to new formulas and a mathematical solver were not checked. The price of a separate transfer was not measured.

**Admission: VERIFY_REPAIR.** An honest boundary of an answer and a refusal is admissible as an acceptance of restoring known pairs. Do not count this row as one more training improvement.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2901/results/attempt-0001/report.md>); [2: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2901/results/attempt-0001/arms.json>); [3: comparison.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2901/results/attempt-0001/comparison.json>); [4: 99-new-learning-consumer-transfer-addenda-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md>).

### N40. P35 — repair of the voting denominator

**Experiment and change.** P35: the majority threshold is compared with the requested k, although fewer neighbours were found. Use the actual number of found neighbours in the denominator; keep the empty set policy.

**Accuracy.** In the changed rule 2/3→3/3 (+50%; +33.33 p.p.); the case of one neighbour was acquired, none were lost. n=0 is outside the change.

**Useful indicator before → after.** A single real learned vote stops being lost; train264bytes is the same.

**Deteriorations and limits.** Read allocations6128→9584bytes (+56.40%); the short time is mixed with warm-up. The memory violates the unconditional 5% admission rule.

**Admission: REPAIR; NO_UNCONDITIONAL_P1.** A wrong denominator loses an already learned answer and gives an independent ground of repair. However, this record must not be presented as an optimization/improvement with a price ≤5%.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3501/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3501/results/attempt-0001/metrics.json>); [3: 100-neighbor-vote-divisor-transfer-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/100-neighbor-vote-divisor-transfer-2026-10-29.md>).

### N41. TEST-P49-WARM — check of the warm start conditions

**Experiment and change.** P49: 60 updates on a new task from a cold state against 600 preparatory + 60 new ones with a warm state. Create the missing check of the set dose/saved state, separating the new tasks from the retention of the old ones; the existing bootstrapper of a different dose does not replace it.

**Accuracy.** New 8 rows A6/8→B7/8 (+16.67%; +12.5 p.p.), EXAM2/4→3/4. The full total A6/16, B11/16 includes a different original skill.

**Useful indicator before → after.** A gets 60 updates of the new task; for B, a state was prepared separately once with 600 steps, then also 60 new ones. These 600 are the price of the producer of the saved state, not an additional 600 for each consumer. The allocations of the new ones, 96520bytes, are the same; those of the one-time preparation are 964840bytes.

**Deteriorations and limits.** Part of the old panel for B: 6/6→3/6; old-only4/4 are kept. Eight rows have identical inputs with different gold between the tasks, therefore a loss on them does not prove pure forgetting of a consistent set. Different initial states and conflicting goals do not allow declaring warm start as a method harmful or unconditionally useful.

**Admission: VERIFY; NO_UNCONDITIONAL_METHOD_ADMISSION.** The check task itself is lawful: the assigned dose must be reproduced, and the training of the new task, old-only retention and the conflict of goals must be honestly distinguished. There is no comparable start/set that would justify an unconditional method; this is not a proof of a general harm of warm start.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/results/attempt-0001/metrics.json>); [3: arms.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/results/attempt-0001/arms.json>); [4: 107-warm-start-learning-coverage-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/107-warm-start-learning-coverage-2026-10-30.md>).

### N42. FIX-P53-BATCH-JSON — repair of the atomic saving of a lesson

**Experiment and change.** P53: a damaged JSON batch manages to partly write a lesson; B checks/prepares the whole batch before publication. Change nothing at a malformed batch, then publish a lawful batch atomically.

**Accuracy.** A lawful batch 3/3 for both. With an unlawful batch, A1→2/3 because of an improper lesson, B1→1/3; such an increase of A is not a useful accuracy.

**Useful indicator before → after.** Unlawfully added records 5→0, lessons 1→0. Keeping the previous state is a measurable effect.

**Deteriorations and limits.** Valid allocations481264→535136bytes (+11.19%); invalid649856→650320 (+0.0714%). Valid time4→6ms as a single value, not a causal stable measurement.

**Admission: REPAIR; NO_UNCONDITIONAL_P1.** An unlawful partial saving of an answer is an independent ground despite the price. Do not call this a free quality growth or a training improvement.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5301/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5301/results/attempt-0001/metrics.json>); [3: 109-p53-p55-transfer-plan-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/109-p53-p55-transfer-plan-2026-10-30.md>).

### N43. FIX-P55-SOURCE-POLARITY — repair of the polarity of the read answer

**Experiment and change.** P55: a saved pair of the opposite source polarity passes as fit. Check the source polarity before issuing a candidate, keeping the lawful pairs.

**Accuracy.** Ordinary3/4→4/4 (+33.33%; +25 p.p.); component1/4→4/4 (+300%); training controls3/3 kept.

**Useful indicator before → after.** A wrong answer with the opposite polarity is removed; training is the same, the memory reading changes.

**Deteriorations and limits.** The resources were taken for the whole process, not per arm. The native ordinary corresponds to A, B uses a copy; the transfer's own ordinary acceptance is still needed.

**Admission: REPAIR; CONDITIONAL_P1.** The primary record shows an error of restoring meaning. A lawful narrow repair; there is no common resource admission and no new learner improvement.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5501/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5501/results/attempt-0001/metrics.json>); [3: 109-p53-p55-transfer-plan-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/109-p53-p55-transfer-plan-2026-10-30.md>).

### N44. RF10 — repair of the convergence diagnostics

**Experiment and change.** Plan 112 separates two logical diseases of monitoring and requires a second DPO consumer; there is no independent new training A/B. Diagnose separately an insufficient observation horizon and an impossible strict threshold; confirm the actual callers/configuration.

**Accuracy.** The training accuracy before/after was not measured for this work item.

**Useful indicator before → after.** The monitor needs 3 observations: budget<3×interval never allows firing; at budget=3×interval there is no saving yet. At threshold0 the condition difference<0 is unreachable.

**Deteriorations and limits.** These logical conditions do not prove the number of saved updates, wall-time or kept quality. Part of the diagnostics is introduced; the remainder of the second consumer is not closed.

**Admission: REPAIR_DIAGNOSTIC; VERIFY.** A wrong promise of stopping/observability is an independent diagnostics defect. What lawfully enters the queue is its exact check, not an invented training saving.

Sources: [1: 112-convergence-two-diseases-second-consumer-2026-11-01.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/112-convergence-two-diseases-second-consumer-2026-11-01.md>); [2: 118-post101-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/118-post101-addressed-repair-plan-2026-11-02.md>).

### N45. 124-S02 — repair of the acceptance and the budget of P107

**Experiment and change.** P107: the process could finish with exit0 regardless of the negative control; the original attempt performed 51 readings at the limit 50. Separate a right rejection from a meter error; finalize the budget and the result of the actual attempt regardless of the success of the report.

**Accuracy.** The original TRAIN8/8 and EXAM4/4 are the same for A/B; majority/first baselines also match. The meter repair does not add right answers.

**Useful indicator before → after.** The saved repair distinguishes 4 honest/damaged pairs. The historical 51/50 stays NOT_ACCEPTED/code7; 51 must not be turned into 50 by a recount.

**Deteriorations and limits.** Save was then read from the same live Unit; a fresh Load is not proven. A resource A/B does not concern this work item.

**Admission: REPAIR.** A false successful result and an understated budget are direct diagnostics errors. A sufficient independent ground without training percentages.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10701/results/attempt-0001/report.md>); [2: codex-123-post107-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md>); [3: codex-124-post107-addressed-repair-plan-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md>); [4: codex-134-post113-transfer-and-experiment-audit-2026-11-02.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md>); [5: outcome-separation-replay.json](<C:/Projects/llm_mvp_core/experiments-v2/_audits/2026-11-02-post107-audit/s02-outcome-separation/outcome-separation-replay.json>).

### N46. 102-R1 — repair of a duplicate memory address

**Experiment and change.** Audit 102 of late transfers: normalized identical IDs could diverge between the map and the index. Before building new memory, reject a repeated normalized ID and keep the former accepted state.

**Accuracy.** There is no separate A/B of quality/accuracy; this is a contract of the identity of a record.

**Useful indicator before → after.** Before: the same address could denote different records in two representations. After, according to the accounting: a duplicate ID is rejected before build. The number of historical incidents was not measured.

**Deteriorations and limits.** A refusal on a malformed dataset must not be counted as a new right answer of the model. The resource price was not measured.

**Admission: REPAIR.** Damage of the addresses of saved memory is an independent ground. The already introduced code requires its own acceptance, and not a repeated implementation.

Sources: [1: 102-late-transfer-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md>); [2: 108-router-memory-transfer-audit-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/108-router-memory-transfer-audit-2026-10-30.md>).

### N47. 102-R3 — repair of the ownership of dataset arrays

**Experiment and change.** R102-R3: the input features and bool-labels must belong to the trained memory, and not to the external calling code. Copy the arrays at Train, so that a later external mutation does not change the learned answers.

**Accuracy.** The control without copies 45/47 tests, the final record 47/47. These are contract tests, not the accuracy of 47 training tasks and not an independent training experiment.

**Useful indicator before → after.** Two concrete mutation cases stop breaking the memory. The final journal confirms 47 passed; the publication of the original repair belongs to history.

**Deteriorations and limits.** The time of the final set 17.0755s is not an A/B comparison; a memory/performance percentage is absent.

**Admission: REPAIR; HISTORICAL_IMPLEMENTATION.** The preservation of a learned answer under an external mutation is an independent ground. Only the assigned remainder/acceptance stays in the queue, not a repeated introduction of already existing copies.

Sources: [1: 102-late-transfer-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md>); [2: 108-router-memory-transfer-audit-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/108-router-memory-transfer-audit-2026-10-30.md>); [3: Run-DatasetRouterMemoryOwnershipTests-CONTROL-input-array-copy-removed.log](<C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R3-DATASET-ROUTER-MEMORY-attempt-0001/Run-DatasetRouterMemoryOwnershipTests-CONTROL-input-array-copy-removed.log>); [4: Run-DatasetRouterMemoryOwnershipTests-FINAL-after-restore.log](<C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R3-DATASET-ROUTER-MEMORY-attempt-0001/Run-DatasetRouterMemoryOwnershipTests-FINAL-after-restore.log>).

### N48. 102-R4 — repair of the atomic replacement of a dataset

**Experiment and change.** R102-R4: Clear-before-read erased the accepted memory if the new batch could not be read. First build the full new dataset, publish it only at success; a lawful empty replacement stays allowed.

**Accuracy.** Control 52/56 tests, final 56/56; these are four contract violations, not a growth of the model's accuracy by 4/56.

**Useful indicator before → after.** At a malformed replacement the old learned answers are kept. The final journal confirms 56 passed.

**Deteriorations and limits.** The time of the final set 12.0273s is not an A/B. The cost of the temporary new state was not measured separately.

**Admission: REPAIR; HISTORICAL_IMPLEMENTATION.** A loss of accepted memory at a failed save is a direct independent ground. The already introduced atomicity must not be counted a second time as a new improvement.

Sources: [1: 102-late-transfer-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md>); [2: 108-router-memory-transfer-audit-2026-10-30.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/108-router-memory-transfer-audit-2026-10-30.md>); [3: Run-DatasetRouterTrainingAtomicityTests-CONTROL-clear-before-read-restored.log](<C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R4-DATASET-ROUTER-ATOMICITY-attempt-0001/Run-DatasetRouterTrainingAtomicityTests-CONTROL-clear-before-read-restored.log>); [4: Run-DatasetRouterTrainingAtomicityTests-FINAL-after-restore.log](<C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R4-DATASET-ROUTER-ATOMICITY-attempt-0001/Run-DatasetRouterTrainingAtomicityTests-FINAL-after-restore.log>).

### N49. 29-W1 — repair of the first warmup step

**Experiment and change.** P12: at the first warmup step LR0 came out, which the updater rejected before a real update. Correct only the zero-step/indexing of the first SFT step, keeping the assigned rest of the schedule.

**Accuracy.** Answers 2/4 before/after and in both arms; there is no accuracy gain.

**Useful indicator before → after.** Assigned effective updates 0→4; the ability to perform the assigned training is repaired. The relative percentage from 0 is not determined.

**Deteriorations and limits.** The E1 probability of gold got worse by about 0.27636%, the margin by about 3.258%; this is less than 5%, but there is no useful accuracy gain anyway. The experiment does not allow changing the schedule globally.

**Admission: REPAIR.** The loss of the assigned first update is a proven execution error; it is lawful to mend it separately from the question whether these four steps improved the answers.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001/metrics.json>); [3: 88-gradient-warmup-transfer-repair-plan-2026-10-28.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/88-gradient-warmup-transfer-repair-plan-2026-10-28.md>); [4: 95-experiment-transfers-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md>).

### N50. 95-S2 — repair of the numerical tail of the sampler

**Experiment and change.** Audit of the transfer of P08: a numerically incomplete positive mass and the fallback of the last index can choose a masked zero token at a draw close to 1. Sum the finite positive mass, scale the draw by it, use a strict CDF boundary and the fallback of the last positive element.

**Accuracy.** There is no new accuracy A/B of this numerical correction; the original P08 had 2/4→2/4 actual answers.

**Useful indicator before → after.** The required boundary: a zero/masked token is never returned from the tail. The plan of ≤64 clean Sample calls is a future check, not a performed result of this session.

**Deteriorations and limits.** The common transfer of the P08 composition has a separate memory HOLD (+155.65% allocations); the tail fix does not remove it. The gain percentages of the tail repair were not measured.

**Admission: REPAIR.** A proven error of restoring an allowed token from the distribution gives an independent ground. The gain of the whole composition must not be attributed to it.

Sources: [1: 94-experiment-transfers-audit-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/94-experiment-transfers-audit-2026-10-29.md>); [2: 95-experiment-transfers-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md>); [3: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/report.md>).

### N51. 95-S3 — repair of the embedding memory metadata

**Experiment and change.** Audit of the memory transfer: PredicateIds/DomainTags stay externally mutable arrays at the input and the output. Make owned copies of exactly these typed metadata at Train and at issuing; an immutable string Output does not require an invented generic deep clone.

**Accuracy.** There is no independent A/B of accuracy. The future check of 1 row/6 readings is a contract acceptance, not an already measured growth.

**Useful indicator before → after.** Before: an external mutation could change the address/semantic tags of the accepted memory. After, according to the accounting, the copies exist; the ingress and egress of the ordinary consumer must be confirmed.

**Deteriorations and limits.** The memory/time of copying were not measured. The percentages of P19 must not be carried over to this other typed consumer.

**Admission: REPAIR.** Protecting the saved features from a foreign mutation is an independent ground. This is a separate contract, and not a repeated training experiment.

Sources: [1: 94-experiment-transfers-audit-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/94-experiment-transfers-audit-2026-10-29.md>); [2: 95-experiment-transfers-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md>).

### N52. P08-CONSUMER — check of the ordinary generator

**Experiment and change.** P08: the TopK+TopP composition on the logits of the restored trained state; the task is to prove the ordinary consumer of this state. Check the real generator on S1, the real hashes/optimizer step and the actual emitted tokens; do not substitute the observed calls by declared zeros.

**Accuracy.** Actual answers 2/4→2/4. On T1, P(correct)=.86879754→1 (+15.10%); the wrong alternative 13.12%→0, but the sampled answers are the same.

**Useful indicator before → after.** Both arms use the common 4 SFT updates 400→404; they cannot be counted as an effect of the sampler. A separate consumer check is not a new A/B of an improvement.

**Deteriorations and limits.** Resource measurement: allocations10120→25872bytes per call for T2/E1/E2 (+155.6522%); 800 warmup+8000 measured calls. The common composition remains HOLD, regardless of CPU.

**Admission: VERIFY; HOLD_GLOBAL.** The check of the real trained consumer is lawful as a closure of the proof. The algorithm as a whole does not pass the 5% criterion because of memory; the presence of already introduced code is not equal to admission.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/report.md>); [2: receipt.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/sampler-resource-0001/receipt.json>); [3: warmup-trend-correction.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/sampler-resource-0001/warmup-trend-correction.md>); [4: evidence-boundary-correction.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/consumer-completion-0001/evidence-boundary-correction.md>); [5: 91-positive-transfer-followup-audit-2026-10-28.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/91-positive-transfer-followup-audit-2026-10-28.md>); [6: 92-positive-transfer-followup-plan-2026-10-28.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/92-positive-transfer-followup-plan-2026-10-28.md>).

### N53. P09-CONSUMER — check of the cache of the restored state

**Experiment and change.** P09: full forward against cache/chunks on one restored trained state. Confirm the actual restored weights, cache invalidation/chunks and the ordinary readout without additional hidden training.

**Accuracy.** All 21504 numeric outputs matched bytewise, top84/84 and answers 4/4 matched; the true accuracy 2/4→2/4.

**Useful indicator before → after.** Allocations7010408→7102120bytes (+1.308%); median wall-time7.015→7.289ms (+3.906%). The common 4 SFT updates are not a cache gain.

**Deteriorations and limits.** Total time100.110→35.314ms is distorted by a single outlier/the order; it is not a proven saving. Small regressions <5% do not create a positive useful gain, which is not shown here.

**Admission: VERIFY; NO_NEW_P1_OR_P2.** The acceptance of the equivalence of restoration and cache is lawful. There is no independent measured improvement in this row, therefore it cannot be called one more positive experiment.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0901/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0901/results/attempt-0001/metrics.json>); [3: 92-positive-transfer-followup-plan-2026-10-28.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/92-positive-transfer-followup-plan-2026-10-28.md>); [4: 95-experiment-transfers-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md>).

### N54. 102-R7 — repair of recognizing a degenerate meter

**Experiment and change.** P30 and P40: the meter declared a factor useful/confirmed where the panel does not distinguish the arms. Compute actual observations and baseline/headroom for a concrete panel; classify the inability to check separately from a negative result.

**Accuracy.** P30 answers 4/4 in both arms; with any alpha, the same winner. P40 accuracy50% for both, spread0; the difference headroom50 p.p. concerns the measurability of the panel.

**Useful indicator before → after.** Before: a match of answers/numbers could get a wrong hypothesis status. After, according to the accounting, separate evaluators use the observations. There is no separate A/B of the repair.

**Deteriorations and limits.** Neither a positive margin nor the kept 50% by themselves confirm the usefulness of the trained coefficient. A resource saving is not established.

**Admission: REPAIR.** A defect of classifying an experimental result is an independent diagnostics ground; this is not one more training gain.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3001/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3001/results/attempt-0001/metrics.json>); [3: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4001/results/attempt-0001/report.md>); [4: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4001/results/attempt-0001/metrics.json>); [5: 102-late-transfer-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md>).

### N55. 102-R8 — repair of binding a correction to the original result

**Experiment and change.** P31: an outdated budget/counter against the actual ledger; an effective correction linked to the hash of the original file is required. Attach a correction only to an exactly matching source path/hash/field, keeping the original raw; do not trust a bare experiment name.

**Accuracy.** The repair does not change the answers and has no A/B of accuracy of its own. The original gain of P31 was on verbatim known rows, not on 3 new ones.

**Useful indicator before → after.** Actual accounting: 6 lessons, 21 queries within the budget + 4 additional = 25. The historical 27/budget=false is kept next to the explanation; it is not rewritten as if it had always been 25.

**Deteriorations and limits.** Applying a foreign/outdated correction must be rejected. There was no saving 27→25 at all: the description of the work already performed is corrected.

**Admission: REPAIR.** A wrong count and an unbound correction are a direct ground of a diagnostics repair; the number of fixed fields is not a training improvement.

Sources: [1: report.md](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3101/results/attempt-0001/report.md>); [2: metrics.json](<C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3101/results/attempt-0001/metrics.json>); [3: 102-late-transfer-repair-plan-2026-10-29.md](<C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md>).

## Data for integration

Each row of the array is one of the 54 independent work items. The accountingId field keeps the link to the original accounting; id is the exact working designation. The sources are the absolute addresses of the primary reports/raw, or of the addressed audit when the repair has no independent experiment of its own.

```json
[
{"accountingId":"N01","id":"135-R01-INTERFACE","kind":"repair of the interface contract of the measurement","experiment":"Not an independent experiment. TranslationMachine stopped implementing ILearningMachine: EvaluateAsync got a third optional argument expectedStateVersion that is not in the interface.","change":"Restore EvaluateAsync(evalSet,ct) with exactly two arguments; move the check of the named version into a separate EvaluateAtVersionAsync(evalSet,expectedStateVersion,ct).","accuracy":"There is no accuracy A/B at all for the signature correction. This work item does not concern the owner/payload choice of P111.","beforeAfter":"Before: a method with a third argument, even an optional one, does not implement the two-argument member of the interface. The current source: EvaluateAsync on lines 727–732 has exactly two arguments and delegates to the separately named EvaluateAtVersionAsync on 743–746.","regressions":"The historical non-buildable state is described in the comment 719–726; a new build was not run here. The match of the current signature was read directly; this does not prove that the other consumers and the runtime pass. Percentages were not measured.","admission":"REPAIR_CONTRACT; NO_LEARNING_GAIN_CLAIM","reason":"The ground is a specific broken contract of the measurement and the impossibility of building the corresponding area, not an improvement of training. This is an already introduced repair of the interface; an independent positive experiment or priority I/II does not follow from it.","sources":["C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N02","id":"135-R01-CONCURRENCY","kind":"repair of the state","experiment":"The analysis of concurrent fixes and a late state evaluation in audit 134; an observed production race is not claimed.","change":"Publish a memory change and its evaluation with a version check; a late evaluation of S0 must not replace the evaluation of S1.","accuracy":"There is no new A/B of answers.","beforeAfter":"A scenario was analysed: two readers of v7 publish v8, and the last save loses the first change. The attachment of an old evaluation to a new memory was analysed separately. These are logical counterexamples, not a measured frequency of failures.","regressions":"According to the accounting, CAS partly exists; the chain of the chosen payload and the evaluation version stay boundaries. The percentages of losses/load were not measured.","admission":"REPAIR","reason":"Protecting already accepted fixes and the reliability of the diagnosis is an independent ground; the percentages of training gain are not applicable here.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N03","id":"135-R09-PAIR","kind":"repair of the memory address","experiment":"P106 and audit 123/134: the service PAIR key could include a semantic admission with zero similarity; different writers and readers use related keys.","change":"Canonicalize the key uniformly at writing, fixing, reading and restoration; separately confirm RULE/import and a lawful positive case.","accuracy":"There is no independent A/B of this transfer. A fix of the P106 annotation is not equal to a fix of all word roles.","beforeAfter":"Before: a service pair could be counted as a semantic ground. According to the accounting, the canonicalization is already introduced; the full ordinary cycle of writing/reading/loading still requires acceptance. The percentage was not measured.","regressions":"At P106 the punctuation cases kept 0/2; this is a limit of the original experiment that the canonicalization did not remove.","admission":"REPAIR","reason":"A lawful repair of a false admission and of the restoration of keys; it must not be presented as a new growth of the model's accuracy.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/26-arm-B-reads-and-verdicts.json"]},
{"accountingId":"N04","id":"135-R02-EXECUTION","kind":"repair of the launch diagnostics","experiment":"Audit 134 of the common boundary build/run and former attempts; there is no independent training A/B.","change":"Separate the completion state of the build and of the execution, link the receipt with the really executed callback and the consumed files, apply a common deadline.","accuracy":"The accuracy of the model is not measured by this.","beforeAfter":"A path was analysed: a common terminal after build suppresses run, callback=0, but exit=0. An explicit non-launch must result, and not a successful result. Separate child repairs belong to the same work.","regressions":"The number of suppressions that really happened and the time saving were not measured. A new run was not performed in this research session.","admission":"REPAIR","reason":"An execution diagnostics error is a direct independent ground of the queue; not an optimization of training.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N05","id":"T110","kind":"qualification of the numerical kernel; the global transfer is held","experiment":"P110: scalar and vector computation of one projection on one trained state; an independent double-oracle.","change":"Check the numerical equivalence of the saved outputs and the tolerance limits; do not transfer the local kernel as a speed-up of the whole training.","accuracy":"A=12/16, B=12/16; accuracy gain 0. The general training 0/16→12/16 is not an A/B of the kernel.","beforeAfter":"Max. absolute error 1.3435864723e-6→5.6376216051e-7 (−58.04%); max. relative 2.0233471079e-5→3.2370326193e-5 (+59.98%). Argmax divergences A/B=0.","regressions":"The error of the separate coordinate token0 grew by about 188.77%, token1 by 22.48%. The internal time of the kernel .5039→.7418ms (+47.21%), the external one 3.8354→1.3959ms; order/JIT are not separated. This is not a proven common speedup.","admission":"HOLD_GLOBAL; VERIFY_SAVED","reason":"An improvement of one aggregate does not cancel a deterioration of another; a saved qualification of equivalence is admissible. A useful gain of the ordinary training consumer is not proven.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11001/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11001/results/attempt-0001/raw/scalar-equivalence.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11001/results/attempt-0001/raw/corruption-control.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-130-p110-numeric-projection-disposition-2026-11-02.md"]},
{"accountingId":"N06","id":"T112","kind":"repair of the meter and of the data provenance","experiment":"P112: a split by rows against a split by material family with training one and the same unit.","change":"Link the split, training, the report and the control with one unchanged actually read material; exclude the intersection of related examples.","accuracy":"EXAM 2/4→2/4, DEV 1/2→1/2; a constant answer also 2/4. In the exam 2 rows were acquired and 2 lost.","beforeAfter":"Overlapping families 2→0; DEV confidence .7143/.8845→.3333. This is a removal of a leak and of a false confidence, and not a quality gain.","regressions":"The label balance changes 4R/2B→3R/3B; the family control changes the training composition. A decrease of confidence must not be declared a correctness regression or a new accuracy gain.","admission":"REPAIR","reason":"A proven dishonesty of the independence of the check justifies a diagnostics repair. A new transfer must confirm the actually consumed bytes; there is no separate A/B of such a transfer.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/results/attempt-0001/raw/material-ledgers.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-132-p112-material-lineage-transfer-2026-11-02.md"]},
{"accountingId":"N08","id":"T113","kind":"a conditional representation policy","experiment":"P113: a common L2 normalization of text and predicates against a separate normalization of channels with equal weights.","change":"Keep the joint normalization by default; consider a separate opt-in only for a named consumer and its useful metric.","accuracy":"EXAM 4/4→4/4, retention8/8→8/8, short queries 4/4→4/4; acquired 0, lost 0.","beforeAfter":"The share of predicate energy of long queries about .00124→.5; the artificial arithmetic margin −.000935→+.499376. This is a change of geometry, and not an additional right answer.","regressions":"The predicate share of the short channel falls by about 9.48% as a planned redistribution; by itself this is not a regression of a useful metric. Allocations1237464→1051624 are not qualified with respect to order/JIT.","admission":"HOLD_GLOBAL; CONDITIONAL","reason":"There is no measured useful gain of the ordinary consumer. Neither a larger energy nor its decrease by themselves give priority I/II; a global transfer is not justified by the original experiment.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11301/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11301/results/attempt-0001/raw/channel-receipts.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11301/results/attempt-0001/raw/arithmetic-fixture.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-133-p113-channel-balance-disposition-2026-11-02.md"]},
{"accountingId":"N09","id":"135-R08-P114","kind":"repair of the zero DPO weight","experiment":"P114: A processes pairs of weights [1,0] with a lower threshold .01; B excludes the zero one; C contains only the positive one.","change":"Do not run Forward/Backward and do not count the zero pair in the denominator; confirm the match of B with C.","accuracy":"The ordinary accuracy 2/4→2/4; a constant answer also 2/4. No growth of accuracy was found.","beforeAfter":"Forward8→4 and Backward4→2 (−50% of calls); the normalized weight of the positive pair .990099→1. B matches the P-only C in weights/moments within tolerances.","regressions":"A separate boundary of the tiny-positive floor remained; the all-zero case was not run in the original training experiment. The time/memory percentages of the ordinary consumer are not established.","admission":"REPAIR; CONDITIONAL_P1_COST","reason":"A zero pair must not change the gradient — an independent error. Half as many calls prove the local volume of work, but not a full resource admission and not a quality gain.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11401/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11401/results/attempt-0001/raw/arms.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11401/results/attempt-0001/raw/fingerprints-and-comparisons.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N10","id":"124-S03","kind":"repair of the admission diagnostics","experiment":"P104 and audit 123: the router trusted the saved PassedGate and thresholds, admitting non-numeric/inadmissible observations.","change":"Check the finiteness and the range of observations, apply the trusted thresholds before the ordinary Route/ExecuteAsync.","accuracy":"There is no training A/B; the acceptance gate is not the accuracy of an answer.","beforeAfter":"Before: the saved flag could permit a launch with an unfit evaluation. After: according to the accounting, the finite+trusted threshold code is introduced; its own negative and ordinary cases are still separate from the existence of the code.","regressions":"The frequency of such checkpoints and the resource price were not measured. Old tests with a constant good gate did not check this error.","admission":"REPAIR","reason":"A false conclusion of the meter about readiness is an independent ground. An invented percentage of training improvement is not required.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/results/attempt-0001/report.md"]},
{"accountingId":"N11","id":"124-S06","kind":"repair of the evaluation restore","experiment":"P104/audit 123: the local threshold .75, but the import could accept accuracy .1; the second ImportCheckpoint copied PassesGate directly.","change":"One validator of finiteness, range and the threshold .75 for both load paths before changing the state and a repeated export.","accuracy":"There is no training accuracy comparison; .1 and .75 are admission values, and not A/B results.","beforeAfter":"Before: .1 does not pass the local gate, but passes the import at valid references. The required result: both entries reject .1/.749 and accept the lawful .75 equally. The code of the common validator is already named in the accounting.","regressions":"This is a reachable contract divergence, and not an established historical incident with a bad checkpoint. Performance was not measured.","admission":"REPAIR","reason":"An error of restoration and of re-saving the diagnosis falls directly under an independent repair.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/results/attempt-0001/report.md"]},
{"accountingId":"N12","id":"127-M02b","kind":"repair of restoring a readable answer","experiment":"P101: on saved states the generator chose a single byte 182 that does not form a finished character.","change":"Distinguish a mask of admissible candidates before the choice from cutting an unfinished tail of an already ready string; confirm the admissible UTF8 continuations.","accuracy":"At points 25 and 50, the restriction to admissible single-token answers returned EXAM0/2→1/2 (+50 p.p.; the relative percentage from 0 is not defined). At 100 it did not fix the answer.","beforeAfter":"Of 20 saved readings, 6 had an inadmissible top token; 2 became correct. In 14 lawful rows the tokenID and logit matched byte for byte. 0 new optimizer updates.","regressions":"At 100 a lawful but wrong asterisk is chosen. A mask only for a single character does not automatically allow general UTF8 generation. The current trim-tail does not prove a pre-choice mask.","admission":"REPAIR","reason":"The restoration of a readable answer has an independent ground; the effect is local and does not remove the model deterioration caused by continued training.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10101/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N13","id":"124-S01","kind":"repair of the negative controls","experiment":"P104 and audit 123/134: the old 'controls' returned false by enum, without passing the damaged object through the real meter.","change":"Check an honest and an intentionally damaged record by one real path; separate an execution exception from a right negative result.","accuracy":"P104 attempt2 had lawful 2/5→4/5 and correct outcomes 3/5→5/5; this is the original experiment, not a gain of the control repair.","beforeAfter":"The new saved repair record contains 9 distinguishable pairs; 16 old conditions remain uncovered. The number boolean=21 is not equal to 21 proven controls.","regressions":"SafeRun, which turns any exception into false, may accept a breakage as a successful rejection. There is no full percentage of fixed meters.","admission":"REPAIR","reason":"An explicit defect of admission diagnostics is an independent ground. What enters the queue is the reliability of the check, and not a repeated accuracy increase.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/results/s02-repair-0001/negative-controls-replay.json"]},
{"accountingId":"N14","id":"124-S05","kind":"repair of the consistency of the saved meaning","experiment":"P106 raw armB: the fixed pattern/signature coexist with «проверь» (check)=NOUN and «файл» (file)=VERB/IMPERATIVE, lemma «фай» (a truncated stem).","change":"Fix a single semantic result together with the tokens, POS, roles and tags; do not change only the two top fields.","accuracy":"The punctuation rows keep 0/2. For this holistic repair there is no independent A/B yet.","beforeAfter":"Before: the annotation and the roles of the same words contradict each other; the two top rows may look fixed. Required after: a consistent parse and saving/reading of the same result.","regressions":"The suffix rule wrongly counts «файл» (file) as a verb; a fix of only the annotation cache does not remove the tokenization error. Resources were not measured.","admission":"REPAIR","reason":"There is a primary raw with a contradictory restored parse. This is a lawful repair of the answer integrity, but without a claimed percentage of accuracy gain.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/26-arm-B-reads-and-verdicts.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10601/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N15","id":"124-S07","kind":"repair of the report and of the saved conclusions","experiment":"P103: the raw conclusion about forgetting was refuted — two independent Train were compared, not a continuation of one trajectory; an addressed correction was created.","change":"The ordinary reporter must apply the checked correction by source hash/path/JSON pointer and keep the original history.","accuracy":"There is no A/B of accuracy for the repair. The old claim about forgetting must not be counted as a measured effect.","beforeAfter":"Before: the ordinary report may repeat an already refuted conclusion. A helper for reading corrections exists; the connection with the ordinary reporters stays a separate work.","regressions":"A correction with a foreign hash must be rejected. A historical raw must not be silently overwritten, and a quality counter must not be improved by renaming.","admission":"REPAIR","reason":"A fix of a proven diagnostics error is lawful regardless of the percentage; the presence of a helper is not equal to a fix of the user report.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10301/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/experiments-v2/_audits/2026-11-02-post107-audit/codex-claim-corrections.json"]},
{"accountingId":"N16","id":"124-S08","kind":"check of the transferred tie-break","experiment":"P85 and the subsequent MethodKnn repair: at an equal number of votes take into account the distance to the nearest example before the ordinal fallback.","change":"Confirm the already introduced tie resolution in the native predictor and the ordinary SemanticCompilerFacade; do not repeat the implementation.","accuracy":"There is no independent accuracy pair before/after of exactly this check work. The original P85 about the set of obligations cannot be attributed to the tie-break entirely.","beforeAfter":"The component saved check 35/35; according to the audit, native targeted and reaching the predictor through the facade are not confirmed. 35/35 are control cases, not accuracy on 35 new tasks.","regressions":"The build of the common Tests and the filter of 173 tests that belong to other work do not confirm this consumer. There is no resource comparison.","admission":"VERIFY","reason":"It is lawful as a missing acceptance of an already transferred memory reading error; this is not a separate experimental gain or a new algorithm.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8501/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N17","id":"124-S13","kind":"repair of the definition of a correct answer","experiment":"P102: calibration compares the full Trim==gold, generation uses StartsWith(gold); actual IDs were substituted by a repeated Encode of the ready string.","change":"One evaluator for calibration and the result; keep the really issued IDs separately from the re-encoded ones; reject a contradicting tail.","accuracy":"The original P102: prompted tokens 36/47→37/47 (+2.78% relative to the count), own generation 7/47; these are different ways of reading, not a gain of the scorer repair.","beforeAfter":"Before: a contradicting answer with a right beginning could be counted as right. After, the full assigned semantic condition must be checked. The repair has no A/B of its own.","regressions":"In the original P102, exam loss1.5593541→1.5593718 (+0.00114%) got worse while token accuracy grew; new training is not required for an honest recount of the verdict.","admission":"REPAIR","reason":"Explicitly different definitions of correctness and non-real emitted IDs are an independent diagnostics defect, and not a proven training improvement.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N18","id":"127-M05a","kind":"repair of the observability of the search","experiment":"P66: KnnReached was derived from the name of the chosen adapter, and not from the event of a search attempt.","change":"Record search_attempted, the number of candidates/admissible ones, the chosen lesson and the final source in the real search path.","accuracy":"The original P66 revealed 2/2 previously hidden polarity cases instead of 0/2; the translation quality was not improved by this. This repair has no A/B of answers.","beforeAfter":"From the old raw one can learn selected/not-selected; attempted=NOT_MEASURED. Unknown must not be replaced by false. The new receipt must distinguish an early exact, a search without admissible ones and a chosen neighbour.","regressions":"The old raw do not allow restoring the missing event. The percentage of visits and the speed gain were not measured.","admission":"REPAIR","reason":"A false observation of execution is an independent diagnostics error; the repair is lawful without an invented A/B.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/frozen-flow-raw.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N19","id":"127-M05b","kind":"repair of the work count","experiment":"P66: pairSimilarityEvaluations reflected the number of admission/pair decisions, but repeated physical ComputeTokenOverlap were not counted.","change":"Count each real callable in a single wrapper with categories admission/grid/oracle/edge; keep unique pairs and updates separately.","accuracy":"The accuracy of the answer is not the subject of this work item.","beforeAfter":"The historical 12 admission evaluations are not equal to the full number of calls; the audit keeps 12+1 and an additional evaluation of 26 (source-derived 39). The ledger must grow by 1 at an additional call even of the same pair.","regressions":"This is a correction of an understated cost, not a reduction 39→12 and not a found saving. There is no measured after of its own yet.","admission":"REPAIR","reason":"A proven defect of the cost meter by itself justifies the queue; no new Train are needed for an honest description.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N20","id":"T108-CARRIER","kind":"repair of the passing of features","experiment":"P108: reading predicates only from string[] against typed reading of admissible collections.","change":"Keep the predicates from List/read-only carriers, and explicitly reject an unsupported/damaged carrier.","accuracy":"Routing 12/12→12/12, controls8/8→8/8; the answers were already copied from memory and do not prove the quality of the features.","beforeAfter":"Delivered predicates 4/12→12/12 (+200% relative; +66.67 p.p.); a named refusal on an inadmissible carrier0/2→2/2 (the relative percentage from 0 is not defined).","regressions":"The historical trace of consumed files/finalization is incomplete; do not count the repair receipt as a new training result. There is no resource A/B.","admission":"REPAIR","reason":"A silent loss of saved/passed features and the absence of a diagnosis are an independent ground; not a growth of the model's accuracy.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/126-p108-predicate-carrier-transfer-2026-11-02.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801/results/m06-repair-0001/m06-measurer-repair-receipt.json"]},
{"accountingId":"N21","id":"FIX-KDP","kind":"a single work item of reading the domain memory and of the addressed correction","experiment":"KDP compares the base reading with domain principles; KDR separately adds routing and functions. P111/T111 is a child check of the owner of the correction, not a 55th independent work item.","change":"Switch on the domain rules through the lawful constructor; keep the owner unit from the choice to the change and the restoration of the state.","accuracy":"KDP S1: RU5/8→8/8 (+60%), HE6/8→8/8 (+33.33%), OR5/8→8/8 (+60%); CS6/8 and EN8/8 without change. KDR: fixed10/46→domain24/46→domain+functions28/46.","beforeAfter":"The pure addition of functions KDR24→28 (+16.67%); the full 10→28 mixes two factors. P111 correct owner1/2→2/2, foreign changes 1→0; allocations33752→33752 per transition.","regressions":"KDP HE-retention4/4→3/4 arises in the common training trajectory and is not proven as an A/B regression of the principles. In KDR, RU/HE routes0/8 remain a failure. The resources are mostly process-wide; the full −5% limit is not confirmed.","admission":"CONDITIONAL_P1; REPAIR_OWNER","reason":"There is a local growth of right readings >5%, but a broad switch-on requires an ordinary consumer/resources. The protection of addressed saving of a fix has an independent ground. Do not claim accelerated training.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDP01/results/attempt-01/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDP01/results/attempt-01/raw.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDR01/results/attempt-01/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KDR01/results/attempt-01/raw.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11101/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11101/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/74-knn-domain-constructor-transfer.md"]},
{"accountingId":"N22","id":"FIX-P51-TOPIC","kind":"repair of the exact-memory address","experiment":"P51: the same source text in different topics conflicts in ExactSourceMap.","change":"Include the topic in the key at the writer, the reader and the checkpoint, keeping the lawful old profile.","accuracy":"Ordinary consumer2/4→4/4 (+100% relative; +50 p.p.); training controls2/3→3/3 (+50%).","beforeAfter":"False acceptances 1→0; distinguishable exact keys 2→3 (+50% of records). This is the prevention of a collision of already learned answers.","regressions":"ArmA with the full machine and ArmB with the direct flow do not give comparable time/allocations. Heap670472→833168 was taken cumulatively, not as an independent A/B. The price of the additional key is not qualified.","admission":"REPAIR; CONDITIONAL_P1","reason":"A collision of addresses of a saved answer justifies the repair. The local accuracy passes the threshold >5%, but a full priority I over all resources is not proven yet.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5101/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5101/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5101/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N23","id":"FIX-P52-TAGS","kind":"repair of the metadata of a learned answer","experiment":"P52: for the chosen pair the grammatical tags of the opposite side were used.","change":"Write and read the tags of exactly the chosen answer consistently with its tokens.","accuracy":"Exact translation 4/4→4/4; correct tense tags on saving 0/2→2/2 and on the actual parse 0/2→2/2.","beforeAfter":"Improvement of the tags +100 p.p.; the relative percentage from zero is not defined. This is a fix of the content of a saved pair, and not four more right translations.","regressions":"The exact-map bypasses KNN; full RULE keys 0/4 reachable. The helper correction by itself does not close the outdated tokens/tags; prefix collisions remain.","admission":"REPAIR","reason":"The primary experiment shows wrong saving/restoration of grammatical metadata. A lawful independent repair; there is no common gain of translation accuracy.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5201/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5201/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N24","id":"FIX-P54-PHRASE-COVERAGE","kind":"a conditional change of the phrase choice","experiment":"P54: greedy takes a long first phrase and leaves a word over, bounded partition finds a covering set.","change":"Choose the partition with full admissible coverage within a limited range; keep the fallback and the length limit.","accuracy":"Panel 3/4→4/4 (+33.33%; +25 p.p.), controls3/3→3/3. On the main query, 2/3→3/3 words are covered.","beforeAfter":"The useful gain is one more right assembled answer. The eight-word edge with 2→3 covered words is still rejected; the nine-word fallback does not change.","regressions":"Allocated bytes19336→33872 (+75.18%). The observed time 37983.8→130173µs (+242.71%) is not separated from JIT/order, but cannot be declared admissible through the CPU exception.","admission":"HOLD_UNCONDITIONAL; CONDITIONAL_REPAIR","reason":"By the criterion >5% without >5% of other deteriorations, an unconditional transfer does not pass because of memory. A limited repair of a concrete wrong reading with an explicitly accepted price is possible; the independent ground and the resource boundary must be named.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5401/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5401/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N25","id":"FIX-P56","kind":"repair of a false word match","experiment":"P56: a search through Contains accepts a part of a word as the required whole term.","change":"Check the boundaries of the whole term in the assigned signature branch, keeping the admissible forms.","accuracy":"Main panel 3/4→4/4 (+33.33%), edge2/4→4/4 (+100%); controls/coverage 4/4 unchanged.","beforeAfter":"False acceptance 1→0; a concrete issuance of a foreign answer by a substring is fixed.","regressions":"The real native signature differs from the copy: ordinary reachability is not proven. «not ready» is accepted in both arms; polarity is outside this factor. Train allocations41808→39416 (−5.72%) are not qualified with respect to order.","admission":"REPAIR; CONDITIONAL_P1","reason":"A wrong reading of a saved pair gives an independent narrow ground. The gain >5% is local; it must not be extended to all Contains and to an unconfirmed ordinary consumer.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5601/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5601/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N26","id":"FIX-P60","kind":"a memory saving with an answer regression","experiment":"P60: remove repeated records of one pair created by full/prefix/structure paths.","change":"Keep a unique pair once while keeping the semantics of admission and of the full answer.","accuracy":"Training controls4/4→4/4. A new query with please: A refuses, B answers without «please»; this does not prove a full new right answer.","beforeAfter":"Memory 1704→1164bytes (−31.69%); pairs12→8 (−33.33%); duplicates 4→0; unique pairs 8→8.","regressions":"On the polarity case an incomplete answer appears instead of a refusal: false acceptance 0/1→1/1. Train333000→16104bytes and 236→5ms compare different full/warmed-up paths, not a causal gain.","admission":"HOLD_UNCONDITIONAL","reason":"There is a saving >5%, but the original experiment reveals a deterioration of correctness. Only a limited repair of duplication keeping the refusal/full answer is admissible in the queue; an unconditional switch-on is unlawful by the user's rule.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6001/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N27","id":"FIX-P62","kind":"repair of a foreign answer on a weak match","experiment":"P62: the full source signature admits an answer by an irrelevant partial match.","change":"Apply the original source guard with the threshold .35 before issuing a saved pair.","accuracy":"Component 1/3→3/3 (+200%; +66.67 p.p.); ordinary consumer2/2→2/2.","beforeAfter":"Foreign answers 2→0; correct refusal on an unknown input 0→1. Two of three ordinary branches bypass the checked memory.","regressions":"The resources of the arms were not measured separately; the time difference is mixed with JIT. The component gain must not be attributed to the whole ordinary flow.","admission":"REPAIR","reason":"A refusal instead of a foreign restored answer is an independent ground of a narrow repair. There is no measured growth of ordinary accuracy.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6201/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6201/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N28","id":"FIX-P64","kind":"repair of the admission of a candidate in the cascade","experiment":"P64: the found top candidate is unfit, but the search stops before a lawful lower candidate.","change":"Check the admissibility of a candidate before the final choice/limitation of the list and look for an admissible next one within the set boundary.","accuracy":"Component 1/2→2/2 (+100%; +50 p.p.), ordinary2/2→2/2; the saved lawful controls without losses.","beforeAfter":"Lookup1→2, in the worst described case 1→3. Inadmissible target 0 in both arms on 14 readings; after the restoration the result is kept.","regressions":"The number of accesses grows +100%/+200%; this is a structural cost, not a measured CPU and not a free exception. Time/memory by arm are absent. A limitation before the check may still lose the sixth lawful candidate.","admission":"REPAIR","reason":"Wrong restoration/discarding of lawful memory justifies a fix. There is no full admission of the optimization under the 5% rule; a separate control cap/admission is mandatory.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6401/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6401/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N29","id":"FIX-P65","kind":"conditional admission of a verified new lesson","experiment":"P65: a confirmed contrast pair is included in the memory; earlier it did not pass admission.","change":"Accept only an addressed verified contrast pair together with a proof of truth and an ordinary consumer receipt.","accuracy":"Ordinary consumer2/3→3/3 (+50%; +33.33 p.p.); there are no lost correct rows in the panel.","beforeAfter":"Pairs 3→6, exact entries1→2 (+100% in count). One new trusted manifest is required.","regressions":"The number of records doubled; bytes/retained heap were not measured. This is a price that cannot be declared ≤5%. The manifest form itself does not check the truth. The time is mixed with the warm-up.","admission":"CONDITIONAL_P1; NO_GLOBAL_ADMISSION","reason":"There is a useful local gain, but the origin and the cost of a new lesson are part of the admission. This is not a free training improvement and not an automatic permission for any contrast pair.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6501/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/111-post-p55-transfer-plan-2026-11-01.md"]},
{"accountingId":"N30","id":"R34-FB","kind":"delivery of a correction into memory training","experiment":"P42: A does not turn a user's rejection into a lesson, B accepts an addressed correction and trains the memory.","change":"Bring the ordinary feedback through to TrainStructuredBatchAsync of the correct unit with the original rejected answer and a limit on repeated application.","accuracy":"On two corrected known queries 0/2→2/2 (+100 p.p.; the percentage from 0 is not defined); the original training 8/8. This is not a held-out generalization.","beforeAfter":"Accepted lessons 0→2; exact entries8→10 and pairs24→30 (+25% in count); the state changes after actual training.","regressions":"The content of the lessons and the memory volume differ; the absence of a common price does not allow declaring an unconditional priority I. The current record of the corrected response without Train is not equal to a memory fix.","admission":"REPAIR_DELIVERY; CONDITIONAL_P1","reason":"Restoring the expected chain of a user fix is lawful as a delivery repair. The effect is remembering two really given fixes, and not improving the ability on new tasks.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4201/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4201/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4201/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/106-feedback-and-transition-memory-plan-2026-10-30.md"]},
{"accountingId":"N31","id":"R34-CA","kind":"repair of the transition-memory address","experiment":"P47: the address of the transition cache without the current predicate makes different states collide.","change":"Include the current predicate in the transition key and keep this distinction at reading/restoration.","accuracy":"Control 8/12→12/12 (+50%; +33.33 p.p.); reference4/4→4/4; no correct answers were lost.","beforeAfter":"Destructive collisions 4→0; all collisions 8→4; unique addresses 4→8 (+100%).","regressions":"Doubling the number of addresses is the price of the state; bytes/stable time are not qualified separately. The transfer is proven for the narrow experimental E30PredicateCache, not for any product dispatcher.","admission":"REPAIR; CONDITIONAL_P1","reason":"An addressing error of a saved answer is an independent ground. The local accuracy grew >5%, but the common resource/consumer admission cannot be declared closed yet.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4701/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4701/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/106-feedback-and-transition-memory-plan-2026-10-30.md"]},
{"accountingId":"N32","id":"EVID-P115-ACCEPTANCE","kind":"acceptance of the already transferred snapshot","experiment":"P115: recomputing the corpus statistics for each candidate against an unchanged snapshot with a version check.","change":"Confirm the ordinary/native consumer, cold build, invalidation and restoration of the already introduced snapshot; do not count the acceptance as a new algorithm.","accuracy":"Answers 2/4→2/4; blind10/20 are repetitions of the same four queries, not 20 independent tasks; the order of candidates matches.","beforeAfter":"Warm stemming156→4 (−97.44%); allocated159344→28336bytes (−82.22%). Cold build6800bytes,4 stems,10.0631ms; cold+warm35136bytes (−77.95% against 159344).","regressions":"The retained memory of the snapshot itself was not measured A/B. The wall-time on 4 queries is not qualified. The same number of documents does not guarantee the same data; such a damaged receipt was rejected.","admission":"VERIFY; CONDITIONAL_P1_COST","reason":"There is a strong local resource effect, but this row is the missing acceptance of an existing transfer. For a full I, retained memory, the cold path and the ordinary restoration remain.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11501/results/attempt-0001/raw/lineage-controls.json"]},
{"accountingId":"N33","id":"R31-QD","kind":"repair of the dimension diagnostics","experiment":"P18: a query of dimension 63 gets into the trained 64-dimensional search and silently returns the first answer.","change":"Before Search check the dimension and return the named QUERY_DIMENSION_MISMATCH.","accuracy":"The lawful TRAIN8/8 and EXAM4/4 unchanged. On an unlawful query, the correct refusal 0/1→1/1.","beforeAfter":"Before: review-first with cosine1 at a wrong form; after: a refusal before the search. The state size 11008bytes does not change.","regressions":"The percentage from a zero number of right refusals is not defined. This is not an increase of the model's accuracy on valid queries.","admission":"REPAIR","reason":"A false answer instead of a diagnosis of a wrong input is an independent ground of the queue.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1801/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1801/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/97-learned-knn-state-integrity-transfer-plan-2026-10-29.md"]},
{"accountingId":"N34","id":"R31-OO","kind":"repair of the ownership of the learned memory","experiment":"P19: an external change of the input DTO after Train changes the answers of A; B keeps an owned snapshot.","change":"Copy the accepted data and return a safe snapshot of the result in the assigned typed contract.","accuracy":"Before the external mutation 12/12 both; after, A9/12, B12/12 (+33.33%; +25 p.p.). TRAIN7/8→8/8, EXAM2/4→4/4.","beforeAfter":"The memory of B keeps the learned answer without an additional Train; allocated101128bytes for both on 12 Execute.","regressions":"The observed time 1.9115→2.1502ms (+12.49%) is a deterioration of wall-time in a short measurement, not the excluded CPU. JIT and the initial train are not separated.","admission":"REPAIR","reason":"Protecting an answer from a foreign mutation is a direct independent repair. On the basis of this record an unconditional resource priority I must not be declared.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1901/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1901/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/97-learned-knn-state-integrity-transfer-plan-2026-10-29.md"]},
{"accountingId":"N35","id":"R31-RF","kind":"check of the full recomputation of the trained memory","experiment":"P17: after a vocabulary change, retrain/re-encode only the new records against the whole corpus.","change":"Keep the consistency of the encoder and of all old vectors; confirm the already existing full refit with an ordinary regression case.","accuracy":"Old TRAIN6/8→8/8 (+33.33%), EXAM4/4→4/4; all rows 11/13→13/13 (+18.18%). The original retention S0=8/8.","beforeAfter":"An incomplete recomputation loses two old answers, a complete one keeps them. This is an invariant of a consistent memory, not a new way of training.","regressions":"Window encode/rebuild allocations +39184bytes (+145.43%); time +.1849ms (+19.90%). The total window allocations −12.11% are mixed with order/JIT and do not cancel the price of the rebuild.","admission":"VERIFY_REPAIR","reason":"The repair of the loss of old answers is lawful regardless of a new A/B of the check task. The full Train already recomputes the corpus; a repeated implementation is not needed. Do not claim an optimization without a price.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1701/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1701/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/97-learned-knn-state-integrity-transfer-plan-2026-10-29.md"]},
{"accountingId":"N36","id":"R32-DR","kind":"conditional integration of adding lessons","experiment":"P36: Train with only the new row replaces the corpus; Train with the full corpus keeps the old answers.","change":"If an ordinary caller really wants append, it must explicitly form the full corpus or call a separate assigned append API.","accuracy":"Before, 2/3 for both; after, A1/3, B3/3 (+200% relative to A; +66.67 p.p.). B keeps two old answers and adds a new one.","beforeAfter":"The number of stored rows 1→3 (+200%); B gets additional old presentations. This is a difference of data, not a new learner.","regressions":"Under the contract, Train means replacement; a wrong ordinary caller using replacement instead of append is not established. Changing Train itself to append would be a change of the contract. The storage price is increased.","admission":"HOLD_WITHOUT_CALLER; CONDITIONAL_REPAIR","reason":"The experiment proves the expected replacement semantics. Only a found wrong integration or an explicitly required append consumer lawfully enters the independent repair queue; the experiment does not prove a general Train error.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3601/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3601/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md"]},
{"accountingId":"N37","id":"R32-DQ","kind":"repair of the answer to an empty query","experiment":"P37: an empty query vector chooses the first label, which changes with the order of writing.","change":"Reject a query without meaningful features instead of issuing an arbitrary trained label.","accuracy":"Forward and reverse order: 3/4→4/4 (+33.33%; +25 p.p.) each; 3 lawful controls kept.","beforeAfter":"On an empty query A issues CSharp or Tests, B issues an explicit absence of an answer 000000.","regressions":"There are no new useful features and no new training; its own resource price is not established.","admission":"REPAIR","reason":"A proven false reading of memory without a ground is an independent diagnostic repair; not a new growth of ability on meaningful queries.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3701/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3701/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md"]},
{"accountingId":"N38","id":"R32-SR","kind":"conditional transfer of the skill choice","experiment":"P32: pure Jaccard gives a tie; the signal of the trained generic KNN changes the choice and the actually executed steps.","change":"Connect an observable typed learned score into the assigned SkillRetriever consumer, checking the origin of the signal.","accuracy":"All 6/12→12/12 (+100%; +50 p.p.); EXAM2/4→4/4; TRAIN4/8→8/8. 6 really chosen/loaded/executed steps changed.","beforeAfter":"The source of the useful signal is the generic Knn route prediction. The scores of SkillValueUnit itself =0 in both arms, therefore its trainability is not confirmed by the experiment.","regressions":"The resource boundary of the ordinary catalogue is not established. A on this panel is degenerate into a constant review because of ties; the result is not proven for the full catalogue.","admission":"CONDITIONAL_P1","reason":"There is a useful local effect >5%, but it cannot be attributed to another unit or counted as globally admitted without a cost and an ordinary consumer.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3201/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3201/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md"]},
{"accountingId":"N39","id":"R32-EX","kind":"check of the boundary of a known formula","experiment":"P29: the trained ExpressionCompletion memory stores known right-hand sides and refuses on unknown ones.","change":"Keep an explicit refusal for an unknown formula at ordinary consumption; do not declare the memory a solver of new expressions.","accuracy":"Cold memory 0/10; after training 8/8 known ones (4 exact + 4 whitespace variants) and 2 correct refusals. The permuted wrong RHS were not reproduced 0/8.","beforeAfter":"A constant answer gives 2/8. This is a proof of the memory of known pairs; there is no independent A/B of the new refusal wrapper.","regressions":"A generalization to new formulas and a mathematical solver were not checked. The price of a separate transfer was not measured.","admission":"VERIFY_REPAIR","reason":"An honest boundary of an answer and a refusal is admissible as an acceptance of restoring known pairs. Do not count this row as one more training improvement.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2901/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2901/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2901/results/attempt-0001/comparison.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md"]},
{"accountingId":"N40","id":"P35","kind":"repair of the voting denominator","experiment":"P35: the majority threshold is compared with the requested k, although fewer neighbours were found.","change":"Use the actual number of found neighbours in the denominator; keep the empty set policy.","accuracy":"In the changed rule 2/3→3/3 (+50%; +33.33 p.p.); the case of one neighbour is acquired, none lost. n=0 is outside the change.","beforeAfter":"A single real learned vote stops being lost; train264bytes is the same.","regressions":"Read allocations6128→9584bytes (+56.40%); the short time is mixed with warm-up. The memory violates the unconditional 5% admission rule.","admission":"REPAIR; NO_UNCONDITIONAL_P1","reason":"A wrong denominator loses an already learned answer and gives an independent ground of repair. However, this record must not be presented as an optimization/improvement with a price ≤5%.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3501/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3501/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/100-neighbor-vote-divisor-transfer-2026-10-29.md"]},
{"accountingId":"N41","id":"TEST-P49-WARM","kind":"check of the warm start conditions","experiment":"P49: 60 updates on a new task from a cold state against 600 preparatory + 60 new ones with a warm state.","change":"Create the missing check of the set dose/saved state, separating the new tasks from the retention of the old ones; the existing bootstrapper of a different dose does not replace it.","accuracy":"New 8 rows A6/8→B7/8 (+16.67%; +12.5 p.p.), EXAM2/4→3/4. The full total A6/16, B11/16 includes a different original skill.","beforeAfter":"A gets 60 updates of the new task; for B, a state was prepared separately once with 600 steps, then also 60 new ones. These 600 are the price of the producer of the saved state, not an additional 600 for each consumer. The allocations of the new ones, 96520bytes, are the same; those of the one-time preparation are 964840bytes.","regressions":"Part of the old panel for B: 6/6→3/6; old-only4/4 are kept. Eight rows have identical inputs with different gold between the tasks, therefore a loss on them does not prove pure forgetting of a consistent set. Different initial states and conflicting goals do not allow declaring warm start as a method harmful or unconditionally useful.","admission":"VERIFY; NO_UNCONDITIONAL_METHOD_ADMISSION","reason":"The check task itself is lawful: the assigned dose must be reproduced, and the training of the new task, old-only retention and the conflict of goals must be honestly distinguished. There is no comparable start/set that would justify an unconditional method; this is not a proof of a general harm of warm start.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/results/attempt-0001/arms.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/107-warm-start-learning-coverage-2026-10-30.md"]},
{"accountingId":"N42","id":"FIX-P53-BATCH-JSON","kind":"repair of the atomic saving of a lesson","experiment":"P53: a damaged JSON batch manages to partly write a lesson; B checks/prepares the whole batch before publication.","change":"Change nothing at a malformed batch, then publish a lawful batch atomically.","accuracy":"A lawful batch 3/3 for both. With an unlawful batch, A1→2/3 because of an improper lesson, B1→1/3; such an increase of A is not a useful accuracy.","beforeAfter":"Unlawfully added records 5→0, lessons 1→0. Keeping the previous state is a measurable effect.","regressions":"Valid allocations481264→535136bytes (+11.19%); invalid649856→650320 (+0.0714%). Valid time4→6ms as a single value, not a causal stable measurement.","admission":"REPAIR; NO_UNCONDITIONAL_P1","reason":"An unlawful partial saving of an answer is an independent ground despite the price. Do not call this a free quality growth or a training improvement.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5301/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5301/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/109-p53-p55-transfer-plan-2026-10-30.md"]},
{"accountingId":"N43","id":"FIX-P55-SOURCE-POLARITY","kind":"repair of the polarity of the read answer","experiment":"P55: a saved pair of the opposite source polarity passes as fit.","change":"Check the source polarity before issuing a candidate, keeping the lawful pairs.","accuracy":"Ordinary3/4→4/4 (+33.33%; +25 p.p.); component1/4→4/4 (+300%); training controls3/3 kept.","beforeAfter":"A wrong answer with the opposite polarity is removed; training is the same, the memory reading changes.","regressions":"The resources were taken for the whole process, not per arm. The native ordinary corresponds to A, B uses a copy; the transfer's own ordinary acceptance is still needed.","admission":"REPAIR; CONDITIONAL_P1","reason":"The primary record shows an error of restoring meaning. A lawful narrow repair; there is no common resource admission and no new learner improvement.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5501/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5501/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/109-p53-p55-transfer-plan-2026-10-30.md"]},
{"accountingId":"N44","id":"RF10","kind":"repair of the convergence diagnostics","experiment":"Plan 112 separates two logical diseases of monitoring and requires a second DPO consumer; there is no independent new training A/B.","change":"Diagnose separately an insufficient observation horizon and an impossible strict threshold; confirm the actual callers/configuration.","accuracy":"The training accuracy before/after was not measured for this work item.","beforeAfter":"The monitor needs 3 observations: budget<3×interval never allows firing; at budget=3×interval there is no saving yet. At threshold0 the condition difference<0 is unreachable.","regressions":"These logical conditions do not prove the number of saved updates, wall-time or kept quality. Part of the diagnostics is introduced; the remainder of the second consumer is not closed.","admission":"REPAIR_DIAGNOSTIC; VERIFY","reason":"A wrong promise of stopping/observability is an independent diagnostics defect. What lawfully enters the queue is its exact check, not an invented training saving.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/112-convergence-two-diseases-second-consumer-2026-11-01.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/118-post101-addressed-repair-plan-2026-11-02.md"]},
{"accountingId":"N45","id":"124-S02","kind":"repair of the acceptance and the budget of P107","experiment":"P107: the process could finish with exit0 regardless of the negative control; the original attempt performed 51 readings at the limit 50.","change":"Separate a right rejection from a meter error; finalize the budget and the result of the actual attempt regardless of the success of the report.","accuracy":"The original TRAIN8/8 and EXAM4/4 are the same for A/B; majority/first baselines also match. The meter repair does not add right answers.","beforeAfter":"The saved repair distinguishes 4 honest/damaged pairs. The historical 51/50 stays NOT_ACCEPTED/code7; 51 must not be turned into 50 by a recount.","regressions":"Save was then read from the same live Unit; a fresh Load is not proven. A resource A/B does not concern this work item.","admission":"REPAIR","reason":"A false successful result and an understated budget are direct diagnostics errors. A sufficient independent ground without training percentages.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10701/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-134-post113-transfer-and-experiment-audit-2026-11-02.md","C:/Projects/llm_mvp_core/experiments-v2/_audits/2026-11-02-post107-audit/s02-outcome-separation/outcome-separation-replay.json"]},
{"accountingId":"N46","id":"102-R1","kind":"repair of a duplicate memory address","experiment":"Audit 102 of late transfers: normalized identical IDs could diverge between the map and the index.","change":"Before building new memory, reject a repeated normalized ID and keep the former accepted state.","accuracy":"There is no separate A/B of quality/accuracy; this is a contract of the identity of a record.","beforeAfter":"Before: the same address could denote different records in two representations. After, according to the accounting: a duplicate ID is rejected before build. The number of historical incidents was not measured.","regressions":"A refusal on a malformed dataset must not be counted as a new right answer of the model. The resource price was not measured.","admission":"REPAIR","reason":"Damage of the addresses of saved memory is an independent ground. The already introduced code requires its own acceptance, and not a repeated implementation.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/108-router-memory-transfer-audit-2026-10-30.md"]},
{"accountingId":"N47","id":"102-R3","kind":"repair of the ownership of dataset arrays","experiment":"R102-R3: the input features and bool-labels must belong to the trained memory, and not to the external calling code.","change":"Copy the arrays at Train, so that a later external mutation does not change the learned answers.","accuracy":"The control without copies 45/47 tests, the final record 47/47. These are contract tests, not the accuracy of 47 training tasks and not an independent training experiment.","beforeAfter":"Two concrete mutation cases stop breaking the memory. The final journal confirms 47 passed; the publication of the original repair belongs to history.","regressions":"The time of the final set 17.0755s is not an A/B comparison; a memory/performance percentage is absent.","admission":"REPAIR; HISTORICAL_IMPLEMENTATION","reason":"The preservation of a learned answer under an external mutation is an independent ground. Only the assigned remainder/acceptance stays in the queue, not a repeated introduction of already existing copies.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/108-router-memory-transfer-audit-2026-10-30.md","C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R3-DATASET-ROUTER-MEMORY-attempt-0001/Run-DatasetRouterMemoryOwnershipTests-CONTROL-input-array-copy-removed.log","C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R3-DATASET-ROUTER-MEMORY-attempt-0001/Run-DatasetRouterMemoryOwnershipTests-FINAL-after-restore.log"]},
{"accountingId":"N48","id":"102-R4","kind":"repair of the atomic replacement of a dataset","experiment":"R102-R4: Clear-before-read erased the accepted memory if the new batch could not be read.","change":"First build the full new dataset, publish it only at success; a lawful empty replacement stays allowed.","accuracy":"Control 52/56 tests, final 56/56; these are four contract violations, not a growth of the model's accuracy by 4/56.","beforeAfter":"At a malformed replacement the old learned answers are kept. The final journal confirms 56 passed.","regressions":"The time of the final set 12.0273s is not an A/B. The cost of the temporary new state was not measured separately.","admission":"REPAIR; HISTORICAL_IMPLEMENTATION","reason":"A loss of accepted memory at a failed save is a direct independent ground. The already introduced atomicity must not be counted a second time as a new improvement.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/108-router-memory-transfer-audit-2026-10-30.md","C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R4-DATASET-ROUTER-ATOMICITY-attempt-0001/Run-DatasetRouterTrainingAtomicityTests-CONTROL-clear-before-read-restored.log","C:/Projects/llm_mvp_core/experiments-v2/_runners/R102-R4-DATASET-ROUTER-ATOMICITY-attempt-0001/Run-DatasetRouterTrainingAtomicityTests-FINAL-after-restore.log"]},
{"accountingId":"N49","id":"29-W1","kind":"repair of the first warmup step","experiment":"P12: at the first warmup step LR0 came out, which the updater rejected before a real update.","change":"Correct only the zero-step/indexing of the first SFT step, keeping the assigned rest of the schedule.","accuracy":"Answers 2/4 before/after and in both arms; there is no accuracy gain.","beforeAfter":"Assigned effective updates 0→4; the ability to perform the assigned training is repaired. The relative percentage from 0 is not determined.","regressions":"The E1 probability of gold got worse by about 0.27636%, the margin by about 3.258%; this is less than 5%, but there is no useful accuracy gain anyway. The experiment does not allow changing the schedule globally.","admission":"REPAIR","reason":"The loss of the assigned first update is a proven execution error; it is lawful to mend it separately from the question whether these four steps improved the answers.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/88-gradient-warmup-transfer-repair-plan-2026-10-28.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md"]},
{"accountingId":"N50","id":"95-S2","kind":"repair of the numerical tail of the sampler","experiment":"Audit of the transfer of P08: a numerically incomplete positive mass and the fallback of the last index can choose a masked zero token at a draw close to 1.","change":"Sum the finite positive mass, scale the draw by it, use a strict CDF boundary and the fallback of the last positive element.","accuracy":"There is no new accuracy A/B of this numerical correction; the original P08 had 2/4→2/4 actual answers.","beforeAfter":"The required boundary: a zero/masked token is never returned from the tail. The plan of ≤64 clean Sample calls is a future check, not a performed result of this session.","regressions":"The common transfer of the P08 composition has a separate memory HOLD (+155.65% allocations); the tail fix does not remove it. The gain percentages of the tail repair were not measured.","admission":"REPAIR","reason":"A proven error of restoring an allowed token from the distribution gives an independent ground. The gain of the whole composition must not be attributed to it.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/94-experiment-transfers-audit-2026-10-29.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/report.md"]},
{"accountingId":"N51","id":"95-S3","kind":"repair of the embedding memory metadata","experiment":"Audit of the memory transfer: PredicateIds/DomainTags stay externally mutable arrays at the input and the output.","change":"Make owned copies of exactly these typed metadata at Train and at issuing; an immutable string Output does not require an invented generic deep clone.","accuracy":"There is no independent A/B of accuracy. The future check of 1 row/6 readings is a contract acceptance, not an already measured growth.","beforeAfter":"Before: an external mutation could change the address/semantic tags of the accepted memory. After, according to the accounting, the copies exist; the ingress and egress of the ordinary consumer must be confirmed.","regressions":"The memory/time of copying were not measured. The percentages of P19 must not be carried over to this other typed consumer.","admission":"REPAIR","reason":"Protecting the saved features from a foreign mutation is an independent ground. This is a separate contract, and not a repeated training experiment.","sources":["C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/94-experiment-transfers-audit-2026-10-29.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md"]},
{"accountingId":"N52","id":"P08-CONSUMER","kind":"check of the ordinary generator","experiment":"P08: the TopK+TopP composition on the logits of the restored trained state; the task is to prove the ordinary consumer of this state.","change":"Check the real generator on S1, the real hashes/optimizer step and the actual emitted tokens; do not substitute the observed calls by declared zeros.","accuracy":"Actual answers 2/4→2/4. On T1, P(correct)=.86879754→1 (+15.10%); the wrong alternative 13.12%→0, but the sampled answers are the same.","beforeAfter":"Both arms use the common 4 SFT updates 400→404; they cannot be counted as an effect of the sampler. A separate consumer check is not a new A/B of an improvement.","regressions":"Resource measurement: allocations10120→25872bytes per call for T2/E1/E2 (+155.6522%); 800 warmup+8000 measured calls. The common composition remains HOLD, regardless of CPU.","admission":"VERIFY; HOLD_GLOBAL","reason":"The check of the real trained consumer is lawful as a closure of the proof. The algorithm as a whole does not pass the 5% criterion because of memory; the presence of already introduced code is not equal to admission.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/sampler-resource-0001/receipt.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/sampler-resource-0001/warmup-trend-correction.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001/consumer-completion-0001/evidence-boundary-correction.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/91-positive-transfer-followup-audit-2026-10-28.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/92-positive-transfer-followup-plan-2026-10-28.md"]},
{"accountingId":"N53","id":"P09-CONSUMER","kind":"check of the cache of the restored state","experiment":"P09: full forward against cache/chunks on one restored trained state.","change":"Confirm the actual restored weights, cache invalidation/chunks and the ordinary readout without additional hidden training.","accuracy":"All 21504 numeric outputs matched bytewise, top84/84 and answers 4/4 matched; the true accuracy 2/4→2/4.","beforeAfter":"Allocations7010408→7102120bytes (+1.308%); median wall-time7.015→7.289ms (+3.906%). The common 4 SFT updates are not a cache gain.","regressions":"Total time100.110→35.314ms is distorted by a single outlier/the order; it is not a proven saving. Small regressions <5% do not create a positive useful gain, which is not shown here.","admission":"VERIFY; NO_NEW_P1_OR_P2","reason":"The acceptance of the equivalence of restoration and cache is lawful. There is no independent measured improvement in this row, therefore it cannot be called one more positive experiment.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0901/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0901/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/92-positive-transfer-followup-plan-2026-10-28.md","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md"]},
{"accountingId":"N54","id":"102-R7","kind":"repair of recognizing a degenerate meter","experiment":"P30 and P40: the meter declared a factor useful/confirmed where the panel does not distinguish the arms.","change":"Compute actual observations and baseline/headroom for a concrete panel; classify the inability to check separately from a negative result.","accuracy":"P30 answers 4/4 in both arms; with any alpha, the same winner. P40 accuracy50% for both, spread0; the difference headroom50 p.p. concerns the measurability of the panel.","beforeAfter":"Before: a match of answers/numbers could get a wrong hypothesis status. After, according to the accounting, separate evaluators use the observations. There is no separate A/B of the repair.","regressions":"Neither a positive margin nor the kept 50% by themselves confirm the usefulness of the trained coefficient. A resource saving is not established.","admission":"REPAIR","reason":"A defect of classifying an experimental result is an independent diagnostics ground; this is not one more training gain.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3001/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3001/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4001/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4001/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md"]},
{"accountingId":"N55","id":"102-R8","kind":"repair of binding a correction to the original result","experiment":"P31: an outdated budget/counter against the actual ledger; an effective correction linked to the hash of the original file is required.","change":"Attach a correction only to an exactly matching source path/hash/field, keeping the original raw; do not trust a bare experiment name.","accuracy":"The repair does not change the answers and has no A/B of accuracy of its own. The original gain of P31 was on verbatim known rows, not on 3 new ones.","beforeAfter":"Actual accounting: 6 lessons, 21 queries within the budget + 4 additional = 25. The historical 27/budget=false is kept next to the explanation; it is not rewritten as if it had always been 25.","regressions":"Applying a foreign/outdated correction must be rejected. There was no saving 27→25 at all: the description of the work already performed is corrected.","admission":"REPAIR","reason":"A wrong count and an unbound correction are a direct ground of a diagnostics repair; the number of fixed fields is not a training improvement.","sources":["C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3101/results/attempt-0001/report.md","C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3101/results/attempt-0001/metrics.json","C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md"]}
]
```
