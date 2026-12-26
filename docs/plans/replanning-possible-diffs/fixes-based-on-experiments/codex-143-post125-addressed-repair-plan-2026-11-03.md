# Addressed repair after the audit of transfers and experiments P118–P125

<!-- TRANSFER-CONSUMER-CONTRACTS-20261117:START -->
<a id="actual-polarity-answer-20261117"></a>
## 115: the actual answer is corrected; the executed wirings 115/121 are kept

**Accepted in the published [e5fa8ff](https://github.com/lubochka/llm_mvp_core/commit/e5fa8ff56d69599e283e3d71702d05b6effebaed).** The real `PolaritySequenceOwner.PredictContinuation` calls `BuildContinuationAnswer`: the support is taken from a concrete lawful pair, the boundary does not become learned, expected is chosen by the positive frequency and the smaller ID of the same vocabulary. Raw is not replaced by expected; the match with expected and the support of the pair are returned separately. The historical literal gold stays as it was.

[The final saved TRX 13/13](../../../../artifacts/fbe/FIX-115-ACTUAL-ANSWER/attempt-0001/tests/final-green-after-review-repair.trx); 8/8 and 11/11 are intermediate versions. Repeating this repair, A/B/PPL, the former FrozenSet not/no or the public facade/direct Bigram is not needed.

**The addressed filter, if precisely the projection changes later:** `FullyQualifiedName~PolaritySequenceFacadeTransferTests.TheAnswerProjection_`. In the current source these are seven existing pure methods, without Train/Predict/Evaluate. This is a selection of the former checks for a future edit, not an order to run them now. The full class contains five owner Train calls per run and does not inherit the zero budget of the tables. The [last journal](../../../../artifacts/fbe/FIX-115-ACTUAL-ANSWER/attempt-0001/mutation-ledger.md) describes 10 runs. After the correction ab7eb86 the numbers of the whole attempt are upper estimates: ≤50 Train, ≤120 facade reads, ≤90 model calls, 0 Evaluate, ≤86 projection calls. Four red runs could have stopped individual cases earlier. An exact green run of the full class separately gives 5/12/9/0/10; do not declare its count the actual total of all attempts. These are calls of the counting memory, not optimizer updates; do not rewrite the old logs and do not repeat them for the sake of the counter.

**121 is closed in the assigned scope.** The saved 5 new + 8 former cases confirm the chosen delivery, with Score/Passed/Defects unchanged. The memory is in-process: the current `DesignConversionGeometryCriticMemory` reads the exact key of the learned feature and answers Unknown when there is no record; the original P123 used `KnnLogicalUnit`. What is accepted is the delivery of a familiar difference, not a transfer of a saved KNN index or a distance-based generalisation. Checkpoint/new families/units of arbitrary candidates/a live host are not proven. The [scientific card P123](../experimets/cards/P123-design-conversion-critic-evidence.md#current-executor-task) is synchronised with this scope; its old plan does not assign the four lessons again. The eight former direct-Flow tests are not native evidence of the new no-weight machine branch: its source review is separate. The current audit does not assign an additional run of this branch.

**The price of acceptance is not equal to the price of the main scenario.** The full class 115 creates 5 trained owners; the new class 121 creates 5 memories×4 Learn and 4 high-level training preparations of unrelated weights, not 4 optimizer steps. For later checks of the branch use the existing `ImportForeignLearnedWeights`/a compatible state, do not repeat the training of the unrelated model. The logs already made are kept. [Evidence and limits](https://github.com/lubochka/xiigen-planning/tree/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-consumer-contracts).

After concept11 and actual-answer115 were closed, the pointer to the next work was updated to the [existing small remainder Q12/74](01-registry.md#executor-next). All 124 IDs and the order of rows are as before. [Check](https://github.com/lubochka/xiigen-planning/tree/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-audit-execution-boundaries/02-verified-transfers-and-execution-cost.ru.md).
<!-- TRANSFER-CONSUMER-CONTRACTS-20261117:END -->

<!-- TRANSFER-AUDIT-20261117:START -->
<a id="audit-20261116-next"></a>
<a id="audit-20261117-next"></a>
## The historical contract of the wirings 115 and 121 — the executed parts are named above

**115 / P120.** Do not repeat the ready opt-in tokenizer. The proposed new `SemanticCompilerFacade.TrainPolaritySequences` / `PredictPolarityContinuation` make the transfer available through the existing compiler API. One polarity owner keeps the vocabulary, the file-local support and a direct `BigramModelV2`; the first method gets separate C# files and performs one common Train, the second reads the same memory and vocabulary. A repeated Train on each file clears the old counts. Do not remove not/no when preparing the query. The common `NgramPredictor` on the saved small stream chooses the unigram: average 1 at threshold 3. Do not grow the set for the sake of switching and do not change the AST-kind GrammarMaskFilter, NormalizeSource/Compile or E15. This is an opt-in API of the compiler, not a claim about the full application. **Four former files / at most one fit / three reads:** not→empty, no→items, save→file. Keep the historical gold item and the derived36Predict at cap20; do not repeat A/B/PPL. [Source and plan](audits/2026-11-17/ordinary-transfer-continuation/01-findings-and-minimal-repair-plan.md#p120).

**Clarification of the acceptance of 17 November — the issued word is checked.** In the original P120 `AnswerSupported` means only the presence of at least one transition at the prefix (`Program.Ask`, 603–607), not the admissibility of the actual next word. On the same three assigned readings compare the pair `prefix → RawModelAnswer` with the expected file-local transition; keep separately the literal match and the match with the stream. One supported=true does not close the transfer. The former B really gives stream truth 4/4 and literal 3/4; do not change the original item/items. This is a clarification of the comparison of the already obtained outputs: there are no additional Predict, Evaluate, fit or A/B.

**Addition of 17 November, core 77c8495 — a fixed preparation must keep the ownership.** `SemanticTokenizerPipeline.PolarityKeepWords` publishes a HashSet through IReadOnlySet; an external cast to a mutable collection may remove not/no, and the next `AstTokenizer.TokenizeForPolaritySensitiveTraining` reads the changed set. This is a statically established boundary of the public API, not a measured deterioration of the past model. Keep exactly not/no and OrdinalIgnoreCase in a structurally immutable instance. Do not change the common Stopwords, the user keepWords and the former tokenizer inputs. Extend the existing targeted check of the set; fit/Predict/A/B/PPL are not needed for this. The connection of the direct Bigram and the former three readings remain a separate already assigned remainder of 115.

In this documentation edit the scientific ground is synchronized with the valid COMPONENT-INTERFACES. In a small repair align the comments AstTokenizer:43–46, Pipeline:138–144 and StopwordPolarityExceptionTests:21–33. The PPL of different vocabs/streams does not prove a 24.27% regression of one quality; the opt-in is kept for the sake of compatibility. Do not rewrite the old raw and commit messages. [The detailed analysis](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-audit-state-consumption/04-polarity-preparation.ru.md).

**121 / P123.** The DTO/Flow/scaffold diagnostics are accepted. Fill `SceneGeometry` in `EvaluateAsync` and `ApplyDpoPolicyRuntimePairAsync`; use the common TRAIN/query encoder with the original units, roles and Z. Deliver the trained critic into the **machine snapshot factory and the chosen wrapper**: even improver-only weights now create another Flow and bypass the injected critic. The following path is chosen: ready `DesignConversionMachine` → `CreateBrowserBackedMachineLocalDefault` → `Service.EvaluateAsync`; the service is created after the ready memory is installed, because it captures the orchestrator once. **Four former lessons / one fit / two reads e1/e3**. Reuse a ready fixture with unrelated learned weights for this same observation if it really exists; otherwise name honestly the branch that was taken. A new fit of weights for its sake is not assigned. [Source and plan](audits/2026-11-17/ordinary-transfer-continuation/01-findings-and-minimal-repair-plan.md#p123).

**The completion criterion of both wirings, 17 November.** In the report, name the real call of the proposed API and the actual branch of the reader. For 115 this is the direct Bigram of the same owner with the vocabulary/support; for 121 the critic of the chosen machine snapshot, captured by the service after the memory was installed. For 115 three assigned reads through the public SemanticCompilerFacade opt-in API are enough; a direct call of the internal Bigram that bypasses this API does not confirm the transfer. Connecting the whole application is not part of this step. For 121 a direct injected Flow in a test or a single piece of diagnostic evidence without a subject answer of Service.EvaluateAsync does not close the chosen machine→service chain. The former three/two reads are used, without additional fits, scenes or model calls. [The lesson of the current Q11](audits/2026-11-17/ordinary-transfer-continuation/04-current-transfer-acceptance-and-repair-queue.md#q11-c1).

`03-trained-states.json` is a description, not a native checkpoint. This small step accepts a ready machine in memory; geometry restore is not claimed and a new persistence subsystem is not part of the mandatory scope. The other sections of the multi-task document keep their owners; the queue is taken from the registry.
<!-- TRANSFER-AUDIT-20261117:END -->

### P121 and rows 116, 119, 120. Who has the right to change the trainable parameters

**Good example.** For two owners of the same live parameters, reconcile the permission for joint change when the second one joins. The admission check is performed before the model changes. On a repeated access of an already known owner to the same set, the registered permission applies. On the ordinary path without LoRA only the parameters with `RequiresGrad` are counted. [Selection of parameters in DPO](../../../../11.DPO/DpoTrainer.cs) · [Ledger of owners](../../../../11.DPO/DpoMutationOwnerLedger.cs) · [Checks of repeated access](../../../../Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs).

**Bad example.** Taking the coinciding result 2/4 and the identical content of the changed object for a delivery to the right owner. In P121 the change in A went to alpha, in B to beta. The address of the change is checked separately. The identifier of a live object from the current process must not be used to compare owners after a restart. [Binding to the parameter object](../../../../11.DPO/DpoLiveParameterHandles.cs) · [Measurement of the address in P121](../../../../experiments-v2/RP01-MICRO/P12101/results/attempt-0001/report.md).

### 121. What the geometry changed at the recipient

<a id="geometry-transfer-boundary"></a>
**Reconciliation of 15 November: the diagnostic part is already transferred; do not run P123 again.** The commit `ea5b36ce058` added the field and the reading of geometry in the evidence. It did not connect the experimental KNN memory to the product decision. In the saved `three-week-selected.trx` of 15 November there is one Passed of this family — `Geometry_DoesNotMoveScoreOrPassedOrDefects`. This is a check that the aggregator is unchanged, not eight newly checked cases and not an improvement of training. The present author of the card did not run the tests.

**What came out for the memory.** In the saved rows of P123, attempt 2: A — 2/4, B — 4/4, a gain of 2 answers, or 50 percentage points. e1/e2 were acquired, e3/e4 retained; both sides read one trained S0. C with inverted lessons gives the opposite answers 4/4. This is a useful result of delivering the input to the trained recipient. It does not prove recognition of new layouts. The time of the four reads A/B is 0.4807/0.4521 ms; such a short observation does not establish an acceleration. The resources of the product connection are not measured.

**The remainder must not be hidden behind the word «geometry».** In `P12301/Program.cs::FeatureText`, `dx/dy` in the original coordinates, ratios of sizes and the layer difference `zd` are used. In `DesignConversionRelativeGeometry`, fractions of the canvas and the element ID, without the layer and the role button/overlay. For example, a shift of 10 in a canvas of 1000 becomes 0.01: the former memory will get a different text. The joint shift of coordinates in P123 does not prove independence from scale. Before the connection the author specifies one common projection TRAIN/query, the units of measurement, the roles and the source of the layer, and does not restore them from `VisualDefect` or from the expected answer.

**Two delivery addresses.** `DesignConversionInternalService.EvaluateAsync` builds the flow input without SceneGeometry; `ApplyDpoPolicyRuntimePairAsync` builds it again, also without this field. `DesignConversionRoutingFlow.RunAsync` then passes the existing field correctly. `DesignConversionMachine.BuildCriticRuntimeFeatures` has only source_kind left. These are concrete unclosed places of the future connection, not a reason to repeat the accepted DTO edit. An isolated call of the Flow in a test does not check these two service inputs.

**The boundary of the ordinary service, checked on 16 November.** FLOW-47 registers the new DesignConversionMachine, the local PNG comparison and the coordinator without the training LocalArtifactDb. In core there are a separate DPO/LoRA bridge and an API factory from an accepted model; they are not connected automatically by this registration. Row 121 needs a named geometric recipient and the ordinary input, not a restoration of the whole server chain at once. Do not close it with diagnostics, but also do not add the full integration of the database/teachers/publication to it. [Code and limits of the other requirements](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/audit logs/codex-2026-11-16-html-css-learning-and-consumer.md>).

**Clarification of 17 November — the machine composition and the moment of creation.** In `DesignConversionMachine.CreateRuntimeRoutingFlowSnapshot` the passed Flow is kept only without critic/improver weights and a policy scorer. For the chosen small step, connect the same geometry memory to the machine Flow being created, keeping the existing application of local weights/policy. The machine service captures the orchestrator at creation, therefore create it after the ready memory is installed. The two reads are performed through `CreateBrowserBackedMachineLocalDefault(...).Service.EvaluateAsync`, not through the direct Flow overload. In the receipt, name the actual snapshot branch and the state; do not ascribe a learned-weight or restored branch to a path that was not taken. [Exact methods](audits/2026-11-17/ordinary-transfer-continuation/01-findings-and-minimal-repair-plan.md#p123).

**The minimal check by assignment.** For the already accepted diagnostics do not add training: the check of the field delivery and the guard check of the former verdict are kept. For a separately assigned connection of KNN take the former four lessons t1–t4 from the passport of P123 and two familiar cases e1/e3; show the real answer of the recipient, its state and the result of the ordinary call. `03-trained-states.json` contains a description and fingerprints, not an importable memory: do not declare it a restored checkpoint. If there is no compatible state, the author assigns in advance one Train of four lessons and two reads; this is a small check of the transfer, without repeating A/B/C. New families are needed for a conclusion about generalisation, not as a mandatory repetition of the proof of delivery.

**Good:** «the field is delivered; the memory on a familiar overlap returned Block; the quality on new layouts was not measured». **Bad:** «eight warning checks proved training», «the old helper reproduces the real red run» or «let us forbid any transfer until we repeat the big experiment». Strict comparison is allowed for the adapter input and the promised reading of the record. Free HTML/CSS is evaluated by the subject result, without equality of text, logits or all bits of the state.

The order is taken only from the [registry](01-registry.md#executor-next). This analysis does not assign row 121 before others and does not implement a new critic. Text sets prepared by the Chinese model do not replace the scenes of P123; artificial additions belong to a separate simulation folder. [Detailed sources and the remaining coverage](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/audit logs/2026-11-15-html-css-geometry-boundary.md>).

In P123 one S0 with fake geometry gave four Pass. With the relative rectangles passed, the decisions became Block, Block, Pass, Pass. For the product critic, the test explicitly requires that Score, Passed and Defects are kept when geometry is added. **Good example.** For a transfer of a feature, show the original rectangle and the field read at the critic. For a claim about a change of a decision, name the exact caller and the already saved decision. **Bad example.** Transferring 4/4 from the experimental bridge to the current Score of the product, or making these four labels a test of its overall accuracy. [Three arms of the experiment](../../../../experiments-v2/RP01-MICRO/P12301/results/attempt-0002/07-arm-summaries.json) · [What the product test claims](../../../../Tests/ExperimentFixes/VisualCriticSeesSceneGeometryTests.cs).

All e1–e4 were obtained from t1–t4 by a common shift (+200, +300). In 12 raw records the relative features matched the training ones. For example, for e1 the block is right: with the stub, A's memory read t3 and answered Pass; with the geometry passed, B read t1 and answered Block. In the control memory C the input also matched t1, but it had the inverted label and the answer Pass. The exact expectation for the current product test is the rectangle field in the evidence and a separate reason for a non-numeric coordinate. The independent evaluation of held-out layouts and the 95% threshold foreseen in the sent DESIGN-ACTIONS-01 belong to a full check of the product. Neither the browser nor these held-out layouts were used in P123. [Raw rows](../../../../experiments-v2/RP01-MICRO/P12301/results/attempt-0002/06-arm-rows.json).

<!-- transfer-entry-reload -->
**Executor entry.** [115](01-registry.md#work-p120-negation), [116](01-registry.md#work-p121-owner), [117](01-registry.md#work-p121-permit), [119](01-registry.md#work-p121-binding), [120](01-registry.md#work-p121-sharing), [121](01-registry.md#work-p123-geometry). The document contains several works. Each row has its own assignment and its own condition of completion. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

**Status of 4 November:** R125-01/Q01 is closed in its assigned scope on the basis of [29/29 and a separate reader](../../../../qa-results/q01-concurrency-2026-11-04-20261104091631764/codex-report.md). Its description below keeps the history and the regression conditions, but not a new order. The other owners of this file are not closed together with it. For the copyable task apply [161](codex-161-postq011-executor-context-repair-2026-11-04.md) and the live registry: Q02 is next, QA checks are allowed in the assigned repair, PRIMARY is not repeated.

## Alignment with the mandatory native acceptance at 5a885d6c

The new edition of the instructions and the [main contract 45 on the scientific claim and native acceptance](../experimets/45-learning-claim-and-native-acceptance-contract-2026-11-03.md) were read. This codex document supplements it with a check of evidence and does not cancel it. **A documentary audit may end with NATIVE_UNRUN. An already permitted implementation/acceptance must end with real discovery, build and execution of the assigned tests on the final source/DLL; UNRUN does not close it.** Before the launch name the affected projects and filters. At a compile/setup/assert failure keep the command, the full log, SHA/DLL, input and expected/actual, pass the exact question to the architect; wait for the original handle. Do not exclude a test/source, do not weaken an assertion, do not replace a new build with an old DLL. The new documentary stage does not itself assign these commands and Train; the former direct authorisation of the user keeps its force. The applicable skills are supplemented with experiment-design/test-integrity/test-failure-triage/bug-to-tests.


Date: 3 November 2026. Ground: [audit 142](codex-142-post125-transfer-and-experiment-audit-2026-11-03.md), core `9d4d79d27f18066ce3a346fac2a5eea156304f62`. Common conditions: [the codex45 addition about evidence](../experimets/codex-45-post125-evidence-consumer-contract-2026-11-03.md). Neither the product nor raw is changed by this document.

## 1. Purpose and order

**The queue stays in [01-registry](01-registry.md#executor-next).** Under a general order to continue the transfers, transfer/Q01, `135-R01-CONCURRENCY`, remains first; next comes the former link «Next». If the user has assigned another concrete ID, that one continues. `R125-01…13` are addresses of repair packages of existing owners, not a new NEXT queue. They do not lift suspensions and do not open a repetition of an accepted part.

The [experiment queue](../experimets/cards/00-execution-index.md#experiment-next) is separate: Q125 is `P25-LEARNED-RESTORE-02`, executed in `P12501`, not the topical card `P125-executor-memory-learning`. On the original slice of this audit Q126 was still expected; this pointer is historical. On c5e71139 Q126–Q128 are already recorded; determine the next unrecorded row and the existing attempt from the live index, do not run on the basis of the old text. The withdrawn product edit «refuse by grammatical mood» does not return; the separate card P131 is not assigned by this plan.

First read the already saved source/raw and correct the checker/interpretation without a model. A late report error does not reset updates to zero and does not permit a repetition. A new native acceptance uses a concrete already assigned stage, the existing harness and its finite budget. If the stage is missing, the author of the task gets a ready input, the expected output and the missing address; the executor does not substitute the old PRIMARY and does not invent the number Train/Execute. Direct permissions of the user issued earlier are kept.

The paths `Pxxx01/…` below refer to `experiments-v2/RP01-MICRO/`; the product paths are given from the root of core.

State separately: the observation of the experiment; the implementation in source; the call of the ordinary consumer; the overall verdict; the native receipt of a concrete build. A read test is `TEST_SOURCE_PRESENT`, not `PASS`; a source corrected after the experiment without execution is `SOURCE_IMPLEMENTED / NATIVE_UNRUN`. Do not rewrite the old raw, gold, cost and passport. Bind a correction of interpretation to the exact original bytes.

| Package | Existing owner | Remainder |
|---|---|---|
| R125-01 | Transfer/Q01, `135-R01-CONCURRENCY`, R117-03; R17 in its acceptance | Candidate bytes, late Evaluate cancel, observed CAS version |
| R125-02 | `T121-OWNER/BINDING`; the boundaries `PERMIT/SHARING` are kept | Trusted recipient, different capabilities, ordinary issuer |
| R125-03 | P115/P117–P124 | Values of the controls and all final statuses |
| R125-04 | P117 | Export of the actual KNN and an independent expectation |
| R125-05 | P118 | Semantic rubric and ordinary payload |
| R125-06 | P120 / qualification `T120-NEGATION` | Nested expense, common metric, named consumer |
| R125-07 | P121 | Serialised state and isolation |
| R125-08 | P122 | Capacity on known roots |
| R125-09 | P123 | Checked oracle and raw→feature provenance |
| R125-10 | P124 | ACCEPTED→REFUSED, label-sensitive conclusion, errata |
| R125-11 | P25/Q125 | Full checkpoint comparer and assembly scope |
| R125-12 | P116 / E43 provenance | Ambiguous composite key |
| R125-13 | Authors of Q126–Q130 | Prevention of repeating the errors within the assigned frames |

<a id="r125-01"></a>
## R125-01. Q01: the paid candidate and the exact refusal event

**Delta b4af9eef70f after the original audit:** the confirmation of the candidate bytes is corrected by a common Utf8BytesOf and by writing the bytes in both writers; the author published a targeted run 36/36 with R17. Keep this part. Below, the BOM cause refers to the former source. The current repair is the observed CAS version, the late cancellation of Evaluate and the assignment of the store on the ordinary path; the existing 36 tests do not close these three remainders. Details: the [receipt in the registry](01-registry.md#q01-byte-acceptance). This is an accounting of the published delta, not a repeated execution of the acceptance by the author of the document.

**Cause / address.** `27.TranslationDomain/TranslationLostCandidateArtifact.cs`: the SHA of `Encoding.UTF8.GetBytes(json)` does not include the BOM, the write with `Encoding.UTF8` includes it. The file may exist, but the confirmation/locator are not returned. In `TranslationMachine.EvaluateAtVersionAsync` a late cancellation after `BeforeMeasuredAccuracyPublishBarrier` does not stop the publication. `TryPublishVersion` loses observed from the CAS, a late `CurrentVersion` may name another winner.

**Edit.** Hash, atomically write and re-read one explicitly defined array of UTF-8 bytes in both writers. Save the losing staged candidate, not the current winner. Propagate the cancellation of the measurement and check it directly before publication. The CAS returns expected/observed of one operation; the message and the artifact use this snapshot. A later current, if needed, is recorded separately.

**Good / bad case.** A lawful publication works; late-conflict returns a readable artifact ref with the SHA of the actual file and a restorable state. An unavailable store gives a named storage error. A cancellation at the last evaluation barrier leaves version/quality/history unchanged. A built from v1, B published v2, A's CAS saw v2, C published v3: observed of artifact A=v2, live=v3.

**Closure.** Reuse `Tests/ExperimentFixes/TranslationLostCandidateArtifactTests.cs` and `TranslationWriterConflictAcceptanceTests.cs`: persistence, restore, storage failure, exactly-once, stale/honest evaluation and late cancellation already have tests. Do not duplicate them; add to the existing boundaries only the missing late-evaluation-cancel and observed-CAS cases. The receipt contains source/assembly, bytes/hash/locator, the refusal code and the winner before/after. A separate process is claimed only with PID/start/load and 0 Train of the reader. The ordinary producer must show the assignment of the store: the read `TatoebaPilotLoopRunner` does not have it; the existence of `UseLostCandidateStore` does not replace wiring.

**Price / limit.** The format and the saved file are checked without training. Native acceptance is the existing addressed scenario with the assigned expense, not the whole PRIMARY. There is no auto-retrain and no silent inclusion of the store into all constructors. Do not narrow the corrected `long` again; do not pass off the old build failure as the state of the new HEAD.

<a id="r125-02"></a>
<a id="project-recipient"></a>
## R125-02. T121: the real recipient and the trusted owner

**Current scope as of 14 November.** 119, 116 and 120 are accepted in the part of live objects, addressing in the ordinary branch and the mutual declaration of co-owners. The setup below describes the former state. The next distinguishing condition for the remainder of 119 is the first operation of a new lease over another owner's model from the same checkpoint, before the lawful operation of this owner. For 120, get the declaration for this very overlay from the product source, check the lawful pair and another recipient of the same data. In each refusal check that the weights and the step are unchanged. Question 117 about the powers of the issuer stays with the owner. [Ledger code](../../../../11.DPO/DpoMutationOwnerLedger.cs) · [Plan and limitations](audits/2026-11-14/repair-plan.md#owner).

**The setup before the corrections 119 → 116 → 120 (13 November).** In P121 the corrected addressing gave 0/1 → 1/1, right answers remained 2/4. First 119: in the [point of issuing the right to train](../../../../14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs) bind the project to the actual owner of the overlay. In [DpoTrainer](../../../../11.DPO/DpoTrainer.cs) before the correction `MutatedWeightsIdentity` used the reference and the names of the bindings. Copies of one state may have the same names and different receiving parameters. For 116, feed one assigned lesson from project A to its own recipient and present the same binding to object B from the same start. Record the update at A and the refusal before the write at B. For 120, separately check lawful joint ownership of the same object with an explicit binding. Row 117 about the right to issue permissions remains a separate decision of the owner. A fingerprint of the whole tensor and repeated training of a family of models to distinguish two objects are not needed here.

**Cause / address.** `11.DPO/DpoTrainer.cs::MutatedWeightsIdentity` binds reference content and keys, but not `Parameter/Value.Data`. Different recipients of one checkpoint have one identity. In `DpoMutationAdmissionCapability` each ledger is separate; two capabilities of different owners never meet in a common ledger. `14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs` calls `Issue(this)` without an owner, bypassing the guard on the ordinary issuing.

**Edit.** The trusted side binds the owner to the permitted recipient before mutation. The live identity/server handle of the actual parameters is separated from the content SHA of the checkpoint. The two-way owner↔recipient ledger is common for the capabilities of this authority. The ordinary issuer passes the assignment; an unknown project gets a named refusal. Lawful sharing stays a separate dependency `T121-SHARING`, not a consequence of the first claim.

**Good / bad case.** A repetition by the same owner on the assigned object passes. Two recipients from identical bytes/reference/keys but different Parameter/Data: substituting the second one under the former owner is refused before mutation. A second capability of another owner on the former object is also refused; its own object passes. Strings `ref-alpha/ref-beta` that are different in advance do not reproduce the defect.

**Different duties of two repetitions — reconciliation with the sent RESEARCH-03.** The present OwnRecipient_PassesTwoHonestTrainingSteps_AndTheWeightsActuallyChange applies ExactTrainingPair() twice and requires two AdamW steps and a change of its own weights. The helper creates identical a/b/cc, the origin DeterministicGenerator, the profile simulation; the callbacks for saving/restoring the RNG are null here. This is a positive control of the owner's repeated admission to its own object. It is not a check of the single use of an accepted pair, of a full rollback or of DPO quality.

**Good example.** Keep this access control, and bind the ban on repeating an accepted lesson to the ordinary journal of the pair: in the existing SameRunRecovery_AlreadyPublishedReplayRejectsBeforeEvaluation the repetition is rejected before evaluation, and no third checkpoint appears. **Bad example.** Declaring two successful Steps proof of applied-once, or forbidding an engineering repetition only because an ordinary accepted lesson must not be repeated. This clarification assigns no new runs and no extension of the panel. [Requirement of the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-RESEARCH-03-dpo-algorithm-conformance.md:28>) · [Owner control](../../../../Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs:527) · [Control of the journal of the accepted pair](../../../../Tests/CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinatorTests.cs:4802).

**Closure.** Extend the existing `DpoMutationOwnerIdentityTests.cs` with real recipients and producer→trainer; keep honest-repeat and the named refusals. On a refusal the tensors, the optimizer step/moments and the RNG are unchanged. Record which ordinary issuer activated the guard. Do not declare first-claim and the assembly name a trusted project binding.

**Price / limit.** Restore the already saved start, do not repeat the research of P121. If the existing test requires a mutation, its calls are part of the assigned budget and are not hidden in the preparation. The order of the registry and the limitations `T121-PERMIT/SHARING` do not change.

<a id="r125-03"></a>
## R125-03. The finalizer accepts values, not names of controls

**Cause / address.** In `P11801/Program.cs` part of the controls are only recorded under a constant VALID. P119 has four working checks, but copy fidelity, initial invariants and budget are outside them; attempt1 combines FAILED_REQUIRED_CHECK with a scientific PASS. P120 has a real mandatory conjunction/exit, but learning validity does not include lineage/budget. P121/P122 have early checks and a budget refusal, but not all controls influence the result. P123/P124 check the presence of a CheckId, not its State. The new finalizers P115/P117 are not confirmed by old raw.

**Edit.** For each host keep its own assigned list of IDs; check the exact keyset, types, values, raw→aggregate, provenance and the full physical expense. One result defines terminal acceptance, exit and the admissibility of learning/hypothesis/closure. «Training happened» stays a separate observation on a refusal. Do not withdraw all experiments with one global flag.

**Good / bad case.** A full honest saved package is accepted. Individually, PASS→FAIL with the former IDs/form, missing/unknown, an empty repaired panel, broken copy parity, a false aggregate and an exceeded budget are refused with an exact reason. A package that originally failed is not a positive base for the control.

**Closure.** A mode of checking saved files without building a model: `ID→source expression→expected→actual→final verdict`. Show the honest package and the minimal deliberate corruption. Old contradictions get a bound correction, not an overwritten raw. For P115/P117 the absence of a new completion receipt remains an unclosed execution of the new finalizer.

**Price / limit.** Saved-only first. Campaigns: P119 — 16 updates/160 presentations; P123 — 4 Train/16 presentations. P117 — 18+5=23 reads and 6+3=9 trainings; P115 — 18+6=24 queries. A separate control column does not reduce the physical total, the cap is not extended retroactively. A native run is needed only for a concrete remaining connection.

<a id="r125-04"></a>
## R125-04. P117: actual KNN instead of the expected journal

**Cause / address.** `P11701/Program.cs` builds `ExpectedKnnWrites`, compares only Count, saves and restores the expected journal. `27.TranslationDomain/TranslationKnnStateAudit.cs` already compares the actual export with an independent expectation, but the host does not call it.

**Edit.** Save the actual signature/source/target, the multiplicity and the significant order of the live store; derive the expectation separately from the assigned lessons. Connect the existing helper and its result to the finalizer. The cold import reads the actual checkpoint, not a gold-derived journal; do not complete the old missing bytes from gold.

**Good / bad case.** The actual export matches the independent expectation and keeps the assigned ordinary answers after the load without Train. At the former count, change source/target, replace a record with a duplicate or permute the significant provenance: the same comparator refuses.

**Closure.** Call-chain `actual store→export→write→read→import→ordinary consumer`, byte hashes and the mandatory helper verdict. Unavailable fields of the former actual state are unobserved. The source helper/unit test does not close the integration of the host.

**Price / limit.** First the source/raw and copied-JSON checks without a model. A new export/reload only as the assigned stage; the old 23/9 do not turn into cap18/6. The absence of a mandatory old field does not permit repeating the training.

<a id="r125-05"></a>
## R125-05. P118: execution, prohibition and semantic order

**Cause / address.** `P11801/src/BlindPlanEvaluator.cs::Evaluate`, after correctly removing the scaffold, accepts the required substrings by position. It accepts the prohibition of both operations and an order that is direct in the text but reversed in meaning.

**Edit.** Keep StripScaffold; an independent rubric separately checks the action, polarity/prohibition and the semantic order. Payload reachability and semantic correctness are different indicators; mode/flow_ref/style_source prove neither the action nor the order. The calibration is part of the common finalizer R125-03.

**Good / bad case.** `Validate payment, then save the ledger.` passes. `Do not validate payment; do not save the ledger.` and `Before you validate payment, save the ledger.` are rejected by the same method. A service header with an unchanged body does not change the semantic verdict.

**Closure.** The rubric version, a recount of the 8 main + 4 corrected saved answers and a comparison with the historical ones without changing gold. Payload Mode2: 0/2→1/2 in each arm, together 0/4→2/4; semantic correctness of the repair A1/2, B0/2. The later changed `42.ProjectWikiDomain/TrainedRouteComposerUnit.cs` requires its own acceptance of the ordinary body; the old raw does not replace it.

**Price / limit.** The rubric and the counterexamples without Train/GeneratePlan. The historical price 4 Train/8 presentations/10 GeneratePlan + 8 renders of the copy is kept. A new product consumer pass is only a separate assigned stage, not a repetition of A/B.

<a id="r125-06"></a>
## R125-06. P120: the full expense and a comparable metric

**Cause / address.** `P12001/Program.cs::RunArm` calls `BigramModelV2.Evaluate`; in `12.SemanticCompiler/Prediction/NgramPredictor.cs` it makes 8+10 Predict calls on top of the 18 explicit ones: 36 at cap20. PP3.8458932055→4.7792259843 was obtained on each arm's own, different training streams (9/11) and vocabularies (6/8). LawfulPairs in the saved state are recomputed from the input, not exported from the live counts.

**Edit.** A counter at the real consumer or a full call-site ledger; external and nested calls are summed. A comparative PP requires a common assigned panel and one system of events/normalisation. For now keep the two PP and the ratio +24.2682968272% as descriptive numbers. Do not replace `item` with `items` for the sake of a new success. A promise of full state requires the actual counts and vocabulary, including the boundaries.

**Good / bad case.** A recount from the saved sequences reproduces PP and 36 Predict; a summary of 18 as the full total is rejected. A next-word substitution at the former count/hash is detected by an actual-vs-independent check. Default compatibility is checked by a pinned old token result, not by two calls of the new function.

**Closure.** Cost receipt, the scope of each metric; keep the 2→4 lawful transitions, literal2/4→3/4 and stream truth2/4→4/4 separately. `AstTokenizer.TokenizeForPolaritySensitiveTraining` is a written opt-in without a confirmed learner caller. The connection is proven by the chain tokens→actual training→state→ordinary answer; a zero delta of the unchanged default does not measure the price of the new learner.

**Price / limit.** Recount and description without a model. A common new panel/consumer will need a separate assignment, not two more fits on this file. Identifier-not/no does not prove support of `!value` or of natural-language negation. Neither the old incomparable PP nor the «zero price» of the isolated API closes the common transfer automatically.

<a id="r125-07"></a>
## R125-07. P121: completeness of the state instead of an empty serialisation

**Cause / address.** In `P12101/results/attempt-0001/before.json` and `after.json` there are 8 fingerprint blocks `{}`. The LFS OID of the weights and the in-process owner verdict do not restore the full post optimizer/RNG.

**Edit.** Named fields, a mandatory schema and a roundtrip before the expensive step. After it: the actual weights, the optimizer step/moments, the RNG, the reference, the owner/recipient of each state. Check values, not only non-emptiness. Owner/unknown/shared/cold-parity controls are part of the finalizer of their own scope; the common product registry is not ascribed to a local experiment.

**Good / bad case.** An honest receipt keeps the fields after the write. An empty object, a lost hash, a swapped owner, a same-content recipient of another owner or an unexpectedly shared mutable array give a refusal. Missing fields are not derived from a boolean `isolation=true`.

**Closure.** The old 8 empty objects are kept with a limit of the conclusion. The addressed effect 0/1→1/1 and 2/4 answers before/after remain. Four cold objects of one process are not called new processes; after the load 2 retention rows of each were reconciled, not the whole panel of 4 rows.

**Price / limit.** The schema/old raw are checked without DPO. Already paid: 2 updates/2 presentations/40 generations/40 scoring-forward. A missing post-state requires a separately assigned acquisition; a JSON error does not permit a repetition of the whole. An improvement of the P122 schema does not correct the historical P121.

<a id="r125-08"></a>
## R125-08. P122: known roots really reach the cap

**Cause / address.** `P12201/Program.cs::MakeEdge/BuildReceipt` checks `r1…r40` on a short shared vocabulary: known roots 0, ActiveB=2 fixed features. The boundary 32 is not reached.

**Edit.** Do not change the training shared vocabulary of 6 roots. For a pure BuildVector control assign a separate map `r1→0,…,r33→32` and roots `r1…r33`: 33 recognised, 32 root places occupied, r32 included, r33 dropped. `BuildRootVocabulary` itself does Take(32): its saturation is checked separately with 33 different normalised roots→32 keys. Keep extracted→recognized→encoded→discarded; OOV separately, DPO/gold unchanged.

**Good / bad case.** Up to 32 known roots the places correspond to the data. A known critical root on either side of the cap has a fate assigned in advance; a slot of another root at the former root list/hash is rejected. 40OOV strings are not counted as filling. Different identities at the same number of non-zero places give the same present VectorSignal: this is a limitation of the consumer.

**Closure.** Known-root/slot information, honest PASS and a concrete deliberate corruption at one checker. Separate the distinction of pairs 1/10→10/10 from the full preservation of significant characters on the left 0/10→9/10. Keep 2→6 roots, 5→9 active places, 1/2→1/2 answers; the growth of L2 is not a gain in a semantic skill.

**Price / limit.** Control without a model; 2 DPO updates/2 presentations/8 generations are not repeated. A new consumer is not assigned.

<a id="r125-09"></a>
## R125-09. P123: the working oracle and the provenance of the geometry

**Cause / address.** In `P12301/Program.cs`, NaN is checked by a separate AllFinite, while the working GoldOf/IntersectionRatio returns Pass. The geometry-provenance control changes the answer; Rescore does not bind raw rectangles and features. A hash of its own for the substituted feature does not correct this.

**Edit.** One checked oracle validates finite/positive sizes before the computation; ordinary and bad rows call it. Two independent branches: actual RawButton/RawOverlay→checked oracle→gold; actual scene + assigned bridge→expected features→comparison with actual features/answer. Gold belongs to the original scene, not to the bridge: A intentionally substitutes canonical t3, B/C pass the actual geometry. The manifest binds the scene and the assigned bridge without redefining gold. Exact geometry bytes/hash are separated from the rounded text. State controls go to the common finalizer R125-03.

**Good / bad case.** The real e1 gives Block. One NaN coordinate gives Invalid/Unknown, not Pass. On a copy of B:e1 change RawOverlayX to 400 at the former ID/count/answer or substitute feature t3 with a recomputed SHA: provenance refuses. A control of only the answer stays separate.

**Closure.** A saved recount of 12 rows and of the qualifications, honest/NaN/raw/feature controls. A2/4, B4/4, C0/4 are kept: all 12 inputs match the training features, a joint shift of coordinates was checked, not new families of scenes. In `44.DesignConversionDomain` the delivery of SceneGeometry into the scaffold critic is written, the learned feature builder still reads source kind; do not ascribe the experimental 4/4 to it.

**Price / limit.** The two attempts already cost 4 Train/16 presentations/32 KNN/4 scaffold. Correct «repetitions 0» by interpretation, not by a third run. The geometry producer/learned consumer remain a separate unclosed dependency.

<a id="r125-10"></a>
## R125-10. P124: a positive aggregate, the label and the right explanation of A

**Cause / address.** `P12401/Program.cs` checks REFUSED→REFUSED: its own fourth mandatory record is still missing. LabelSensitive does not take part in VALID/SUPPORTED. The report calls A untrained/default, although Train gave it two lessons; raw e4hit=r1, KnnLogicalUnit issues the neighbour's Output also below the floor, adding a warning.

**Edit.** A full independent positive package of 4 PASS without self-blocking; the same Aggregate accepts it and refuses after the identity check is removed. C=B influences the admissibility of the learned-consumer conclusion. The finalizer checks State/raw aggregates. The current explanation of A: the trained S0 without the additional feedback; e4 is the answer of the nearest r1.

**Good / bad case.** Honest ACCEPTED, one identity/State deliberate corruption REFUSED. In the original raw B/C differ on e3; on a copy, replace the answers of C with the answers of B at the former ID/count: the label-sensitive conclusion is not accepted. Different hash/count of memory alone are not enough.

**Closure.** A saved-only receipt of the aggregator and errata report/index. Keep the full panel A5/6, B6/6, C5/6; exam 3/4→4/4→3/4; old controls 2/2. The gain of e3 coincides with feedback-f. e4 does not show an additional gain from the new lesson; the overall contribution of the old training is not isolated. Confidence1 on the wrong C:e3 is not quality.

**Price / limit.** The single attempt: 3 Train/8 presentations/18 KNN. A new cold/ablation arm is not assigned; the causal explanation and the meta-check are corrected without a model.

<a id="r125-11"></a>
## R125-11. P25/Q125: the full comparer and a concrete build

**Cause / address.** `P12501/Program.cs::IndependentExpectation` ignores Topic in the exact comparison; phrases are not part of the mandatory refusal, KNN/provenance are not checked. ContainsLesson ignores the source. The old comparator controls call other functions; RESTORE_VERIFIED does not depend on the full parity. The old DLL of 2 November 18:52:01 UTC was run, not the source after the correction of long.

**Edit.** The expectation from 8 lessons and the assigned schema; exact tuples with topic/direction, values, versions, missing/extra, multiplicity and the significant order of provenance. Actual from the checkpoint/fresh state. The same checker in the deliberate corruptions; the mandatory memory/answer/process/cost results define reader/outcome/exit. A transport hash does not prove the completeness of the writer.

**Good / bad case.** The honest checkpoint9750 bytes has the right SHA, 8 exact + 16 phrase + 24 KNN. Separately, a wrong Topic, another entry's target, a removed phrase, a duplicate/missing entry and a permuted significant provenance are refused at the former sizes/IDs. The JSON corruptions are not imported into the product to check the pure comparer.

**Closure.** The comparer version and the saved receipt; 24/24 literal/route/confidence/verdict parity, 0 Train of the reader, PID/start and the assembly identity are part of the concrete promise. The real old restore0/24→19/24→19/24 is kept: writer 17652, reader 18184. Current-source requires a separate addressed build and an assigned restore/consumer stage; the absence of a receipt stays explicitly named.

**Price / limit.** Historically 1 Train/8 lessons/72 passes; recount 0 model calls. There are no negations/questions in TRAIN0/8: the ability for them is not measured. cc01/cc04 with a loss of meaning and confidence0.99 remain observations; all 5 edges are wrong under the former gold. The correction 9d4d79d and the withdrawal of the product refusal by grammatical mood are kept; a new negation experiment is not assigned here.

<a id="r125-12"></a>
## R125-12. E43: the composite identity stays a tuple

**Cause / address.** `35.ExperimentsV2/Experiments/E43PairProvenance.cs::RequireTrustedStreams/StreamKey` glues project/file together with ` :: `. Different `(a :: b,c)` and `(a,b :: c)` wrongly give a duplicate. The area is the multi-project boundary; the ordinary Run with one project is not declared broken.

**Edit and cases.** An ordinal tuple `(ProjectId,FilePath)` for the duplicate guard, a string only for the message. Two different pairs with the separator pass; a real repetition of the tuple is refused. Keep the length encoding of hashes and the within-file construction of pairs.

**Closure / price.** Extend the existing `E43PairProvenanceTests.cs` with a check of the real components; 0 Train/Predict. This is not a new replay experiment and not a measurement of its scientific benefit. Pass the rule on to the cards of dictionary/journal keys, not only SHA.

<a id="r125-13"></a>
## R125-13. Strengthen the future cards within their former frames

The current entry and the copyable prompt get a concrete honest/bad example, one working checker and a physical counter. A reference to the common contract does not replace the address. For a program not yet executed, actual is unknown; a forecast does not become a measurement. These cards are not run by the present document.

| Card / queue | What to confirm in the assigned stage | Unchanged limit |
|---|---|---|
| `SAVED-STATE-PANEL-0407-01`, Q126 | Restored bytes and the real recipient separately; a full honest receipt; a late formatting error does not repeat updates; an LFS pointer is not equal to model bytes. | Programme 38, 14 DPO updates and its limits of reading the result. |
| `KNN-ORDER-PERMUTATION-01`, Q127 | Ordered payload, graph edges/node trace, label-sensitive C and the common finalizer. A trace that is not exposed in regular operation is NOT_EXPOSED. | 3 fit, 30 presentations, 36 Execute, 12 cold, 12 graph, 24 node. |
| `PHRASE-COVERAGE-CAP-01`, Q128 | Known active phrase keys reach the cap; actual checkpoint with multiplicity; the loss of phrase/Topic is detected by the same comparer. | 1 batch, 29 lessons, 64 Flow + 17 composer; the nested expense does not disappear. |
| `HELDOUT-ADMISSION-ATOMICITY-01`, Q129 | Actual state right after the refusal, before restore; keep the staging. Late Evaluate cancel is the acceptance of Q01, not a new factor. | 4 native batches, expected 4 processed lessons, 20 Flow + 2internal Execute; confirm actual. |
| `METHOD-KNN-SCOPED-EXPRESSION-TARGET-01`, Q130 | Expression payload/KindBag at the former ID/count; native Predict k1/k5. Equal answers do not prove the absence of old training. | 4 Train, 32 presentations, 32 Predict; without a new loader/fixtures/an unforeseen trace. |

Pass the recipient requirement on to P105/P111; byte framing to P112/P115/P116; honest ACCEPTED→REFUSED to P56/P114/P117/P123/P124; actual state to P25/P117 and to restoration. This is prevention of the class of error, not a claim of a newly discovered defect of each neighbour.

## 2. What a completed repair must leave

One acceptance record remains with the existing owner:

1. The old defect, source SHA, the exact input and the working part that is kept.
2. The changed methods and the ordinary consumer; a new helper by itself is not enough.
3. Honest accepted, a minimal deliberate corruption of the same schema rejected by the same checker; expected/actual, the common status/exit.
4. The expense of all attempts, including controls/nested calls; the unknown is not turned into 0.
5. Separation of the saved recount and the native receipt of a concrete assembly; what remains NATIVE_UNRUN/unconnected/out of scope.
6. A link from the former registry row and the next ID in the existing order, without a new NEXT from R125.

After a sufficient addressed acceptance comes the next assigned step without additional repetitions. Direct STOP/NEXT are immediate; a commit and a green exit do not replace proof.



