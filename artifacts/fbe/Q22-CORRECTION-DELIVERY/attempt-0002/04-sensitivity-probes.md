# Sensitivity probes: does the check turn red from a deliberate corruption of the product

Why this is needed. A green check by itself does not prove that it measures anything:
it could stay green even with a broken product. Therefore the product is deliberately corrupted
within the bounds of usable values, and it is checked whether EXACTLY the assertion that is
assigned as the proof turns red. A refusal, an exception or a red of another assertion
are NOT proof.

Each probe is a separate build and a separate run. After the probes the product was restored verbatim
and re-checked green.

## Probe A, literal (as prescribed in the work order) — NOT proof

What was substituted: in `ConfirmCorrectedAnswerAsync`, the producer of a training pair was given
`receipt.ShownAnswer` as the good side instead of the confirmed correct answer.

File and line of the product: `15.OrchestratorModel/Logical/TranslationOrdinaryConfirmationApplication.cs`,
the call of the producer of a training pair (line 368).

What turned red: `Подтверждение_через_точку_приложения_меняет_предмет_ответа_в_своей_теме` (confirmation through the application point changes the object of the answer in its own topic),
line 227 of the check file, and `Две_выдачи_одного_запуска_учат_по_адресу_подтверждённой_первой` (two outputs of one launch train at the address of the confirmed first one),
line 376.

Expected / Actual: absent. The red text is a refusal of the product:
«В коррекции 'q22app-01-подтверждение' отвергнутый ответ совпадает с проверенным правильным:» (in the correction 'q22app-01-confirmation' the rejected answer coincides with the verified correct one:)
«исправлять нечего, и урока из этого нет.» (there is nothing to correct, and there is no lesson from this.)

Verdict on the probe: NOT proof. What turned red was the PRECONDITION (success of the delivery), not the central
assertion. The reason is named precisely: with such a substitution the rejected and the verified sides of the lesson
become identical, and the translation training adapter refuses with the code
`REJECTED_EQUALS_VERIFIED_ANSWER` even before the write to memory. The probe was redone.

## Probe A, redone — proof of the central assertion

What was substituted: the same call of the producer of a training pair, but ANOTHER good Russian
translation was passed as the good side — «Борис не открыл дверь» (Boris did not open the door), the verified correct answer of the neighbouring
training line. It differs from the shown answer, so there is no precondition refusal; it does not
contain the right object «окно» (window) and contains the foreign object «дверь» (door).

What turned red: `Подтверждение_через_точку_приложения_меняет_предмет_ответа_в_своей_теме` (confirmation through the application point changes the object of the answer in its own topic),
line 235 of the check file — the CENTRAL assertion 1:
«в исходной теме после подтверждения нет предмета 'окно': 'Борис не открыл дверь'» (in the original topic after the confirmation there is no object 'window': 'Boris did not open the door').

Second to turn red was `Две_выдачи_одного_запуска_учат_по_адресу_подтверждённой_первой` (two outputs of one launch train at the address of the confirmed first one), line 390:
    Expected: "Анна не открыла окно" (Anna did not open the window)
    Actual:   "Борис не открыл дверь" (Boris did not open the door)

The negative case with an unknown output identifier stayed green: it does not train,
and the substitution of the good side does not concern it.

Verdict on the probe: proof. The assigned assertion itself turned red, and the actual answer
of the unit changed exactly to the substituted text. So the check reads the real answer of the product
and does not repeat its own constants.

## Probe B — proof of the addressing of the receipt memory

What was substituted: in `TryFindReceipt`, instead of a lookup by the named output identifier, the
LAST remembered receipt is returned.

File and lines of the product: the same file, the receipt lookup (lines 412-419).

What turned red: `Две_выдачи_одного_запуска_учат_по_адресу_подтверждённой_первой` (two outputs of one launch train at the address of the confirmed first one), line 379 —
assertion 7:
    Expected: "executor-en_ru@general"
    Actual:   "executor-en_ru@other"

Second to turn red was `Подтверждение_по_неизвестному_опознавателю_выдачи_отклонено_до_обучения` (a confirmation with an unknown output identifier is rejected before training),
line 318: the refusal stopped coming (`Assert.False` got `True`), because the unknown
identifier started resolving to the last receipt. This is the very same defect seen from
the other side, and it strengthens the probe.

The central case stayed GREEN: it has one output, so the last remembered receipt
is the named one. This shows that probe B hits exactly the addressing, not everything indiscriminately.

Verdict on the probe: proof. The assigned assertion 7 turned red, with the exact expected and
actual addresses of the lesson.

## Restoration

Both corruptions were removed verbatim, the product was reread at lines 365-368 and 412-419, built without errors and
rerun: 3 passed, 0 failed.
