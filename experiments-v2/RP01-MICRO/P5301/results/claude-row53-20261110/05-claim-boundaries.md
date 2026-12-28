# Question 9. The limits of the claims

The experiment P53-PRIMARY-01, subcase P53.1; the code snapshot `2afbfd7d43c0c5048c0e1454ff26593cb7bdfd4f`; the unit `executor-en_ru`; the direction EN→RU; the general topic.

## Proven by an observation of this build (the snapshot `2afbfd7d`, one launch on 30 October 2026 07:21:40Z)

1. On this code a batch of two rows, the second row of which carries unreadable JSON of the correct answer (`{`), **leaves the first row applied in the live state**: +3 records of the associative memory, +1 record of the exact memory, +1 identifier of a training record; the ordinary consumer at once answers `open file` with the learned phrase.
   Evidence: `after.json` `плечо_A` (arm A) (`добавлено_записей_всего=5` (records added in all), the answer r2 «открой файл» ("open the file"), the adapter `executor-en_ru-exact-source`); an independent repetition: `FIX-P53-BATCH-JSON-attempt-0001/receipts/01-before-fix/arm-B-receipt.json` (31 October, xUnit): the same signature +1/+3/+1.
2. The trace is **silent**: the version remains `0.1.1`, the training history is 1 record, the scalar fields did not change.
   Evidence: `after.json` `плечо_A` (arm A), the container «история обучения» (the training history) 1→1, `изменённые_скалярные_поля=[]` (the changed scalar fields); `arms.json` `A-ИСПОРЧЕННАЯ` (A corrupted) `StateAfter.Version=0.1.1`.
3. The experimental transaction (a copy → training in the copy → a carry-over as a whole) with the same corrupted batch **does not change the live state by a single record** (the fingerprint `4dcf3678…` before and after).
   Evidence: `after.json` `плечо_B` (arm B) `живое_состояние_изменилось=false` (whether the live state changed), `добавлено_записей_всего=0` (records added in all).
4. On the sound batch both implementations give an **identical** state (`7c39db04a71d…` in A and B) and 3 of 3; the round-trip transfer of the prepared state loses no records.
   Evidence: `arms.json` `A-ИСПРАВНАЯ`/`B-ИСПРАВНАЯ` (A sound/B sound) the `Sha256` are equal; `ImportRoundTripIdentical=true` in `B-ИСПРАВНАЯ` (there it is not degenerate: `PreparedStateSha` is not empty).
5. The fidelity of the copy: the wrapper of the test bench with the factor switched off matches the product arm by the fingerprint and the answers on both batches; the detector sees a deliberately inserted single lesson (6 records, in the maps and in the identifiers); the limit of a constant answer is 1 of 3.
   Evidence: `after.json` `контроль_верности_копии` (the control of the fidelity of the copy) and `чувствительность` (the sensitivity); `metrics.json` `предел_постоянного_ответа` (the limit of a constant answer).
6. The price of the transaction on a tiny state in one run: +464 bytes of allocations on the corrupted batch, +53 872 bytes on the sound one; the training time −1 / +2 ms.
   Evidence: `metrics.json` «ресурсы» (the resources); the differences are recounted (file `02`).

## Proven for the named unit

- For `executor-en_ru` the training really took place and is read by the ordinary consumer through `GetOrchestratorAsync` (the addressed path): before the lesson `keep` -> «[EN_RU:BOOTSTRAP] keep» through `bootstrap-en_ru`, after it «сохрани» ("keep") through `executor-en_ru-exact-source`.
  Evidence: `before.json` `холодное_состояние` (the cold state) and `начальное_состояние_ответы` (the answers of the initial state).
- The leak of half of a batch is observed precisely in the stores of this unit (the exact memory, the associative memory) and in the shared set of identifiers of the machine; the dictionaries of words/phrases/surface forms and the memory of other directions are not touched (0→0).
  Evidence: `after.json` `плечо_A` (arm A), the other containers 0→0.

## Not proven at all

- Indivisibility under **other kinds of failure**: an incompatible type with syntactically correct JSON, a failure of the held-out evaluation, a failure of the publication/carry-over, a cancellation, a shortage of memory. One kind was checked: unreadable JSON of the correct answer (the report, line 152, says this itself).
- The behaviour with a batch longer than two rows, with several units in one batch, with held-out rows, with other directions (the report, line 153).
- That the transaction of arm B is fit as a product solution: its price is measured only on a tiny state (the report, line 154). (In the end a different, narrower solution was brought into the product: file `06`.)
- That variant 1 (a check of the whole batch before the write) would have worked: it is not implemented in the experiment (the report, line 155). (Today it is in the product with its own tests: file `06`; but it was not measured by this experiment.)
- The behaviour of B when `ImportCheckpoint` itself fails (the report, line 158).
- **The quality of the translation**: the panel is three training rows, there are no held-out examples (file `02`, question 6).
- The subcases **P53.2** (an unknown unit) and **P53.3** (readiness after an empty action): they were not launched.
- The damage from the leftover half of a batch in a real working cycle (the report, line 151).
- The reason of the differences in time and allocations between the arms: one run, the resolution of the measuring instrument was not controlled (the report, line 157).

## Not measured at all

- The processor time per arm; the working set per arm (the peak is only for the whole process, 45 MB); the total time of arm B separately (the report, lines 123–124: "not measured separately").
- The accuracy on held-out rows (`AccuracyAfterLastBatch` = 0 everywhere, because there are no held-out rows).
- Repeatability: there is one run, the spread was not assessed.
- The number of actual calls of `TrainOnExample`: the counter is derived from the readability of the rows and not taken instrumentally (file `01`, question 2).
- An independent check by another executor at the moment of the experiment: not performed (the report, lines 5 and 159). The present analysis is the first independent check, based only on the saved evidence and a reading of the code.

## The limit of the analysis itself

Everything above about the snapshot is from the saved evidence; everything about the live code is from reading, without a build, a launch or tests. I launched nothing.
