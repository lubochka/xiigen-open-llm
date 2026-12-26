# 41. The check of the executor after P107: data, state and a real refusal

<!-- POSTMERGE-CURRENT-2026-11-02:START -->
## The current reconciliation after the local merge: 2 November 2026

[126: verified transfers and defects of the acceptance](../fixes-based-on-experiments/codex-126-postmerge-transfer-and-experiment-audit-2026-11-02.md), [127: addressed repair](../fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md), [128: coverage of the cards](../fixes-based-on-experiments/codex-128-postmerge-card-coverage-2026-11-02.md). The original audit core3cd2f26c is reconciled with 735fa919 and 066725d8: someone else's repair of documents, the implemented part S01 and the new result P108 are kept; the limitations and the addressed remainder are open in 126/127. Saved results: 108 RESULT_RECORDED and 22 DESIGNED_NOT_RUN of 130 unique Q; the next scientific position is Q109. This is navigation for an assigned continuation, not a new run on the order of the audit.

Dated historical snapshots are kept below; their old NEXT/DONE/numbers do not override the current Q table and the limitations of 126. A substantive repair of the acceptance, a new product change and a fresh native PASS are distinguished. Both 120 are available; the volume read and the use of skills are recorded honestly. The historical 21/21 at P104 does not close the independent evaluator; a test of a third newly trained object does not close restore; a singleton byte filter does not define general Unicode.
<!-- POSTMERGE-CURRENT-2026-11-02:END -->

This document refines [context 40](40-effective-executor-context-2026-11-02.md), [contract 34](34-P-experiment-execution-contract.md) and [transfer contract 39](39-transfer-evidence-contract-2026-10-30.md). The basis is [audit 123](../fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md). Apply to future assigned work; do not relaunch completed experiments automatically. The current queue: 107 recorded results, 23 not yet executed, the next Q108. At a mismatch with a new remote snapshot first recompute its table.

## 1. Five questions before the execution

The executor must be able to explain its work in ordinary words. For example: «We check whether the right order of actions is kept after loading. First we read the answers of the trained memory, save it, create a new object and load the files. If an action in the saved steps is substituted, the check must notice this. There is no second training».

Then fill in the addressed part of the assignment:

| Question | Mandatory concrete evidence |
|---|---|
| What is trained and by whom is it read? | Topic, task/language/direction, recipient, mechanism, exact owner and ordinary consumer; these are different axes |
| What exactly differs? | One factor, common S0, identity lineage, frozen panels and the really reached branch |
| What will the checker notice? | The fields of the real result, a right example, a reachable corruption, a refusal with a concrete reason |
| What is paid for? | The common budget and nested axes; the cost of a failed attempt; branch-dependent calls as a formula/upper bound |
| What will happen after an error? | The stage and the saved state; up to which place repair/replay is permitted without a repeated update |

The architect traces the chain; the planner sets the dependencies; the plan checker tries to obtain a false PASS; the code checker compares the real path; the prompt author transfers the exact counterexample into the card; the human explanation keeps the meaning of the result. A single list of loaded skills is insufficient.

## 2. The evaluator must not know which error is expected from it

The constructor of the corruption changes the input, the result of the algorithm, the state or the serialized receipt. The evaluator receives these data and unchanged expectations. The name of the mutation, the expected PASS/FAIL and a ready bool are not passed to it. The honest and the corrupted inputs go through the same callable with the same options.

| Promised check | Insufficient | Real control |
|---|---|---|
| Retention of knowledge | Five rows, two steps in each | A replacement of two steps with wrong ones breaks the comparison of the full ordered payload of the former rows of the same state |
| Separate cost | Return false at the flag MergedCounts | Merge the counters in the receipt; the same evaluator notices the loss of the decomposition |
| Completeness of the candidate set | Return false at the flag DropSubset | Delete a fit subset from the input receipt and detect the absence |
| Success by answers | The all-abstain control assigns itself a failure | Feed a false accepted count with refusals only; compare with the answers and separate denominators |
| Type of source | Switch the local learned=false | Change the actual descriptor/provenance that the final consumer reads |

Keep the original and the corrupted artefacts, their digest, the unchanged evaluator, the changed verdict and the reason. An unexpected exception is not accepted as a desired refusal. A separate check of the source text can detect `return false` by the enum, but it does not replace a launch of the real evaluator.

**The control must reach the named boundary.** WRONG: change the ordered payload, leave the old transport checksum and call the early hash-reject a proof of semantic retention. CORRECT: an independent copy of the observation/receipt has an admissible form and a consistent transport digest of the changed bytes; the former independent gold and the expected content do not change. The reached stage of the comparison, the field of the divergence and the exact reason are kept. If the ordinary integrity check lawfully rejects the file earlier, this is a separate integrity control; the semantic sensitivity is checked on a permitted input of the content evaluator itself, without switching off the protection of the product. The name of the corruption and the expected verdict are hidden from the evaluator. The original artefact does not change: deep copy, different addresses of the results, readback of the original bytes and a repeated honest verdict on the saved data. No new model calls/Train for the sake of such a calibration.

## 3. Separate the five results

| Field | What it answers |
|---|---|
| process_status | Did the process finish; are exit/timeout and the final stage known? |
| measurement_status | Did the calibration and the negative controls really pass? |
| budget_status | Do the performed actions fit into the assignment, including off-panel and nested fits? |
| hypothesis_result | Is there an improvement, harm, a zero effect or indistinguishability? |
| transfer_status | Did the ordinary product consumer read the result on the checked version? |

A valid absence of improvement is a normal scientific result. A failure of the meter requires a technical refusal and keeping the partial result. Code 0 with a false `duplicateOk` is not an accepted execution. Recorded in the queue means the presence of an artefact; it does not raise any of the five fields to PASS.

### The mandatory checks really control the technical result

This is a contract of the future acceptance of a directly assigned experiment/transfer. Before the execution the card/owner section sets a non-empty `required_check_ids`, the checked fields, the admissible type of outcome and the reason of the expected refusal. In the record `raw_actual`, the independent `frozen_expected`, the stage/reason and the result of their comparison `check_passed` are separate. A right negative example can have `raw_actual=false` and `check_passed=true`; the finalizer requires a successful check of the contract, not true from each subject result. The obtained records do not create this list retroactively: otherwise a skipped check would disappear from the denominator. A missing list is `PREFLIGHT_GAP` before runtime. Do not include scientific quality indicators and the sign of A/B into the integrity controls under the guise of a mandatory improvement.

| Observation on the same finalizer | Technical decision |
|---|---|
| All assigned IDs are represented exactly once, checks are measured and accepted; the budget is kept; terminal exit 0 is known | measurement VALID; technical PASS. A lawful A=B gives hypothesis NO_OBSERVED_GAIN |
| A mandatory `check_passed=false` / `control_status=FAIL`, missing/duplicate/NOT_RUN/unknown control or an unexpected exception | measurement INVALID; technical failure with a non-zero exit, exact ID/stage/reason; partial is kept |
| All mandatory checks are accepted, but the actual expense exceeded the assignment | measurement VALID; budget FAIL; the technical acceptance is not passed. The scientific numbers are kept with a limitation |
| Process nonzero/timeout or the terminal is unknown, even with all already observed PASS | The process attempt is not accepted. Measurement reflects only the completeness and the validity of the saved observations; the actual exit/stage/reason and partial are kept. An unknown terminal is not considered a completion and does not permit a new Train |
| An expected refusal on a corrupted input | PASS of the control only with the stage/reason named in advance and a kept honest positive; any other exception is HARNESS_ERROR |
| NONE/N/A | Admissible only by a policy of the concrete field stated in advance with a reason; not a substitute for an unknown mandatory bool |

Check the equality of the expected and the actual set of IDs, uniqueness, the types of observations and of the computed results of the comparison; keep additional records separately; they do not compensate a missing required one. `null ?? true`, ignoring `check_passed=false` and choosing only successful rows are forbidden. The checker keeps actual/expected/stage/reason; the finalizer does not invent them and does not substitute a ready PASS for a missing comparison. The policy of process exit codes and its ordinary reader are fixed together. The separate fields of §3 are kept; a general PASS does not rewrite the scientific result.

**Addressed calibration of the finalizer:** on copies of the saved honest receipt, one at a time, replace the computed result of a mandatory control with `check_passed=false`, delete a record, duplicate an ID and pass `control_status=NOT_RUN/unknown`; do not substitute the expected result. The same entry/finalizer/options must reject each variant for its own reason. Then repeat the honest receipt without model calls. Separately, valid-no-gain keeps technical PASS, and measured-valid/budget-overrun gives budget FAIL. This replay does not assign new training, a new result of the hypothesis or a repeat of the old PRIMARY.

The meta-checks of the finalizer use a separate fixed set of honest/corrupted receipts with declared required IDs. They do not pass the name of the mutation inside the finalizer and do not include their own result into its input required set: a recursive self-PASS is inadmissible. The checker of the meta-checks separately compares the actual technical result with the expected stage/reason pinned in advance. A substitution of check_passed in such a receipt checks only the composition of the final status; it is not counted as a detection of an error of the original model output or as a replacement of the content calibration of §2.

## 4. The state has an identity and a path of restoration

Distinguish `SAME_LIVE_OBJECT_READ`, `NEW_OBJECT_LOADED`, `FRESH_PROCESS_LOADED` and `INDEPENDENT_TRAINING_OBJECT`. After Save the same live object does not become a fresh load. Two independent Train factories do not show the forgetting of one memory. Retention needs one lineage S0→intervention→S1, the former panel and the full content of the answers.

For restore prove Save→concrete bytes→new object→Load→ordinary consumer. A component BPE/index restore does not close a whole-unit restore if the other trained fields are not loaded. For an LFS pointer a reading of the backing weights must not be claimed. Fingerprints from JSON can be recomputed and called consistent, keeping this boundary.

A late failure after UPDATE_ISSUED does not permit a new Train. The continuation reads the saved state and restores the report. An unknown stage is not replaced by PRE_MODEL for the sake of a repeated launch. The actual timeout must end its child, not only print a number of seconds.

## 5. The candidate, its lawfulness and its content are different observations

Keep the raw candidates, logical lesson ID, admissibility with a reason, rank, dedup, cap/tier and payload source. Apply all admission conditions before the cut-off and the decision «a suitable tier is found». Do not consider the source floor checked if the caller applied it after the store had already thrown out a lawful sixth candidate.

For a transfer the chosen non-first lesson must give its content through the ordinary API. A restoration of the payload from the training corpus in the host is an experimental adapter with a separate boundary. The ordinary consumer executes the chosen ordered steps, and the control of a substitution of rank1 breaks the result.

For first-hit/majority show a distinguishing set in advance or honestly record `NO_DISAGREEMENT_WITNESS`. An equality A/B on all inputs proves neither an advantage nor the uselessness of majority in general. A synthetic dedup control checks the reader, not the quality of natural search. A permutation of those candidates that answer identically anyway has a narrow conclusion.

## 6. A number must be measured at each boundary

Check finiteness before the comparison, the maximum, margin, confidence and publication. Check also the imported/saved gate observations and the really used thresholds. A corrected producer does not guarantee the validity of a foreign snapshot. NaN, +Infinity and -Infinity are checked separately: different operators let different cases through.

Finiteness does not replace the range of the metric, the origin of the panel, the terminal checkpoint and the right threshold. For accuracy [0,1] applies; for an arbitrary learned score this is not a universal rule. Local and imported gates use one declared policy; an eval reference is not a measurement. Not a single «unmeasured» value turns into 0 for the sake of a convenient comparison.

## 7. Semantics does not receive authority from a training number

PairId is provenance; the semantic key is the meaning and the checked rule tags. Different PairId for one meaning must keep the same admission decision. All writers/readers/checkpoints are migrated by one consistent version; it is forbidden to cut off the tail at one reader or to lose RULE after PAIR. The old PAIR by itself does not keep the right of a source-floor bypass.

Pattern/signature, token POS/role/lemma, rule tags, translation and verifier are different levels of checking. A corrected header with «файл=VERB» (file=VERB) does not receive a general semantic PASS. A punctuation variant and a minimal pair by negation/order/action are checked by the real meaning; an unsupported case is explicitly unknown.

Accuracy, logP(gold), log-odds(gold/rejected), the change of weights and the data gradient are also not interchangeable. An improvement of the odds may be accompanied by a decrease of the absolute probability of gold. An update of the weights with AdamW does not by itself prove a non-zero data gradient.

## 8. A historical correction and a future launch

An erroneous claim in raw is kept as the original evidence. A separate correction receipt contains source SHA/hash/path, a JSON pointer or the exact place, the original claim, the new admissible interpretation and the reason. The index refers to the correction. An automatic reader is considered corrected only after a check that it really attached it to the original field.

Before a new execution the card receives a short effective contract that resolves the contradictions of the old additions. The new wording does not change the factor, TRAIN/EXAM or the dose silently. If additional calls are needed for a new hypothesis, this is a separate assignment; the saved results are corrected by the data without training. The mandatory links to 123/124/41 and the addressed WRONG/CORRECT must lead to existing files.

**The output of the executor:** an understandable behaviour before/after; the source and the actual consumer; the saved honest/corrupt observations; native/copy boundary; a scientific conclusion with the denominator; the state and the cost; the exact unclosed remainder. Neither the number of cards, nor the number of bools, nor the number of rows in the log replace this evidence.
