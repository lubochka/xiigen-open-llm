## Clarification of the contract in force — audit of 11 November 2026

Slice: `llm_mvp_core@009bf226174441fa0fbf0336e74ad2f2b7174d92`. The current `TranslationCorrectionLearningAdapter` already exists; the old paragraphs about a "future file" below describe the state of 30 October. The narrow accepted transfer R34-FB is not withdrawn. This addition defines the repair of the **origin of the actually issued answer**, which was not proven by the string checks.

### Why the comparison with source is not enough

`TranslationCorrectionLearningAdapter.BuildLesson`:160–186 requires a non-empty `ActualRejectedAnswer` and a non-empty string `VerificationProvenance`, then rejects an equality of rejected with verified and with SourceText. The first equality check is still needed: identical chosen/rejected do not define a correction. The second one draws an unproven conclusion about the origin: if the real answer of the system was an echo of the source text, a correct lesson is rejected; if an invented text that differs from source and verified is substituted, these checks alone will not detect the substitution.

Now `DeliverAsync` passes the admitted lesson into the existing `TrainStructuredBatchAsync` and checks the delivery to the recipient. This is not an automatic proof that the supplied rejected was received from this request and this state. Do not declare this path DPO training: the current Executor learns from the accepted answer, and rejected serves as context/a trace of the origin.

### A concrete contract at the boundary of the call

The proposed **new** records are `TranslationIssuedAnswerReceipt` and `TranslationVerificationReceipt`; these are designed types, not an API that was found. The first one links `ReceiptId`, `RequestId`, `SourceText`, `Direction`, `TopicDomain`, `ReceiverUnitId`, `StateId`, `ActualAnswer`. The second one links `VerificationId`, `IssuedReceiptId`, `VerifiedCorrectAnswer`, `VerifiedAnswerConfidence` and a reference to the actual check. The hash of the text can check the integrity, but does not replace a trusted author of the receipt.

The chosen owner of the issue receipt is `TranslationMachine.InlineTranslationOrchestrator.RunAsync`:2113–2175. It resolves the published version:2127 once, gets the answer of `flow.ExecuteAsync`:2149, adds the version to the result:2157–2165 and returns the actual `FinalHumanResult`:2171. The receipt should be created at this boundary after a successful flow, from the captured request/result/version, not from an arbitrary caller string. The allowed direction is taken from the actual `TranslationRoutingFlow.ExecuteAsync`, and the receiver from the same assigned direction of the existing unit. `StateId` must include the identity of the state, not only a number that can repeat after an import. The existing `TranslationAtomicJsonWriter.CanonicalStateIdentity` is a candidate for the computation at publication/import, without a repeated calculation of the whole checkpoint at every reading.

The proposed handoff: an internal typed receipt of the output → the verifying side with an unchanged actual → a linked receipt of the check → the adapter. The lookup of the receipt by an opaque ReceiptId checks its origin; the possibility for the caller to create by itself a record with any actual is forbidden. The journal of receipts is a service state of origin, not a new memory of translations. `InternalFirstAiSupport` from the historical plan is not declared an already connected producer or an active training callback. Do not call an external check without a separate existing permission and budget.

`BuildLesson` checks the link of the receipts, the exact match of the request/direction/topic/recipient/state version, and of rejected with the saved actual. All refusals happen before a change of the trainable state. Then the existing `TranslationLearningExample` and the same `TrainStructuredBatchAsync` are used, without a parallel memory of corrections. A true source-echo is admitted only with a confirmed receipt; an unconfirmed source, a substituted other answer, a foreign receiver or a stale state are rejected. The general check rejected≠verified remains.

The producer and the typed handoff are not implemented yet; do not replace them with `VerificationProvenance="verified"`. The current manual adapter can be characterised only within its existing input contract. The delivery policy for the designed journal: a repeat of the same ReceiptId+LessonId returns the saved outcome and does not perform a second Train; a conflicting LessonId or a foreign/stale version returns a refusal/a demand for a new check before the write. The atomicity of writing the accepted outcome and publishing the trained state must be included in the existing training transaction, not imitated by two independent flags.

### The checks and the training limit

Use the existing `Tests/TranslationCorrectiveLearningTests.cs` and its current scenarios, supplemented with an independent negative contract. The names below describe proposed checks; they are not executed yet:

| Check | Expected result and protection against a false green |
|---|---|
| The actual answer equals source, verified differs, the receipts match | One admissible lesson is accepted; the former refusal by the mere equality with source must be distinguished |
| The actual answer is different, but the caller substituted source | Refusal before Train; the state and the number of accepted lessons do not change |
| The caller substituted a third text, equal neither to source nor to gold | The same refusal; an inequality of strings does not serve as origin |
| The request, direction, topic, receiver or state is substituted | A named refusal on the specific link; there is no write into another unit |
| Actual equals verified | A correction is not created, the former guard is preserved |
| Repeat of one receipt | The same saved outcome without a second Train; a failure between training and the write of the outcome must not lead to a repeated dose |
| Positive 8 retention + 2 corrections and fresh-load | The old training observation is preserved, the corrected rows are honestly counted as trained, not held-out |

The structural negative checks are performed before Train and do not add a training dose. For the already assigned training comparison, keep 10 lessons (8+2), 60 flow calls, 8 checks, 2 saves and 3 loads; disclose the nested calls. External teacher/DPO/SFT stay at 0. If the chosen wiring needs an additional scientific experiment, single it out explicitly, without reusing an old result as proof of the new producer.

**Acceptance:** a linked ordinary producer→verifier→adapter→receiver; an independent expected/actual; no write on the negative case; the former retention and restore; a mutation of the link actual/receipt really turns its own test red; the final runner terminal belongs to the current build. Until the producer is connected and such a launch is done, the correction of the origin remains open. This audit changes the description of the card, not the product adapter.

---
