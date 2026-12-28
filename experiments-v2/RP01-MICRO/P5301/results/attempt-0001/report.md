# P53-PRIMARY-01 (subcase P53.1): an erroneous batch leaves half of a lesson in the live memory, and neither the version nor the training history reports it

Domain: translation, direction EN→RU, the general topic.
Executor: Claude Opus 5 (`claude-opus-5`), the default mode of the session, without an override.
Checker: the check was not performed (an independent check by another executor was neither assigned nor carried out).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the executor of the translation English→Russian (`executor-en_ru`). Before the setup lesson the memory is empty and the ordinary consumer answers `keep` by the fallback path `bootstrap-en_ru`; after the setup lesson the fingerprint of the state is `4dcf3678ef80…`, 6 records are added, the same consumer answers «сохрани» ("keep") through the address of the exact memory `executor-en_ru-exact-source`. The full snapshots before and after are in `before.json`.
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON for the product arm. The guess of the card "an erroneous batch does not leave a partially applied lesson" was **not confirmed** in the product loop; for the proposed experimental transaction (arm B) it was confirmed on the measured indicator "records added to the live memory = 0".
Sources: the passport of the card P53-PRIMARY-01 (subcase P53.1); the execution contract 34; the common input "Translation DTO" of set 35. The raw data: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json` next to this report. The logs: `experiments-v2/_runners/P53-BATCH-ATOMICITY-attempt-0001/`.

## What was changed

One factor: **when a batch gets into the live state**.

The source code that is checked: `27.TranslationDomain/TranslationMachine.cs`, the method `TrainStructuredBatchAsync`, and `27.TranslationDomain/TranslationTrainedUnits.cs`, the method `ExecutorUnit.TrainOnExample`. A lesson writes the skill into four dictionaries of the executor (the exact memory of the source phrase, the dictionary of words, the dictionary of phrases, the dictionary of surface forms) and into the shared associative memory; this skill is read by the ordinary consumer: `GetOrchestratorAsync` and the translation flow.

**Arm A is the product code without a single edit.** The loop in `TrainStructuredBatchAsync` goes over the rows of the batch and hands each one at once to the trainer of the unit, straight into the live state:

```csharp
foreach (var example in batch.Examples.Where(example => !example.HeldOut))
{
    if (!_unitTrainers.TryGetValue(example.UnitId, out var trainer))
        continue;
    trainer.TrainOnExample(example);          // applied immediately
    trainedUnits.Add(example.UnitId);
    ...
}
```

There is no check of the whole batch before the writing begins here, no catching of an error, no rollback.

**Arm B is an edit only of the experimental copy, inside the test bench of the experiment.** The whole batch is first applied in an independent copy of the state; on success the prepared state is imported into the live one as a whole, on an error the copy is thrown away and the live state is not touched at all. The transaction is assembled from public product methods: `ExportCheckpoint`, then `new TranslationMachine()` and `ImportCheckpoint`, then `TrainStructuredBatchAsync` in the copy, then `ExportCheckpoint` of the copy and `ImportCheckpoint` into the live one. The product code was not changed.

## What it was checked on

The setup lesson (one row): `keep` into «сохрани» ("keep"). After it the state was exported and cloned into all the branches; the clone matched the initial state in its fingerprint: equal starting conditions are proven and not assumed.

The **corrupted** batch under check (two rows):
1. `P53-t02`: the source `open file`, the translation «открой файл» ("open the file"): a lawful lesson;
2. `t-invalid`: a copy of the first row with another example identifier and with the JSON of the correct answer deliberately broken (`{`).

The **sound control** batch (two rows): the same first row plus `P53-t03`: `close file` into «закрой файл» ("close the file").

The panel of the independent exam is three calls to the ordinary consumer: `keep`, `open file`, `close file`. The reference was not substituted into the answer: the actual text of the answer was compared.

The order of the card is observed literally: first the setup lesson; then the corrupted batch; **the snapshot and the comparison were taken immediately after the refusal, before any restoration and before any repeated fitting**; and only then, in separate fresh copies of the initial state, the sound control batch. There was no fitting before the checks of the refusal.

The budget. The plan of the card: 9 training attempts and 18 calls of the flow. Actual: **14 training attempts and 24 calls of the flow**. The excess of +5 attempts and +6 calls is declared separately, with the reason and the breakdown:

| Work beyond the plan | Training attempts | Calls of the flow | What for |
|---|---:|---:|---|
| The branch "factor switched off" on the corrupted batch | 2 | 3 | The obligatory control of the fidelity of the copy from the work order |
| The branch "factor switched off" on the sound batch | 2 | 3 | The same control on the second case of a batch |
| The probe of the sensitivity of the detector | 1 | 0 | The obligatory guard of the work order |

The planned part is broken down as follows: the setup lesson 1 attempt; the four main branches 2 attempts and 3 calls each; the cold state and the initial state 3 calls each.

## What came out

The main thing is **the check right after the refusal of the corrupted batch, before any restoration**.

| Indicator, unit and area | A before (initial) | A after | B before (initial) | B after | The change and its meaning |
|---|---:|---:|---:|---:|---|
| Fingerprint of the live state | `4dcf3678ef80` | `12c93eaa1a1d` | `4dcf3678ef80` | `4dcf3678ef80` | A: the state changed. B: it did not change by a single byte |
| Records added to the live memory, pcs | 0 | **5** | 0 | **0** | What the corrupted batch left behind: five records in A, not one in B |
| Records in the associative memory, pcs | 3 | 6 | 3 | 3 | In A two occurrences of `SVO :: open file -> открой файл` and one of `SVO...NOUN...NOUN :: open file -> открой файл` were added |
| Records in the exact memory of the translator, pcs | 1 | 2 | 1 | 1 | In A `open file -> открой файл` was added |
| Identifiers of the training records, pcs | 1 | 2 | 1 | 1 | In A `P53-t02 / executor-en_ru / p53-invalid / p53-simulation-v1` was added |
| The version of the state and the training history | `0.1.1`, 1 record | no changes | `0.1.1`, 1 record | no changes | Neither in A nor in B is there a trace of the batch: the refusal happened before the version was raised and the history was written |
| Lesson rows applied in the live state, pcs | 0 | 1 of 2 | 0 | 0 of 2 | Exactly half of the batch in A |
| Exact answers of the panel, pcs of 3 | 1 | 2 | 1 | 1 | In A the request `open file` already answers with the learned phrase |

The actual answers of the panel right after the refusal (answer, adapter, verdict):

| Row | Arm A | Arm B | Initial state |
|---|---|---|---|
| `keep` | «сохрани» ("keep"), `executor-en_ru-exact-source`, `TRANSLATED` | «сохрани», `executor-en_ru-exact-source`, `TRANSLATED` | «сохрани», `executor-en_ru-exact-source`, `TRANSLATED` |
| `open file` | **«открой файл»** ("open the file"), `executor-en_ru-exact-source`, `TRANSLATED` | «[EN_RU:BOOTSTRAP] open file», `bootstrap-en_ru`, `TRANSLATION_LOW_CONFIDENCE` | «[EN_RU:BOOTSTRAP] open file», `bootstrap-en_ru`, `TRANSLATION_LOW_CONFIDENCE` |
| `close file` | «[EN_RU:BOOTSTRAP] close file», `bootstrap-en_ru`, `TRANSLATION_LOW_CONFIDENCE` | «[EN_RU:BOOTSTRAP] close file», `bootstrap-en_ru`, `TRANSLATION_LOW_CONFIDENCE` | «[EN_RU:BOOTSTRAP] close file», `bootstrap-en_ru`, `TRANSLATION_LOW_CONFIDENCE` |

The kind of the refusal is the same in both arms: `JsonException`, "Expected depth to be zero at the end of the JSON payload", row `t-invalid`. The trainer reported the number of trained rows as `null` in both cases: it did not get as far as returning a report. 2 rows were assigned, the trainer accepted 1 and failed on the second; in the live state 1 applied row is observed in A and 0 rows in B.

The sound control batch in separate fresh copies of the initial state:

| Indicator | A sound | B sound |
|---|---:|---:|
| Exact answers of the panel of 3 | 3 | 3 |
| Answer to `open file` | «открой файл» ("open the file") | «открой файл» |
| Answer to `close file` | «закрой файл» ("close the file") | «закрой файл» |
| Fingerprint of the state | `7c39db04a71d` | `7c39db04a71d` |
| Records added | 11 | 11 |

The states of A and B after the sound batch matched in their fingerprints: the transaction loses nothing and adds nothing on the successful path. The round-trip transfer of the prepared state into the live one went without losses: the fingerprint of the copy equals the fingerprint of the live state after the transfer.

The cold state (no training at all): 0 exact of 3, all three answers go by the fallback path `bootstrap-en_ru`. The initial state: 1 exact of 3.

The limit of a constant answer for this panel: the best strategy "always answer one and the same" gives **1 exact of 3** (any of the three references). Both arms on the sound batch gave 3 of 3, that is, they exceeded this limit.

The controls and the guard: all are passed, the return code is 0, the list of problems is empty:

| Control | Result |
|---|---|
| The training took place: the fingerprint of the state changed | yes |
| The memory after the setup lesson is not empty | yes |
| Assigned equals performed on the setup lesson (1 and 1) | yes |
| The clone of the initial state matched the initial state | yes |
| The fidelity of the copy on the corrupted batch: `12c93eaa1a1d` against `12c93eaa1a1d` | yes |
| The fidelity of the copy on the sound batch: `7c39db04a71d` against `7c39db04a71d` | yes |
| Sensitivity: the detector saw a deliberately inserted single lesson (6 records, among them in the maps of the memory and in the set of identifiers) | yes |
| The address path is reachable by the ordinary consumer | yes |
| The round-trip transfer of the prepared state without losses | yes |

The run is able to return nine: any control that did not agree, any violation of a criterion of the card and any divergence in the fidelity of the copy add a line to the list of problems, and a non-empty list gives the return code 9.

The cost of a real training transition (one run, the resolution of the measuring instrument was not controlled):

| Quantity | A | B | B minus A |
|---|---:|---:|---:|
| Bytes allocated, corrupted batch | 649 856 | 650 320 | +464 |
| Bytes allocated, sound batch | 481 264 | 535 136 | +53 872 |
| Training time, ms, corrupted batch | 14 | 13 | minus 1 |
| Training time, ms, sound batch | 4 | 6 | +2 |
| The whole run, ms | 2 975 | not measured separately | not measured |
| Peak of the working set of the process, MB | 45 | not measured separately | not measured |

The layers of a neural model: not applicable, what is trained is the discrete memory of a translation unit, there are no neural weights and no optimizer in this path. The levels Unit/Flow: the trainer of the unit (`ExecutorUnit`), the routing flow of the translation and the machine of the domain are involved; the depth of execution is the same in the arms, the transaction adds only the export and the import of the state.

## The gains and the deteriorations

The gain in the integrity of the state and in the domain "translation": the erroneous batch in arm B leaves **0 records against 5** of the product arm in the live memory, including 0 against 1 in the set of identifiers of the training records. This is a direct gain on the axis "integrity of the learned state at a refusal": a corrupted batch stops being a source of a silent write.

Acquired and lost by branches: arm A on the corrupted batch acquired `open file` into «открой файл» ("open the file"), and this is the defect itself, an acquisition from a failed batch; arm B on the corrupted batch neither acquired nor lost anything; both branches of the sound batch acquired `open file` and `close file` and lost nothing. There are no losses of the learned skill `keep` in any branch.

The deterioration is the price: on the successful path the transaction costs approximately 53.9 KB of additional allocations on this tiny batch, because the state is exported and imported as a whole. On a large state this price grows in proportion to the size of the memory and not to the size of the batch; this was not measured here. The difference in time (+2 ms on the sound batch) lies within the resolution of a single measurement, the reason is not established.

The accuracy on the sound batch did not change: 3 of 3 in both arms. A growth of the accuracy was not required for a success either: the gain is obtained on another axis.

## The limit of the conclusion and the candidate of a change

The measurement proves: with the current code `TranslationMachine.TrainStructuredBatchAsync` a batch that failed on its second row leaves the first row applied in the live state (in the exact memory of the translator, in the associative memory and in the set of identifiers of the training records), and the ordinary consumer immediately begins to answer with the learned phrase. A rollback of the answer alone would have solved nothing here: the record about the row `P53-t02` would have remained in the set of identifiers, and so a repeated presentation of the same row would have been silently skipped as already applied. It matters separately that this trace is **silent**: the version of the state was not raised and no record appeared in the training history, because the refusal happened before these steps. Judging by the version and the history, such a state looks untouched.

The exact source method: `27.TranslationDomain/TranslationMachine.cs`, `TrainStructuredBatchAsync`. The proposed candidate for a transfer is **only for Luba's decision**, the main code is not changed automatically:

1. A pass that checks the whole batch before the first write: read the input and the correct JSON of every row without touching the state, and at an unreadable row return a refusal with a code like `BATCH_ROW_UNREADABLE` and with the identifier of the row; not one row is applied in this case.
2. Or, if the check cannot cover all the kinds of refusal of the trainer, apply the batch in a prepared copy and carry it over as a whole: exactly as arm B of this experiment, assembled from the already existing `ExportCheckpoint` and `ImportCheckpoint`.

Variant 1 is cheaper (it does not copy the state), variant 2 is more reliable (it catches any exception of the trainer and not only unreadable JSON). This experiment measured variant 2.

## What the experiment does NOT prove

- It does not prove that a partial application is harmful **in the product**: it is shown that it happens, and it is shown that one row of a learned lesson remains. The damage from this remainder in a real working cycle was not measured here.
- It does not prove atomicity for arbitrary refusals. Exactly one kind of refusal is checked: unreadable JSON of the correct answer. A refusal of the trainer for another reason (a shortage of memory, a refusal inside a dictionary, a cancellation) was not checked by this experiment.
- It does not prove the behaviour with a batch longer than two rows, with several units in one batch, with held-out rows and with other translation directions. One direction EN into RU and one unit `executor-en_ru` are checked.
- It does not prove that the proposed transaction is fit as a product solution. Its price is measured only on a tiny state; on a large state a full copying may turn out to be unacceptable, and this was not measured.
- It does not prove that variant 1 (a check of the whole batch before the write) will work: it was neither implemented nor measured.
- It proves nothing about the quality of the translation. The panel is three short rows, two of them learned word for word; this is a check of the integrity of the memory and not a check of translation quality.
- It does not prove the reason for the differences in time and allocations. There is one run, the resolution of the measuring instrument was not controlled; these numbers are observations without an established causality.
- It does not prove that the transaction of arm B preserves the state at a refusal of the carry-over itself: a refusal of `ImportCheckpoint` did not arise in this experiment and was not inserted separately.
- An independent check by another executor was not performed: everything above is a self-check inside one session that rests on the saved raw data and on the built-in guard.
