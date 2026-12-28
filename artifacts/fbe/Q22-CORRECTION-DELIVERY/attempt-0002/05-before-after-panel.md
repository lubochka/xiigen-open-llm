# The "before and after" panel: what the product could do and what it can do now

## What there was before this edit

The adapter that delivers a correction from the ordinary flow EXISTED in the product, the receiving place for a correction in the
translation assembly EXISTED, the product snapshot of the receipt of the shown output EXISTED — but only the check file
called them. All three explicit creations of the adapter lay in one test file, and
the receipt was assembled by the training harness itself. Therefore, on an ordinary confirmation from the application,
the correcting answer did not become a lesson of the translator: the chain was broken at the last step.

Observed behaviour before the edit: the shown answer to the eighth line of the experiment is «Анна не открыла дверь» (Anna did not open the door).
There was no means of confirming its correction through the product path.

## What the product can do now

One application point `OrchestratorModel.Logical.TranslationOrdinaryConfirmationApplication`:
on output it takes and remembers the receipt UNDER the output identifier; on confirmation of THE SAME output
it takes the confirmed correct answer and its grounds from the calling side and gives them to the
existing delivery adapter.

| what is read | before the lesson | after one confirmation |
|---|---|---|
| request "Anna did not open the window", topic `general` | «Анна не открыла **дверь**» (Anna did not open the **door**) | «Анна не открыла **окно**» (Anna did not open the **window**) |
| the same request, foreign topic `other` | «Анна не открыла дверь» (Anna did not open the door) | «Анна не открыла дверь» (Anna did not open the door) |
| retention of the eight training lines | 8 of 8 | 8 of 8 |

Address of the recorded lesson: `executor-en_ru@general` — the address of its own topic, and the same address was returned
to the calling side already at output time.

The reason for the correction, recorded by the real answer checker of the product:
«Проверяющий ответа продукта: в показанном ответе не найдены названные признаки: окно; найдены: не.» (the product's answer checker: the named features were not found in the shown answer: "window"; found: "not")
— the lost object is named, not only the negation, which is present in both versions.

## What REMAINED OPEN in this slice, named directly

1. The authenticity of the receipt. The receipt memory of the application point proves only that
   the confirmation refers to an output produced by THIS SAME object in this process. There is no server-side
   immutable catalogue of issued and verification records here, and this slice does not start it.
2. Protection against a concurrent repeat of one lesson identifier. It does not exist in the product, and checks
   do not close it.
3. A live user caller of the application point itself. The handler exists in the product, but no
   application interface calls it yet: the confirmation comes from a call, not from a
   screen.
4. The benefit of training was not measured: no accuracy, speed or share of correct answers is improved
   or claimed here. The corrected line becomes a training line after the correction, so
   reading it again is reading a learned correction, not generalisation on an unfamiliar phrase.
