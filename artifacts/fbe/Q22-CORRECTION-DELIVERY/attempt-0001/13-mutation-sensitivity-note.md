# Proof of sensitivity: four deliberate corruptions that stay in bounds

Both corruptions are wrong VALUES, not crashes. Neither out of array bounds, nor a
null reference, nor overflow, nor division by zero, nor a missing dictionary key,
nor a failed type cast, nor a parse exception. Therefore the red below proves
that the check FOLLOWS THE MEANING, not only the reachability of the code.

Fingerprint of the product file before the experiments and after the restore:
`27.TranslationDomain/TranslationOrdinaryFlowCorrectionIntake.cs`
`e35506a9b28db5166496ba802ce606724c520a04` (matched byte for byte after both corruptions).

The check file `Tests/TranslationCorrectiveLearningTests.cs` was not touched during the experiments:
`aacbb5cc362c9a748cb498d34111532c02cacfa2`.

## Corruption 1 — substitution of the rejected side by the adapted text

What changed: exactly one line of the product. In place of the lesson's rejected side, instead of the
actually issued internal answer, the adapted text of the ordinary
flow was substituted:

    ActualRejectedAnswer: issuedInternalAnswer,
    ->
    ActualRejectedAnswer: $"Adapted external answer for {learningDomain}: {verifiedExternalAnswer.Trim()}",

Logs: `04-mutation1-build-27.log`, `05-mutation1-build-tests.log`,
`06-run2-mutation1.log`, result `06-run2-mutation1.trx` (a copy next to it in this directory; the original from the test runner is `q22-run2-mutation1.trx` in the untracked directory of run results).

What turned red:

| check | outcome | assertion line | class of failure |
|---|---|---|---|
| `Delivery03_SourceAsRejectedSideIsRefusedBeforeAnyWrite` | Failed | 1160 | value comparison: `Assert.False()` — `False` expected, `True` received |
| `Delivery01_OrdinaryFlowRecordBecomesLessonAndChangesOnlyTheAddressedAnswer` | Passed | — | — |
| `Delivery02_ArbiterRejectionSignalNeverBecomesALesson` | Passed | — | — |

Why exactly so. The substituted adapted text equals neither the source request
nor the verified correct answer, so the source-substitution admission check in the adapter
stops triggering, and the refusal does not come. Check 3 catches this with a value comparison:
a refusal was expected, a success came.

## Corruption 2 — delivery into a unit of another direction

The first corruption turned only the rejected-side check red, so addressing
is proven by a separate corruption: the recipient's direction is not taken from the calling
side but is hard-assigned to the neighbouring one.

    Direction: direction,
    ->
    Direction: TranslationDirection.RU_EN,

Logs: `07-mutation2-build-27.log`, `08-mutation2-build-tests.log`,
`09-run3-mutation2.log`, result `09-run3-mutation2.trx` (a copy next to it in this directory; the original is `q22-run3-mutation2.trx` in the same place).

What turned red:

| check | outcome | assertion line | class of failure |
|---|---|---|---|
| `Delivery01_OrdinaryFlowRecordBecomesLessonAndChangesOnlyTheAddressedAnswer` | Failed | 1049 | value comparison: `Assert.Contains()` — `["executor-ru_en"]` turned out to be among the promoted ones, while `"executor-en_ru"` was looked for |
| `Delivery02_ArbiterRejectionSignalNeverBecomesALesson` | Passed | — | — |
| `Delivery03_SourceAsRejectedSideIsRefusedBeforeAnyWrite` | Passed | — | — |

A reservation about the limit of this observation: the check stops at the FIRST failed
assertion, so it is exactly line 1049 that was observed. The assertion "the answer after the delivery
equals the verified correct one" is further down and was not executed under this corruption; its
failure was not observed here and is therefore not claimed.

## Corruption 3 — substitution of the GOOD side by the adapted text

Why a third one was needed. The first two turned red on EARLY assertions and thereby
stopped the check before the main assertion of the whole slice — "the answer of the ordinary path after the
delivery really became the verified correct one" (line 1053). A red of an early
assertion does not prove the sensitivity of a late one, so the late assertions were
checked by a separate corruption.

What changed: exactly one line of the product. In place of the lesson's good side, instead of the external
verified answer, the adapted text of the ordinary flow was substituted:

    VerifiedCorrectAnswer: verifiedExternalAnswer,
    ->
    VerifiedCorrectAnswer: $"Adapted external answer for {learningDomain}: {verifiedExternalAnswer}",

Logs: `16-mutation3-build-27.log`, `17-mutation3-build-tests.log`,
`18-run6-mutation3.log`, result `18-run6-mutation3.trx` (a copy next to it in this directory; the original is `q22-run6-mutation3.trx` in the same place).

What turned red:

| check | outcome | assertion line | class of failure |
|---|---|---|---|
| `Delivery01_OrdinaryFlowRecordBecomesLessonAndChangesOnlyTheAddressedAnswer` | Failed | 1053 | value comparison: `Assert.Equal()` — `"Анна не открыла окно"` (Anna did not open the window) expected, `"Adapted external answer for TranslationDo"…` received |
| `Delivery02_ArbiterRejectionSignalNeverBecomesALesson` | Passed | — | — |
| `Delivery03_SourceAsRejectedSideIsRefusedBeforeAnyWrite` | Passed | — | — |

Why exactly so. The substituted adapted text equals neither the rejected side
nor the source request, so no admission check of the adapter triggers: the lesson is built,
the assigned unit is promoted, and the early assertion on line 1049 passes. But the
answer of the product after the delivery becomes the adapted text instead of the verified
correct one — and this is what line 1053 catches with a value comparison, without a crash.

## Corruption 4 — substitution of the rejected side in the ORDINARY CALL

The first three corruptions are in the receiving place of the translation assembly. The fourth checks
a separate file — the product caller from the model conductor project
(`15.OrchestratorModel/Logical/TranslationCorrectionDeliveryFromOrdinaryFlow.cs`),
that breaks down the ordinary flow record into simple values.

What changed: exactly one line of the caller. In place of the rejected side, instead of the field
of the actually issued internal answer, the field of the adapted text was substituted:

    issuedInternalAnswer: record.InternalAttempt,
    ->
    issuedInternalAnswer: record.AdaptedAnswer,

Logs: `26-mutation4-build-15.log`, `27-mutation4-build-tests.log`,
`28-run9-mutation4-caller.log`, result `28-run9-mutation4-caller.trx` (a copy next to it in
this directory; the original is `q22-run9-mutation4-caller.trx` in the untracked directory
of run results).

What turned red:

| check | outcome | assertion line | class of failure |
|---|---|---|---|
| `Delivery04_OrdinaryCallerFromOrchestratorDeliversTheWholeRecord` | Failed | 1254 | value comparison: `Assert.False()` — `False` expected, `True` received |
| `Delivery01`, `Delivery02`, `Delivery03`, `Delivery05`, `Delivery06` | Passed | — | — |

Why exactly so, and why exactly this assertion catches it. The rejected side cannot be seen
directly in the state of the machine: the trained memory stores only the verified
correct translation — this is measured separately by decisive check 5, where only
verified correct answers get into the common memory. Therefore a substitution of the rejected side in the caller on the
main path does NOT change the product's answer and is not caught by the first half of the check. It is caught by
the second half of the same check: a record is passed through the caller in which the untranslated source is in
place of the issued answer, and the adapter must give a
named refusal. Under the corruption the caller substitutes the adapted text, the source-substitution admission
check stops triggering, the refusal does not come — and the assertion fails
with a value comparison.

## What the four corruptions proved together

| corruption | where | what was substituted | the check that turned red | line | class of failure |
|---|---|---|---|---|---|
| 1 | receiving place | rejected side → adapted text | `Delivery03` | 1160 | value comparison (`Assert.False`) |
| 2 | receiving place | recipient's direction → the neighbouring one | `Delivery01` | 1049 | value comparison (`Assert.Contains`) |
| 3 | receiving place | good side → adapted text | `Delivery01` | 1053 | value comparison (`Assert.Equal`) |
| 4 | ordinary call | rejected side → adapted text | `Delivery04` | 1254 | value comparison (`Assert.False`) |

Not a single crash class: neither out of array bounds, nor a null reference, nor
overflow, nor division by zero, nor a missing dictionary key, nor a failed type
cast, nor a parse exception.

## What the experiment did NOT prove

* `Delivery02` (an arbiter's refusal does not become a lesson) did not turn red under any of the four
  corruptions. All corruptions are placed AFTER its refusal on the execution path, so its
  sensitivity was not measured by this experiment: it is proven only by the fact that the refusal
  comes with a named code and the state does not change. The same applies to `Delivery05`
  (foreign area) and `Delivery06` (unknown signal kind).
* The assertions of `Delivery01` about the neighbouring corrected line (lines 1059 and 1060) and
  about the retention of the eight training lines (line 1063) never turned red: they are
  below line 1053, and under corruption 3 the check did not reach them. Their sensitivity
  was not measured by a separate experiment.
* Sensitivity was not measured for the refusal codes
  `FEEDBACK_MACHINE_REQUIRED`, `FEEDBACK_WITHOUT_EXTERNAL_ANSWER`,
  `FEEDBACK_ISSUED_ANSWER_REQUIRED`: they are written, but the work order did not require separate checks
  for them.
