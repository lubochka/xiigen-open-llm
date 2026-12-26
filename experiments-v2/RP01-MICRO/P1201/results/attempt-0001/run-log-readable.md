# A REDRAWING of the log of the run (not a raw artifact)

**This is not the log of the run.** The raw artifact is the neighbouring file `run.log`; in it
the Russian letters are lost through the encoding of the console, the analysis is in
`run-log-encoding-note.md`. This file is assembled anew from two sources:
the verbatim string literals `Program.cs` (the calls of `Say`) and the numbers already
saved in the readings of this same attempt (`source-snapshot-compare.json`,
`before.json`, `arms.json`, `metrics.json`, `status.json`,
`data.material.json` of the shared start). The time stamps are taken from the surviving part of
`run.log`. Not one word and not one number is made up.

**The experiment was not relaunched for the sake of this file.** Not one measurement, panel,
fingerprint, metric and status was changed.

**The proof of the verbatimness.** The Russian text below was run through exactly the
conversion that spoiled the log: the long dash is replaced by a hyphen, then
the lines are encoded into the code page of the console with a replacement of unrepresentable characters
by `?`. The result matched the actual `run.log` **byte for byte**: 1941 bytes
against 1941 bytes, there are no divergences, 18 lines against 18. If even one
word had been made up, the match would not have come out.

**A reservation.** The line about the comparison with the snapshot of the design is reproduced exactly as
it was printed, together with the erroneous counter «разошлось 5» ("5 diverged");
in fact one file diverged (the analysis is in
`source-snapshot-compare-correction.md`). The numbers of the loss are rounded here to six
significant digits, as the log printed them; the full precision is in `arms.json` and
`metrics.json`.

```text
[02:50:05] "проверка личностей входов сохранённой точки старта" (a check of the identities of the inputs of the saved starting point)
[02:50:05] "входы совпали с описью набора; веса S0 совпали с отпечатком паспорта до первого вызова модели" (the inputs matched the manifest of the set; the weights S0 matched the fingerprint of the passport before the first call of the model)
[02:50:05] "сверка со снимком дизайна: совпало 16, разошлось 5; отпечатки исходников записаны" (a comparison with the snapshot of the design: 16 matched, 5 diverged; the fingerprints of the sources are recorded)
[02:50:05] "независимый эталон записан на диск раньше потребителя и прочитан обратно уже из файла" (the independent reference is written to disk earlier than the consumer and read back already from the file)
[02:50:05] "переходник словаря проверен: номера знаков равны байтам UTF-8; «+»=43, «-»=45" (the adapter of the vocabulary is checked: the numbers of the characters equal the UTF-8 bytes; "+"=43, "-"=45)
[02:50:05] "расписание закреплено: плечо A 0, 0.00025, 0.0005, 0.00075; плечо B 0.00025, 0.00025, 0.0005, 0.00075" (the schedule is pinned: arm A 0, 0.00025, 0.0005, 0.00075; arm B 0.00025, 0.00025, 0.0005, 0.00075)
[02:50:06] "старт восстановлен: обучаемых массивов 4 (896 чисел), счётчик шага оптимизатора 400, счётчик шага расписания 0 в обоих плечах" (the start is restored: trainable arrays 4, 896 numbers, the step counter of the optimizer 400, the step counter of the schedule 0 in both arms)
[02:50:06] "уроки совпали с донорскими байтами и готовым материалом: длина запроса 21, ответа 1" (the lessons matched the donor bytes and the ready material: the length of the request 21, of the answer 1)
[02:50:06] "панель до обучения совпала у обоих плеч знак в знак; верных среди уроков 1 из 2, среди экзамена 1 из 2" (the panel before the training matched in both arms character for character; right ones among the lessons 1 of 2, among the exam 1 of 2)
[02:50:06] "плечо A: одна попытка урока T1 при продуктовом расписании, нулевая скорость на шаге 0" (arm A: one attempt of lesson T1 with the product schedule, a zero rate at step 0)
[02:50:06] "плечо A: продуктовый отказ «Training learning rate must be finite and positive.» из C:\Projects\llm_mvp_core\04.TrainingLoop\Trainer.cs:132; состояние сохранено полностью: True" (arm A: a product refusal with this text from the place named here; the state is preserved completely: True)
[02:50:06] "плечо B: четыре урока T1, T2, T1, T2; только нулевой шаг получает .00025" (arm B: four lessons T1, T2, T1, T2; only the zero step receives .00025)
[02:50:06] "плечо B, шаг 0: урок T1, скорость 0.00025, потери 1.14656, изменилось 896 чисел из 896" (arm B, step 0: lesson T1, rate 0.00025, loss 1.14656, 896 numbers of 896 changed)
[02:50:07] "плечо B, шаг 1: урок T2, скорость 0.00025, потери 1.20883, изменилось 896 чисел из 896" (arm B, step 1: lesson T2, rate 0.00025, loss 1.20883, 896 numbers of 896 changed)
[02:50:07] "плечо B, шаг 2: урок T1, скорость 0.0005, потери 1.14548, изменилось 896 чисел из 896" (arm B, step 2: lesson T1, rate 0.0005, loss 1.14548, 896 numbers of 896 changed)
[02:50:07] "плечо B, шаг 3: урок T2, скорость 0.00075, потери 1.20758, изменилось 896 чисел из 896" (arm B, step 3: lesson T2, rate 0.00075, loss 1.20758, 896 numbers of 896 changed)
[02:50:07] "панель после прочитана обоими плечами" (the panel after is read by both arms)
[02:50:07] "итог: плечо A — обновлений 0, состояние сохранено True; плечо B — обновлений 4, изменилось 896 чисел из 896; исполнение COMPLETED, учебная квалификация VALID_FOR_NAMED_UNIT, гипотеза SUPPORTED_FOR_NAMED_METRIC" (the result: arm A: updates 0, the state is preserved True; arm B: updates 4, 896 numbers of 896 changed; execution COMPLETED, the training qualification and the hypothesis as shown)
```
