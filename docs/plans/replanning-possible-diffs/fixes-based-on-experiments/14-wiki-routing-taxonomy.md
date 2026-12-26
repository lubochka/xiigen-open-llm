# 14. Give the trainable Wiki router the two missing classes

<!-- AUDIT-XFER-17L-WIKI-ARTIFACT:START -->
## 17L · the published file and the admission are checked separately, 17 November 2026

**The format remainder is closed in [589374b](https://github.com/lubochka/llm_mvp_core/commit/589374b2aacb32375649b405827c6143da6ede82).** The loader reads `PolicyCheckpointPath` in the form `training_result.modelSnapshot`, keeps the raw compatibility and refuses a marked damaged envelope without a fallback. [Card 20](20-prompt-domain-e2e.md#wiki-publisher-reader-20261117) stores the original contract and the limits; there is no need to implement the reader again.

In the saved ordinary reading the routing source, EvaluationId and the deferred outcome are checked; the ordinary routing unit keeps its barrier. The preservation of arbitrary input labels is not established by this check: FromSnapshot uses the static Labels. A successful parse of the file does not permit the publication of WT, does not transfer the historical gate to the extended coordinates and does not qualify 15→17.

The actual positive check used a technical fixture of the real form with a deferred gate; the real publisher was not called. Its result means a check of the format/composition, 0 new lessons and optimizer updates in these new cases. The full class 98/98 that was executed contains real training too: [record 03](03-test-and-execution-contract.md). A requalification of WT, a repetition of experiments and a change of thresholds are not assigned by this closing. WT keeps its own budgets and its separate status. [Reconciliation](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-audit-17l/02-verified-findings.ru.md).
<!-- AUDIT-XFER-17L-WIKI-ARTIFACT:END -->

### How to establish whether a request reached the trainable router

The description of the local wiki of 26 May that was sent lists several routers. In WT01 `ProjectWikiRequestRoutingTrainableModel.RouteForEvaluation` is called. In the adapter of the plugin the method `SelectUnits` already includes the string `ProjectWikiRequestRouterUnit` in the original list. Such a name will appear even without an execution of the trained model. If a ground to connect the transfer appears, state the real call of the model and the result for the recipient of the request. In a test of the assembly of the list it is admissible to check the name. It must not be turned into a check of the trained choice. [The code of the choice of names](../../../../42.ProjectWikiDomain/ProjectWikiPluginOrchestrationAdapter.cs) · [The measurement of the classifier itself](../../../../experiments-v2/RP01-MICRO/WT01/results/report.md).


**Which lessons the router received.** In WT01 the four lessons included the negative input "translation". In WM01 one class was taught. In WT01 the extension from 15 to 17 outputs broke one choice on the translation. In WM01 the original refusal on the translation and the trip turned into two confident wrong choices. These are two different experiments. A good example is to label the composition of TRAIN, the predicted class and the status of the choice. A bad one is to record a refusal with the label NotProjectWiki as a correct choice or to ascribe the difference between the experiments to one cause. Both experiments called the classifier directly. The regular delivery of a prompt to a domain requires its own evidence. [WT01](../../../../experiments-v2/RP01-MICRO/WT01/results/report.md) · [WM01](../../../../experiments-v2/RP01-MICRO/WM01/results/report.md).

**Owner: [Q63 / FIX-WT](01-registry.md#work-fix-wt), card 14. The publication is held.** The working array Labels contains 15 outputs. The permission to publish a snapshot is checked separately. A class name added by the experimenter does not by itself give the router a new working output. In the plan of small transfers the wrong address Q04 is corrected to Q63; [Q04 / FIX-MC / card 21](21-sft-optimizer-continuity.md) refers to the state of the SFT optimizer. When handing over the task use this exact link queue ID → FIX-WT → Labels/decoder/snapshot; do not transfer the resource conditions of MC to it. The correction of the address does not lift the WT gate and does not assign a new experiment. [Ground](audits/2026-11-16/six-week-transfer-continuation/18-transfer-execution-and-consumers.md).

The historical plan proposes `ExperimentBasedWikiRoutingTests.cs`. On the slice `269916f26d1` these files are not in Git. The adjacent check that is in force is in [ProjectWikiDomainTests.cs](<../../../../Tests/ProjectWikiDomainTests.cs>). Until the restriction of the card is lifted, new tests under this proposal are not assigned.

**A good example for the acceptance.** State the chosen class of the negative control and the result of the admission of the snapshot. **A bad example.** Bypass the check of the publication for the sake of new classes or turn an experimental error on the translation into a mandatory answer of a product test. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q63>).


### Which scenario the ordinary entrance chooses

**Reconciliation of 16 November by `2227b2c99215`: the ordinary static transition is already corrected.** In `05e05f2bb669` `SystemBoundaryMapperTraining` and `CrossStackBusinessFlowGraphTraining` are added to `LogicalOrchestratorAssistant.IsProjectWikiTrainingRoute`: the number of training kinds in the predicate became 11→13. The static `ProjectWikiRequestRouterUnit` recognizes both goals, the assistant chooses the training adapter, and `ProjectWikiTrainingOrchestrator` contains real `RunOneBatchAsync`. There is no need to repeat this transfer. [The preliminary choice](../../../../15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs) · [The handlers](../../../../42.ProjectWikiDomain/ProjectWikiTrainingOrchestrator.cs).

**This is not an extension of the trainable Labels.** In `ProjectWikiRequestRoutingTrainableModel` 15 outputs remain; WT15→17, `LabelIndex`, the decoder and the named migration of the snapshot from §2 remain a separate part that is not transferred. The current admission is kept; the static recognition does not qualify a learned checkpoint. [The exact diff and the present boundaries](audits/2026-11-16/six-week-transfer-continuation/05-wiki-taxonomy-clarification.md).

**Note of 9 December 2026 (second executor, checked by reading the bodies of the methods in the live code).** The paragraph above is kept verbatim and is read as the state BEFORE this date: at the head named in it the list of output labels of the trainable router really consisted of fifteen classes. Today that "separate part that is not transferred" — the appending of two training classes, the search for the coordinate of a lesson, the decoding of the new labels and the named lifting of the saved state from the second section of this card — is already in the live code, and the transfer is marked as done by the owner's order.

What exactly was found in the code. Two missing training classes — training of the system boundary matcher and training of the end-to-end business flow graph between layers — are appended to the list of output labels AFTER the negative class "the request is not to the project wiki", and not instead of it and not into the middle of the list; the first fifteen labels stayed in their former positions. This is the most important thing: the position of a label in the list is the address of a learned weight, therefore reordering the first fifteen would move each already saved weight into a foreign coordinate, and not one check would turn red by itself. The coordinate of the negative class is now taken by its NAME, and not as the last position of the list: the former rule "the last coordinate" was right only while the negative class stood last, and after the appending the last coordinate belongs to the end-to-end business flow graph, and a lesson with an unknown label would train exactly it. A saved state written still in fifteen coordinates is lifted into the present seventeen by coordinate NAMES: the former fifteen stay in their places, the two appended get exactly zero, and the length of the vector is checked meanwhile, and not adjusted. Such a migrated state must pass a repeated qualification: its former admission is closed (the flags "admission passed" and "publication allowed" are set to forbidden) and a cause sign is added, while the historical numbers of the snapshot are not edited in a single digit. The actual order of label names of this build is written into the saved state.

Evidence (file and lines as of the date of the note; with time the line numbers shift — search by method names, and not by numbers). [The trainable router model](../../../../42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs): the list of output labels with the two appended classes — lines 68–92; the coordinate of the negative class found by name — lines 99–100, the body of searching the coordinate of a lesson — lines 899–905; identifying the label order of a read state — lines 276–303, the character-by-character comparison of names — lines 318–334; moving the vector by the identified coordinates — lines 346–373; closing the admission after the migration — lines 393–416, and the cause sign itself — lines 60–61; writing the actual order of names into the saved state — lines 480–488 and 521; decoding both new labels into their executors — lines 677–678. The case of an unknown label is already covered by the existing check "an unknown label still goes to the negative class" ([checks of the wiki routing experiment](../../../../Tests/ExperimentBasedWikiRoutingTests.cs), line 210): it reads the coordinate of the negative class by name and separately asserts that the negative class and the new last coordinate are two different addresses.

What this note does NOT change. The measured price and the gate of this card stay as written: the negative control got worse, the saved training state does not pass the gate, bypassing the gate is forbidden, switching the saved training state into the product is still not admitted. The code transfer is marked as done, and not the admission of the trained state to work.

For the training part of Q11 observe the admitting `ProjectWikiRequestRoutingUnit` of exactly the composition that is executed. A new empty unit in a side-probe confirms only its own refusal. The accepted Wiki-answerer does not launch the trainer and does not replace this training link. One deferred request through the actual link is sufficient for the negative check; a documentary reconciliation does not require new training.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q63](01-registry.md#work-fix-wt). For the common switch-on the measured limitation of this row is in force. The return to the work goes by the recorded condition for its domain. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

## Clarification of the admission by the indicators — 3 November 2026

**FIX-WT: Do not admit switching on the checkpoint.** It entered the list because of the new correct routes, but the common admission is not proven. It is forbidden to bypass the gate or to ask for the deterioration to be accepted as an ordinary transfer.

- Accuracy: After training 2/6 → 4/6 (+33.33 p.p.).
- Useful result: Two additional correct choices.
- Price and limitations: The negative control got worse; one refusal; the checkpoint did not pass the production gate.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-wt).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks ROUTE:** On the named router/catalogue check writer→trained memory→ordinary route/payload and its own positive/negative rows; a label without the chosen payload does not close the route. Exact recall, a simple baseline and the subject topic separately. An additional dynamic same-functions factor is admissible only if assigned by the passport and if it checks the speed of the native Train.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check one path that is actually executed: prompt → trained choice → the selected model/profile → the actual result of the recipient → the address of the record of the new lesson → the reading after restore. A substitution of saved logits/of a saved answer for the result of the selected model does not prove this path: exactly in this way the new P08 product test is limited. The historical oracle is read only for comparison, and is not fed as an answer to the next link.

For FIX-WT the original data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Prove the call of the real recipient after the choice, and not the presence of a created constructor/bridge. The counterexample P08: the A/B TextGenerator is created, but the sampled answers are obtained outside it. For this card record the selected model/profile, the consumer method that was really called, the data of the answer and the recipient of the new lesson; an alternative route and restore are checked separately. A substitution of the nearest row/a gold table for the answer does not pass E2E even with a correct choice of the domain.

Applicability: FIX-WT. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the statement of the task, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Check the actual configuration of the model after the routing: domain, checkpoint, tokenizer, the KNN functions, the trainable recipient and the parameters of training. The counterexample P12: the direct Trainer Warmup4 refuses, but the factory IncrementalTrainingSession already sets Warmup0; a defect of one call does not prove a failure of the whole route. After a lesson check the preservation of the selected model and the immutability of foreign models; a hash without a full snapshot is not a restore.

Applicability: FIX-WT. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements by [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification by the new audit of 27 October: FIX-WT

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** ROUTE by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**K — ownership of the admitted state and restoration.** Show which object stores the admitted parameters, examples, configuration or cache key; the interface IReadOnlyList by itself does not prove immutability. The control after the creation/admission: a change of the original caller-owned array or of an external representation does not change the captured record unnoticed. A lawful update/change of the model identity causes the provided update or invalidation of the cache, and not a prohibition of training. If the reader is saved/restored, compare the behaviour of the ordinary consumer by the saved data and settings: a reconstruction with the default is not an equivalent restore of the opt-in mode. The error from KDP: the catalogue was checked and then changed through the returned array; the schema did not contain the catalogue. For this card check its own carrier, do not add a foreign KNN mechanism for the sake of the test. If there is no mutable carrier/saving, mark this explicitly in the evidence and do not invent a superfluous runtime.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**A label is not equal to an admitted route, 27 October 2026.** In the existing six-row scorer a wrong TargetUnitId with a correct RouteKind and a refusal of DecisionStatus with a correct top label must be separate erroneous outputs; check this on copies of decisions already saved, without new Route/Train. A success for a positive request requires Selected + correct route/target; a correct refusal of a negative request is counted separately. The threshold gate0.95 is not lowered to 4/6, and the last metric ExportAccuracy is not transferred into a fresh trained state as a new result. The addition of two training classes does not by itself give an exception from P1-L and does not hide the Q6/negative-control regression. The native 4 lessons × 18 epochs and the assigned restore/readouts remain as before.

**A clarification of 23 October 2026:** [the balanced WM02](../../../../experiments-v2/RP01-MICRO/WM02/results-01/report.md) is not a positive continuation of this taxonomy factor. It changed the margin/update policy with the same set: correct selected5/8 in both arms, wrong-selected0→2, abstain3→1. Therefore this plan does not get a new margin threshold, an additional balanced fit or a permission to count a smaller number of refusals as an improvement of the route. Its former positive WT factor is kept separately. The topic of the training set is orchestration; an input about translation or Wiki does not make this row a lesson of translation/writing of documentation. Do not mix the composition of TRAIN and EXAM and do not change it to get a more beautiful number. The limitation is also reflected in [20-E2E](20-prompt-domain-e2e.md) and [56](56-measured-delta-and-existing-coverage.md).

ID: **FIX-WT**.

Status: **the plan of a candidate**, documents only. The ground is the completed `WIKI-TAXONOMY-01` (WT01), and not the hypothesis `WIKI-MARGIN-01`. The decision about the introduction is taken by Luba separately. This document adds the places of the transfer, the compatibility, the rebuilding of the tests and the link with the user route; the description of the experiment itself is already in the [registry of candidates](../required-changes.md) and is not replaced again. The order is the [common registry](01-registry.md); the common cycle of execution is the [contract of the tests](03-test-and-execution-contract.md).

## 1. What improved and where the proof ends

The topic of the training is **orchestration**, profile D07; the concrete task is to choose the type of a Wiki request. The recipient is `ProjectWikiRequestRoutingTrainableModel`, the state is the token weights and the biases of a linear classifier. Both arms have the same four lessons, six held-out requests, 18 epochs and rate 0.14. A had 15 outputs, B had 17.

| Metric | A after training | B after training | Conclusion |
|---|---:|---:|---|
| Correctly chosen route **and** target unit | 2/6 | 4/6 | A measured improvement |
| Wrongly chosen routes | 4/6 | 1/6 | A measured improvement |
| Deferred decisions | 0/6 | 1/6 | A separate outcome; not a correct answer |
| New classes: correct answers | 0/4 | 3/4 | The benefit of the extension of the label space |
| Old positive control | 1/1 | 1/1 | Retained |
| Negative request for a translation | 1/1 | 0/1 | **A regression of B** |
| Parameters / size of the snapshot | 570 / 9 224 bytes | 935 / 14 885 bytes | The price of the change |
| Real updates | 3 | 7 | The budget of presentations is the same; the work done is different |

In both initial states there are 0/6 correctly chosen routes, then a nonzero result: this is not the forbidden 0→0. Any measured improvement of a useful metric counts as a success by this metric and topic; a growth of the common accuracy is not a universal mandatory condition. The other metrics and the regressions are shown next to it.

Primary sources: [A/report.json](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/WT01/results/A/report.json), [B/report.json](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/WT01/results/B/report.json), [the exact TRAIN/EXAM](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/WT01/results/A/fixture.json), [the report with the limits](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/WT01/results/report.md). The run itself declares the original core `62bcc8f2368840e22d2ea98ef16d9bd526ad9a39`; the up-to-date source checked here is `4f35cb71b3db482bfe7ebe611c652c78d89d5db1`. These identities must not be merged.

WT called `RouteForEvaluation`, not the product `Route`; `publishAllowed=false` in both arms. It did not check the loading of old snapshots, the external assistant, the execution of the target unit and the choice of any arbitrary domain. The success 4/6 **does not permit** assigning a successful held-out gate.

## 2. The concrete transfer into the code

In [ProjectWikiRequestRoutingTrainableModel.cs:25–42,58–92,200–220,295–299,384–388](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs#L25) two labels are absent today; `LabelIndex` sends an unknown value to the last index, and the reader does not have two branches.

| Place | Planned change | Why it takes part in the training |
|---|---|---|
| `Labels` | Keep the first 15 labels and their positions; add `SystemBoundaryMapperTraining`, then `CrossStackBusinessFlowGraphTraining` | A lesson must update its own coordinate and not the negative class |
| `LabelIndex` | For an unknown label find the **explicit** index of `NotProjectWiki`; do not use `Labels.Length-1` | After the extension the last coordinate is no longer the negative one |
| `DecideOrDefer` | Decode both new labels into `system-boundary-mapper-unit` and `cross-stack-business-flow-graph-unit` with those required inputs that are already set for the corresponding branches of the static router | The trained coordinate becomes available to the consumer |
| `FromSnapshot/NormalizeVector` | Check the identity of the list of labels. For the exact old list of 15 names keep 15 coordinates and add two zero ones; for the exact new list accept 17. An unknown order, duplicates, mismatched lengths are an explicit error of the loading | Otherwise the reading transfers the learned meaning into another coordinate |
| `ToSnapshot` | Write the actual order of the names and its version of compatibility; do not improve the evaluation of quality at the migration | A new size is not new training |

The migration is a necessary part of the WT transfer, **not an additional experimental gain**. The policy that is chosen is to preserve the **named coordinates**, and not a promise of the former readout: the addition of even zero outputs can change argmax, top-2 and margin if the former scores are negative. Therefore the migrated 17-dimensional snapshot gets `GatePassed=false`; the old gate data are kept only as historical evidence, not as a current admission. Before the product `Route` a real repeated evaluation of all 17 classes by the current contract is required. The original 15-dimensional file is not rewritten. Do not introduce a hidden mask of the two new classes that would change the method of WT.

The change of `Train` to a margin update **is not included** here: WM01 changed a different factor and so far is equal to the constant answer 2/4. Do not unite WT and WM into one "successful patch".

## 3. The data and the saved start

The source of the set is the only WT `A/fixture.json`; the control SHA256 from raw: `b1c03bee21330c79c0c8dc8b04f7f7250e313f0ce119f36830feda76d26e0850`. T1/T2 are new types; T3 is tracing; T4 is a negative request. These are four classes/controls of one topic of choosing a route, and not a training of translation together with Wiki.

The future test files: `Tests/Fixtures/ExperimentFixes/v1/WT01/fixture.json`, `legacy-15-snapshot.json`, `candidate-17-snapshot.json`, `provenance.json`. The author of the introduction transfers **copies**, does not change the original results. The historical `A/after-snapshot.json` and `B/after-snapshot.json` already exist; they serve the restoration and the check of the readout in the corresponding label space. For a check of `Train` itself a small training is admissible and necessary: 4 rows × 18 epochs, a fixed order, without a search of seed/epochs until PASS. For several readout/restore tests the common result is trained once; every test gets an independent copy of the state. The new report and the resources are `artifacts/fbe/FIX-WT/attempt-0001/`; the test logs are its subfolder `tests/`, the measurements of the costs are `resources/`.

The fixtures do not get `GatePassed=true` by hand. The historical B has no product admission: the real `Route` must defer the decision. The diagnostic reader is used only in an explicitly named reproduction test; it is not substituted into the product adapter.

## 4. The tests by the method of the experiment and the rebuilding of the existing ones

Below are the **planned** tests, now they are not created and were not launched. The new file is `Tests/ExperimentBasedWikiRoutingTests.cs`.

| Test | Content and the outcome that is checked |
|---|---|
| Binding of a training label to its coordinate (with a separate decision about the transfer) | After one lesson with a known new label check to which coordinate the update is delivered. For a known coordinate check that the name of the route and the identifier of the recipient match at the decoding. The score 4/6 and the answers Q1–Q6 remain measurements of WT01. |
| `WT01_UnknownLabelStillMapsToNotProjectWiki` | An update of an unknown label does not touch the new last coordinate |
| `WT01_LegacySnapshotPreservesNamedCoordinates` | A real old snapshot, 15→17; all the former named coordinates are kept, the new ones are zero; measure the readout anew, do not assume the former equality of the answers |
| `WT01_MigratedSnapshotRequiresRequalification` | Add a control with negative former scores: the new zeros are able to change top-2; the current gate is closed and `Route` does not execute the target until a real repeated evaluation |
| `WT01_RestorePreservesLearnedReadout` | Save/load the candidate in a new instance; the route, target, status match item by item; there is no training at the load |
| `WT01_InvalidLabelOrderIsRejected` | A distorted order of labels is not accepted by a positional truncation/padding |
| `WT01_MeasuredCandidateCannotBypassRuntimeGate` | The historical B through the real `Route/ProjectWikiRequestRoutingUnit` gives a deferred decision, the target training runner is not called |

The existing tests in [ProjectWikiDomainTests.cs:1206–1400,2509–2525](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/Tests/ProjectWikiDomainTests.cs#L1206):

- `ProjectWikiRequestRoutingTrainableModel_ZeroMarginReturnsNeedsSecondPass` and `ProjectWikiRequestRoutingUnit_EqualScoreEvidenceDoesNotStartTargetRunnerOrPublishManifest`: the helper `CreateEqualScoreRequestRoutingSnapshot` now creates 15 equal coordinates. For the **new** format take the size from `snapshot.Labels.Length`; leave a separate old snapshot exactly 15-dimensional for the migration test. Do not change the expected status to Selected.
- `ProjectWikiRequestRoutingTrainableModel_UntrainedModelDoesNotEmitHighConfidenceRoute`: keep the honest refusal of an empty model.
- `ProjectWikiRequestRoutingTrainingRunner_MeasuresHeldOutRouteMetrics`: keep the threshold and the negative controls; do not lower 0.95 to 4/6 if the new classifier does not reach the product gate.
- `ProjectWikiRequestRoutingTrainingPipeline_RunsBatchGateAndPublishesManifest`: check the gate and the actual publication separately; the name of the test is not a proof of the publication.

**There is no fresh log of a failure of these tests in this work.** These are addresses of contracts that are expected to be affected, not a statement about runtime failures that were found. If a test fails because of a broken metric/set/compatibility, mend the cause by the log and do not weaken the assert. The native runner now counts only the equality of the label ([TrainingRunner.cs:39–50](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainingRunner.cs#L39)); the new experimental test must reproduce the more exact metric of WT: `Selected && correct route && correct target`. If this scorer is transferred into the product evaluation, this is an addressed part of the compatibility of the measurement with WT, and not an independent claim of an improvement.

## 5. The order of execution after the plan is accepted

1. Pin the fixture and the historical snapshots; prepare the checks of the training and of the migration.
2. Transfer the three measured changes Labels/LabelIndex/decoder and the addressed compatibility of the snapshot.
3. Check the native `Train`, the readout and the restoration; record the real deltas and the Q6 regression.
4. Execute the [E2E plan](20-prompt-domain-e2e.md); the product dispatch remains closed for a snapshot whose gate did not pass. The experimental success is kept independently of this boundary.

The future commands from the root `C:/Projects/llm_mvp_core`:

```powershell
dotnet test .\Tests\LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~ExperimentBasedWikiRoutingTests" --logger "trx;LogFileName=wt01.trx" --results-directory .\artifacts\fbe\FIX-WT\attempt-0001\tests\learning
dotnet test .\Tests\LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~ProjectWikiRequestRouting" --logger "trx;LogFileName=wiki-routing-impact.trx" --results-directory .\artifacts\fbe\FIX-WT\attempt-0001\tests\regression
```

The first filter will become executable after the named file is created. The full suite is not launched for the sake of an unready experiment. Until the code is changed, all the commands above are a description of a future check.

## 6. The short contract of the executor

The executor uses its current default model without an override; the Student here is a native linear classifier, not the model of the assistant. Skills: `docs/skills/intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `human-communication-GLOSSARY.md`. The report in Russian: cause → trainable state → before/after item by item → gain/regressions → restoration → decision on the candidate. When new DPO are created, an external open Chinese model generates the pairs; CODEX with `astra 6 ultracode` performs the role of the choice and of the evaluation of quality. In WT these roles historically were not executed: do not ascribe them to its report.

STOP/NEXT immediately stops the actions of the previous card: it is forbidden to finish writing its report, tests, commit or cleanup. A short message about a state that is already confirmed does not permit new actions on the old card. At NEXT take the exact new ID from the registry; at STOP launch nothing more. The full roles of the skills, the waiting and the Russian template of the report are set in the [common contract](03-test-and-execution-contract.md). A live process handle is waited for with the regular wait in the same turn until exit/deadline; an absence of new lines is not equal to a completion and does not permit a repetition. Do not delete old experiments and results.

## 7. WM02: a qualified negative control and the limit of the margin hypothesis

[WM02 report](../../../../experiments-v2/RP01-MICRO/WM02/results-01/report.md), [comparison](../../../../experiments-v2/RP01-MICRO/WM02/results-01/comparison.json), [A snapshot](../../../../experiments-v2/RP01-MICRO/WM02/results-01/A/after-snapshot.json) and [fixture](../../../../experiments-v2/RP01-MICRO/WM02/results-01/A/fixture.json) refer to the balanced 8-lesson/4-class learner. A and B acquired correct selected0→5/8 with constant2/8. But the margin of B gave wrong selected0→2, raw-label7/8→5/8, updates4→16, allocated385184→395648 and Train3.997→5.282ms. Fewer defer3→1 at the price of two erroneous dispatches does not count as a useful improvement of this task. A new margin FIX is not created.

This supplements the existing taxonomy/migration/gate test, does not change the WT TRAIN/EXAM and does not mix the sets in the comparison. Q7 `Translate a short greeting into Russian.` and Q8 `Plan a weekend trip to the sea.` are negative classes of the **internal Wiki router**, the topic of its training is orchestration. Translation remains a supported subject recipient of the outer E2E; Q7 must not be called an unknown external domain.

In `Tests/ExperimentBasedWikiRoutingTests.cs` add the Fact `WM02_LearnedLegacySnapshotPreservesDeferral` in the namespace `LlmFromScratch.Tests` (the full FQN is `LlmFromScratch.Tests.ExperimentBasedWikiRoutingTests.WM02_LearnedLegacySnapshotPreservesDeferral`): load once the assigned A snapshot from the copied fixture `Tests/Fixtures/ExperimentFixes/v1/WM02/A-after.snapshot.json` with the pinned source hash/15label names; apply the **native** migration WT15→17, keeping the named coordinates and the false gate. Then exactly two public `ProjectWikiRequestRoutingTrainableModel.Route` for Q7/Q8. Both results are not Selected, the training target is not called. For Q7/Q8 the historical margins0.019368/0.017816 are below the native threshold 0.02: `DecideOrDefer` rejects them **before** the check of the held-out gate. Therefore this Fact checks the negative deferral/migration control and does not prove the execution of the false-evaluation-gate branch; by itself it will not detect a removal of this branch. The coverage of that branch remains with the existing WT01_MigratedSnapshotRequiresRequalification and WT01_MeasuredCandidateCannotBypassRuntimeGate with an assigned input that reaches the gate. An internal evaluation bypass is not admitted here. An equality of all the old 15-class readouts after the addition of two zeros is not assumed.

Add this Fact to the future selected WT capture/filter once after the implementation of the migration; the additional expense is **2public Route,0Train,0model neural Forward,0target calls**. The output is `artifacts/fbe/FIX-WT/attempt-0001/tests/wm02-deferral`, the readonly source snapshot is kept. Do not repeat the 18 epochs of WM02 and do not assert that this deferral test proved a positive production dispatch or checked the evaluation-gate branch. The default model, the Russian report, the skills and the immediate STOP/NEXT from §6 apply without a new choice by the executor.
