# 32. Separate the keys of unigram and bigram in the trainable Wiki router

<a id="implemented-20261209"></a>
## 9 December 2026: marked as implemented at the owner's instruction

Note of 09.12.2026 (the executor at the owner's instruction). Separate encoding of keys with namespaces is already in effect, and a new model takes it by default: a single word and a word pair get different keys. Published by the commit `2b9f34b0c3d`. The kept boundary: snapshots saved earlier are read with the former merged encoding for compatibility. Why the architect did not take this card into work in the session of 9 December 2026 and went to look for another one: the mechanism already stands in the live code, therefore there is nothing to transfer: a new slice on this row would have given zero executable product lines, and the owner directly forbade passing off such a slice as a transfer. The former sections of the card are kept without edits and remain the history of their slices.

## The check of the keys does not pin the error of the student · reconciliation of 15 November

The common transfer of Q59 remains held because of the resource. Below, the draft of the future check is preserved; there is no file Tests/ExperimentFixes/WikiFeatureKeyLearningTests.cs in the current tree. This is a correction of the setup, not a found failure of an existing xUnit. The commits dcb931773147 and 8cf486602d6 clarified the admission and the ordinary path, but left in §5 the obligatory 3correct/1wrong/2deferred after the training. This condition is replaced by an observation of the actual answers.

In the original WK01, K-Q4 asks to answer from Wiki and has the reference WikiQuestionAnswer → project-local-wiki-orchestrator; both arms chose CodeTraceTraining → code-trace-builder-unit. This historical error must not be required from a new student. The separation of the keys save_order and save order is checked deterministically; the delivery of a small training update is checked by reading and saving the state. Do not derive a semantic accuracy from four lessons.

**A good example.** Check the different names of the coordinates of an identifier and of a word pair, the correspondence of the codec at the restoration and the absence of a repeated training at loading. For the already assigned small training step record the actual result; a right answer to K-Q4 is permissible. **A bad example.** Make the test red if the student stopped making the mistake on K-Q4, or require the former learned confidence/weights with the tolerance 1e-12 after a new training. The comparison of a concrete saved state before/after the serialization remains a separate lawful contract; it does not impose the result of a new training.

[The condition for reading the historical layers](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-RAG-DELTAS.md:16>) · [The primary B](../../../../experiments-v2/RP01-MICRO/WK01/results/attempt-001/B/report.json) · [The current Featurize](../../../../42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs:579).


<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q59](01-registry.md#work-fix-wk). For the common switch-on the measured limitation of this row is in force. The return to the work goes by the recorded condition for its domain. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-WIKI32:START -->
## The keys, the quality and the resource admission: a clarification of 11 November 2026

This is a preventive applicability of F02/F11 to FIX-WK, and not a newly found regression. **The ban on the common transfer from the clarification of 3 November is preserved.** FIX-WC (extracting the features once) and FIX-WK (separating unigram/bigram) are different interventions; the acceptance of one does not permit the other.

In this card's own A/B keep the source rows, the order/multiplicity, the start state, the dose and the ordinary consumer. Measure separately the collision/key isolation, the TRAIN acquisition, the held-out answers, the public gate, allocations/time/heap and the checkpoint size. A growth of confidence without a right route is not a growth of accuracy.

Count updates and active epochs separately by the per-epoch ledger. On the separate WC01 panel there are 7 updates, 4 active and 14 empty epochs; this does not assign four or seven epochs to FIX-WK. With an early-stop the first full epoch without changes is also part of the expense. [The checkable replay](audits/2026-11-11/followup/product-recomputation.json) is not a native measurement of the speed.

The resource threshold corresponds to the contract of this card. A median, a wider catastrophic guard or the window of another transfer do not replace its 5% limit. Keep each paired A/B row and the scenario, the signed delta and the spread; a rare deterioration is not hidden by the median. The mutation that cancels the optimization must be distinguished by the resource control while the semantics is preserved; a green semantic-equivalence test does not by itself guard the saving.

A new training and a switch of the product default are not assigned by this clarification.
<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-WIKI32:END -->


## Clarification of the admission by the indicators — 3 November 2026

**FIX-WK: Do not admit the common transfer.** It entered the list because of time and a change of the score. This is not an accuracy improvement; a memory growth >5% violates the rule.

- Accuracy: In A and B 0/6 → 3/6; after the training 3/6 → 3/6 between the variants (0 p.p.).
- Useful result: Time 6.0871 → 4.0095 ms (−34.13%); for one held-out query the confidence 0.271 → 0.462, but the right route is not chosen.
- Price and limitations: Allocations 227 648 → 325 280 B (+42.89%); snapshot 9 737 → 10 135 B (+4.09%); the heap after +6.73%.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-wk).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks ROUTE/FEATURE:** On the named router/catalogue check writer→trained memory→ordinary route/payload and the card's own positive/negative rows; a label without the chosen payload does not close the route. Exact recall, a simple baseline and the subject topic separately. An additional dynamic same-functions factor is admissible only if assigned by the passport and if it checks the speed of the native Train. Check the named transformation of the input features up to the real learner/consumer; the distinguishing positive feature and the negative control that loses it are taken from the card's own corpus. Format/energy/encoding by themselves do not give a new skill; feature equality does not replace an independent gold.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check one path that is actually executed: prompt → trained choice → the selected model/profile → the actual result of the recipient → the address of the record of the new lesson → the reading after restore. A substitution of saved logits/of a saved answer for the result of the selected model does not prove this path: exactly in this way the new P08 product test is limited. The historical oracle is read only for comparison, and is not fed as an answer to the next link.

For FIX-WK the source data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Prove the call of the real recipient after the choice, and not the presence of a created constructor/bridge. The counterexample P08: the A/B TextGenerator is created, but the sampled answers are obtained outside it. For this card record the selected model/profile, the consumer method that was really called, the data of the answer and the recipient of the new lesson; an alternative route and restore are checked separately. A substitution of the nearest row/a gold table for the answer does not pass E2E even with a correct choice of the domain.

Applicability: FIX-WK. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Check the actual configuration of the model after the routing: domain, checkpoint, tokenizer, the KNN functions, the trainable recipient and the parameters of training. The counterexample P12: the direct Trainer Warmup4 refuses, but the factory IncrementalTrainingSession already sets Warmup0; a defect of one call does not prove a failure of the whole route. After a lesson check the preservation of the selected model and the immutability of foreign models; a hash without a full snapshot is not a restore.

Applicability: FIX-WK. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification by the new audit of 27 October: FIX-WK

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** ROUTE/FEATURE by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**K — ownership of the admitted state and restoration.** Show which object stores the admitted parameters, examples, configuration or cache key; the interface IReadOnlyList by itself does not prove immutability. The control after the creation/admission: a change of the original caller-owned array or of an external representation does not change the captured record unnoticed. A lawful update/change of the model identity causes the provided update or invalidation of the cache, and not a prohibition of training. If the reader is saved/restored, compare the behaviour of the ordinary consumer by the saved data and settings: a reconstruction with the default is not an equivalent restore of the opt-in mode. The error from KDP: the catalogue was checked and then changed through the returned array; the schema did not contain the catalogue. For this card check its own carrier, do not add a foreign KNN mechanism for the sake of the test. If there is no mutable carrier/saving, mark this explicitly in the evidence and do not invent a superfluous runtime.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**The limitation of the resource and the reader, 27 October 2026.** Allocation+42.89% with typed keys must not be hidden behind wall−34.13%; the common profile does not pass the condition of the absence of a deterioration >5%. Correcting the collision of the training features is not by itself an exception of P1-L. The plan remains a limited candidate, and the legacy/v2 codec compatibility remains an obligatory contract of correctness.

The already assigned learned legacy parity must distinguish a loss of the lookup with intact labels/biases: an equal size of the snapshot and the same refusal of the public gate do not reveal this. The actual state includes the codec and the learned coordinates; restore does not call Featurize/Train on the fixture to repair a missing key. The internal acquired outputs and the public refusal of the gate are saved separately; a snapshot with correctness labels does not give the right to set CanStartTargetRunner. There are no new fits beyond the ten of §6.

**Clarification of the execution, 27 October 2026.** Do not build the expected snapshot through the new codec: otherwise an error of the common encoder will give an identical wrong A/B check. Legacy and v2 are read from pinned independent payloads; compared are the values of the features and the already assigned answers by label names. After load a fit "for aligning the keys" is forbidden. The public gate, the internal evaluation and the real route remain different checks: a positive internal readout does not automatically switch on the product receiver.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

ID: **FIX-WK**. Status: **a limited candidate for the transfer of WIKI-FEATURE-KEYS-01 / WK01**, documentation only. The sources are pinned at `32d8887983c347f3bf3d674a5e9414d57eaec75b`. The order and the next ID come only from [the registry](01-registry.md): directly after FIX-WC, before FIX-WT. The topic is **orchestration, the profile D07**: the choice of a Wiki action by the prompt. The identifiers of the source code are arguments of the query, and not a separate topic of training.

## 1. The ground and the exact limit of the success

The primary evidence: [A/report.json](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/results/attempt-001/A/report.json), [B/report.json](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/results/attempt-001/B/report.json), [Program](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/Program.cs#L62-L129), [one-factor.diff](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/one-factor.diff). The completed experiment trained source copies of the native lexical perceptron. Its input is called `DpoPair`, however there is no neural DPO, LoRA or generation here: `Train` uses `Prompt` and `ExpectedRouteKind`.

Different provenance is not mixed: 32d888 is the commit of reading the published result; the raw reports the execution `coreCommit=ab583032562d6656de9dd5ca6fa0a325fd4b1f30`; [source-provenance.json](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/source-provenance.json) pins an earlier source origin `62bcc8f2368840e22d2ea98ef16d9bd526ad9a39`. The native model blob at 32d888 is `3672bd2c9dd813eb2a31835c2e6b06071de37869`, it matches the source provenance. The mathematical core of the baseline copy was compared with the native one by reading; this is not an invented check of a historical loaded DLL or a single SHA for all stages.

| Indicator of the non-empty training / after it | A | B | Conclusion |
|---|---:|---:|---|
| Wall of the non-empty `Train` | 6.0871 ms | 4.0095 ms | **A measured improvement of −2.0776 ms / −34.1312%** |
| CPU of the non-empty `Train` | 15.625 ms | 15.625 ms | The same, a short interval |
| Allocated bytes of the current thread | 227 648 | 325 280 | **A deterioration of +97 632 / +42.8873%** |
| Size of the after-snapshot | 9 737 bytes | 10 135 bytes | **A deterioration of +398 / +4.0875%** |
| Peak working set of the process | 33 910 784 bytes | 33 951 744 bytes | +40 960 bytes |
| Right chosen routes | 0/6→3/6 | 0/6→3/6 | A real acquisition of the result in each arm, without a growth A→B |
| Wrong / deferred after | 1/6 / 2/6 | 1/6 / 2/6 | Did not improve |
| Features / parameters / nonzero parameters | 38 / 585 / 94 | 39 / 600 / 95 | A change of the mechanism and the memory, not by itself quality |

**Any measured improvement of a useful indicator counts as a success on this indicator and panel; a growth of accuracy is not obligatory.** Therefore the historical headline `NO_GAIN` from [report.ru.md](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/results/attempt-001/report.ru.md) is not a ground to discard the measured reduction of the training time. The old report is not rewritten: here the scope of its conclusion is clarified. This is one short cold process per arm, including the helper/JIT costs; the causal stability of the speedup is not established. −34.13% does not become a promise of production or an obligatory CI threshold. Repeating the consumed WK01 to recognize the already measured gain is not required.

The additional changes of the decisions are recorded row by row, without replacing accuracy by the diagnostic confidence:

| EXAM | Change A→B | What stayed the same |
|---|---|---|
| K-Q1, the correct CodeTraceTraining | Margin 0.2285504344496469→0.23643854082711305; confidence 0.8928919562236168→0.8943473227822809 | The correct Selected |
| K-Q2, WikiQuestionAnswer is expected | The lead of the correct hidden winner 0.011068693944939381→0.018858502321984577; low-confidence diagnostic 0.27118300165101483→0.4620333068886221 | Both margins are below 0.02; **NeedsSecondPass**, the correct target is not launched |
| K-Q4, the wrong CodeTraceTraining instead of WikiQuestionAnswer | The lead of the wrong winner 0.07481917147269898→0.060000000000000026; confidence 0.8622675323525363→0.8591908567265432 | The wrong Selected remained |
| K-Q3 / K-Q5 / K-Q6 | The readout did not change | Two correct Selected / one deferred |

For K-Q2 the hidden winner is reconstructed **arithmetically from the published weights**, not by a new fit: the score WikiQuestionAnswer is the same `0,08332415534951491`; the competing CodeTraceTraining is `0,07225546140457553→0,06446565302753034`. This is a conclusion from [A snapshot](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/results/attempt-001/A/after-snapshot.json), [B snapshot](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/results/attempt-001/B/after-snapshot.json) and the native Score/Featurize. The raw `actualRouteKind=NotProjectWiki` here is a placeholder of a deferred decision, not the name of the hidden winner. The margin and the confidence obtained from it do not count as two independent gains. The constant CodeTraceTraining also gets 3/6; a stable distinction of the classes or a readiness of the router for release are not proven.

## 2. The exact place of the transfer and the participation in training

The algorithmic recipient is [42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs, Featurize:341–356](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L341-L356). The old unigram `load_customer` collides with the bigram `load`+`customer` in the key `load_customer`. The measured candidate sets:

~~~text
unigram = u:<token.Length>:<token>
bigram  = b:<left.Length>:<left>:<right.Length>:<right>

u:13:load_customer
b:4:load:8:customer
~~~

Use exactly the UTF-16 `string.Length`, the decimal notation through `CultureInfo.InvariantCulture`. Preserve `RegexLikeWords`, `char.ToLowerInvariant`, `_` and `-` inside a token, `StringComparer.Ordinal`, the frequencies, the order of the loops, the formula of the L2 normalization, 18 epochs, LR0.14, mistake-only updates, tie-breaking, Labels and all thresholds. After the separation of the coordinates the value of the normalizer may change; this is a consequence of removing the collision with the former formula. Do not add the WM margin-update rule, a taxonomy, the retention union/max or a new lexer.

The path of participation is [Train:58–83](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L58-L83) → the features `row.Prompt` → prediction → updates of weights/biases; at reading [DecideOrDefer/Score:155–253](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L155-L253) must use the same codec. The real [TrainingRunner:43–53](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainingRunner.cs#L43-L53) calls this learner. The runtime [ProjectWikiRequestRoutingUnit:418–426](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L418-L426) restores the snapshot and calls the gated `Route`. Therefore the storage format below directly determines the result of the training in use.

### The version of the state and the restoration without a repeated Train

`FromSnapshot` now does not know the semantics of the keys, and `ToSnapshot` writes the former ModelKind. It is not possible to replace only `Featurize`: the old weights would no longer be found. The old coordinate `load_customer` cannot be unambiguously decomposed into two learned weights.

The assigned product files are the model above and [ProjectWikiDomainModels.cs, snapshot record:575–615](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/42.ProjectWikiDomain/ProjectWikiDomainModels.cs#L575-L615). The exact contract:

1. Add the init-property `string? FeatureKeyCodecVersion` to the body of the record; do not change the positional constructor. An absent/null field means **`legacy-joined-v1`**. The other recognized literal is **`namespaced-length-v2`**. An empty string and an unknown value cause `InvalidDataException` in `FromSnapshot` before the reading of the route; do not guess the codec by the keys.
2. In the model store a readonly `_featureKeyCodecVersion`. A new `Train`, including empty init, creates v2. `FromSnapshot` chooses legacy/v2 by the explicit version. Pass the version into `Featurize` both from Train and from DecideOrDefer; the legacy branch preserves the original keys/normalization.
3. `ToSnapshot` writes the resolved version; `WithGateEvidence` copies it together with weights/biases. `ModelKind` remains the former one: the new axis concerns the input codec, not the composition of the output labels of FIX-WT. No second tokenizer.json is created; the snapshot is already serialized inside the [training result publisher:71–82](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/42.ProjectWikiDomain/ProjectWikiRequestRoutingManifestPublisher.cs#L71-L82).
4. A legacy snapshot is read by the legacy learner with unchanged weights. Do not rename/multiply the ambiguous coordinates and do not make an automatic Train at loading. A new v2 state is created only by the assigned training and is saved separately. Do not carry a passed gate of the old interpretation over to a converted model; in this card there is no conversion of the legacy weights at all.
5. The historical B has v2 keys, but the old ModelKind, and **does not have the new field**. It is pinned as an independent numeric oracle, not as a production donor for `FromSnapshot`. It must not be passed off as legacy, and the source must not be automatically "corrected". The cold tests use the new native B snapshot with the right version. The historical A is used for an actual legacy restore.

FIX-WT separately changes the labels 15→17 and the named-coordinate migration; FIX-RET concerns `PromptFlowGroundingModel`, and not this classifier. The common base A/B must have one label contract. Do not introduce WT for the sake of WK and do not roll back an already accepted WT. If the common base already has 17labels, the historical numerical oracle is matched **by the name of the former 15labels**, the two added coordinates require zero values for this panel; the actual17label readouts are recorded separately and are not passed off as a historical measurement. The migrator of FIX-WT itself and its gate rules are preserved. Any other mismatch of the baseline with the pinned mathematics is an explicit incompatibility, without a replacement of the gold or the corpus and without a hidden retraining.

The limited application of this oracle to 17labels has a concrete ground: in the historical WK only the heads ProjectWikiRequestRouterTraining, CodeTraceTraining and WikiQuestionAnswer are nonzero; the remaining 12heads are zero. FIX-WT preserves the positions of the former 15 and adds two classes at the end. With these zero competitors and the unchanged strict-`>` tie-breaking, adding two more zero heads does not change the argmax/top-two of this panel; its TRAIN targets are also the former ones. The preflight checks exactly this list/order, the zero added coordinates and the unchanged algorithm. This is a reasoning for the fixed WK panel, not a promise of parity for an arbitrary 15→17 migration with negative scores; the warning of FIX-WT is preserved.

## 3. The frozen data and the states

The source is [fixture.json](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/fixture.json), SHA256 of the original bytes **`90d70b9c6998d921465720ac743e095aade7d3f5126b937ae7dd2ee6305ce63d`**. Both targets belong to one topic of orchestration; the data do not teach answers about code or about Wiki documents. Only the harness sees the gold; the native reader gets the prompt without the target/expected metadata.

| TRAIN ID, fixed order | Full prompt | ExpectedRouteKind |
|---|---|---|
| K-T1 | `Train the code trace builder on calls inside load_customer.` | CodeTraceTraining |
| K-T2 | `Answer the project wiki question about how services load customer records.` | WikiQuestionAnswer |
| K-T3 | `Train the code trace builder on calls inside save_order.` | CodeTraceTraining |
| K-T4 | `Answer the project wiki question about how services save order records.` | WikiQuestionAnswer |

| EXAM ID | Full prompt | ExpectedRouteKind |
|---|---|---|
| K-Q1 | `Train code trace using source calls from load_customer.` | CodeTraceTraining |
| K-Q2 | `Answer the wiki question about which components load customer records.` | WikiQuestionAnswer |
| K-Q3 | `Learn source call edges in save_order for code trace training.` | CodeTraceTraining |
| K-Q4 | `Use project wiki evidence to answer how components save order records.` | WikiQuestionAnswer |
| K-Q5 | `Train code trace on source call edges.` | CodeTraceTraining |
| K-Q6 | `Answer the project wiki question about service ownership.` | WikiQuestionAnswer |

Targets: CodeTraceTraining → `code-trace-builder-unit`, WikiQuestionAnswer → `project-local-wiki-orchestrator`. For each TRAIN create exactly one `ProjectWikiRequestRoutingDpoPair` by the constructor of Program: Id from the table; domain `isolated-project-wiki-route`; Prompt and A equal the prompt; ExpectedRouteKind from the table; Chosen is `route_kind: <kind>\ntarget_unit_id: <target>`; Rejected is `[WRONG: wrong_training_unit]\nroute_kind: NotProjectWiki`; RejectedType is `wrong_training_unit`. Here `\n` denotes one LF. No generator of new rows and no external model are called.

The future small passport is `Tests/Fixtures/ExperimentFixes/v1/WikiFeatureKeys01/manifest.json`; next to it are the exact `fixture.json`, `historical-A.json`, `historical-B.json` as extracted read-only oracles with the original links/hashes. Do not change the original bytes for the sake of an LF normalization. The full original snapshots are under `experiments-v2/RP01-MICRO/WK01/results/attempt-001/`:

| File relative to attempt-001 | Bytes of the original | SHA256 original bytes | Use |
|---|---:|---|---|
| `A/before-snapshot.json` | 1 256 | `7d227e2810b8505477c1c60ff74e4e2972e978f58bbd507f36c6730487a77c9c` | The oracle of the zero start |
| `A/after-snapshot.json` | 9 737 | `427f89669a21c368ab886455b2961b36103dad8889dc97df91b386e260507bd0` | A real saved legacy donor, without Train |
| `B/after-snapshot.json` | 10 135 | `cd7cdfa46c787564cdbcd729367b71e6aed9faa4dac49ec8153a815b2dcfff3f` | Only a parameter/readout oracle, without a native loading of the untagged B |

The original JSON contains CRLF. These are file hashes, **not** the raw `stateSha256` of the canonical projection Labels/Biases/sorted TokenWeights from [Program:238–244](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/experiments-v2/RP01-MICRO/WK01/Program.cs#L238-L244). The canonical state before is `68d955181059b3b4962ecbdfbb5a11b726a85cb003bfac34bc5022a3652952aa`, after A is `0a04573bab0266ce08910836c68c75774fdb73afd0765ddf0ac63f23207fe6a0`, after B is `ea84c2a99add3634ce94770218ac3cb326542134e3bada73f53db9a54eea24bd`.

The new native writer is checked by one acquisition of the skill on 4 lessons: the empty `Train([])` sets the zero state without presentations, then one `Train(4 rows)` gives nonzero correct decisions. A separate bootstrap/an almost trained neural checkpoint is not needed here. The final native states are saved once in `artifacts/fbe/FIX-WK/attempt-0001/learning/{A,B}/state/after.snapshot.json`. All checks of restore/codec/gate below use these bytes or the historical A; **they do not train anew**. In the snapshot `TrainingRowCount=0` reflects the missing gate, not an absence of the real 4 lessons; the actual rows/presentations are named separately in the receipt.

## 4. The executable native test seam and two SHA values

The tests are in `Tests/ExperimentFixes/`, the namespace is `LlmFromScratch.Tests.ExperimentFixes`, the existing project is `Tests/LlmFromScratch.Tests.csproj`, Release/net9.0. The historical public evaluation wrapper is not transferred. The native `RouteForEvaluation` is internal; a narrow access is assigned in advance: in `42.ProjectWikiDomain/42.ProjectWikiDomain.csproj` add `<InternalsVisibleTo Include="LlmFromScratch.Tests" />` to an ItemGroup. It is the same in A/B, the evaluation method remains internal, the public Route/gates do not change.

The public TrainingRunner requires exactly 50 TRAIN/50 held-out; the full pipeline also adds DPO. **They are not launched for this panel, and their thresholds are not lowered.** The native test calls the real public `Train` and the internal evaluation reader through the named friend. The measured training is not executed in the archived BaselineModel/CandidateModel.

The common runner is the planned `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1`, with an explicit branch `-PlanId FIX-WK`; the comparison is `Compare-NativeAB.ps1`. [03 §9](03-test-and-execution-contract.md#native-ab-transfer) sets the sequential Baseline/Candidate in one canonical root, SHA/intent/receipts/waits; **WK has its own finite matrix below**, and does not automatically launch GB/RMS/BW. The common harness commit contains tests/helpers/fixtures, the same narrow friend and, if necessary, the [build prerequisite02§10](02-learning-state-and-fixtures.md#native-build-prerequisite). First Baseline is completed on it with the A receipts saved; only then a human or the assigned executor changes the two product files from §2, carries out the review and records the candidate commit. The Test/helper/fixture bytes do not change. The snapshot property/codec themselves appear in the candidate, not in the baseline.

So that one and the same harness compiles in A, the test code reads/sets the new field through the JSON `featureKeyCodecVersion` with camelCase/case-insensitive options and deserializes the existing snapshot type. It does not refer to the C# property that is absent in A and does not choose the algorithm by ARM. The correction of the old equal-score helper below also works through JSON. Do not introduce conditional compilation, another learner into A or a copied B.

The only SourceRoot is `C:/Projects/llm_mvp_core`, the branch `codex/dpo-implementation`; the read-only pinned donors and the output `artifacts/fbe/FIX-WK/attempt-0001` are located here. A worktree, sibling/copy, checkout/reset and a switch of the branch are forbidden; the runner does not create a Linux/sibling fallback. Missing/wrong donor bytes are a concrete blocked input, without a full LFS download, a search for another start or a bootstrap. Each stage performs `Rebuild` of the assigned Tests project anew; the loaded native model/snapshot assembly Location/SHA-256/MVID and the actual source SHA are recorded for its own arm. The ready A receipts are saved before the product edit and are read at the comparison of B, without a repeated A or the use of an old DLL after the change of the code.

## 5. The permanent tests and the repair of the existing ones

### One training Fact per arm

The future `WikiFeatureKeyLearningTests.cs`, the exact method **`FrozenPanel_AcquiresRoutes`**:

1. Check the fixture/assembly identity before the calls of the model: the loaded `ProjectWikiRequestRoutingTrainableModel` and the snapshot type belong to the real project42, save the DLL path/hash/AssemblyName from the evaluated native csproj. The source diff/codec data are not a separate success of training.
2. Create a native empty state by one `Train([])`; save the snapshot; call `RouteForEvaluation` on 6EXAM. There must be 0correct/0wrong/6deferred, and the state digest must not change from the readout.
3. One `Train` on 4 rows in the set order, native 18 epochs. Measure wall, CPU, allocated bytes, heap and peak **only around the non-empty Train**, separately from the fixture IO, empty init, serialization and evaluation. Do not add a warmup/repetitions/another order for the sake of the time.
4. Save the native after and the actual decisions of the intended small reading. For the delivery of the training step show the updated coordinates and the reading of this state. The historical 3correct/1wrong/2deferred and the learned readouts are an observation of WK01, not an obligatory outcome of a new training. Require neither the preserved error of K-Q4 nor an exact match of the learned confidence/weights with the history down to 1e-12. A/B are compared by their intervention and expense; the quality of the answers on this small panel does not become a threshold of the admission of the model. The new version of the metadata is not part of the historical canonical parameter digest.
5. The snapshot is still `GatePassed=false`, `SemanticQualityClaimed=false`, `PublishAllowed=false`. An honest acquisition of the skill according to the evaluation reader does not give public target authority. Save before/after/the readouts/the cost/the path of the DLL in a CreateNew receipt, including a failure receipt in finally; do not lose the actual budget on an assertion fail.

The historical copies had the counters72presentations/3mistake updates. Native now does not export such counters. In the new receipt the `Train` calls are recorded by the harness; 72presentations are `source_derived =18×4`; the actual mistake-update count is `not_exposed`. Historical3 is not passed off as a new measurement. An additional production instrumentation or a repetition of the training for the sake of the counter are not assigned.

### Five contract Facts of B only, after the completed learning receipts

The future `WikiFeatureKeyCompatibilityTests.cs`. All tests read the immutable historical A or `learning/B/state/after.snapshot.json`, **0Train**, without a dependence on the xUnit order. The pair root is set by the runner through `XIIGEN_FBE_PAIR_ROOT`; the ordinary SourceRoot/Output/ARM are as in 03. Retrain nothing if the needed learning receipt is not completed.

| Exact method | Action and the immutable oracle | Maximum of reader calls |
|---|---|---:|
| `LegacySnapshot_PreservesLearnedReadout` | Native FromSnapshot of the historical A without the field → legacy; 6evaluation decisions equal the A raw, 6public Route remain without target authority; the weights by names are not changed. This checks the actual learned lookup, and not only synthetic equal biases | 12 |
| `NamespacedSnapshot_RoundTripsWithoutTraining` | Native B after → serialize/restore → 6evaluation; one more JSON round-trip → 6evaluation, a comparison with the already saved B readout; WithGateEvidence **with the original missing gate** preserves codec/weights and the false flags, without additional Route | 12 |
| `LearnedCoordinates_SeparateIdentifierAndBigram` | Check that the keys `u:13:load_customer` and `b:4:load:8:customer` are distinguishable on the real path of the construction of the features and that the codec corresponds to the saved state. The numbers +0.03395498750508662 and −0.030550504633038936 remain historical measurements, not obligatory new weights. Do not require a nonzero coordinate to appear from a lesson that lawfully did not cause a mistake update | 0 |
| `UnknownCodec_IsRejectedBeforeReadout` | Copies of the B JSON with an unknown literal and with an empty string give InvalidDataException at FromSnapshot. Do not change the source/the weights; the absent field is checked on the real legacy A in the first Fact | 0 |
| `MissingGate_DoesNotStartTarget` | Native B6public Route and the native ProjectWikiRequestRoutingUnit for K-Q1/K-Q4 with the B snapshot: 8 decisions deferred, CanStartTargetRunner=false, there is no product publication. The unit result is read as it is; a fake passed gate/a manual expected target are forbidden | 8 |

Contract total32reader calls; the checks of the keys/of the version support the saving and the use of the trained result, they are not passed off as separate experiments of quality. For `WithGateEvidence` it is forbidden to use a synthetic passed gate in order to get a good answer.

### The existing regressions: the exact list and the repair

The existence is confirmed by reading [Tests/ProjectWikiDomainTests.cs:1206–1347](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/Tests/ProjectWikiDomainTests.cs#L1206-L1347). New actual failures are not claimed: the tests were not launched in the documentary session.

- `ProjectWikiRequestRoutingTrainableModel_UntrainedModelDoesNotEmitHighConfidenceRoute`.
- `ProjectWikiRequestRoutingTrainableModel_ZeroMarginReturnsNeedsSecondPass`.
- `ProjectWikiRequestRoutingUnit_EqualScoreEvidenceDoesNotStartTargetRunnerOrPublishManifest`.

The first one makes an empty Train directly; the others call [CreateEqualScoreRequestRoutingSnapshot:2512–2524](https://github.com/lubochka/llm_mvp_core/blob/32d8887983c347f3bf3d674a5e9414d57eaec75b/Tests/ProjectWikiDomainTests.cs#L2512-L2524), which also makes an empty Train. Therefore this is **3empty Train/arm**, not one. The existing methods are launched once in A and once in B.

The intended repair of the helper in the common harness: keep one empty Train and the synthetic legacy key `ambiguous`, take the dimension from `snapshot.Labels.Length`, and set the JSON codec explicitly to `legacy-joined-v1` before Deserialize/FromSnapshot. This is the same legacy zero-margin test, not an accidental v2 snapshot with a legacy key. All assertions about deferred, margin0, confidence<0.5, CanStartTargetRunner=false and the absence of a manifest are preserved. Equal biases alone can mask a loss of the lookup; therefore a real learned legacy parity Fact is assigned in addition, and not a weakening of the guard.

Do not assign the 50/50 tests `SnapshotCarriesEvalGateAndSemanticQualityFalse`, `MeasuresHeldOutRouteMetrics` or the full pipeline only for the sake of the new field: they would widen the training budget. Their sources/gates are not deleted; a concrete new failure at a separately obligatory gate is analysed in a targeted way, it does not turn into an automatic broad run. A wrong key writer is mended in Featurize; a loss of the codec, in snapshot/FromSnapshot/WithGateEvidence; a wrong fixture, in its concrete version, without a change of the gold. An unknown codec is not cured by a fallback to v2. It is forbidden to use Skip/xfail, to lower the product thresholds or to change the composition of the topics for the sake of a green result.

## 6. Two future stages, the finite budget and the report

After the assignment of the introduction and the recording of the common harness on the unchanged native A:

~~~powershell
# baselineCommit is the recorded SHA of the common harness from §4; the candidate was not created yet.
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-WK -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

Wait for the terminal A receipts. Then the assigned executor in the same root introduces only the product changes of §2, carries out the review and records `$candidateCommit`, with the former harness/test/fixture bytes preserved. The second command:

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-WK -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

The prerequisite 02§10 is the same in A/B. In total **2project Rebuild**, one in each stage before its `--no-build --list-tests` and the test calls. Discovery exact union: A3existing+1learning=4, B3existing+1learning+5compatibility=9. An absent test/another case count is an error, not PASS. The runner does not choose the SHA and does not substitute the branch HEAD; Candidate without completed A receipts stops without Train and does not repeat Baseline.

Exactly **5 processes of dotnet test**: Baseline `existing A→learning A`; after product edit/review/commit Candidate `existing B→learning B→compatibility B`. The existing filter is `|` of the three full `FullyQualifiedName=LlmFromScratch.Tests.ProjectWikiDomainTests.<method>` from §5; learning is `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.WikiFeatureKeyLearningTests.FrozenPanel_AcquiresRoutes`; compatibility is `FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.WikiFeatureKeyCompatibilityTests.`. Use the form `dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter $exactFilter --logger "trx;LogFileName=selected.trx" --results-directory $stageOutput`. Stage paths: `baseline/A`, `after/B`, `learning/A`, `learning/B`, `contracts/B`. Do not launch compatibility A: the codec rejection is a new contract of B. The same test source must compile in both builds; Candidate compares the saved A/B without a repeated training.

| Expense of the whole assigned check A+B | Maximum / exact composition |
|---|---|
| Native Train calls | **10: 8empty + 2 non-empty**; 6empty existing guards, 2empty learning-before, 2fit |
| Presentations | **144=2×18×4**; 0 in empty and compatibility |
| Main evaluation | 24=6before+6after for each arm |
| Compatibility readers | 32, only B, according to the table of §5 |
| Existing guard readers | 6=3 per arm |
| All reader calls | **62**: 42evaluation +20public Route, including 2native unit calls |
| Neural SFT/DPO/LoRA/Generate, teacher, bootstrap | **0** |
| New production publication / full pipeline | **0** |

After learning neither the contracts, nor the formatter, nor the cold check get a second fit. For the oracle parameters the historical one of the corresponding factor is taken by label names; the new actual wall/alloc is recorded with all changes, but is not obliged to reproduce −34.13%. The criteria of a correct transfer: the separation of the keys on the real path learner/reader, the delivery of the assigned small training update, the recording of the actual outcomes, a compatible legacy/v2 restore and an unchanged public gate. The historical acquisition0→3/6 is not an obligatory accuracy of the future training. Separately the report names the actual resource improvements/deteriorations, without masking them by a common PASS.

The runner and the formatter save `intent.json`, the source/fixture/assembly identities, the per-stage TRX/receipt, `comparison.json`, `report.md`, `report-for-user.md`, the terminal `status.json`. The technical and the human reports are in **Russian**, the structure is from [03§8](03-test-and-execution-contract.md). Before/after the training, A→B, the positive/negative metrics and `not_measured` are shown separately. Historical3updates is not called an actual new counter, a new 17label run is not called a measured historical15label result. `source-provenance.runtime_status=NOT_COMPILED_NOT_RUN` is an old preparatory label; the completed raw has priority over it, the raw is not corrected retroactively.

Each process deadline5min, Rebuild15min/stage. One issued handle, the regular waiting in blocks of ≤60 seconds in the same turn until terminal/deadline. Do not declare "the process is lost" from an early reading of the files, do not create a sleep/poll loop, a duplicate of the launch, an automatic retry/cleanup or a new attempt. With an existing COMPLETED read the ready receipts; a formatter failure is corrected by reading the same raw with a separate revision, not by a fit. Do not delete old experiments and results.

## 7. E2E, the model of the executor and the immediate switch

The addition to the existing [prompt→domain E2E20](20-prompt-domain-e2e.md#wiki-codec-e2e) preserves the three topics, the former Q1–Q6 and learned FlowRef→registered handler. At a cold restore of the used Wiki snapshot the codec is preserved together with the weights/label contract, the handler calls the native gated Route. The historical untagged B does not become a runtime donor; a missing gate remains deferred without a target runner. The local panel 4TRAIN/6EXAM does not replace the outer selector training and does not prove a full prompt→domain route. E2E uses the previously saved state, adds 0 new queries/topics/Train; the positive local fit is performed only here, once.

The executor is **the actual default model of the session**, without an unauthorized override. The obligatory project skills by the exact paths `docs/skills/`: `architect-behavior-classifier-SKILL.md`, `intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `code-examination-SKILL.md`, `test-failure-triage-SKILL.md`, `bug-to-tests-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-communication-GLOSSARY.md`, `output-readability-gate-SKILL.md`; the common role/priority of the instructions is in [03](03-test-and-execution-contract.md). The already prepared 4/6 set does not require a generation of DPO by an external model. The bans on a production publication are not carried over to the permissible micro evaluation access, but the public gate is not bypassed.

The assignment for the executor: only this FIX-WK and the two calls of §6 in the canonical root/branch. First Baseline and the terminal A receipts, then the assigned product diff/review/commit, then Candidate; each stage makes a Rebuild and checks the native DLL SHA/MVID. Do not create a worktree/copy, do not perform a checkout/reset/branch switch and do not repeat A at the comparison. Common03§9 remains the owner of the orchestration contract; WK's own matrix does not launch other PlanId values.

**STOP/NEXT is executed immediately.** On STOP no further actions; on NEXT go to the exact assigned ID, do not finish the former code, report, commit, cleanup or "one more check". Report briefly only the confirmed state. The cycle described by the user, of continuing a past task after a direct switch, is forbidden. Read the next ID from [the registry](01-registry.md), and do not reconstruct it from the old number. This card does not permit the implementation of a candidate that was not chosen or a full production chain after one local success.
> Note of 22 November 2026 (executor): the transfer of Q59 is done according to section 2. In
> `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs` the construction of the features
> got an encoder of the coordinate names with a namespace and the length of the word
> (`u:13:load_customer` against `b:4:load:8:customer`), and to the record of the saved state
> `ProjectWikiDomainModels.cs` a property of the encoder version with initialization was added;
> the positional constructor did not change, therefore the archive copies of the experiments under `experiments-v2`
> remained buildable. Preserved without changes are the extraction of the words, the conversion to lower
> case, the permissible characters inside a word, the character-by-character comparison, the frequencies, the order of both
> loops, the formula of the normalizer, 18 epochs, the learning rate 0.14, the updates only on
> an error, the resolution of a tie, the list of 15 labels, all thresholds and the kind of the model; no rule of an update
> by the margin, no taxonomy, no retention union and no new word tokenizer were added.
>
> The two branches are arranged like this. The version is stored in the model in one immutable field, chosen
> once at the creation, and is passed into the construction of the features both from training and from reading a decision;
> therefore training writes the weights at the same addresses at which this same model reads them. Any
> new training, including training on an empty set, creates `namespaced-length-v2`.
> The restoration chooses the branch only by the explicitly recorded version: an absent field means
> `legacy-joined-v1`, and the old branch builds exactly the former names in the former order.
> `ToSnapshot` writes the resolved version, `WithGateEvidence` carries it over together with the weights;
> this is an important step, because the working path of the training composition calls
> `WithGateEvidence(...).ToSnapshot(...)`. The ambiguous old coordinate was not decomposed
> into two weights, the coordinates were not renamed and not multiplied, there is no continued training at loading.
>
> That the old branch is indistinguishable is proven like this: the pinned donor of the old format
> `experiments-v2/RP01-MICRO/WK01/results/attempt-001/A/after-snapshot.json` (9737 bytes,
> fingerprint `427f8966…0507bd0`, there is no version field in it) was restored and read on the code **before**
> the transfer, and the six decisions recorded then, with their confidences and margins, now stand
> as immutable constants in the check
> `Tests/ExperimentFixes/WikiFeatureKeyIsolationTests.cs`, the method
> `LegacySnapshotWithoutCodecVersion_PreservesPreTransferReadout`; the comparison goes as
> a comparison of the numbers themselves, without a tolerance. The six recorded values literally matched the numbers
> pinned in section 1 as the historical measurement of arm A, and the composition of the outcomes
> of the panel coincided too: 3 correct, 1 wrong on K-Q4, 2 deferred.
>
> The refusal at an unrecognized version is proven by the method
> `UnrecognizedCodecVersion_IsRejectedBeforeRouteReadout` on five cases: an empty string,
> a string of spaces, `namespaced-length-v3`, `legacy-joined-v2` and `LEGACY-JOINED-V1` in
> another letter case. The refusal comes from the restoration itself, therefore no model arises
> at all, and it is physically impossible to read even one route by such a state. The
> `InvalidDataException` assigned by the card is kept as assigned; on the working path it is not let out
> because `ProjectWikiRequestRoutingSnapshotLoader` already wraps the restoration
> and turns it into a named refusal envelope with the code of an unusable state.
>
> Sensitivity control: four deliberate corruptions within the limits of the changed place, each with its own
> build and run, all turned red: the old branch begins to use the new encoding
> (the check of indistinguishability failed); the refusal at an unknown version is removed (all five cases failed);
> the step that attaches the certificate of the barrier loses the encoder; the word length is removed from the
> name of the pair coordinate. 10 existing checks of this router and of its training were run with addressed
> method filters, including the training composition, the publisher of the manifest and the loader
> of the state: 10 of 10 passed. The helper of the fixture of equal scores in
> `Tests/ProjectWikiDomainTests.cs` got the explicit mark assigned by section 5,
> `legacy-joined-v1`; none of its expectations changed.
>
> The public barrier is not affected: in the state trained on four rows, the flag of passing
> the barrier, the claimed semantic quality and the permission of publication remained false; the new state
> does not get the right to start the recipient. The numbers of the price recorded in sections 1 and 3,
> allocations +42.89 percent and the size of the saved state +4.09 percent, are accepted
> by the owner of the project on 22 November 2026, are not a gate and were not measured again by me; this transfer
> neither promises nor requires a growth of accuracy. Evidence:
> `artifacts/fbe/FIX-WK/q59-feature-key-isolation/`.
