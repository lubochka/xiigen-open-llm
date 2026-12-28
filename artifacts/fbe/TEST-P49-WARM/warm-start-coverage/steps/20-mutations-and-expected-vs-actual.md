# Deliberate corruptions and the reconciliation "expected / obtained" — warm start, card 107

Branch `codex/dpo-implementation`, head `8d4832d206d`, no commit was made.
After each restore of the source the mandatory rebuild was performed
(`dotnet build Tests/LlmFromScratch.Tests.csproj -c Release`, each time `0 Error(s)`).

## Three deliberate corruptions, each turned red with its own message

| Corruption | What was changed in the source | Instrument | Exit code | What it turned red with |
|---|---|---|---|---|
| (a) mandatory | `ContinueTheSameMemory = true` -> `false`: instead of continuing one memory a second fresh instance is created | `mutation-a-second-fresh-run.trx` | 1 | `ПРОДОЛЖЕНИЯ ОДНОЙ ПАМЯТИ НЕТ: новый урок ушёл в другой экземпляр сети. Сравнение двух заново созданных моделей продолжение одной памяти не подтверждает.` (THERE IS NO CONTINUATION OF ONE MEMORY: the new lesson went into another instance of the network. A comparison of two newly created models does not confirm the continuation of one memory.) |
| (b) mandatory | `ReadTheRetainedTransition = true` -> `false`: the previously correct transition is not read after the dose | `mutation-b-retention-not-read.trx` | 1 | `УДЕРЖАНИЕ НЕ ПРОВЕРЕНО: прежде правильный переход f2-p1 после дозы не прочитан, поэтому цена нового обучения для старого навыка неизвестна.` (RETENTION NOT CHECKED: the previously correct transition f2-p1 was not read after the dose, so the price of the new training for the old skill is unknown.) |
| (c) chosen by the executor | `MinimalNewLessonPassCap = 20` -> `0`: there is no new training at all | `mutation-c-zero-new-learning.trx` | 1 | `НОВЫЙ ПЕРЕХОД НЕ ОСВОЕН: за 0 проходов новой дозы (0 обновлений) строка f4-p1 по-прежнему читается промахом. Сдвиг весов обучение не заменяет.` (NEW TRANSITION NOT LEARNED: after 0 passes of the new dose (0 updates) the row f4-p1 is still read as a miss. A shift of the weights does not replace training.) |

Each deliberate corruption failed exactly one check out of two (`Failed: 1, Passed: 1`):
the description of the conflict stayed green, that is, the corruptions are targeted, not general.

## Expected before the run / obtained

| Expectation | What was expected | What was obtained | Matches |
|---|---|---|---|
| O1 | the fresh untrained network has a miss on an old transition with a non-conflicting input | yes; the anchor `f2-p1` missed at birth | yes |
| O2 | the minimal preparation is found, the number is small, limit 400 | 9 passes, 54 updates | yes |
| O3 | the chosen new transition is a miss before the dose | `f4-p1` is a miss before the dose | yes |
| O4 | minimal new dose 1–6 passes, the new transition becomes a hit | **9 passes**, 54 updates; a hit was obtained | **the prediction of the number did not match**, the requirement of non-zero training is met |
| O5 | the previously correct transition is read, any value | read; `f2-p1` is a hit after the dose | yes |
| O6 | the conflict exactly on inputs 0 and 3 with targets 1/3 and 2/0 | exactly so: `NULL_CHECK` RETURN versus SAVE, `SAVE` LOAD versus NULL_CHECK | yes |
| O7 | three corruptions turn red | all three turned red with their own messages | yes |

The deviation of O4 is recorded as it is and was not tailored: the prediction of 1–6 passes
was mine, not a requirement of the card; the dose remained the measured minimal one, it was not
increased to fit the result, and the requirement of non-zero training was not weakened.

## A side observation, not related to the claim

After the preparation the old lesson is not read in full: `f1-p2` (RETURN -> NULL_CHECK)
and `f2-p2` (SAVE -> LOAD) remain misses, that is, the preparation gave 4 hits
out of 6 on its own rows. This observation is kept, not corrected; it shows no gain on
unknown inputs and is not called generalisation.

## Coverage by two instruments

| Instrument | Value |
|---|---|
| requested names (filter file, read back) | 19 |
| executed names from the result file | 19 |
| counters of the result file | `total=19 executed=19 passed=19 failed=0` |
| summary of the test runner | `Failed: 0, Passed: 19, Total: 19` |
| difference of the sets of requested and executed names | empty |

19 names = 2 new + 17 preserved: `ProbeNeuralNetworkGradientTests` (8),
`P4801WeightingCurriculumCeilingTests` (7), `P4901FinitenessGovernedWarmStartTests` (2).
The expectations of the preserved checks were not edited. The full names were taken by test discovery,
not by an assumed prefix: the root of the test folder has 544 files and only 352
with a declared namespace, so a prefix filter would silently not match.
