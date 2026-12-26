# A correcting lesson and the address of a transition: an addition on P42/P47

<!-- AUDIT-XFER-17I-FEEDBACK-CONTEXT:START -->
## The actual context and the ownership of an issuance · 18 November, bb3bfd0

Q22 keeps its own issuer/receiver/direction/topic and the accepted check. In the neighbouring Q12 the context is already passed through to writer/replay, and the arrays of the corpus are copied. The remainder is more concrete: the producer confuses an admissible empty input of a new KNN call with an unknown historical one; both public readback ledger give out the inner array. [The minimal correction 74](74-knn-domain-constructor-transfer.md#q12-effective-continuation-20261118) keeps known-empty/unknown and gives out own snapshots. The passing of the effective settings/policy by the adapter is carried out in d7addc6. The next remainder is the regular delivery of the corpus and of the continuation, which in the current test is done by a manual RegisterOwner; the ready adapter does not need to be repeated.

To transfer this lesson to neighbouring cards, keep their own semantics of an absent field and check the public output through which the material gets into the training again. Do not merge the translation memory with the KNN-ledger and do not require a repeat of Q22/P42/P111. In the existing Q12 flow/ledger stub0 native Train; a new corpus and a new crash/concurrency programme are not assigned.
<!-- AUDIT-XFER-17I-FEEDBACK-CONTEXT:END -->


<!-- Q12-POST-TRAIN-ATTEMPT-20261117:START -->
<a id="q12-post-train-attempt-20261117"></a>
## Keep the transferred distinction between an attempt and an application · source 17 November, status 2cb1b31

This card already distinguishes a refusal before the training, a refusal after the training, an unknown outcome and an applied lesson. In Q12 this limited post-Train/replay repair is already published in 2cb1b31; do not assign it again. Keep the principle in [the existing ledger and coordinator 74](74-knn-domain-constructor-transfer.md#q12-post-train-attempt-20261117): the implemented narrow patch returns a terminal non-applied outcome without a repeated training; applied is not substituted by a record of the attempt. An unknown result of the publication stays unknown. Q22 keeps its own owner, receipts and acceptance; this is not an order to replace its owner by the KNN ledger. The evidence of this behaviour relates to the already executed narrow stub set 2cb1b31 with **native Train=0**; a repeat of this set, P42/P111 and a new crash/concurrency campaign are not assigned.
<!-- Q12-POST-TRAIN-ATTEMPT-20261117:END -->

<!-- CORRECTION-REPLAY-SIBLING-20261117:START -->
## Pass the contract of an immutable correction to the neighbouring Q12 · 17 November 2026

This card already requires a refusal at another payload under the former key of the correction. The historical reconciliation of 17 November found a return of a completed receipt without a comparison of the material; in 2cb1b31 the string binding is transferred, a930351 added the context. A repeated introduction is not assigned; keep in Q12 [the concrete contract 74](74-knn-domain-constructor-transfer.md#q12-correction-replay-content-20261117), keeping its own ledger, writer and owner of the training. The presence of a rule in the translation card does not mean that it is carried out in the KNN path; the accepted Q22 and Q12 are not reopened as a whole.

The former exact/conflicting replay stay an accepted limited check; do not launch them anew for the sake of this documentary reconciliation. The new producer/readback observations are in the current 74, **native Train is 0**. The canonical material belongs to the actual issuance and to the type of the answer; an old receipt without a binding gets the explicit message "the content of the former confirmation is unknown", without a substitution of a new payload. A new parallel memory, a repeat of P111/P42 and a programme of concurrent/crash checks are not added to this step.
<!-- CORRECTION-REPLAY-SIBLING-20261117:END -->

<!-- SIX-WEEK-TRANSFER-20261116:START -->
<a id="six-week-issued-answer"></a>
## The next transfer through the common dispatcher: use the saved receipt of the issuance

The direct addressed correction of Q22 is already accepted. Q11 now also keeps its own `direction/topic_domain/state_version` and the evidence of the recipient (`98c4239e4a0c`); the server metadata are protected (`f9444f5ccc15`). The adapter, the writer, the wrapper and the former experiment are not assigned again. [The exact accepted result](audits/2026-11-16/six-week-transfer-continuation/07-current-head-followup.md).

For the subsequent connection of the confirmation build a valid receipt from the actually shown answer and the **TaskInput** delivered to the translator, not from the external prompt of the choice of the topic. Take the version from this issuance, not from a model that changed later; owner/type and the direction keep their named roles, and are not restored from arbitrary task metadata. One familiar translation from a ready state and the building of the receipt are sufficient, **0 Train**. The direct Q22 and its check of the owner are kept; the subsequent confirmation through the common composition stays a separate concrete stage. In the current Q11 the delivery of TaskInput and of the recipient's own data is already implemented; a repeated dispatcher or a reassembly of the answer is not needed.
**A clarification of the product composition, 17 November.** The new way of issuing is connected to the existing owner of the confirmation through a real caller; the transfer must not be finished on a factory that only a test uses. The receipt relates to the shown answer and its owner at the moment of the issuance, not to a similar machine created later. The existing scoped ReferenceEquals contract of the direct handler is not weakened; restore/continuation of another type has its own contract. This clarifies the already assigned one read and the receipt, without new lessons. [The exact boundary](audits/2026-11-17/ordinary-transfer-continuation/04-current-transfer-acceptance-and-repair-queue.md#repair-queue).

> Note of 09.12.2026 (executor): the owner of the translation confirmation got
> its first product caller. Published and read back by the commit
> `fda9f43c5a4` ("ACCEPTED: the translator's answer corrected by a human can now be confirmed from the product"):
> three files, 501 added lines, no deleted ones:
> the entry of the common assistant (`15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs`),
> the file of the checks of the common confirmation receipt
> (`Tests/ExperimentFixes/SharedDispatcherConfirmationReceiptTests.cs`) and
> the interface reference (`docs/COMPONENT-INTERFACES.md`).
>
> **What is closed.** The remainder named in this section, to connect the confirmation to
> the existing owner through a real calling path, and not through a factory
> that only a test uses, is closed. The owner got a public entry
> method `ConfirmShownTranslationAnswerAsync` (the declaration on line 988 of the file of the assistant's
> entry) with five arguments: the translation machine, the opaque issuance identifier,
> the confirmation record, the stable lesson identifier and the cancellation token. The first
> statement of the body is a cancellation guard (lines 1008-1009) with the same refusal code
> `"CANCELLED"` as at the neighbouring entry of this same file (line 697): an already cancelled
> token reaches neither the search for the receipt, nor the comparison of the identity, nor the assembly
> of the pair, nor the delivery. Before this edit the confirmation was called only from six places, and
> all six are in checks; there was not a single product caller.
>
> **Where the content of the lesson is now taken from.** The calling side names the issuance
> by an opaque identifier and does not send authoritative content. The owner itself
> looks for the receipt in its catalogue of issuances (the search by the identifier:
> `15.OrchestratorModel/Logical/TranslationOrdinaryConfirmationApplication.cs:370`),
> then compares the machine by the identity of the instance (in the same place, line 381) and only after
> this assembles the training pair, taking the initial request and the rejected answer from
> the FOUND receipt. This is exactly what is required by the section
> "Authenticity of the receipt and a simultaneous repeat" above in this file: the caller passes opaque
> identifiers, and the owner gets the canonical material from the catalogue and compares it.
>
> **An error in how the task was set, recorded honestly.** At first the architect ordered the opposite:
> NOT to accept the issuance identifier as an argument, but to read the field of the last issuance at the entry
> of the assistant. This contradicted the requirement already recorded in this file about
> opaque identifiers and the canonical material from the catalogue. From the former
> wording of the task came a defect: the entry remembers only the LAST issuance and overwrites it at
> every showing, therefore after the second translation the confirmation of the first answer
> would have assembled a pair from the second receipt. The comparison of the machine by the identity of the instance
> would not have caught this: one and the same translator answers in both runs, and the network
> host holds one entry per process, therefore the instance would have matched. The defect was found by
> an independent review; the task was corrected by the architect, and in the published code
> the identifier stands as an argument of the method.
>
> **What pins this.** Three new checks in the file of the checks of the common receipt:
> `Подтверждение_через_продуктовый_метод_общего_входа_адресовано_названной_выдаче_и_не_учит` (the confirmation through the product method of the common entry is addressed to the named issuance and does not train),
> `Подтверждение_первой_из_двух_выдач_адресовано_её_квитанции_а_не_последней` (the confirmation of the first of two issuances is addressed to its receipt and not to the last one),
> `Пустой_опознаватель_выдачи_отклонён_именованным_отказом_владельца` (an empty issuance identifier is rejected by a named refusal of the owner). The previously
> accepted check
> `SharedDispatcherConfirmationReceipt_FromShownAnswerAndDeliveredTaskInput`
> is not touched. The whole class is 8 of 8 green by distinct names on a forcibly
> rebuilt assembly; zero warnings in the changed code files.
>
> **The sensitivity is proven by a deliberate corruption of the product itself, and not of the test.** An independent
> review returned the reading of the field of the last issuance into the product entry. The check of two
> issuances turned red on line 507: the refusal message did not contain the address of the lesson
> of the FIRST issuance (`executor-ru_en@general`). The check through the product method
> turned red on line 320: with the defect an unfamiliar identifier successfully trained
> instead of a named refusal. The return of the product code is bit for bit, the rebuild is
> forced.
>
> **What this slice does NOT do** is a named limit, and not a reserve for the future.
> An accepted lesson through the new method was not checked: the card requires zero trainings at this
> transition, and the three new checks observe this requirement. A public
> network entry of the confirmation does not exist in the server, therefore as far as a confirmation from
> a real third-party application the path has not been carried through. Simultaneous repeats of one
> identifier were not checked. A live network host was not executed on this path.

<!-- SIX-WEEK-TRANSFER-20261116:END -->

### Q22 after the commit `11868340117`

At the output the handler saves the instance of the machine together with the receipt. At the confirmation it checks `ReferenceEquals` before `DeliverAsync`. A foreign instance of the same version received `ORDINARY_CONFIRMATION_RECEIVER_IS_NOT_THE_ISSUING_MACHINE`. Both versions were preserved. The following confirmation at the owner updated its lesson. With this the requirement on the owner inside the handler is met. [The working handler](../../../../15.OrchestratorModel/Logical/TranslationOrdinaryConfirmationApplication.cs) · [The actual values](../../../../artifacts/fbe/Q22-CORRECTION-DELIVERY/attempt-0003/04-observed-receiver-mismatch.md).

The handler remembers the instance and checks ReferenceEquals before DeliverAsync. On two machines with the same topic and version the substitution was rejected, then the owner receives its lesson. The boundary of the handler is proven. [Analysis of Q22](audits/2026-11-15/sixteen-pass-transfer-audit.md#case-q22).

The corrected e5/e7 are already familiar at the repeated reading. The result at the owner extends to the delivery of the lesson and to the specific row; the user path behind the handler is checked separately. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-INTEGRATION-01-training-into-work-program.md:12>) · [Reconciliation with the documents that were sent](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-q22>).

**Good example.** Confirm the output first at another instance, then at the original one, and read the changed familiar row of the owner. **Bad example.** Take a matching topic and version for the owner, or call e5/e7 a held-out exam.


**Good example.** When the recipient is substituted, learn the refusal code and see that neither machine changed. **Bad example.** Recognise the recipient as the same one by two equal version numbers, or derive the accuracy on new commands from the answer to a presented row. The user call point outside this handler remains the limit of the proof.

### What the answer of the trained unit is checked for · 15 November

**Good example.** Send one confirmation from the output of e5. Get the text again from the ordinary translator and read it in the original topic. In the answer it is exactly the window that Anna did not open. For example, «Анна окно не открыла» (Anna did not open the window) conveys all three parts of the meaning. To check the topic, change only the topic of the same e5. e7 has a different request, and ReadThroughProductAsync always passes the same Topic. Its preserved error confirms the isolation of the neighbouring row inside the topic. A bad example of a check of isolation between topics is to call e7 a request from another topic.

**Bad example.** Check only the presence of «не» (not), the needed TopicId in the DTO or a filled `ChosenOutputJson`. The wrong e5 already contained a negation but had lost the object. «Анна не открыла дверь» (Anna did not open the door) will also pass such a check. Success on the literally corrected request shows the write into the memory of its topic. Transfer to unfamiliar phrases is not required in this card.

**Q22, where the right answer comes from.** A good example is to submit the confirmed «окно» (window) in the delivery test and to read the corrected answer of the translator once. The confirmation must refer to the same original output. A bad example is to take the type `external_answer_adapted_for_dpo` for a check of the meaning. In the call of `ExternalAiResultAdapter.Adapt` with an empty list of constraints and one request, both «Анна не открыла окно» (Anna did not open the window) and «Анна не открыла шкаф» (Anna did not open the cupboard) successfully received this type. This is a control of the preparation stage only, without training. The delivery does not need a new automatic scorer of Russian text. [Two actual results](audits/2026-11-15/evidence/q22-candidate-admission.json).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q22](01-registry.md#work-r34-fb). The check of the owner in the handler is accepted in `11868340117`. The common journal of the KNN session Q12 is connected in `9df7d6da5bd`. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<a id="q22-delivery"></a>
## Q22. Deliver the confirmation from the application to the address of the receipt

**Accepted in `94160131740`.** The receipt pins the topic and the direction. In `ReceiptAddress01` a substitution of the topic is rejected before training, with two addresses in the refusal. In `ReceiptAddress02` one correction of e5 changes the object from the door to the window in the original topic. The same question in the neighbouring topic keeps the former answer. Both tests passed at the weekly reconciliation. [Acceptance code](../../../../Tests/TranslationCorrectiveLearningTests.cs) · [Fresh result](audits/2026-11-15/evidence/weekly-native-readouts.trx).

In `db6a3d13b90` the former delivery tests are also moved to the receipt of the actual output. In the receiver the lesson uses the same values of the original request and of the rejected answer that passed the reconciliation.

**Before `11868340117`.** In the morning working copy `TranslationOrdinaryConfirmationApplication.IssueAsync` saves the receipt by ID. `ConfirmCorrectedAnswerAsync` accepts the parameter `machine` again and passes it into `DeliverAsync`. On two independently prepared machines with the same topic and the initial version 2, the output was shown by A. The confirmation with B returned success. After it A still had «Анна не открыла дверь» (Anna did not open the door, version 2), and B got «Анна не открыла окно» (Anna did not open the window, version 3). [Actual answers](audits/2026-11-15/evidence/q22-two-machine-readout.json) · [The working handler](../../../../15.OrchestratorModel/Logical/TranslationOrdinaryConfirmationApplication.cs).

**Executed in `11868340117`.** The owner is pinned by reference at the output. A substitution between two machines of the same version is rejected before the pair is built. [Native check](../../../../Tests/ExperimentFixes/Q22TranslationConfirmationApplicationTests.cs).

**Good example.** Through the same session confirm one shown answer and read the window at A and the door at B. If a mismatching recipient is rejected, check the deterministic refusal with both versions preserved. **Bad example.** One machine and two topics: this scenario checks the topic, but with a wrong choice of the instance both topics can match.

For the next EN→RU lesson Kimi has [one row with a change of the scope of the negation and an order to the author of an independent question](codex-158-learning-sets-transfer-coverage-2026-11-04.md#q22-data). The bad answer proposed by the author serves as an example for the labelling. A lesson on an actual error records what the model really output for this request.

<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-COR106:START -->
## Authenticity of the receipt and a simultaneous repeat — clarification of 11 November 2026

A clarification of the designed correction F09/B10, which was published earlier in time in this file. The new receipt types do not by themselves prove the origin. The chosen mechanism is a **proposed server-owned immutable catalogue of issued/verification records at the existing owner TranslationMachine**. The ordinary producer registers the actually issued answer and the captured request/direction/topic/receiver/state; the trusted verification producer registers the linked result. The caller passes opaque IDs; the adapter gets the canonical payload from the catalogue and reconciles it. A typed record sent by the caller or a provenance string is not authoritative evidence.

After lookup/authenticity and the check of the canonical payload, atomically occupy the key ReceiptId+LessonId **before Train**. The owner of the key stores the payload fingerprint and the state IN_PROGRESS/COMMITTED. A simultaneous identical request receives the existing task/IN_PROGRESS or the committed outcome, but does not do a second Train. The same key with a different payload is rejected. A simple lookup→Train→CAS does not protect the physical dose: two requests can see a miss at the same time; CAS will limit the publication, but not the training that is already done.

A committed duplicate is returned before the stale check of a new delivery. Only a new owner performs the captured state/version admission and the existing conditional Train/CAS. The outcome and the trained state are published together. After a load only the jointly saved checkpoint counts; the unknown outcome of a crash before the durable save remains UNKNOWN_COMMIT_STATE, an automatic retrain is forbidden. This protocol does not promise exactly-once across the unproven crash window.

To the existing source-echo, forged-third-text, foreign request/state/receiver and rejected=verified add a simultaneous identical duplicate and a conflicting-payload duplicate; observe the actual Train counter, not only the one published state. For one accepted lesson both competing requests give one dose in total. Such a check uses one of the two already assigned corrective doses of the 8+2 budget: two adapter deliveries on one issued/verification receipt, one corrective Train dose; there are no additional flow/verifier calls for the second delivery. An additional scientific Train is not hidden under the idempotency test. An artificial counting trainer checks the ownership separately and does not prove product acquisition.

This is a correction of the **plan and the setup**, not already connected registry/claim APIs. [Plan §3.3](audits/2026-11-11/repair-plan.md), [independent review](audits/2026-11-11/followup/final-review.md).

**After a refusal.** The claim has the explicit terminal states REJECTED_BEFORE_TRAIN, FAILED_AFTER_TRAIN and UNKNOWN_COMMIT_STATE along with COMMITTED. An error or a CAS conflict after a spent Train does not free the key as a new one. A repeat of the same key returns the saved outcome without an automatic second dose; a different payload on the same key is still forbidden. The infrastructure failure-after-Train control uses counting trainer calls=1 and real learner calls=0. The native Unit failure path, if it is needed, gets a separate dose declared in advance; this is not a hidden eleventh lesson above 8+2. A new attempt after the analysis requires a separate, explicitly counted delivery, not a hidden retry. The durability of this record against a crash before the durable save remains outside the claimed guarantee.


**Restore authority.** Since the canonical lookup precedes the committed duplicate lookup, the same consistent checkpoint must carry the canonical issued/verification records that are needed for all committed keys, together with state/outcome/fingerprint. Import checks the full references and the payload before the atomic publication. These records are restored from the trusted save of the owner; an arbitrary caller JSON does not receive the right to fill the authoritative registry. When there is no confirmed record, a duplicate gets UNKNOWN_RECEIPT without Train, and not an automatic new delivery. An outstanding uncommitted receipt after a load does not allow a hidden retry either.

<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-COR106:END -->


<!-- XIIGEN-AUDIT-2026-11-11-INSERT -->
## Clarification of the contract in force — audit of 11 November 2026

Slice: `llm_mvp_core@009bf226174441fa0fbf0336e74ad2f2b7174d92`. The current `TranslationCorrectionLearningAdapter` already exists; the old paragraphs about a "future file" below describe the state of 30 October. The narrow accepted transfer R34-FB is not withdrawn. This addition defines the repair of the **origin of the actually issued answer**, which was not proven by the string checks.

### Why the comparison with source is not enough

`TranslationCorrectionLearningAdapter.BuildLesson`:160–186 requires a non-empty `ActualRejectedAnswer` and a non-empty string `VerificationProvenance`, then rejects an equality of rejected with verified and with SourceText. The first equality check is still needed: identical chosen/rejected do not define a correction. The second one draws an unproven conclusion about the origin: if the real answer of the system was an echo of the source text, a correct lesson is rejected; if an invented text that differs from source and verified is substituted, these checks alone will not detect the substitution.

Now `DeliverAsync` passes the admitted lesson into the existing `TrainStructuredBatchAsync` and checks the delivery to the recipient. This is not an automatic proof that the supplied rejected was received from this request and this state. Do not declare this path DPO training: the current Executor learns from the accepted answer, and rejected serves as context/a trace of the origin.

### A concrete contract at the boundary of the call

The proposed **new** records are `TranslationIssuedAnswerReceipt` and `TranslationVerificationReceipt`; these are designed types, not an API that was found. The first one links `ReceiptId`, `RequestId`, `SourceText`, `Direction`, `TopicDomain`, `ReceiverUnitId`, `StateId`, `ActualAnswer`. The second one links `VerificationId`, `IssuedReceiptId`, `VerifiedCorrectAnswer`, `VerifiedAnswerConfidence` and a reference to the actual check. The hash of the text can check the integrity, but does not replace a trusted author of the receipt.

The chosen owner of the issue receipt is `TranslationMachine.InlineTranslationOrchestrator.RunAsync`:2113–2175. It resolves the published version:2127 once, gets the answer of `flow.ExecuteAsync`:2149, adds the version to the result:2157–2165 and returns the actual `FinalHumanResult`:2171. The receipt should be created after `flowResult.IsSuccess`, **including low-confidence/echo**, from the captured request/result/version, and not from an arbitrary string of the caller. The requirement verdict=Passed/TRANSLATED is wrong here: `TranslationRoutingFlow`:84–126 returns Ok also for `TRANSLATION_LOW_CONFIDENCE`, and it is exactly such an answer that may need a correction. The resolved direction is taken from the actual flow, and the receiver from the same assigned direction of the existing unit. `StateId` must include the identity of the state, not only a number that can repeat after an import. The existing `TranslationAtomicJsonWriter.CanonicalStateIdentity` is a candidate for the computation at publication/import, without a repeated calculation of the whole checkpoint at every reading.

The proposed handoff: an internal typed receipt of the output → the verifying side with an unchanged actual → a linked receipt of the check → the adapter. The lookup of the receipt by an opaque ReceiptId checks its origin; the possibility for the caller to create by itself a record with any actual is forbidden. The journal of receipts is a service state of origin, not a new memory of translations. `InternalFirstAiSupport` from the historical plan is not declared an already connected producer or an active training callback. Do not call an external check without a separate existing permission and budget.

`BuildLesson` checks the link of the receipts, the exact match of the request/direction/topic/recipient/state version, and of rejected with the saved actual. All refusals happen before a change of the trainable state. Then the existing `TranslationLearningExample` and the same `TrainStructuredBatchAsync` are used, without a parallel memory of corrections. A true source-echo is admitted only with a confirmed receipt; an unconfirmed source, a substituted other answer, a foreign receiver or a stale state are rejected. The general check rejected≠verified remains.

The producer and the typed handoff are not implemented yet; do not replace them with `VerificationProvenance="verified"`. The current manual adapter can be characterised only within its existing input contract. The delivery order of the designed journal is mandatory:

1. Check the authenticity of the receipts and the whole unchanged payload.
2. Find the committed outcome by ReceiptId+LessonId. An exact repeat returns the saved outcome without Train **even after the current state has moved to the next version**. A conflict of the same key with another payload is rejected.
3. Only for a new delivery check the captured StateId/version and perform the conditional training. Pass the already existing `expectedStateVersion` into `TranslationMachine.TrainStructuredBatchAsync`:415–424 (now adapter:274–276 does not pass it). Supplement the same read-once admission:446–458 with a check of StateId before the staged copy is prepared. The final `TryPublishVersion`:219–239 and the call:669 are kept as CAS protection against a change of the version between the check and the publication; there is no automatic retrain after a conflict.

The key, the payload fingerprint and the committed outcome must be part of the same atomically published version and of the same export/load checkpoint as the trained state. The guarantee that there is no second dose is limited to a living process and to a load of an **already jointly saved** state/outcome. The current `TryPublishVersion` is a CAS in memory; it does not make a separate `SaveCheckpointAsync` a durable commit. The crash window after CAS and before the save remains `UNKNOWN_COMMIT_STATE`: an automatic repeat of Train is forbidden, a restoration by the accepted checkpoint and the journal of the attempt is required. A full exactly-once guarantee across such a failure requires a separate durable commit/recovery protocol and is not claimed here. A stale new delivery gets a named refusal/a demand for a repeated check before the write.

### The checks and the training limit

Use the existing `Tests/TranslationCorrectiveLearningTests.cs` and its current scenarios, supplemented with an independent negative contract. The names below describe proposed checks; they are not executed yet:

| Check | Expected result and protection against a false green |
|---|---|
| The actual answer equals source, verified differs, the receipts match | One admissible lesson is accepted; the former refusal by the mere equality with source must be distinguished |
| The actual answer is different, but the caller substituted source | Refusal before Train; the state and the number of accepted lessons do not change |
| The caller substituted a third text, equal neither to source nor to gold | The same refusal; an inequality of strings does not serve as origin |
| The request, direction, topic, receiver or state is substituted | A named refusal on the specific link; there is no write into another unit |
| Actual equals verified | A correction is not created, the former guard is preserved |
| Repeat of one receipt | The same outcome without a second Train in a living process and after a load of the joint checkpoint; a crash before the save gives UNKNOWN_COMMIT_STATE, without an automatic retrain |
| Positive 8 retention + 2 corrections and fresh-load | The old training observation is preserved, the corrected rows are honestly counted as trained, not held-out |

The structural negative checks are performed before Train and do not add a training dose. For the already assigned training comparison keep 10 lessons (8+2), 60 flow calls, **8 calls of the verifier**, 2 save and 3 load; disclose the nested calls. This is not the number of Fact methods. The external teacher/DPO/SFT remain 0. If the chosen wiring needs an additional scientific experiment, single it out explicitly, without reusing an old result as proof of the new producer.

**Acceptance:** a linked ordinary producer→verifier→adapter→receiver; an independent expected/actual; no write on the negative case; the former retention and restore; a mutation of the link actual/receipt really turns its own test red; the final runner terminal belongs to the current build. Until the producer is connected and such a launch is done, the correction of the origin remains open. This audit changes the description of the card, not the product adapter.

---


<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:START -->
## Clarification of the audit: 9 November 2026

**R34-FB: the current implementation and the open contract.** On the slice `f37a8faa` there exist `TranslationCorrectionLearningAdapter` and an explicit entry point in `TranslationMachine`; 11/11 and the additional snapshot/process checks are saved. The field "the adapter is absent" in the former description is historical. The delivery of the two known corrections and the retention 8/8 are accepted in their scope; an automatic ordinary producer and the idempotency of a repeated delivery do not follow from this. [Audit F03/F06](audits/2026-11-09/2026-11-09-experiment-transfer-audit.md), [A04/A06](audits/2026-11-09/repair-plan.md).

**Do not mix content and origin.** `ActualRejectedAnswer == SourceText` does not prove a substitution: a wrong answer that was really issued can be the untranslated source. An inequality with source does not prove the issuing either. The future contract links the correction with the fact of issuing to a specific request/receiver/state and with the origin of the confirmed correction. The names/format of the receipt are chosen at the implementation; one arbitrary provenance string is not enough for this link.

The positive control is a really issued source-copy and a confirmed correct translation. The negative ones are source instead of another issued answer, an arbitrary text with a foreign answer ID, a foreign receiver/state identity, absence of an issued receipt, a refusal without verified text. All refusals come before any write. Do not remove the protection without replacing it with a check of the origin, and do not edit expected only for the sake of green.

The BuildLesson controls do not require Train. The existing acceptance 8+2, 60 flow calls, 8 verifier calls, 2 save/3 load keeps its dose; the two corrected rows are replay, not a held-out EXAM. The decision on repeat delivery follows from a separate contract of the lesson ID, not from deduplication by text. R34-CA keeps its area of an experimental consumer and does not get a product status from the correction of R34-FB.
<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:END -->


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION/STATE:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold. Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


Date: 30.10.2026. Planning only; this document performed no launches and no changes of the product. The ground and the excluded negative results are in [audit 104](104-late-learning-evidence-audit-2026-10-30.md). These are two different training topics: the EN→RU translation and the next predicate of code. Their sets are not merged.

## R34-FB: deliver the verified correction to the existing translation unit

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** TRANSLATION/STATE by contract 120 in the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

**Positive ground:** [P42 report](../../../../experiments-v2/RP01-MICRO/P4201/results/attempt-0001/report.md), [metrics](../../../../experiments-v2/RP01-MICRO/P4201/results/attempt-0001/metrics.json), [the executed chain](../../../../experiments-v2/RP01-MICRO/P4201/Program.cs):309–343, 953–1020. The common eight lessons give 8/8 training answers. On two wrong answers A does not create corrections; B creates two lessons and both answers are corrected. The changes of exact-source 8→10 and of the neighbour memory 24→30 are a trace of a real Train, not a replacement of the result in the report.

**Do not confuse the original defect with the counterexample.** In arm A of the experiment the required marker was deliberately added to the answer being checked. This is an artificial negative control. It does not prove that the current product always makes such a substitution. Do not rewrite the correct `Examine` for the sake of a repeated correction. The useful contract: check the actual answer and deliver the confirmed correction to the real recipient of the training.

Points of reading and connection:

- `22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs`: the boundary between the request and the actual answer of the verifier; keep them separate. The check must receive the real candidate, without adding required features from the request.
- `27.TranslationDomain/TranslationMachine.cs::TrainStructuredBatchAsync`: the existing training input; `TranslationTrainedUnits.cs::ExecutorUnit.TrainOnExample`: the existing recipient. Do not create a new parallel memory of translations.
- The proposed **new** `27.TranslationDomain/TranslationCorrectionLearningAdapter.cs`: a limited adapter of a confirmed correction to `TranslationLearningBatch`. The name denotes a future file, its existence is not asserted. It accepts the original request/direction/topic, the actual rejected answer, the verified right answer, a stable lesson ID and the origin of the check. After the admission it calls the existing Train. A FAIL alone, without a verified right text, does not create a lesson.
- The connection of the user request and of the domain recipient lies with the owner [74](74-knn-domain-constructor-transfer.md); do not add a global router or an automatic teacher. Do not declare `15.OrchestratorModel/QualityOrchestrator.cs` an already active training callback only because it returns a QualityReport.

**The content of the lesson.** In P4201 `BuildExecutorLesson` uses `ExecutorInput(sourceEn,"en","general")`, the semantic signature of the existing tokenizer, `ExecutorOutput(goldRu,0.93,null,null)`, the UnitId of the EN_RU executor and the FlowId `TranslationRoutingFlow.FlowId`. This is the reproducible original form. In the future product correction the field rejected must keep the **actually issued rejected answer**; in the historical builder the untranslated source stood there, which ExecutorUnit does not read. Do not present the correction of the origin as a proven DPO effect: this experiment did not train DPO. Do not assign the runtime confidence 0.93 to the answer only because such a constant was in the fixture.

**Future training acceptance:** the proposed `Tests/TranslationCorrectiveLearningTests.cs`. The data are exactly the eight initial T-ENRU lessons and the rows e5/e7 from P4201, without new topics. The observed corrections: «Анна закрыла окно» (Anna closed the window) → «Анна не открыла окно» (Anna did not open the window) and «Борис закрыл дверь» (Boris closed the door) → «Борис не открыл дверь» (Boris did not open the door). Gold is stored in the training fixture/the checking report, not in the function that chooses the answer. After the correction these two rows became training rows; call them a repeated reading of the learned correction, not a held-out generalisation.

1. On a regular cold machine perform 10 readings (8 retention + 2 to be corrected). Train the common 8 lessons. Create A/B through **SaveCheckpointAsync/LoadCheckpointAsync**, and not through the metadata ExportAsync/ImportAsync. In each arm read the 8+2 rows before the intervention: 20 readings.
2. In each arm perform 4 checks: two real answers and two diagnostic candidates of the original experiment. A synthetic candidate does not receive the right to create a lesson. In A reproduce the old wrong control only in the test copy; in B use the actual answer. Accept only the two confirmed corrections of B; 0 lessons in A, 2 in B. An external check without a corrected text remains an unfinished correction, without Train.
3. In both arms read the 8+2 rows again: 20 readings. The requirement: B corrects 2/2, A keeps the original errors, B retains 8/8; compare the gained/lost IDs. Do not consider the overall check score reliable if a lesson got into a foreign direction or topic.
4. Save B, load it in a new process without Train and read 8+2: 10 readings. The semantics of restore is in [101](101-persistent-state-bundle-contract-2026-10-30.md). A technical export of metadata does not replace this operation.

The full budget assigned in advance: **10 lessons (8+2), 60 flow calls, 8 calls of the verifier, 2 save, 3 load**, DPO/SFT/external teacher=0. Cold readings are included. Record wall/CPU/allocated/peak separately for the common training, the acceptance of the correction, the reading and fresh-load; do not divide the common peak between the arms fictitiously. The old experiment measured an initial train of 667.9657 ms, a working part of 3846.0837 ms and a common peak of 56623104 bytes; these numbers are not an A/B estimate of the new adapter.

**Test changes:** do not change gold in order to agree with the current wrong answer, and do not replace the consumer with a reading of the internal dictionary. If an existing test uses Export/Import as a transfer of the learned state, move only this premise to the regular checkpoint API; keep the test of the metadata under its former purpose. The presence of a specific failing test was not checked in this session. A substitution of the rejected text and an unknown recipient must be detected before the write; this is an admission around a really trained path, not an independent experiment without training.

**The limit of the admission:** the positive ground is the correction of known answers and the closing of the training chain. An automatic repeat of the request is not equal to automatically receiving the right teacher answer. The idempotency of a repeated delivery of one lesson ID must follow the contract of the recipient; do not add a silent deduplication by text instead of by ID. If such a contract is still absent, it remains an explicitly open premise of the adapter and is not counted as a property of P42.

## R34-CA: the current predicate must take part in the memory address of the next transition

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

**Positive ground:** [P47 report](../../../../experiments-v2/RP01-MICRO/P4701/results/attempt-0001/report.md), [metrics](../../../../experiments-v2/RP01-MICRO/P4701/results/attempt-0001/metrics.json), [the copy of the address](../../../../experiments-v2/RP01-MICRO/P4701/src/PredicateCacheAddressCopy.cs):94–145. EXAM 4/4→4/4; training controls 8/12→12/12 (+33⅓ p.p., +50% relative to A); destructive collisions 4→0, there are no lost rows. These numbers do not give a resource A/B conclusion.

**The exact consumer found:** `35.ExperimentsV2/Experiments/E30PredicateCache.cs::ExtractPairsWithVecs`, lines 94–102, builds one `PredicateCache.BuildVector(text)` and repeatedly binds it to all `(Current,Next)` of the file. The training write `cache.Add(p.Vec,p.Next)` and the reading `cache.Lookup(p.Vec)` therefore lose Current. `35.ExperimentsV2/Infrastructure/PredicateCache.cs::Add/Lookup` stores the learned correspondences. This is an experimental consumer. A product defect in project 21 does not follow from its name.

**The mathematics:** with one address v of the file it is impossible to store different `Next=f(file,current)` unambiguously for two current. P47 extends the address with a fixed block of the current predicate; in A the same block is zero. Do not include Next in the address. In the experiment this is 22 coordinates of the portrait + 6 coordinates of the current predicate, the total length is 28 in both arms; do not transfer "6" as a universal size of the predicate dictionary of the product.

**The concrete limit of the plan:** the correction of the producer of the conditional address belongs to `E30PredicateCache.ExtractPairsWithVecs`, and the common cache continues to accept consistent vectors. The move to the product requires naming a real consumer from [37, the structural KNN](37-structural-knn-learning-coverage.md), showing its chain Train→address→Lookup→answer and the match of the schema of Current. Until such a consumer is found, the status is **CONDITIONAL_PRODUCT_BINDING**, and not "all KNN are corrected". It is forbidden to change distance/defaults of the common HNSW to fit these four rows.

**Future acceptance of the transfer:** the proposed `Tests/PredicateTransitionAddressLearningTests.cs`, the exact 12 transitions/4 EXAM from P4701. A is the saved old producer in a test copy; B is the new address in the consumer being checked. 12 real training writes each, 12 retention + 4 EXAM readings each; another 4 common cold calls. In total **24 training writes, 36 consumer calls**, without additional attempts/tuning of the threshold. Require for B 12/12 retention and 4/4 EXAM, the preservation of all formerly right IDs and the removal of exactly the four destructive collisions. Show separately f1/RETURN→NULL_CHECK, f2/SAVE→LOAD, f3/SAVE→NULL_CHECK, f4/AWAIT→CALL. Do not declare the remaining coincidences of equal answers to be errors.

The new address must not be passed off as a continuation of the old memory with the same schema ID. A change of the schema needs a consistent recoding of the saved lessons or an explicit incompatible format; its check belongs to 101. P47 did not prove fresh-load of this structure. A separation of projects by a cosine threshold alone is not a guarantee: similarity0.833333 at threshold0.85 is close to the boundary. The threshold 0.83 as a counterexample is an analytical assumption, not an executed run. Set up the check of a new policy of isolation between projects as a separate training factor before its general transfer.

> **Note of 31.10.2026 (parent architect): the row R34-CA is done for**
> **the experimental consumer.** The current predicate became part of the memory address
> of the transition in `35.ExperimentsV2/Experiments/E30PredicateCache.cs`: the address is built
> for every pair and equals 22 positions of the file portrait plus 22 positions of the block
> of the current action, 44 in total, the same in both arms; the predicted
> action is not part of the address. The width of the block is taken as 22, and not 6 from the set of the experiment:
> this is the architect's decision, because the code parser numbers the predicates from 0 to 21, and a block
> 6 wide would silently lose the higher numbers; the plan directly said that it is forbidden to transfer "6"
> as a universal size. A number outside the range leaves the block zero, but
> is counted and printed as a separate warning, and is not discarded silently.
> The threshold 0.85, the distance measure, the common store `PredicateCache.cs` and the building
> of the file portrait did not change (the store is byte for byte as on the server). The permanent
> coverage is `Tests/PredicateTransitionAddressLearningTests.cs`, nine
> checks. The evidence: the red run on the uncorrected code gave the exit
> code 1 and failed 5 of 9: retention 8 of 12, 4 destructive collisions,
> all four rows named for correction are wrong, one address for two different
> current actions; of the five failures four are on values, the fifth is a contract one
> (`Assert.NotNull` on a feature that is still absent); the executor named this himself.
> The green run: 9 of 9, exit code 0. The existing suites are 217 of 217 before and
> after. The fingerprint of the check file is byte for byte the same in both runs
> (`291608E6…`, 41 561 bytes), checked by the parent from disk: the expectations were not
> fitted to the code; the check looks up the product builder of the address by name, therefore
> the failure comes on values, and not on compilation. The status remains
> **CONDITIONALLY_PRODUCT_BINDING**: this is an experimental consumer, the move
> to the product requires naming a real consumer and showing its chain
> training → address → search → answer. Next affected is the host of the experiment P4701: it
> links the corrected file by the product path and reconciles the fingerprint, therefore
> a repeated run of its attempt will stop at the reconciliation; this is an expected consequence
> of the transfer, the files of the experiment did not change. Not measured: the isolation between projects (the foreign
> similarity 0.833333 at the threshold 0.85 rests on the threshold, and not on the structure
> of the address), the behaviour on the real size of the code base, the speed and the memory with
> twice as many different addresses, and the own metric of the experiment E30
> was not rerun after the edit. The second arm `E30PredicateCacheV2.cs`
> deliberately reproduces the old approach as a negative sample and was not mended.
> There was no independent checker: this session allows two executors without
> a separate checking lane.

## Order, executor and the limit of completion

First the restoration and the really open blockers 101/102, then R34-FB and the narrow corrections 105. R34-CA becomes product work after the consumer is bound as stated; do not stop allowed ready corrections for its sake. A foreign common router or a new data library is not assigned for this.

For every future change re-read the applicable AGENTS/CLAUDE and the skills `architect-behavior-classifier-SKILL.md`, `planning-session-startup-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `output-readability-gate-SKILL.md`, `human-communication-GLOSSARY.md` in `docs/skills`. The executor keeps its default model; these plans do not choose another paid service for it. The report is in Russian: before/after, the useful metric and the topic, all deteriorations, the real lessons/calls, the resources, what remained open, which sources were changed.

Any measured improvement of a useful metric counts as a success of exactly that metric and topic; a growth of accuracy is not mandatory for this. For a general transfer apply the user's rule: first >5% improvement without >5% deterioration of the other axes, except CPU; an explicit logical integrity of the diagnostics/saving/right answer has a separate ground. Do not lose a smaller useful effect. Do not declare an unmeasured axis an absence of regression.

**Mandatory behaviour:** do not continue the previous task after a direct instruction to move to the next ID; do not expand the budget for the sake of a beautiful result and do not launch a new program at a command to stop. In a long allowed launch keep the process handle and wait for the terminal outcome with the regular blocking wait, in pieces of up to 60 s for the contact with the user. Do not end the round with the word «жду» (I am waiting), do not declare a process dead because a file is absent and do not create competing polling processes. A repeat after a technical refusal is a new attempt folder, the former one is preserved. At the current stage the launch is not allowed by this card: it describes the future acceptance.

> Note of 19.11.2026 (executor). The ordinary entry of the common dispatcher `LogicalOrchestratorAssistant.RunAsync(LearnedPromptDomainRequest)`, the same entry by which the saved state already shows one familiar translation, after this single answer gives the receipt to the existing owner `TranslationOrdinaryConfirmationApplication`. The receipt is taken from the actually shown answer and from the TaskInput delivered to the translator, not from the external wording of the topic choice. The direction, the topic and the version are taken from the readings of this output. A foreign instance of the same version is still rejected by the ReferenceEquals check before the write, code `ORDINARY_CONFIRMATION_RECEIVER_IS_NOT_THE_ISSUING_MACHINE`. There were no training calls on this transition: Train = 0.
