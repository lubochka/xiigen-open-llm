# FIX-N60 — N60-E1: do not teach the verifier to reject the right answer

<!-- TRANSFER-CONSUMER-CONTRACTS-20261117:START -->
## The concept branch is done; the repeat of the transfer is withdrawn · 17 November 2026

In [e5fa8ff](https://github.com/lubochka/llm_mvp_core/commit/e5fa8ff56d69599e283e3d71702d05b6effebaed) the named roles concept/context, the condition of the presence of src and ctx and the existing whole-word helper in the concept-reader are published. One real FAIL lesson and three readings of the same state check exactly the concept rule; the keys of the readings differ from the training signature. [The acceptance of the published source after the corrections of the review: 23/23](../../../../artifacts/fbe/FIX-N60-CONCEPT-RULE/attempt-0001/tests/q60-concept-rule-after-review-repair.trx). Do not assign the implementation and the acceptance of this remainder anew.

The checkpoint fixture is also corrected: a real FAIL lesson creates a non-empty rule, its named fields are checked after save/load. [The filter 2/2](../../../../artifacts/fbe/FIX-N60-ROUNDTRIP-LESSON/attempt-0001/tests/n60-roundtrip-lesson-final-green.trx) and [the class 102/102](../../../../artifacts/fbe/FIX-N60-ROUNDTRIP-LESSON/attempt-0001/tests/n60-roundtrip-lesson-final-green-class.trx) are saved. The ordinary adapter smoke reads another trained source; a concept-triggering rejection after load is not proven by it. The non-distinguishing assert is removed and explained in [the journal](../../../../artifacts/fbe/FIX-N60-ROUNDTRIP-LESSON/attempt-0001/tests/run-ledger.md). This is a limit of the evidence, not a found breakage and not a new assignment.

Below, the historical contract of the executed step is preserved. Guard and source-marker/Any remain accepted; the overall accuracy of N60 is not declared by this. [The next small remainder](01-registry.md#executor-next) · [The audit](https://github.com/lubochka/xiigen-planning/tree/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-audit-execution-boundaries/02-verified-transfers-and-execution-cost.ru.md).
<!-- TRANSFER-CONSUMER-CONTRACTS-20261117:END -->

<!-- AUDIT-XFER-17L-CONCEPT-MATERIAL:START -->
## Historical contract 17L · executed in e5fa8ff

For the already assigned concept branch keep the budget of **one real FAIL lesson and three readings**. In the same observations link the original text of the issue, the named `SourceConcept/ContextConcept` in the learned rule and the actually passed `sourceTokens/candidateText`; the enum order does not set the roles.

The two context readings and the substring-only case use one trained state. For each of them save the origin of the requirement that fired: the result of a signature/marker branch does not count as an execution of the concept rule. The canonical keys and the admissible alternatives remain as set by [the concept contract in force](#concept-rule-continuation).

Check the link with the ordinary consumer by the already existing adapter reading and its actual verifier/state; do not substitute a separately created rule for the lesson and do not repeat the three readings for the sake of a new table. **Additional Train=0**; do not reopen the accepted marker edit and its three pairs. This is a strengthening of the acceptance of a known remainder, not a claim about a new defect. [The analysis](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-audit-17l/02-verified-findings.ru.md).
<!-- AUDIT-XFER-17L-CONCEPT-MATERIAL:END -->

<a id="six-week-marker-scope"></a>
## The accepted guard, source-marker and concept branch

The guard of the builder is accepted in `39d79aa76a390b764b423721a294324e86f77a6a`: a marker-only rejected that coincides with the right answer does not create a negative verifier lesson. The source-marker reader was then corrected in `b2010765f28b2231253703259276e053558eac1f`: the existing `Any` asks the ready `ContainsRequiredTermAsWholeWords`. `calmly` / `serenely` remain alternatives.

[The saved final TRX, 3/3](../../../../artifacts/fbe/FIX-Q60-SOURCE-MARKER/attempt-0001/tests/q60-marker-final.trx) and [the red 2/3](../../../../artifacts/fbe/FIX-Q60-SOURCE-MARKER/attempt-0001/tests/q60-red-before-fix.trx) confirm the refusal for `She uncalmly closed the window.`, the former refusal at an omission and the admission of a learned alternative. The check teaches through builder/machine and reads the trained verifier; the whole HTTP/adapter path is not claimed by this. **It is not necessary to repeat the marker edit, the three pairs and its acceptance.** The historical general limit of N60 below is preserved. [The current audit](audits/2026-11-16/six-week-transfer-continuation/22-completed-transfers-and-next-consumers.md).

<a id="concept-rule-continuation"></a>
### The executed step: roles, context and the whole word of the concept rule

**The historical contract before e5fa8ff, kept for the regression; a repeat is not assigned.** This step refers to the supported structured concept lessons and the saved concept rules. The present default builder creates marker lessons, therefore its minimal acceptance above is not extended by these cases.

In `QualityVerifierUnit` complete one composite contract: `TryParseIssue` reads the roles after `for concept` and `in context` separately; `Verify` applies the saved `(src, ctx)` only when both concepts are present and asks the ready `ContainsRequiredTermAsWholeWords`. Now the parser assigns the roles by the enum order, the reader does not check `ctx` and uses a substring. The last remainder is already named in the comment of the helper and is now included in the concrete assignment. Keep the format/fallback; do not rearrange the old pairs in bulk without the original lessons. [The analysis and the sources](audits/2026-11-16/six-week-transfer-continuation/08-state-and-context-transfer-findings.md#concept-context).

To check only the reader, a ready rule may be used. For the joint acceptance of the parser and the reader one real FAIL lesson passes through the existing `TrainOnExample`: importing a ready pair does not check the parser. Take an order of the concepts that is the reverse of the enum, reconcile the named SourceConcept/ContextConcept in the state obtained; then two readings, src without ctx and src together with ctx, in both without the required word. Only the second one activates this rule. The canonical keys of both readings differ from the key of the lesson and do not fall under another marker requirement: the trainer also writes a signature requirement, which otherwise hides the boundary under check. Another PairId alone is not enough. The check of the pair is needed separately: `src AND ctx` is symmetric in the reading and does not notice a permutation of the roles. After these two readings perform one substring-only case with both concepts: the required letters exist only inside a larger word, a refusal by the concept rule is expected. The state is the same; a new fit is not needed. **The budget: one lesson and three readings.** The third reading reveals a matcher that was not transferred; do not replace the context cases with it, so that one defect does not mask another.

The existing `TranslationMachine_CheckpointRoundTrip_QualityVerifierConceptRule` uses a helper with `chosen.Pass=true` and empty issues, therefore a concept rule is not taught by it. Clarify one existing fixture, do not create a new roundtrip suite. One existing ordinary reading of the adapter keeps the check of the consumer; there is no new quality research and no additional fit for each reading. The known signature/marker results, the admission of the right lesson and the `Any` alternatives remain accepted within their limits.

### Historical N60: how to see the error in the lesson V1 itself

For the pair `V1` the right `He calmly opened the door.` is set; in the field rejected only the marker `[WRONG:tense]` is written. For such an input `BuildRejectedCandidate` returns chosen. The builder sends the same text to the verifier with the preferred `Pass=false`. In A the text of the proposed correction literally coincided with the text being rejected. In B exactly the lesson V1 is skipped for the verifier. For a future edit of the builder it is enough to reconcile the candidate and the sign of the created lesson, preserving the real negative example with an omission of a word. In both arms there were 3 right answers of 4 after the training. One false refusal in A was replaced by one false admission in B. These numbers describe four observations. The cause of the answers of another phrase memory, P131, cannot be established by them. [The builder of the lessons](../../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs) · [The records of A](../../../../experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/A/arm-result.json) · [The records of B](../../../../experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/B/arm-result.json).


**The historical limit of Q60.** The exchange of a false refusal for a false admission in the original N60 does not by itself prove an overall improvement. This limitation is preserved; the narrow correction and its current remainder are named above.

The historical plan below proposed `TranslationVerifierAdmissionLearningTests.cs`, which was absent on the slice `269916f26d1`. Its repeated creation is not assigned: the minimal check in force is [Q60TranslationVerifierAdmissionTests.cs](../../../../Tests/ExperimentFixes/Q60TranslationVerifierAdmissionTests.cs), the neighbouring checks are [TranslationDomainTests.cs](../../../../Tests/TranslationDomainTests.cs).

**Good example for the acceptance.** Show the text of the really formed candidate and both changes as counts. If the task is about the admission of a lesson, check exactly the admission. **Bad example.** Derive the quality of the recognition of errors from one paraphrase or claim an improvement by one false refusal that disappeared. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q60>).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q60](01-registry.md#work-fix-n60). Keep the accepted guard, marker whole-word/Any, concept writer/reader and checkpoint fields; the concept transfer was done in e5fa8ff, its historical contract is [below](#concept-rule-continuation). This entry does not assign a repeat of the implementation or of the training; take the next work only from the current executor-next. The historical assignments below do not require the accepted part to be repeated. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- ADDRESSED-TRANSFER-QA-20261112 -->
**12 November: a similar risk of an early success.** For the already assigned acceptance the lawful positive full answer and the distinguishing refusal must pass through one and the same ordinary adapter up to the literal answer, and then through the external outcome of the process. A success of the verifier before a late assertion is not a success of the process. Match the mandatory cases, the actual adapter and the answer with the same build; the absence of a TRX remains an incompleteness. At an error of the preparation correct it by the contract, do not turn a lawful answer into a negative gold. Builds and tests are allowed to the assigned executor; occupied outputs mean [waiting for the owner](audits/2026-11-12/executor-context-and-index-repair.md#resource-wait-20261112). The general suspension of FIX-N60 and its earlier measured regressions are not withdrawn by this technical instruction.

<!-- EXECUTOR-CONTEXT-20261112-BB1 -->
**For the executor, 12 November — [CTX12-METRIC/ADMISSION](audits/2026-11-12/executor-context-and-index-repair.md).** A positive admissible full answer and a negative counterexample must reach the final ordinary adapter, and not stop at the verifier verdict. The saved acceptance of FIX-P56 confirms its own signature/whole-word area and does not close N60, the phrase-map or a separate process. In the report link RowId/input/state, the verdict, the actual adapter and the literal output; separate the acquisition of the corrected e1 from the other rows. A zero negative control does not replace the training evidence 0→0.

<!-- CODEX-POST128-NAV:START -->
## A clarification after P128: the admission must read the property under check

See [145](codex-145-post128-transfer-and-experiment-audit-2026-11-03.md) and [146](codex-146-post128-addressed-repair-plan-2026-11-03.md). The restored ordinary behaviour is checked by the full set of row IDs/answers and affects the mandatory verdict; the presence of ExactCorrect in the JSON does not do this by itself. The saved Q12519/24 and P12829/29+2/2 do not turn into an acceptance of the new HEAD.

For the origin of the material keep the trusted SourceRowId when the content of one family is the same; the role is taken from the verified row, not from the first row of the hash bucket. The prohibitions Train/Dev and Train/Test are applied separately, including the normalized content; the strict guarantee that there is no held-out in the really consumed material has its own contract and is not weakened automatically. Check the allowed positive case before the negative one. Confidence 0.99 does not replace the semantic admission; the absence of training on negation limits the conclusion about the ability, but does not erase the observed wrong answer.

Delta b4: the confirmation of the candidate bytes without a BOM is already corrected; 36/36 targeted Release are published. What remains: CASwinner, lateEvaluate, ordinary-storecomposition and the planned childrestore. The number 36 by itself does not confirm these other boundaries; the original slice f878 and the new delta are separated.
<!-- CODEX-POST128-NAV:END -->

## An addressed clarification of Translation after P125

This is a clarification of N01/N02, of the saving and of the check of the evaluation; it **does not withdraw** the limitation of FIX-N60 described below. On `9d4d79d27f18` the structured training has staging/CAS and a late cancellation; the candidate artifact/store is written. The remainders of [F125-01/03](codex-142-post125-transfer-and-experiment-audit-2026-11-03.md): a UTF-8 hash without a BOM against a write with a BOM; the default machine/Tatoeba path do not assign the store; the version of the winner is read later than the CAS; `EvaluateAtVersionAsync` does not check the cancellation after the publish barrier. In [Q01/plan 143](codex-143-post125-addressed-repair-plan-2026-11-03.md#r125-01) accept a real conflict with locator/hash/restore, the actual observed CAS version and a cancelled evaluation with unchanged state/version/accuracy/history. Reuse the existing candidate tests; a new training is not required for the evaluation and the reading of the checkpoint. For the memory by Q125 use the full independent comparer exact/phrase/KNN and the multiplicity; the real 19/24→19/24 is preserved, the acceptance of the current build remains UNRUN. The lower historical remainders do not assign a repeat of the already written store.

## Clarification of the admission by the indicators — 3 November 2026

**FIX-N60: Do not admit a general transfer of this setup.** It entered because of one useful indicator; this was a candidate, and not a permission. A separate repair/limitation keeping the negative control is needed.

- Accuracy: Overall accuracy 3/4 → 3/4 (75% without a change).
- Useful result: False refusals 1 → 0; training rows 6 → 5.
- Price and limitations: False acceptances 0 → 1. The relative percentage from zero is not defined; this is a new error, it must not be recorded as 0% of deterioration.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-n60).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- POSTMERGE-HARDENING-2026-11-02:START -->
## After the merge: the migration of the key does not lose mandatory words

PAIR is removed only in a coordinated way at the writers/readers/verifier/checkpoint according to S04. The control removes a required term after the migration and a fresh import: the ordinary verifier must refuse. Positive genuine known semantics keeps the allowed floor0; ordinary EN_RU without it does not get a bypass of 0.60 from the PairId. Check the real KNN/verification branches, excluding an early phrase/exact replacement.

Basis and the chosen repair: [127](codex-127-postmerge-addressed-repair-plan-2026-11-02.md). The original results and the learning doses are kept. The controls of the implementation do not add hidden Train/Read to the scientific passport; their cost and scope are given separately.
<!-- POSTMERGE-HARDENING-2026-11-02:END -->

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


**Addressed strengthening of 30.10 by P42/P52:** the acceptance of the admission of the verifier does not close the origin of the right tense tags. [105/FIX-P52-TAGS](105-late-learning-transfer-plan-2026-10-30.md) separates the checked right mark from the reason of the refusal of rejected; a base signature and an added signature that contradict each other are not accepted as a correction. Check both training pairs through real unit lessons and an ordinary answer, preserving 4/4 of the text retention; record an improvement of the diagnostic marks separately. [106/R34-FB](106-feedback-and-transition-memory-plan-2026-10-30.md) requires the actual answer to be given to the verifier and a confirmed correction before Train. This FIX does not become the owner of a new automatic teacher. The old N60 result is preserved, the new checks are a separate acceptance of the transfer.

<!-- POST107-ROOT-AUDIT-2026-11-02:START -->
## Refinement after P107: 2 November 2026

**The working verifier must read the same semantic key that the training wrote.** In `VerifierUnit` the table of the required terms is written by the lesson signature, but is read by the runtime signature. A one-sided removal of PAIR at the tokenizer can bring the requirements of the verifier to zero, although the corrected pattern looks right. First trace writer→checkpoint→runtime reader together with S04; move the PairId into provenance, keep the RULE after it.

**Refutation:** on one saved pair replace only the PairId; the mandatory term and the verdict must be preserved. Then really delete the term from the candidate translation: the same ordinary verifier rejects the answer. The verifier does not get a flag "corruption of the term" and does not return false by its name. Check separately the raw-source/token roles: the presence of ACTION/OBJECT in the string does not confirm the right assignment of the words.

**Acceptance:** the full expected/observed terms, the semantic key version and the verdict before/after the fresh import, with the ordinary TranslationMachine/verifier reached. The existing exact positives and the lawful refusals are retained. A rewritten host scorer or one bool of the calibration does not count as an execution of the product; an unknown format of the key does not become an empty list of requirements.

Ground: [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md), [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md), [context 41](../experimets/codex-41-post107-executor-checks-2026-11-02.md). This is a refinement of the acceptance of a future transfer; the former results and the assigned dose are kept.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — The working checker and not a calibration of its replacement

**Check `POST102-FIX-N60`. WRONG.** A right gold prefix or a success cached bool means that the full translation is lawful.

**CORRECT.** The calibration and the ordinary verifier call one callable on the full actual answer; the meaning, the direction, the completeness and the contradiction are saved separately. The reliability of the training of the verifier and the correctness of its rubric are not interchangeable.

**Addressed acceptance.** Positive translations/paraphrases and negative ones with an opposite tail/an omitted meaning/a wrong direction pass through the real admission before the training. A mutation of a damaged output must change the verdict. The legacy raw and the doses are preserved; R01/R07 describe neighbouring boundaries.

Apply [the single context 40](../experimets/40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For FIX-N60 the source data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new launch. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: FIX-N60. The ground and the addressed checks are [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the general contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a claim that a defect exists in every given source and not a new launch. The original experiment/budget/status of the admission are preserved; the continuation of a skipped stage uses the same trained state, a new independent programme must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: FIX-N60. The control of the report: the exact panel, the real training stage, the terminal completion and the performed mandatory checks are separate fields; a success of one axis is not equal to a general admission. The requirements by [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repeat of the training. The checks of the saved receipt use the raw of the already performed training; a new independent programme must contain an assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**A clarification of the admission and of the restore oracle, 27 October 2026.** False-reject1→0 must not be accepted separately from false-accept0→1 and the former total3/4. At a zero original error the percentage of the deterioration is not computed; the absolute new false accept is mandatorily kept. The filtering of a false negative training example is a change of the supervision, not an automatic P1-L exception. Without a removal/limitation of this regression the general verifier remains conditional.

The assigned fresh restore reads the real admitted lessons and required terms, and does not restore them by the TRAIN ID. In the existing scorer check the negative copies of the verdict: a right label at a wrong accepted text and the former 3/4 with a different answer being the wrong one do not give parity. The literal expected is chosen independently of the builder; the test of a real differing negative example `fearless_quality_missed` with the removal of `intrepidly` is kept. Additional Train for restore/assertions are not assigned; optimizer/RNG are not applicable for this memory.

21 October 2026. **The plan of a candidate with a measured gain and a regression; the implementation and new launches are not performed by this document.** The ground is N60-E1-VERIFIER-ADMISSION. The candidate already exists in [required-changes](../required-changes.md#n60-e1-verifier-admission); here the path of the transfer, the concrete tests and the condition of the check before the propagation are added. The priority is [the registry](01-registry.md).

## The problem and the measured result

From one pair of the translation training the builder makes lessons for the tokenizer, the executor and the verifier. If the negative side contains only `[WRONG:tense]`, the current builder substitutes the right answer itself for the absent wrong text. The next step marks it as wrong all the same. The verifier learns to demand the literal `calmly` and rejects the admissible `in a composed manner`.

In the experiment only this false lesson of the verifier was skipped. **False refusals went 1→0.** At the same time **false acceptances went 0→1**, the final accuracy stayed 3/4, the Unit lessons went 6→5. This is a success on false refusals in the direction RU→EN with an openly shown price; a universal improvement of the verifier is not proven. The state was really trained: before both arms it was 1 751 bytes, after A 6 695, after B 6 544; the state was not changed by reading.

Primary sources: [A/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/A/arm-result.json), [B/arm-result.json](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/B/arm-result.json), [report](../../../../experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results/report.md). The late failure of building the summary does not cancel the completed training of both arms; no new launches are required for the reporting. `heldOut=false` in raw refers to the training rows; the four separate inputs to the verifier were not an independent external evaluation of the translation quality.

## What exactly to transfer

The slice of the sources `4f35cb71b3db482bfe7ebe611c652c78d89d5db1`. The only product edit is [TranslationStructuredBatchBuilder.BuildGeneralBatch](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/27.TranslationDomain/TranslationStructuredBatchBuilder.cs#L128-L141), Git blob `7ceed82476edae9173acc44e2298885c561ca4d5`.

Wrap the existing `examples.Add(BuildExample(...:verifier...))` in the condition:

```csharp
!string.Equals(rejectedCandidate, pair.Chosen, StringComparison.Ordinal)
```

The call `BuildExample` itself, the two preceding rows of the pair, the normalization, `BuildRejectedCandidate`, the signature rules and `DecideOrDefer` stay as before. It is forbidden to compare without regard to case or to bring the strings to a common form: the experiment checked an exact match and not a semantic similarity. Skipping the verifier does not mean rejecting the two other lessons or deleting the original DPO.

The source of the false match is visible in [BuildRejectedCandidate](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/27.TranslationDomain/TranslationStructuredBatchBuilder.cs#L269-L288): for a non-omission type and an absent explicit text, chosen is returned. The training consumer is [TranslationMachine.TrainStructuredBatchAsync](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/27.TranslationDomain/TranslationMachine.cs#L89-L142), which calls the real `TrainOnExample`. [QualityVerifierUnit.TrainOnExample](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/27.TranslationDomain/TranslationTrainedUnits.cs#L1094-L1145) writes the required words into `_requiredTermsBySourceMarker`; [Verify](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/27.TranslationDomain/TranslationTrainedUnits.cs#L1051-L1091) uses this trained memory.

```mermaid
classDiagram
  class TranslationStructuredBatchBuilder
  class TranslationMachine
  class QualityVerifierUnit
  class MarkerMemory
  TranslationStructuredBatchBuilder --> TranslationMachine : Unit lessons
  TranslationMachine --> QualityVerifierUnit : training
  QualityVerifierUnit --> MarkerMemory : write a rule
  MarkerMemory --> QualityVerifierUnit : check a new candidate
```

What is trained here is the discrete memory of the verifier. The metadata parser and the check of the presence of words are deterministic. LoRA, the neural weights and the global router are not changed. A full translation was not performed in the historical experiment; it must not be declared verified by these four verdicts.

## The fixed set and the future tests

The originals lie in `35.ExperimentsV2/Experiments/Rp01Micro/N60E1VerifierAdmission/fixtures/`: [N60-E1-TRAIN.jsonl](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/35.ExperimentsV2/Experiments/Rp01Micro/N60E1VerifierAdmission/fixtures/N60-E1-TRAIN.jsonl), [N60-E1-EXAM.json](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/35.ExperimentsV2/Experiments/Rp01Micro/N60E1VerifierAdmission/fixtures/N60-E1-EXAM.json). In the future copy them into `Tests/Fixtures/ExperimentFixes/v1/N60E1/` without a change of the data, the IDs and the gold. Git blobs: TRAIN `85575be48b93b36e2b5e4f836e006c94260a7296`, EXAM `1131bbb892c1491c78f228a34051104895ea898d`.

TRAIN contains exactly two pairs of one topic, the translation of the manner of an action: V1 «спокойно/calmly» with a marker-only rejected; V2 «громко/loudly» with an explicit `She closed the window.`. The order is V1→V2; `signatureMode=Structural`, `heldOut=false` are set explicitly. EXAM: Q1 an admissible paraphrase of calmness, Q2 an omission of calmness, Q3 the preserved loudness, Q4 its omission. Gold: Pass, Fail, Pass, Fail; only the evaluation code reads the gold.

| State | Q1 | Q2 | Q3 | Q4 | Right |
|---|---|---|---|---|---|
| Empty memory A0/B0 | Pass | Pass, an error | Pass | Pass, an error | 2/4 |
| A after two pairs | Fail, an error | Fail | Pass | Fail | 3/4 |
| B after two pairs | Pass | Pass, an error | Pass | Fail | 3/4 |

For this check the cold start is a part of the causal design: the training really changes Q4 Pass→Fail. Do not apply an almost trained checkpoint from another domain. The historical experiment did not check save/load. The future test of saving uses the existing `TranslationMachine.ExportCheckpoint/ImportCheckpoint` and a separate instance without repeated training, as described in [02](02-learning-state-and-fixtures.md).

### Which current tests to keep

`Tests/TranslationDomainTests.cs:342` — `TranslationStructuredBatchBuilder_BuildsThreeUnitExamplesPerTrainReadyPair` — must not be changed automatically from 3 to 2. Its fixture contains `fearless_quality_missed`, for which the builder gets a differing negative text by removing `intrepidly`; this branch must still give three lessons. If necessary, rename it to `BuildsThreeUnitExamplesWhenDistinctNegativeExists`, keeping the input and the expectation. [Test](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/Tests/TranslationDomainTests.cs#L342-L365), [fixture](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/Tests/TranslationDomainTests.cs#L2771-L2786).

`FrequencyQuoteMapBatchBuilder_BuildsThreeUnitExamplesPerEntry` belongs to another builder and is not changed. `QualityVerifier_DoesNotBindQualityMarkerToBroadRuleSignature` and `TranslationMachine_CheckpointRoundTrip_QualityVerifierConceptRule` keep the existing contracts. If other tests fail, first find out whether they contained a marker-only pair and the false fixed multiplicity `3×pairs`; correct only this premise and not the quality thresholds or the negative references. No actual failures were measured in this documentary work.

### New coverage

The assigned file `Tests/TranslationVerifierAdmissionLearningTests.cs`:

1. `MarkerOnlyPair_ProducesTwoLessonsWithoutContradictoryVerifier`: V1 gives only semantic/executor; their JSON, signature and SourceId match the old variant. Not a single false-verifier lesson appears.
2. `ExplicitNegative_StillProducesThreeLessons`: V2 keeps the verifier and the right link of SourceId. The two original pairs give 5 rows and not 6. This is a test of the boundary DPO→Unit, which is connected with the training.
3. `NativeTraining_ChangesVerifierState_AndReportsBothErrorTypes`: a real `TranslationMachine`, one batch of two pairs, Q1–Q4 before/after, five internal lessons. To read exactly the trained object, use only a test-side accessor to the private `_runtime` and its `Verifier` (a reflection helper in this test file), without substituting answers and without a new public API of the product. `Verify` is called on the real object; `ExportCheckpoint` before/after proves the absence of a mutation by reading. Show the success on false reject next to the remaining false accept; do not change the Q2 gold and do not count it as right.
4. `CheckpointRoundTrip_PreservesAdmittedLessonsAndVerifierDecisions`: restore one and the same trained checkpoint into a fresh `TranslationMachine` and read the four verdicts with the same accessor. Not a single new `Train` on the restored arm. This is an additional integration check, which did not exist in the history.

The lower tests1/2 check the cause, test3 the real training through the product writer and reader, test4 the use of the result after the restoration. Do not consider the equality `LearningBatchResult.AccuracyAfter=1` as quality: without held-out this metric means the coverage of the Unit.

## A separate check of the negative training before a rollout

The measured benefit is not cancelled, but a blanket rollout must not be proposed without a negative control. The future explicitly assigned test `ExplicitNegativeSameMarker_DoesNotHideParaphraseRegression` gets a separate fixture `Tests/Fixtures/ExperimentFixes/v1/N60E1/negative-control-train.jsonl`: to V1/V2 add V3 with the same SourceText V1 and chosen `He calmly opened the door.`, but with an explicit rejected `He opened the door.`; the new ID `V3`, source `simulation:n60-e1:negative-control:V3`. Exactly 3 pairs, in the corrected builder 8 Unit lessons, including two verifier ones; the same EXAM of 4 rows. This is a new control, not a replacement of the historical TRAIN and not an already obtained result.

The gold stays Pass/Fail/Pass/Fail. It must reveal whether the false binding to one word has returned together with the useful negative lesson. By the current code such a return is possible: `Verify` requires the presence of one of the learned terms. **It is forbidden to promise 4/4 from the admission edit alone.** If Q1 is rejected again or Q2 is still accepted, keep all the axes and stop the expansion of the candidate; do not change the verifier/threshold/synonyms without a separate measured ground. The successful result of N60-E1 is kept as a candidate, the negative control clarifies the boundary of the transfer.

The full path prompt→the chosen translation domain→translation→verifier is checked by the common e2e plan of the package. A wrong route is evaluated separately from the decision of the verifier, so that a good internal verdict does not hide that the request was sent to a foreign domain. The four historical CandidateText must not be passed off as generated translations.

## The order and the execution after a separate order

First add the fixtures and the lower tests1/2; on the old code V1 must show the error of multiplicity/the contradictory lesson. Then transfer the single ordinal guard and check test3. After that test4 and the existing addressed tests. The separate negative-control test remains a condition for the decision on a rollout; its data must not be mixed into the historical A/B. The assigned command from the root `C:/Projects/llm_mvp_core`:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~TranslationVerifierAdmissionLearningTests|FullyQualifiedName~TranslationStructuredBatchBuilder_BuildsThreeUnitExamples|FullyQualifiedName~QualityVerifier_DoesNotBindQualityMarkerToBroadRuleSignature|FullyQualifiedName~TranslationMachine_CheckpointRoundTrip_QualityVerifierConceptRule" --logger "trx;LogFileName=FIX-N60.trx" --results-directory artifacts/fbe/FIX-N60/attempt-0001/tests
```

The command is a future one, it was not launched here. The common [contract of the check](03-test-and-execution-contract.md) forbids declaring a timing observation an acceleration, expanding the budget up to the desired PASS, changing the gold by the prediction and correcting unrelated tests. A training gain is considered a success of its axis under any change of accuracy; the regressions must stay next to it.

The executor is the current default model without an override, the actual name is in the report. Before a new task, read again in full local/canonical AGENTS, CLAUDE and the complete main stack [120§1](120-executor-context-and-test-repair-contract-2026-11-02.md#1-a-fresh-full-reading-before-a-new-audit-or-task), additionally `phase-planning-SKILL.md`, `experiment-design-SKILL.md` and `test-integrity-SKILL.md`; restore what was truncated. On a failure keep input/expected/actual/stack+SHA and apply 120§6: marker-only2 and the real negative3 are different expectations, Q1–Q4/gold/negative-control must not be weakened. Do not rename the original V1/V2 simulation into DPO created by a Chinese model. For future new DPO an external open Chinese model generates the material, CODEX with `astra 6 ultracode` selects and evaluates the quality; a historical independent evaluation is absent.

The report in Russian: the input pairs and the actual Unit calls; Q1–Q4 before/after; falseReject and falseAccept separately; native coverage separately from quality; the checkpoint/full translation only if they were really checked; the result of the negative control as a new result. Keep the old raw, the late error of the summary and the origin of its corrected report.

**STOP/NEXT:** a direct "stop" means an immediate end of the actions; NEXT forbids continuing the former experiment or finishing its files instead of moving on. The next ID comes only from the [registry](01-registry.md), a single order is END. Do not delete old experiments, do not repeat a consumed entry and do not choose results-NN after an error. Wait for a live process with the regular bounded wait/resume of the same handle; do not end the turn instead of waiting, do not replace it with fast polling and do not invent a repeated launch. These duties are part of every executor launch of this plan.


## The boundary of the ordinary admission and of the negative control — 12 November 2026

[The check of the late FIX-P56](audits/2026-11-12/codex-product-review.md) confirms the consistency of the saved acceptance of a whole word through the ordinary orchestrator: signature requirements, exact-source candidate, two positive and two negative rows, the same output after loading a fresh object from the disk. This is **another narrow transfer**; it does not lift the N60 regression "false accept 0→1" and does not make a general rollout of N60 admissible.

Before the acceptance of the next verifier edit, record for every row: source language/topic, native signature, the origin of the requirement, candidate adapter ID, verification result and final adapter/output. Separate routes are the signature requirement, the source-marker requirement, the KNN candidate and the phrase-map exception. If a fixture passes only one of them, only this route is closed. In the current TrainedTranslationAdapter the phrase-map at confidence ≥0.85 has a separate bypass of verification.Pass; its exclusion from the FIX-P56 panel directly limits the conclusion.

For N60 the literal Q1–Q4 and the confusion matrix are kept: valid accepted/rejected, invalid accepted/rejected. The right refusal of S2 of a foreign test does not compensate for the wrong acceptance of Q2. The average accuracy 3/4 does not permit swapping the erroneous row without a report. A panel of rejected only does not confirm the acceptance of right translations.

A mutation must correspond exactly to the claim: removing the whole loop of the word comparison proves the dependence on the loop, but not the equality to the old Contains. In FIX-P56, S2 distinguishes the old defect, S4 does not; this is an already corrected limitation of the saved evidence. For a new N60 repair choose its own mutant of the admission condition and name in advance the concrete positive/negative that must change. It is forbidden to replace it with the crude "accept everything" and to declare the whole mechanism verified.

When saving and loading, distinguish a same-process fresh object from a real new process. If only the first is assigned, write exactly that. The receipt of every new invocation gets a separate owner before Train; timestamp+PID and a static Lazy do not give exclusive ownership. This is a requirement of the common harness F03/B05 and not a reason to repeat the old N60 experiment or to edit the frozen raw.


